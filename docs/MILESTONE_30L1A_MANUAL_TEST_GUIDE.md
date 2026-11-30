# Milestone 30L.1A manual review

Open the saved OlympicMatchArena in Unity 6000.6.7f1. Start the listed Test Lab entry in Edit Mode. The shortcut opens a direct arena session, skips to its starting play, and restores Boot when you stop. The real profile stays outside these fixtures.

## Repeat both actions in one session

Choose **Tools > Water Polo > Test Lab > Fake and Steal > Practice Fake and Steal**. The standard gameplay camera and contextual HUD stay active.

1. Blue starts holding the ball. Tap **J**, then click **FAKE** and release. Both should show one outward-and-inward motion. Hold either input for at least two repetitions, then release to see the arm settle. Watch for the same yellow ball remaining in the hand. Try **Space** or **B** while the arm is out.
2. Tap **T** once to reset into an exposed White hold. Wait about half a second after staging, then press **F** or click **STEAL**. The defender reaches with the nearer arm. If the hand catches the ball cleanly, Blue takes possession. A glancing contact can put it loose.
3. Tap **T** for a sprinting carrier. Press **F** or click **STEAL** as the leading ball approaches the defender. Swim into the loose ball to recover it. Use the dedicated moving fixture below to restart this case repeatedly.
4. Tap **T** again for a protected ball. Try a reach from behind, then use movement to approach the carrying side. A miss should leave the holder in control and the defender able to swim. The next **T** returns to Blue's fake setup.

Whenever a goal produces a human centre restart, use **B** or **PASS** first. The attack-layout buttons show their legal availability for the restart. Try FAKE when the scoreboard returns to LIVE and the selected athlete owns the ball.

## Focused shortcuts

All paths start at **Tools > Water Polo > Test Lab**.

| Menu | Use |
| --- | --- |
| **Shooting and Passing > Professional Pump Fake** | Stationary lateral fake from the established close camera. |
| **Shooting and Passing > Repeated Pump Fake** | Continuous J or held FAKE and release. |
| **Shooting and Passing > Fake Into Powerful Shot** / **Fake Into Pass** | Start the fake, then hold and release Space, or press B while the arm is out. |
| **Player Contact and Defense > Manual Steal** | Exposed stationary ball. Wait for the initial gather, then F or STEAL. |
| **Fake and Steal > Steal Against Sprint Dribble** | Lead carrier approaches under real sprint movement. Press T to repeat that exact drill. |
| **Player Contact and Defense > Protected Ball Steal Attempt** | Reach against body protection, then swim again to check recovery. |
| **Core Gameplay Integration > Play Short Match** | Normal match with both teams, physical opening sprint, standard AI and 32-live-second periods. Practice the two controls in ordinary play. |
| **Player Contact and Defense > Contextual Foul Challenge** | H checks the original body-contact adjudication. |
| **Exclusion Final Corrections > Departure, Crossing and Resurfacing** | G checks the existing center hold and exclusion. |
| **Center Play > Center Wet Entry Pass** | Q+B sends a low wet entry and lets the center swim to contest it. |

## Input verification

The Windows probes enqueue Keyboard and Mouse state through the Unity Input System. The on-screen checks go through the saved EventSystem, GraphicRaycaster and actual button handlers. Focused fixture staging sets the starting positions and possession, then the player commands and physical outcomes run normally. Start the applicable fixture before each command.

```powershell
unity command script run --file Tools/Verification/Milestone30L1AVerification.cs --entry Milestone30L1AVerification.Fake --timeout 42
unity command script run --file Tools/Verification/Milestone30L1AVerification.cs --entry Milestone30L1AVerification.Defense --timeout 42
unity command script run --file Tools/Verification/Milestone30L1AVerification.cs --entry Milestone30L1AVerification.Dribble --timeout 34
unity command script run --file Tools/Verification/Milestone30L1AVerification.cs --entry Milestone30L1AVerification.OpenPlay --timeout 42
unity command script run --file Tools/Verification/Milestone30L1AVerification.cs --entry Milestone30L1AVerification.NormalDefense --timeout 45
```

`FakeFromDribble` uses the combined practice fixture. `OrdinaryFoul` and `CenterExclusion` use their respective single-case menus. [Bindings and test results](MILESTONE_30L1A_FINAL_REPORT.md)
