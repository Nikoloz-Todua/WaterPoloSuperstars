# Milestone 33A.5A manual review

1. Press Play in Unity. If needed, use **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** first. In MainLobby choose **Team > Athlete Studio** and open WPS Athlete 002.
2. Start with **Standing > Suit** and press **Reset Kit** for the original garment. Use the mouse wheel or pinch to zoom. Compare the standing shape and hem with the [Standing sheet](Evidence/Milestone33A5A/Standing.png).
3. Choose **Sitting > Legs**. Play at **¼×**, pause near the seated midpoint and orbit from side-on to both rear three-quarter angles and straight rear. Inspect the front crease immediately below the swimwear hem, the glute contour and the upper thigh. Compare at matching scale with the [Sitting sheet](Evidence/Milestone33A5A/Sitting.png).
4. Repeat with **Eggbeater**, **Possession**, **Receive**, **Pass** and **Shoot**. Replay each motion at **¼×**. Watch the hem and hip as each thigh rises and falls. Pause when the nearest thigh is most flexed. Inspect the knees, ankles and feet in the wider **Legs** framing. [Eggbeater](Evidence/Milestone33A5A/Eggbeater.png) · [Possession](Evidence/Milestone33A5A/Possession.png) · [Receive](Evidence/Milestone33A5A/Receive.png) · [Pass](Evidence/Milestone33A5A/Pass.png) · [Shoot](Evidence/Milestone33A5A/Shoot.png)
5. Compare the onset through the deeper angles in the [side-view flexion sweep](Evidence/Milestone33A5A/Flexion-Sweep.png). In Studio, switch to **Swimming** and **Sprint** and inspect the existing kicks and stroke recovery. Toggle the suit color or stripe once to check the moving hem, then restore with **Reset Kit**.
6. Close Studio with **X** or **Escape** and return to MainLobby. Choose **Play > Quick Match**, select **Skip Intro** and wait for opening possession. Use WASD to swim, Shift to sprint, and release the keys to tread. Watch a stationary player and the ball carrier through the normal camera. Return to MainLobby through the match menu. [Quick Match capture](Evidence/Milestone33A5A/Quick-Match.png)

The comparison sheets place **Before** above **After**. Orbit columns go from side through rear three-quarter and straight rear to the opposite rear three-quarter. The [final report](MILESTONE_33A5A_FINAL_REPORT.md) records the measured pose ranges, activation curve and geometry diagnostics.

## Repeat the Editor capture

With Boot running and MainLobby visible, invoke one entry at a time. `Before` suppresses the two new weights in the temporary Studio instance. `After` captures the live behavior. The script writes unlabeled image strips and motion signatures to `Temp/Wps33A5A` and pose CSVs to the evidence folder. `QuickMatch` opens the ordinary match UI with an isolated in-memory profile.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 55 --file Tools/Verification/AthleteDeepHipVerification.cs --entry AthleteDeepHipVerification.Before
unity command script run --caller plugin --skill unity-pipeline --timeout 55 --file Tools/Verification/AthleteDeepHipVerification.cs --entry AthleteDeepHipVerification.After
unity command script run --caller plugin --skill unity-pipeline --timeout 55 --file Tools/Verification/AthleteDeepHipVerification.cs --entry AthleteDeepHipVerification.QuickMatch
```
