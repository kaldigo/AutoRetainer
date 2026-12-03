using AutoRetainer.Internal;
using AutoRetainer.Scheduler.Handlers;
using AutoRetainer.Scheduler.Tasks;
using AutoRetainerAPI.Configuration;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Collections.Immutable;
using System.Diagnostics;

namespace AutoRetainer.Scheduler;

internal static unsafe class SchedulerMain
{
    internal static bool PluginEnabledInternal;
    internal static long EnableRevision { get; private set; }
    internal static bool PluginEnabled
    {
        get
        {
            return PluginEnabledInternal && !IPC.Suppressed;
        }
        private set
        {
            PluginEnabledInternal = value;
            EnableRevision++;
        }
    }

    internal static bool CanAssignQuickExploration => C.EnableAssigningQuickExploration && !C.DontReassign && Utils.GetVenturesAmount() > 1;
    internal static volatile uint VentureOverride = 0;
    internal static volatile bool RetainerPostProcessLocked = false;
    internal static volatile bool CharacterPostProcessLocked = false;
    internal static ImmutableList<string> RetainerPostprocess = Array.Empty<string>().ToImmutableList();
    internal static ImmutableList<string> CharacterPostprocess = Array.Empty<string>().ToImmutableList();

    internal static PluginEnableReason Reason { get; set; }

    internal static bool? EnablePlugin(PluginEnableReason reason)
    {
        if(reason==PluginEnableReason.Artisan&&!ArtisanManager.MayStart)return true;
        if(Modules.CompanionPolicy.CleanupActive)
        {
            DebugLog($"Ignored scheduler enable during Steward cleanup: {reason}");
            return true;
        }
        Modules.NormalWorkflow.Begin(reason);
        Reason = reason;
        PluginEnabled = true;
        DebugLog($"Plugin is enabled, reason: {reason}");
        return true;
    }

    internal static bool? DisablePlugin()
    {
        PluginEnabled = false;
        DebugLog($"Plugin disabled");
        return true;
    }
    internal static void StopFromUser()
    {
        ArtisanManager.LatchStop();
        P.WasEnabled=false;
        P.IsInteractionAutomatic=false;
        DisablePlugin();
        try
        {
            var stop=Svc.PluginInterface.GetIpcSubscriber<object>("Steward.Bell.Stop");
            if(stop.HasAction)stop.InvokeAction();
        }
        catch(Exception ex){ex.Log();}
        finally{P.TaskManager.Abort();}
        Svc.Log.Information("AutoRetainer manually stopped; Artisan cannot restart the scheduler until the integration is toggled");
    }

