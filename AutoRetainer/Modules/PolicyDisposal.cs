namespace AutoRetainer.Modules;

internal static class PolicyDisposal
{
    internal static bool DiscardOnlyRoute(uint? npcSaleValue,bool? supportsDesynth)=>npcSaleValue==0&&supportsDesynth==false;
    // The client has shown the same discard prompt with type 0. The prompt's
    // native source slot and copied item, including quality, must still agree.
    internal static bool MatchesDiscardPrompt(PolicyItemIdentity source,int type,uint blockedContainer,int blockedSlot,
        uint itemId,uint quantity,int flags,int highQualityFlag)=>
        type is 0 or 1&&blockedContainer==source.Container&&blockedSlot==source.Slot&&
        itemId==source.ItemId&&quantity==source.Quantity&&(flags&highQualityFlag)==(source.Flags&highQualityFlag);
    internal static bool CanVendor(uint? npcSaleValue)=>npcSaleValue is >0;
    internal static bool CanDesynth(bool unlocked,bool enabled,bool supported,int craftingLevel)=>
        unlocked&&enabled&&supported&&craftingLevel>=30;
    internal static bool Allows(string action,bool dry,bool preferGc,bool gcCandidate,bool desynthEligible)
    {
        if(action is not ("Gc" or "Desynth" or "Vendor"))return true;
        if(dry)return false;
        if(!preferGc)return true;
        return action==(gcCandidate?"Gc":desynthEligible?"Desynth":"Vendor");
    }
}
