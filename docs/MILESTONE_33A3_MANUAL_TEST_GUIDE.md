# Milestone 33A.3 manual test guide

In saved Edit Mode, open **Tools > Water Polo > Test Lab > Next-Generation Athletes > Anatomical Pilot > Open Rig Review**. The scene is an isolated anatomy stage. Inspect the direct A-pose candidate from the front, side and rear. **Build Isolated Rig Candidate** in the same submenu reimports the experimental FBX and refreshes the prefab after an art change.

For the scripted comparison, run these from the project root with the review scene open. The temporary entry override is needed because normal Editor Play goes through Boot.

```powershell
unity command script eval --caller plugin --skill unity-pipeline 'UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; return true;'
unity command editor set_auto_tick --caller plugin --skill unity-pipeline
unity command editor.playmode start --caller plugin --skill unity-pipeline
unity command script run --caller plugin --skill unity-pipeline --timeout 60 --file Tools/Verification/AnatomicalPilotVerification.cs --entry AnatomicalPilotVerification.Compare
unity command editor.playmode stop --caller plugin --skill unity-pipeline
unity command editor set_auto_tick --caller plugin --skill unity-pipeline -- --enable false
```

Use **Tools > Water Polo > Use Boot as Editor Play Entry** after the review. The fixture runs without an official session or a lobby transaction.

Look at **Source-Previous-Candidate-Shoulders.png** row by row. It shows the source A-pose, 33A.2 relaxed stand and candidate relaxed stand. Every row uses matching front, side and rear views. In the cycle sheets, the upper two rows are 33A.2 and the lower two rows are 33A.3. Read six phases per row from left to right. The opposite freestyle sheet exposes the other shoulder. The overhead and lateral sheet is a controlled joint pose. The keeper and wrist sheet couples three raised views with close-ups of the right wrist under the neutral-digit probe. Check `unity-finger-motion.csv` for the corresponding raw distortion.

There is no Athlete Customization MainLobby route in this checkpoint. The historical 33A.2 cap and kit demos remain under **Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Animation Refinement**. Those demos show the earlier rig.
