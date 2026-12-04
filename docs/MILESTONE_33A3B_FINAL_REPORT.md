# Milestone 33A.3B final report

**The Athlete Studio and isolated native candidate are usable.** Dynamic shoulder work improved several frames while localized forward axilla folds remain. Developer approval covers the inspected 33A.3 front A-pose and original garment silhouette. Animated anatomy, cap and kit are ready for personal review.

## Starting state and anatomy

Starting HEAD was `6eff6c37fd424502310f7f7b5e2e478906433a83`. The working tree already held the partial 33A.3 candidate, documentation, comparison assets and the existing stand-alone corrective-driver change. The exact starting status is in the live handoff. The approved view came from the 33A.3 **Anatomical Rig Review** scene and **Anatomical Pilot.prefab**, built from `NextGenerationPilot_33A3.blend`. The Studio uses the separate `Studio Athlete.prefab` and `NextGenerationPilot_33A3B.blend`. [Starting inventory](MILESTONE_33A3B_LIVE_HANDOFF.md)

Blender compared all 6,524 vertices and the mesh connectivity, UVs and skin weights of the two body meshes. Positions and UV deltas are zero and topology and weights match exactly. The eye, face, scalp, torso, shoulder proportions and original suit are preserved at bind. Six of the existing eight movement shapes received local edge-length correction up to 16 mm using that rig's sampled Unity transforms. Both lowered targets were kept. A head-only corrective acts when the cap is worn. [Body comparison](Evidence/Milestone33A3B/Anatomy-Approved-Bind-Comparison.png) · [Mesh equality](Evidence/Milestone33A3B/baseline-surface-match.json)

Unity comparison sampled six phases of freestyle and sprint from each side, plus standing, block and save. Standing compression counts matched 6/649 and 8/601 for the left and right neighborhoods. The freestyle peaks improved from 33/649 and 29/601 to 32/649 and 24/601. In sprint the peak counts remained 32/649 and 26/601 with improvements at other sampled phases. The peak is measured separately per side. Some forward reach and recovery poses retain visible folds and local compression, and intersection mapping across the full animation set remains open. The previous thigh spikes did not recur in the sampled cycles. [Freestyle](Evidence/Milestone33A3B/Anatomy-Freestyle-Comparison.png) · [Sprint](Evidence/Milestone33A3B/Anatomy-Sprint-Comparison.png) · [Motion measurements](Evidence/Milestone33A3B/anatomy-runtime-poses.csv)

## Hands

The fixed phalanx rotation occurs during ordinary evaluation of the production clips on the native Humanoid Avatar, with the Animator controller and procedural grip absent in the comparison. The same approximately 34.5° proximal index offset appears across raw stand, swim, sprint and block samples. The earlier unmapped and mapped trials show the problem is in applying the legacy evaluated hand pose to this bind. The exact internal Humanoid contribution within Unity has not been isolated further.

The candidate prefab now provides legacy-action-specific bind-relative hand poses. Its right proximal index offset drops to 3.5° in standing and 2.1° in swim/sprint. Stroke wrist bend stays at or below about 19°, and selected open keeper/block previews clamp about 89° to 48°. Authored mode passes finger animation through. The existing match visual solver still owns the procedural presentation of ball grip and keeps physical authority in `BallController`. [Runtime samples](Evidence/Milestone33A3B/anatomy-runtime-poses.csv) · [Wrist view](Evidence/Milestone33A3B/Studio-Wrist-Close.png)

## Kit and cap

The body has the original continuous garment and no briefs overlay. A source-UV two-channel coverage and side-stripe mask is sampled by a URP lit material. An albedo gate protects nearby skin and the source shading stays visible. The six swatches were rendered, including unmodified gray, and the navy/white stripe was inspected. Close views show faint residual source seam traces on the patterned garment. One in-memory team draft updated two compatible instances while they shared one skin material. There is no claim that other athlete atlases fit this mask. [Gray](Evidence/Milestone33A3B/Kit-Gray.png) · [Blue](Evidence/Milestone33A3B/Kit-Blue.png) · [Red](Evidence/Milestone33A3B/Kit-Red.png) · [Green](Evidence/Milestone33A3B/Kit-Green.png) · [White](Evidence/Milestone33A3B/Kit-White.png) · [Black](Evidence/Milestone33A3B/Kit-Black.png) · [Side stripe](Evidence/Milestone33A3B/Kit-Side-Stripe.png)

The new crown follows the actual skull, clears the brow and uses separately fitted guards and a continuous under-chin strap. Front, side and rear views show the new fit. Small exposed edges from the source ear remain visible near the guard transition. The print carrier uses the existing atlas. The displayed 7 and the atlas selection for 12 were verified. Cap-off hides the shell and print and restores the original hair. Blue, white and red goalkeeper caps were rendered. [Front](Evidence/Milestone33A3B/Cap-Blue-Front.png) · [Side and number](Evidence/Milestone33A3B/Cap-Blue-Side.png) · [Rear](Evidence/Milestone33A3B/Cap-Blue-Rear.png) · [White](Evidence/Milestone33A3B/Cap-White.png) · [Goalkeeper](Evidence/Milestone33A3B/Cap-Keeper-Red.png) · [Cap off](Evidence/Milestone33A3B/Cap-Off.png)

## Studio and gameplay

