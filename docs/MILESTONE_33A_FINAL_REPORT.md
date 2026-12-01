# Milestone 33A final report

## Result

The ten supplied FBXs were inventoried and rendered, and `WPS_Athlete_002` is available as one isolated, gameplay-capable pilot. Blender working art, a fit recipe, a repeatable import and prefab builder, a side-by-side Unity review, and profile-free production Test Lab scenarios are in the repository. The pilot is ready for the developer's visual review. Production rollout is pending visual approval and further shoulder, hand and transition checks.

**First review** uses **Tools > Water Polo > Test Lab > Next-Generation Athletes > Old vs New Athlete Comparison**. The pilot is on the left. The existing swimmer is on the right. The manual guide lists the controls and all supported Test Lab paths. [Manual guide](MILESTONE_33A_MANUAL_TEST_GUIDE.md) · [Unity front comparison](Evidence/Milestone33A/Unity-Old-vs-New-Front.png) · [Evidence folder](Evidence/Milestone33A/)

## Starting state and inventory

Starting Git HEAD was `9dc90ab70f6500d0d1e1f5fdf6616f221bcff685`. The existing tracked edit was `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`. Existing untracked inputs were `SourceAssets/Athletes/References/`, `WPS_Athlete_002/` through `WPS_Athlete_008/`, and both `WPS_Unique_Athlete_*` directories under `SourceAssets/Athletes/`.

Blender 5.2.3 imported ten single-mesh, single-material and unrigged sources. 002 contains 13,044 triangles and 6,524 Blender vertices, with a raw imported height of 19.900 m. Its editable working surface was normalized to 1.900 m before fitting. Eight new folders include five maps, and the pilot and original contain four. Maps are 2,048² with visible gray swimwear on the nine new entries. The gallery records each view in source-ID order.

Both unique folders contain **byte-identical FBXs and all five texture maps**. Their reference images differ. The two intended faces and hairstyles and the owner-specific collarbone correction cannot be confirmed from the duplicate exports. No unique candidate was prepared or advanced to approval. [Ten-athlete inventory](ATHLETE_SOURCE_INVENTORY.md) · [Front, side and rear evidence](Evidence/Milestone33A/)

## Geometry, weights and materials

| Part | Current original in live arena | Pilot in live arena |
| --- | ---: | ---: |
| Body triangles / Unity vertices | 10,536 / 7,970 | 12,100 / 9,127 |
| Briefs triangles / Unity vertices | 2,688 / 1,541 | 1,946 / 1,213 |
| Cap triangles / Unity vertices | 2,322 / 3,348 | 2,262 / 3,227 |
| Number surfaces triangles / Unity vertices | 192 / 126 | 192 / 126 |
| **Equipped total** | **15,738 / 12,985** | **16,500 / 13,693** |
| Active skinned renderers / assigned material slots | 4 / 5 | 4 / 6 |
| Shared skeleton | 66 | 66 |

The pilot body stands about 1.903 m at bind including the fitted foot extent, spans 1.930 m across the extended fingers and is about 0.343 m deep. With cap it is about 1.915 m tall. A Blender report found 50 active body weight groups, a maximum of four influences, no unweighted vertices, maximum normalized-weight error near 4.1×10⁻⁸ and zero degenerate faces in the exported parts. Unity uses the production Humanoid Avatar, exact validated bone paths and rest frames, finger transforms and in-place motion. The renderer transplant reuses the same motor, collider, attachment and ball systems.

Higher-waisted swimwear replaces the covered source faces with a matched separate garment, two fabric regions and its own UVs. Shared border weights support flexion without an overlapping gray shell. Blue and White use distinct fabric/pattern assets and trim. The fitted premium kit includes fabric cap, guards, chin strap and dynamic numbers. The cap and number hide together, revealing the original buzz cut. Sampled front-crown views show no hair breakthrough. Cap details, fabric geometry and guard normals still warrant artist inspection at close range.

The URP Lit skin uses source sRGB albedo, linear normal and packed dielectric smoothness driven by source roughness. Three 2,048² pilot maps retain desktop detail, with 1,024 ASTC Android overrides. The body shares the existing animation, rig and kit infrastructure. Two fitted fabric slots replace one original briefs slot. A full roster-wide memory and batching budget remains future work. [Reusable pipeline](REUSABLE_ATHLETE_PRODUCTION_PIPELINE.md) · [Equipment and cap](CUSTOMIZABLE_SWIMWEAR_AND_CAP_PIPELINE.md) · [Live geometry and timing](Evidence/Milestone33A/unity-gameplay-trace.txt)

## Verified in Unity

