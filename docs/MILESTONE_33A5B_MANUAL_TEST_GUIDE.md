# Milestone 33A.5B manual visual sign-off

## Athlete Studio

1. Start Unity Play Mode with **Boot** as Play entry. If needed, choose **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** first. In MainLobby open **Team > Athlete Studio > WPS Athlete 002**.
2. Choose **Possession > Hands**, zoom in with the wheel or pinch and orbit through front, side, rear and oblique views. Look at the palm behind and below the ball, the opposing thumb and the individual fingertip pads. A tight highlight or small gap at one fingertip can occur. Check for a visible palm gap, an exaggerated wrist bend, severe finger penetration or a stretched finger silhouette.
3. Choose **Receive > Upper**, select **¼×** and replay. Watch the open approach, contact, elbow give and transition to one-hand possession. Repeat **Pass** and **Shoot** with **Hands** for the final contact and **Upper** for the torso drive, elbow and follow-through.
4. Try **Fake** at **½×** and look at the retained one-hand support while the arm moves out and back. Use **Standing**, **Swimming** and **Sprint** to spot-check the approved full-body appearance and stroke. The actual mesh and grip solver are shared. Studio's incoming and outgoing ball flights are scripted visual previews.

## Ordinary Quick Match

1. Close Studio and choose **Play > Quick Match > Skip Intro**. Wait for live play. Approach a loose ball with WASD or the joystick to pick it up. Observe it at rest while treading and turn with possession. Swim forward, hold **Left Shift** or **SPRINT**, then stop and watch the leading ball return to the hand.
2. Face a teammate nearby and press **B** or **PASS**. Try a teammate farther down the pool. After the handoff, watch the open hand at the actual catch. Move the receiver away during another pass or contest its lane to check that a bad catch is still possible.
3. Tap **Space** for a quick shot. Repeat with an intermediate hold and a full hold. Aim with the existing controls, including **Left Alt + WASD** to aim in place, and change direction before release. Check early wrist/ball contact, one release and continuous follow-through. Try a shot just after receiving or slowing out of sprint, and one while a defender approaches.
4. With possession, use **J** or **FAKE**, then shoot. On defense, use **F** or **STEAL** on an exposed ball. At center, use **Q+B** for a wet entry and try the back-facing shot. Check the keeper on a threatening attempt and watch a goal replay through its recorded ball path.
5. Return to MainLobby through the match menu. Report the move, view, hand and exact phase of any remaining gap, penetration, unnatural bend, snap or release mismatch.

## Repeat the focused Windows probes

These commands expect Boot in Play Mode with MainLobby visible. Each live entry uses an in-memory match profile and returns to MainLobby. The Studio entries write phase samples and image strips. The live entries stage particular positions inside the production arena so short cases can be repeated without a full match.

```powershell
unity command script run --caller plugin --skill unity-pipeline --timeout 55 --file Tools/Verification/ProfessionalBallHandlingVerification.cs --entry ProfessionalBallHandlingVerification.StudioAfter
unity command script run --caller plugin --skill unity-pipeline --timeout 65 --file Tools/Verification/ProfessionalBallHandlingVerification.cs --entry ProfessionalBallHandlingVerification.LiveAfter
unity command script run --caller plugin --skill unity-pipeline --timeout 100 --file Tools/Verification/ProfessionalBallHandlingVerification.cs --entry ProfessionalBallHandlingVerification.LiveActions
unity command script run --caller plugin --skill unity-pipeline --timeout 70 --file Tools/Verification/ProfessionalBallHandlingVerification.cs --entry ProfessionalBallHandlingVerification.LiveReplay
```

[Results and limits](MILESTONE_33A5B_FINAL_REPORT.md) · [Matched evidence](Evidence/Milestone33A5B/)
