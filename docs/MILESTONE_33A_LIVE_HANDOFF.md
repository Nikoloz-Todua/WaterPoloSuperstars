# Milestone 33A live handoff

## Starting state

- Starting HEAD `9dc90ab70f6500d0d1e1f5fdf6616f221bcff685`.
- Existing tracked edit `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`.
- Existing untracked inputs `SourceAssets/Athletes/References/`, `WPS_Athlete_002/` through `WPS_Athlete_008/`, `WPS_Unique_Athlete_001/` and `WPS_Unique_Athlete_002/` under `SourceAssets/Athletes/`.
- Unity version `6000.6.7f1`. Scope is inventory, reusable preparation and a single isolated `WPS_Athlete_002` pilot.

## Implementation and verification

- Blender 5.2.3 imported ten meshes. Three rendered comparison views and the full source inventory JSON are in `docs/Evidence/Milestone33A/`.
- The balanced source measures 19.900 m in Blender import units. Normalize the working copy to 1.900 m. Source is 13,044 triangles and 6,524 Blender vertices.
- Front, side and rear inspection plus hashes found that both unique folders contain exactly the same FBX and all five textures. The reference images differ. The separate identity exports and owner-specific collarbone correction cannot be authenticated from this pair.
- The production T-pose, mapped Avatar, procedural finger paths and live attachment contracts can be retained on the pilot through landmark fitting of the source mesh. Runtime tests will use one reversible in-memory lab slot.
- Arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`, starting arena SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`. Real profile SHA-256 `17A231EEDC2A8E86B2A8E732DE058212A2DA4112C644C2E9B2160A9ED40E0AE1` and backup `1B96FB05037F03ACA6A3DA47718846CD3F437AD52520006ECE6C4797A5AE8430`. Editor started stopped.
- The editable pilot (.blend), interchange FBX, PBR maps, appearance asset, isolated prefab and comparison scene are saved. Unity compiled, validated the exact rest matrices, and sampled 20 production clips without a substitute animation library. The comparison verified Input System camera, cap and two-region kit controls.
- Shoulder and axilla weight tuning corrected the prominent artifacts in the first moving preview. High-elevation creasing and about 17 mm of hand/ball mesh overlap remain. The rendered grip and release point agreed numerically in the three charged aim tests.
- The live production fixtures passed an evaluated shot, pass and receiver acquisition, sprint dribble, fake, exposed-ball swept steal, swim, sprint and 75° turn, White keeper catch, center backhand, exclusion departure to the gate, ceremony walkout/lineup/entry and standard Q1 with one pilot.
- The final comparison captures use the moving pelvis to keep the production entry/exit poses in frame. Current raw Game View and Blender evidence are in `docs/Evidence/Milestone33A/`.
- Starting and final HEAD and 68 source fingerprints match. Arena scene hash and GUID and real profile/backup hashes match. Unity is in clean OlympicMatchArena Edit Mode. Boot is the configured Play entry. Compilation succeeded and final Console reported zero errors and warnings.

## Continuation

Stop after Milestone 33A. The pilot is available for personal review. Inspect remaining shoulder and hand deformation, close-up cap and garment appearance, and complete live bench, reentry and pool-exit contacts before production approval. The two distinct intended unique-athlete export sets need confirmation before any individual fit. Wider Android, iOS and other existing project work remains open. [Final report](MILESTONE_33A_FINAL_REPORT.md) · [Manual guide](MILESTONE_33A_MANUAL_TEST_GUIDE.md)