| Check | Observed |
| --- | --- |
| Existing animation compatibility | Twenty production clips advanced on both versions, including standing, walking, four bench clips, exchange/high-five, pool entry/exit, thrust, four aquatic clips, pass, shoot, block and save. Both use the same valid Avatar with root motion disabled. |
| Grip and release | The opt-in rear-support posture keeps the palm behind the ball at −48°, 0° and +48° headings, a measured 0.136 m projected separation. The evaluated and rendered ball centers agreed to 0.0000 m in those samples. One physical shot launched from the evaluated grip and one physical pass released. The nearest baked hand vertex was about 17 mm inside the ball surface. |
| Fake and steal | The lateral fake traveled 0.390 m while retaining ownership. The existing swept reach then returned `Success` against an exposed staged carrier and transferred the same official ball. |
| Swimming and receiving | The pilot used the production motor for freestyle and sprint, traveling 7.34 m, reaching locomotion 2.00 and changing heading by 75°. The pilot entered physical sprint dribble and acquired a teammate's pass after the receiving reach. |
| Goalkeeper | The White keeper variant caught a staged physical dry delivery and acquired possession. |
| Center and exclusion | The equipped center released an ordinary production `CenterBackhand`. The equipped defender received an exclusion through the existing evaluated hold and reached the physical rope-side gate. |
| Ceremony | The actual walkout used one active pilot mesh copy. The formal lineup featured the pilot and the existing pool-entry progression produced a genuine water contact. Standalone exit clip evidence also advanced. |
| Production gameplay | A direct short-match lab used 14 athletes, one pilot, one official ball and normal AI through the opening and Q1 live play. It had no hub reward session. |
| Comparison controls | Unity Input System key checks changed camera, clip, two-region team kit and cap/number visibility. The final live fixture batch used production gameplay commands. |

The pilot adds **762 equipped triangles (+4.8%)** to the current live original. At 1280×720, a 100-frame Windows Editor match sample with one pilot measured 16.01 ms median and 19.87 ms p95 whole-frame time. This is the full Editor workload. There is no isolated skinning/GPU delta or Android/iOS performance result. [Grip trace](Evidence/Milestone33A/unity-grip-trace.txt) · [Live contact sheet](Evidence/Milestone33A/Unity-Live-Contact-Sheet.jpg) · [Cinematic lineup](Evidence/Milestone33A/Unity-Ceremony-Lineup-Pilot.png) · [Deck and pool clip sheet](Evidence/Milestone33A/Unity-Deck-and-Pool-Clip-Sheet.jpg) · [Animation compatibility matrix](NEXT_GENERATION_ATHLETE_ANIMATION_COMPATIBILITY.md)

## Partial and deferred

- Some high-elevation and twisted shots retain visible axilla/shoulder creasing. Fingertip articulation and the measured ball-surface overlap still need visual polish. Close-up garment, cap guards/strap, foot planting and in-situ bench/coping contact need broader review.
- Twenty clip samples and targeted live fixtures establish compatibility for the recorded poses. Full live substitution, legal reentry with actual bench return, goal/replay, multi-quarter lifecycle and the remaining gameplay combinations require fresh follow-up with the pilot. Earlier baseline evidence and open defects remain in the project plan.
- The remaining eight folders need individual fit recipes, rig/hand checks, cap fit, garment boundaries, avatar validation and advancing evidence. 005's dimensions and asymmetric pose merit a body-specific length review. 004's shoulders and 007's waist differ materially from 002. 003, 006 and 008 each need individual wrist and limb calibration. The two unique IDs first need distinct exports. No production roster substitution, card/economy, cloud services or new animation library was undertaken.

## Preservation

| Check | Result |
| --- | --- |
| Production scene | `OlympicMatchArena.unity` GUID `5c4d3741df6b7f54e8cfd34d391d78d1`, SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`. The arena bytes match the start. |
| Real profile | `profile-v1.json` SHA-256 `17A231EEDC2A8E86B2A8E732DE058212A2DA4112C644C2E9B2160A9ED40E0AE1`. Backup SHA-256 `1B96FB05037F03ACA6A3DA47718846CD3F437AD52520006ECE6C4797A5AE8430`. Both match the start. |
| Original and sources | Production Athlete 001 remains the active fallback; no roster-wide application was made. All 68 fingerprinted source FBX, PNG and reference files match their intake values. Existing animation and Blender art assets were retained. |
| Editor | Unity 6000.6.7f1 compiled. The final Console reported 0 errors and 0 warnings. The saved production arena is open in Edit Mode with `Assets/Scenes/Boot.unity` as the Editor Play entry. |
| Git | Starting HEAD still matches. No staging, commit, branch, remote or other Git writes occurred. |

Exact source, asset, evidence and documentation paths are in [MILESTONE_33A_FILES.txt](MILESTONE_33A_FILES.txt). [Diagnostic report](MILESTONE_33A_DIAGNOSTIC_REPORT.md) · [Live handoff](MILESTONE_33A_LIVE_HANDOFF.md)

## Proposed commit message

```text
Prepare and verify the isolated balanced next-generation athlete pilot

- Inventory and fingerprint the original Meshy export sets and record the
  duplicate unique-player exports with front, side and rear evidence.
- Add repeatable Blender normalization, production-rig fitting, skin weights,
  dielectric PBR packing and separate fitted cap and two-region briefs.
- Build an appearance asset, isolated pilot prefab and production Test Lab
  comparison using the existing Humanoid, equipment and gameplay authorities.
- Opt the pilot into rear-palm preparation and capture advancing Windows
  evidence for clips, physical play, ceremony and remaining deformation.
- Record preservation checks, measured geometry and the batch fit workflow.
```
