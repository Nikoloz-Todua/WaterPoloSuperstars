# Milestone 33B.1.2 — Final technical report

## Status

Implemented environmental candidate in the saved production arena and shared Practice Pool water path. Awaiting developer visual acceptance. The Windows Editor Game View shows the disappearance of dotted hand graphics and painted white wake decals, brighter blue water, traveling optical disturbances, a more attenuated underwater view, simplified goals and cleared exclusion corners. The surface response still looks restrained compared with competition photography at close range, especially small aerated splashes and shoulder coverage. This is a candidate for visual review.

## Baseline, references and scope

Starting checkpoint 97660e1, with incoming uncommitted 33B.1.1 athlete and presentation work. Read both 33B handoffs and historic water material tuning from 25dd2b3 and 97660e1. Captured rejected Game Views before editing. Historical shallow/deep colors and depth were (.028,.29,.50,.20), (.008,.094,.25,.88), 1.28. The rejected runtime used additional dark shader tint, .93 depth and its analytic stamp-driven geometry. The production contact shader explicitly rendered ring ridges and periodic dots and V-shaped white wake quads. These contributions were removed from both production pools. Historical prototype fallback rendering remains available in legacy PrototypePool.

All eight supplied images were visually inspected. The Paris 2024 and Tokyo 2020 photos established the bright turquoise direction, dark swim markings, white coping and blue goal cord, the indoor arena photo established the light blue deck, and the swimming close-ups established irregular localized disturbance and submerged attenuation. Compared actual Game View footage to them. The supplied GTA VI links were treated as inspiration for displacement only. The first video page was accessible without frames, the second unavailable.

