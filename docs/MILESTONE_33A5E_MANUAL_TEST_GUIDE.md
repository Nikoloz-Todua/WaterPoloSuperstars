# Milestone 33A.5E manual test guide

## Open the production match

1. Enter Play Mode from Boot, then select **Play > Quick Match**.
2. Skip the introduction if desired and finish the opening swim-up. Use the existing **Pause > Exit** flow to abandon the match when done. An abandoned Quick Match does not award a result.
3. For repeatable and profile-safe Windows scenarios, start from Boot and run a fixture while MainLobby is open. The fixture launches the standard Quick Match button and returns to the lobby using an isolated in-memory profile.

```powershell
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.Ordinary
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.QuickPass
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.SoloScoring
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.Landscape
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.Penalty
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.Retake
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.PenaltyRecovery
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.PenaltySave
unity command script run --file Tools/Verification/ProfessionalRestartVerification.cs --entry ProfessionalRestartVerification.Edges
```

## Ordinary and corner

- After an awarded foul, watch the two stopped clocks and several seconds of real attacker, defender and center movement. A defender close to the taker should retreat. A prompt arms-down retreat permits you to restart immediately.
- Press **C** or tap **CHANGE TAKER**. A free throw cycles eligible nearby or equally ready athletes. A corner permits another eligible athlete that can get to the mark promptly. Check the cap in the banner, the selection ring and the camera focus.
- Aim horizontally with **A/D**, **Left/Right**, **numpad 4/6**, or hold the right mouse button and drag. On touch, use the joystick or drag from **PASS**. **Tab** cycles available moving teammates. The cap marker follows the intended receiver.
- Press **B** or tap **PASS** as soon as the ball is ready. Try the same action after aiming deliberately. Watch for a normal physical delivery and return to the broadcast view.
- Press **T** or tap **SELF TOSS**. For the second method, press **Y** or tap **RELEASE TO WATER**. Observe the physical flight or splash, live clocks and recovery contest. Fake after regaining possession with **J** or **FAKE**.
- Try **Space** while the free throw or corner is still waiting. The HUD should say to put the ball in play. After recovery from an inside-six free throw, move behind the six-metre line with the ball or involve a teammate before shooting. Verify both corner sides and repeat after halftime.

## Penalty

1. Use **C** or **CHANGE TAKER** before the whistle. Watch the selected athlete swim to the mark and other swimmers clear the restricted area.
2. Aim with **WASD**, the **arrows**, **numpad 4/6/8/2**, right-mouse drag, or the touch joystick. Watch the gold goal marker move.
3. Try shooting before the signal, then press **Space** or tap **SHOOT** after it. The prompt, whistle and single physical throw should follow the normal referee and hand-ball path.
4. Review goals, saves, misses, the return to broadcast on a live recovery, and the existing replay on scoring. The `Retake` fixture stages a late field-player encroachment with an off-target shot.

## Regression and inspection

- In live play, try normal, high and skip shots, a fake into a shot, dry and wet passing, field blocking, a physical steal and goalkeeper distribution.
- Play to halftime, continue, then check the opposite attacking end. Repeat the corner and penalty direction checks.
- Return to MainLobby, then open **Team > Athlete Studio > Practice Pool**. Swim, pick up the ball, pass or shoot and return to Athlete Studio.
- Stop Play Mode in the Editor. **Tools > Water Polo > Use Boot as Editor Play Entry** restores the normal entry if it was changed for another test. The restart system uses the saved production arena and existing tool menus.

Landscape touch tests use simulated Input System contacts. Final feel, phone safe areas, hardware performance and visual acceptance require device and developer review.
