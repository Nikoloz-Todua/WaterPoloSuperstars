# Athlete 002 lower-body deformation

## Current production workflow

Athlete 002's integrated body drives the production roster and Athlete Studio through the same prefab. The active 33A.5A.1 FBX uses a 217-vertex pelvis-to-thigh weight transfer and two crossfading hip contour keys per side. See the current report for the retained channels, sampled stress limits and visual review steps. [Current report](MILESTONE_33A5A1_FINAL_REPORT.md) · [Structural diagnostics](HIP_DEFORMATION_STRUCTURAL_DIAGNOSTICS.md) · [Production athlete](PRODUCTION_ATHLETE_ARCHITECTURE.md)

To reproduce the 33A.5A.1 fit, capture the original 33A.5A Studio rig through `AthleteStructuralHipVerification.Before`. Use Blender 5.2 with that editable baseline and run `Tools/Art/FitAthleteStructuralHip.py -- --candidate`. The fitter reads the captured Unity skin frames and stages the Blend and FBX under `Temp/Wps33A5A1`. The exact mesh, shared prefab and retuned shape profile are documented in the handoff. Earlier Studio prefab names and menu paths below document prior checkpoints.

## 33A.4C seated and aquatic flexion

Deep flexion concentrates the visible crease across the pelvis-to-femur weight transition. Disabling the morphs still reproduces the hinge shape. The fitted joint itself remains at the measured 33A.4B center. The selected variant fairs the deformed gluteal-to-hamstring contour, then projects newly compressed or stretched triangles toward the measured baseline area before baking the local targets. The rig, bind points, weights, topology, UVs and integrated garment are preserved. The knee and foot pose systems retain their existing tracks and cadence.

To rebuild the variant, execute `Tools/Art/FitAthleteArticulation.py` from `NextGenerationPilot_33A4B.blend` in Blender 5.2. It reads the compressed Unity baseline skin matrices, shape weights and joint rotations in `docs/Evidence/Milestone33A4C/` and writes the separate 33A.4C Blender file, FBX and corrective pose profile. Rebind in saved Unity Edit Mode using **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**. Use new local regions and Unity calibration when fitting an additional body. [Evidence](Evidence/Milestone33A4C/) · [Manual guide](MILESTONE_33A4C_MANUAL_TEST_GUIDE.md)

## 33A.4B dynamic fit

The Studio catalog now mounts `Studio Athlete 33A4B.prefab` and `StudioAthleteDynamic.fbx`. `NextGenerationPilot_33A4B.blend` adds body-specific shape keys to the 33A.4 editable source. The bind mesh, original garment, UVs, original skin weights and joint frames are carried forward. The existing 33A.4 fit described below is the preserved baseline.

The visible seated hinge combines a wide pelvis-to-femur blend and compression under deep flexion. The current femoral centers sit inside the fitted hip at ±0.119 m lateral and 0.967 m above the model base. The new fit uses the same pivots. It changes the surface transition under load, with separate targets for narrow seated flexion and wide alternating tread. The rear patch distributes the gluteal-to-hamstring contour over the existing continuous mesh. The anterior patch permits crease compression while the medial saddle is protected. The garment follows the same vertices. Targets are synthesized offline from measured Unity rotations with limited neighboring displacement. Pose weights fade out in relaxed standing. [Matched Unity captures](Evidence/Milestone33A4B/) · [Propulsion](AQUATIC_PROPULSION_AND_ELEVATION.md)

To reproduce the variant, open `SourceAssets/Athletes/WPS_Athlete_002/Blender/NextGenerationPilot_33A4.blend` with Blender 5.2 and execute `Tools/Art/RefineAthleteDynamicAnatomy.py` in background Python. It uses the recorded 33A.4 pose matrices, shape weights and joint quaternions in `docs/Evidence/Milestone33A4B/`. It writes the separate Blender and FBX variants and `Tools/Art/Athlete002DynamicCorrectives.json`. Use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio** in saved Edit Mode to import the targets and rebuild the binding. Fit another body from its own rig landmarks, garment UVs and evaluated motion. The leg motion and interpolator can be shared after each individual fit.

