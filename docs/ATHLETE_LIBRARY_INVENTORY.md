# Athlete library source review

The comparison uses the ten December 19 deliveries. In the textured [front](Evidence/Milestone33B1/Blender-Source-Gallery-Front.jpg), [side](Evidence/Milestone33B1/Blender-Source-Gallery-Side.jpg) and [rear](Evidence/Milestone33B1/Blender-Source-Gallery-Rear.jpg) sheets, read 003–008 then U001–U004. U denotes Unique. Eleven supplied [reference images](../SourceAssets/Athletes/Incoming_20261219/References/) include reference-only U005. There is no U000. The [inventory](Evidence/Milestone33B1/source-inventory.json) records exact delivery paths, canonical paths, topology and texture hashes.

All ten have one connected triangulated surface, one material, one UV layer, no out-of-range UVs and no supplied armature. Each original fitted grey suit shares the body surface and UVs. The masks follow that cut. The topology columns count boundary edges and other non-manifold edges in the source inspection. Small openings and joins warrant review at close range. No degenerate faces were reported.

## Raw assets

Texture dimensions below give square side length in pixels in base, normal, metallic, roughness and packed metallic-roughness order. Raw MiB covers the FBX and all five sidecars. Decoded MiB models all five at RGBA8 without mipmaps. It excludes FBX payloads and importer work buffers. This is an estimate for comparison, separate from the derived runtime footprint.

| Body | Raw MiB | Vertices | Triangles | Boundary / other | Texture sides | Decoded MiB |
|---|---:|---:|---:|---:|---|---:|
| 003 | 20.68 | 5210 | 10430 | 4 / 2 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| 004 | 21.65 | 5229 | 10454 | 0 / 0 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| 005 | 21.47 | 5224 | 10458 | 7 / 6 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| 006 | 21.46 | 5218 | 10441 | 6 / 4 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| 007 | 22.02 | 5233 | 10458 | 12 / 7 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| 008 | 21.94 | 5207 | 10424 | 13 / 10 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| U001 | 63.55 | 7502 | 15000 | 0 / 0 | 4096 / 4096 / 2048 / 2048 / 2048 | 176 |
| U002 | 23.06 | 7829 | 15649 | 10 / 5 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| U003 | 20.17 | 4996 | 10000 | 0 / 0 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |
| U004 | 18.74 | 4994 | 10000 | 0 / 0 | 2048 / 2048 / 2048 / 2048 / 2048 | 80 |

U001 weighs 63.55 MiB. Its 33,906,812-byte FBX contains embedded images including a byte-identical 18,792,796-byte base. The external normal alone adds 11,870,058 bytes. Base and normal are 4096 square. U002 has more triangles and much smaller maps. The derivative uses external inputs and a clean FBX with no embedded image requirement. Only U001 and U002 receive the larger 2048 base tier. All others receive 1024. Preserve the original maps.

## Individual fit

All distances are approximate millimetres. Head width and depth include hair above 1690 in a temporary 1900 mm reference frame. Foot length and width sample one foot below 110 in that frame. Shoulder and hip widths are distances between paired joint centres. Hand length follows wrist to middle tip. These measures are restored to source scale. Palm width comes from the hand fit. They describe the models, without implying measurements of real people.

