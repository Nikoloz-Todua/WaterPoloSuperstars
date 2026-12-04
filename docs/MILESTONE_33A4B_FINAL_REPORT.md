# Milestone 33A.4B checkpoint report

## Scope and starting state

Work started at `256ce25062821536693f3f9ea498af9910b7f686` on `main`, tracking `origin/main`. The only reported working-tree change at entry was `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`. It was outside this milestone. Git commands were read-only.

The 33A.4 commit already contained the editable weighted candidate, Studio prefab and two corrected crawl takes, plus passing recorded grip, movement, fake/steal and keeper results. The 33A.4 handoff lacked a completed final report. At the start of this session, Boot mounted that candidate in the Studio. A fresh Unity run captured 360 evaluated poses and three 180-frame Studio samples. A fresh isolated arena run also passed normal and sprint swimming, turning, deceleration, pickup, sprint dribble and gather.

## Dynamic anatomy

**Implemented and verified in Unity, with visual acceptance pending.** `NextGenerationPilot_33A4B.blend` adds 18 shapes. They export to `StudioAthleteDynamic.fbx` and are bound in the separate `Studio Athlete 33A4B.prefab`. The source audit matched all 6,524 body bind vertices, polygons, UVs, the 66 bone bind frames, base weights, existing shapes, and cap and number meshes. All new targets start at zero in the Blender source. The matched before/after Unity standing contact sheets are byte-identical.

**Hip and upper thigh.** The femoral centers sit at ±0.119 m lateral and 0.967 m high. The measured surface crease appeared farther down because deep flexion compresses and changes leverage across the broad pelvis-to-femur weight transition. The individual contribution of anatomical pivot placement remains unproven. The new variant retains the bind pivots and the approved base weights. Its offline targets represent narrow seated flexion and outward eggbeater flexion independently. They distribute correction into the posterior hamstring and gluteal region, permit front crease compression and leave the central saddle continuous. The side-view buttock-to-thigh silhouette has a gentler transition. Local creases remain near the lateral groin and rear fold. The garment uses the existing continuous surface and mask.

| Matched Studio case | Peak triangles above twice bind area, before → after | Peak triangles below 35% bind area, before → after |
| --- | ---: | ---: |
| Standing hip region | 0 → 0 | 0 → 0 |
| Sitting hip region | 13 → 6 | 27 → 31 |
| Eggbeater hip region | 4 → 4 | 17 → 17 |
| Jump hip region | 13 → 3 | 10 → 15 |
| Crawl shoulder region | 161 → 146 | 60 → 46 |
| Sprint shoulder region | 156 → 142 | 54 → 44 |

The hip measurements above use the 33A.4 checkpoint including its seated shapes. The older 54/60 figures used the prior weights-only comparison. The deeper hip compression and most difficult armpit poses still warrant close review. Area counts flag distortion and do not certify contour quality or self-contact. [Sitting before](Evidence/Milestone33A4B/Before-Sitting.png) · [Sitting after](Evidence/Milestone33A4B/After-Sitting.png) · [Eggbeater after](Evidence/Milestone33A4B/After-Eggbeater.png)

**Shoulders.** Recovery creates different humeral rolls at similar arm directions, and the previous direction-only correctives cannot distinguish those poses. In the source mesh the outer pectoral and axillary transition still shares some humeral influence. For example, mean upper-arm influence in one lateral anterior patch around x = 0.20 m and z = 1.50 m is about 0.40. The new full-quaternion fit uses six independent targets per shoulder. It anchors medial chest and back tissue, carries the rounded lateral shoulder with the humerus and limits bind-space gradients where the dense armpit surface meets the arm. The shoulder and chest behave more independently across difficult frames. Residual axilla folds and some flattened or angular deltoid transition remain at forward reach and recovery. The clavicle rig placement and sampling, shoulder width, trapezius and the authored arm timing are preserved. [Front comparison](Evidence/Milestone33A4B/Matched-Head-and-Shoulders.png) · [Recovery before](Evidence/Milestone33A4B/Before-Swimming-Recovery.png) · [Recovery after](Evidence/Milestone33A4B/After-Swimming-Recovery.png)

