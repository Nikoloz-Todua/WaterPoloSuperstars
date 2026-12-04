# Milestone 33A.3 checkpoint report

**Partial.** The body-specific Meshy rig improves relaxed shoulder contours and removes the obvious thigh spikes. Stroke recovery still folds the axilla in several frames. The candidate also needs a production solution for the fixed curl Unity applies to its fingers. The Task A gate remains open. Task B recoloring, cap and MainLobby controls are pending that gate.

## Starting checkpoint and implemented work

Started from clean HEAD `6eff6c37fd424502310f7f7b5e2e478906433a83`, **Milestone 33A.2 - Partial character deformation and animation refinement checkpoint**. The 33A.2 prefab, seven baked kit looks, fitted cap and scalp morph, wrist-aligned editable Actions and diagnostic fixtures were already present. The linked 33A.2 final report was absent. The new work is isolated to an editable Blend, anatomy FBX, Avatar, prefab and Editor review scene for athlete 002.

- Directly bound the approved 1.90 m source A-pose mesh to fitted clavicles, arm, wrist, finger and leg landmarks on the 66-bone hierarchy. Geometry, original face, hair, gray garment silhouette and UVs carry across the bind. The candidate has no separate briefs renderer. The historical briefs and cap assets remain available.
- Replaced coordinate-only arm assignment below the axilla with connected-region anchoring. The old base sampler mixed arm weights into 28 torso or leg vertices and torso weights into five arm vertices below 1.32 m. The old forced rest fit and shoulder/clavicle transition caused the enlarged trap and collapsed shoulder appearance in retargeted poses. Lighting made the discontinuities more visible. The earlier edge constraint also skipped all but the last neighbor.
- Kept up to four normalized weights. Added eight bounded local shoulder shapes baked from Unity pose transforms with dual-quaternion target deltas. Unity evaluates conventional skinning and the existing directional corrective driver. The driver's setup now permits a stand-alone visual rig.
- Preserved the 22 production Humanoid mappings, the 66 named paths and separate manual finger transforms. The Avatar validates in Unity. The candidate does not yet have a tested match-side adapter to the rest-matrix-checked production attachment path. Raw clip wrist bend remains around 115–117° in swim and sprint. The existing free-stroke probe caps that angle at 19°. The neutral-digit probe corrects 106.7° of spurious cumulative curl for the comparison. It is local to the harness. [Detailed diagnostics](MILESTONE_33A3_DIAGNOSTIC_REPORT.md)

## Verified in Windows Unity 6000.6.7f1

The final isolated comparison sampled 264 poses across 555 advancing Editor frames. Clips covered Deck Stand, Deck Walk, Bench Seated Relaxed, Vertical Thrust, Eggbeater, Freestyle, Sprint, Pass, Shoot, Block and Save. Controlled lateral and overhead poses supplement the raised-keeper clip. The source and both rigs used the same material and comparison cameras. Separate subjects were rendered per tile. Full cycles were sampled at 12 phases.

Worst sampled triangles below 35% of their own bind area dropped from 15/678 and 18/634 to 6/649 and 8/601 in stand. In freestyle the candidate reached 33/649 and 33/601 against 33/678 and 27/634 previously. Sprint reached 32/649 and 27/601 against 33/678 and 20/634. The silhouette shows the largest remaining folds in forward reach and recovery. Bind neighborhoods differ and the area statistic does not certify mesh volume, intersection or contact.

Standalone clips establish a baseline for Avatar playback. Live swimming, sprinting, ball possession, passing, shooting, fake, steal, goalkeeper contact and actual charge/release were not verified on the rebuilt candidate. Production gameplay and the roster were preserved. Android profiling and developer visual approval are pending.

## Equipment and navigation

Original gray is the only color freshly verified on the rebuilt candidate. 33A.2's Navy, Red, White, Black, Stripes, Two Tone and Wave assets remain historical as do its fitted cap and cap number. This checkpoint adds no synchronized team-kit choices, green kit, updated cap fit or MainLobby navigation. The reusable Character Studio and Practice Pool plan records the pending integration. The exact current Editor path is **Tools > Water Polo > Test Lab > Next-Generation Athletes > Anatomical Pilot > Open Rig Review**. [Manual controls](MILESTONE_33A3_MANUAL_TEST_GUIDE.md) · [Preview design](ATHLETE_CUSTOMIZATION_PREVIEW_ARCHITECTURE.md)

