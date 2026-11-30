# Milestone 30L.1 final implementation report

## Result

The production arena completed one bounded Windows Editor match from Boot to a single isolated result and back to MainLobby. Blue lost **0–1**. The run exercised four physical opening sprints and acquisitions, a Q2 break and one end reversal, a physical goal, replay, the centre restart, multiple possessions, an ordinary foul, real boundary throws, keeper saves and Full Time. Separate live fixtures exercised an exclusion through expiry and physical substitution, a third-foul replacement before a physical penalty, a standard keeper exchange and transaction cleanup at the final horn. A focused retest after the full match confirmed the halftime exchange fix. Personal inspection of 30L.1 remains pending.

## Task A — Match rules and lifecycle

- **Implemented in the current authority.** Physical shot release freezes the possession countdown until real recovery. Opposing acquisition resets 28, same-team shot recovery resets 18, goal throws reset 28 and corners reset 18. Same-team passes and ordinary retained fouls retain time. The match and disciplinary clocks still use actual play. The production scene keeps its four 80-second live periods, displayed as 8:00, and standard 28/18 possession/exclusion settings.
- **Implemented and tested in a staged batch.** The opposing-exclusion procedure requires one or more offenders from each side. Two evaluated White reports in one physics interval produced two distinct exclusions, four active White field players and Blue's throw with 28 seconds. A neutral loose restart keeps the clocks stopped until physical acquisition. Formal neutral-throw choreography remains open.
- **Implemented with focused physical evidence.** The 18-second Blue exclusion followed a real G hold. Motion continued through the red area. Pause froze the sanction and period clocks. Pointer Accept moved the reserve out of the bench. The original receipt survived unchanged until expiry. One eligible reserve entered, the outgoing athlete climbed out and returned to one seat, and the incoming record kept its own personal-foul count.
- **Implemented with focused physical evidence.** The third-foul fixture staged two prior fouls. A real H contact and a real wide shot passed through pending advantage. The miss awarded one penalty and kept a permanent third-foul receipt for the original cap. Ignoring the mandatory coach offer triggered bounded fallback. The replacement finished admission before the signal and the assigned taker scored from a physical penalty flight. The setup can now refresh the eligible defending keeper after a pre-throw admission. A fresh same-role keeper replacement was outside the observed fixture.
- **Critical corner exchange fixed and tested.** The normal route could stop with the outgoing player ineligible while the reserve waited. The rope blend never fully surfaced the original at the marked gate. A live retest completed admission of `Blue/catalog/wp_009` into the one Blue keeper controller, preserved field-player privileges and returned the original keeper to one seat. This checks ordinary same-role replacement. Excluded-keeper coverage and third-foul keeper admission remain unverified.
- **Implemented and partly verified.** Goal restart retains its award while an eligible taker returns and supports a physical undirected centre pass for a sparse side. The normal human centre release passed in the complete run. The match now closes exchange reservations and route actors at Full Time. A staged final-period fixture exercised the real horn with a reserve already rising and confirmed its seat was restored and gameplay locked. A queued replacement at the instant of a goal now follows the proper red-area route. The composed goal and post-admission final-horn states still need focused runtime verification.
- **Confirmed rules.** Standard World Aquatics Part Six, **26 November 2026**. The game's 15 representations per side include presentation-only guests. The offline mode retains its shipped draw. Formal World Aquatics tie shootouts, roster-exhaustion forfeits, temporary keeper exchanges into field slots, keeper cap change and emergency field-player penalty coverage remain open. [Rules comparison and official source](MILESTONE_30L1_RULESET.md)

## Task B — Playability and integration

