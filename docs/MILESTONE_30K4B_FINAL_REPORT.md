# Milestone 30K.4B implementation report

**Status** · The core exclusion, legal water return, mandatory reserve transfer and numerical formations are implemented. This is a partial milestone. Special adjudication, reserve choreography and broader competitive verification remain open. Personal visual acceptance is pending.

## Task A · Exclusion, discipline and physical re-entry

| Area | Delivered behavior |
| --- | --- |
| Ruleset and baseline | World Aquatics Competition Regulations dated **26 November 2026**, Part Six §§ 2.5, 4.2, 8–12, 16–18, 20.7, 21.8 and Appendix 2. The saved arena retains **18 actual-play seconds**, three personal fouls, its independent 28-second possession clock and its existing compressed period clock. The previous slot-based route slid directly toward a corner and some return paths restored the pose by reset. |
| Classification | An explicit field hold goes through an evaluated hand-reach window. An unheld or dribbling opponent can yield an exclusion. An attacking push-off can yield an ordinary foul. Legal bracing and ball-only challenges keep their established paths. Probable-goal analysis checks the defended penalty area. A qualifying rear shooting contact can open a delayed decision and a goal can discharge it. |
| Authority and personal fouls | `MatchRules` creates a unique, retained receipt with stable athlete and team IDs, cap, original role, restart, contact, award time, configured duration, remaining time, personal-foul count, stage, authorization and replacement identity. A receipt on the athlete gates selection, collisions and ball interaction. `PrototypeMatch` supplies actual-play steps and `BallController` supplies established possession. |
| Referee and notification | One covering official points and sweeps toward the recorded exit, with the existing holding gesture, restart direction and whistle. A possession recovery produces the new beckon on legal entry. The existing banner identifies the cap, foul count and dismissal. The ordinary exclusion and penalty use distinct poses. Cap-number finger signs, red-card props and severe dismissal sequences remain open. |
| Departure and boundary | A field-local choice selects an accessible near side or end crossing. The 20 × 25 m field and 22.5 × 28.6 m basin define the route. The existing ropes stay at the surface. Athlete-root constraints preserve the goal mouth and keep active swimmers in the field. The authorized motor travels through the basin clamp, gives the goal net room and follows the marked facility-side rectangle behind the team’s current defended end. Ball flight and exit processing stay on their existing paths. |
| Rope crossing and wait | The production rig follows ordinary swim motion and lowers the visible head relative to the waterline during the authorized crossing. At the gate the same player surfaces and treads while waiting. Waiting positions are keyed per team and exclusion. No new athlete, Animator controller or Unity package was added. |
| Return | Time served, a confirmed goal, legal recovery of possession and the applicable awarded-throw paths can authorize entry. Time served and actual crossing are separate. Re-entry restores participation and the existing collider only inside the field after the dip clears. On goal authorization during departure, the nearby legal crossing is available after the presentation. Period orientation follows the defended goal. |
| Third foul and replacement | The outgoing record and personal fouls remain. The eligible, role-matched catalog reserve inherits the tactical slot with its own team-scoped ID, fouls and cap. The renderer changes identity at the gate and the incoming athlete swims through it. The bench consumes the corresponding seat. The verified third-exclusion fixture replaced Blue #3 with Blue #6. Presentation-only reserve guests are ineligible for transfer. Third-penalty replacement permission is recorded immediately, with physical admission held through the penalty phase and departure gate in this transitional implementation. |
| Keepers and special states | Temporary keeper exclusion stays within the same authority, with selection and keeper interaction gated. A permanent keeper slot can take a reserve keeper when one is available. A compact zone can cover a missing keeper while field privileges stay unchanged. Misconduct and violent action have explicit categories. The supported live violent-action entry uses a penalty and a 240-actual-play-second replacement restriction. These goalkeeper and severe cases are source-inspected. |

