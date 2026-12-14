# Milestone 33A.7B.3 delivery report

## Production checkpoint

- Started on branch `main` at `85e6a9c0ea449f3d477fc9282c1825babd3a70c7`. The starting working tree contained one developer edit to `Assets/Arena/CompetitionVenue/Poolside Finish.asset`. The arena work for this milestone is confined to saved HUD wiring. `OlympicMatchArena.unity` retains GUID `5c4d3741df6b7f54e8cfd34d391d78d1`.
- Reviewed the latest arena and ball-recovery handoffs, and used **Boot > Play > Quick Match** in Unity 6000.6.7f1. The older swim-off used a lateral racer slot, central keeper, tap effort, manual steering and possession-gated match time. The saved arena now runs an automatic, interactive swim-off at the start of all four periods.
- The profile-safe live fixtures checked hash equality for the existing profile and its backup. No Git writes occurred. No source athlete assets, meshes, packages or device settings were changed. The established mobile quality options and arena equipment carry forward.

## Rules and gameplay

The standard November 2026 Part Six rules require heads behind the defended goal line, approximately one metre between athletes, a metre from the posts and one starter between the posts. The centre slot therefore goes to the sprinter and the keeper starts beyond a post. The whistle releases the existing centred device. The first touch starts actual play, and possession starts the shot clock. The neutral release review and intentional contact decisions use the existing referee and restart authority. The decorative floor displays continue to show **30**. [World Aquatics regulations, Part Six §§4, 6, 8–10, 12 and 15](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf)

| Area | Implementation and evidence |
| --- | --- |
| Team and pause assignment | The Team Sprinter tab displays starting field players, roles and existing collection ratings. The isolated profile reloaded the assignment through the production repository. Pause shows the active period sprinter and cycles eligible replacements. The match override applies to the next eligible start. The assignment action was disabled during a paused race. |
| Eligibility and formation | The active roster supplies the preferred athlete or a stable fallback. An experimentally unavailable starter fell back to another active field player. Both centreline positions were aligned to the actual field. Blue's root was at longitudinal `-12.740 m` for Q2 and `+12.740 m` for Q3 and Q4. The keeper swam about 2 m back toward its defensive station in the sampled races. |
| Movement and effort | A Windows trial reached 4.00 m/s at baseline and 6.00 m/s with held sprint. An earlier sample measured 0.898 racer stamina after the effort and 1.000 for the supporting teammate. The advancing race exercised neither continuous forward input nor manual steering. The fixture attempted left, right and switch inputs, then checked selection and movement access after contact. |
| Fairness | White took first possession in sampled lower-effort runs. Blue won a later period after the simulated touch Sprint hold. The AI and human use the same stamina and physical recovery. Outcomes can vary with approach and hand contact. |
| Ball and reverse release | The existing real ball, fitted recovery gates and single owner remain authoritative. A staged Blue B press launched from `(0.56, 0.28, -0.66) m` at approximately `(5.78, 2.91, -2.51) m/s` toward an eligible teammate. White recovered the wet ball. In the pressure trial, White took first touch and made its own AI backward release. |
| Referee | A staged H challenge with a physical arm reach produced an exclusion and the existing `FreeThrowReady` phase for White. A separately displaced opening drop triggered a neutral restart without awarding possession. First-touch and acquisition remain separate. |
| Camera and timing | The existing production camera handles the formation, race, contest and return. The proximity-triggered time scale reached 0.570. Pausing set it to 0, resuming restored 1.000 before the presentation continued, and the fixed step remained 0.020 s. The post-contest sample returned to 1.000. Exiting directly during slow motion also restored both time settings. |
| HUD and controls | Sprint continues to use Left Shift and the actual on-screen Sprint button. B and the existing PASS action request the contextual release. The direction controls disappear while the lane is locked. The team captions use the active athlete and the existing cap number. The Windows fixture used Unity Input System simulated touch. |

## Warm-up and reserve presentation

