# Milestone 33A.4C checkpoint report

## Baseline and diagnostic isolation

Git HEAD at entry was `256ce25062821536693f3f9ea498af9910b7f686` on `main`, tracking `origin/main`. The complete 33A.4B Studio candidate and reports were already present as uncommitted work. The TMP fallback asset also had a pre-existing modification. The running Studio mounted `Studio Athlete 33A4B.prefab` and `StudioAthleteDynamic.fbx`, sourced from `NextGenerationPilot_33A4B.blend`. The same Humanoid avatar mapping and `StudioHeadUpFreestyle` and `StudioSprintFreestyle` motions drive the comparison. The artist's model remains the anatomical reference.

The verifier sampled 512 evaluated Studio poses per retained candidate, 32 per movement. It also rendered 192 33A.4B poses with morph correctives disabled. The approved animation and hands or leg presentation run first, followed by the Studio action and the existing pose-corrective drivers. The sampled skin matrices therefore include the visual pose that Unity actually skinned. There are separate evidence sheets for revised weights with morphs disabled and for the intermediate-bone trial.

The shoulder defect persists with the morphs disabled. In the source mesh, mean humeral weight is approximately 32.5% in one lateral anterior pec sample, 16.9% in the corresponding rear underarm sample, and 88.4% on the lateral deltoid. Rotation relative to the chest puts those neighboring regions on conflicting trajectories. Selected difficult samples showed up to roughly 65° of rest-relative humeral roll. Earlier direction-only shapes could not distinguish similar reaches with distinct roll. Later full-rotation residuals improved some folds while the underlying mixed influences continued to compress the attachment. Direct reweighting and an intermediate-bone skinning trial each worsened visible or measured deformation in important poses. The exact share attributable to anatomical joint placement and topology remains unproven. [Uncorrected crawl](Evidence/Milestone33A4C/Linear-Swimming.png) · [Revised weights only](Evidence/Milestone33A4C/RevisedWeights-Swimming.png) · [Intermediate-bone trial](Evidence/Milestone33A4C/Volume-Goalkeeper.png) · [Skinning reference](https://binh.graphics/papers/2016s-cor/)

The seated hinge also persists with correctives disabled. The measured hip center is ±0.119 m lateral and 0.967 m from the base. The rear-crease sample has about 77.7% mean pelvis weight and 22.3% femoral weight. The front crease was about 62.8/37.2%. At deep flexion the differences across that transition compress the front crease and produce the apparent lower hinge. The data support a deformation contribution and leave the anatomical pivot's individual contribution open. [Sitting with morphs disabled](Evidence/Milestone33A4C/Linear-Sitting.png)

## Selected 33A.4C surface

The active variant keeps the original bind points, weights, 66-bone rig, topology, UVs, masks, fitted garment, cap, material assignments and earlier shape deltas. The offline fit starts from the evaluated 33A.4B surface. It locally fairs sharp ridges, eases candidate crossings and projects newly overloaded triangles toward the measured area range before converting the changes into skin-space blend shapes. The shoulder targets interpolate against the humerus and clavicle frames. The hip targets interpolate across forward flexion and abducted rotation relative to the pelvis. Neutral fades prevent any static target from changing standing.

The matched standing sheets and the recorded kinematic tables for elbow, wrist, knee, ankle and toe endpoints are byte-identical. The hip result softens the seated gluteal-to-hamstring transition and reduces localized crease compression while preserving the original suit. The swimmer shows rounder transitions in some catch and recovery poses. **Task A remains partial** because forward reach and elevated arm poses still contain visible angular axilla folds and in some cases a flattened deltoid transition. **Task B shows a verified improvement** with a residual deep seated crease. Final anatomical acceptance is open. [Standing before](Evidence/Milestone33A4C/Before-Standing.png) · [Standing after](Evidence/Milestone33A4C/After-Standing.png) · [Sitting before](Evidence/Milestone33A4C/Before-Sitting.png) · [Sitting after](Evidence/Milestone33A4C/After-Sitting.png) · [Eggbeater](Evidence/Milestone33A4C/After-Eggbeater.png) · [Aquatic jump](Evidence/Milestone33A4C/After-Jump.png)

| Matched case | Peak triangles above twice bind area | Peak triangles below 35% of bind area |
| --- | ---: | ---: |
| Sitting hip | 6 → 6 | 31 → 14 |
| Eggbeater hip | 4 → 3 | 17 → 15 |
| Jump hip | 3 → 2 | 14 → 6 |
| Normal crawl shoulder | 165 → 146 | 56 → 53 |
| Sprint shoulder | 167 → 142 | 57 → 48 |
| Shoot shoulder | 42 → 38 | 34 → 26 |
| Raised keeper shoulder | 196 → 179 | 34 → 34 |
| Block shoulder | 193 → 175 | 34 → 37 |

The metrics count both sides per sampled frame. They supplement the visual comparison. The synthetic diagnostic advanced the 33A.4C hip from relaxed stand to sampled seat over 32 steps in the actual Unity skinning path. The side and rear progression is continuous in the rendered sheet. The largest tracked hip-vertex step was 16.64 mm across the intentionally changing joint pose. The check does not establish behavior for every possible direction or combined load. [Progressive flexion sheet](Evidence/Milestone33A4C/Progressive-Hip-Flexion.png) · [Progression CSV](Evidence/Milestone33A4C/Progressive-Hip-Flexion.csv) · [Per-frame counts](Evidence/Milestone33A4C/After-deformation.csv)

The front head-width results are unchanged at about 0.186 m with unit head transform scale. The same-camera comparison supports an apparent proportion issue from foreshortening and the broad shoulder and chest silhouette. Studio's head-on Full view now uses a tighter orthographic frame for the prone swimmer. The fixed-scale evidence cameras, Upper preset, geometry, neck and head pose are preserved. [Head measurements](Evidence/Milestone33A4C/After-head.csv) · [Front Studio frame](Evidence/Milestone33A4C/Studio-Swimming-Front.png)

The next unresolved anatomy work would benefit from a localized sculpt of the high-load axilla crease in measured keeper and forward-reach poses, with explicit skin-contact verification before bake. A change of joint position would need separate endpoint preservation evidence. No later milestone was started. [Crawl before](Evidence/Milestone33A4C/Before-Swimming.png) · [Crawl after](Evidence/Milestone33A4C/After-Swimming.png) · [Sprint](Evidence/Milestone33A4C/After-Sprint.png) · [Shot load](Evidence/Milestone33A4C/After-Shoot.png) · [Raised keeper](Evidence/Milestone33A4C/After-Goalkeeper.png)

## Integration and regression coverage

Boot > Team > Athlete Studio mounts `Studio Athlete 33A4C.prefab`, `StudioAthleteArticulation.fbx` and the unchanged 33A.4 motion takes. All 16 movement previews, three playback rates, orbit, zoom, pause, replay, camera presets, colors, stripes, cap controls, simulated pinch, Escape and X were checked through the Studio. The 2340 × 1080 inset check covered 51 controls. The normal launch used a memory profile and found 14 production starters and no lingering Studio objects. [Manual controls](MILESTONE_33A4C_MANUAL_TEST_GUIDE.md) · [Actual Studio](Evidence/Milestone33A4C/Studio-Standing.png) · [Landscape](Evidence/Milestone33A4C/Studio-Landscape-2340x1080.png)

The profile-free arena fixture verified upright tread, swimming, sprinting, turning, pickup, dribble, automatic gather, physical shot and pass, fake, swept steal, block and recovery, and high keeper deflection. The fitted in-water thrust fixture still rose 0.452 m and returned to tread. These are focused Windows Editor cases. [Movement](Evidence/Milestone33A4C/After-live-swim.txt) · [Physical release](Evidence/Milestone33A4C/live-grip-and-movement.txt) · [Fake and steal](Evidence/Milestone33A4C/live-fake-and-steal.txt) · [Block](Evidence/Milestone33A4C/live-block.txt) · [Keeper](Evidence/Milestone33A4C/live-keeper.txt) · [Thrust](Evidence/Milestone33A4C/live-aquatic-thrust.txt)

## Performance and preservation

The candidate has 66 bones, 13,044 body triangles, 16,132 equipped triangles, four shared materials and three skinned renderers. Twenty-four targets are added to the 29 already present. The four pose regions, shape masks and B-to-C deltas are fitted to this body. The sampler, pose interpolation and constrained surface fitting can be reused with each athlete's own landmarks and evaluated poses. Runtime uses Unity blend shapes and joint quaternion weights. There is no per-frame mesh reconstruction. [Studio baseline timing](Evidence/Milestone33A4C/Before-performance.csv) · [Studio candidate timing](Evidence/Milestone33A4C/After-performance.csv) · [Live frame timing](Evidence/Milestone33A4C/After-Live-Swim-Perf.csv)

The 450-frame Windows Studio sample measured 1.930/2.282/2.850 ms median/p95/maximum at baseline and 1.884/2.223/8.230 ms for 33A.4C. The corrective driver increased from 2.5/2.9 µs to 5.1/6.4 µs median/p95. Frame allocation median was 9,191 B for both; those counters include the Editor and verification. The short live sample recorded 180 sustained swim/sprint frames at 7.728/9.238/9.888 ms and 5.8/8.0 µs corrective CPU median/p95. GPU deformation cost, phone performance and broad contact coverage remain open.

The project compiled in Unity 6000.6.7f1 with zero compiler errors and warnings. The final Console had zero errors and three warnings from repeated FMOD output-device initialization. The fresh final fixtures produced no new exceptions. Unity is in saved OlympicMatchArena Edit Mode with temporary auto-tick disabled and Boot as the normal Play entry. The installed Unity CLI, Pipeline skill and Play-mode verification guide were used for the runs.

The production arena keeps GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and the starting scene hash. The real profile and backup match their starting fingerprints. Original source, earlier Blender assets, Actions and the roster carry forward. No Git writes occurred. [Exact changed paths](MILESTONE_33A4C_FILES.txt) · [Live handoff and fingerprints](MILESTONE_33A4C_LIVE_HANDOFF.md)

## Proposed commit message

```text
Refine Athlete 002 shoulder and deep-flexion surfaces

Preserve the approved 33A.4B bind mesh, garment, rig and motion
through a separate editable Studio candidate. Fit local shoulder
and hip shapes from evaluated Unity poses using ridge, contact
and area constraints. Frame head-on swimming more closely in
the existing Full preset.

Record matched Studio comparisons and profile-free gameplay
checks. Document the remaining axilla and deep-flexion limits
and preserve the production roster and hub state.
```
