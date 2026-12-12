# Milestone 33A.7A.2 production animation and recovery

## Checkpoint and scope

Started from clean main at a512a516e1682df8ef0d0efba66ea12b93f61abc. A read-only query of the remote main ref returned the same commit. Verified in Unity 6000.6.7f1 on Windows. WPS Athlete 002 remains the shared production athlete. The FBX, prefab, Blender source, garment, cap, competition ball, scene and scene GUID are unchanged. The ball measured 0.220 m in diameter and 0.450 kg in the production fixture.

## Implemented

- Loose-ball acquisition now checks fitted reach for both the explicit command and automatic recovery. It uses the physics root, the latest shoulder configuration projected into that root frame, the available arm length and the authored scoop contact. The near part of the throwing side is accessible. A reach across the torso needs forward clearance. AI can face the actual loose ball during pursuit. The opening AI racer can follow a displaced ball, and opening claims use the same continuous gather. The ball remains the sole ownership authority.
- The shared stroke pass reads left and right upper-arm directions from the current clip and distributes their asymmetry over the spine, chest, upper chest and clavicles. The neck counter-rotates and the head retains most of its forward sightline. Live rigs, Studio and ceremonial swimming evaluate this pass before the final correctives. The arms retain most of their authored recovery and pull orientation.
- Horizontal flutter trims outward femur heading after the existing blend. It preserves each kick's vertical component and leaves upright eggbeater to its independent leg driver.
- Prematch keeps the exact WPSDeckWalk already used by Studio. It adjusts the route-driven gait blend and reduces procedural neck and head turns during movement. Clone hands retain the calibrated articulation.
- The entry route reads each rendered deck's top, holds the fitted sole against it during planted preparation, and blends that support out after liftoff. The existing feet-first jump lands outside the field rope and uses a deeper underwater passage before resurfacing. Delays vary by lane within the original sequence budget.

## Presentation paths

| Environment | Actual pose owner |
| --- | --- |
| Studio | Shared prefab and Humanoid, clocked by a manual PlayableGraph using catalog clips. Hand, leg, stroke and ball demonstrations run on the preview actor. The ball is illustrative. |
| Practice Pool | Shared fitted animator override and RiggedSwimmerVisual with the real ball, a practice match context, local drills and fewer active swimmers. |
| Quick Match human, AI and keeper | Same fitted controller and all three scene pose switches as Practice Pool. Motors use Rigidbody interpolation. Gameplay roles supply different action requests and viewing context. The final ball grip owns the physical sphere through BallController. AI gaze, keeper save and receiving states intentionally differ from a quiet practice drill. |
| Tunnel, deck and jump | Presentation copies of the same mesh and Humanoid. Manual clip sampling follows route distance for walking. Deck IK resolves contact. Entry blends the existing full-body Action into crawl. |
| Warm-up | Same presentation copies, manually evaluated with the calibrated solver and the shared stroke pass. Its multiple practice balls belong to the ceremony. |
| Bench and substitutions | Bench copies use their own seated and reaction graph, with the shared corrective calibration. Substitutions use the prematch actor class on rule-controlled routes. |
| Replay | Sampled final transforms and blend-shape weights on render-only copies. |
| Test Lab | Existing menu fixtures include both production-based tests and older standalone preview assets. The milestone's runtime checks use the normal Boot routes. |

Live fallback hands run at 175, live rig at 180, correctives at 190 and replay sampling at 310. The ceremony samples its graph, then resolves leg, hand and stroke presentation before its manually scheduled corrective evaluation. No separate scene-specific animator was found for the current production behavior. The actionable production discontinuity reproduced here was a legitimate distance claim triggering an anatomically invalid backward gather. The 33A.7A.1 fixed-step carry interpolation and wrist blend were already present in Quick Match and Practice Pool.

## Verified production fixtures

The Quick Match run reached 14 shared fitted starters and both keepers. A direct rear claim at 0.47 m was allowed in the baseline and reached a 147.04-degree upper-arm step. After the reach check it was denied and the maximum was 1.25 degrees over that sample. The rear diagonal and automatic opponent rear claims were denied. Direct front, throwing-side lateral and automatic opponent front pickup succeeded. The exact cross-body lateral command was denied. At pickup the accepted front and side claims maintained the physical ball's position in that frame. The fixture then released a real charged shot. It returned to the lobby and verified identical profile and backup hashes.

