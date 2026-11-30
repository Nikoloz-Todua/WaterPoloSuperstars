# Milestone 30K.4B manual Test Lab guide

Open `Assets/Scenes/OlympicMatchArena.unity` in the Windows Editor. Use landscape Game View. Stop Play Mode between fixtures. The Test Lab enters the saved production arena in an isolated match. The menu restores normal Boot startup on exit.

## Professional exclusions

Use **Tools > Water Polo > Test Lab > Professional Exclusions**.

| Entry | Steps and expected observations |
| --- | --- |
| Physical Defensive Exclusion and Re-entry | Press **G** while the selected Blue marker faces the unheld center. Confirm one exclusion for Blue #3, one personal foul, immediate selection of an eligible Blue player and the White restart. **H** or the contextual **FOUL** button can attempt evaluated contact when a valid opponent is in reach. Observe the calling deck referee, departure, dip under the rope, in-water wait and authorized return. The test does not require steering the excluded athlete. |
| Legal Center Contact | Leave the ball on the perimeter. Watch both players brace and swim to adjust position. There should be no exclusion just for proximity. |
| Ordinary Foul | Observe the existing protected restart and legal movement of the eligible players. The ordinary award should leave personal fouls unchanged. |
| Center Penalty Situation | With the defender close behind a facing carrier, press **H** to attempt contact and **T** to start the opposing shot as the hand reaches. Count a penalty scenario only if the referee awards a penalty or a pending delayed state is observed before a goal. |

During the temporary exclusion, pause with **Escape** or the top-right button and resume. The authoritative countdown and the excluded athlete's path should freeze while paused. During live play, **WASD**, arrows or the joystick move the selected eligible teammate. **C** must skip the excluded athlete. Switch the inspection view with **F8** as needed.

The automated third-foul fixture stages two existing personal fouls on the same isolated Blue player, then uses **G**, actual evaluated contact and the production authority for the final foul and replacement. It leaves the same slot unavailable until the new cap crosses the line, and retains the outgoing cap and three fouls in the old record.

## Numerical advantage

Use **Tools > Water Polo > Test Lab > Numerical Advantage**.

- **4–2 Attack and Compact Defense** stages a central White carrier. Press **G** as Blue to initiate the hold. Let the restart proceed. Watch White spread into four close positions and two perimeter positions while five eligible Blue defenders coordinate near the goal. Move the selected Blue defender with the joystick or **WASD** to see teammates adapt.
- **3–3 Attack and Cross-Pass Shift** stages a wide White carrier with guarded posts. Press **G** to award the exclusion and allow the restart. Watch for three close options and three across the perimeter. With White established in possession, press **T** to attempt an aimed cross pass through the existing passing system. Inspect the compact defense as the ball travels. A pass that does not physically release is an inconclusive shift check.
- **Tools > Water Polo > Test Lab > Advanced Team Tactics > Press and Zone Help Defense** remains the balanced-play test. Press **T** to toggle and compare marking behavior.

## Repeatable Windows probes

Start the matching menu before each command. Run Task-returning entry points through `script run`.

```powershell
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.PhysicalExclusion --timeout 55
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.RecoveredPossession --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.MandatoryReplacement --timeout 55
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.GoalAndReplay --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.AcrossHalftime --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.Multiple --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.FourTwo --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.ThreeThree --timeout 45
unity command script run --file Tools/Verification/Milestone30K4BVerification.cs --entry Milestone30K4BVerification.PressAndZone --timeout 45
```

Use **Physical Defensive Exclusion and Re-entry** for the first six entry points. The possession probe stages a reachable loose ball and the normal pickup must establish possession. The goal probe requests a physical shot and observes official scoring and replay. The halftime probe starts Q2 close to the horn to measure countdown continuity and the new gate. Use the matching numerical or Press/Zone menu for the final three entries. The short verification saves advancing Game View frames in [Milestone30K4B evidence](Evidence/Milestone30K4B/). Each run is independent.

Restore startup in Edit Mode with **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**. Developer visual acceptance, physical devices and the unsupported special cases in the report remain separate review items.
