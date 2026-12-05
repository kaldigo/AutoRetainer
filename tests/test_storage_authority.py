import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'AutoRetainer'

class StorageAuthority(unittest.TestCase):
    def test_unique_conflict_is_filtered_at_native_candidate_and_submission_boundary(self):
        policy = (ROOT / 'Modules/CompanionPolicy.cs').read_text(encoding='utf-8')
        slot = policy.split('internal static unsafe bool AllowsSlot')[1].split('private static bool Run')[0]
        self.assertLess(slot.index('UniqueEntrustAllowed'), slot.index('if(!Allows(action'))
        plans = (ROOT / 'Modules/CompanionStoragePlans.cs').read_text(encoding='utf-8')
        self.assertIn('CountStored(id,false)', plans)
        self.assertIn('CountStored(id,true)', plans)
        self.assertIn('if(!item.IsUnique)return true;', plans)
        self.assertIn('already owns the unique item. Continuing with other items.', plans)

    def test_overflow_uses_live_native_plan_and_source(self):
        text = (ROOT / 'Modules/CompanionStoragePlans.cs').read_text(encoding='utf-8')
        for gate in ['!C.EnableEntrustManager', 'plan.ManualPlan', 'plan.GetAllowedInventories()', 'identity.Quantity!=source.Quantity', 'PolicyStorageRouting.Selects', 'GetAdditionalDataKey(cid,retainer.Name,false)']:
            self.assertIn(gate, text)
        self.assertIn('!StoragePlanAllows(cid,request)', (ROOT / 'Modules/CompanionStorage.cs').read_text(encoding='utf-8'))

    def test_currency_role_migration_does_not_overwrite_native_choice(self):
        text = (ROOT / 'Modules/CompanionStoragePlans.cs').read_text(encoding='utf-8')
        self.assertLess(text.index('ContainsKey(cid))return true'), text.index('CompanionCurrencyRetainers.Add'))

    def test_dresser_storage_preview_uses_native_plans_and_only_reads(self):
        text = (ROOT / 'Modules/CompanionStoragePlans.cs').read_text(encoding='utf-8')
        preview = text.split('private static bool RestoredGearEntrustPlanAllows', 1)[1]
        for gate in ('GetStoragePlan', 'Utils.IsProtected(id)', 'ShouldExcludeItemFromProcessing',
                     'UniqueFits', 'PlayerInventoriesLoaded', 'Utils.GetItemCount(allowed,id)+1'):
            self.assertIn(gate, preview)
        for action in ('ReadIdentity', 'MoveSlot', 'Enqueue'):
            self.assertNotIn(action, preview)
        self.assertIn('try{EzConfig.Save();return true;}', text)
        self.assertIn('catch{C.CompanionCurrencyRetainers.Remove(cid);throw;}', text)
        self.assertIn('if(!Connected(cid))return false;', text)

    def test_managed_selection_bypasses_only_the_native_hard_stack_cutoff(self):
        text = (ROOT / 'Modules/CompanionPolicy.cs').read_text(encoding='utf-8')
        selection = text.split('internal static bool NonEquipmentDisposalSelected')[1].split('private static string DisposalPreview')[0]
        self.assertIn('!UsesStewardCleanupPlan||!Connected(cid)', selection)
        self.assertIn('item.EquipSlotCategory.RowId!=0', selection)
        self.assertIn('catch{return false;}', selection)
        native = (ROOT / 'Internal/InventoryManagement/InventorySpaceManager.cs').read_text(encoding='utf-8')
        self.assertIn('CompanionPolicy.NonEquipmentDisposalSelected(item.ItemId)', native)
        self.assertIn('CompanionPolicy.UsesStewardDisposalSelection || item.Quantity < Data.GetIMSettings().IMAutoVendorHardStackLimit', native)
        self.assertIn('IsManaged && Connected(Svc.ClientState.LocalContentId) && (cleanup.Active || UsesStewardCleanupPlan)', text)
        self.assertIn('if(!CompanionPolicy.AllowsSlot("Vendor", Task.InventoryType, (int)Task.Slot)) return true;', native)
        self.assertIn('CompanionPolicy.AllowsSlot("Vendor", invType, i)', native)
        desynth = (ROOT / 'Scheduler/Tasks/TaskDesynthItems.cs').read_text(encoding='utf-8')
        self.assertIn('IsOnIMList(item->ItemId,item->Quantity)', desynth)
        self.assertIn('Utils.IsItemSelectedByHardList(itemID,quantity)', desynth)

    def test_followup_uses_native_entrust_without_companion_withdrawals(self):
        policy=(ROOT/'Modules/CompanionPolicy.cs').read_text()
        self.assertIn('case "Entrust": return EnqueueOverflow(cid,entrustOnly:true);',policy)
        storage=(ROOT/'Modules/CompanionStorage.cs').read_text()
        for gate in ['!Connected(cid)||HasFault','!C.EnableEntrustManager||plan==null','!p.ManualPlan','C.CompanionGilOnlyRetainers.Contains(retainerId)']:
            self.assertIn(gate,storage)
        self.assertIn('if(entrustOnly)TaskEntrustDuplicates.EnqueueNew(plan!);',storage)
        self.assertIn('else TaskPostprocessRetainerIPC.Enqueue(name,"Steward");',storage)

    def test_finish_requires_idle_owned_handoff_and_never_changes_preferences(self):
        text=(ROOT/'Modules/CompanionStorage.cs').read_text().split('private static bool FinishStorage')[1].split('private static unsafe bool? CloseBellForCollection')[0]
        for gate in ['!Connected(cid)','HasFault','ledger.Pending.Contains(cid)','ControlActive','RetainerPostProcessLocked','P.TaskManager.IsBusy','AutoGCHandin.Operation','IPC.Suppressed']:
            self.assertIn(gate,text)
        self.assertIn('PolicyStorageRouting.OwnsCompletedRun',text)
        self.assertNotIn('TaskCompletedBehavior',text)
        self.assertNotIn('IPC.Suppressed=',text)
