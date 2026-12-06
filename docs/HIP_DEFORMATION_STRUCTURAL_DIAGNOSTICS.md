# WPS Athlete 002 hip deformation diagnostics

## Method

The starting point was the developer's working 33A.5A asset. Unity sampled the actual Athlete Studio rig at 32 matching phases in each of nine motions. A bilateral Sitting-derived sweep covered 0°–90° in 1° steps, with additional unilateral sweeps holding the opposite leg at 30°. The aquatic motions supplied the combined flexion, abduction and rotation that a sagittal sweep omits. Blender 5.2.3 used the captured Unity skin matrices and the source mesh in the same poses. The Blender Armature modifier was evaluated with Preserve Volume off and on. Its linear output matched the reconstructed Unity linear skin and its Preserve Volume output matched the dual-quaternion reconstruction to under 0.001 mm at the 95th percentile in the two checked patches.

[Unity before samples](Evidence/Milestone33A5A1/Before-pose-samples.csv) · [Unity after samples](Evidence/Milestone33A5A1/After-pose-samples.csv) · [Blender trials](Evidence/Milestone33A5A1/Structural-diagnostics.json)

## Corrective interference

The notch persists with all hip shapes off. In the Unity Sitting midpoint crop, all channels together produced 11 triangles below 35% of bind area. With the newest pair disabled there were 8. With all hip channels disabled there were 66. The seated pair alone gave 21, the 33A.4B `HipFlex` group alone 67, the 33A.4C articulation group alone 42, and the newest pair alone 56. The 33A.4B group could also worsen the test Eggbeater crop when applied alone, while 33A.4C articulation improved the minimum area there. The corrections were changing different parts of the tissue at the same time. At the seated midpoint the full stack produced 12 nonadjacent anterior triangle crossings in the reconstructed Blender patch. Disabling the newest pair reduced that to one.

The candidate retains the seated pair and 33A.4C hip articulation channels. It retires six 33A.4B hip keys and the 33A.5A pair, and replaces them with four local, crossfaded contour keys. The 33A.4B deltas inform the sampled target where they carry useful tissue displacement. They no longer accumulate as a separate runtime layer.

[Sitting isolation](Evidence/Milestone33A5A1/Sitting-Corrective-Isolation.png) · [Eggbeater isolation](Evidence/Milestone33A5A1/Eggbeater-Corrective-Isolation.png) · [All isolation measurements](Evidence/Milestone33A5A1/Hip-corrective-interference.csv)

## Joint placement

Both femoral heads are 119 mm off center, 30 mm along Blender's rear axis, and 967 mm above the bind floor. At that level the nearest lateral surface is about 73 mm from each pivot. A front ray meets the surface at about 117 mm and a rear ray at 111 mm. Each pivot sits inside the fitted surface near the front–rear midpoint. The exterior mesh contains no bone landmarks that could establish a clinical femoral-head center.

Controlled trials shifted each skinning pivot independently along the medial/lateral, anterior/posterior and vertical axes by ±18 mm while holding the measured bone orientations fixed. These trials tested leverage at the joint and did not retarget the knee or ankle. At the seated midpoint, an anterior shift reduced the bare patch's compressed count from 64 to 47 and a superior shift reduced it to 58. The posterior shift raised it to 81 and introduced 17 anterior intersections. The anterior trial varied across poses, reduced only a small amount of anterior strand bend and left substantial seated compression. It did not justify relocating the production femoral head and changing the established leg path.

## Weight transition and topology

The red channel of the production garment mask identifies 118 mixed skin/cloth mesh edges in the lower region. Their cloth-side endpoints average 94.4% pelvis and their skin-side endpoints 90.0%. The surrounding lateral hip is about half pelvis and half same-side femur. The leg can therefore rotate and carry substantial adjacent skin beneath a garment hem that largely follows the pelvis. Linear blending between these transforms collapses the inside of the hinge. The shape stack amplified the crease and ridge in some deep poses.

| Bind patch | Pelvis mean | Same-side femur mean | 95th-percentile / maximum edge length | 95th-percentile / maximum femur weight jump per edge |
| --- | ---: | ---: | ---: | ---: |
| Anterior | 71.5% | 27.3% | 62.9 / 111.8 mm | 25.0 / 43.7 points |
| Posterior | 80.8% | 18.7% | 80.2 / 112.3 mm | 33.1 / 47.3 points |
| Lateral | 52.5% | 47.5% | 61.9 / 76.6 mm | 24.4 / 31.3 points |
| Medial | 88.7% | 10.9% | 59.8 / 108.5 mm | 21.6 / 44.7 points |

The anterior patch has 94 source vertices in its sampling region and 258 incident triangles. Long edges cross that region and some span appreciably different influences. The earlier source audit found a continuous surface and two polygons on every sampled internal hip edge. In flexion, nonadjacent triangles can cross and the change in face direction across some edges becomes sharp enough to produce a hard highlight. Both measurements improved with the selected fit on the existing topology. Topology refinement was left out of this candidate. The remaining deep compression and medial shading show the limits of the current fit.

The weight-only trial moves 217 vertices solely between pelvis and same-side femur. It raises the minimum seated triangle area from 1.64% to 5.58%, reduces the compressed count from 64 to 58 and reduces the same sampled Eggbeater count from 16 to 11. At the seated midpoint, stretched triangles rise from 2 to 8 and the notch remains visible. Weights are normalized with at most four influences and preserve the original UVs, vertices and triangle indices. The mask-endpoint means after fitting are 94.2% pelvis at the cloth side and 89.4% at the skin side. The transfer addresses local leverage across the hip, with small changes at the hem.

## Volume and remaining limits

Blender Preserve Volume brought the seated bare-skin compression count from 64 to 5 and added back substantial local volume. It also increased the number of triangles above twice bind area from 2 to 19 and raised the surrounding glute/thigh contour in the diagnostic view. The candidate uses a small bounded contribution from that evaluated displacement in the trough. A signed surface fit also relaxes the raised ridge and separates sampled crossings. The two fitting targets per hip are mapped back through the measured Unity linear skin transforms. Unity uses its existing skinning and blend-shape path with no extra deform bones, mesh copies or per-vertex script evaluation.

At the seated midpoint the 95th-percentile anterior strand-bend proxy changes from 32.84 to 17.88 mm, and the 95th-percentile hinge-edge dihedral from 115.88° to 90.31°. Triangle crossings change from 12 to 1. The same bounded left-side patch volume proxy is 3,996 cm³ uncorrected, 4,471 cm³ in 33A.5A and 4,247 cm³ in the candidate. This is a centroid-closed surface measurement for comparing matched trials. It does not measure anatomical muscle volume. The candidate keeps more fullness than the bare skin and reduces some of the raised contour of 33A.5A. At 90°, proxy strand bend changes from 32.83 to 17.72 mm, while the reconstructed compressed count increases from 12 to 36 in the diagnostic crop. The full Unity crop uses slightly different region boundaries and reports 16 to 40. These measurements flag a remaining deep-fold stress tradeoff.

[Blender trials](Evidence/Milestone33A5A1/Structural-diagnostics.json) · [Source preservation](Evidence/Milestone33A5A1/Source-integrity.json) · [Unity flexion sweep](Evidence/Milestone33A5A1/Flexion-Sweep.png)