Technical and equipment references consulted:
- [NVIDIA GPU Gems, Chapter 1](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-1-effective-water-simulation-physical-models) — coarse geometry and small normal-wave detail.
- [Malmsten competition floating goal](https://malmsten.com/en-US/products/p/water-polo-us/goals-us/water-polo-goal-malmsten/2481/2482/1511003) — white frame, floating support and rear stabilizing structure.
- [World Aquatics current regulation index](https://www.worldaquatics.com/rules/competition-regulations) identifies the November 2026 revision. Its PDF could not be retrieved with the research tool. [February 2026 water polo extract](https://www.bwpl.org/uploads/2/6/5/9/26598283/water_polo_rules_extract_from_2026-02-18_world-aquatics_cr-final.pdf) Articles 2.5, 20.6–20.8 describe water-based entry and substitution areas. Field and governing rules remain under the existing match system.
- [Paris water polo competition pool photograph](https://commons.wikimedia.org/wiki/File:Swimming_pool_Paris_La_D%C3%A9fense_Arena_-_Water_polo_at_the_Paris_2024_Summer_Olympics_%E2%80%93_Women%27s_tournament.jpg), [World Aquatics 2024 equipment photographs](https://resources.fina.org/fina/document/2024/10/15/4f452933-f5a4-4e60-8eed-6dc172375fce/PressKit_WP_A4_2024.pdf#page=6).

No changes to athlete assets, animation authoring, authoritative movement, ball physics, scoring, clock, gameplay selection, match result, or cinematic sequence assets were introduced in this milestone. The only exchange-system change is reading the environmental side coping anchor. Existing uncommitted athlete work remains present.

## Technical implementation

- WaterSurfaceDisplacement is one bounded CPU height/vertical-velocity field. Semi-implicit finite difference update at 40 Hz, CFL-limited wave speed up to 2.8 m/s, damping and a three-cell absorbing perimeter. Pressure pulse inputs use final evaluated contact positions, shoulder roll and actual chest motion, horizontal motor velocity, sampled hand crossings, foot depth, body surge and authoritative ball impacts. Contributions overlap before integrating. Heights are capped to ±15.5 cm and visual normals use the central difference of height. Approximate spacing is 0.36/0.27/0.20 m for Low/Medium/High with caps 144×224 cells. Upload scheduling uses 20/30/50 Hz ceilings. There are no per-athlete grids, readbacks or unbounded particles.
- WaterContactPresentation retains the 1,536-event bounded, pause-aware history for live/cast/replay. All field impulses are independent of camera culling. Replay seeks warm up for at most 2.5 s and then advance by recorded time. The physical waterline is unchanged. A physical contact cannot be repeatedly triggered by its own rendered crest.
- WaterContactMesh and PoolContactWater now render only tiny directional, gravity-driven droplets, attenuated bubbles and brief irregular impact aeration. No animated painted rings or wake quads in the production path. Low retains the height field and reduced droplets. Effects and frame counts remain bounded.
- PoolWaterVisuals reuses the existing runtime quality material clones and underwater camera-scoped exponential fog. It restores fog state after the camera. The water shader uses the actual mesh slope for refraction, reflection and moving light facets alongside the existing normal textures. Underside rendering approximates internal reflection and the Snell window. No global lighting redesign or new reflection cameras.
- Dedicated scene-scoped blue deck, pool ceramic and dark navy marking assets refine the immediate pool surround. Existing tile texture/micrograin supplies fine variation. The redundant thin floor inlay is disabled, lane T markings and white recessed drainage remain. The competition/entrance color lanes and arena architecture remain.
- The goal mouth is still 3×0.9 m, with original collision and score geometry. Each production goal has one enclosed subdivided blue cord mesh with a clean open front and existing premium white frame, floats and rear structure. Duplicate original float/stay renderer disabled. Existing side and roof panels are legitimate. GoalNetReaction observes evaluated ball contact with the scored-ball pocket, plus frame impacts behind the opening near side/back planes. It applies a localized traveling damped displacement to nearby net vertices with fixed edge weights, also sampling the recorded presentation time in replay. No per-knot bodies and no authoritative ball forces.
- Both raised corner landing assemblies are disabled. Red water ropes and referee field markers remain. Local redundant entry ramp triangles are removed from each facility's existing rubber batch using a filtered mesh. The existing physical exchange now enters and exits at the actual x=12.50 m side coping at both ends; route anchors retain bench access. Existing gate assignment and swimming route remain under MatchRules.

## Fresh validation

All tests used Windows Editor 6000.6.7f1 and 1948×1053 D3D12. Evidence is in [Milestone33B12](Evidence/Milestone33B12/README.md). Simulation fixtures use isolated in-memory progression. No real profile or backup writes were required. The historical 33B.1 profile hashes differ from those present in the working environment; fresh keeper/substitution/goal/exclusion fixtures explicitly verified both file hashes unchanged. During and final hashes match.

| Gate / action | Observed result |
| --- | --- |
| Calm water | Empty-equivalent fixture hid the 14 live athlete renderers and switched contacts Off for the capture. Pre-entry ceremony also captured. Brighter cyan-blue and no water stamps. |
| Stationary / ordinary / sprint / turning | From matched production routes, local absolute surface peaks measured 2.1 mm idle, 120.8 mm at 4.0 m/s, 155 mm capped at 6.0 m/s, 125.5 mm during turn. Moving reflections and lane distortion visible in advancing views. |
| 14 athletes | 78 advancing frames per tier, actual broadcast capture and overlapping waves with 14 starters. Low retains displaced geometry. |
| Practice Pool | Normal 4 m/s and 0.118 m peak; sprint 6 m/s and 0.155 m peak. Actual Studio → Practice → Free Swim → Ball Handling route passed. |
| Contact | Final physical ball drops strength 0.434 and 1.0. 57/60 hand entries and 595 wake emissions. Eggbeater, reversal, sprint, underwater and pause/Off verified. |
| Entry | Existing production ceremony advanced 371 frames through entry, registered 14 contacts and reached warmup, left/right contact history 24/17 and 597 stamps. |
| Net | Latest focused actual shot scored 1–0. Maximum recorded live vertex displacement 0.068 m and replay 0.136 m. Both replay angles advanced and final replay exited. Separate earlier combined take measured 0.074/0.109 m. Actual close Game View and short slowed replay clip retained. |
| Keepers | Both teams completed eight staged natural keeper scenarios including catches, deflections, lob and late miss. Existing keeper authority remained intact. |
| Exclusion / substitution | Temporary exclusion reached waiting point (9.63,0,13.18), waited in water with 2.06 s remaining, completed TimeServed return. Keeper #13 replaced by #8 in same original slot and rig via the route. Both verified actual profile hash equality. |
| Halftime | Focused accelerated clock fixture reached Q1–Q4 possession; end reversal false before Q3 and true after; starts 1–4. An older detailed race fixture failed its timing-sensitive “release continues swimming during the race” assertion after baseline 3.72 and sprint 6.0 m/s. No opening-system changes made. |
| Return | Production goal/centre restart, practice and independent fixtures returned to MainLobby. |
| Compilation/tests | Strict pinned Unity Roslyn runtime and Editor response files with warnings as errors, exit 0 each. Six Edit Mode tests passed on final rerun. One earlier test-run restore overlapped immediate Play startup; it was rerun properly in Edit Mode, after which console ground truth was zero errors and zero warnings. |
| Setup | Repeat-reapplied saved environment setup with scene byte hash unchanged FC1E20C4CE94EBD94A95D75B8B73BF75D91C83C1D908FE7AA181ADA55CFF7356. Arena GUID retained. |

The brief goal replay clip is a slowed playback of nine real consecutive captured frames, not a synthetic animation. The normal/sprint and underwater clips capture advancing production Game View. They precede only the final droplet silhouette/alpha refinement; the latest soft and power impact and entry stills show the final splash material.

## Performance

Matched 78-frame fixture, identical view and water/effect quality settings at 1948×1053, same preset motor routes and fixed capture delta. The baseline was much faster overall in this Editor session. Animation marker also rose, and event counts and Editor workload differed; the entire difference cannot be attributed to water. The field build marker includes simulation and upload and shows a real increase.

| Water tier | Before median / p95 ms | Review median / p95 ms | Before water build ms | Review water build ms |
| --- | ---: | ---: | ---: | ---: |
| Low | 4.61 / 5.71 | 13.24 / 16.56 | 0.0855 | 0.6709 |
| Medium | 4.65 / 5.61 | 13.64 / 17.10 | 0.1450 | 1.2844 |
| High | 9.10 / 10.01 | 22.47 / 26.56 | 0.2570 | 3.4585 |

Actual graphics preference pipeline/audience/shadow path verified separately, without persisting preference changes:

| Full preset | Median / p95 ms | Draw calls | Triangles | Contact sampling + field/batch ms |
| --- | ---: | ---: | ---: | ---: |
| Low | 11.80 / 15.64 | 397 | 834,196 | 0.78 |
| Medium | 13.00 / 16.61 | 516 | 1,453,643 | 1.38 |
| High | 23.31 / 27.10 | 1,379 | 3,303,317 | 3.69 |

Low and Medium quality resolution materially reduce the field cost versus the first same-resolution combined candidate. High still has a noticeable CPU cost and the final contact-only fixture reported 3.64 ms high field/batch. These are Editor measurements, including unrelated render and fixture workload. Reported GPU values are noisy. Android/iOS FPS, GC, memory, thermals and long-duration behavior remain unverified. No claim of verified mobile performance.

## Remaining review

- The low-resolution optical response is visible but the close swimmer wake, aeration, splashes and shoulder coverage still fall short of the supplied photo references in detail. The surface interaction is physically inspired; the water volume and underwater reflections are approximations. Developer acceptance is required.
- Fixed 40 Hz CPU solver and bounded mesh upload require device profiling, preferably Low and Medium first. High may require further optimization.
- Side/back frame-event response was implemented but only scored-ball pocket impact was directly measured. Fine per-strand normals retain their rest orientation. The replay uses recorded contact time; multiple distinct net contacts in the same goal are not independently retained.
- Fresh tests did not isolate a skip-shot and maximum vertical thrust in separate rendered footage, nor every presentation variant or every edge case of substitution including flying and exiting after admission. The keeper and entry checks cover real related motions, and the original action paths still feed the contact system.
- Athlete anatomy, rig weights, gait, individual cap/hand fitting, prematch choreography and general animation quality from 33B.1/33B.1.1 remain deferred, including previously reported head/shoulder realism and mixed-appearance fitting. No new athlete milestone was begun.

Unity remains in saved Edit Mode, normal Boot.unity entry. No Git writes, no additional scenes or packages. Stop for developer visual review.