- **Fixed in live integration.** The first advancing retry found a Blue presser still cached after the athlete entered the ineligible part of a physical exchange. Defensive marking, presser, loose-pursuit and offensive support now refresh on the existing eligibility revision. The successful four-quarter retry traversed that situation with no stale presser, pursuit or mark found by the monitor. The Q2 exchange remained in progress at the horn. Its cancellation initially left the outgoing athlete temporarily unavailable during Q3. Cleanup now runs before reverse-end sprint staging. A subsequent focused Q2→Q3 retest confirmed the original athlete stayed eligible under the same identity and field strength returned to six without a phantom re-entry.
- **Automated, rendered and inspected.** The successful complete run used real advancing physics at 1× with a 0.02 s fixed step and four shortened 22-live-second periods. It recorded 28 physical passes, eight shots and eight observed shot-clock holds, four keeper contacts, one confirmed goal and 44 non-null ownership notifications, including awarded restarts. Simulated human movement, passing and aim/shot controls drove the selected athlete. The trace includes a human pass with subsequent teammate recovery, Blue field shots, and human Blue keeper distribution. Standalone steal, mobile touch, other shot variants and pass types were not repeated in the complete run.
- **Replay observed.** The real goal entered the existing broadcast replay. A sampled replay interval retained score, period time, possession time and discipline. Live input resumed after the centre release, and only one goal receipt counted. Broader multi-goal replay, midway substitution, historical bench and referee poses, and replay while a sanction is active still draw on historical evidence or remain open.
- **Pre-match observed.** Boot reached the profile-backed lobby. The isolated arena started the approved ceremony and its normal Skip handler cleared it. One official BallController remained and Q1 opened with a real acquisition. The earlier run also exercised a virtual Skip pointer. The full 30K.3C ceremony, warmup and huddles were preserved and were not replayed from start to finish here.
- **Tactics and balance.** The short match gave genuine circulation, interceptions/recoveries, a keeper goal denial and distribution, and directional changes after halftime. There was no AI, stamina or shot probability tuning change. Historical center and 4–2/3–3 fixtures remain available. Standalone Press/Zone, both-sided center/numerical play, stamina recovery in every state, goalkeeper balance and broad manual control were not covered by the one full run.

## Lifecycle and result receipt

| Step | Successful complete-run evidence |
| --- | --- |
| Startup | Boot → MainLobby → real OlympicMatchArena with a memory-backed Quick Match session. Skip → Q1 setup → sprint → first physical acquisition. |
| Q1 | Human pass and same-team recovery, White scored once, replay, Blue centre pass and resumed play. |
| Q2 | Another physical opening, keeper save and distribution, a manual Blue corner exchange staged and the outgoing defender began leaving. Halftime interrupted the live exchange. |
| Q3 | One end reversal, live opening, reversed-end passing/shot and keeper contacts. A phantom optional re-entry was seen and fixed in the later targeted retest. |
| Q4 | Live opening, ordinary foul and human free throw, keeper involvement and boundary play. The horn froze play at 0–1. |
| Result | `HubMatchBridge` wrote one receipt through `HubProgression`. Re-observation produced no additional write. The result matched the final score and cleared the active session. The sandbox had one completed game and one receipt, then MainLobby dismissed the result. |

This is the completed full-match evidence from before the final localized halftime, goal-route and corner-gate corrections. The halted-keeper exchange and pending final-horn cleanup were retested after the last production change. The initial full attempt stopped at the quarter-break automation pointer. The actual visible Continue button worked when clicked through the Editor, and the corrected driver used its menu handler. The advancing match retry found the Q2 stale presser, which was fixed before the completed run. A startup timing failure was limited to the driver racing Boot's lobby load.

## Evidence and diagnostics

- [Full match contact sheet](Evidence/Milestone30L1/complete-match-contact-sheet.jpg) and [chronological integration trace](Evidence/Milestone30L1/integration-trace.txt). The Game View shots show live play, pass, shot, keeper contact, replay and reverse ends. The halftime and Full Time images were acquired during the transition fade. The [settled hub result](Evidence/Milestone30L1/17-isolated-result.jpg) shows the legible 0–1 receipt.
- [Exclusion and penalty contact sheet](Evidence/Milestone30L1/discipline-contact-sheet.jpg). The inspected sequence shows the offer, two separate waiting athletes, entry with the original still outside, the seated outgoing athlete and the mandatory penalty prompt. The stills do not establish finger, hip or foot clearance through every frame.
- [Live keeper admission](Evidence/Milestone30L1/06-keeper-admission.jpg) and [settled Full Time overlay from the pending-route fixture](Evidence/Milestone30L1/18-focused-full-time-cleanup.jpg).
- [Defect register](CORE_GAMEPLAY_DEFECT_REGISTER.md) and [diagnostic report](MILESTONE_30L1_DIAGNOSTIC_REPORT.md). The trace monitors official ball count, roster and bench identities, legal player and keeper count, clock ranges, human selection, pressers, markers and pursuit. It also observes score and result deduplication. Sampling and event checks cover observed transitions.
- [Exact paths](MILESTONE_30L1_FILES.txt) and [manual/Test Lab guide](MILESTONE_30L1_MANUAL_TEST_GUIDE.md). **Tools > Water Polo > Test Lab > Core Gameplay Integration > Play Short Match** freshly reached Q1 after one opening acquisition in the isolated 32-second fixture. It uses regular controls and AI. Existing Test Lab shortcuts cover focused center, passing, keeper, replay, and exclusion paths.

