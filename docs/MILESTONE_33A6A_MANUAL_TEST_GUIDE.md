# Milestone 33A.6A manual visual review

1. Run the project in Unity 6000.6.7f1. If Play starts the arena directly, choose **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** in Edit Mode.
2. Enter Play Mode and choose **Play > Quick Match**. Start the opening sprint or use **Skip Intro**. Once the match is live, inspect the water behind both teams and at the near and far goals. Switch between broadcast and your preferred closer match view. The painted tiles and rope colors should still provide landmarks.
3. Follow a sprint into open water and watch the reflections stretch across the surface. Compare the cap, shoulders and ball to the feet and pool floor. Pause while a swimmer is half-submerged. Inspect whether the floating ball stays distinct and the submerged body still reads through the tint and distortion.
4. Play a pass and a charged shot. Check ball visibility at pickup, during flight, on the surface and at the goal. Watch a keeper response and a restart before leaving the match.
5. Open **Team > Athlete Studio > Practice Pool**. The dry Studio has no water. In Practice Pool, select Ball Handling, use **Inspect** to orbit, and compare the waterline at low and high camera angles. Use **Reset Ball** to place the ball at the surface. Exit to Studio.
6. See the matched Unity [comparison index](Evidence/Milestone33A6A/README.md). The previous finish is on the left in every image. The pitch, pose and gameplay state are held in each pair. Developer visual approval is pending.

With Boot playing, the reproducible Windows comparison command is:

```powershell
unity command script run --file Tools/Verification/CompetitionWaterVerification.cs --entry CompetitionWaterVerification.After --caller plugin --skill unity-pipeline --timeout 75
```

The harness loads both normal routes, uses a memory-only Quick Match profile and applies the archived baseline properties temporarily for matched captures. Raw views are written beneath Temp/Wps33A6A. The evidence folder receives route and timing logs.
