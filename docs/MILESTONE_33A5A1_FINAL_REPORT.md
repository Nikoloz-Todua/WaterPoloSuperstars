# Milestone 33A.5A.1 structural hip correction

The shared WPS Athlete 002 has a local skin-weight fit and a consolidated set of hip correctives. Athlete Studio and Quick Match use the same corrected FBX. The deep seated notch is shallower, the anterior contour is smoother, and the original garment follows the same body surface. A crease and some inner-thigh shading remain at maximum flexion. Developer visual sign-off is open.

## Cause and implementation

The pelvis-heavy swimwear opening borders skin with materially higher femur influence. The region compresses when these weights blend divergent transforms. Wide triangles carry that compression across the hinge. The notch exists with all correctives disabled. In the 33A.5A stack, some overlapping shapes reduced extreme triangle collapse while increasing the sharpness of the crease or pushing the upper thigh up. The newest pair was a useful diagnostic for local support, but its deformation could leave a ridge immediately beside the notch.

The femoral heads sit inside the fitted body at ±119 mm lateral, 30 mm rearward and 967 mm above the bind floor. A controlled 18 mm anterior offset helped in some poses and still left substantial seated compression. Vertical and medial/lateral offsets had smaller or mixed effects. Blender Preserve Volume filled the bare hinge and increased stretching and surrounding fullness. The production candidate keeps the original pivots, skeleton and topology. The 217-vertex reweight transfers small amounts between pelvis and same-side thigh, preserves four normalized influences and reduces compression modestly with all hip correctives off.

The fitted contour targets support the anterior trough and soften the adjacent high quadriceps contour. They are authored from the evaluated Unity poses with an offline displacement solve, a bounded Preserve Volume contribution and contact relaxation. The two `HipContour` channels on each side come in above 34°, reach the aquatic fit at 65° and crossfade to the deep fit at 88°. At 45°, 52° and 60° the sampled combined weight was 28.83%, 61.99% and 93.03%, respectively. Each hip evaluates independently from forward flexion relative to the pelvis. The crossfade keeps the summed new weight at or below 100% on each hip.

The original seated pair and eight 33A.4C hip articulation keys stay in production. Six `HipFlex` keys from 33A.4B and the two 33A.5A `Articulation_*UpperLeg_5` keys were retired. Four aquatic/deep contour keys replace those eight. The body goes from 55 to 51 shapes. All retained shape coordinates, including shoulder and scalp, match the starting Blend. The audit also confirmed identical bind vertices, UVs and polygons for body, cap and cap number, identical cap weights and all 66 bone bind frames. [Structural diagnostics](HIP_DEFORMATION_STRUCTURAL_DIAGNOSTICS.md) · [Source integrity](Evidence/Milestone33A5A1/Source-integrity.json)

## Matched Unity evidence

The top rows show 33A.5A and the bottom rows show the candidate. The views use the same framing, lighting, phase and original swimsuit. Close crops use 90° side azimuth, 45° front three-quarter and 145° rear three-quarter with a common 4° pitch. Sitting uses the clip midpoint at 87.51°. Aquatic captures use the most flexed sampled phase of each motion. Standing and the two stroke checks use full-length views.

| Studio motion | Minimum triangle area, % of bind | Peak triangles below 35% | Peak triangles above 200% |
| --- | ---: | ---: | ---: |
| [Sitting](Evidence/Milestone33A5A1/Sitting.png) | 16.44 → 18.33 | 11 → 35 | 6 → 10 |
| [Eggbeater](Evidence/Milestone33A5A1/Eggbeater.png) | 11.04 → 10.63 | 13 → 9 | 3 → 3 |
| [Possession](Evidence/Milestone33A5A1/Possession.png) | 12.38 → 10.61 | 13 → 6 | 2 → 3 |
| [Receive](Evidence/Milestone33A5A1/Receive.png) | 11.04 → 10.76 | 13 → 10 | 3 → 3 |
| [Pass](Evidence/Milestone33A5A1/Pass.png) | 11.04 → 10.76 | 13 → 10 | 3 → 3 |
| [Shoot](Evidence/Milestone33A5A1/Shoot.png) | 11.04 → 10.76 | 13 → 10 | 3 → 3 |

