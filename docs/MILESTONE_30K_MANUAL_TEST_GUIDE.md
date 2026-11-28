# Milestone 30K manual Test Lab guide

Start in Edit Mode with the saved OlympicMatchArena. Open **Tools > Water Polo > Test Lab** and select the menu and entry shown below. Each case uses a short production-arena fixture with the hub bridge inactive. Stop Play after a few seconds of useful action, then open the next fixture.

| Menu | Entry | What to do |
| --- | --- | --- |
| Shooting and Passing | Professional Pump Fake | Tap J or FAKE. Watch load, forward drive, retained palm contact and return. |
| Shooting and Passing | Repeated Pump Fake | Hold J or FAKE for two cycles. Release and confirm that no shot follows. |
| Shooting and Passing | Fake Into Powerful Shot | Begin J or FAKE, then hold Space or SHOOT and release deliberately. |
| Shooting and Passing | Fake Into Pass | Start a fake and use B or PASS. Aim toward the staged outlet. |
| Shooting and Passing | Fake Against Goalkeeper | Press J. Observe keeper preparation and compare the response to repeated fakes. |
| Shooting and Passing | Lateral Lean Shot | Slide across the line of attack while aiming separately. Charge and release into the desired corridor. |
| Shooting and Passing | Quick Catch and Shoot | T launches the mate's dry pass. Tap Space as the receiver controls the ball. |
| Player Contact and Defense | Manual Steal | Wait one second for the acquisition protection, then press F or STEAL. |
| Player Contact and Defense | Protected Ball Steal Attempt | Wait one second, then try F from the shielded side. |
| Player Contact and Defense | Manual Shot Block | Hold K or BLOCK and use T to send the opponent's shot along the staged lane. Observe the ball and release to recover. |
| Player Contact and Defense | Mistimed Block | Use the same lane, but trigger T before raising the arm or after the arm comes down. |
| Player Contact and Defense | Contextual Foul Challenge | Press H or FOUL beside the carrier. Compare with a challenge after swimming away. |
| Player Contact and Defense | Center Forward and Center Defender | Observe the center marker. T shifts the ball carrier to the opposite flank. |
| Player Contact and Defense | Defensive Pass Interception | T launches an opposing dry pass through the available lane. |
| Player Contact and Defense | Defender Reaction to Pump Fake | Pump from the edge of the marked lane and watch the near defender recover. |
| Controls | Contextual Attack and Defense Controls | Check attack, T to switch team possession, and compare the four centers. Swipe up from SHOOT for a lob. Tap the joystick center to switch. |
| Controls | Possession Change During Held Input | Hold SHOOT or FAKE while T changes possession. Release. No shot, foul or block should follow from that pointer. |

The verification entry is `Tools/Verification/Milestone30KVerification.cs`, `Milestone30KVerification.Run`. Run it with `unity command script run` and a JSON case argument while the corresponding Test Lab is active. See the final report for cases exercised, including the injected short incoming segment in the block probe. For a close inspection use the staged Game view and Unity's Pause/Step.

When finished, stop Play and select **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**.