## Windows baseline and next athlete

The completed run used Unity 6000.6.7f1, Windows 11, an i5-12600K, 32,509 MiB reported RAM, RTX 5060 Ti with 7,891 MiB reported VRAM, D3D12 and the existing Mobile quality level. The Game View was 1421×434. One hundred normal Q1 gameplay frames had a 16.46 ms median whole-frame interval and 27.95 ms p95. Unity's frame-timing API reported a mean 17.81 ms CPU and 0.42 ms GPU at this resolution. Those counters include Editor conditions and do not isolate the cost of the athletes. The normal and reverse-end observations had about 1,386 enabled renderers, 34 Animators, 1,374–1,377 MiB Unity allocation and 116–124 MiB of managed heap used. Fresh per-view GPU, close-up/formation comparisons, per-frame GC allocation and Android performance remain open.

The active rigs measured 56 skinned renderers and 220,332 raw geometry triangles across fourteen starters. The four shared rig meshes and eleven referenced kit materials were observed on the active bodies. The sixteen reserve representations and full arena count are tracked separately in the trace. See the exact bind, clip, headgear, portrait and grip requirements for the future pilot. [Athlete compatibility inventory](NEXT_GENERATION_ATHLETE_COMPATIBILITY_BASELINE.md)

## Preservation and current Editor state

| Check | Initial and final |
| --- | --- |
| Git HEAD | `d05365066db8348a3cf16e6a60d0dc2c61e2394f`, 30K.4C. Initial status clean. No Git write was performed. |
| Production arena GUID | `5c4d3741df6b7f54e8cfd34d391d78d1`, unchanged. |
| Arena SHA-256 | `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`, unchanged. Rules and tests are code-only. |
| Real profile SHA-256 | `1B96FB05037F03ACA6A3DA47718846CD3F437AD52520006ECE6C4797A5AE8430`, unchanged. |
| Existing profile backup SHA-256 | `5D65F2A286165E79EBB3F222EDEF94906DA79CD128DE9D20992503B2E7EC097C`, unchanged. |
| Editor | Latest production recompile completed, with zero current Console errors and warnings. Stopped in clean OlympicMatchArena Edit Mode, Boot configured for normal Play. |
| Existing assets | No changes to character meshes, Blender sources, Unity scene serialization, ceremony, production profile/catalog, or `old-plan.md`. |

## Remaining acceptance and continuation

Rare restart and keeper rules remain partial, especially the potentially match-blocking case of a team with no possible restart taker, temporary keeper coverage, neutral referee throws, goal authorization during a prepared exchange and post-admission end-of-match disposition. Keep these in the gameplay register. Carry forward the developer's palm-to-ball concern, athletes' anatomy, faces, skin and swimwear, feet and wrists, goal-net clipping, pool-deck rebounds, unresolved replay poses and the prior presentation backlog. The accepted 30K.4C physical behavior is the continuation baseline. Developer approval of 30L.1 and Android testing remain open.

When 33A is explicitly authorized, use one pilot visual in the existing Athlete Preview. Compare the bind frames, dry and water scale, folded-limb coverage, cap and numbers, and palm contact against the current athlete before adding a pilot to a live slot. Then run the focused pose checks and Short Match from the manual guide and compare against the Windows baseline. Obtain personal review before any roster-wide rollout. [33A pilot order](NEXT_GENERATION_ATHLETE_COMPATIBILITY_BASELINE.md)

## Proposed Git commit

```text
Milestone 30L.1: Stabilize match clocks, roster transitions, and results

Hold the possession countdown at physical shot release and resolve it from
actual recovery or the awarded throw. Separate same-team and opposing
exclusion batches, and keep the legal centre award in reduced lineups.

Stage a bounded third-foul replacement before the penalty signal, refresh
keeper eligibility, and finish surfacing at the corner gate. Release
exchange reservations at halftime and Full Time and invalidate tactics
when the authoritative roster changes.

Add an isolated short-match Test Lab entry and advancing-frame checks for
substitution, discipline, the complete four-quarter lifecycle, replay and
one result receipt. Record the November 2026 rule comparison, evidence,
Windows baseline and next-athlete compatibility inventory.
```
