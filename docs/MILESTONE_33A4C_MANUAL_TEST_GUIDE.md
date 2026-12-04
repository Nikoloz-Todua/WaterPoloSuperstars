# Milestone 33A.4C manual review

Start Play with **Boot** as the Editor entry. Choose **Team > Athlete Studio** and inspect **WPS ATHLETE 002**. The catalog uses `Studio Athlete 33A4C.prefab`. To rebuild the binding from saved Edit Mode, use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**.

| Examine | Controls |
| --- | --- |
| Approved stand and equipment | Set **Standing > Reset > Full**. Orbit front to rear, remove and replace the cap, and try **Primary**, **Accent**, **Side Stripe** and **Reset Kit**. |
| Head and front of shoulders | Choose **Swimming > Reset > Full**, then **Upper**. Compare against **Standing > Upper** from the same orientation. The Full camera draws closer near a head-on prone view. |
| Both shoulder recoveries | Play **Swimming** and **Sprint** through two cycles. Repeat at **½×** and **¼×**. Drag past side-on and downward to see the rear axilla. Use **Pause** at forward reach and **Replay** to return to the first phase. |
| Shoulder elevation | Use **Shoot**, **Goalkeeper** and **Block** with **Upper**. Inspect the front pec and rear shoulder near maximum elevation. **Shoot** and **Possession** are dry pose previews. |
| Hip and thigh | Choose **Sitting > Legs**. Orbit side-on and then to the rear. Inspect the front crease, the lower gluteal contour and the thigh through the garment edge. Compare with **Walking**, **Eggbeater**, **Possession**, **Pass**, **Shoot**, **Block**, **Goalkeeper** and **Jump**. |

Drag to orbit. Use the wheel or pinch to zoom. **X** or **Escape** returns to Team. The existing **Hands** and **Suit** presets remain available.

## Profile-free arena checks

Use **Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Ball Grip and Throwing** from Edit Mode, then mount the catalog candidate on the selected swimmer.

```powershell
unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/AthleteStudioGameplayVerification.cs --entry AthleteStudioGameplayVerification.MountSelected
```

Use **WASD** or arrows to swim, **Left Shift** to sprint, **B** to pass and hold and release **Space** to shoot. Use **J** to fake, **F** to steal and **K** to block when defending. For defense use **Tools > Water Polo > Test Lab > Fake and Steal > Practice Fake and Steal**. For the high deflection use **Tools > Water Polo > Test Lab > Goalkeeper and Penalties > Keeper Save High** and `AthleteStudioGameplayVerification.MountOpposingKeeper`. For the fitted in-water thrust sequence use **Tools > Water Polo > Test Lab > Aquatic Transitions > Explosive Vertical Thrust** and verifier case 5.

Run a fresh fixture for each automated case using entry `AthleteStudioGameplayVerification.Articulation` with `--args '[0]'` through `--args '[5]'`. Cases 0–1 cover locomotion and ball release, 2–3 cover fake/steal and block, and 4–5 cover keeper deflection and thrust. For normal startup restore **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**.
