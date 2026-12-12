# Milestone 33A.5E delivery report

## Starting point

Clean `main` at `9ee25d12be699356877c473eb47dde5985bce47b`, the 33A.6 Practice Pool and water checkpoint. Unity `6000.6.7f1`. The normal Boot entry reached MainLobby in advancing frames before any gameplay changes. The old handoff's remaining water, anatomy, fixtures and device backlog are retained in the plan.

## Quick Match implementation

- **Authority and clocks.** PrototypeMatch still owns phase and the stopped/live clock boundary. MatchRules owns eligibility, timing, fouls, discipline and placement. BallController owns the one 220 mm, 450 g physical ball. The visual restart happens on the authoritative physical release. A normal same-team free throw preserves possession time. An exclusion, corner, goal throw and penalty rebound retain their distinct possession treatments.
- **Free throws.** Restart marks use the ball at the award and the nearest legal Goal Area edge when applicable. Nearby and equally ready alternatives are selectable, with a bounded attacking second-nearest interpretation. Selected swimmers use the existing motor to approach the mark. It stays a short decision. An expired allowance awards a free throw to the other team.
- **Positioning and interference.** Attackers use existing support, wing, center and drive tactics. Defenders keep marking and adjust the center matchup. Defenders near the taker retreat. A block inside clearance or a persistent failure to retreat can receive an exclusion. The clock and ball-contest gates are independent of swimming and water updates.
- **Self-play and scoring.** Players can pass, self-toss or physically release the ball onto the water. The self-release uses the evaluated hand position to keep the ball by the selected athlete, resolving a stale-position issue reproduced with immediate input. Ordinary recovery, fakes, passes and shot selection then resume subject to scoring eligibility. The short decision window and prior held inputs confer no immunity or automatic shot. A continuously held fake does not start play.
- **Corners and goal throws.** The goal-line crossing uses the established ball touch and boundary authority. Both mirrored corners use the nearest two-metre sideline mark, an eligible taker and clearance of the attacking Goal Area. A routine goal throw uses the standard broadcast view with nearby/ready selection and the full possession award.
- **Penalties.** An eligible alternate swimmer may approach behind five metres before the whistle. Other swimmers clear six metres and three metres around the shooter. The goalkeeper station checks an evaluated head with a safety margin behind the line. A single press after the referee signal starts one continuous physical shot. The field-encroachment retake path preserves an earned goal and retakes a miss. The existing period-ending dead-ball exception remains in force.
- **Camera and input.** The saved uGUI controls and the single GameplayCamera blend behind the current free-throw or corner taker and focus on the penalty goal. A projected cap identifies a moving pass outlet. A goal-plane reticle shows penalty aim. Pass and self-play can happen during the camera blend. After a release the view returns to broadcast or hands off to the existing replay. [Control table and camera](SET_PIECE_CAMERA_AND_AIMING.md)

## Official rules

Reviewed the standard seven-a-side November 26, 2026 Part Six, especially Articles 6–16 and Appendix 10. The consolidation and approved markup disagree over the §7.5.1 direct-shot exceptions. The implementation follows the approved markup's restrictive interpretation. After visible release, §§7.5.2–7.6 govern when the same athlete can shoot. The verified one-metre clearance is from the taker. Article 16.3.3 requires the entire head behind the line. The 3.6-second ready decision allowance is game tuning. [Rules and unresolved wording](PROFESSIONAL_RESTART_RULES.md)

## Rules regression matrix

| Scenario | Official article | Expected | Observed in production Quick Match | Status |
| --- | --- | --- | --- | --- |
| Midfield ordinary foul | 12.4–12.6 | Correct team and ball location, stopped clocks | Nearby Blue taker, ball-based mark, period and possession both stationary | Verified |
| Goal Area and inside six | 7.4, 7.5.3, 12.5.1, 20.4 | Use legal Goal Area edge, reject immediate shot | Near-goal ordinary gate, relocation to the front edge and inside-six gate after water release | Verified for front edge |
| Taker eligibility | 12.4.2, 14.4.1, 16.2.2 | Only qualifying free-throw alternatives, wider corner and penalty eligibility | Distant rejection, C changed between near-equal athletes, selected corner and penalty alternatives | Verified for these cases |
| Retreat and illegal block | 10.1.1, 12.7–12.8 | Measured from taker, allow retreat and sanction close interference | Defender finished beyond one metre, keyboard block inside clearance produced one exclusion | Verified |
| Continued tactical movement | 12.6, 10.1.4 | Dead ball with permitted off-ball positioning | Both teams and the center pair moved in world coordinates with stopped clocks | Verified |
| Ordinary decision expiry | 8.2.9, 12.4.1, 12.8.1 | Delay turns over possession | Timer did not refill after taker change, delay awarded White a free throw, AI physically resumed | Verified |
| Quick pass and two self-restarts | 12.4.3, 12.6, Appendix 10 §2.70 | Visible release, real flight and live play | Aimed B pass, T self-toss and keyboard/touch water release through the physical ball | Verified |
| Direct and follow-up shots | 7.4–7.6, 8.2.13 | Apply the chosen interpretation consistently | Rejected behind and inside six and at the corner. The same taker recovered a physical toss behind six and released a legal shot. The same gate governs mobile SHOOT. | Verified for these cases. Published text remains disputed. |
| Corner/goal throw distinction | 13–14, 9.10.2, 9.11.1 | Correct team, mirrored marks and differing clocks | Keeper touches awarded both corners and a Q3 corner at the reversed end. Untouched exit awarded a defending goal throw and 28 seconds. An attacking swimmer in the Goal Area blocked release until clear. | Verified for keeper exits, untouched exits and the staged invalid corner position |
| Penalty sequence and shot | 16.2–16.4 | Correct roles, whistle, one release | Touch aim, alternate taker, one evaluated throwing motion, 5.00 m release plane and physical goal | Verified |
| Late encroachment | 16.6 | Preserve a goal or retake a miss after exclusion | Staged late field encroachment, physical miss, one exclusion and same-taker retake | Verified for this miss |
| Penalty recovery | 16.3, 16.6–16.7 | Allow keeper movement after the signal and resume live after a save or legal rebound | Goalkeeper moved off the line after the whistle and made a natural save. A separate staged keeper parry produced a live loose rebound with the 18-second recovery clock. | Verified for a natural save and staged loose rebound |
| Rare and period-ending cases | 6, 10, 15, 16.5–16.8 | Apply isolated special cases without state leaks | Existing neutral and end-period paths retained. Dedicated field goalkeeper and prolonged-warning cases require further coverage. | Partial |

