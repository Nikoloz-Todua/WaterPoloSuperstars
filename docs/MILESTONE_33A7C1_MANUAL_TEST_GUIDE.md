# Milestone 33A.7C.1 manual review

## Full introduction

1. In the saved Editor press Play, then choose **Play > Quick Match** in the lobby. For a specific race assignment, choose **Team > Sprinter** before starting.
2. Watch the opening arena overview. Both reserve benches should be empty. Compare the lighter competition deck and selected blue treatments with the navy borders, water and coloured field markings.
3. At the rear tunnel shot and forward diagonal cut, watch shoes against deck features through several consecutive steps, especially through starts and turns. Check that staff stay clear of the travel lanes. A coach greeting is optional and gated by proximity and the match seed.
4. Observe the moving starter lineup and short opposition captain view. Look for individual pose and attention differences, brief claps, one-handed acknowledgment and small preparatory movements. Watch the captains separate their hands before the camera cuts to the pool.
5. Count seven per team approaching the water. Watch the stagger between takeoffs and the transition into swimming. From wide views and later in live play, confirm eight seated reserves per bench with one reserve keeper. The short ends behind the goals should show no reserve drills.
6. Follow the selected pass through release, travel and recovery and the late shot through the keeper angle. There should be only one competition ball at the opening race.
7. Leave the direction controls alone for the first race. On a second start hold **Left Shift** or **Sprint** and try **B** or **PASS** near the ball. Check the selected swimmer, start lanes, camera, clock and ordinary control restoration. Pause, resume, then inspect the next period's start.
8. After live play, return to the lobby and start again. Try **Skip Intro** during the overview, walkout, team lineup, captain greeting, entry and warm-up. For each skip, check both benches, all fourteen starter slots and the opening race. **Backspace** is the existing keyboard skip during the introduction.

Use **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** if the local Play setting was changed. The saved production scene remains **Assets/Scenes/OlympicMatchArena.unity**.

## Profile-isolated fixture

From the normal Boot lobby in Play Mode, run one fixture at a time.

```powershell
unity command script run --file Tools/Verification/CanonicalPrematchVerification.cs --entry CanonicalPrematchVerification.Full --timeout 90
unity command script run --file Tools/Verification/CanonicalPrematchVerification.cs --entry CanonicalPrematchVerification.Skips --timeout 150
```

The fixture invokes the production Quick Match button and restores the original lobby and profile references. It checks profile and backup hashes. Full records advancing frames under `Temp/CanonicalPrematchVerification`. Skips tests Backspace from the overview and checks the production SkipAll entry point in the other five phases. A physical pointer and phone touch are manual checks.
