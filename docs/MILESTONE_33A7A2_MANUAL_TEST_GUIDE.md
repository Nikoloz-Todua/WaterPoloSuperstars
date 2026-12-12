# Milestone 33A.7A.2 manual test guide

## Start through Boot

1. In Unity 6000.6.7f1, choose **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** if the Editor starts the arena directly. Enter Play Mode.
2. In **Team > Athlete Studio**, inspect Walking, Swimming, Sprint and Eggbeater from side and rear three-quarter views. Replay the full cycle at half speed. Compare the timing of the shoulder recovery, neck counter-motion and forward gaze. Check alternating feet and compare the width of the legs in Sprint against Eggbeater.
3. Open **Practice Pool**. Start in Free Swim and alternate continuous swim, sprint and stop. Use **Inspect** to orbit. Select Ball Handling. Collect with **E** and turn using normal input. Hold the fake control through a full cycle and release into a pass or shot. Observe the elbow, fingers, and the physical 22 cm ball throughout pickup and release.
4. To reproduce overshoot, swim or sprint past the ball and then try **E** with it behind you. The ball should stay loose until you face it or reach it from a plausible side angle. Turn toward it and collect again. Test both sides. The right throwing hand can reach laterally on its side and needs open space in front of the torso to reach across.
5. Exit Practice Pool, return to the lobby, and select **Play > Quick Match**. Leave the intro running. Inspect the tunnel walkout, high-fives, both teams on the green deck, varied preparation and launches, the splash and the submerged crossing under the side rope. Watch warm-up pass and receive and confirm both formation sequences finish.
6. After the opening race, compare human, AI and goalkeeper possession in the normal broadcast. Turn with the ball, fake aggressively, and perform compact and charged releases. Sprint past a loose ball and recover it by turning. Observe AI doing the same during a live contest.
7. Exit back to the lobby and stop Play Mode. Developer visual review is still needed for residual hip, armpit and toe folds and the completeness of the swimming neck motion.

## Local verification commands

Run the read-only test suite outside Play Mode with unity command test run --mode editor. With Boot playing, run the ProductionMotionVerification.After entry in Tools/Verification/ProductionMotionVerification.cs. The fixture uses a memory profile, stages positions in the actual arena after the opening contest, and returns to the lobby. The ParityEntryAfter entry in Tools/Verification/AnatomicalReconstructionVerification.cs observes the complete normal prematch and logs the fourteen entry slots. Use script run for both asynchronous entries. The historical FBX can be sampled in Unity with the ParityTrial entry during Play Mode and is mounted only on the temporary Studio actor.