## 33A.4 baseline

`NextGenerationPilot_33A4.blend` derives from the approved 33A.3B editable Studio source. The model and prefab have separate paths from the checkpoint. Blender confirmed equality of all 6,524 bind positions, polygon indices, UVs, 66 bone bind frames, existing shapes and both cap meshes. All 2,183 audited internal hip edges belong to two polygons. The source surface runs continuously across the original suit and adjacent skin. The old asset and its material mask remain available. [Source audit](Evidence/Milestone33A4/Lower-body-source-audit.json)

## Pelvis, knees and surface

The old bind used height and side-of-body thresholds. Under hip flexion and abduction, the pelvis and rotating thigh drove adjacent gluteal and medial vertices with sharply different leverage. Unity linear skinning stretched the tissue across the weight boundary. The weights-only run isolates this contribution using the same clips and bone poses. The legs had no significant sampled opposite-thigh influence below 0.80 m. The visually apparent gaps corresponded to sharp folded or stretched regions on the continuous surface. Self-intersection and lighting seams can still occur. [Matched diagnostic data](MILESTONE_33A4_DIAGNOSTIC_REPORT.md)

The localized fit distributes pelvis and thigh influence across a broader transition that follows the rear crease and inner saddle. A left–right mix is allowed only within the central saddle transition above 0.80 m. Each knee uses a wider blend based on the fitted leg axis centered at its original knee joint. The femur is approximately 0.442 m, the shin 0.440 m, and both knees remain at 0.527 m in bind. The existing ankle, toe and lower calf weights are blended back below the knee. The fit keeps four or fewer normalized influences and changes 884 vertices. Upper-body and equipment weight inputs are preserved.

Two sparse seated hip shapes recover some volume lost by linear blending at deep forward flexion. They use blend-shape deltas derived from a Unity-seated sample with dual-quaternion skinning as the target. The existing shoulder and scalp shapes remain byte-equivalent in Blender. At runtime the hip shapes ramp on as each femur comes forward relative to the pelvis, and fade with outward abduction. Their weights reach zero in the approved stand and ordinary walk. The seated pose still shows a compressed crease, and the weights-only run trades rear fullness for fewer stretched triangles. The correction moves the original garment and surrounding surface together.

## Aquatic posing

`AthleteLegPresentation` caches segment and dorsal axes from the fitted mesh's bind data. The upright two-joint solve uses actual femur and shin lengths. A mostly horizontal ankle sweep and forward/outward knee pole set the leg path. The other leg runs half a cycle apart. The ankle rolls and plantarflexes within the resolved knee plane. During studio block and save, a continuous press envelope extends the legs and returns to the tread. Live pilot press strength comes from the existing visual driver. This component moves only visual bones and drives the two hip shape weights.

Dry Jump keeps the authored hip and knee trajectory. A candidate-only ankle pitch curve uses the fitted shin and foot frames during the tuck, thrust and recovery. Standing, walking and sitting keep their original skeletal animation. The production fallback keeps its existing live path. The pilot's normal and sprint flutter use the shared authored cycle and a fitted foot frame. [Swimming motion details](PROFESSIONAL_SWIMMING_BIOMECHANICS.md)

The broad hip and knee transitions and seated deltas are specific to this body. Future athletes need their own measured pivots, weights, UV alignment and validation. The joint-axis solve and cycle can be reused after each body fit. There are no runtime mesh copies or per-frame vertex operations.

## Rebuild

Run `Tools/Art/RefineAthleteLowerBody.py` in Blender 5.2 against `NextGenerationPilot_33A3B.blend` with `-- --write`. The script reads `docs/Evidence/Milestone33A4/Before-skin-matrices.csv` from the unmodified Studio playback and exports a separate FBX and editable rig. Run again with `-- --audit` to compare preserved data. In saved Unity Edit Mode use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**.