| Quick Match sample | Before | After |
| --- | ---: | ---: |
| Maximum upper-arm step, 60 FPS hold | 0.71 degrees | 0.54 degrees |
| Maximum upper-arm step, 60 FPS turn | 7.28 degrees | 5.45 degrees |
| Maximum upper-arm step, 60 FPS fake | 20.56 degrees | 20.21 degrees |
| Median crawl knee width | 0.349 m | 0.328 m |
| Median crawl ankle width | 0.451 m | 0.408 m |
| Crawl alternating vertical foot range | 0.563 m | 0.566 m |
| Median confirmed 6 m/s sprint knee / ankle width | No matched sample | 0.329 m / 0.411 m |
| Median upright ankle width | 0.573 m | 0.573 m |

The 30 FPS hold maximum moved from 7.98 to 5.83 degrees. Larger steps still appear around transitions and fast fake drives. The nominal sprint segments of the composite comparison stayed near 4 m/s. Separate production cycles confirmed 4 m/s crawl and 6 m/s sprint with continuous alternating kick. The sequences contain active turns and transitions. They do not establish complete elimination of the developer's intermittent lag. The rear three-quarter renders show the revised upper-body motion. No per-vertex trapezius study was used to certify anatomical appearance. Developer review of neck participation and remaining forearm, toe and armpit detail is open.

## Isolated anatomical candidate

The committed Assets/Wps33A7A1Trial.fbx reproduces the **Curvature** trial. The fresh Unity sample matched its historical Walking, Sitting, Eggbeater and Block readings to five decimal places. The earlier **Surface** trial produced the 0.45639 sitting minimum. The committed copy returned 0.37753 against the production 0.18333 and also reduced seated compression observations from 1,063 to zero. Walking still fell from 0.50864 to 0.47669. The visible fold persists in the archived render. The candidate remains isolated, with a valid Humanoid Avatar, 9,660 imported vertices, 13,044 body triangles, 66 skin bones, 68 shapes and 28,139,992 bytes reported by Unity. The production mesh is preserved.

The candidate is referenced by the isolated verification utility. Its editable staged Blend was absent. The source recipe is Tools/Art/FitAthleteJointWeights.py plus sampled Studio bind, bone matrices and shape weights under Temp/Wps33A7A1. Recreating it from today’s clips and pose drivers can produce different samples. A byte-identical Blender rebuild was not established. Preserve this FBX and the original source until a complete reproducible candidate improves both walking and the residual hip/shoulder appearance.

## Performance and limits

The 180-frame fourteen-athlete windows had 16.83 / 21.76 ms median / 95th-percentile before and 8.80 / 9.70 ms after. Median frame allocations were 11,612 and 11,269 bytes. Animator marker medians were 0.965 and 0.493 ms. The windows covered different possession, scene settling and render pacing, so they are descriptive snapshots. Android performance remains open. Runtime changes use existing transforms and scalar reach checks. The expensive mesh bakes appear only in verification.

The developer previously approved the Practice Pool direction provisionally. Fresh approval of this milestone is pending. Refer to the manual guide, evidence index and changed-file manifest for reproducing the checks. The evidence cleanup proposal preserves historical content and recommends review before deletion.


## Prematch and progression verification

The simulated production sequence finished both formations with all 14 measured water contacts, 16 reserve actors and a peak of 10 ceremonial balls. The latest geometry recording advanced at normal speed during entry. Other intro portions could run at accelerated test speed. An earlier full sequence used normal pacing. Both led to live Quick Match and a profile-safe return to the lobby.

The green renderer top is Y 0.70 m. The baseline launch root was already near that height at the worst foot samples despite a serialized 0.62 m tuning value elsewhere. Posed feet dropped as the clip extended across the lip. After the new clearance solve, minimum sampled deck gap moved from ?141.8 to ?25.5 mm. Some residual sole contact remains. The side-rope metric changed from 33 overlapping slot-frame samples to zero with a 150.7 mm minimum vertex clearance. This is a sampled geometric test against the central side floats, using the saved 55 mm rope radius. It does not establish continuous swept triangle clearance under every camera angle. Same-team launch gaps use 0.12?0.27 s across 1.16 s, with a separate small side offset. Splashes still trigger at the first measured sole crossing.

