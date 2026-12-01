# Milestone 33A.1 anatomy and swimwear refinement

The isolated 002 pilot now has a source-calibrated anatomy fit and three editable, matte competition briefs. The **Compare Anatomy and Briefs** Test Lab shows the original Meshy appearance, the previous 33A pilot and the three revised fits. The compact, standard and higher cuts are all available for review. The live fixtures use the standard cut for verification.

[Unity review and controls](MILESTONE_33A1_MANUAL_TEST_GUIDE.md) · [Blender A-pose comparison](Evidence/Milestone33A1/Blender-A-Pose-Front.jpg) · [Close briefs comparison](Evidence/Milestone33A1/Blender-A-Pose-Briefs.jpg) · [Rendered evidence folder](Evidence/Milestone33A1/)

## What caused the defects

| Finding | Evidence and correction |
| --- | --- |
| Shoulder and upper-arm distortion | The raw Meshy body has a smooth shoulder and chest profile in the calibrated A-pose. The same anatomical pose exposes 33A's pointed deltoid transition and deep chest-to-arm crease. The 33A fit mixed two rest remaps and then relaxed positions. The torso/arm transition and joint weights did not invert consistently. The revised fit retains the normalized source and solves the inverse of the weighted reference pose with clavicle support and weights diffused along adjacent vertices. |
| Chest and armpit compression during movement | The original and revised rigs matched shoulder joint positions in the advancing Unity clips. At strong rotation, changing the bind surface alone still leaves local linear-skinning compression. Eight localized shoulder and armpit correctives restore surface detail for lowered, forward, elevated and loaded arms. The right loaded correction uses the measured production charge pose. The correctives apply after the existing pose driver and never move its bones. |
| Surface shading | Both Unity imports use imported normals and MikkTSpace tangents, so switching import modes would not resolve the underlying silhouette. The source has some baked shading and normal variation. The revised skin reduces normal-map strength from 0.42 to 0.30 and bounds linear roughness-derived smoothness. Source color was preserved outside the former clothing zone. All sampled face and hair UV corners matched the original 2K albedo. |
| Oversized, glossy briefs | 33A's high cut and low leg openings retained parts of the molded cloth volume, and the inherited patterned material added strong highlights. The original gray suit is present on the continuous Meshy body and in its textures. The three independent outlines replace only the covered surface. Painted color, normal and roughness repair on the copied atlas handles the newly exposed edge. The molded waistband lip was relaxed locally by at most 3.8 mm. |
| Ball contact | The calibrated preparation sample found intrusion in the thumb and wrist region. The new charge-only surface morph affects 27 vertices and uses the evaluated skinned geometry to clear the ball. It leaves the palm target, ball center, bone transforms, IK and release authority in the existing systems. |

The 66-bone skeleton, exact bind hierarchy, Avatar and existing in-place clips remain compatible. The calibrated A-pose round trip is accurate to about 0.4 μm in the authoring calculation, excluding the deliberate local waistband surface repair relative to the raw input. The retained fitted cap still supports removal, original hair, team colors and dynamic numbers. Cap-on/off was checked in the Unity comparison.

## Briefs and geometry

The briefs are engineered as thin, fitted, single-layer cloth panels with a registered waist and two leg openings. The body has matching openings. Corresponding edges use the same vertices, weights and bind transforms, with an interior remesh and constrained relaxation to soften the old folds. A cylindrical wrap UV gives consistent orientation for future patterns and logos. All three fits share the same dielectrically shaded navy material for comparison. An independent White kit is available for color review. The editable file exposes all three body/brief pairs and the source reference.

| Fit | Nominal waist in calibrated A-pose | Body triangles | Briefs triangles | Equipped triangles |
| --- | ---: | ---: | ---: | ---: |
| 33A previous | 1.125 m | 12,100 | 1,946 | 16,500 |
| 33A.1 compact | 1.049 m | 12,630 | 890 | 15,974 |
| 33A.1 standard | 1.067 m | 12,505 | 1,045 | 16,004 |
| 33A.1 higher | 1.085 m | 12,311 | 1,247 | 16,012 |

The original Meshy body is 13,044 triangles. Each equipped fit includes 2,262 cap and 192 number triangles. Blender reported zero degenerate faces on the exported parts and three complete seams for every cut. Standard uses 496 fewer equipped triangles than 33A. The comparison keeps all alternatives available together, and the live fixtures bind one set of four skinned renderers.

[Editable Blender file](../SourceAssets/Athletes/WPS_Athlete_002/Blender/NextGenerationPilot_33A1.blend) · [Geometry and weights](Evidence/Milestone33A1/blender-mesh-report.json) · [Face and hair texture check](Evidence/Milestone33A1/texture-verification.txt)

## Windows verification

- The Unity review compares front, side, rear, shoulders, face and briefs. The matched rigged comparison uses production stand, freestyle, eggbeater, shoot, save, sit-down, seated, and pool-exit clips. The static raw source appears in the matched A-pose. Advancing frame pairs are provided for the rigged athletes.
- The live labs used production movement for eggbeater/freestyle over 3.16 m, a physical high-ball keeper threat with one save attempt, and a real charged shot and pass. The lateral fake traveled 0.369 m with possession retained. A separate swept steal transferred the same official ball. These fixtures bypassed the profile and used the standard fit.
- The charged-hand tests at 0° and ±48° reduced nearest-vertex intrusion from 16.6 mm on 33A to about 1.5 mm on 33A.1. Grip-center and physical shot-origin discrepancy rounded to 0.0000 m. The vertex measure is sampled and does not guarantee that every triangle clears the ball in every transition.
- The refined fabric remained matte, with rejoined boundaries and no obvious exposed gray in the sampled swim, shooting, sitting and exit poses. The sitting and pool-exit comparison has no physical chair or coping.

[Advancing motion sheet](Evidence/Milestone33A1/Unity-Advancing-Contact-Sheet.jpg) · [Comparison trace](Evidence/Milestone33A1/unity-comparison.txt) · [Refined grip](Evidence/Milestone33A1/refined-grip.txt) · [Baseline grip](Evidence/Milestone33A1/previous-grip.txt) · [Fake and steal](Evidence/Milestone33A1/refined-fake-steal.txt) · [Keeper](Evidence/Milestone33A1/refined-keeper.txt)

## Remaining review

Some tight shoulder and armpit creasing persists in the strongest rotations, including the loaded shooting pose. The compact fit exposes more of the former waistband than the other cuts and can show a faint skin-tone transition in close light. Review in Unity before selecting a fit. Physical bench and coping clearance, device performance, and batch approval remain open.

Starting HEAD was `9dc90ab70f6500d0d1e1f5fdf6616f221bcff685`. The 33A working files were the starting baseline. The source Meshy assets and 33A visual comparison were retained. No Git writes or roster-wide replacements occurred. [Exact change paths](MILESTONE_33A1_FILES.txt) · [Preservation and Editor state](MILESTONE_33A1_LIVE_HANDOFF.md)
