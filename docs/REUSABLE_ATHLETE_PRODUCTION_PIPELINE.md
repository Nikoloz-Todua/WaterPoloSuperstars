# Reusable athlete production pipeline

## Current 33A.4D authoring entry

Use the original Meshy source and the fitted body's editable Blender source. Export body, masks, cap and printing together for the fitted appearance. Athlete 002's active source is `NextGenerationPilot_33A4C.blend`. Its current body export is `StudioAthleteArticulation.fbx`, and the current shared Unity definition is `WPS Athlete 002.prefab`. The existing saved prefab connection updates both the arena and the Studio. Use **Tools > Water Polo > Development > Rebuild Athlete 002 and Studio Binding** after an intentional compatible export. The comparison scenes and rejected generated variants described below are historical. [Production architecture](PRODUCTION_ATHLETE_ARCHITECTURE.md)

## Inputs and build

Treat each original Meshy FBX and its same-stem PBR companions as read-only. Place candidate files together beneath their stable source directory in `SourceAssets/Athletes`. `InspectAthleteSources.py` recursively enumerates each candidate, resolves companions and fingerprints them. This catches identical exports with different folder IDs as well as one-off scale errors. It measures the original export before placing a temporary, normalized display copy in the gallery.

```powershell
$blenderExe = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
& $blenderExe -b --python-exit-code 1 --python Tools/Art/InspectAthleteSources.py
& $blenderExe -b --python-exit-code 1 --python Tools/Art/PrepareNextGenerationAthlete.py -- --render
```

The second command uses `Tools/Art/Athlete002Fit.json`. Its landmarks describe the right and left chains by mirroring local X in metres after normalization. Measure ground, facing, shoulder, elbow, wrist, finger axis, hip, knee, ankle, toe and suit bounds from the actual candidate. Fit template assumptions are calibrated to 002. Other bodies can start with `--fit path/to/fit.json` and need their own landmark, arm separation, UV and headgear review. Run the authoring commands outside Unity Play Mode. They overwrite generated working outputs for the selected ID, so save reviewed Blender edits to a separate artist copy before regenerating. Original exports and existing Blender libraries remain separate.

The authoring tool samples the same production 66-bone rig seed as the existing Atlas pipeline, converts the pilot from its A-pose into the production T-pose, fits hands to the finger branches, fits the legs to the established knee and foot frames, and assigns up to four normalized influences. Upper-body correction combines segment fitting with an inverse weighted pose transform and localized axilla relaxation. The fit preserves the original UV surface, the face and cap-off hairstyle. The working .blend stores an editable rig, body, two-region briefs, cap, number carrier and hidden original mesh. The report records dimensions, vertex and triangle counts, degenerate faces, weight normalization and data-map ranges.

In Unity, use **Tools > Water Polo > Test Lab > Next-Generation Athletes > Build Pilot Assets** in saved Edit Mode. This imports the interchange FBX with exposed hierarchy and no animation payload, prepares the pilot URP materials and texture overrides, checks resolved paths and rest matrices against the existing equipped preview rig, and writes `Balanced Pilot.prefab`. The first run creates the test scene. Following runs reuse its saved layout and the created material assets. The avatar comes from the same production Animator as the original. No build list change is needed for the Editor-only Test Lab.

## Rig fit decision

002 was normalized to 1.90 m and fitted into the existing length class. Keeping exact bind frames lets the pilot use the original Humanoid Avatar, masks, manual finger joints, crawl overlays, foot placement and physical palm contacts. The raw 002 mesh would fail alignment if attached directly. The 22-channel Humanoid map and the complete named hierarchy serve different needs. The manual finger and palm paths remain on actual transforms. The skeleton has 66 bones, while the pilot body assigns nonzero weights to 50 transform groups.

For a noticeably shorter or taller body, maintain compatible names and hierarchy while fitting joint lengths in that body's working rig. Generate and validate its own Humanoid Avatar with the same mappings. The current renderer transplant explicitly rejects different rest matrices in Edit Mode. A body-specific rig therefore needs a new prefab that owns its compatible Avatar, plus independent procedural basis, waterline, rooted contact, keeper reach, collision and replay validation. The new Unity binding tool is reusable for exact-bind models. A body-specific Avatar generator and automatic fitting for every size class remain future work.

## Identity and ownership boundary

