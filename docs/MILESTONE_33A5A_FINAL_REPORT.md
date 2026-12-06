# Milestone 33A.5A hip deformation

The shared WPS Athlete 002 now has a pose-driven corrective for each hip. This report records the implementation and the measured changes. The rendered comparisons are ready for developer sign-off.

## Production assets

| Asset | Project path |
| --- | --- |
| Editable mesh, shape keys and 66-bone armature | `SourceAssets/Athletes/WPS_Athlete_002/Blender/NextGenerationPilot_33A4C.blend` |
| Imported production mesh and Humanoid rig | `Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/StudioAthleteArticulation.fbx` |
| Shared Studio and arena prefab | `Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab` |
| Runtime pose driver | `Assets/Scripts/WaterVisuals/AthleteLegPresentation.cs` |

The new keys are `Articulation_LeftUpperLeg_5` and `Articulation_RightUpperLeg_5`, continuing the existing upper-leg series. Their displacement is concentrated just below the swimwear hem, with a taper over the adjacent glute and upper thigh. The garment is part of the original skinned body surface, so the hem and skin move together with their original UVs and kit mask. The Blender export checked the bind vertices, skin weights and previous shape coordinates against their pre-edit values. The prefab, scene and importer metadata retained their existing GUIDs.

## Flexion and fit

The pelvis-relative forward femur angle is evaluated independently for each leg in the existing late visual pass. The initial 90° threshold was checked against 32 samples per pose and a 45–115° sweep at 1° intervals. Sitting reached 87.51°, while the aquatic poses reached 65.33–67.32°. The baseline sweep found one severely compressed triangle at 50°, five at 55° and eight at 60°. The runtime weight is therefore zero through 52°, ramps with a smoothstep and reaches full strength at 90°. Both ends of the ramp have zero slope. In the sweep, the left corrective measured 0% at 52°, 0.20% at 53°, 11.43% at 60°, 99.80% at 89° and 100% at 90°.

The fitter used 76 sampled poses and conventional pelvis-to-thigh skinning as its baseline. A diagnostic localized weight redistribution at the predominantly pelvis-weighted hem increased the peak count of severely compressed triangles in the fitter's seated subset from 8 to 18. Dual-quaternion skinning in the same diagnostic increased peak stretched triangles from 4 to 45. The source thigh heads are already inside the hip at approximately ±119 mm from center, 30 mm in depth and 967 mm above the bind floor. Relocating them would change the knee path. The production mesh retains the inspected joint placement and weights, and uses the localized displacement as a separate correction. [Fitter diagnostics](Evidence/Milestone33A5A/fit-analysis.json)

## Pose evidence

Each sheet uses the same pose phase, camera and kit in its before and after rows. Columns show side 90°, rear three-quarter 145°, rear 180° and the opposite rear three-quarter 215°. Sitting and Standing use the clip midpoint. Aquatic poses use the deepest sampled phase. The sweep uses the side camera. [Standing](Evidence/Milestone33A5A/Standing.png) · [Flexion sweep](Evidence/Milestone33A5A/Flexion-Sweep.png)

The Unity area check compares each triangle in the sampled hip region with its bind area. “Compressed” counts triangles below 35% of bind area and “stretched” counts triangles above 200%. Counts are the peak across frames for each pose. They describe distortion on the skin and garment surface.

| Studio pose | Max forward flexion | Max new weight | Compressed before → after | Stretched before → after |
| --- | ---: | ---: | ---: | ---: |
| [Sitting](Evidence/Milestone33A5A/Sitting.png) | 87.51° | 98.77% | 9 → 11 | 5 → 6 |
| [Eggbeater](Evidence/Milestone33A5A/Eggbeater.png) | 67.32° | 35.64% | 15 → 13 | 3 → 3 |
| [Possession](Evidence/Milestone33A5A/Possession.png) | 65.33° | 28.28% | 11 → 13 | 3 → 2 |
| [Receive](Evidence/Milestone33A5A/Receive.png) | 67.32° | 35.66% | 15 → 13 | 3 → 3 |
| [Pass](Evidence/Milestone33A5A/Pass.png) | 67.32° | 35.66% | 15 → 13 | 3 → 3 |
| [Shoot](Evidence/Milestone33A5A/Shoot.png) | 67.32° | 35.66% | 15 → 13 | 3 → 3 |

In Sitting the minimum area increased from 10.77% to 16.44% of bind area across the sampled cycle while peak counts rose. At 90° in the synthetic sweep, the compressed count rose from 11 to 16. At 105° it fell from 36 to 27. The measurements and images include these tradeoffs for sign-off. [Before trace](Evidence/Milestone33A5A/Before-pose-samples.csv) · [After trace](Evidence/Milestone33A5A/After-pose-samples.csv)

## Game and motion verification

- All 66 sampled bone transforms matched across nine Studio poses, including knees, ankles and feet. Baked body vertices also matched at six-decimal precision in Standing, Swimming and Sprint. The new weights stayed at zero throughout those three motions. [Motion verification](Evidence/Milestone33A5A/Motion-verification.txt)
- Normal Boot > Play > Quick Match loaded the updated shared mesh on all 14 starters. After Skip Intro and the opening possession, live play showed 46.25% weight on one corrective. The check exercised W swimming, Shift sprint and return to MainLobby using a memory profile. The real profile and backup hashes matched before and after. [Live match](Evidence/Milestone33A5A/Quick-Match.png) · [Match verification](Evidence/Milestone33A5A/Quick-Match-verification.txt)
- The production validator passed all three build scenes, the shared prefab and valid Humanoid Avatar, and 16 Studio moves. Unity 6000.6.7f1 strict compilation passed. The current Console showed zero errors and zero warnings. Unity is in saved Edit Mode with Boot as the normal Play entry. Verification ran in the Windows Editor.

Work started from a clean `main` at `c81dc37b552241276abbec9fabdf10c8f3eca3c8`. No Git writes or backup copies were made. Ball handling is deferred. [Manual test guide](MILESTONE_33A5A_MANUAL_TEST_GUIDE.md) · [Changed-file manifest](MILESTONE_33A5A_FILES.txt)
