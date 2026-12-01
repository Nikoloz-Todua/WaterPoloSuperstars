# Athlete source inventory

Blender 5.2.3 LTS opened each original FBX and all declared image companions. Geometry counts are from Blender before preparation. Heights are world-space Z extents as imported and orientation was verified against the textured renders. All ten have one mesh object, one material, one UV layer within 0–1, one connected welded surface and no armature. All face forward along −Y with Z up, unit object scale and essentially zero rotation. The mesh origins are at or near floor center. The FBX itself and imported bounds are recorded per athlete. [Raw inventory and fingerprints](Evidence/Milestone33A/source-inventory.json)

The sheets normalize heights for visual comparison. Left to right, the order follows this table. [Front](Evidence/Milestone33A/Blender-Source-Gallery-Front.jpg) · [Side](Evidence/Milestone33A/Blender-Source-Gallery-Side.jpg) · [Rear](Evidence/Milestone33A/Blender-Source-Gallery-Rear.jpg)

| Source ID | Requested role | FBX / PNG | Triangles / Blender vertices | Imported height | Welded boundary edges | A-pose mirror p95 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| WPS_Athlete_001 | Original fallback source | 1 / 4 | 10,452 / 5,228 | 1.90 m | 0 | 0.84% |
| WPS_Athlete_002 | Balanced pilot | 1 / 4 | 13,044 / 6,524 | 19.90 m | 0 | 0.78% |
| WPS_Athlete_003 | Lean swimmer | 1 / 5 | 10,430 / 5,210 | 1.80 m | 4 | 0.86% |
| WPS_Athlete_004 | Powerful center | 1 / 5 | 10,454 / 5,229 | 1.85 m | 0 | 0.89% |
| WPS_Athlete_005 | Tall keeper | 1 / 5 | 10,458 / 5,224 | 2.00 m | 7 | 1.38% |
| WPS_Athlete_006 | Explosive attacker | 1 / 5 | 10,441 / 5,218 | 1.95 m | 6 | 0.90% |
| WPS_Athlete_007 | Veteran | 1 / 5 | 10,458 / 5,233 | 1.75 m | 12 | 0.93% |
| WPS_Athlete_008 | Skinny athlete | 1 / 5 | 10,424 / 5,207 | 1.75 m | 13 | 0.84% |
| WPS_Unique_Athlete_001 | Intended Nikoloz Todua | 1 / 5 | 15,649 / 7,829 | 1.90 m | 10 | 0.83% |
| WPS_Unique_Athlete_002 | Intended Nikoloz Khubulashvili | 1 / 5 | 15,649 / 7,829 | 1.90 m | 10 | 0.83% |

Mirror p95 is nearest-vertex error for 95% of reflected source positions, divided by height. It measures the combined pose, topology and sculpt asymmetry. Inspect elbows, wrists and the inside of each leg before deciding whether to mirror a fitted landmark. The keeper is the strongest outlier. The JSON records welded non-manifold edges, degenerate faces, bounds, origin, scale, exact paths and SHA-256 for the FBXs and classified texture files. It also records ten reference images, nine PNGs and one WebP for the fallback.

## Texture contents and clothing

- The accompanying maps are 2,048². All sources have base color, normal, metallic and roughness. The eight non-pilot new folders also have a packed metallic/roughness map. There is no separately identified AO map. The folder and FBX stem are both needed to resolve companions because several stems repeat. Reference images and Blender files are excluded from the PBR counts.
- Gray briefs are visible on all nine new entries in the base-color renders. Each uses the same connected body material. The shape and fabric folds survive when the pilot's material is changed to a solid color, confirming molded cloth details on the same surface. The pilot also ships material variation in the data maps. The prepared swimwear replaces the covered surface and its material together. Further candidate preparation should check PBR borders map by map.
- The pilot source heights vary independently of the other source imports. Capture the desired physical height before fitting. Blender's source vertex count is 6,524 and uses a different counting basis from Unity's vertices split for UVs, normals and submeshes.

## Appearance and fitting notes

| Source | Visible features and first fit checks |
| --- | --- |
| 001 | Short hair, broad shoulders and bent fingers. Existing clothed production model and rig serve as comparison. |
| 002 | Buzz cut, distinct brow and jaw, broad deltoids and a narrow waist. Hands are angled inward, the toes are splayed, and the welded source is closed. Check the elbow crease, thumb and inner thighs after moving into the rig's rest frame. Head shape needs front-crown clearance. |
| 003 | Shaved head lends itself to a close cap. Narrower waist and longer-looking forearms relative to the torso. Check wrist axis and the thin fingertip and foot edges. |
| 004 | Broad torso and thick upper arms. Palms face more forward than on 002, with visible finger spread and a larger shoulder-to-armpit transition. Fit hand roll, shoulder volume and rear garment coverage individually. The raised haircut needs extra crown clearance. |
| 005 | Long legs and a taller frame, with a stronger pose asymmetry and open hand stance. Measure both hip–knee–ankle chains and keeper reach before considering a shared rest length. Short brushed hair needs a front-edge and crown check. |
| 006 | Strong shoulder silhouette and darker skin, with short textured hair. Inspect diagonal back shading and fingertip texture transitions at close range. Its raw export is 1.95 m. Confirm the intended gameplay height before fitting the compact role. |
| 007 | Fuller abdomen, lower waist shape, mature face and short receding hair. Fit rear pelvis and side rise around its own proportions. Check thin toes, fingers and wider waist turn. |
| 008 | Narrow torso and calves and a more open palm. Fit wrist roll and knee centers separately. Its textured crown and front hairline need a cap-off comparison. |
| Unique 001 and 002 | Both supplied FBXs and every associated PNG are byte-identical. Distinct reference images are present. The one shared export presents a swept haircut with side volume, narrow waist and a closed hand stance. Preserve the cap-off shape and use a separate cap-on scalp variant if a closely fitted cap intersects the sweep. A broad front view shows no obvious isolated black spot near the collarbone, but the intended individual's correction cannot be authenticated until the correct two export sets are identified. |

The gallery is a source preview, including the duplicate. It does not confer a rig, a gameplay slot or approval on the displayed candidates. Production rollout still requires independent artist and gameplay review per appearance.
