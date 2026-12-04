# Milestone 33A.4B manual review

## Athlete Studio

Start Unity Play from **Boot > Team > Athlete Studio**. Select **WPS ATHLETE 002**. The active prefab is **Studio Athlete 33A4B**. If rebinding assets in saved Edit Mode, run **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**.

- **Standing > Full > Reset** gives the neutral front view. Drag around the athlete and switch **Cap On/Off** to inspect both hair and cap. Try the garment swatches, **Side Stripe**, and **Reset Kit**.
- **Sitting > Legs** shows the side crease and rear gluteal transition. Drag around to the rear three-quarter view. Use the wheel or pinch to zoom, then compare **Walking**, **Eggbeater**, and **Possession**.
- **Swimming > Upper > Reset** gives the front view after choosing the Upper preset again. Drag to either side and behind the athlete. Inspect reach, catch, pull, exit and recovery at **1×**, **½×**, and **¼×**. Use **Pause** and **Replay** on difficult phases. **Hands** follows the right wrist. **Legs** shows ankle orientation and the flutter kicks. Repeat on **Sprint**.
- **Block**, **Goalkeeper** and **Jump** each play once. Use **Replay > Full** for the whole motion and **Legs** for the tuck, press and return. **Jump** is the boost performed while already in the water.
- **Shoot**, **Pass**, **Receive**, **Possession**, **Fake** and **Steal** are dry pose and display-ball previews. Use the arena fixtures for physical possession, release, reach and contact. **X** or **Escape** returns to Team.

## Isolated arena

From saved Edit Mode, choose **Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Ball Grip and Throwing**. Once Play starts, mount the same prefab used by Studio.

```powershell
unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/AthleteStudioGameplayVerification.cs --entry AthleteStudioGameplayVerification.MountSelected
```

Use **WASD** or arrows to swim and turn, **Left Shift** to sprint, and release movement to decelerate and gather. Use **B** to pass, hold and release **Space** to shoot, **J** to fake, **F** to steal and **K** to block while defending. **C** switches control between eligible athletes when permitted. For dedicated defense fixtures use **Tools > Water Polo > Test Lab > Fake and Steal > Practice Fake and Steal** or **Tools > Water Polo > Test Lab > Goalkeeper and Penalties > Keeper Save High**. Mount the selected swimmer for the former and run `AthleteStudioGameplayVerification.MountOpposingKeeper` immediately for the latter.

To reproduce the filmed in-water Jump, choose **Tools > Water Polo > Test Lab > Aquatic Transitions > Explosive Vertical Thrust** and run the same verifier command with `AthleteStudioGameplayVerification.Thrust`. It mounts the candidate on the featured disposable ceremony cast. Stop Play between cases and restore **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** when finished.
