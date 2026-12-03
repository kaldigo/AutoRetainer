using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace AutoRetainer.Modules;

internal static partial class CompanionPolicy
{
    // Evidence lasts for this batch only and is tied to each carried source slot.
    private static readonly Dictionary<(InventoryType,int),PolicyGcExclusion> gcDiscardEvidence=[];
    private static readonly HashSet<(InventoryType,int)> discardAttempted=[];
    private static readonly HashSet<PolicyItemIdentity> discardSkipped=[];
    private static PolicyItemIdentity discardSource;
    private static long discardOpened;
    private static long discardDialogReady;
    private static nint discardClosing;
    private static long discardCancelAt;
    internal static bool SurplusDiscardCandidate(uint id)
    {
        if(!IsManaged||!Connected(Svc.ClientState.LocalContentId)||Data.GetIMSettings().IMProtectList.Contains(id)||
            !Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow(id,out var item)||
            item.EquipSlotCategory.RowId==0||!PolicyDisposal.DiscardOnlyRoute(item.PriceLow,item.Desynth>0))return false;
        try{return Svc.PluginInterface.GetIpcSubscriber<ulong,uint,bool>("Steward.InventoryPolicy.SurplusDiscardSelected").InvokeFunc(Svc.ClientState.LocalContentId,id);}
        catch{return false;}
    }
    private static bool LegacyDutyDiscardEnabled()
    {
        var cid=Svc.ClientState.LocalContentId;
        if(!IsManaged||!Connected(cid))return false;
        try{return Svc.PluginInterface.GetIpcSubscriber<ulong,bool>("Steward.InventoryPolicy.LegacyDutyDiscardEnabled").InvokeFunc(cid);}
        catch{return false;}
    }
    internal static bool LegacyDutyDiscardCandidate(uint id)
    {
        if(!IsManaged||!Connected(Svc.ClientState.LocalContentId)||Data.GetIMSettings().IMProtectList.Contains(id)||
            !Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow(id,out var item)||item.EquipSlotCategory.RowId!=0||
            item.ItemUICategory.RowId!=61||!item.IsUntradable||item.ItemAction.RowId!=0||
            !PolicyDisposal.DiscardOnlyRoute(item.PriceLow,item.Desynth>0))return false;
        try{return Svc.PluginInterface.GetIpcSubscriber<ulong,uint,bool>("Steward.InventoryPolicy.LegacyDutyDiscardSelected").InvokeFunc(Svc.ClientState.LocalContentId,id);}
        catch{return false;}
    }
    internal static unsafe bool SurplusNeedsGcInspection()
    {
        if(!cleanup.Active||cleanupMethod!="All"||!MethodEnabled("Gc"))return false;
        var manager=InventoryManager.Instance();if(manager==null)return false;
        foreach(var type in Utils.PlayerInvetories)
        {
            var bag=manager->GetInventoryContainer(type);if(bag==null||!bag->IsLoaded)continue;
            for(var slot=0;slot<bag->Size;slot++)
            {
                var item=bag->GetInventorySlot(slot);
                if(item!=null&&item->Quantity==1&&SurplusDiscardCandidate(item->ItemId))return true;
            }
        }
        return false;
    }
    // Called only at completion of the ready, correctly filtered expert delivery list.
    internal static unsafe void ObserveSurplusGcList(IReadOnlyList<(uint ItemID,uint Seals)> rows)
    {
        if(!cleanup.Active||cleanup.Phase!=CleanupPhase.Gc||cleanupMethod!="All")return;
        gcDiscardEvidence.Clear();
        var manager=InventoryManager.Instance();if(manager==null)return;
        foreach(var type in Utils.PlayerInvetories)
        {
            var bag=manager->GetInventoryContainer(type);if(bag==null||!bag->IsLoaded)return;
            for(var slot=0;slot<bag->Size;slot++)
            {
                var identity=ReadIdentity(type,slot);
                if(identity==null||identity.Quantity!=1||!SurplusDiscardCandidate(identity.ItemId))continue;
                var reward=(int)rows.Where(row=>row.ItemID==identity.ItemId).Select(row=>row.Seals).DefaultIfEmpty().Max();
                Svc.Log.Information("[Steward discard] Expert delivery observation: item={Item}, seals={Seals}, container={Container}, slot={Slot}",identity.ItemId,reward,type,slot);
                if(PolicyGcExclusion.Capture(Svc.ClientState.LocalContentId,identity,reward) is {} proof)gcDiscardEvidence[(type,slot)]=proof;
            }
        }
    }
    private static bool GcRejectedSource(InventoryType type,int slot)=>
        gcDiscardEvidence.TryGetValue((type,slot),out var observed)&&observed.Matches(Svc.ClientState.LocalContentId,ReadIdentity(type,slot));
    private static bool DiscardRouteVerified(PolicyItemIdentity source)=>
        GcRejectedSource((InventoryType)source.Container,source.Slot)||LegacyDutyDiscardCandidate(source.ItemId);
    private static unsafe bool MatchesDiscardDialog()
    {
        var context=AgentInventoryContext.Instance();
        if(context==null||discardSource==null)return false;
        var item=context->DiscardDummyItem;
        return PolicyDisposal.MatchesDiscardPrompt(discardSource,context->DialogType,(uint)context->BlockedInventoryId,
            context->BlockedInventorySlotId,item.ItemId,(uint)item.Quantity,(int)item.Flags,(int)InventoryItem.ItemFlags.HighQuality);
    }

