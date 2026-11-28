# Milestone 30K final report

Milestone 30K started from the developer's 30I–30J checkpoint `b91e70d`. The production arena now uses four contextual controls. The same athlete, ball, rule, selection and timing systems handle the new attacks and defensive actions. Review the [exact changed files](MILESTONE_30K_FILES.txt), [Game View evidence](Evidence/Milestone30K/) and [manual Test Lab guide](MILESTONE_30K_MANUAL_TEST_GUIDE.md).

The developer approved the HUD, shooting, stealing, blocking and defensive work for now. The subsequent polish replaces the original forward fake described below with a continuous rear-loaded lateral motion that works during protected movement. The original fake measurements and images remain the checkpoint history. [Current fake behavior and verification](MILESTONE_30K_FAKE_POLISH.md)

## Controls

| Position | Attack | Defense |
| --- | --- | --- |
| Upper right, red | SHOOT | FOUL |
| Middle left, green | PASS | STEAL |
| Lower left, gold | FAKE | BLOCK |
| Lower right, blue | SPRINT | SPRINT |

The joystick stays at lower left. Shoot on release after charging. An upward swipe that starts on SHOOT cancels the normal charge and accesses the existing lob pass. Tap PASS for dry, hold for wet, or drag PASS for directional selection. Tap the joystick center to switch using the same selection policy as C. Pause > Controls includes Press/Zone and touch Normal/Skip/High selection. Human-team possession remains attack when a teammate controls the ball. The pass and shot buttons are disabled for an off-ball selection.

Keyboard bindings remain WASD/arrows, Shift, Space, B, E, C, L, G, Z, Escape, Q+Space, R+Space, Q+B, Left Alt aim and numpad aim. New bindings are J for fake, K for block and H for the contact challenge. F uses the new reach. [Complete touch, keyboard and gamepad mappings](CONTEXTUAL_MOBILE_GAMEPLAY_CONTROLS.md)

## Attacking

- **Implemented and verified, awaiting personal visual approval.** The procedural pump uses the approved rig and the rear-loaded throw pose. It extends the elbow partway, rotates the upper arm and chest together, articulates the wrist and raises the torso with eggbeater support. BallController moves the owned ball from the evaluated palm. The advancing fixture measured 0.000 m grip error, 0.33 m elbow travel, 80° upper-arm change, 26° chest change and 0.23 m lift during the sampled drive. The closest sampled ball-to-head-joint distance was 0.58 m.
- **Implemented and verified, awaiting personal visual approval.** Repeated J holds retained possession. A deliberate shot followed the current fake pose and produced one powerful release. A deliberate pass followed the fake and produced one human pass release. The short catch-and-shoot fixture caught the prior pass and accepted an immediate intentional shot using the compact throw path.
- **Implemented and verified in a staged case.** The standard keeper reacted to credible preparation while the ball remained held. Higher patience tuning observed the same action without committing in that fixture. A field defender committed once in the one-player coverage fixture. These cues change readiness and positioning. Real flight still determines contact, deflection and scoring.
- **Implemented and verified in a staged case.** The lateral variant adjusts the throwing pose and evaluated launch point with aim and sideways movement. The staged 32° off-axis quick shot used 0.70 lean and retained the intended direction. The existing charge ramp, quick, full-power, Skip, High and lob pass paths remain available. Skip and High received source review in this milestone. [Animation source and transitions](ADVANCED_SHOOTING_AND_PUMP_FAKES.md)

## Defending

- **Implemented and verified.** STEAL reaches toward the current ball. The exposed fixture transferred ownership after palm contact. The shielded fixture kept the original owner. Facing, possession age, field eligibility and the keeper's station protection apply.
- **Implemented and verified, awaiting personal visual approval.** Holding BLOCK raises one arm with eggbeater support and a limited hold. The fixture drove a short incoming shot segment through the evaluated hand and registered a deflection. Releasing lowered the arm. The same elevated lane passed without hand deflection after recovery. Ordinary physical body contact remains available.
- **Implemented and verified for an ordinary foul.** FOUL starts a short near-side torso challenge. The fixture captured MatchRules awarding the ordinary free throw and attributing the push to the defender. Existing advantage and penalty logic remain connected. The G hold still covers the separate off-ball hold and exclusion path. The 30K fixture did not exercise those consequences.
- **Implemented and verified for center marking and near-lane contact.** The center marker kept the center-forward assignment and shifted the target 2.08 m when the carrier changed flanks. The near-lane defender physically intercepted a short dry pass. The bounded team-level steering path is implemented. It did not assign a new interceptor in the successful near-lane fixture, so verification of a contested pass requiring that swim remains open. [Defense and rule integration](ADVANCED_DEFENSIVE_INTELLIGENCE.md)

## Verification and review

**Implemented and verified on Windows Editor.** The four controls rendered in both modes with the same positions at 894 × 497. Editor 1920 × 1080 and 2400 × 1080 checks used simulated notches and insets and found no overlapping targets or escaped safe-area bounds. Three independent uGUI pointer IDs exercised movement, sprint and charge concurrently. A held SHOOT did not become FOUL or release a shot after the ownership change. Sprint continued. The upward swipe produced one lob and a joystick center tap switched athletes. The keyboard fixtures exercised J, K, H, F, Space and B. Phone ergonomics and physical touch remain pending.

Fourteen focused cases passed across the milestone. The tests used isolated production-arena Game View fixtures, Input System keyboard events, uGUI pointer raycasts and controlled ball/athlete staging. The block probe uses near-term injected flight after an authorized launch to repeat the same lane. No full match or real-profile hub session ran. The fake's editable source is C# and all original Blender sources remain intact. Personal visual acceptance, Android performance and deeper balance remain pending.

Unity 6000.6.7f1 finished in saved Edit Mode. Boot is the normal Play entry. The final current Console had zero errors and zero warnings. Setup repeated byte-for-byte, with one Canvas, one EventSystem and 14 configured athletes. Arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and the real profile SHA-256 matched their starting values. No verification remained active. Git was used for read-only inspection.

[Technical diagnostics and known limits](MILESTONE_30K_DIAGNOSTIC_REPORT.md) · [Manual Test Lab menu paths](MILESTONE_30K_MANUAL_TEST_GUIDE.md)

