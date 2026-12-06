# Milestone 33A.5C.2 developer review

Start normal Editor Play from **Boot**, then choose **Team > Athlete Studio**. Select **Hands**, **¼×**, and drag around the wrist to see both sides of the ball. The preview uses the production mesh and hand solve on a dry stage with scripted ball motion.

| Preview | Check |
| --- | --- |
| Possession | Orbit past the thumb and little finger. Look for a seated palm and individual curved pads. |
| Receive | Use **Replay**. Watch the open reach, ball arrival, backward yield, preparation, forward delivery and finger release. The same motion is visible from **Upper**. |
| Pass and Shoot | Pause around release, orbit the forearm and compare the compact pass with the raised shot preparation. |
| Goalkeeper | Watch the original save lead-in, then the low control and distribution preview. Orbit the water grip and look under the ball. |
| Fake | Watch lateral movement, especially the turn between strokes. The ball should continue to follow the hand. |
| Standing, Swimming and Sprint | Use **Full** to check the familiar stance and stroke. The existing kit controls remain available for inspection. |

Close Studio using **Escape**. Choose **Play > Quick Match > Skip Intro**.

1. Approach a wet ball near the edge of pickup reach. Watch the hand approach before the ball lifts. Sprint with **Left Shift** or **SPRINT**, then stop and watch the gather. Turn with the held ball.
2. Pass to a nearby teammate with **B** or **PASS**. Press again just after control switches. Repeat at longer distance and try a different outlet. Use **Space** for a catch-to-shot and **J** or **FAKE** after a catch.
3. At an ordinary foul, check the awarded taker's hand as the referee calls the restart. Turn, raise the arm and pass the ball. For a goal throw, send a shot beyond the posts. For a corner, watch a goalkeeper deflection out over the end. Inspect the first held frame and the take from the mark.
4. When the human keeper collects a loose ball, keep it near the water, then turn and distribute. Compare the grip with a field player's low pickup. Watch an opposing keeper block or deflect a shot.
5. Try **F** or **STEAL** against an exposed carrier and **Q+B** for the existing centre wet entry. Review goal replay if a goal occurs. Use the pause menu to return to MainLobby.

The evidence folder contains matched keeper, foul and wet comparisons, advancing relay sheets and a frame-by-frame skin trace. The short and long production fixtures stage two teammates inside the normal arena and route through the real pass, catch and release APIs. They start from Boot and use an isolated in-memory profile.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 105 --file Tools/Verification/ContextualGripVerification.cs --entry ContextualGripVerification.After
```

Run the fixture from a playing MainLobby with the production athlete. If you reproduce a defect, record the rule phase or move, camera angle and whether it occurs at approach, first contact, settle or release. [Final report](MILESTONE_33A5C2_FINAL_REPORT.md)
