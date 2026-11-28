# Milestone 30K diagnostic report

## Architecture

- The arena uses the existing Canvas, safe-area layout, EventSystem and left joystick. Four saved uGUI buttons own pointers independently. Their actions change on authoritative possession state, clearing the old input first. Set pieces use the existing rules.
- `SwimmerCombatActions` provides bounded action timelines with no separate possession owner. `WaterPoloThrowPose` edits the existing evaluated rig. `BallController` owns catches, steals, trajectory, physical deflections and releases. `MatchRules` evaluates reported contact and advantage. `PrototypeTeamTactics` keeps team-level defensive choices and assignments.
- The block tests seed a short flight segment after a real shot is released. The overlap comes from the rendered blocking palm and actual advancing ball position. The sample uses a fixed palm at its last evaluated pose during each physical check.
- Production athlete meshes, the 66-bone rig, swimwear and freestyle sources were preserved. No new player stat or settings progression system was introduced.

## Findings

- The initial safe-area capture put the lower-left button close to the lip. The saved layout raises that button, maintains spacing with the green button and increases label size.
- Initial high-patience keeper tuning still committed in the same geometry. The threshold range now distinguishes standard versus high-patience behavior in the short fixture.
- The initial catch verifier captured the wrong player before auto-selection settled. It now addresses the staged receiver and observes physical ownership before pressing Space.
- The reach pose now refines the evaluated palm toward the contact after opening the wrist. The push remains subject to close distance, facing and field contact. Existing G hold is still the separate action for involvement away from the carrier.
- Press and Zone use the same center pairing cache. The former can shift toward the entry flank. The latter keeps goal-side leverage. The interception steer now continues through the approach, up to the physical receiving gate.
- The first push probe checked phase after the opponent could already complete its free throw. The final probe observed the actual MatchRules `Ordinary` push event. A shielded reach kept the owner.
- The initial interception fixture passed within 0.16 m of the evaluated palm and the nominal hand station still missed. The existing swept catch path now checks the actual field defender's palm with a 35 mm pad, retaining chronological selection and the original field, facing and ball-speed gates. The near-lane fixture intercepted after this change. Team steering had no separate assignment in that fixture.
- A resized Game View could drop the laboratory's synthetic T key. The hold-cancellation probe now changes possession through the real ball acquisition API. T remains the manual scenario command.

## Limits and recovery

Personal motion approval and Android touch, performance and lifecycle checks remain open. Dedicated coverage of penalty advantage, off-ball exclusions, all player approach angles and goalkeeper difficulty balance is outside the verification sample. The edited code uses the existing keeper and rule tuning, without a standalone attributes or difficulty model. A standalone authored Blender Action was unnecessary because the production two-bone pose path supplies editable parameters. No Blender files were changed.

The seven evidence images show rendered Windows Game View frames. The pump, fake-to-shot and block sheets sample the advancing animations. Keeper commitment and general defense balance need personal review. The current Console at the final Edit Mode check had zero errors and zero warnings. Earlier transient script compilation diagnostics remain in the local tool history. The per-run logs are under `Logs/Milestone30K`.

Use the human-approved `b91e70d` checkpoint for recovery and the [exact file list](MILESTONE_30K_FILES.txt) for scope. The production scene has the same asset identity. The repeatable setup menu is **Tools > Water Polo > Arena > Set Up Contextual Gameplay Controls**. Use the [Test Lab guide](MILESTONE_30K_MANUAL_TEST_GUIDE.md) to reproduce individual outcomes. Restore Boot with **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** after direct arena inspection.

