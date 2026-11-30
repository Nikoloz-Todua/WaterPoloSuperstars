# Milestone 30L.1 manual review

Open the saved `Assets/Scenes/OlympicMatchArena.unity` in Unity 6000.6.7f1 Edit Mode. The Test Lab shortcuts use a direct arena session outside the profile. Use **Tools > Water Polo > Play > Play Full Game** for normal profile-backed play when you intend to create a real match. Stop each focused fixture when its sequence ends.

## Short live match

1. Choose **Tools > Water Polo > Test Lab > Core Gameplay Integration > Play Short Match**. Intro skips into the regular opening sprint. Both teams use the production roster, ball, AI and rule systems. The four periods each run for 32 live seconds in this fixture.
2. Hold **Left Shift** for the sprint and move with **WASD** or the arrow keys. Approach the ball and watch the selected athlete. Use **C** to switch. With the ball, aim and press **B** to pass. Tap or hold and release **Space** to shoot. Use **J** to fake and **Left Shift** to sprint or dribble. **Q + Space** is Skip Shot. **Q + B** is wet pass.
3. Defend using **F** for steal, **K** for block, **H** for a contextual foul challenge, or **G** for an intentional hold where the position allows. Observe that body contact without a foul interaction can remain legal. The attack HUD shows SHOOT, PASS, FAKE and SPRINT. The defense HUD shows FOUL, STEAL, BLOCK and SPRINT.
4. Open **Pause > Substitutions**. Pick an eligible non-carrier and an eligible reserve, choose **VIA CORNER** or **VIA FLYING**, confirm, and resume. Check who controls the ball during the outgoing player's exit. Use **Continue Match** at the breaks. The teams change ends after Q2. Confirm the final score stops changing on the result overlay.
5. If you want an immediate shooting chance before the live session, use **Tools > Water Polo > Test Lab > Match Continuity > Goal Reactions and Centre Restart**. Try a genuine shot without scripting the score. Observe the celebration, replay and centre restart if it scores. **Enter** advances the presentation and **Backspace** skips it.

## Other existing fixtures

| Menu path after **Tools > Water Polo > Test Lab** | Review |
| --- | --- |
| **Shooting and Passing > Directional Passing** and **Moving Receiver** | Aim at a particular teammate, release and observe the selected receiver and recovery. |
| **Player Contact and Defense > Manual Steal** | Press **F** in range and watch the exclusive possession change. Also try the protected-ball variant. |
| **Center Play > Center Defender Fronting**, **Center Wet Entry Pass**, **Backhand Center Shot**, and **Turning Center Shot** | Check waterline positioning, direction, release and physical interception on the intended end. |
| **Advanced Team Tactics > Press and Zone Help Defense** / **Double-Center Attack** | Watch assignment changes, perimeter widths and distinct center marks. |
| **Numerical Advantage > 4–2 Attack and Compact Defense** and **3–3 Attack and Cross-Pass Shift** | Verify support movement while the human still controls the selected athlete. |
| **Exclusion Final Corrections > Departure, Crossing and Resurfacing** | Press **G**. Pause during the wait and compare clocks. Look for a short crossing and legal surfacing. |
| **Professional Substitutions > Substitution During Active Exclusion** | Press **G**, accept the coach offer, then watch both athletes stage. A decline or ignored optional offer should leave the original athlete on the ordinary return path. |
| **Professional Substitutions > Manual and Coach Substitution** | Queue and cancel a request while paused. Check caps, positions, personal fouls, stamina and available role-matched reserves. |
| **Exclusion Final Corrections > Center Penalty - Missed Advantage Setup** | Use the automated third-foul entry below for the genuine rear contact and missed shot. It stages two prior fouls. The third and the physical penalty both come from match authority. |
| **Exclusion Final Corrections > Same-whistle and Improper Entry Fixture** | Use `SameSideHoldBatch` to stage two evaluated reports from White in one physics interval and check Blue's free throw and 28-second reset. |

## Pipeline verification

Run the focused entries only after opening their matching fixture. Run `CompleteMatch` from Play Mode started at Boot. It creates an isolated memory profile, sets 22 seconds per period on the runtime instance, and uses the real quarter and result handlers. It writes the trace and images under `docs/Evidence/Milestone30L1/`.

`KeeperExchange` and `PendingAtFullTime` both start from **Core Gameplay Integration > Play Short Match**. The first exercises the normal corner route and answers a human free throw if it interrupts the exchange. The second stages the fourth period only after the reserve stands and executes the existing final-horn path.

```powershell
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.ExclusionExchange --timeout 80
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.ThirdPersonalPenalty --timeout 65
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.SameSideHoldBatch --timeout 45
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.InterruptedAtHalftime --timeout 55
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.KeeperExchange --timeout 58
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.PendingAtFullTime --timeout 38
unity command script run --file Tools/Verification/Milestone30L1Verification.cs --entry Milestone30L1Verification.CompleteMatch --timeout 195
```

Stop Play when done. **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** restores the normal startup if needed. Review the evidence and the limitations in the [final report](MILESTONE_30L1_FINAL_REPORT.md).
