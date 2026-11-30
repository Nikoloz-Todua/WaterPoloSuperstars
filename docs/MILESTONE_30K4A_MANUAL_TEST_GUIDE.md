# 30K.4A manual review

Use the saved `Assets/Scenes/OlympicMatchArena.unity` and open Game View. Stop Play Mode between Test Lab fixtures. A normal Play launch uses `Assets/Scenes/Boot.unity`. Review official progression with an isolated profile if exercising matched results or receipt flows.

## Reserve benches

Under **Tools > Water Polo > Test Lab > Reserve Athletes and Benches**:

- **Both Populated Team Benches** frames the human side first. Press **F8** for the opposing side. Count eight athletes, a red-capped reserve keeper and a coach per side. The ninth reserve chair stays available. Inspect the cap numbers, briefs and chair ownership.
- **Reserve Goalkeeper** and **Natural Seated Animation** show the near end of the row. Inspect the sole-to-platform contact, thigh and pelvis support, knee clearance and wrists. Use **F8** for the second bench.
- **Individual Bench Idle Variations** shows the full row. Watch the focused, relaxed, upright and posture-adjustment athletes over several seconds.
- **Reserve Standing Up** and **Reserve Sitting Down** play the same complete transition cycle with the first human-side athlete. Watch the forward shift before extension and the controlled return to the same seat. Review before the center of the Game View is covered by other match overlays.
- **Reserve Gameplay Isolation** starts the official Q1 sprint in the saved arena. Switch active field control and make a pass. Check the fourteen active registration entries and sixteen presentation-only bench actors. The reserves have no selectable identity, swimmer motor, ball interaction, AI or colliders.

To review a small configuration, set **Blue > Field** to 3 and **White > Field** to 2 on **Poolside reserve benches**, and set **White > Goalkeepers** to 0. Start a fixture and expect four Blue and two White reserves. Reset the Inspector values to seven field and one goalkeeper on each side after the review. **Tools > Water Polo > Set Up Professional Reserve Benches** preserves those counts while refreshing its scene links.

## Confirmed goals and coaches

The same Test Lab submenu has **Human Team Goal Reaction**, **Opponent Team Goal Reaction**, **Coach Goal Reaction**, **Conceding Team Reaction**, and **Complete Bench Reaction and Recovery**. They start Q1 and launch a short physical shot through the production scoring path. Let the goal animation play. The cutaway starts after the opening water celebration. Check opposing reactions, goal magnitude and attribution, recovery, replay and centre restart. **Enter** advances within the goal presentation and **Backspace** skips. Press **Escape** during an actual reaction, resume and watch its remaining motion. Stop once the normal centre restart and team control return.

## Formation

Under **Tools > Water Polo > Test Lab > Team Huddles and Formation**, choose **Human Starting-Seven Formation** or **Opponent Starting-Seven Formation**. Inspect all seven role cards, the keeper and captain accents, receding size, separate team direction and pool/stadium depth. Test a wide phone viewport and 4:3 landscape. **Skip Intro** must remove the world cards and initiate exactly one official Q1 sprint. The real catalog names and ratings appear when the roster has collection bindings. The isolated direct-arena fixture uses cap and role fallbacks.

**Complete Professional Prematch** runs the natural ceremony, warm-up and both formation views. Observe the populated benches from venue or coach shots. In the warm-up, practice shots and goals must leave the official scoreboard at zero. Stop after the opening pickup. For Restart and Exit, use the match pause confirmation flow. The lifecycle checks should leave one bench set and one ball after Restart, and clear the arena-owned presentation on official Exit.

Restore startup with **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry** if an unrelated preview has overridden it. [Rendered evidence](Evidence/Milestone30K4A/)