Reserve stations are behind both goal-line ropes and inside the short-end basin walls. The reserve entrants are staggered along the short ends while the original starter entry and rope-clearance trajectories carry forward. The reserves share the fitted stroke, shoulder and hand systems. Some tread and practise elevation, the outside athletes use short lateral crawl repeats and a pair on each team passes and recovers practice balls. The primary warm-up camera covers the starting seven, with brief reserve entry, reserve passing and opponent swimming views.

The full introduction fixture recorded **14 starter entries, 16 reserve entries, 30 warm-up swimmers and 12 presentation balls**. It sampled **14 catches from 14 reserve passes**. The fixture completed the unskipped intro and found one authoritative ball and 14 competitive slots afterward. Eight reserves per bench included both reserve keepers. The evidence includes both reserve areas and a low passing view.

## Verification and review limits

Strict C# compilation completed and the six existing Edit Mode anatomy tests passed. Fresh Windows Editor regression runs passed **27 intended pickups and all three backward rejection trials**, plus **six dry and six wet receptions** at 3.5, 6.0 and 8.5 m. The linked production fixtures also exercised isolated persistence, keyboard and simulated touch, all four periods, halftime, a deliberate contact ruling, neutral restart, and scaled and paused gameplay. The broader live matrix for every shot variant, keeper behaviour, centre-forward situation, restart, replay and substitution remains open.

The final strict compiler check reported zero warnings and zero errors. The final Editor Console showed zero errors and 11 repeated FMOD output-device initialization warnings. The recorded clips are silent. Whistle clarity and overall audio balance still need audible developer review.

The staged backward release confirmed an actual wet trajectory and opponent recovery. A clean catch by the intended receiver, repeatable first-touch deflection before possession, simultaneous fouls and every interruption timing require further dedicated trials. The delivered neutral retake uses centred loose-ball placement under the existing restart timing. The fixed floor clocks remain a visual limitation. The Windows Editor footage shows advancing frames at a sampled cadence. Android and iOS hardware, alternative landscape safe areas and developer visual approval remain open.

The separate warm-up skip run confirmed zero practice balls and restored all sixteen reserve seats. Subsequent Quick Match runs started from the lobby and used the saved preference from their isolated profile.

The post-opening smoke test reached an ordinary goal, advancing broadcast replay and the normal centre restart. It preserved the simulation settings and recorded no additional opening race after the goal. The Team-to-Athlete-Studio route opened Practice Pool in Free Swim and activated its ball in Ball Handling.

## Windows Editor performance

The 36-frame samples used the same 1776 × 1035 Game view and one enabled camera in each phase. Draws, triangles and frame allocations are whole-Editor values.

| Phase | Median | p95 | Draws | Triangles | GC allocation / frame |
| --- | ---: | ---: | ---: | ---: | ---: |
| Warm-up with 30 swimmers | 22.51 ms | 27.15 ms | 930 | 2,724,451 | 13,784 B |
| Opening race with 14 swimmers | 17.43 ms | 21.41 ms | 1,227 | 2,473,501 | 13,979 B |
| Normal play with 14 swimmers | 19.57 ms | 23.89 ms | 1,054 | 2,278,035 | 11,358 B |

The previous arena checkpoint reported 17.68 ms median and 1,004 draws for its normal live view at the same resolution. Camera paths and capture conditions differ across the runs. A matched performance comparison, subsystem memory and GPU timings, and device limits remain open. [Current sample](Evidence/Milestone33A7B3/Editor-performance.txt) · [Previous arena sample](Evidence/ProductionArenaPoolsidePolish/Editor-Performance.txt)

Unity is stopped in the saved OlympicMatchArena with Boot as Play entry. The Editor reported a clean scene, time scale 1 and the original 0.020 s fixed step. The saved arena GUID and the developer's starting poolside asset edit were preserved. Developer inspection is pending.

See the [manual test guide](MILESTONE_33A7B3_MANUAL_TEST_GUIDE.md), [architecture](PROFESSIONAL_OPENING_SPRINT_SYSTEM.md), [file manifest](MILESTONE_33A7B3_FILES.txt) and [visual evidence](Evidence/Milestone33A7B3/README.md).