## Additional verified gameplay

- Practice Pool accepted the routed keyboard front pickup after the swimmer nudged the ball forward. The relative-speed recovery was needed because the loose sphere was matching swim speed and stayed slightly beyond the old 1.20 m broadphase. The fresh suite covered sprint, orbit, zoom, simulated touch, fake, realistic shot, pass and return pass, receiving, block, keeper drill, pause, reset, exit and re-entry. The steal attempt returned OutOfRange.
- The Quick Match moving fixture staged loose balls behind athletes already moving at 4 and 6 m/s. Both initial claims were rejected. The physical ball was acquired after the swimmer turned back. The staged automatic opponent test rejected a rear ball and acquired a front ball. A detailed moving contested matrix and natural opponent offense remain open.
- The Quick Match action suite verified 3.4 m and 8.5 m human dry passes, a 6.2 m tactical AI pass, a receiving quick shot, three shot charges, fake-to-shot, cancellation, a legal steal and the center wet entry into a backhand. The separate replay fixture verified goal scoring, a staged physical keeper deflection, 63 replay frames and sampled right-hand phalanx chains.
- Ordinary free throw and penalty fixtures completed. The both-side corner test verified the 2 m marks, eligible taker and 18 s award, then exercised simulated pass and release-to-water controls. The first corner attempt sampled a button before it was available. The passing test initially placed the ball relative to an unclamped player start. Both verification fixtures now use the actual action readiness or motor position.
- The Studio trial cycled 16 preview moves with the isolated FBX. The existing common production prefab remains available in normal Studio. Manual controls, goalkeeper contact and substitution-specific animation deserve review in the developer session.

## Disposition

| Status | Work |
| --- | --- |
| Implemented | Shared production swim girdle and hand transitions, prone alignment, geometry-based surface acquisition, paced takeoff clearance, under-rope entry and bounded timing variation. |
| Verified | Normal Boot, live shared fourteen-player scope, profile-safe return, six Edit Mode tests, moving rear recovery, isolated trial import and sampled both-team prematch clearance. |
| Partially completed | Some live wrist and forearm transitions, persistent small deck penetration and the full requested game-action and camera matrix. |
| Failed | Curvature still regresses walking triangle area and shows a residual visual hip fold. Production anatomy integration remains gated. |
| Deferred | Localized hip/shoulder volume and surface reconstruction, a dedicated toe and trapezius mesh study, full defensive AI and substitution regressions, immediate fake-to-pass and mobile hardware validation. |
| Awaiting developer approval | Final visual quality, new entry and swimming movement, any future anatomical integration, and historical removal candidates. |

See the [manual test guide](MILESTONE_33A7A2_MANUAL_TEST_GUIDE.md), [evidence index](Evidence/Milestone33A7A2/README.md), [evidence audit](EVIDENCE_STORAGE_AND_CLEANUP_REVIEW.md) and [changed-file manifest](MILESTONE_33A7A2_FILES.txt).

## Final Editor and preservation

Strict compilation passed with zero C# compiler warnings or errors. All six Edit Mode tests passed before changes and after final runtime changes. The Editor Console event log retained Unity environment dependency errors for graphics API mask 2099200 → 2361344. The log grouped ten occurrences and ten continuation lines. The focused gameplay suites reported no new gameplay-script exception during their successful reruns.

Unity is in saved Edit Mode on OlympicMatchArena, with Boot.unity as the normal Play entry. The arena GUID is 5c4d3741df6b7f54e8cfd34d391d78d1. The profile-safe fixtures matched the real profile and backup hashes. The arena, shared athlete assets, original Blend and Meshy sources, Android configuration and old-plan.md were preserved. HEAD remains a512a516e1682df8ef0d0efba66ea12b93f61abc. No Git writes occurred.

The workspace retains eight final images, four short videos and numerical and textual evidence for this milestone. The whole-tree inventory and recommendations are in the evidence storage review. [Execution status](Evidence/Milestone33A7A2/Verification-status.txt)
