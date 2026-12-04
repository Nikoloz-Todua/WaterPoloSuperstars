# Milestone 33A.4 manual test guide

## Athlete Studio

Start normal Play with **Boot.unity** configured and choose **Team > Athlete Studio**. The athlete name is WPS Athlete 002. To refresh the saved binding in Edit Mode, use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**.

| What to check | Controls and views |
| --- | --- |
| Approved anatomy and kit | **Standing**, **Full**, **Reset**. Orbit from front to rear. Toggle **Cap On/Off**, then **Reset Kit**. |
| Hip and knee deformation | Choose **Sitting > Legs** and rotate to the rear and side. Compare with **Walking**, then **Jump > Replay**. Zoom around either knee. |
| Whole eggbeater cycle | Choose **Eggbeater > Legs**, rotate to the rear and let at least two cycles elapse. Switch to **Full** to see the existing hand action in context. Repeat at **½×** and pause on wide thigh separation. |
| Swim ankle and elbow | Choose **Swimming > Full**, inspect the side and rear, then **Legs** and drag upward for a high view. Choose **Upper** or **Hands**, zoom with the wheel and inspect the recovery at **1×**, **½×** and **¼×**. Use **Pause**, **Play** and **Replay**. Switch directly to **Sprint**. |
| Block and goalkeeper | Choose **Block > Legs > Replay**, then **Goalkeeper > Replay**. Inspect both feet during the press and return. |
| Deforming original suit | Change **Primary** to Red during Sitting. In Eggbeater set **Primary** to Blue and **Accent** to White, select **Side Stripe**, then orbit at **Suit** or **Legs** zoom. |
| Dry actions | **Shoot**, **Pass**, **Receive**, **Possession**, **Fake** and **Steal** show deterministic ball-pose previews. The local preview ball illustrates the action in dry space. Physical release, acquisition, gameplay reach and contact are covered by the match fixtures. |

Drag the viewport to orbit. Wheel or pinch zooms. **X** and **Escape** return to Team. Camera presets retain orbit, and **Reset** returns to the front at default zoom. A dry goalkeeping preview uses the legacy save upper-body take with the new aquatic leg pose. Live saves use the existing keeper solver.

## Isolated live match

From saved Edit Mode choose **Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Ball Grip and Throwing**. Wait for the fixture to settle, then mount the same prefab as the Studio using the verification entry below. The fixture opens the arena in Play Mode with the hub bridge inactive.

```powershell
unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/AthleteStudioGameplayVerification.cs --entry AthleteStudioGameplayVerification.MountSelected
```

Use **WASD** or arrows for camera-relative movement, hold **Left Shift** for sprint, release to decelerate and gather, **B** to pass, hold and release **Space** to charge and shoot, **J** to fake, **F** to steal and **K** to block. Use **C** to change the active eligible player where the fixture permits. For steal, use **Tools > Water Polo > Test Lab > Fake and Steal > Practice Fake and Steal**. For an incoming high shot, use **Tools > Water Polo > Test Lab > Goalkeeper and Penalties > Keeper Save High**, and run the same command with `AthleteStudioGameplayVerification.MountOpposingKeeper` promptly after Play starts.

Use the separate PowerShell entries `MovementBefore`, `MovementAfter`, `GripAndMovement`, `FakeAndSteal` and `Keeper` on fresh fixtures. Each regression entry mounts the relevant athlete itself. Stop Play after each case. **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** restores the normal route. [Evidence and test coverage](MILESTONE_33A4_FINAL_REPORT.md)
