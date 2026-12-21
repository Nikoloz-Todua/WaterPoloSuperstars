# Milestone 33B.1.3A visual evidence

Actual rendered Game View samples from Windows Unity Editor 6000.6.7f1. The three-panel comparisons use the same camera routes. Left is d82c86a, middle is rejected 33B.1.3, right is this final candidate. [Normal](Comparison-Normal.jpg) - [Sprint](Comparison-Sprint.jpg).

| Requested view | Final capture |
|---|---|
| A - calm empty equivalent | [Empty](A-Calm-empty.jpg) |
| B - stationary eggbeater | [Arena](B-Eggbeater.jpg) - [Single Practice athlete](L-Practice-idle.jpg) |
| C - normal freestyle | [Normal](C-Normal-swim.jpg) |
| D - sprint | [Sprint](D-Sprint-swim.jpg) |
| E - stop | [Settling](E-After-stop.jpg) |
| F - hand contact | [Hand](F-Hand-entry.jpg) |
| G - foot contact | [Foot](G-Foot-kick.jpg) |
| H - ball water impact | [Gentle](H-Gentle-ball.jpg) - [Power](H-Ball-impact.jpg) |
| I - multiple swimmers | [Fourteen crossing](I-Fourteen-crossing.jpg) |
| J - actual live match | [Broadcast](J-Live-match.jpg) - [After real entry](J-Live-after-entry.jpg) |
| K - replay | [Sideline](K-Replay-sideline.jpg) - [Goal line](K-Replay-goal.jpg) |
| L - Practice | [Sprint](L-Practice.jpg) |
| Optical depth / pool entry | [Underwater](Underwater.jpg) - [Entry impact](Entry-impact.jpg) - [Warmup](Warmup.jpg) |

Advancing sampled frame sequences use sampled frames at slowed playback with cuts between cases. [Swim, sprint and stop](Swim-sprint-stop.mp4), [hands](Hand-contacts.mp4), [feet](Foot-contacts.mp4), [ball contacts](Ball-impact.mp4), [live match](Live-match.mp4), [both replay cameras](Replay.mp4), [Practice](Practice.mp4), [pool entry](Entry.mp4).

Numbers and observations include [Final heights](Release-speed.txt), [mesh slopes](Release-mesh.txt), [shared disturbance](Shared-turbulence.csv), [contact depth windows](Contact-depth.txt), [entry/contact totals](Entry-and-contact-summary.txt), [ball contacts](Release-impact.txt), [Practice](Practice-final.csv), [Editor performance](Release-Performance.csv), [replay completed](Release-Net-impact.txt), [profile before](Profile-before.txt) and [after](Profile-after.txt). Earlier `FinalCandidate` and `OpticalFinal` CSVs are trial records. `Appearance-contacts.csv` had an end-of-route speed measurement problem subsequently corrected by sampling the peak in Practice-final. Historical d82c86a and 33B.1.3 comparison records remain [here](../Milestone33B13/README.md).

[Low/Medium/High water-tier captures](Water-tiers.jpg) - [Edit Mode tests](EditModeTests.json) - [Final Editor](FinalEditorState.json) - [Final Console](FinalConsole.json).

[Live handoff](../../MILESTONE_33B13A_LIVE_HANDOFF.md). Developer visual review remains pending.
