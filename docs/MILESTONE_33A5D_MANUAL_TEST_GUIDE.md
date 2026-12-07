# Milestone 33A.5D developer review

Start Unity Play normally from **Boot**.

## Athlete Studio

1. Open **Team > Athlete Studio**. Select **Goalkeeper > Full** at **1×** and watch the full sequence. The six saves start approximately every 1.23 seconds, followed at 7.38 seconds by the floating-ball gather and raised outlet. The order is high central, high left, high right, low left, low right and lob.
2. Choose **Replay**, **¼×**, and **Upper** or **Hands**. Pause while each palm opens. Drag from the front to the side to examine finger spacing, forearm rotation and armpit folds. Try **Full** to see the leg press and descent. Use the wheel or pinch to zoom.
3. Select **Block** and then **Steal**. Each uses the left arm for the first segment and the right for the second. Watch the non-blocking hand and the reach as the arm slows and recovers. Select **Possession** and **Receive** to compare with the regular offensive grip.
4. Confirm kit colors, cap controls, camera presets, **Play**, **Pause**, **Replay**, **½×** and **¼×**, then use **X** or **Escape**.

Studio presents a dry rehearsal. Use Quick Match to judge contact, possession and outcome.

## Quick Match

1. Choose **Play > Quick Match > Skip Intro**. Watch a keeper while the offense moves the ball across the perimeter. The keeper should follow toward the new angle with hands near the surface. Try central and late wide shots, left and right shots, a low shot and **R + Space** for the high arc. **L** remains the lob pass. Review both ends where a save occurs.
2. Watch a high central save and a lateral reach. Compare the working palm with the support hand. After a parry, follow the live ball. After a catch or a loose-ball pickup, check the yielding catch or palm-down floating grip, then use **B** or **PASS** toward an outlet. The ball should stay with the same grip through its rise and separate once at release.
3. Select a field defender with **C** when appropriate. Use **K** or **BLOCK** with the threat on each side, then near the centerline. Hold and release while treading, swimming and sprinting. Check the opposite arm, block height and arm recovery. Try a shot around the blocker as well as one through the raised hand.
4. Use **F** or **STEAL** near an exposed left or right ball and again from farther away. Check a held ball, a leading dribble, a loose ball and a reachable opponent pass. Compare secure possession, a loose deflection and a miss. Pass or shoot as soon as you secure a steal. Try the existing dedicated **FOUL** and **G** hold controls separately to review an officiated contact.
5. Hold **J** or **FAKE** through the effort rise and recovery. Try immediate pass and shot transitions, then repeat under defensive pressure. Check centre play, a goal replay, and return to MainLobby.

## Isolated Windows checks

Leave Unity advancing in MainLobby after starting from Boot. These fixtures stage positions in saved OlympicMatchArena using an in-memory profile. They return to the lobby and compare the real profile and backup hashes.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 105 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Keeper
unity command script run --caller plugin --skill unity-pipeline --timeout 85 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Grip
unity command script run --caller plugin --skill unity-pipeline --timeout 90 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Field
unity command script run --caller plugin --skill unity-pipeline --timeout 75 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Studio
unity command script run --caller plugin --skill unity-pipeline --timeout 100 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Rules
unity command script run --caller plugin --skill unity-pipeline --timeout 75 --file Tools/Verification/DefensiveAthleteVerification.cs --entry DefensiveAthleteVerification.Substitution
```

Review the contact sheets left to right across the first row, then across the second row. The front and side changes are intentional. Select the 33A.5D evidence directory to compare the baseline hand images with `Keeper-Blue-Grip-to-Outlet.jpg`, `Keeper-White-Grip-to-Outlet.jpg` and the signed skin CSV. [Evidence directory](Evidence/Milestone33A5D/) · [Final report](MILESTONE_33A5D_FINAL_REPORT.md)
