## Preview entrust eligibility for dresser cleanup

Steward can check whether restored gear would match a retainer's native storage plan. The preview uses existing item and category settings, reserves, and storage exclusions. Native entrust checks the actual destination and source before moving gear.

## Artisan handoff and manual stop

The Stop controls cancel queued AutoRetainer work and block another Artisan handoff until the integration is switched off and on again. After cancellation, AutoRetainer releases its Artisan pause once the game UI and outstanding inventory submissions are clear.

## Legacy duty currency cleanup

Enabled methods cleanup can discard unsellable stacks from Steward's opt-in legacy currency category. Submission still requires the exact carried slot, matching discard prompt, live Steward policy approval, and a verified quantity change.

## Wait for the retainer list before cross-retainer sales

Wait for the full retainer list to settle after the ordinary market pass before calling Steward to plan cross-retainer sales. Log readiness timeouts and integration errors.

## Recognize unique-item discard confirmations

Accept the observed type-zero discard prompt only when the copied item, quantity, quality and blocked bag slot match the approved carried source. The same checks apply immediately before submitting the confirmation.

## Cross-retainer market visits

The Market quick action can follow Steward's optional source and seller visits after it processes each retainer's own market. Manual-item retainers stay outside this flow.

## Continue cleanup after a discard confirmation mismatch

Wait for the game's discard context to catch up with the confirmation window. If a confirmation can be safely cancelled, skip that source and continue with other approved items. Log the expected and observed identities when they disagree.

## Companion connection announcement

AutoRetainer announces policy readiness when it loads for a character. Steward can attach on that announcement rather than querying repeatedly while disconnected. The existing attached safety lease still expires if renewal stops.

## Cleanup bell and expert delivery evidence

Keep the normal scheduler idle throughout managed cleanup, including vendor visits and later withdrawal batches. Use the validated Expert Delivery list for both hand-in eligibility and surplus seal checks. Missing or inconsistent rows still hold discard and log the reason.

## Steward cleanup fixes

Record expert-delivery evidence on either successful completion path before closing the list. Steward-managed cleanup can process approved stacks above the ordinary hard vendor stack cutoff. Exact source checks, protection, Demo mode and final companion approval still apply.

## Collected surplus discard

Added an optional final discard stage to the full cleanup pass. Only nonmarketable surplus gear with a verified collection copy can qualify. A completed in-game GC inspection must offer no seals, and the item must have no NPC sale value or desynthesis support. The option defaults off and follows log-only, Demo mode, gearset, keep and other protection rules.

# Workflow settings navigation fix

Show Workflow presets as a top-level AutoRetainer settings page. The previous nested path collided with the existing Retainers page and was omitted by the settings tree. Open `/autoretainer settings` and click Workflow presets directly in the left sidebar.

# Workflow presets

Add configurable normal-run workflow presets, a bell selector and `/autoretainer preset <name>`. Stock AutoDuty uses the selected preset through its existing enable command. Custom passes preserve Steward protections, keep an immutable run selection and avoid repeating non-venture visits. Update Steward for restricted workflow support.

## Retainer visit planning

Use per-retainer bag observations and current carried stock to skip idle retainer visits. Explicit market inspection remains available.

## Glamour collection

During a Steward collection sweep, ask about each retainer's inventory before opening that retainer.

## 4.6.3.31

The bell toolbar groups quick actions under Ventures, Storage, Market, Glamour and Disposal. Use the arrow beside each icon for options. Market, glamour and scoped disposal require the updated Steward companion.

## 4.6.3.30

Use compact icon buttons for the new manual bell actions, with hover tooltips matching the existing retainer toolbar.

## 4.6.3.29

Support the Steward manual bell controls. Check that the bell and scheduler are idle, close the list on request, and verify the interaction has ended before starting separate storage or disposal work. The inspection route opens the dresser for cleanup without entrusting outfits.

## 4.6.3.28

Quick Ventures beside Quick Entrust collects and assigns ventures once for the selected retainers using their existing venture settings. For manual bell visits, set both bell access actions under Advanced / Expert Settings to Disable AutoRetainer. Use Enable AutoRetainer at the bell for a full run.

## 4.6.3.27

Acknowledge completion of the scheduler run captured when Steward closes the bell for collection. Finish only the same character and enable revision, after all tasks, transactions and control leases are clear. Never stop a newly enabled run or clear another plugin suppression; preserve configured completion preferences and venture waiting.

## 4.6.3.26

Add a companion-requested entrust-only follow-up using existing native plans and the existing entrust executor. Skip manual-item retainers and manual/unassigned plans. Do not run disposal, market, ventures or collection postprocessing in this pass; retain final per-slot protections.

## 4.6.3.25

Exclude items with zero or unavailable NPC sale value from managed vendor withdrawal planning and final sale permission. Explain the hold in disposal previews while preserving eligible GC/desynthesis routes. Prevent unsellable items such as Eternity Cake from being submitted and then timing out waiting for an impossible inventory reduction. Preserve native executors and strict acknowledgement checks.

## 4.6.3.24

Accept desynthesis output reusing the fully consumed single item's source slot when the exact source-item aggregate loss is confirmed. Wait for native busy state to finish before acknowledgement. Keep strict source-slot handling for other actions and partial stacks; missing counts, unexpected losses and expired submissions remain review holds. Add regression cases matching the observed mansion-wall failures and log confirmed desynthesis acknowledgements.

## 4.6.3.23

Add safe standalone operation when Steward is absent, disconnected or unavailable: continue native entrust/retrieval, ventures and gil while pausing all disposal, automated market and glamour work. Gate fresh/unregistered profiles and final native submission paths as well as optional postprocessors. Keep uncertain transaction holds. Manual-items retainers, including Skaenwyda, now use the existing venture path when due, preserving the five-minute wait, gil withdrawal, item exclusions and strategy throttle.