[Official current edition](https://www.worldaquatics.com/rules/competition-regulations) · [Exclusions and penalties, PDF pp. 238–241](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf#page=238) · [World Aquatics signal figures, PDF pp. 256–257](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf#page=256) · [Rules matrix and route details](PROFESSIONAL_EXCLUSIONS_AND_REENTRY.md)

## Task B · Numerical tactics, control and presentation

The 4–2 and 3–3 use the current attacking goal and live eligible field counts. Assigned targets reserve legal post and outlet spacing and adapt to the selected athlete’s position. The 3–3 requires post coverage and a suitable wide angle, with a short commitment and hysteresis. The five-player defense uses two low defenders and three shifting lanes, with the existing one-arm blocking system. The smaller-team fallback allocates only current eligible players. Equal-strength play uses the established assignments.

The power-play decision reads real lanes, separation, shot quality, goalkeeper position and time pressure. It requests an existing pass or shot from the tactical AI only where applicable. The human team retains intentional pass and shot release. Counterattacks can continue before the attack settles. The defending shape blends toward normal marks after its returning player completes entry. Goalkeeper shading is small and uses the existing save motion, range and threat checks.

The existing four-button HUD displays field strength, the selected player’s foul count and up to two active cap records. The operator sees countdown, gate approach, entry or the outstanding replacement. The two bench actors nearest the front of the affected side can acknowledge a decision with the existing restrained pose. Goal reactions still receive their event from confirmed scoring. Live Game View stays with the existing broadcast camera during ordinary exclusions. The evidence camera uses the existing editor-only viewpoints.

The tactical changes use small cached arrays, eligibility-driven refreshes and a bounded sample cadence. Desktop verification does not establish mobile performance. Replay observes recorded poses and scores through the established playback path. Historical referee and bench animation and explicit exclusion event playback are open.

[Numerical architecture and coaching sources](MAN_UP_MAN_DOWN_TACTICAL_ARCHITECTURE.md)

## Fresh Windows verification

| Check | Outcome |
| --- | --- |
| Real center hold, ordinary clock, selection and pickup | **Passed.** One evaluated holding contact called against Blue #3. Immediate exclusion and one personal foul, automatic legal selection and rejection of an excluded pickup and direct selection. The clock held in setup and pause and expired after 18 seconds of live play. Waiting, surface crossing and return completed. |
| Early possession, goal and replay | **Passed.** An eligible Blue athlete picked up a reachable staged loose ball. A separate White shot scored via actual goal crossing. Both conditions authorized return. Replay left the live position, stage, foul count and referee decision count unchanged. |
| Halftime | **Passed.** An accelerated Q2 horn preserved one personal foul and 13.38 seconds. The waiting point reversed from Z −13.18 to +13.18 in Q3 with eligibility still gated. The test observed route initialization and did not wait for the full opposite-end swim. |
| Mandatory replacement | **Passed for a third exclusion.** Two prior personal fouls were initialized. A third actual hold dismissed the old cap. A matched reserve transferred after lawful time served and waited for the physical entry before attaining full strength. The penalty-specific substitute entry and keeper replacement remain unverified. |
| Historical center penalty | **Passed for delayed advantage.** The physically valid rear contact and shot occurred together, a pending penalty appeared and the successful goal cleared it. A failed shot followed by a taken penalty remains unverified. |
| Historical fronting check | **Partial.** Front position was observed at 0.68 m separation. The older verifier failed its maximum rendered root-step bound at 0.43 m after a frame interval. That specific regression check remains open. |
| Press/Zone and legal center contact | **Passed for the observed switch.** T changed Zone to Press in the existing fixture. The short center contest generated no referee decision or exclusion. |
| Independent exclusions | **Passed for two separate same-team holds.** Physical contact created separate Blue #3 and #1 receipts. Both athletes reached distinct waiting positions, with 8.48 and 13.28 seconds remaining and an authoritative 6-on-4 field count. Same-whistle opposing adjudication remains unsupported. |
| Numerical formations, human control, pass | **Passed for the staged formations.** Inputs caused actual exclusions, then 6-on-5 and compact defense. W moved the selected eligible defender in both. A separate 3–3 fixture released an aimed physical cross pass and one sampled defense target shifted laterally by 0.75 m. The 4–2 fixture did not exercise the same pass. |

The fresh verification is intentionally focused on short isolated segments. The broader natural introduction duration, physical mobile input, official hub Exit and every ordinary/penalty/save combination remain outside this verification run. The prior 30K.4A results remain historical. [Diagnostic report](MILESTONE_30K4B_DIAGNOSTIC_REPORT.md) · [Exact Test Lab menu paths and commands](MILESTONE_30K4B_MANUAL_TEST_GUIDE.md)

## Advancing Game View evidence

| Evidence | Coverage |
| --- | --- |
| [Contact](Evidence/Milestone30K4B/01-Center-contact.jpg), [official](Evidence/Milestone30K4B/02-Referee-exclusion.jpg), [departure](Evidence/Milestone30K4B/03-Departure.jpg), [under rope](Evidence/Milestone30K4B/04-Under-rope.jpg), [outside](Evidence/Milestone30K4B/05-Exterior-swim.jpg) | Staged close contact, actual exclusion cue and cap, natural departure with the visible rope retained, exterior swimming |
| [Waiting and clock](Evidence/Milestone30K4B/06-Reentry-area-and-countdown.jpg), [return](Evidence/Milestone30K4B/07-Legal-return.jpg), [continued play](Evidence/Milestone30K4B/08-Play-continues.jpg) | Blue’s marked gate, live countdown and return to the same game |
| [Third foul](Evidence/Milestone30K4B/Third-02-Referee-exclusion.jpg), [replacement at gate](Evidence/Milestone30K4B/Third-07-Legal-return.jpg), [new cap](Evidence/Milestone30K4B/Third-08-Play-continues.jpg) | Dismissal and mandatory transition |
| [4–2 broadcast](Evidence/Milestone30K4B/Numerical-FourTwo-broadcast.jpg), [4–2 overhead](Evidence/Milestone30K4B/Numerical-FourTwo-overhead.jpg), [3–3 broadcast](Evidence/Milestone30K4B/Numerical-ThreeThree-broadcast.jpg), [3–3 overhead](Evidence/Milestone30K4B/Numerical-ThreeThree-overhead.jpg), [cross pass](Evidence/Milestone30K4B/Numerical-ThreeThree-after-cross-pass.jpg) | Live formation development, compact defense and physical ball circulation |
| [Replay](Evidence/Milestone30K4B/Goal-Replay.jpg), [reversed gate fixture](Evidence/Milestone30K4B/Halftime-Reversed-gate.jpg) | Replay alongside a live exclusion receipt and Q3 after the end flip |
| [Two exclusions at the gate](Evidence/Milestone30K4B/Multiple-Waiting-at-gate.jpg) | Two visible waiting athletes, independent timers and 6-on-4 |

Development review inspected representative frames. The underwater view shows a submerged head and torso below the unchanged rope. The close referee view shows the arm gesture with the cap and foul count in the banner. Remaining gesture realism, surface and net clipping in other routes, and spacing in more crowded gates need personal inspection.

## Remaining work and 30K.4C continuation

- Same-whistle opposing adjudication, retained possession and neutral throws under Article 10.9, deliberate illegal-entry and restart-interference penalties, penalty-interference dismissal flow, full card gestures and severe multiple-penalty sequences remain incomplete.
- Third-penalty immediate physical replacement, deck-to-water reserve entry, outgoing pool exit, goalkeeper substitution through another field slot, and full physical exchange presentation remain open. The gate identity exchange is the 30K.4B transition. Match history and the selected lineup are held separately.
- Wider two-ended power plays, manually controlled man-up shooting, independent interception tests, penalty goalkeeper coverage, timeouts, all multi-exclusion combinations, Android, physical keyboard and broader HUD safe-area checks remain open. Existing options remain available for focused review.
- Preserve unresolved walking, standing, foot planting, hand and shoulder deformation, swimwear fit, coach clothing and movement, tunnel details, lateral fake, palm contact, neutral possession, independent left-hand catching, hand transfers, goalkeeper balance, live high-fives, goal-net clipping, water, deck rebound, historical bench replay, manual scoring-bench review, team chants, introduction duration, portraits, the dedicated pre-release quality pass and general optimization.

When 30K.4C is authorized, use this report and the saved OlympicMatchArena. Reuse `MatchExclusion` for departure and return permissions, `VenueTeamFacility` for legal geometry, `SwimmerMotor` for bounded crossings and existing roster records for identity. Complete the extra penalty and goalkeeper verification before extending the transfer. Keep discretionary selection and presentation on top of the match-owned roster. Exercise the actual hand contact and outgoing deck path, then validate cap, foul and scoring-history continuity on both ends with isolated profile and replay checks. Milestone 30K.4C work has not started.

## Assets and preservation

The exact Unity source, test and evidence paths are listed in [the change inventory](MILESTONE_30K4B_FILES.txt). The production arena stays at `Assets/Scenes/OlympicMatchArena.unity` with its two original referee models under `Assets/Equipment/ProfessionalReferee/`. The existing athlete, kit, bench and coach assets were reused. Blender MCP communication was confirmed with Blender 5.2.3 LTS. No Blender source file, authored Action or production asset import setting changed.

| Checked value | Starting and final results |
| --- | --- |
| Git checkpoint | `178fb177841a14b091d3195ca2ddace23166831a` at both ends. Clean starting working tree. No Git writes. `old-plan.md` was untouched. |
| Arena GUID | `5c4d3741df6b7f54e8cfd34d391d78d1` at both ends |
| Arena scene SHA-256 | `A2E9FEBA9EAFFF5D08EFE2A35B8AFBEF97C1E455F1B9E95AE45F3F2E3CBFF48E` at both ends |
| Real profile SHA-256 | `5285FF191B8DFFEE6581D8DE4A270C8B9876014051095B48DB9AA5E663D50713` at both ends |
| Editor and compilation | Unity `6000.6.7f1`. Fresh compilation completed. Final Console had zero current errors and zero warnings. OlympicMatchArena is open in saved Edit Mode. |
| Boot | `Assets/Scenes/Boot.unity` is the Editor Play override and first enabled build scene. The initial override was blank. |