    private static unsafe void CancelSurplusDiscard()
    {
        if(MatchesDiscardDialog())
        {
            var addon=Utils.GetSpecificYesno(Lang.DiscardItem);
            if(addon!=null&&addon->IsReady())
            {
                discardClosing=(nint)addon;
                discardCancelAt=Environment.TickCount64;
                new AddonMaster.SelectYesno(addon).No();
            }
        }
        discardSource=null;
    }
    private static unsafe bool RunSurplusDiscard()
    {
        if(!cleanup.Active||cleanupMethod!="All"||HasFault||Data.GetIMSettings().IMDry)
        {CancelSurplusDiscard();return true;}
        if(SubmissionPending)return false;
        if(discardClosing!=0)
        {
            if(TryGetAddonByName<AtkUnitBase>("SelectYesno",out var open)&&open->IsVisible&&(nint)open==discardClosing)
            {
                if(Environment.TickCount64-discardCancelAt<5000)return false;
                discardClosing=0;
                Svc.Log.Warning("[Steward discard] Cancellation was not acknowledged; close the confirmation manually.");
                return true;
            }
            discardClosing=0;
        }
        if(discardSource!=null)
        {
            var type=(InventoryType)discardSource.Container;var slot=discardSource.Slot;
            var addon=Utils.GetSpecificYesno(Lang.DiscardItem);
            var now=Environment.TickCount64;
            if(!discardSource.Matches(ReadIdentity(type,slot))||!DiscardRouteVerified(discardSource)||
                !AllowsSlot("Discard",type,slot)||now-discardOpened>5000)
            {
                Svc.Log.Warning("[Steward discard] Skipped item {Item}: source, stored copy, permission or confirmation changed",discardSource.ItemId);
                return SkipSurplusDiscard();
            }
            if(addon==null||!addon->IsReady())return false;
            if(discardDialogReady==0)discardDialogReady=now;
            if(!MatchesDiscardDialog())
            {
                // The ready Yes/No addon can appear before InventoryContext updates.
                if(now-discardDialogReady<750)return false;
                var context=AgentInventoryContext.Instance();
                if(context!=null)
                {
                    var dummy=context->DiscardDummyItem;
                    Svc.Log.Warning("[Steward discard] Confirmation mismatch: expected item {Item}, quantity {Quantity}, flags {Flags}, source {Source}/{Slot}; dialog type {DialogType}, dummy {DummyItem}/{DummyQuantity}/{DummyFlags}, blocked {Blocked}/{BlockedSlot}",
                        discardSource.ItemId,discardSource.Quantity,discardSource.Flags,type,slot,context->DialogType,
                        dummy.ItemId,dummy.Quantity,dummy.Flags,context->BlockedInventoryId,context->BlockedInventorySlotId);
                }
                return SkipSurplusDiscard();
            }
            var address=(nint)addon;
            // Journal immediately before Yes. Opening the dialog does not remove an item.
            var submitted=SubmitSlot("Discard",type,slot,()=>
            {
                if((nint)Utils.GetSpecificYesno(Lang.DiscardItem)!=address||!MatchesDiscardDialog()||!DiscardRouteVerified(discardSource))
                    throw new InvalidOperationException("Discard identity changed at confirmation");
                Svc.Log.Information("[Steward discard] Confirming item {Item}, source {Container}/{Slot}, dialog type {DialogType}",
                    discardSource.ItemId,type,slot,AgentInventoryContext.Instance()->DialogType);
                new AddonMaster.SelectYesno((AtkUnitBase*)address).Yes();
            },discardSource.Quantity);
            if(!submitted)return SkipSurplusDiscard();
            discardSource=null;
            return false;
        }
        var surplusAllowed=SurplusNeedsGcInspection();
        var legacyAllowed=LegacyDutyDiscardEnabled();
        if(!surplusAllowed&&!legacyAllowed)return true;
        if(IsOccupied()||Utils.AnimationLock!=0)return false;
        if(TryGetAddonByName<AtkUnitBase>("SelectYesno",out var existing)&&existing->IsVisible)return false;
        var manager=InventoryManager.Instance();if(manager==null)return false;
        foreach(var type in Utils.PlayerInvetories)
        {
            var bag=manager->GetInventoryContainer(type);if(bag==null||!bag->IsLoaded)return false;
            for(var slot=0;slot<bag->Size;slot++)
            {
                var identity=ReadIdentity(type,slot);
                if(identity==null||identity.ItemId==0||identity.Quantity==0||discardAttempted.Contains((type,slot))||discardSkipped.Contains(identity))continue;
                var legacy=legacyAllowed&&LegacyDutyDiscardCandidate(identity.ItemId);
                if(!legacy&&(!surplusAllowed||identity.Quantity!=1||!SurplusDiscardCandidate(identity.ItemId)))continue;
                discardAttempted.Add((type,slot));
                if(!legacy&&!GcRejectedSource(type,slot))
                {
                    Svc.Log.Information("[Steward discard] Held item {Item}: no matching completed GC inspection for this carried copy",identity.ItemId);
                    continue;
                }
                if(!AllowsSlot("Discard",type,slot))continue;
                discardSource=identity;discardOpened=Environment.TickCount64;discardDialogReady=0;
                MaintainPauses();
                Svc.Log.Information("[Steward discard] Opening confirmation for item {Item} x{Quantity} ({Route})",
                    identity.ItemId,identity.Quantity,legacy?"legacy duty token":"verified collection surplus");
                Utils.ExecuteDiscardSafely(type,slot,identity.ItemId);
                return false;
            }
        }
        return true;
    }

    private static unsafe bool SkipSurplusDiscard()
    {
        discardSkipped.Add(discardSource);
        CancelSurplusDiscard();
        if(discardClosing!=0||!TryGetAddonByName<AtkUnitBase>("SelectYesno",out var modal)||!modal->IsVisible)return false;
        Svc.Log.Warning("[Steward discard] A confirmation could not be tied to Steward's source; close it manually. No discard submitted.");
        return true;
    }
}
