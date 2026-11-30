# Milestone 30L.1 live handoff

## Starting checkpoint

- HEAD `d05365066db8348a3cf16e6a60d0dc2c61e2394f` (`Milestone 30K.4C - Professional physical substitutions and active roster transitions`). Initial Git status was clean.
- Unity `6000.6.7f1` (`b22767f04f04`) was in Edit Mode with `Assets/Scenes/OlympicMatchArena.unity` open and Boot configured as the Editor Play entry. Pipeline reported zero current Console errors and warnings and no compilation failure.
- OlympicMatchArena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. Starting scene SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`.
- Real profile SHA-256 `1B96FB05037F03ACA6A3DA47718846CD3F437AD52520006ECE6C4797A5AE8430`. Existing backup SHA-256 `5D65F2A286165E79EBB3F222EDEF94906DA79CD128DE9D20992503B2E7EC097C`.
- The developer accepts the observed 30K.4C physical exchange for now. The referenced 30K.4C final report is absent at HEAD. Its live handoff, diagnostic report, manual guide, code and evidence are present.

Initial work is to establish the current rules, check the actual match authority and consolidate the defect register before production edits. All test runs must be isolated from the real profile.

## Task A implementation and focused evidence

- Published the [November 26 rules comparison](MILESTONE_30L1_RULESET.md) and [defect register](CORE_GAMEPLAY_DEFECT_REGISTER.md). Confirmed standard Part Six 28/18 settings. The production scene specifies four 80-live-second periods displayed as 480 seconds each, a three-personal-foul limit and fourteen starter slots. The default reserve presentation has eight chairs per team.
- Localized changes keep phase, restart and result lifecycle in `PrototypeMatch`, foul and admission decisions in `MatchRules`, and throws and possession in `BallController`. Physical shots suspend possession time until recovery. Same-team hold batches use the ordinary exclusion award. A neutral loose restart waits for acquisition. Sparse centre restarts can release a free throw without a receiver. Final time clears pending route reservations.
- Fresh isolated fixture passed an actual G hold, pause, the coach prompt's pointer Accept, physical arrival, expiry, exactly one reserve admission and the outgoing athlete seated under the original ID. A different physical fixture passed H contact during a deliberately wide shot, missed advantage, third personal foul, ignored mandatory offer, pre-throw reserve admission and the opposing penalty's physical goal. Neither fixture wrote to the real profile. [Focused Game View captures](Evidence/Milestone30L1/)
- The bounded Task A/B match run uses real production physics and an in-memory Quick Match profile. Only its live period length is shortened. Important transitions and performance samples go to `integration-trace.txt`.

## Integrated run and final targeted checks

- The completed Windows Quick Match was a 0–1 Blue defeat. All four periods opened with physical acquisition. The trace records a single goal, replay, a conceding-side centre pass, ordinary foul and free throw, boundary turnover, one halftime reversal, Full Time and one isolated result receipt. The result loaded, rendered and dismissed back to MainLobby. No disciplinary exclusion or completed substitution arose naturally in that run. A manual exchange was underway when halftime interrupted it. [Integration trace](Evidence/Milestone30L1/integration-trace.txt)
- The first advancing retry identified an ineligible cached presser during the Q2 exchange. Roster eligibility now invalidates presser, marker, pursuit and support caches. The full retry passed those checks and revealed a stale exit flag at halftime. The final change clears interrupted optional exchanges before the next sprint stages. A fresh focused Q2→Q3 fixture confirmed the original athlete was immediately eligible and did not need to re-enter. A separate staged same-side batch confirmed two White exclusions and a Blue free throw with 28 seconds.
- A later keeper exchange exposed a stuck optional corner route. The outgoing athlete reached the exact red gate, while residual submergence kept failing the surfaced entry test. The gate now resumes surfacing through the original animation blend. The retest physically replaced the starting keeper with Blue `wp_009`, kept one keeper authority and returned the original to one bench seat. A separate staged final horn also released an in-progress reserve reservation and restored the chair.
- Goal authorization with a queued exclusion replacement now leaves the outgoing athlete on the proper route to the red area. The full match preceded the final localized gate, halftime and goal-route corrections. An actual goal during a queued exclusion exchange still needs a dedicated live check.
- The completed run's current performance, source and compatibility inventory, exact verification limits, and next milestone handoff are in the [final report](MILESTONE_30L1_FINAL_REPORT.md) and [pilot baseline](NEXT_GENERATION_ATHLETE_COMPATIBILITY_BASELINE.md). Developer acceptance is pending. Stop before implementing 33A.
