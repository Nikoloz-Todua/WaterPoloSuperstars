# Water rendering performance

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
