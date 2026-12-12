# Milestone 33A.6A final report

## Competition Pool Surface

33A.6A is the water-visual follow-up to the shipped 33A.6 aquatic interaction milestone. The starting checkpoint was a512a516e1682df8ef0d0efba66ea12b93f61abc. The earlier uncommitted 33A.7A.2 gameplay and documentation changes remain in the working tree. The uploaded reference screenshots were unavailable in this turn. The visual brief supplied the color, contrast and readability targets, with the official Singapore final page as competition context. [World Aquatics](https://www.worldaquatics.com/videos/4322734/highlights-spain-vs-hungary-mens-gold-medal-match-world-aquatics-championships-2025)

The production change is in PoolWaterVisuals.TuneInteractiveFinish. It applies to runtime clones of CompetitionPool_High, CompetitionPool_Balanced and CompetitionPool_Low using the existing UberStylizedWater shader. Both OlympicMatchArena and PracticePool enable the shared finish. Quick Match retains profile-controlled planar reflection. Practice uses the existing non-planar path. Athlete Studio is dry and opens the water-enabled Practice Pool through its normal button.

The finish uses a cooler shallow blue and denser deep tint. The existing exponential world-depth blend reaches that tint sooner, with its distance value reduced from 2.15 to 1.28 m. This lowers the contrast of submerged limbs and floor tiles while keeping the exposed ball and cap clear. The finish adjusts the existing animated normal and refraction strengths, softens distant distortion, reduces caustic intensity and concentrates more of the reflective response at shallow view angles. It adds no render pass, texture, geometry, water volume or shader variant. The existing height field, shader sampling budget, nominal waterline and physics are preserved.

## Rendered and runtime verification

Both normal Boot routes were exercised in the Windows Editor. Seven matched Game view pairs cover wide broadcast, medium gameplay, low floating-ball and half-submerged detail, 6.00 m/s open-water sprint, goal area, Practice Pool and close Practice Pool inspection. Each pair uses the same paused simulation state and camera. The closer angles and goal positions are staged for comparison. The yellow ball, cap colors, ropes and tile boundaries remain visible in the inspected frames. Visual quality remains for the developer to judge. The close screenshots show underwater visibility through the surface. They do not evaluate a submerged camera volume.

Quick Match used fourteen registered athletes. Practice Pool registered five participants with drill-dependent activation. The physical waterline was Y 0.000 m in both observed scenes. The routed comparison fixture successfully exited Practice Pool to Studio.

## Windows performance

Each finish captured 48 frames per quality tier and scene after a 16-frame warm-up, in sequence on the same Editor session. These are whole-game samples with varying gameplay and Editor overhead. The most relevant High readings follow.

| Windows Editor High | Previous | Tuned |
| --- | ---: | ---: |
| Quick Match median frame interval | 8.77 ms | 8.82 ms |
| Quick Match p95 frame interval | 11.66 ms | 9.63 ms |
| Quick Match median GPU timing | 0.98 ms | 1.05 ms |
| Practice median frame interval | 2.18 ms | 2.15 ms |
| Practice p95 frame interval | 2.52 ms | 2.58 ms |
| Practice median GPU timing | 0.72 ms | 0.72 ms |

Low and Balanced were also sampled. The measurements showed no sustained Editor frame-time increase requiring a change to the rendering path. They do not establish a device budget. Android GPU bandwidth, low-tier clarity, sustained thermal behavior and hardware validation remain open. [Raw timing](Evidence/Milestone33A6A/Matched-frames.csv)

[Evidence index](Evidence/Milestone33A6A/README.md) · [Manual guide](MILESTONE_33A6A_MANUAL_TEST_GUIDE.md) · [Changed-file manifest](MILESTONE_33A6A_FILES.txt)

## Gameplay regressions and Editor state

- Strict Unity compilation passed. All six Edit Mode tests passed.
- Quick Match verified short and long passes, tactical AI passing, charged shots, receiving into a shot, fake-to-shot, a staged steal and the wet center entry. The goal/replay fixture verified a staged keeper contact through the production deflection API, a goal and 65 advancing replay frames. The ordinary free-throw fixture verified stopped period and possession clocks while off-ball movement continued. These are focused scenarios.
- Practice Pool route and exit passed twice in the matched water fixture. The separate input walkthrough exercised swimming, sprinting, shooting and shooting with a keeper. One run reached forward and return passing and exited to Studio, then failed a combined progression/kit comparison after the profile-isolated Quick Match session. A clean Boot rerun reached the passing drill before its wet-pickup fixture timed out. The complete walkthrough is partially verified. The routed visual evidence, normal entry and exit, and match-profile hash checks succeeded.
- Unity is in saved Edit Mode with OlympicMatchArena open and Boot.unity configured as the normal Play entry. HEAD is unchanged. No Git writes occurred.

[Quick Match actions](Evidence/Milestone33A6A/Quick-Match-actions.txt) · [Keeper and replay](Evidence/Milestone33A6A/Quick-Match-keeper-replay.txt) · [Ordinary restart](Evidence/Milestone33A6A/Ordinary-restart.txt) · [Practice input trace](Evidence/Milestone33A6A/Practice-fixture.txt)
