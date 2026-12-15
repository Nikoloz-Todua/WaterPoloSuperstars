# Milestone 33A.7C.1 delivery report

## Production checkpoint

Started at `ee0285ca5b537577b465bf1ea5f868e2b2841c25` in a clean working tree. The pinned Editor is Unity 6000.6.7f1. The saved OlympicMatchArena retains GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. Boot remains the first enabled build scene. No Git writes were performed. Original athlete assets, water, arena geometry, match rules, opening sprint and competitive ball code carry forward.

## Implemented

| Area | Production change |
| --- | --- |
| Starter and reserve identities | The original fourteen starter visuals carry through walkout, formation, greeting, entry and warm-up. The reserve entry lanes, aquatic cast, drill scheduler and cutaways were removed. The existing roster-backed benches are withheld during the establishing shot and populated off-camera after the cut. Live substitution code and roster eligibility carry forward. |
| Land behavior and gait | The existing distance-driven 1.28 m gait and two-joint leg solver remain. A stronger bounded stance lock preserves more of the authored contact displacement during the walk blend. Subtle pelvis shifts, hip roll, compensating chest articulation and breathing run before the contact solve. Seeded pose offsets, paired head and neck attention, palm-target claps and waves and short shoulder or hand gestures are gated by stage and allowed to settle. |
| Greetings | Grand Opening uses one captain exchange including hand contact and release. The old procession logic is retained for other configurations with reduced lingering arm weight. A selected starter can meet the coach's hand if approach and reach allow it. Coach contact remains optional. |
| Direction and entry | Two arena views lead into a rear tunnel shot along the existing entrance axis and a moving diagonal. A tracking lineup and short opposition captain shot replace the individual portraits. The poolside cut omits transit to the entry marks. Fourteen starters use the existing trajectories, rope clearance and fitted swim pose with more-varied launch intervals and preparatory movement. |
| Warm-up | The compact practice uses four isolated balls. The previous warm-up already used the fitted `WaterPoloThrowPose` and `BallTrajectory`, but had its own drill scheduler, proximity-based swept catch and abrupt carry transition. The receiving arm now absorbs the contact into the controlled grip. The sequence prioritizes passing and one shot phase with keeper coverage. The original match ball, match clock and statistics remain outside this practice path. |
| Color | Lightened the existing event rubber and selected cobalt deck treatment. The surrounding navy architecture and animated signage still supply contrast. Water, caps and competition markings carry forward. |
| Variants and Studio | The saved shot asset identifies the Grand Opening sequence and authored shots. Its normalized stage-local progress, subject IDs, camera offsets and dissolve parameters can be reused. Aquatic shots still use existing event-driven framing inside the director. The full variant selector and Studio are scoped in `plan.md`. |

## Baseline and live results

The fresh baseline reproduced fourteen starter and sixteen reserve entries, thirty warm-up swimmers, twelve practice balls, 24 passes and 23 catches. Baseline stage timings in the saved scene total at least 79 seconds before including entry transit and water huddles. The baseline fixture wall time included scene loading, teardown and capture, so it is unsuitable as a precise cinematic duration.

The first revised unskipped production run reached opening setup in 46.50 seconds. It retained enough time for the existing walkout pace and the staged entries. The run recorded fourteen starter entries, four practice balls, eight passes, seven catches, two shots and the correct bench identities. Skips at all six requested stages reached opening setup with sixteen correct reserves, no practice balls, one official ball and original simulation time. Profile and backup hashes matched.

## Review limits

The off-camera transition from the captain ceremony to the competition-side entry marks compresses a longer venue walk. The flat-support trace uses fitted heel and forefoot points rather than the entire deformed sole. Residual slip during turns, push-off and swing remains subject to developer visual review. An isolated coach greeting and fine palm and finger contact are awaiting visual approval. The warm-up has no featured progressive fake. The requested more extensive montage and alternative variants remain future scope.

The source and scripted Editor checks establish the measured behavior listed in the evidence index. They do not establish mobile performance, all collision paths, support-foot accuracy across every athlete or subjective developer approval. See the [manual guide](MILESTONE_33A7C1_MANUAL_TEST_GUIDE.md) and [evidence index](Evidence/Milestone33A7C1/README.md).