    internal static void Tick()
    {
        _ = Modules.NormalWorkflow.Active;
        if(PluginEnabled)
        {
            if(C.RetainerSense)
            {
                MultiMode.ValidateAutoAfkSettings();
            }
            if(C.OldRetainerSense)
            {
                MultiMode.ValidateAutoAfkSettings();
            }
            if(TryGetAddonByName<AtkUnitBase>("RetainerList", out var addon) && addon->IsVisible)
            {
                if(Utils.GenericThrottle)
                {
                    if(!P.TaskManager.IsBusy)
                    {
                        if(Utils.IsInventoryFree())
                        {
                            var retainer = GetNextRetainerName();
                            if(retainer != null && Utils.TryGetRetainerByName(retainer, out var ret))
                            {
                                if(EzThrottler.Throttle("ScheduleSelectRetainer", 2000))
                                {
                                    P.TaskManager.Enqueue(() => RetainerListHandlers.SelectRetainerByName(retainer));

                                    var adata = Utils.GetAdditionalData(Svc.ClientState.LocalContentId, ret.Name.ToString());
                                    Modules.NormalWorkflow.Visit(ret.RetainerID);
                                    var manualItems=C.CompanionGilOnlyRetainers.Contains(ret.RetainerID);
                                    if(manualItems&&(!Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Ventures)||!VentureDue(ret,adata)))
                                    {
                                        if(Modules.CompanionPolicy.Allows("Gil",0))TaskWithdrawGil.Enqueue(100);
                                        if(Modules.CompanionPolicy.StrategyDue(ret.RetainerID))
                                        {
                                            Modules.CompanionPolicy.MarkStrategyVisit(ret.RetainerID);
                                            TaskPostprocessRetainerIPC.Enqueue(retainer,"Steward");
                                        }
                                        P.TaskManager.Enqueue(RetainerHandlers.SelectQuit);
                                        P.TaskManager.Enqueue(RetainerHandlers.ConfirmCantBuyback);
                                        return;
                                    }


                                    if(!manualItems&&Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Disposal)&&Data.GetIMSettings().IMEnableAutoVendor)
                                    {
                                        TaskVendorItems.Enqueue();
                                    }

                                    if(Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Ventures)&&VentureDue(ret,adata))
                                        EnqueueVenture(ret, adata, allowDiscard: Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Disposal));

                                    var selectedPlan = C.EntrustPlans.FirstOrDefault(x => x.Guid == adata.EntrustPlan && !x.ManualPlan);
                                    if(!manualItems&&Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Entrust)&&C.EnableEntrustManager && selectedPlan != null)
                                    {
                                        TaskEntrustDuplicates.EnqueueNew(selectedPlan);
                                    }

                                    //withdraw gil
                                    if(manualItems&&Modules.CompanionPolicy.Allows("Gil",0))
                                        TaskWithdrawGil.Enqueue(100);
                                    else if(adata.WithdrawGil && Modules.CompanionPolicy.Allows("Gil",0))
                                    {
                                        if(adata.Deposit)
                                        {
                                            if(TaskDepositGil.Gil > 0) TaskDepositGil.Enqueue(adata.WithdrawGilPercent);
                                        }
                                        else
                                        {
                                            TaskWithdrawGil.Enqueue(adata.WithdrawGilPercent);
                                        }
                                    }

                                    if(!manualItems&&Modules.NormalWorkflow.Allows(Modules.WorkflowParts.Disposal)&&Data.GetIMSettings().IMEnableAutoVendor)
                                    {
                                        TaskVendorItems.Enqueue();
                                    }

                                    //fire event, let other plugins deal with retainer
                                    if(!manualItems)TaskPostprocessRetainerIPC.Enqueue(retainer);
                                    else if(Modules.CompanionPolicy.StrategyDue(ret.RetainerID))
                                    {
                                        Modules.CompanionPolicy.MarkStrategyVisit(ret.RetainerID);
                                        TaskPostprocessRetainerIPC.Enqueue(retainer,"Steward");
                                    }

                                    if(C.RetainerMenuDelay > 0)
                                    {
                                        TaskWaitSelectString.Enqueue(C.RetainerMenuDelay);
                                    }
                                    P.TaskManager.Enqueue(RetainerHandlers.SelectQuit);
                                    P.TaskManager.Enqueue(RetainerHandlers.ConfirmCantBuyback);
                                }
                            }
                            else
                            {
                                if((!Modules.NormalWorkflow.SinglePass && C.Stay5 || MultiMode.Active) && !Utils.IsAllCurrentCharacterRetainersHaveMoreThan5Mins())
                                {
                                    //nothing
                                }
                                else
                                {
                                    Modules.NormalWorkflow.Completed();
                                    if(Modules.NormalWorkflow.SinglePass)
                                        P.TaskManager.Enqueue(DisablePlugin);
                                    if(Reason == PluginEnableReason.MultiMode)
                                    {
                                        DebugLog($"Scheduling closing and disabling plugin as MultiMode is running");
                                        P.TaskManager.Enqueue(RetainerListHandlers.CloseRetainerList);
                                        P.TaskManager.Enqueue(DisablePlugin);
                                        if(Data.GetIMSettings().IMEnableCofferAutoOpen) TaskOpenAllCoffers.Enqueue();
                                        if(Data.GetIMSettings().IMEnableItemDesynthesis) TaskDesynthItems.Enqueue();
                                    }
                                    else if(Reason == PluginEnableReason.Artisan)
                                    {
                                        DebugLog($"Scheduling closing as Artisan is running");
                                        P.TaskManager.Enqueue(RetainerListHandlers.CloseRetainerList);
                                        P.TaskManager.Enqueue(DisablePlugin);
                                    }
                                    else
                                    {
                                        void Process(TaskCompletedBehavior behavior)
                                        {
                                            //DebugLog($"Behavior: {behavior}");
                                            if(behavior.EqualsAny(TaskCompletedBehavior.Stay_in_retainer_list_and_disable_plugin, TaskCompletedBehavior.Close_retainer_list_and_disable_plugin))
                                            {
                                                DebugLog($"Scheduling plugin disabling (behavior={behavior})");
                                                P.TaskManager.Enqueue(DisablePlugin);
                                            }
                                            if(behavior.EqualsAny(TaskCompletedBehavior.Close_retainer_list_and_disable_plugin, TaskCompletedBehavior.Close_retainer_list_and_keep_plugin_enabled))
                                            {
                                                DebugLog($"Scheduling retainer list closing (behavior={behavior})");
                                                P.TaskManager.Enqueue(RetainerListHandlers.CloseRetainerList);
                                            }
                                        }

                                        if(Reason == PluginEnableReason.Auto)
                                        {
                                            Process(C.TaskCompletedBehaviorAuto);
                                        }
                                        else if(Reason == PluginEnableReason.Manual)
                                        {
                                            Process(C.TaskCompletedBehaviorManual);
                                        }
                                        else if(Reason == PluginEnableReason.Access)
                                        {
                                            Process(C.TaskCompletedBehaviorAccess);
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            if(EzThrottler.Throttle("CloseRetainerList", 1000))
                            {
                                DuoLog.Warning($"Your inventory is full");
                                if(MultiMode.Active)
                                {
                                    DebugLog($"Scheduling retainer list closing (multi mode)");
                                    P.TaskManager.Enqueue(RetainerListHandlers.CloseRetainerList);
                                }
                                else
                                {
                                    void Process(TaskCompletedBehavior behavior)
                                    {
                                        DebugLog($"Behavior: {behavior}");
                                        if(behavior.EqualsAny(TaskCompletedBehavior.Close_retainer_list_and_disable_plugin, TaskCompletedBehavior.Close_retainer_list_and_keep_plugin_enabled))
                                        {
                                            DebugLog($"Scheduling retainer list closing (behavior={behavior})");
                                            P.TaskManager.Enqueue(RetainerListHandlers.CloseRetainerList);
                                        }
                                    }

                                    if(Reason == PluginEnableReason.Auto)
                                    {
                                        Process(C.TaskCompletedBehaviorAuto);
                                    }
                                    else if(Reason == PluginEnableReason.Manual)
                                    {
                                        Process(C.TaskCompletedBehaviorManual);
                                    }
                                    else if(Reason == PluginEnableReason.Access)
                                    {
                                        Process(C.TaskCompletedBehaviorAccess);
                                    }
                                }
                                DisablePlugin();
                            }
                        }
                    }
                }
            }
            else
            {
                //DuoLog.Information($"123");
                if(C.OldRetainerSense || SchedulerMain.Reason == PluginEnableReason.Artisan)
                {
                    if(Utils.AnyRetainersAvailableCurrentChara())
                    {
                        if(!IsOccupied())
                        {
                            if(EzThrottler.Check("InteractWithBellDelay") && EzThrottler.Throttle("InteractWithBellGeneralEnqueue", 5000))
                            {
                                TaskInteractWithNearestBell.Enqueue();
                            }
                        }
                        else
                        {
                            EzThrottler.Throttle("InteractWithBellDelay", 2500, true);
                        }
                    }
                }
            }
        }
    }

    private static void EnqueueVenture(GameRetainerManager.Retainer ret, AdditionalRetainerData adata, bool allowDiscard)
    {
        var retainer = ret.Name;
        VentureOverride = 0;

        IPC.FireSendRetainerToVentureEvent(retainer);

        if(VentureOverride > 0)
        {
            DebugLog($"Using VentureOverride = {VentureOverride}");
            ret.ProcessVenturePlanner(VentureOverride, allowDiscard);
        }
        else if(!adata.IsVenturePlannerActive())
        {
            //resend retainer

            if(ret.VentureID != 0)
            {
                if(C.DontReassign || Utils.GetVenturesAmount() < 2)
                {
                    TaskCollectVenture.Enqueue(allowDiscard);
                }
                else
                {
                    TaskReassignVenture.Enqueue(allowDiscard);
                }
            }
            else
            {
                if(CanAssignQuickExploration)
                {
                    TaskAssignQuickVenture.Enqueue();
                }
            }
        }
        else
        {
            var next = adata.GetNextPlannedVenture();
            DebugLog($"Next planned venture: {next}, current venture: {ret.VentureID}");
            var completed = adata.IsLastPlannedVenture();
            DebugLog($"Is last planned venture: {completed}");
            if(next == 0)
            {
                var t = ($"Next venture ID is zero, planner is to be disabled");
                if(!completed)
                {
                    DuoLog.Warning(t);
                }
                else
                {
                    DebugLog(t);
                }
            }
            if(next == 0 || (completed && adata.VenturePlan.PlanCompleteBehavior != PlanCompleteBehavior.Restart_plan))
            {
                DebugLog($"Completed and behavior is {adata.VenturePlan.PlanCompleteBehavior}");
                if(adata.VenturePlan.PlanCompleteBehavior == PlanCompleteBehavior.Repeat_last_venture)
                {
                    DebugLog($"Reassigning this venture and disabling planner");
                    TaskReassignVenture.Enqueue(allowDiscard);
                }
                else
                {
                    TaskCollectVenture.Enqueue(allowDiscard);
                    if(adata.VenturePlan.PlanCompleteBehavior == PlanCompleteBehavior.Assign_Quick_Venture)
                    {
                        DebugLog($"Assigning quick venture");
                        TaskAssignQuickVenture.Enqueue();
                    }
                }
                adata.EnablePlanner = false;
                DebugLog($"Now disabling planner");
            }
            else
            {
                ret.ProcessVenturePlanner(next, allowDiscard);
            }
            if(completed)
            {
                adata.VenturePlanIndex = 0;
            }
            adata.VenturePlanIndex++;
        }
    }

    internal static bool ManualVentureControlAvailable =>
        !PluginEnabledInternal && !IPC.Suppressed && !Utils.MultiModeOrArtisan &&
        !RetainerPostProcessLocked && !CharacterPostProcessLocked && !Modules.CompanionPolicy.ControlActive && !Modules.CompanionPolicy.SubmissionPending;

    internal static void StartQuickVentures()
    {
        if(!ManualVentureControlAvailable || Utils.IsBusy || !GameRetainerManager.Ready) return;
        var character = Svc.ClientState.LocalContentId;
        var visited = new HashSet<ulong>();
        bool? VisitNext()
        {
            if(!ManualVentureControlAvailable || Svc.ClientState.LocalContentId != character ||
                !Svc.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedSummoningBell]) return true;
            if(!GameRetainerManager.Ready || !TryGetAddonByName<AtkUnitBase>("RetainerList", out var list) ||
                !list->IsVisible || !IsAddonReady(list)) return false;
            if(!Utils.IsInventoryFree() || Utils.GetInventoryFreeSlotCount() == 0)
            {
                Notify.Warning("Quick Ventures stopped because there is too little free inventory space.");
                return true;
            }
            foreach(var ret in GameRetainerManager.Retainers)
            {
                if(!ret.Available || ret.ClassJob == 0 || visited.Contains(ret.RetainerID) ||
                    !P.GetSelectedRetainers(character).Contains(ret.Name)) continue;
                var data = Utils.GetAdditionalData(character, ret.Name);
                if(!VentureDue(ret, data)) continue;
                if(RetainerListHandlers.SelectRetainerByName(ret.Name) != true) return false;
                visited.Add(ret.RetainerID);
                EnqueueVenture(ret, data, allowDiscard: false);
                if(C.RetainerMenuDelay > 0) TaskWaitSelectString.Enqueue(C.RetainerMenuDelay);
                P.TaskManager.Enqueue(RetainerHandlers.SelectQuit);
                P.TaskManager.Enqueue(VisitNext, "Quick Ventures: next retainer");
                return true;
            }
            if(visited.Count == 0) Notify.Info("No selected retainers have a venture ready to collect or assign.");
            return true;
        }
        P.TaskManager.Enqueue(VisitNext, "Quick Ventures");
    }

    private static bool VentureDue(OfflineRetainerData ret,AdditionalRetainerData data)
        =>Modules.PolicyStandalone.VentureDue(ret.GetVentureSecondsRemaining(),C.UnsyncCompensation,ret.VentureID,CanAssignQuickExploration,data.EnablePlanner&&data.VenturePlan.ListUnwrapped.Count>0);
    private static bool VentureDue(GameRetainerManager.Retainer ret,AdditionalRetainerData data)
        =>Modules.PolicyStandalone.VentureDue(ret.GetVentureSecondsRemaining(),C.UnsyncCompensation,ret.VentureID,CanAssignQuickExploration,data.EnablePlanner&&data.VenturePlan.ListUnwrapped.Count>0);

    internal static string GetNextRetainerName()
    {
        if(GameRetainerManager.Ready)
        {
            if(C.OfflineData.TryGetFirst(x => x.CID == Svc.ClientState.LocalContentId, out var cdata))
            {
                List<OfflineRetainerData> retainerData = [.. cdata.RetainerData];
                if(C.LeastMBSFirst)
                {
                    retainerData = [.. cdata.RetainerData.OrderBy(x => x.MBItems)];
                }

                for(var i = 0; i < retainerData.Count; i++)
                {
                    var r = retainerData[i];
                    var rname = r.Name.ToString();
                    var adata = Utils.GetAdditionalData(Svc.ClientState.LocalContentId, rname);
                    if(Modules.NormalWorkflow.SinglePass)
                    {
                        if(Modules.NormalWorkflow.Visited(r.RetainerID)||!P.GetSelectedRetainers(Svc.ClientState.LocalContentId).Contains(rname))continue;
                        var selected=Modules.NormalWorkflow.Parts;
                        var manual=C.CompanionGilOnlyRetainers.Contains(r.RetainerID);
                        var visit=Modules.WorkflowRun.ShouldVisit(selected,manual,VentureDue(r,adata),
                            manual?r.Gil>0:adata.WithdrawGil,manual&&Modules.CompanionPolicy.StrategyDue(r.RetainerID));
                        if(visit)return rname;
                        continue;
                    }
                    if(C.CompanionGilOnlyRetainers.Contains(r.RetainerID))
                    {
                        if(Modules.PolicyStandalone.VisitManualRetainer(P.GetSelectedRetainers(Svc.ClientState.LocalContentId).Contains(rname),VentureDue(r,adata),r.Gil>0&&Modules.CompanionPolicy.Allows("Gil",0),Modules.CompanionPolicy.StrategyDue(r.RetainerID)))return rname;
                        continue;
                    }
                    if(P.GetSelectedRetainers(Svc.ClientState.LocalContentId).Contains(rname)
                        && VentureDue(r,adata))
                    {
                        return rname;
                    }
                }
            }
        }
        return null;
    }
}
