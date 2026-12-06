# Progressive fake and stamina

Hold the same FAKE control on the HUD or use **J**. A short tap retains the existing controlled lateral pump. Holding increases cadence and reach, adds shoulder and torso participation, and gives the free arm and legs more sculling work. Pass or shoot at any point using the same commands. The solved hand carries the same ball until the authorized launch.

## Tuning

| Parameter | Initial setting |
| --- | ---: |
| Controlled cycle | 0.60 s |
| Intensity build at full stamina | 3.05 s after initial lift |
| Local effort at maximum intensity | 1.85 s to exhaust a fresh budget |
| Intensity reduction | 0.57 s from full |
| Controlled recovery | 1.05 s for a full local budget |
| Released-input recovery | 2.20 s for a full local budget |
| Maximum cadence and arm target span | 1.58× and 1.30× |
| Additional cost at zero and full intensity | 0.014 and 0.144 stamina units/s |
| General stamina envelope | Maximum aggression at 0.58 or above, only controlled effort at 0.10 or below |

Local fatigue accumulates with the cube of intensity, so a sustained near-maximum effort reaches the threshold earlier than the full fresh-budget figure. It forces a controlled recovery while the player can continue to hold FAKE. Rebuild becomes available once effort drops and the local budget recovers. General stamina remains a separate, single resource. Tapping or switching possession does not clear the local budget. Inactive effort decays over live time, and a new match resets it.

SwimmerStamina advances both systems on the existing physics step. While actively faking, its normal rest recovery gives way to the fake cost. Stable swimming and sprinting use the existing rates. Pauses, possession loss, selection changes and match interruptions still cancel the active action. Faking adds no protection or takeover authority. AI uses its current command eligibility, and the lower-level effort state is independent of keyboard and touch inputs.

The existing stamina display and visible motion communicate the effort. The four-button HUD has no added meter. The inspector on SwimmerCombatActions provides tuning. Studio Fake uses the same local effort equations with an elapsed rehearsal clock and an isolated stamina value. Normal Quick Match provides the physical possession and gameplay tests.

Goal replay retains the evaluated body, arm and finger transforms and the physical ball position in its existing render snapshots. Playback uses those recorded transforms.
