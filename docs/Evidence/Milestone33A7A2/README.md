# Milestone 33A.7A.2 evidence index

Start with the [production report](../../MILESTONE_33A7A2_FINAL_REPORT.md).

| Evidence | What it shows |
| --- | --- |
| [Turn and fake](Quick-Match-Turn-and-Fake.mp4) | Advancing rendered production frames, turn on the left and fake on the right. Half-speed playback. |
| [Crawl and sprint](Quick-Match-Crawl-and-Sprint.mp4) | Advancing rear three-quarter production frames, crawl on the left and sprint on the right. Half-speed playback. |
| [Rear and front recovery](Quick-Match-Rear-and-Front-Recovery.mp4) | Rear rejection on the left and valid forward recovery on the right. One-third-speed playback. |
| [Pool entry](Quick-Match-Pool-Entry.mp4) | Normal-speed advancing Game view during both-team entry. The CSV records captured timestamps. |
| [Practice Pool arm sheet](Parity-practice-arm.jpg) | Eight consecutive frames per row for hold, turn, charge and fake at 60 FPS. |
| [Walkout](Prematch-Walkout.png), [push-off](Prematch-Push-Off-and-Entry.png), [warm-up](Prematch-Warmup-Passing.png) | Production Game view landmarks. |
| [Baseline production telemetry](Before-motion.csv), [post-change telemetry](After-motion.csv) | Contiguous frame intervals, world ball position, grip anchor, kinematics and lateral kick widths. |
| [Moving recovery](MovingRecovery-motion.csv) | Human motor at normal and sprint speed, ball staged behind, rejection, turn and recovery. |
| [Entry baseline](EntryBefore-entry-skin.csv), [entry result](EntryFinal-entry-skin.csv) | Fourteen slot traces with deck and side-rope envelope samples. |
| [Candidate import](Candidate-import.txt), [candidate poses](Candidate-pose-samples.csv) | Isolated Curvature trial retested in Unity. |
| [Historical candidate image](../Milestone33A7A1/Matched-Final-Trial.jpg) | Matched seated, armpit and eggbeater close-ups. Production is on the left. |

Videos came from Unity's actual rendering and were encoded locally. The moving fixture uses controlled starting positions and a separate profile. The sphere coordinates and contact anchor are measured independently. The entry bounds are sampled vertex checks. The cloth, toe and rope checks do not represent a swept triangle collision proof.
