# Milestone 33A.5C.3 live handoff

Started on `main` at `68043de27c8138db120eb678737d0db92bc5200d`. All 62 files in the 33A.5C.2 manifest are existing uncommitted work and form the starting implementation. Passing and receiving are approved to continue. The developer requests palm-down keeper control at the water, professional shooting including a ball-side preparation, and progressive faking with fatigue and recovery. Unity is pinned to `6000.6.7f1`. Git operations remain read-only.

Implementation order is keeper contact, standard and low-possession shooting, live release verification, then progressive fake and stamina. Keep the production ball, match authority, shared athlete, save data, replay and original art. Developer visual approval for this milestone remains pending.

## Task A live checkpoint

- Reproduced the prior underhand keeper in isolated Quick Match. The revised grip used the existing wider fitted hand. Both keepers measured palm normal Y below −0.96 at roughly 12 mm above the float center, retained contact and distributed once through the existing pass.
- Reviewed Snyder's overarm sequence, measured vertical thrust in trained athletes, and the overhead 2018 World Cup supplemental shot from load through ball acceleration. The overhead footage informs sequencing and horizontal separation, while the coaching and thrust references supply elbow and leg cues. The November 2026 rulebook §8.2.10 governs full submersion when tackled or used to avoid a tackle. The new hip load guides the ball briefly at the surface, without a ball-derived force. [Coaching](https://la84.s3.amazonaws.com/assets/LA84WaterPolo_2021.pdf#page=24) · [Thrust](https://www.mdpi.com/1660-4601/18/5/2587) · [Competition video S1](https://www.mdpi.com/2076-3417/12/3/1298#supplementary) · [November rules, page 235](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf#page=235)
- Compact, medium, full and the wet hip variant each launched once in normal Quick Match, from the evaluated ball center to 0.001 mm measurement precision and at the power commanded by the existing charge. The full-depth load reached an approximately 123° elbow angle, followed by approximately 150° at release. The target and solver share the original calibrated hand.

## Task B implementation

The existing lateral fake now reads one local effort state advanced with the stamina physics step. The controlled motion retains the original cycle. Higher effort widens the arm sweep and adds shoulder turn, scull and treading support. Extra effort drops during fatigue and builds again while held. Releasing input keeps local fatigue. Stamina costs are applied once by SwimmerStamina and share its existing value. The existing HUD remains sufficient for review with the new movement and stamina response.

## Final verification

- Both keeper holds, the field scoop and all four shot preparations passed on the saved arena. The new shooting fixtures captured the launch and advancing frames of physical separation. Existing dry and AI passing, catch-to-shot, sprint gather, wet centre entry, backhand and the swept keeper deflection passed.
- The live fake's measured sweep increased from about 0.396 m to 0.565 m. The 30, 60 and variable pacing cases reached the first aggressive window near 3.0 s and rebuilt past the tested threshold near 7.1 s while held. Rapid retaps retained fatigue, and low stamina limited aggression. Pause, keyboard J, the mobile action route, fake-to-pass, fake-to-shot and a legal steal passed.
- Studio pointer, speed, pause and replay controls and scored-ball broadcast replay passed. Isolated Quick Match and capture runs returned to MainLobby with the real save and backup intact. Boot remains the normal Play entry. Unity is in saved Edit Mode. No Git writes occurred.
- Elevated views retain some armpit folding, and one existing AI pass briefly reached 2.85 mm of sampled fingertip intrusion. Developer visual review and Android device testing are open. The rejected hip and thigh anatomy, defence, water, Practice Pool, equipment, land and future roster work remain in the active plan. Stop for developer review. [Report](MILESTONE_33A5C3_FINAL_REPORT.md) · [Manual guide](MILESTONE_33A5C3_MANUAL_TEST_GUIDE.md) · [Evidence](Evidence/Milestone33A5C3/) · [Exact changed files](MILESTONE_33A5C3_FILES.txt)
