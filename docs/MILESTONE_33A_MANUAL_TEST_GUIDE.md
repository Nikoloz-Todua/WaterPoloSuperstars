# Milestone 33A manual test guide

Start in saved Edit Mode on Unity 6000.6.7f1. These entries are under **Tools > Water Polo > Test Lab > Next-Generation Athletes**. Use **Build Pilot Assets** after regenerating the Blender exports. Stop Play before opening a different fixture. Each player fixture uses the existing production scene at runtime and equips one slot in memory.

| Menu item | What to exercise |
| --- | --- |
| **Old vs New Athlete Comparison** | The pilot is White on the left. The current original preview rig is Blue on the right. **1** resets the front comparison, **2** shows pilot rear, **3** pilot side, **4** face, **5** hands and **6** swimwear. **Left/Right** selects the previous/next production clip and **Space** toggles playback. |
| **Pilot Equipment and Cap Customization** | **H** toggles the cap and number carrier together. **T** swaps the pilot's Blue and White kits. Check forehead, crown, ears, strap, cap number, full back coverage, waist, leg openings and side pattern. |
| **Pilot Walking and Bench Animations** | It starts with the existing deck walk. Advance through sit-down, seated idle, rise, and cheer. Read clip identities and order below. Observe shoulder shape, hip folds, finger motion and ground height. This review contains no physical bench. |
| **Pilot Pool Entry and Exit** | It starts with the production jump clip. **Right** selects pool exit, then the vertical thrust clip. Compare forearm, hip, knee, cap and hand profiles. The comparison plays on a dry review stage. |
| **Pilot Swimming and Eggbeater** | Release input to tread. Use **WASD/arrows** to change direction and hold **Shift** for sprint. Use **F8** to cycle inspection and broadcast. Inspect wrist, elbow, waist, knee and ankle at water level and underwater. |
| **Pilot Ball Grip and Throwing** | Let the gather finish, aim across several headings, hold **Space** and release once. Use **B** for a pass. The right palm should contact the rear side of the ball when loaded. Check finger coverage, elbow position and launch from the rendered ball center. **F8** returns to normal gameplay view after the inspection view. |
| **Pilot Fake and Steal** | **J** initiates one lateral fake. Hold to repeat. **T** cycles fake, exposed carrier, sprint dribble and shielded carrier. **F** attempts a physical steal when the opponent has the ball. Test recovery, first touch, and a follow-up shot or pass. |
| **Pilot Goalkeeper Catch** | The White keeper starts equipped with the pilot. Watch the staged low dry delivery at the goal, physical catch and keeper possession. Inspect cap, wrist and ball at the near ear and side views. |
| **Pilot Center Backhand** | The pilot equips the human center in the existing contested backhand fixture. Take control and release an ordinary shot while facing away from goal. |
| **Pilot Exclusion Departure** | The defending center-back is the pilot. Use **G** to attempt the staged center hold and inspect the referee decision and physical departure. |
| **Pilot Production Ceremony** | Plays the original walkout, introductions and jump sequence with one pilot. Let it advance or use the existing ceremony controls. |
| **Pilot Production Gameplay** | Starts a profile-free short match with regular AI, one official ball and only the first Blue field slot equipped. Use normal movement, possession and defensive actions. The pilot is Blue #1 in the current arena cast. |

Clip order in the comparison is standing, walking, sit, seated, rise, cheer, pennant exchange, right high-five, left high-five, pool entry, pool exit, vertical thrust, eggbeater, ball tread, freestyle, sprint, pass, shoot, block and save. These are the existing imported clips. Live procedural layers are tested through the game fixtures.

After stopping Play, normal Editor Play again uses `Boot.unity`. The recovery menu is **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**. Developer review is pending. [Evidence folder](Evidence/Milestone33A/) · [Current limitations](MILESTONE_33A_DIAGNOSTIC_REPORT.md)