## Performance comparison

| Isolated un-capped Editor sample | 33A.2 | 33A.3 |
| --- | ---: | ---: |
| Body triangles with integrated garment | 13,044 | 13,044 |
| Active skinned renderers / shared materials | 1 / 1 | 1 / 1 |
| Runtime memory for referenced textures | 18,513,216 bytes | 18,513,216 bytes |
| Rig bones | 66 | 66 |
| Body blend shapes | 10 | 8 |
| Median / p95 frame interval | 3.11 / 5.81 ms | 3.58 / 7.07 ms |

These are 120-frame Windows Editor samples with manual animation evaluation and diagnostic overhead. They do not isolate corrective cost or represent a target device budget. The integrated garment is part of the continuous triangulated body. Its own triangle subtotal and the reduction relative to separate replacement briefs were not measured in this run. In the historical 33A.2 inventory, the cap shell had 2,262 triangles and the number carrier 192, yielding 15,498 equipped triangles. The 33A.3 build is body-only. [Editor performance trace](Evidence/Milestone33A3/windows-editor-render-cost.csv)

## Evidence

- Original, prior and candidate shoulder comparison, and full-body standing. [Three-way comparison](Evidence/Milestone33A3/Source-Previous-Candidate-Shoulders.png) · [Standing Game View](Evidence/Milestone33A3/Candidate-GameView-Stand.png)
- Controlled raised-arm poses, goalkeeper elevation and wrist detail. [Lateral and overhead](Evidence/Milestone33A3/Candidate-Lateral-And-Overhead.png) · [Keeper and wrists](Evidence/Milestone33A3/Candidate-Keeper-And-Wrist.png)
- Sequential clip samples. [Freestyle](Evidence/Milestone33A3/WaterPoloFreestyle-Cycle.png) · [Opposite side](Evidence/Milestone33A3/WaterPoloFreestyle-Opposite-Cycle.png) · [Sprint](Evidence/Milestone33A3/WaterPoloSprint-Cycle.png) · [Standalone Shoot clip](Evidence/Milestone33A3/Shoot-Cycle.png)
- Raw measurements and shoulder bake inputs. [Bind audit](Evidence/Milestone33A3/anatomical-bind.json) · [Motion samples](Evidence/Milestone33A3/unity-sampled-motion.csv) · [Finger motion](Evidence/Milestone33A3/unity-finger-motion.csv) · [Digit local bind](Evidence/Milestone33A3/unity-digit-local-bind.csv) · [Pose matrices](Evidence/Milestone33A3/unity-candidate-deformation.csv)

## Editor and preservation

Project and verification code compiled. Final live Console showed zero errors and zero warnings. The connector history retains six errors from an early verifier reading non-readable mesh index arrays, fixed by querying index counts. It also recorded Windows code-integrity warnings from blocked Burst JIT cache DLLs during reload. The final advancing run added no errors or warnings.

Unity is in saved `OlympicMatchArena.unity` Edit Mode with `Assets/Scenes/Boot.unity` set as normal Play entry and temporary auto-tick disabled. Arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509` match the start. Real profile and backup SHA-256 fingerprints match. Read-only Git comparison confirms the tracked original Meshy assets, historical blends and Actions, Boot scene, arena, and `old-plan.md` remained intact. No Git writes occurred. [Exact changed paths](MILESTONE_33A3_FILES.txt)

## Proposed commit message

```text
Milestone 33A.3: checkpoint the body-specific 002 rig and deformation evidence

Bind the original clothed Meshy surface to fitted joints on the
66-bone hierarchy. Isolate arm weights by connected source topology
and generate Unity-calibrated shoulder volume correctives.

Import a separate Humanoid review prefab and record standing, raised
arms, freestyle, sprint, shooting and wrist evidence. Document the
remaining axilla folds, fixed digit curl and match attachment gap.
Keep the preview and redesigned kit behind the anatomy gate.
```