## Extended Windows Editor regression

- Strict runtime assembly compilation passed with warnings treated as errors. The existing six Edit Mode tests passed.
- A second unskipped take at a larger Game view reached opening setup in 46.99 seconds, then advanced through first possession and normal simulation time. It recorded four passes and catches and two shots. The shorter count reflects seed, subject paths and capture cadence. The footage is from this take.
- Four-period regression passed the Team and pause assignment paths, automatic approach, Shift/touch effort, central lanes, keeper movement, halftime, close-contest time scale 0.570, pause/resume and ordinary 1.000 scale with 0.020 s fixed timestep. A staged contact fixture confirmed Blue and White backward releases, an offset neutral restart and an exclusion followed by free throw. Both attempts at the last close-camera exit subtrial timed out while waiting for the restarted race. The unskipped sequence and all four ordinary starts remained functional. No sprint authority code was changed.
- The ordinary shot, goal, replay and centre restart smoke test passed. The Team-to-Studio-to-Practice Pool route advanced through Free Swim and Ball Handling. Six dry and six wet deliveries reached their intended receivers at 3.5, 6 and 8.5 m. An exhaustive restart, fake, substitution, goalkeeper and UI-pointer matrix remains open.
- The representative 36-frame Windows Editor sample at 2556 × 1140 measured median/p95 6.31/7.84 ms during warm-up, 5.41/6.38 ms in the race and 6.13/7.25 ms live. Whole-Editor draws were 1101/1353/1148, and GC allocation was 10829/10788/9283 B per frame. Each used one camera. The published 22.51 ms baseline warm-up included 30 swimming actors and a different view size, camera and capture conditions. The comparable result is the removal of sixteen active warm-up swimmers. A matched frame-time comparison and Android/iOS testing remain open.

[Opening regression](Evidence/Milestone33A7C1/Opening-telemetry.txt) · [Contact lab](Evidence/Milestone33A7C1/Contact-lab-first-run.txt) · [Gameplay smoke](Evidence/Milestone33A7C1/Gameplay-smoke.txt) · [Dry and wet passes](Evidence/Milestone33A7C1/Dry-and-wet-passes.csv) · [Editor performance](Evidence/Milestone33A7C1/Editor-performance.txt)

### Foot contact and color isolation

The production walkout trace averaged 0.89 m/s across fourteen active rigs. In a controlled replay of the same two lead routes and rigs, 95th-percentile measured flat-support displacement fell from 28.82 mm with the previous contact mode to 3.98 mm with the revised mode. These measurements track proxy heel points within flat support windows. The full-cast trace had a 154.6 mm maximum outlier, so turns and transitions still need review. The flat-support probes reported 0 mm maximum vertical penetration or gap at their measurement precision. Full mesh clearance and swing clearance remain unmeasured. [Walk contact trace](Evidence/Milestone33A7C1/Walk-contact.txt)

The first material pass exposed a shared Practice Pool reference. The original navy material was restored and the 39 direct saved production renderers now use the arena-only Competition Event Rubber material. The existing Practice Pool material and scene are preserved. The ball acquisition fixture also passed the 27 expected recoveries and three backward rejections. [Acquisition results](Evidence/Milestone33A7C1/Acquisition.csv)

## Saved handoff

The final production scene with isolated arena color completed Grand Opening in 46.93 seconds before opening setup. It recorded four passes, four catches and two shots, reached live possession, and matched the real profile and backup hashes. The latest videos and stills use this saved scene. Strict compilation and the final rerun of all six existing Edit Mode tests passed.

The Editor is stopped on the saved, clean OlympicMatchArena with Boot.unity as the normal Play entry, time scale 1 and a 0.020 s fixed step. The final Console counters showed zero errors and zero current warnings. The recorded session includes five pre-existing Burst cache code-integrity warnings and two transient import-version warnings during the refreshed scene. No mobile hardware run or developer visual approval has taken place. [Final Editor output](Evidence/Milestone33A7C1/Editor-final.txt) · [Final production run](Evidence/Milestone33A7C1/Canonical-telemetry.txt)
