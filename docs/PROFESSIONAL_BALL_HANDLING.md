# Professional physical ball handling

The 33A.5C.2 continuation adds an independently fitted water grip, shares the evaluated hand with keeper and restart carriers, and reconciles early wet ownership against actual reach. The earlier calibration and implementation notes below record the original field-player path. [Current contextual grip](CONTEXTUAL_BALL_GRIP_AND_RECEIVING.md)

33A.5C.3 uses the same fit from above the ball for keeper surface control. It rotates the supported hand into distribution. Field pickup keeps its underhand approach, while the hip shot has a short separate surface-load pose. [Shooting and keeper transitions](PROFESSIONAL_SHOOTING_VARIATIONS.md)

## Ball and ownership

The men's ball standard in the November 2026 World Aquatics rules is 0.68–0.71 m circumference and 0.400–0.450 kg. Circumference divided by π gives 0.21645–0.22600 m diameter. OlympicMatchArena uses a 0.220 m sphere, a 0.450 kg rigidbody and the existing yellow competition ball art. Its root and parent scales are one. The branded mesh's maximum world extent matches the sphere, with sub-millimeter variation on the other axes from tessellation. The Studio and replay use the same mesh. Studio scales it from `BallController.CompetitionRadius`. Replay copies the live render hierarchy and scale. [World Aquatics, Part Six §21.2](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf#page=251)

`BallController` owns pickup, possession, water/air movement and the single release. The visual rig provides a sampled physical grip center when the current owner is holding the ball. On swimming and sprint-leading frames, the established control rules put the ball ahead of the athlete near the water, and the ordinary fitted stroke and wrist pose run. The same ball gathers when lead control ends. The ball retains its existing float-center height. Radius-dependent wall, water, goal and player contact paths read the collider radius.

## Hand fit

The right-hand ball grip previously used an estimated offset behind the knuckles, one curl multiplier across four digits, and no thumb fit. The evaluated baseline Studio hand put palm and thumb skin inside the ball by over 16 mm while the index and middle tip samples sat more than 55 mm away. The 33A.5B calibration derives the supported surface from weighted mesh points, the wrist bind matrix and a 0.110 m sphere. It solves each phalanx independently with limits on flexion, spread and local skin distortion. A region may touch with only a few vertices, as expected when a curved ball meets finger pads.

The shared prefab contains the two hand calibrations serialized by `AthleteHandPresentation`. Field ball actions use the right fit and its mesh-derived palm, knuckle and thumb directions. `WaterPoloThrowPose` uses the calibrated contact center in the two-link arm solve. The settled grip sits nearer the shoulder and supports the rear-side surface. Wet pickup uses an underhand scoop. Catch, control and peel use staggered flexion across the individual digits. Uncalibrated rigs and keeper actions retain their existing paths. The left fit is available for future athletes.

A loose-ball approach can start the open scoop before possession. After an existing physical wet pickup or the end of dribble, the held ball and visual hand use a shared path from the original world-space float point. This reconciles the case where the pickup radius grants ownership before the hand can arrive. The visual surface blend lasts up to .22 seconds. The .13-second gather used by the command queue stays in place. [Current grip and throwing reference](WATER_POLO_GRIP_AND_THROWING_BIOMECHANICS.md)

The branded surface turns with the settled wrist while held. `BallController` resumes its ordinary visual rolling behavior in dribble and flight. Ball rotation changes no possession, velocity or release inputs.

## Refit another body

1. Export that athlete's Unity mesh positions and wrist-relative bone bind matrices. The verification utility shows the reference for WPS Athlete 002.
2. Map the imported vertices back to the editable Blender body by bind position. Use the hand and finger skin groups to isolate the actual palm, pad and tip regions and measure the authored geometry.
3. Run the sphere fit in `Tools/Art/FitAthleteBallGrip.py` against the matching Blender body. Review the resulting per-joint rotations, edge strain and signed surface distances. The serialized `Athlete002BallGrip.json` contains the two fits for 002.
4. Bind that body's calibration to its shared prefab. Verify the actual evaluated mesh at multiple headings, dry receive and release before integrating another roster model.

The runtime uses cached references and bounded quaternion blends. The offline fit and Unity verification read the mesh. The player does not bake meshes to solve grip. Evidence reports signed vertex clearance to the sphere, where negative indicates penetration and within 3 mm counts as a sampled contact. That sample band reflects the mesh tessellation and does not establish exact continuous surface contact between vertices.

[Current milestone report](MILESTONE_33A5C1_FINAL_REPORT.md) · [Historical 33A.5B fit](MILESTONE_33A5B_FINAL_REPORT.md) · [Throwing and receiving](PROFESSIONAL_THROWING_AND_RECEIVING.md)


## Surface recovery

Direct and automatic loose-ball recovery share the calibrated scoop reach test in the swimmer physics frame. It estimates available reach from the active shoulder, arm length and fitted grip. The throwing-side lateral corridor and forward cross-body corridor preserve space for the observed approach. Physical catches, rule awards and steals retain their own eligibility. The staged opening racer can turn toward a displaced loose ball and the existing gather begins at the live sphere position. See the [production recovery comparison](MILESTONE_33A7A2_FINAL_REPORT.md).