**Head, wrist and swimming posture.** Both variants measured unit head scale and a projected front width of 0.18610–0.18613 m during swimming, with 0.18611 m standing under the same orthographic projection. The face reads smaller within the prone upper-body silhouette and framing, with the head itself preserved. Live sustained free strokes put the sampled head joint about 0.058 m above the water and the chest joint about 0.131 m below it. Those are joint positions, so they do not establish the head or shoulder surface contact. No head enlargement or new water effects were applied.

The free-stroke palm now follows forearm pronation with a bounded share of the authored hand roll. Peak wrist deviation fell from 17.63° to 15.01° in normal and from 17.42° to 15.01° in sprint. Adjacent wrist rotation was also lower in the 120 Hz pose sample. Peak elbow travel remained 18.47 mm normal and 24.24 mm sprint, with unchanged upper-arm and forearm samples. The 33A.4 flutter and correctly oriented feet were preserved, including identical sampled maximum ankle steps in normal and sprint. Ball grip still owns its contextual hand pose. [Matched head metrics](Evidence/Milestone33A4B/head-and-shoulders.csv) · [Normal stroke measurements](Evidence/Milestone33A4B/After-stroke-diagnostics.csv) · [Pool swimming sequence](Evidence/Milestone33A4B/After-Live-Swim-Water-Sequence.png)

## Propulsion, Studio and gameplay

**Implemented.** The fitted leg solver keeps the same ordinary eggbeater oval and foot rhythm. Keeper readiness and raised blocking run a faster, more compact tread. Block, high keeper reach, and aquatic Jump blend toward a coordinated two-leg press and recover to alternation. Prone freestyle and sprint use their existing separate flutter. The fitted ceremony cast uses the same leg solver in the actual in-water thrust phase. Deck entry retains its own track. The Jump preview visibly rises and settles in the dry Studio. In the sampled Jump the maximum adjacent ankle step fell from 57.49° to 22.71°. Block steps reach 15.57° over its sampled 24-frame sequence, and further close review of quick ankle rolls and deep knee compression is open. [Aquatic mechanics](AQUATIC_PROPULSION_AND_ELEVATION.md) · [Jump before](Evidence/Milestone33A4B/Before-Jump.png) · [Jump after](Evidence/Milestone33A4B/After-Jump.png)

**Studio verified.** Boot > Team > Athlete Studio uses the updated prefab and 33A.4 stroke clips. Pointer orbit, wheel, simulated touch pinch, all 16 movement controls, 1×/½×/¼×, pause/replay, six swatches, stripe, cap colors/removal, two-instance kit draft, and Escape/X cleanup passed. Landscape 2340 × 1080 with simulated insets checked 51 controls for bounds, CanvasRenderers, overlap and wrapping. The normal menu route then launched OlympicMatchArena with 14 production starters and no Studio objects using a memory profile. Dry ball actions use the existing procedural solver and a display ball. Professional animation and contact polish remain open. [Studio screenshot](Evidence/Milestone33A4B/Studio-Standing.png) · [Landscape](Evidence/Milestone33A4B/Studio-Landscape-2340x1080.png) · [Manual controls](MILESTONE_33A4B_MANUAL_TEST_GUIDE.md)

**Focused live regression.** Upright tread, normal and sprint swimming, transitions, a 90° turn, deceleration, pickup, possession, sprint dribble and automatic gather passed in the production arena with a disposable fitted rig. Gather settled at a displayed 0.0000 m gap. Charge, one physical shot and one physical pass passed, with a displayed 0.0000 m release-origin delta. The lateral fake retained ownership, and the swept steal succeeded. A manual field block reached full weight, kept the opponent's possession and recovered to tread. The high keeper case produced one attempt and one physical deflection with a 0–0 score. The fixtures exercised existing short conditions and left broader keeper catch, lateral save, repeated-contact and full-match coverage open. [Movement](Evidence/Milestone33A4B/After-live-swim.txt) · [Release](Evidence/Milestone33A4B/live-grip-and-movement.txt) · [Fake and steal](Evidence/Milestone33A4B/live-fake-and-steal.txt) · [Field block](Evidence/Milestone33A4B/Live-Block-Elevation.png) · [Keeper](Evidence/Milestone33A4B/Live-Keeper-Elevation.png)

