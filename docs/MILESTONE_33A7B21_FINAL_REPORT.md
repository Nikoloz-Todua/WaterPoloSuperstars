# Milestone 33A.7B.2.1 final report

The production Quick Match now recovers reachable surface balls more consistently, preserves a valid short-pass target through release, and gives both starter and reserve groups a physical presentation entry before their warm-up. The saved venue extends the blue floor into the surrounding competition areas and replaces the large entrance fascia with an integrated display.

## Starting state

HEAD was `a2581332c8a1cc6f303c1375713624c1b773f6fa` on main. The working tree already carried the entire local 33A.7B.2 production arena and prematch pass, including the banner-reference follow-up and its evidence. No Git writes occurred. The reference was visually opened from `SourceAssets/References/Arena/WPS_Banner_Reference.png`. Its original saturated blue discs, arches, straight joins and layered gradients informed the arena treatment.

## Ball control

- The production baseline reproduced two missed cross-body surface collections at the same reachable placement. The previous gate depended on the current rendered shoulder width. A stable arm-length-based forward plane and a bounded 35 mm tolerance for the fitted field wrist reduce variation as the stroke moves the shoulder. The backward plane remains in place.
- A swim can displace a loose floating ball during PhysX contact, between scheduled fixed-step checks. The same automatic recovery now evaluates the actual current surface ball after an athlete collision as well. Physical ownership, clocks, contested selection, ball radius and mass, release protection and the existing hand gather remain with BallController.
- The short dry-pass trace found the intended receiver had already been dropped at release. The delayed cone check used the angle from the animated hand even when the teammate was still legal from the player's heading. Target eligibility now checks the aimed outlet from the body and separately checks that the actual throw is forward. The swept catch uses the calibrated animated hand frame in the physics pose and preserves opponent and boundary checks.
- A wet delivery keeps its existing water response. The intended AI receiver now uses the loose-ball pursuit behavior to approach predicted drift and face the ball near contact. A missed dry pass uses the same surface rules after splashdown.

## Prematch

The previous version had 14 starter walkouts, 14 athlete entry routes and 16 reserve actors staged directly in the water across a cut. The new sequence retains the 14 starter walkouts and fields a second wave of 16 reserve entry trajectories. The reserve group appears during the team-side deck cut and steps through the same approach, jump, rope clearance and resurfacing path. All 30 actors entered the pool in the production run. Several jumps are shown together in the wide coverage rather than receiving individual close-ups.

Warm-up uses 30 visual athletes and the existing 10 practice balls. It organizes a passing pair, two staggered shooting stations, a goalkeeper, retrieval and a directed swim lane for each side. Reserves use channel stations with short swimming repeats and upright preparation. The passing pair waits for readiness before starting and releasing a pass. The camera omits individual climb-outs while the swimming copies are retired before their reserve identities occupy seats. No practice ball or reserve player is registered as an authoritative competitor.

## Arena

The base competition-level concourse and technical rubber had desaturated gray-blue material overrides. They now share the saturated blue flooring family with the existing cobalt deck. Texture grain, existing height, roughness, drainage and functional competition colors carry forward. Spectator stairs, railings, metalwork and architectural structure keep their distinct materials.

The oversized ornament was the **21.4 × 5.7 m** legacy fascia above the entrance. A **10.7 × 0.49 m** artwork area in a **10.85 × 0.62 m** enclosure now sits just above the existing portals. The main scoreboards, portal structure, staircase, level athlete lanes, officials and coach routes carry forward.

West boards use vertical replacement; east boards use horizontal progression. Short panels use the arched wipe, the lower ribbon uses segmented timing, and the upper ribbon fades between compositions. Slides now ease to rest and blend the passing edge. The earlier renderer already received a per-frame clock. The identified visual harshness was at the abrupt artwork seam, with no evidence of a fixed-step shader update. The existing texture atlas, quality fallback and contextual goal cue are shared across zones.

## Verification and performance

Strict compilation and Edit Mode results, controlled pickup and delivery trials, full-intro measurements, graphics records and test limitations are indexed in the evidence. Windows Editor samples use the same 1776 × 1035 view as the preceding milestone where possible. The previous milestone's measurements provide the comparison. No Android or iOS hardware was tested.

| View | Previous median / p95 | 33A.7B.2.1 median / p95 | Previous / current draws | Previous / current managed bytes per frame |
| --- | --- | --- | --- | --- |
| Live | 18.29 / 24.54 ms | 17.37 / 20.66 ms | 982 / 982 | 11,982 / 11,314 |
| Wide | 20.04 / 22.88 ms | 19.44 / 23.28 ms | 2,067 / 2,073 | 11,394 / 11,610 |

These are whole-frame measurements with Editor and harness overhead. Per-system GPU time, device thermal behavior and comparable isolated physics and animation timings were not established. Existing High and Low crowd counts remain 640,814 and 265,360 triangles before culling.

## Developer inspection

Use **Boot > Play > Quick Match** and leave the first introduction unskipped. Detailed controls and comparisons are in the [manual guide](MILESTONE_33A7B21_MANUAL_TEST_GUIDE.md). The [evidence index](Evidence/Milestone33A7B21/README.md) links the advancing clips, comparisons and telemetry. Opening sprint cinematic work is deferred to 33A.7B.3.
