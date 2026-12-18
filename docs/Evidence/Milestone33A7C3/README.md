# Presentation Studio evidence

[Watch the walkthrough](Studio.mp4) or follow the [manual guide](../../MILESTONE_33A7C3_MANUAL_TEST_GUIDE.md). The walkthrough joins sampled Game view moments from the five-visit automated session. It omits loading, cueing delays and intervals between samples. Playback is 9 samples per second, silent. The production introductions have separate [full takes](../Milestone33A7C2/README.md).

| File | Inspection point |
| --- | --- |
| Team.jpg | Team tab access |
| Films.jpg | Four choices, original stills and seed |
| Shots.jpg | Championship cue list |
| Grip.jpg | Official carrying the presentation ball |
| Inspect.jpg | Paused inspection with presentation graphics switched off |
| Greetings.jpg | Forward procession |
| Pass.jpg | Athletic Preparation drill |
| Seven.jpg | Human seven |
| Rear.jpg | Rear entrance track |
| Studio.txt | Input, state, reconstruction and isolation assertions |

The Windows Editor Game view was 1948 × 565. Use live playback to review cadence and pointer response. Re-run from the Boot lobby in Play Mode with `unity command --caller plugin --skill unity-pipeline script run --file Tools/Verification/PresentationStudioVerification.cs --entry PresentationStudioVerification.Run --timeout 400`. Raw per-frame captures are temporary.