Play from **Boot > Team > Athlete Studio**. Mouse or touch drag changes yaw and pitch. Wheel or pinch zooms. Full, Upper, Cap, Hands and Suit frame inspection regions, and Reset restores the front view. The kit rows change colors immediately. Solid/Side Stripe selects the design, Cap On/Off changes equipment and Reset Kit restores the default. X, Escape and the existing gamepad Back return to Team.

All sixteen movement controls advanced. Standing, Walking, Sitting, Eggbeater, Swimming, Sprint, Block, Goalkeeper, Jump and Celebrate use actual clips. Shoot, Pass, Receive, Possession, Fake and Steal use the existing pose solver in the dry stage, with the production ball visual instead of match simulation. Play, Pause, Replay and 1×, ½× and ¼× change only the stage clock. The architecture leaves a separate practice context for real water and physics in 33A.5. [Navigation](Evidence/Milestone33A3B/Team-Navigation.png) · [Standing](Evidence/Milestone33A3B/Studio-Standing.png) · [Rear swim](Evidence/Milestone33A3B/Studio-Swimming-Rear.png) · [Shoulder close](Evidence/Milestone33A3B/Studio-Shoulder-Close.png) · [Shoot pose](Evidence/Milestone33A3B/Studio-Shooting-Pose.png)

The same prefab was mounted in profile-free disposable arena fixtures on the original visual driver and physical swimmer. Pickup and charged possession passed. Grip-to-ball and evaluated shot-origin differences were both below the displayed 0.0001 m precision. One real shot and one real pass released through the existing ball authority. Normal swim reached 3.80 m/s, sprint visual blend passed 1.0 and the motor traveled 0.84 m in the short sample. Lateral fake retained ownership and a swept steal succeeded. The opposing candidate goalkeeper responded to a high shot and deflected it with no goal. These tests do not certify all contact, replay, cinematic or substitution cases. [Grip and movement trace](Evidence/Milestone33A3B/live-grip-and-movement.txt) · [Live possession](Evidence/Milestone33A3B/Live-Candidate-Possession.png) · [Sprint](Evidence/Milestone33A3B/Live-Candidate-Sprint.png) · [Fake and steal trace](Evidence/Milestone33A3B/live-fake-and-steal.txt) · [Live steal](Evidence/Milestone33A3B/Live-Candidate-Steal.png) · [Keeper trace](Evidence/Milestone33A3B/live-keeper.txt) · [Live keeper](Evidence/Milestone33A3B/Live-Candidate-Keeper.png)

Three open/close cycles through mouse and Escape released the preview camera, athlete and render target. The pointer, wheel and simulated two-touch pinch reached the viewport. A 2340 × 1080 Game View with simulated cutouts checked safe bounds for 50 controls, CanvasRenderers, overlap and text wrapping. After Studio exit the normal Play route launched Division 1 with fourteen usual starters and no preview objects using a temporary in-memory profile. [UI trace](Evidence/Milestone33A3B/studio-verification.txt) · [Landscape Game View](Evidence/Milestone33A3B/Studio-Landscape-2340x1080.png) · [Normal match transition](Evidence/Milestone33A3B/normal-match-transition.txt)

## Performance

The body has 13,044 triangles and contains the original integrated garment. The cap has 2,960 triangles, and its number carrier adds 128 for 16,132 equipped triangles. The prefab has 66 bones, three skinned renderers, four shared materials, eight shoulder shapes and a cap-only scalp shape. Corrective-target count for shoulder movement stayed constant. The Windows Editor sample used an 832 × 640 render target of approximately 6.39 MB. Over 120 frames, median/p95 frame interval was 2.24/3.23 ms and median/p95 manual Animator evaluation was 54.3/80.0 µs. Corrective CPU and GPU preview cost were not individually isolated. No Android hardware test was performed. [Performance trace](Evidence/Milestone33A3B/studio-performance.txt)

## Preservation and handoff

Both C# and the garment forward shader were verified in the Editor. The early failed shader build was corrected and all retained rendered evidence uses the corrected shader. The current Console has zero errors and warnings. The session history also contains Windows code-integrity warnings for Burst JIT cache DLLs during recompilation. The saved MainLobby changed by the Studio catalog reference. The production arena keeps GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`. The real profile and backup hashes matched the start. The existing roster, original source assets, 33A.3 baseline and prior Blender work, historical Actions and `old-plan.md` were preserved. No Git writes occurred.

Unity finished in saved OlympicMatchArena Edit Mode with Boot configured and temporary auto-tick off. See the current Console snapshot in the live handoff. Remaining items are visual acceptance, localized axilla refinement, device profiling, broader animation coverage and future practice-pool and persistent team-kit work. Stop here before 33A.4 and leave the duplicate unique-athlete inputs unresolved. [Exact files](MILESTONE_33A3B_FILES.txt) · [Manual guide](MILESTONE_33A3B_MANUAL_TEST_GUIDE.md) · [Architecture](ATHLETE_STUDIO_ARCHITECTURE.md)

## Proposed commit message

```text
Add Athlete Studio and preserve the approved 002 anatomy

Derive the Studio candidate from the approved A-pose and original
integrated garment. Refine dynamic shoulder targets and repair
legacy hand poses with scoped bind-relative presentation.

Add GPU garment masking, shared team-kit drafts, a fitted numbered
cap and live MainLobby inspection with input and playback controls.

Verify the candidate in profile-free gameplay fixtures, verify
Studio lifecycle and landscape layout, and document remaining
deformation and mobile review limits.
```
