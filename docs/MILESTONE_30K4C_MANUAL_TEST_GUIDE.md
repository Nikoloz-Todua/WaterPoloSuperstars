# Milestone 30K.4C manual test guide

Use Unity `6000.6.7f1`. Open the saved production `Assets/Scenes/OlympicMatchArena.unity` in Edit Mode before running a Test Lab shortcut. Fixtures use the real scene as isolated matches. The introduction is skipped automatically and the real profile remains outside the fixture session. Stop each review after the relevant sequence. The shortcuts restore the prior Editor Play entry when they exit.

## Exclusion and rule checks

- **Tools > Water Polo > Test Lab > Exclusion Final Corrections > Departure, Crossing and Resurfacing**. On the staged defender press **G**. Watch the sequence from contact and referee identification through the exterior lane, short dip, surfacing, wait and ordinary return. Watch the selected cap change immediately and the scoreboard remain responsive. Pause briefly during the wait to compare clocks.
- **Tools > Water Polo > Test Lab > Exclusion Final Corrections > Same-whistle and Improper Entry Fixture**. Use this shared setup with the `OpposingHolds` and `ImproperEntry` verification entries below. The first initializes a pair of eligible close-contact reports in the same step. The second uses **G** to produce the original foul and stages a later unauthorized body crossing. Neither assigns a final ruling, eligibility state or score.
- **Tools > Water Polo > Test Lab > Exclusion Final Corrections > Center Penalty - Missed Advantage Setup**. Use `MissedAdvantage` to stage a wide shot and defender reach. Watch for the initial goal opportunity, penalty decision after the physical miss, assigned taker and the penalty restart.
- The retained **Tools > Water Polo > Test Lab > Numerical Advantage** fixtures cover 4–2 and 3–3 attack and man-down coverage. The fixture player remains under manual movement control. Use **G** to apply the staged exclusion and **T** to request an actual cross pass when that fixture supports it. Broader 30K.4B personal visual review is still open.

## Substitution checks

- **Tools > Water Polo > Test Lab > Professional Substitutions > Manual and Coach Substitution**. Open **Pause > Substitutions**. Tap the OUT and IN rows to cycle eligible options. Review cap, position, available rating, personal fouls and stamina. Choose **VIA CORNER** or **VIA FLYING**, confirm, and resume. A queued request can be cancelled while paused. The keeper row offers a designated keeper only.
- **Tools > Water Polo > Test Lab > Professional Substitutions > Substitution During Active Exclusion**. Press **G** and accept the Blue coach offer. The reserve leaves the chair, launches into exterior water, and waits separately near the original. The field-strength indicator stays 6-on-5 until the crossing finishes. Follow the outgoing swimmer onto deck and back to the correct chair.
- Repeat the same setup and decline or ignore the suggestion. The originally excluded athlete should use the ordinary return procedure. The manual panel can also request an eligible replacement before the original starts crossing.
- **Coach Assisted** is the match default. **Coach Manual** disables optional prompts. **Coach Automatic** makes optional decisions for the human side. The opponent uses automated requests. Mandatory requests keep a brief selection window with fallback in Manual and Assisted.

## Short automated probes

Use the Unity Pipeline CLI with the Game View advancing. Launch the corresponding fixture before each entry. The entries are in [Milestone30K4CVerification.cs](../Tools/Verification/Milestone30K4CVerification.cs).

```powershell
unity command script run --file Tools/Verification/Milestone30K4CVerification.cs --entry Milestone30K4CVerification.ExclusionReplacement --timeout 75
```

Additional entry names are `EarlyExclusionReplacement`, `OpposingHolds`, `ImproperEntry`, `MissedAdvantage`, and `ManualFlying`. Results and the scope of each assertion are in the final report. Rendered Windows captures live in [Evidence/Milestone30K4C](Evidence/Milestone30K4C/). Assess hand, feet, hip and waterline clearance from the actual views. End by stopping Play and checking Boot remains the normal entry via **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**.
