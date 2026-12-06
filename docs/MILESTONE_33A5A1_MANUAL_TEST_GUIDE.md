# Milestone 33A.5A.1 manual visual sign-off

## Athlete Studio

1. Press Play in Unity. If a different Play entry has been selected, first use **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**. In MainLobby open **Team > Athlete Studio > WPS Athlete 002**.
2. Choose **Standing > Suit** and click **Reset Kit** to restore the original gray swimwear. Compare the standing body, waistband and leg openings. Zoom with the mouse wheel or a pinch. [Matched Standing views](Evidence/Milestone33A5A1/Standing.png)
3. Choose **Sitting > Legs**. Play at **¼×** and pause near the midpoint, approximately 1.50 s. Zoom until the hem and upper thigh fill the view. Drag around the model from exact side azimuth to front three-quarter and rear three-quarter, then inspect the other hip. The comparison's top row is 33A.5A and its bottom row is the candidate. Look for a shallower continuous crease, a less abrupt quad contour and a full glute contour. Inspect the remaining fold at the leg opening. [Matched Sitting views](Evidence/Milestone33A5A1/Sitting.png)
4. At **¼×** replay **Eggbeater**, **Possession**, **Receive**, **Pass** and **Shoot**. Pause where each knee is highest. Compare both hips during outward rotation and as the near leg rises and falls. Watch the original leg opening for abrupt shape changes and check normal aquatic elevation, knees, ankles and feet in the wider **Legs** view. [Eggbeater](Evidence/Milestone33A5A1/Eggbeater.png) · [Possession](Evidence/Milestone33A5A1/Possession.png) · [Receive](Evidence/Milestone33A5A1/Receive.png) · [Pass](Evidence/Milestone33A5A1/Pass.png) · [Shoot](Evidence/Milestone33A5A1/Shoot.png)
5. Use **Suit** to change the primary color and stripe accent. Repeat Sitting and Eggbeater with the stripe on and watch the leg opening under flexion. Restore **Reset Kit** after the check. [Stripe capture](Evidence/Milestone33A5A1/Sitting-Kit-Customization.png)
6. Replay **Swimming** and **Sprint** in **Full** view. Check the unchanged kick and stroke timing, relaxed hip silhouette and fitted suit. The synthetic side-view sweep shows the transition from 0° through 90°, with the real 87.51° pose in the Sitting sheet. [Swimming](Evidence/Milestone33A5A1/Swimming.png) · [Sprint](Evidence/Milestone33A5A1/Sprint.png) · [Flexion sweep](Evidence/Milestone33A5A1/Flexion-Sweep.png)

## Quick Match

1. Close Athlete Studio with **X** or **Escape**. From MainLobby choose **Play > Quick Match**, click **Skip Intro** and wait until play opens.
2. Watch a treading field player and a ball carrier from the normal gameplay camera. Use WASD to swim, hold **Left Shift** while moving to sprint, and release to return to tread. The on-screen joystick and **Sprint** are also available. Use the match menu to return to MainLobby. [Quick Match capture](Evidence/Milestone33A5A1/Quick-Match.png)
3. For sign-off, record the motion, camera position and side of any unacceptable remaining notch, bulge, seam or abrupt transition. The deepest seated phase has the strongest remaining fold. The build is ready for visual review.

## Repeat the Windows Editor capture

With Boot playing and MainLobby visible, run the two entries in order. `After` gathers the matched Studio samples, raw image strips and striped-kit capture. `QuickMatch` runs the normal lobby route with a temporary in-memory profile and drives the joystick and Sprint pointer handlers. The historical `Before` entry expects the original 33A.5A assets and driver. The existing before samples and comparison sheets are included for review.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 58 --file Tools/Verification/AthleteStructuralHipVerification.cs --entry AthleteStructuralHipVerification.After
unity command script run --caller plugin --skill unity-pipeline --timeout 58 --file Tools/Verification/AthleteStructuralHipVerification.cs --entry AthleteStructuralHipVerification.QuickMatch
```
