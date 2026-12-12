# Current development tools

For restart inspection, start from **Boot > Play > Quick Match**. Use the profile-safe `ProfessionalRestartVerification` entries from MainLobby for staged production coverage. The normal Editor entry remains Boot. [Restart walkthrough](MILESTONE_33A5E_MANUAL_TEST_GUIDE.md)

For normal water, ball and defense inspection use **Boot > Team > Athlete Studio > Practice Pool**. No Tools menu is needed for this route. The Tools fixtures still serve staged match and replay verification. [Practice walkthrough](MILESTONE_33A6_MANUAL_TEST_GUIDE.md)


Open the project in Unity 6000.6.7f1. Press Play and choose **Play > Quick Match** in MainLobby. To inspect the same character in a dry stage, open **Team > Athlete Studio**.

| Tools > Water Polo | Commands |
| --- | --- |
| Play | Start from Boot, Play Production Arena, Open Main Lobby |
| Test Lab > Core Gameplay | Short Match |
| Test Lab > Ball Handling and Shooting | Possession and Shooting, Passing and Switching, Fake and Steal |
| Test Lab > Swimming and Aquatic Movement | Freestyle and Sprint, Eggbeater |
| Test Lab > Defense and Goalkeeping | Field Block, High Keeper Save, Center Play |
| Test Lab > Rules and Match Management | Exclusion and Re-entry, Power Play, Penalty |
| Test Lab > Presentation and Substitutions | Complete Prematch, Pool Entry and Warm-up, Reserve Benches, Physical Substitution, Goal Celebration and Replay |
| Verification | Validate Production Scenes and Athlete, Audit Production Field, Play Water Visual Test |
| Development | Rebuild Athlete 002 and Studio Binding, Refresh Frontend Wiring, Refresh Reserve Bench Wiring |
| Recovery | Use Boot as Editor Play Entry, Repair Boot and Lobby Wiring |

Test Lab launchers open the same saved OlympicMatchArena and configure a scenario in Play Mode. They run without hub progression. Use saved Edit Mode to start them. Stopping a scenario restores the Boot entry. Audit Production Field expects OlympicMatchArena open in Edit Mode.

In Unity Pipeline, run the appropriate verifier through `script run` so the Editor continues advancing during asynchronous checks. The ordinary Boot verifier uses an in-memory profile.

```powershell
unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/AthleteStudioVerification.cs --entry AthleteStudioVerification.Production
unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/AthleteStudioGameplayVerification.cs --entry AthleteStudioGameplayVerification.Production --args '[0]'
```

Gameplay verifier arguments 0 and 1 use Possession and Shooting. Arguments 2–5 use Fake and Steal, Field Block, High Keeper Save and Pool Entry and Warm-up. Start a fresh fixture before each case. The corresponding verification files include `ProductionStudioControls`, `ProductionWarmup`, `ProductionSubstitution`, `ProductionKeeperSubstitution`, `ProductionMandatoryReplacement`, `ProductionExclusion` and `ProductionReplay`.

Specialized arena scenarios remain callable through `Milestone30BPreview.Launch(Scenario)` or `LaunchPrematch`. Historical milestone reports retain the commands and evidence from their saved checkpoint. The earlier isolated character and PrototypePool scenes can be reviewed from their committed history.

[Manual review](MILESTONE_33A4D_MANUAL_TEST_GUIDE.md) · [Production athlete](PRODUCTION_ATHLETE_ARCHITECTURE.md)
