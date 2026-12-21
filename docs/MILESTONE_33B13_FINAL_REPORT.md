# Milestone 33B.1.3 — Professional pool refinement

## Production changes

The currently saved OlympicMatchArena and PracticePool share the refined competition-water shader, visual disturbance solver, pose contacts, physical spray batch, ceramic finish, segmented floats, and professional goal net. The approved 33B.1.2 architecture and arena GUID are preserved. No gameplay physics, control bindings, athlete rig assets, scoring logic, match AI, or profile schema were changed.

- **Clarity and floor marking distortion.** The floor lanes are straight authored geometry. Previously the forward pass blended a displaced opaque-scene sample with the original framebuffer and added depth-dependent tint. Broad refraction displaced even calm lines, and the partial blend could make submerged skin appear twice. The competition branch now composites a single transmitted scene image with a small bounded optical offset and rejects offsets across depth discontinuities. Selective absorption, restrained scatter, Fresnel, caustics and moving normal facets preserve a cyan pool. Underwater camera fog is reduced to 0.045. All three quality tiers request the same opaque/depth inputs. No additional render camera or global exposure adjustment.
- **Human-scale disturbances.** The original 40 Hz shared damped height/velocity field remains. The absolute simulation rise is bounded to 6.2 cm, wave speed is CFL-limited up to 2.25 m/s, and the pulse strengths, widths, along-path elongation, damping and direct displacement are individually controlled. Narrow directional wakes follow filtered movement. Braking no longer injects an acceleration-magnitude impulse. Previously emitted wave energy propagates independently. Staggered tread inputs, independent sculling and foot inputs keep the central region active. Accepted absorbing coping boundary remains. Ordinary match phase changes keep the shared field; prematch/period/full-time discontinuities and replay reset as appropriate.
- **Physical contacts.** The existing bounded 1,536-stamp history, final evaluated humanoid joint sampling and pause-aware replay remain. Independent left/right hand crossing hysteresis and cooldowns, bounded local surface sampling, actual individual foot positions and velocities, and depth-specific aeration distinguish shallow spray from deep turbulence. Body elevation, supporting hand, goalkeeper, ball, skip and prematch entry events contribute without deciding any physical outcome. Short tapered liquid sheet fragments/crowns plus deterministic gravity-driven droplets, surface aeration and underwater bubbles replace reliance on the prior very small spray alone. No ring/trail graphics, new particle GameObjects per event, or new physics bodies.
- **Equipment.** Both scenes use the same four material-batched flanged plastic float meshes and the same 3 m × 0.9 m accepted goal enclosure. Field coordinates and colour sections follow the existing authored layout; the metal end stays and wall markers stay fixed. Rope vertices are sampled from a cached coarse water-height lattice at 10–15 Hz, and visual goal components move at most 9 mm and 0.25°. Authoritative goal transforms and collision geometry retain their locations. The accepted local reactive net remains on a single enclosure; Practice now references its shared asset and cord material, with the redundant support renderer disabled.

## Fresh verification

Windows Editor 6000.6.7f1 at 1951×1052. All fixtures use the actual saved scenes and in-memory progression. A staged motor route is a reproducible comparative measurement of presentation; it is complementary to ordinary keyboard/touch and action checks.

| Surface measurement | 33B.1.2 baseline | 33B.1.3 candidate |
|---|---:|---:|
| Stationary local peak | 2.16 mm | 4.10 mm |
| Normal 4 m/s peak | 124.96 mm | 17.80 mm |
| Sprint 6 m/s peak | 155.00 mm | 45.00 mm |
| Stop sequence peak | 155.00 mm | 34.46 mm |
| Stop after elapsed 15 additional frames | — | 11.95 mm |
| Turn peak | 127.69 mm | 23.39 mm |

The independent 14-athlete field probe sampled the centre and unused far end. Centre RMS was 3.03 mm moving, 2.95 mm at 0.3 s after stopping, 2.17 mm at 1.3 s and 1.26 mm at 3.3 s. Unused-region RMS grew from 0.10 to 0.33 mm as residual activity travelled outward. Tread events rose from 47 to 320 while wake count stayed 194 during the stationary interval. Activity persisted and decayed within bounds.

Three hero hand-entry triggers yielded 36 actual advancing close frames. The all-appearance practice fixture selected each of 11 appearances (1.75–2.00 m), checked the instantiated rig, reached 4 and 6 m/s, registered 2–3 left, 2 right, 30–32 kick and 4–5 tread events per athlete, and returned to Studio with the chosen appearance. Previous/Next cycled correctly. Counts are sampled events; they do not establish that each individual splash was ideally shaped.

Ball fixture measured gentle strength 0.434 and power strength 1.000. Physical Skip release produced two water impacts and two bounces. The physical goal scored Blue 1–0, maximum recorded local mesh deflection 0.125 m live and 0.165 m replay; replay ended naturally. Baseline score and net measurements were 0.060 and 0.123 m. Both retain one net and the old anchored-edge weights.

The first Practice input run exercised keyboard swim/sprint, pointer orbit, wheel, simulated pinch and joystick, pickup, progressive fake, shot, keeper-enabled shooting, reset, actual pass and return catch, block and an OutOfRange steal attempt. The subsequent defense feed assertion timed out, so that complete fixture did not pass. This is retained in the results. Dedicated keeper production tests subsequently observed a catch, six deflections and a late miss per team, with advancing staged camera sequences. All 14 prematch entry contacts registered and warmup started on the repeat real-time entry fixture. Q1–Q4 possession and Q3 end reversal passed.

