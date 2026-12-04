# Athlete shoulder and wrist deformation

## 33A.4C localized surface fit

The controlled 33A.4B pass showed visible creasing with pose correctives disabled. Common factors are the lateral pec and axilla sharing upper-arm influence and humeral roll across the chest frame. The direct weight and intermediate-bone trials each worsened some important posed contours. The selected variant preserves the approved bind weights and rig. It uses sampled Unity poses to reduce sharp ridges and modeled surface crossings locally, with interpolation informed by both the upper arm and clavicle. The original contour, animation track and evaluated elbow, hand and wrist paths carry forward.

The new targets are body-specific, with smooth neutral fades and stock runtime blend-shape skinning. Remaining folds and the scope of the improvement are documented in the report. The seated and standing diagnostic images use the same light rig and optical scale. [Final report](MILESTONE_33A4C_FINAL_REPORT.md) · [Matched images](Evidence/Milestone33A4C/)

## 33A.4B measured dynamic fit

The earlier shoulder shapes sample upper-arm direction, which does not distinguish distinct axial rotations at similar reaches. The recovery roll and the skinning mix also pull the lateral pectoral and axillary surface with the arm. Athlete 002 now has six localized shoulder corrective bases per side sampled from its evaluated Unity crawl and sprint. Each side responds to its own full upper-arm rotation relative to the chest. The offline target anchors the medial pec and lat, keeps more of the lateral cap with the humerus, and restores volume preferentially on the rounded deltoid. Blend weights fade out around relaxed standing. Shape displacement is applied by Unity skinning.

The 33A.4B free-stroke wrist follows the forearm's anatomical palm axis through pronation, retaining a bounded portion of the sampled wrist roll. The runner still uses the existing finger profile and defers to evaluated gameplay hand poses. This fit depends on Athlete 002's landmarks. The wrist method and pose-driver architecture can be reused after fitting new models. [Matched recovery](Evidence/Milestone33A4B/After-Swimming-Recovery.png) · [Detailed findings](MILESTONE_33A4B_FINAL_REPORT.md)

## Previous integrated pilot

The 33A.1 source-fit pass reproduces the Meshy A-pose by inverting a blend of target-to-source transforms. It keeps four normalized influences per vertex and the shared 66-bone skeleton. Its direction-only shoulder correctives were biased toward synthetic poses, with a separate measured right-hand loaded pose. Advancing Humanoid samples compressed shoulder triangles severely even with those shapes active. The source mesh is closed and the corresponding A-pose has continuous shoulder geometry. This supports a geometric collapse and fold diagnosis. Shading accentuates those folds. Exact self-intersection, tangent error and contributions from each shoulder's joint placement still require finer measurement.

The integrated pilot retains the calibrated rest fit. The minimum arm transition widens from 14 mm to 70 mm before the existing topology relaxation. Eight local shoulder shapes use measured Unity matrices from upright standing, both freestyle recoveries, a raised keeper pose and right-arm loading. Blender builds a dual-quaternion target relative to the calibrated A-pose, constrains local edge stretch near the deltoid and axilla, and inverts the correction into bind space. The standing target uses a reduced shape weight because the large lowered correction worsened the rendered fold. The existing Unity shoulder driver applies these corrections. Two additional shapes handle loaded wrist contact and hair under the cap. No bones are added.

The original rig has explicit finger transforms that the production Humanoid Avatar leaves unmapped. Use the actual hand hierarchy when checking knuckles. The original Blender Actions already reach 127.1° of freestyle bend and 125.2° of sprint bend. The imported clips reproduce excessive hand swing on the production Avatar in the isolated sampler. The free-swim presentation derives both hands from forearm and finger landmarks, limits swing, and gradually guides palm roll in the elbow plane. At full swim weight, the bound is 19°. The layer applies to the integrated pilot and yields to evaluated grip, receiving, defense, center contact, action layers and throw follow-through.

For additional athletes, fit source clavicle, upper arm, elbow, wrist and thumb landmarks independently. Re-evaluate the bind reconstruction, transfer weights with four influences, and sample actual retargeted poses. Inspect both axillae under an isolated front, side and rear light. Measure shoulder triangle area and visible contour, and verify physical grip separately from surface shape.

[Matched measurements and rendering](Evidence/Milestone33A2/)
