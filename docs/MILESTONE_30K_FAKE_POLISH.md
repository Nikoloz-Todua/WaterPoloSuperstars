# Milestone 30K fake polish

The developer approved the 30K HUD, shooting, stealing, blocking and defensive work. This pass is limited to the fake pose, input lifetime, and movement while faking.

The previous code cleared the held command as soon as manual swimming exceeded 0.6 m/s or sprint became active. J only submitted its key-down event, so keeping it depressed could not resume the fake. The earlier test repeated while stationary and missed that path. A separate early return in ball-leading control withheld the gather when the fake started during an existing dribble.

## Current behavior

- **Keyboard.** Tap J for one lateral cycle or hold it to repeat through movement and aim changes. Releasing a sustained hold starts recovery from its current position. A fresh press is required after cancellation.
- **Mobile.** Tap or hold the existing gold FAKE button. A separate joystick touch can move the athlete. The initiating touch owns the action until release, cancellation or loss. Pause, match-state changes and loss of possession also clear the fake.
- **Movement.** The existing protected carry controls provide forward, backward, sideways and diagonal travel. Aim can turn the swimmer in either direction. Fake has priority over Sprint through the movement and its short settle. A fake starting during ball-leading uses the normal gather. Sprint uses its ordinary path when the fake ends. A deliberate shot or pass takes control from the current fake pose.
- **Pose.** The right hand moves sideways from the rear-loaded region toward the athlete's own right, then comes closer to the head. Two-bone IK changes elbow flexion and moves the upper arm and forearm together. A small shoulder turn and torso lean follow the lateral reach while the existing eggbeater and free hand support the swimmer. The body rises into the load and settles slightly inward. The rear-loaded cycle uses the rendered body frame, and the head tracks near that heading.
- **Ball and anticipation.** BallController places the owned ball from the final palm after the pose. Shooting and passing keep the existing physical release and authority. The existing field and goalkeeper readiness checks use the raised, lateral preparation cue, with diminishing response to repeated movements.

## Files in this polish

- `Assets/Editor/Milestone30BPreview.cs` keeps the existing close Test Lab camera on the moving swimmer.
- `Assets/Scripts/Gameplay/BallController.cs`, `BallInteractionInput.cs`, `GameplayActionButton.cs`, `SwimmerCombatActions.cs` and `SwimmerMotor.cs` handle gather, input lifetime and protected propulsion.
- `Assets/Scripts/WaterVisuals/WaterPoloThrowPose.cs` defines the editable lateral pose on the production rig.
- `Tools/Verification/Milestone30KFakePolishVerification.cs` stages the focused checks.
- `docs/MILESTONE_30K_FAKE_POLISH.md`, `docs/MILESTONE_30K_FINAL_REPORT.md`, `docs/ADVANCED_SHOOTING_AND_PUMP_FAKES.md`, `docs/CONTEXTUAL_MOBILE_GAMEPLAY_CONTROLS.md` and `plan.md` record behavior and verification.
- `docs/Evidence/Milestone30KFakePolish/Lateral-Fake-Sequence.jpg` shows the paired inward and outward poses at two body headings.

## Verification

Open **Tools > Water Polo > Test Lab > Shooting and Passing > Professional Pump Fake**. The same fixture supports the single tap, the continuous hold, movement, turns, and deliberate Space or B follow-up. The close camera follows the swimmer. Use normal aim, or hold Left Alt with movement keys to turn in place. Use J or the gold touch control to start a fake.

In advancing Windows Editor play, the new focused probe held J for 6.65 seconds across forward, backward, left, right and diagonal travel, plus turns in both directions. It measured 270° of turning in one direction and 180° in the other. A short tap completed one gesture. A released hold stopped and settled. Holding Sprint during a fake stayed in protected carry. Ordinary Sprint still led the ball, and starting a fake while moving gathered it.

| Rendered measurement | Result |
| --- | ---: |
| Body-relative lateral ball travel | 0.270 m |
| Body-relative fore/aft range | 0.085 m |
| Minimum clearance of the whole ball behind the body-forward plane through the head | 0.199 m |
| Minimum clearance of the whole ball behind the actual head-facing plane | 0.082 m |
| Maximum difference between rendered ball center and evaluated palm grip | 0.000 m |
| Elbow angle range | 93° to 149° |

The probe used a simulated Input System touchscreen. One finger held FAKE while another moved the joystick. Ended and Canceled cleared the fake. One intentional shot took the current lateral pose into the release queue, and one pass released under human authority. Losing possession canceled immediately, and reacquiring it during the same key hold required a fresh press to restart. Separate short fixtures confirmed that the keeper and a nearby defender still react to credible held preparation. The more patient keeper stayed disciplined in that fixture.

This is a Windows Editor result. Physical Android touch, device interruption behavior, and personal visual acceptance remain open. No full match ran. [Rendered phase pairs](Evidence/Milestone30KFakePolish/Lateral-Fake-Sequence.jpg)

The arena asset and original right-hand rig were preserved. Unity was left in clean Edit Mode with Boot as the Play entry. The current Console had zero errors and warnings. The arena GUID, scene data hash and real profile hash matched the start of this polish. No verification process remained active.
