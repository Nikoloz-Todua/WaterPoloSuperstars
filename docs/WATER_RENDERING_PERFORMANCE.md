# Water rendering performance

## Milestone 33B.1.2 — current environmental candidate

At 1948×1053 Windows Editor D3D12 the matched 78-frame water-only tier comparison measured 4.61/4.65/9.10 ms rejected-baseline median versus 13.24/13.64/22.47 ms final surface review median. Field/batch means rose from 0.0855/0.1450/0.2570 ms to 0.6709/1.2844/3.4585 ms. Other workload and animation markers also changed significantly, so whole-frame differences cannot be attributed solely to water.

Actual graphics preset pipeline path measured 11.80/13.00/23.31 ms median and 15.64/16.61/27.10 ms p95 at Low/Medium/High. Final contact-only run reported about 3.64 ms high field and batch. Lower tiers have coarser grids and fewer geometry uploads. The absolute mesh/field and contact history counts are bounded. No Android or iOS device performance, thermal or long-session measurements yet. [Exact results and method](MILESTONE_33B12_FINAL_REPORT.md).



Measurements were taken on Windows Unity 6000.6.7f1, Direct3D12, 1779 × 994 Game view. Twelve field players and two keepers were driven in the same production arena. The historical verifier samples 36 rendered frames at each quality, with the same scripted start pattern and camera. It includes Editor and verifier overhead. Main and GPU values are means. Per-scenario median and p95 intervals are recorded separately in the stroke-capture fixture. [Baseline roster](Evidence/Milestone33A6/Baseline-Roster.json) · [Updated roster](Evidence/Milestone33A6/Updated-Roster.json) · [Frame interval samples](Evidence/Milestone33A6/Water-frame-timings.csv)

| Initial comparison | Baseline High | Water displacement High |
| --- | ---: | ---: |
| Main-thread mean | 18.93 ms | 18.65 ms |
| GPU mean | 1.53 ms | 1.54 ms |
| Contact sampling mean | 0.070 ms | 0.151 ms |
| Contact mesh and displacement mean | 0.117 ms | 0.618 ms |
| Draw calls mean | 1,326.3 | 1,326.1 |
| Peak transparent contacts / droplets | 96 / 144 | 96 / 144 |

The match still has one bounded contact batch and the existing URP water pass. The dense mesh replaces the four-vertex surface only when a visible stamp lifts the water. Contact mesh and field selection reuse arrays, cap contact history and visual density, and cull rendering work by camera distance and viewport. The quality levels permit up to 12, 20 and 24 active displacement stamps and 32/64/96 surface contacts with 38/84/144 droplets. Off clears the field. The live visual alignment still runs independently of effect density. The field allocates its grid once; the existing shader can read the mesh's surface gradient through normals. At the cap the grid owns at most 43,425 vertices and 86,016 triangles. The three managed Vector3 buffers and height array occupy about 1.66 MiB at that cap. Native mesh storage and index buffers are additional. The implementation adds no interaction render texture and uses existing per-camera depth and opaque-tex requests. Practice omits the planar reflection camera and uses the baked reflection.

A dense moving grid is a measurable CPU and geometry cost. Desktop GPU values do not establish Android performance, bandwidth or thermal behavior. The unscaled, rendered frame interval includes Editor scheduling. Whole-frame GC includes verification continuations. Device GPU and CPU budgets remain open even if Android compilation passes.