**Aquatic Jump verified in the pool.** The production ceremony fixture drove the fitted cast through an actual 0.452 m rise and recovery. An advancing 12-frame sequence includes the alternating preparation, paired press and return. [Thrust sequence](Evidence/Milestone33A4B/Live-Aquatic-Thrust.png) · [Kinematic samples](Evidence/Milestone33A4B/Live-Aquatic-Thrust.csv)

## Performance and preserved state

The Windows Editor samples compare the same arena movement fixture and one fitted athlete. Sustained normal and sprint frames stayed in one locomotion state with no observed backward phase steps. The final run observed one state across all 708 recorded frames, including the transitions.

| Sustained live strokes | Frames | Median frame time | p95 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| 33A.4 checkpoint | 185 | 7.611 ms | 8.549 ms | 9.459 ms |
| 33A.4B final run | 192 | 7.225 ms | 8.295 ms | 14.736 ms |

An earlier 33A.4B repeat recorded a 17.937 ms sustained frame. The final run measured `Animators.Update` across the scene at 415.2 µs median and 549.8 µs p95, without a matching baseline for that marker. The fitted leg solver measured 8.5/13.6 µs median/p95 against 13.7/19.6 µs in the checkpoint, and the added CPU corrective driver measured 2.5/3.4 µs. Studio manual Animator evaluation was about 47–48 µs median and 58–60 µs p95. The live frame allocation recorder includes the Editor and verifier. Median/p95 was 10,985/11,597 B, compared with 11,009/11,783 B at the checkpoint. The driver allocates its lookup state at bind time. GPU deformation cost and Android frame pacing remain open. [Studio performance](Evidence/Milestone33A4B/After-frame-intervals.txt) · [Live baseline CSV](Evidence/Milestone33A4B/Before-Live-Swim-Perf.csv) · [Live candidate CSV](Evidence/Milestone33A4B/After-Live-Swim-Perf.csv)

Unity 6000.6.7f1 compiled the project with zero compiler errors and warnings. The final Console reported zero errors and one FMOD output-device warning. An earlier in-Play script refresh produced transient null exceptions from the referee, water effects and fitted leg binding. The fitted leg solver now rebinds its derived axes after reload. The final fresh Play runs produced no new errors. The Editor is in saved OlympicMatchArena Edit Mode, with temporary auto-tick disabled and `Assets/Scenes/Boot.unity` as normal Play entry. Unity verification followed the installed Unity CLI, Pipeline and Play-mode verification guide.

The production arena GUID is `5c4d3741df6b7f54e8cfd34d391d78d1`. The arena and Boot scene hashes, real profile and backup hashes, original source assets, historical Actions, production roster and `old-plan.md` matched the starting state. The Studio work uses a separate editable variant and prefab. No Git writes occurred. [Exact changed paths](MILESTONE_33A4B_FILES.txt) · [Live handoff and preservation fingerprints](MILESTONE_33A4B_LIVE_HANDOFF.md)

The outstanding acceptance work is developer visual review of the new hip and shoulder poses, remaining local garment and axilla creases, broader device and motion coverage, and professional ball handling. The research-backed boost is a presentation model. It does not simulate water forces. Milestone 33A.5 and all later milestones remain outside this checkpoint.

## Proposed commit message

```text
Refine Athlete 002 dynamic anatomy and aquatic propulsion

Preserve the approved bind mesh, garment, cap and prior editable rig.
Bake hip and deltoid correctives from evaluated Unity poses, and
bind the new candidate in Athlete Studio.

Carry free-stroke wrist roll with the forearm while retaining the
authored recovery, flutter and contextual ball poses. Extend the
existing eggbeater into a timed press for blocks, keeper saves and
in-water elevation without changing match or contact authority.

Record matched Studio and profile-free arena verification, including
rendered movement, frame pacing and remaining anatomy review limits.
```