## 4.6.3.22

Preflight unique-item entrust conflicts against live retainer contents. Report and skip an already-owned unique item before submitting a game command, then continue with other items. Preserve ordinary duplicate stacking and the native entrust executor. Apply the same eligibility check to companion overflow.

## 4.6.3.21

Make AutoRetainer the sole storage-routing authority with read-only live plan eligibility for Steward overflow and one-time migration of the currency/nonmarketable role into AutoRetainer settings. Preserve native entrust execution and protection checks. Prepared managed cleanup plans can select explicitly permitted non-equipment categories through Steward; retain native methods and stack limits, and explain stack-limit holds in previews.

Add exact source-slot, aggregate quantity, busy-state and elapsed-time diagnostics for rejected disposal acknowledgements. The 11:06 desynthesis of Goatskin Cesti succeeded according to the player but failed acknowledgement; this diagnostic change does not relax validation or claim to fix that failure.

Fix batch cleanup stopping after GC when desynthesis is locked. Share the quest-aware desynthesis eligibility check between companion routing and the existing vendor queue, so an item cannot be routed to selling and simultaneously reserved for unavailable desynthesis. Preserve item approvals and no-progress stops. Add unlock/method/level routing regressions. Full native rerun remains pending.

Add optional Steward full-cleanup coordination using existing retainer postprocessing, GC delivery, desynthesis, vendor actions and configured bell-return travel. The explicit cycle respects enabled methods and exclusions, enforces GC-first routing, counts confirmed transfers/disposals, and stops on no progress, interruptions, remaining candidates or seal capacity. It never resumes after reload and does not start from enabling Steward. Require a home-world, idle, non-demo start and configured return travel for GC. Managed vendor selection skips gil-only retainers. Native acceptance of the complete batched loop remains pending.

Fix GC reward identity matching for multiword item names. Compare the full displayed and expected names with only outer padding trimmed; the previous code removed internal spaces from the displayed name alone. The 09:31 UTC diagnostic run on 4.6.3.16 confirmed unchanged inventory, allowed permission and a 63 ms approval age, with only dialog matching failing. Add regression checks for Boots of the Divine Hero, missing/incorrect names and substring rejection; log observed reward text on a mismatch. Full in-game delivery acceptance remains pending.

Fix the Steward GC approval guard reading the hidden supply list after the reward modal opens. Keep the captured item approval and recheck its inventory fingerprint, character, current permission, expiry and matching reward (or owned HQ confirmation). AutoRetainer still selects and delivers items. Capture approval only when a selection is submitted, and ignore closed/invisible confirmation addons when selecting the next item. Preserve one-shot delivery and inventory acknowledgement checks. The 2026-10-27 diagnostic run showed item 8240 selected at 09:06:55 UTC and rejected 47 ms later solely because the list reader returned zero rows; no delivery was submitted. Regression checks cover missing/mismatched reward identity, changed inventory/quality/quantity, revoked permission, expiry and HQ dialog ownership. Native acceptance of the corrected flow remains pending.

Add diagnostic logging for Steward-managed GC delivery: record selected items and inventory sources, the individual confirmation-check inputs on rejection, and observed delivery acknowledgements. Keep all existing approval, confirmation and acknowledgement checks. This diagnostic release does not claim to fix the reported GC confirmation stop; in-game evidence is still needed.

Fix severe update stalls after adding the first inherited protection to a Steward cleanup plan. Resolve the current local/global protection union without serializing the prepared equipment candidate lists on every read. Preserve live scalar settings, demo mode, raw plan access and ordinary upstream inheritance. Regression coverage includes adding/removing protections, every settings field, unchanged inputs and bounded allocation with 22,766 candidates. Native performance acceptance remains pending.

Check entrust category/duplicate matches before consulting Steward, retaining policy checks at candidate selection, command submission and numeric confirmation. Before a companion-requested armoire or dresser visit, close the bell through the existing AutoRetainer handler and wait for it to release. Continue using upstream travel and storage workflows. Original identity, navigation, enabled methods and demo mode remain unchanged. In-game speed and collection acceptance remain pending.

Fix the Steward collection sweep stalling at the retainer list: reuse AutoRetainerâ€™s existing decoded retainer list and selector instead of converting a native byte span to text. Log retainer selection steps. Publish the previously tested companion storage/gil-only boundaries, optional strategy coordination, GC-first disposal priority and shared demo-mode guard for GC delivery, desynthesis and selling. Native retainer selection remains unchanged. Original plugin identity and upstream functionality are preserved. In-game collection acceptance remains pending.

Steward decision-review integration: optional collection sweep reuses existing retainer postprocessing; read-only disposal selection shares the original hard-list predicate and enabled methods. Original identity, recoloured icon, workflows and protocol-6 safety gates remain unchanged. Paired Steward update intended for log-only decision validation; native execution acceptance remains pending.

Protocol 6 storage preview: optional companion-owned overflow pass reuses bell/retainer/postprocess workflows and native entrust command. Exact per-item Store bridge, unique/space guards and destination acknowledgements retain pending review on uncertainty. Original identity, icon and existing functionality remain unchanged. Native acceptance pending.

Repeated safety review: protocol 5 and an independent synchronous policy ledger replace the incorrect assumption that EzConfig writes propagate disk failures. Managed NPC/retainer sales, desynthesis and armoire storage journal before submission and require exact acknowledgement; remaining jobs wait. Ordinary config imports cannot remove ownership. Review/detach reject backlogged work. Withdrawal binds retainer/HQ and pause managers retain pending transaction guards. Original identity and workflows remain. Native acceptance and safe cross-zone collection refresh are still pending.