At the matched Sitting midpoint the Blender reconstruction measures anterior strand bend at 32.84 → 17.88 mm, anterior nonadjacent triangle crossings at 12 → 1, and a local patch volume proxy at 4,471 → 4,247 cm³ against 3,996 cm³ with the hip corrections off. The improvement is clearest at the hem in the side and rear three-quarter captures. The remaining crease still compresses across several triangles. At 90° the Unity crop shows 16 → 40 triangles below 35%, even as the bend proxy and crossings improve in the Blender crop. In the aquatic crops the visual change is subtler, with some remaining medial folds during the wide alternating motion.

The Unity sweep includes 0°, 30°, 45°, 52°, 60°, 70°, 80°, 87° and 90°. The actual 87.51° Sitting frame is captured separately. The sampled unilateral sweeps hold the other hip at 30°, where that side's new shapes stay off. Bilateral sweeps reach full deep fit on both sides. All nine Studio motions preserve the sampled bone transforms at six-decimal precision. Maximum positional mesh differences over 32 samples are 1.68 mm in Standing, 1.25 mm in Swimming and 1.48 mm in Sprint, from the local weights. The new shapes remain at zero in these three motions. The waist and leg opening and the original texture and stripe mask carry through the close striped-kit capture.

[Standing](Evidence/Milestone33A5A1/Standing.png) · [Swimming](Evidence/Milestone33A5A1/Swimming.png) · [Sprint](Evidence/Milestone33A5A1/Sprint.png) · [Flexion sweep](Evidence/Milestone33A5A1/Flexion-Sweep.png) · [Kit](Evidence/Milestone33A5A1/Sitting-Kit-Customization.png) · [Motion verification](Evidence/Milestone33A5A1/Motion-verification.txt)

## Production verification

- Unity 6000.6.7f1 strict compilation passed. The saved production validator found three enabled scenes, no missing scripts, a valid Humanoid Avatar, the shared prefab wired to all fourteen arena starters and sixteen Studio moves. The arena, MainLobby, Boot and build settings files and the production avatar asset references retained their existing bytes or metadata.
- Boot > Play > Quick Match entered live play with the same mesh and 51 shapes on twelve field starters and both keepers. Sixteen reserve actors were present. A live hip shape reached 97.39%. Synthetic pointer events drove the real joystick and Sprint handlers in the advancing match. The fixture returned to MainLobby and verified the real profile and backup hashes. The original keyboard probe was inconclusive in this Editor run. The manual guide includes WASD and Left Shift.
- The comparison camera is a Studio diagnostic. The Quick Match screenshot is the actual Game view. Physical Android review and a full-length match remain untested. Unity was returned to saved Edit Mode with Boot as the normal Play entry. The final Console showed zero errors and one audio-device reset warning.

[Quick Match Game view](Evidence/Milestone33A5A1/Quick-Match.png) · [Quick Match checks](Evidence/Milestone33A5A1/Quick-Match-verification.txt)

## Review and file inventory

In Unity press Play, then choose **Team > Athlete Studio > WPS Athlete 002**. In **Sitting > Legs**, choose **¼×** and pause near the midpoint. Compare the tissue just outside and below the original leg opening with the matching rear three-quarter and side views. Repeat through **Eggbeater**, **Possession**, **Receive**, **Pass** and **Shoot**. Then use the normal **Play > Quick Match** route and check the movement at gameplay scale. The guide lists the exact framing, kit checks, controls and sign-off criteria.

[Manual test guide](MILESTONE_33A5A1_MANUAL_TEST_GUIDE.md) · [Every modified file and its purpose](MILESTONE_33A5A1_FILES.txt) · [Live handoff](MILESTONE_33A5A1_LIVE_HANDOFF.md)