| Body | Height | Shoulder | Hip | Head W × D | Hand / palm | Foot L × W | Source observations and fitting difficulty |
|---|---:|---:|---:|---|---|---|---|
| 003 | 1800 | 407 | 208 | 183 × 222 | 184 / 108.9 | 275 × 126 | Medium. Small head and close fingers. Inspect thumb web and lowered upper arms. |
| 004 | 1850 | 438 | 228 | 190 × 247 | 184 / 112.0 | 271 × 141 | High. Outward-facing palms, broad feet and a wide pelvis. Check wrist roll and ankle bend. |
| 005 | 2000 | 446 | 225 | 189 × 249 | 200 / 121.1 | 295 × 138 | High. Tallest frame, long hands and relatively deep head. Check guards and shoulder lift. |
| 006 | 1950 | 460 | 232 | 205 × 257 | 191 / 118.0 | 296 × 138 | Medium. Broad shoulders and long feet. Check strap under the jaw and the extended kick. |
| 007 | 1750 | 413 | 219 | 191 × 241 | 177 / 105.9 | 272 × 131 | High. Compact, broad build with short fingers. Check the thumb web and high hip flexion. |
| 008 | 1750 | 350 | 190 | 173 × 221 | 179 / 105.9 | 251 × 119 | High. Narrow frame and outward palms. Check hairline, slim shoulder and wrist. |
| U001 | 1900 | 436 | 230 | 197 × 243 | 192 / 102.2 | 280 × 149 | High. Muscular upper body with hands close to the thighs. Separate weights carefully. Large texture payload. |
| U002 | 1900 | 416 | 208 | 236 × 259 | 179 / 115.0 | 268 × 129 | High. Voluminous waves widen the crown. Face and hair differ from the reference. Keep the actual delivery. |
| U003 | 1850 | 407 | 206 | 205 × 248 | 176 / 99.9 | 288 × 129 | High. Inward hands close to the hips and short reach. Check arm assignment and pickup travel. |
| U004 | 1900 | 436 | 218 | 210 × 247 | 191 / 105.1 | 279 × 139 | Medium-high. Long fingers close to thighs, pronounced ears and a high hairline. Check guards and low hand poses. |

## Canonical FBX locations

- [WPS_Athlete_003](../SourceAssets/Athletes/WPS_Athlete_003/Meshy_AI_Athletic_Male_Figure_20261130_texture_remesh_tri_fbx/Meshy_AI_Athletic_Male_Figure_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_003/Meshy_AI_Athletic_Male_Figure_20261130_texture_remesh_tri_fbx`
- [WPS_Athlete_004](../SourceAssets/Athletes/WPS_Athlete_004/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri_fbx/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_004/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri_fbx`
- [WPS_Athlete_005](../SourceAssets/Athletes/WPS_Athlete_005/Meshy_AI_Athletic_Figure_Study_20261130_texture_remesh_tri_fbx/Meshy_AI_Athletic_Figure_Study_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_005/Meshy_AI_Athletic_Figure_Study_20261130_texture_remesh_tri_fbx`
- [WPS_Athlete_006](../SourceAssets/Athletes/WPS_Athlete_006/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri_fbx/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_006/Meshy_AI_Strength_in_Stillness_20261130_texture_remesh_tri_fbx`
- [WPS_Athlete_007](../SourceAssets/Athletes/WPS_Athlete_007/Meshy_AI_Standing_Male_Figure_Study_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_007`
- [WPS_Athlete_008](../SourceAssets/Athletes/WPS_Athlete_008/Meshy_AI_Neutral_Figure_Study_20261130_texture_remesh_tri_fbx/Meshy_AI_Neutral_Figure_Study_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Athlete_008/Meshy_AI_Neutral_Figure_Study_20261130_texture_remesh_tri_fbx`
- [WPS_Unique_Athlete_001](../SourceAssets/Athletes/WPS_Unique_Athlete_001/Meshy_AI_Athletic_Male_15k_Triangles_20261214_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Unique_Athlete_001`
- [WPS_Unique_Athlete_002](../SourceAssets/Athletes/WPS_Unique_Athlete_002/Meshy_AI_Gray_Studio_Physique_20261130_texture_remesh_tri_fbx/Meshy_AI_Gray_Studio_Physique_20261130_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Unique_Athlete_002/Meshy_AI_Gray_Studio_Physique_20261130_texture_remesh_tri_fbx`
- [WPS_Unique_Athlete_003](../SourceAssets/Athletes/WPS_Unique_Athlete_003/Meshy_AI_Athletic_Studio_Portrait_20261214_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Unique_Athlete_003`
- [WPS_Unique_Athlete_004](../SourceAssets/Athletes/WPS_Unique_Athlete_004/Meshy_AI_Athletic_Studio_Portrait_20261214_texture_remesh_tri.fbx) in `SourceAssets/Athletes/WPS_Unique_Athlete_004`

Each FBX retains its exact PNG stems. The original and canonical SHA-256 manifests match by content and basename. Six regular sets and U002 already existed byte for byte. Reused these paths and removed the redundant copies. Earlier U001 duplicated U002 across all six payloads. The runtime, scene, prefab, Editor and verification reference search identified no consumer of that superseded raw set. U002 still retains those bytes. The new U001, U003 and U004 omit the extra Meshy directory level. Historical evidence is unchanged.
