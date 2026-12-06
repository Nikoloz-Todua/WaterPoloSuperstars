# Milestone 33A.5C.3 developer review

Start normal Unity Play from **Boot**. Open **Team > Athlete Studio**.

1. Choose **Goalkeeper > Hands**. Use **¼×**, orbit and watch the palm over the low ball. Continue through the raised pass and release. The dry preview begins with the existing save motion.
2. Choose **Shoot > Upper**. The preview plays compact, medium, full-charge and hip-load actions in order. At 1× the starts are approximately 0, 1.48, 2.96 and 4.44 seconds. **Full** shows the leg press. **Hands** shows the ball staying against the palm during loading.
3. Choose **Fake > Upper** at 1×. Watch for the controlled stroke, faster lateral sweeps, the reduction after the first effort peak, and renewed movement during the same hold. Replay and the speed controls remain available. The preview uses timed dry choreography and a local rehearsal stamina value.

Close Studio and select **Play > Quick Match > Skip Intro**.

1. With ordinary settled possession, tap **Space**, then try a medium charge and a full charge. Compare the rearward arm, throwing-side shoulder, elevation and release. Hold **Left Alt** while aiming in place if needed.
2. Begin a normal charge immediately after collecting a wet ball or while ending a dribble. Hold past about 40% charge. The low shot puts the ball beside the hip, then drives up and into the throwing load. Allow the ball to settle before charging again to compare the standard shot.
3. When your keeper controls the ball near the surface, look for fingers across the top. Turn toward a teammate and press **B** or **PASS**. Watch the grip rotate into the raised distribution. The opposite keeper uses the same rig.
4. Hold **J** or the existing **FAKE** button for roughly eight seconds. Look for the first strong phase, reduction, controlled recovery and a new build without releasing. Try a short tap, several quick retaps and a hold at low stamina. Pass or shoot during the aggressive phase. While defending, use the existing **F** or **STEAL** action against an exposed carrier.
5. Test a catch-to-shot and a shot after sprint gather. At a scored goal, review the preceding load and release in replay. Return to MainLobby when finished.

For an isolated fixture, leave the Editor playing in MainLobby and run the appropriate entry. The fixture stages actions in the same saved arena and uses an in-memory profile.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 90 --file Tools/Verification/ShootingAndFakeVerification.cs --entry ShootingAndFakeVerification.Shooting
unity command script run --caller plugin --skill unity-pipeline --timeout 125 --file Tools/Verification/ShootingAndFakeVerification.cs --entry ShootingAndFakeVerification.Fake
unity command script run --caller plugin --skill unity-pipeline --timeout 90 --file Tools/Verification/ShootingAndFakeVerification.cs --entry ShootingAndFakeVerification.Replay
unity command script run --caller plugin --skill unity-pipeline --timeout 90 --file Tools/Verification/ShootingAndFakeVerification.cs --entry ShootingAndFakeVerification.Studio
```

The fixture reads the sampled production-hand vertex indices included with the evidence. Each entry can be run independently.

[Rendered evidence and scope limits](MILESTONE_33A5C3_FINAL_REPORT.md)