`AthleteAppearance` is a local asset with a stable **source body ID**, physical height, equipped body asset, shared skin and kit assets, and optional portrait. For this pilot, face and buzz cut are baked into the source body's geometry and UVs. Future appearance variants can reference a separate face/head and hair piece or alternate scalp without changing the identity of a game athlete. The fit recipe governs equipment separately from the kit materials. The compatible Avatar is supplied by the target prefab's production Animator. The existing `HubCatalog.AthleteDefinition` already carries collection identity, portrait and gameplay ratings. A future card edition and owned instance can reference stable identity and appearance IDs while sharing one render asset. No catalog, save, rating, ownership, card or backend change was needed for this pilot.

## Repeatable review gate

1. Run the source inventory. Resolve orientation, multi-mesh inputs, duplicate files, texture correspondence, desired height and landmark differences before authoring.
2. Check the generated Blender head, shoulder, hand, leg, garment and cap from front, rear and side. Review hands and closed fabric borders closely, including a cap-off render.
3. Build the Unity prefab. Bone path or bind discrepancies must be resolved upstream. Match skin data-map import to the intended URP color space.
4. Run the old/new comparison, swimming, grip, fake/steal, keeper and short-match Test Lab scenarios. Inspect actual moving frames and run the production deck, bench, entry and exit poses with those structures before approving an appearance.
5. Certify each stage of the rollout separately. Preserve the original player rig and source art and record Windows samples independently of Android profiling.

[Per-athlete fit notes and duplicate export finding](ATHLETE_SOURCE_INVENTORY.md) · [Equipment pipeline](CUSTOMIZABLE_SWIMWEAR_AND_CAP_PIPELINE.md) · [Animation coverage](NEXT_GENERATION_ATHLETE_ANIMATION_COMPATIBILITY.md)
# Milestone 33A.2 pilot addendum

The developer selected the source-fitted swimsuit silhouette. For this pilot, identify the integrated garment on each new source atlas before considering separate equipment. Calibrate the body and garment regions independently. Use the measured Unity shoulder samples and free-swim wrist landmarks to validate each fit. The original 33A and 33A.1 workflows below remain part of the production history and keep the alternate equipment available.

[Integrated garment workflow](INTEGRATED_SWIMWEAR_CUSTOMIZATION_PIPELINE.md) · [Shoulder and wrist workflow](ATHLETE_SHOULDER_AND_WRIST_DEFORMATION.md)

## Milestone 33A.3 body-specific bind experiment

`Tools/Art/RebuildPilotAnatomicalRig.py` starts from the original 002 acquisition. Its body stays in the calibrated A-pose with the original gray garment and atlas. The 66-bone hierarchy keeps its names while the clavicle, elbow, wrist, digit and leg positions follow that source. Connectivity below the axilla prevents hand and thigh weights from crossing the spatial gap. Optional `--poses docs/Evidence/Milestone33A3/unity-candidate-deformation.csv` generates bounded shoulder blend shapes from the captured Unity transforms. The independent Avatar copies the production Humanoid map. Build the review prefab via **Tools > Water Polo > Test Lab > Next-Generation Athletes > Anatomical Pilot > Build Isolated Rig Candidate**.

The old exact-rest renderer transplant applies to 33A.2 and earlier. The native bind needs a separate, verified attachment integration for the production motor, ball, keepers, replay and presentation. Review the remaining dynamic folds and digit retarget offsets before expanding scope. Each future athlete needs its own anatomical landmarks and connectivity, garment UV and scalp calibration. [33A.3 findings and limits](MILESTONE_33A3_FINAL_REPORT.md) · [Future equipment and preview](ATHLETE_CUSTOMIZATION_PREVIEW_ARCHITECTURE.md)

## Milestone 33A.3B Studio candidate

Build from the 33A.3 anatomical Blend using `Tools/Art/FinishAnatomicalPilot.py`. The verified output preserves all 6,524 body positions, topology, UVs and weights exactly. It adjusts six existing movement correctives, adds the fitted removable cap and one per-body garment mask, and persists a separate 33A.3B Blend. Use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio** to import the isolated prefab and catalog. The prior 33A.3 A-pose remains the approved front-view baseline.

The Studio supports legacy hand-pose repair through a candidate-only component and real production clips. In disposable arena fixtures the same native bind exercised the existing animation driver and physical grip/release. Permanent roster integration, replay and water presentation changes remain separate. [Studio architecture](ATHLETE_STUDIO_ARCHITECTURE.md) · [33A.3B verification](MILESTONE_33A3B_FINAL_REPORT.md)