## Evidence and performance

The fixtures use the normal hub route to OlympicMatchArena, a memory-backed profile and the saved fourteen-starter roster. The camera and HUD operate on real frames and the normal match code. World-space staging creates reproducible fouls and boundary approaches. Period one and two end through the existing clock authority in the accelerated end-switch fixture. This milestone did not play an unrestricted full-length match.

In the latest midfield sample, the match clock stayed at 80.00 live seconds and the possession clock stayed at 28.00 for 1.75 measured seconds. The attacking center moved 1.82 m, its opposing center-back moved 1.60 m, and the near defender retreated to 1.18 m from the taker. The self-toss restarted both clocks. [World positions and clocks](Evidence/Milestone33A5E/Ordinary-telemetry.txt)

The 1560×720 landscape test checked a real safe-area raycast and CanvasRenderer for the measured PASS and RELEASE TO WATER controls. The penalty joystick changed the aim point through simulated touch. Touch used Windows Input System devices. The existing saved Canvas, EventSystem, controls and marker references were reused.

The final Windows Editor 40-frame comparison measured p50/p95 frame times of 16.12/18.76 ms live and 17.29/20.07 ms during a free throw. Restart marker p95 was 0.008 ms camera, 0.052 ms tactical positioning, 0.008 ms passing target and 0.004 ms input. The whole-Editor frame GC counter p95 was 16,749 bytes, including the harness. These are Windows Editor observations. Android hardware, OS Back and physical phone safe areas remain open. [Profiler sample](Evidence/Milestone33A5E/Restart-Performance-telemetry.txt)

The videos use sampled Game View frames with no audio track. [Quick pass](Evidence/Milestone33A5E/Ordinary-Quick-Pass.mp4) · [Self-toss and resumed play](Evidence/Milestone33A5E/Ordinary-Self-Toss.mp4) · [Corner preparation and pass](Evidence/Milestone33A5E/Corner-Preparation-and-Pass.mp4) · [Penalty selection and shot](Evidence/Milestone33A5E/Penalty-Selection-and-Shot.mp4)

The natural penalty save passed after the goalkeeper was allowed to swim forward as soon as the whistle sounded. Before the signal the keeper still occupies the behind-line station. The test recorded one physical save on an elevated central attempt, and the match returned to Playing at 0–0. [Natural penalty save](Evidence/Milestone33A5E/Penalty-Save-telemetry.txt)

Fresh regressions covered live passing and receiving, all existing professional shot loads, goalkeeper distribution and reactions on both teams, one-arm block, physical steals, a reserve keeper exchange, fake-to-pass and fake-to-shot, and replay. The production fake fixture's separate keyboard/mobile hold sub-check stayed incomplete. The Practice Pool walkthrough verified keyboard progressive fake, pass/return, physical shots, touch controls, cap-draft continuity, unchanged progression and return to MainLobby. Its first comparison used a stale verification profile binding and passed after rebinding the test lobby. [Quick Match regression](Evidence/Milestone33A5E/Quick-Match-regression.txt) · [Practice Pool regression](Evidence/Milestone33A5E/Practice-Pool-regression.txt)

The rendered hold and release were inspected using the shared athlete, with the restart self-release tied to the evaluated grip. Fingertip mesh clearance through all camera angles remains a visual review item. [Rendered evidence](Evidence/Milestone33A5E/) · [Manual guide](MILESTONE_33A5E_MANUAL_TEST_GUIDE.md) · [File manifest](MILESTONE_33A5E_FILES.txt)

## Preservation and review

OlympicMatchArena retains GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and its original saved scene bytes. The real profile and backup hashes matched. Original athlete, swimwear, Meshy, Blender, kit and arena assets were preserved. A property check on the saved scene confirmed one overlay Canvas, one EventSystem, four context controls and one main camera. The Editor is stopped in saved OlympicMatchArena Edit Mode with Boot configured as the normal Play entry.

Strict Unity compilation completed with zero errors and warnings. The final console cursor returned zero new errors and warnings. Earlier in the run three water mesh teardown errors were reproduced and fixed with a liveness guard. An initial test-only Game View resolution restoration error was corrected, and the temporary resolution setting was removed. Unity verification followed the CLI Play Mode verification loop and Pipeline script runs. Saved HUD checks use the package's Canvas, Canvas Scaler, Basic Layout, Rect Transform, Multi-Resolution, EventSystem, Input Modules, Graphic Raycaster and TextMesh Pro guidance. [Final Editor and file audit](Evidence/Milestone33A5E/Editor-delivery.txt)

Git writes did not occur. Review the rendered set pieces and rare infringements before signing off visual and full rules acceptance. Water, anatomical, equipment and remaining athlete work stay in the backlog.
