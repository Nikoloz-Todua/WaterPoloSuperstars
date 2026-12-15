# Milestone 33A.7C.1.1 manual review

1. Press Play with Boot as the normal Editor entry. In the lobby choose **Play > Quick Match**. Keep the introduction running.
2. Watch the high and low arena views, then switch attention to both walkout compositions. The benches are empty in the first overview, and reserves are seated later. Look at hips, arm and shoulder counter-motion, and the feet during the turn out of each entrance.
3. During the moving lineup, look for several different actions in the same shot. At the flag exchange, watch both captains release, turn, walk forward to their own rows, and settle. The moving wide team applause shot follows. Watch the clapping hands separate, make repeated contact and lower.
4. Confirm that only the fourteen starters enter or practise. The existing pass, catch and shot highlights lead into two world-space tactical formation presentations. Look for seven player cards on each side, including the keeper and the captain, formation-specific positions, actual names and ratings, and cap numbers. Check that the cards rise and fade before the opening.
5. Watch the automatic sprint and ordinary camera return. Test **Left Shift** and contextual **B** or **PASS** on another start. Try **Backspace** or **Skip Intro** from the applause or either formation. The cards should disappear and the race should start with eight reserves per bench.
6. Return to the lobby and enter another Quick Match. Different seeded actions are expected. Use **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** if the local Play setting has changed.

The production fixture is `Tools/Verification/CorrectedPrematchVerification.cs`. Its `Full` and `Skips` entry points run from the Boot lobby, bind an isolated profile, drive the normal Quick Match button and restore the original service.