## Performance

Matched 78-frame crossing fixture, identical high-arena rendering while varying water tier, after shader variants were warmed. These are Editor workload snapshots and test-script overhead; animation costs and Editor caches differed. The water marker measures contact mesh and field simulation/upload.

| Water tier | Baseline median / p95 ms | Candidate median / p95 ms | Baseline field/batch ms | Candidate field/batch ms |
|---|---:|---:|---:|---:|
| Low | 11.67 / 15.40 | 4.95 / 7.09 | 0.529 | 0.213 |
| Medium | 12.97 / 17.82 | 5.37 / 7.16 | 1.182 | 0.398 |
| High | 22.43 / 26.52 | 10.81 / 13.11 | 3.395 | 1.259 |

| Actual graphics preset | Median / p95 ms | Main thread ms | Draws | Triangles | Contact sheets/spray peak |
|---|---:|---:|---:|---:|---:|
| Low | 4.72 / 6.99 | 4.91 | 403 | 887,000 | 32 / 38 |
| Medium | 5.28 / 7.16 | 5.34 | 521 | 1,506,421 | 42 / 84 |
| High | 10.81 / 12.91 | 10.85 | 1,388 | 3,407,598 | 96 / 144 |

The new rope batches add approximately 50k–100k rendered triangles and a few draws at the test camera. Candidate total allocated memory in the matched run is about 1,297–1,298 MB versus 1,179–1,181 MB at baseline; whole-Editor texture, shader cache, animation, and scene memory differ, and water-only memory was not isolated. Whole-frame GC in the fixture is approximately 9.2–11.8 KB, including unrelated animation and fixture allocations; the fixed contact and floating geometry buffers allocate at setup. GPU frame-timing values were noisy (0.7–1.6 ms across the final preset fixture). Transparent rendering cost was not separately GPU-profiled. No Android or iOS device measurements.

## Visual review and limitations

The developer's final visual approval remains necessary. The final captures show considerably clearer submerged athletes, dark straight lines with constrained optical distortion, smaller localized wakes and physical upward spray. The final near-water surface is deliberately clear and the spray uses efficient transparent mesh approximations; fine breakup, skin wetness, underwater internal reflection and perceived detail on the broadcast camera remain approximations. The clearest close hand/foot samples and ball splash crown are retained for review. The developer's reference photos have denser fine spray than this candidate. The underlying opaque image is screen-space and may retain edge sampling limitations on low-resolution inputs. The original athlete immersion calibration is preserved, including its existing free-swim visual drop. No unrelated rig overhaul was attempted.

See the evidence index and manual guide for the fresh named footage and remaining checks. Strict runtime/editor compilation, Edit Mode tests, saved setup repeatability and session teardown are recorded in the final verification note.
## Final verification and handoff

- Strict pinned Unity Roslyn runtime and Editor compilation with warnings-as-errors exited 0 each after the wall-marker compaction. Unity strict recompile also reported zero errors/warnings. Six Edit Mode tests passed.
- The actual Quick Match production routes and Practice selector were exercised. Initial keeper-substitution fixture timed out. A controlled replay with the outgoing keeper staged near the valid gate and ordinary field AI disabled completed all exchange stages through Crossing: original keeper slot #13 to reserve #8. Initial exclusion-return fixture used a receiver behind the free-throw taker and the pass was rejected. A retry with a legal forward receiver reached the waiting point (9.63, 0, 13.18) with 15.32 s remaining, authorized TimeServed and completed the physical return. Both retries verified unchanged real profile/backup hashes.
- Two repeated Practice fake holds reached 0.439 and 0.452 peak intensity; water history grew by 9 and 24. A fresh keeper-drill feed launched one authoritative physical shot from the opponent, but it did not produce a keeper attempt in that staged view. Keeper catches/deflections were independently verified on both sides in Quick Match. The complete earlier Practice input fixture's field-defense feed assertion remains failed. No drill logic was changed. Practice return and scene teardown passed separately.
- The final session recorded two transient Unity SkinnedMeshRenderer AthleteBody vertex-stride errors on separate scene entries. The final Editor console retains one from the last run, and no subsequent errors or warnings appeared while returning to saved Edit Mode. The renderer error's origin was not isolated. The selected rigs remained present in the captured runs; the user should watch for any missing body rendering in repeated scene transitions. No athlete meshes, materials, rigs or animation assets were modified.
- Both saved scenes were reapplied with identical SHA256 hashes. Arena GUID remains 5c4d3741df6b7f54e8cfd34d391d78d1. Retained wall markers were compacted from approximately 3.3 MB of duplicate unused geometry to 56 KB of marker assets with the same indexed triangles. Existing float/anchor and net geometry remains. The Editor is in saved OlympicMatchArena Edit Mode with Boot normal Play entry. The temporary Run In Background override and generated dynamic TMP glyph asset were returned to incoming state. Profile/backup hashes before and after the final test set match. No Git writes.

See the before/after evidence, the final run numeric files, and the condensed [manual test guide](MILESTONE_33B13_MANUAL_TEST_GUIDE.md). The candidate is ready for developer review. Mobile hardware, optical/splash acceptance and repeated manual action variations remain necessary for final visual approval.
