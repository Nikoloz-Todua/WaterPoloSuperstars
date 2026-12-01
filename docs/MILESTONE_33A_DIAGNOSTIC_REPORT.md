# Milestone 33A diagnostic report

## Intake

Blender 5.2.3 read all ten source FBXs. The pilot was the only ≈10× scale issue: 19.900 m, corrected on the editable working copy to the intended 1.900 m before rig fitting. Body rest bounds after preparation are approximately 1.903 m tall, 1.930 m across the extended hands and 0.343 m deep. Equipped height is approximately 1.915 m to the cap. Both unique source copies match by SHA-256 across FBX and all five image maps. Confirmed individual face/hair identity and the owner-specific baked collarbone correction require the distinct intended exports. [Source inventory](ATHLETE_SOURCE_INVENTORY.md) · [Numeric preparation report](Evidence/Milestone33A/pilot-preparation.json)

## Rig, texture and equipment risks

| Item | Finding |
| --- | --- |
| Body fit | Uses exact rig paths and rest matrices. The armpit needed per-height separation between the torso and upper arm. Residual creases are visible under extreme elevation and torso twist. The normal map and baked color also preserve some source seam/shading differences. |
| Hand | Finger landmarks and branch weights are retained. Rear support was demonstrated at −48°, 0° and +48° yaw, with 0.136 m sagittal palm-to-ball distance. The evaluated grip error rounded to 0.0000 m. The closest hand vertex had −0.017 m signed clearance. That vertex estimate does not capture continuous triangle-to-sphere intersection. |
| Throw | The pilot-only posture changes the early arm target and palm orientation in ordinary preparation. Overarm/push release pose, flow, ball power/accuracy values, possession rules, low hold, keeper, receiving and pumped carry keep their existing paths. Physical release was observed once for a shot and once for a pass. |
| Materials | URP Lit with color texture in sRGB, normal imported as Normal Map and packed smoothness in linear alpha. Source metallic ranged from 0 to 0.424 and was treated as dielectric skin. Source roughness 0.278–0.722 was inverted, bounded, then multiplied by a 0.73 Unity material factor. No companion AO map was supplied. Blue/White pilot fabric uses separate binding material and existing pattern textures. |
| Head | Crown clearance corrected visible front buzz-cut breakthrough. Cap-off exposes the original baked hairstyle. The cap retains production guard and strap topology, whose angular details and number legibility warrant inspection at close distances. |
| Suit | The covered body faces are replaced by a separate two-region mesh. No overlapping gray fabric is visible in the sampled final evidence. Strong hip flexion can still change the apparent fold and seam. Both stages need close inspection with a physical bench and coping before approval. |

## Test conditions and recoveries

The lab uses direct Play without a hub session. The rendered comparison and manual camera, cap and team key routes were tested with queued Unity Input System events. Synthesized live input was inconsistent in the full arena on some retries. The final movement, fake, steal, shoot and pass gates drove the public production commands and recorded actual advancing physics and rendered poses. Those tests establish gameplay compatibility of the commands exercised. They do not certify fresh keyboard/device routing for every new lab scenario. The developer previously accepted the underlying fake and steal behavior in the fallback athlete.

The live window-size and frame-time sample measures the Editor as a whole. It includes water, spectators, animation, rendering and physics. There is no Android/iOS result, LOD gate, standalone player baseline or isolated cost per athlete. Current original and candidate geometry are measured side by side in the same loaded arena. The older 12,848-triangle figure reflects an earlier kit configuration. [Live geometry and frame trace](Evidence/Milestone33A/unity-gameplay-trace.txt)

Blender MCP listed the pilot .blend objects and armature from the working file without replacing the user's open Blender scene. The installed addon reported protocol 16 and successfully answered version, scene and Python requests. Background Blender rendered the images. Unity setup was repeated in saved Edit Mode and restored the open scene and preexisting prefab/scene asset identities. An early Game View cleanup index error was isolated to the verifier, then corrected to use the absolute index. [Final report](MILESTONE_33A_FINAL_REPORT.md)
