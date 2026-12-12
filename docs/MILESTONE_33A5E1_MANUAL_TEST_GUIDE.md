# Milestone 33A.5E.1 manual test guide

1. In saved Edit Mode, choose **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** if a prior test changed the entry. Press Play, then choose **Play > Quick Match**.
2. Receive a pass with a perimeter player and let the assigned defender close. Turn your ball hand away, swim past the defender, or sprint into open water. Repeat with **J** fake held, then release a pass or shot. Look for one primary presser, the other defenders holding lanes, missed reaches recovering, and possession changes on visible ball contact.
3. Use a wet pass toward the center. Observe the center back denying the entry from the side or front before the catch. Repeat after halftime to check the reversed ends.
4. When an ordinary foul stops play, check the offender cap and restart view. Watch the offender clear the taker while the other athletes keep positioning. **C** changes eligible taker, **A/D**, **Left/Right**, **Numpad 4/6** or right mouse drag aim, and **Tab** cycles receivers. Press **B** for a quick pass. Repeat with **T** for a visible self-toss and **Y** for a water release. **Space** is subject to restart scoring eligibility.
5. For a penalty, use **C** to change an eligible taker before the whistle. Aim with **WASD**, arrows, **Numpad 4/6/8/2** or right mouse drag. Press **Space** after the signal. Observe keeper contact and follow the rebound if the ball stays live. Ordinary fouls should leave the offender's personal count unchanged.
6. Use **Team > Athlete Studio > Practice Pool** from the lobby. Check the defensive drill, swim, sprint, pass, shoot, block, steal, orbit, zoom, reset and exit. Use the existing touch equivalents when testing mobile controls.

## Production arena verification

Enter advancing Play Mode from Boot and wait for MainLobby. Use Unity Pipeline script run with file **Tools/Verification/DefensivePressureVerification.cs** and entry **DefensivePressureVerification.SustainedChallenges**. It opens normal Quick Match on an in-memory profile, stages five physical pickups and drives the selected athlete through the existing motor input API. Opponent actions and referee decisions occur in production play. It restores MainLobby and verifies the real profile and backup hashes.

The **After** and **AtThirty** entries request 60 and 30 FPS caps. The **LiveChallenges** entry captures sparse Game View frames and is unsuitable for profiling. Use the ordinary lobby flow for a user-driven match. The prior [restart manual guide](MILESTONE_33A5E_MANUAL_TEST_GUIDE.md) covers individual corner, halftime, penalty and simulated touch cases.
