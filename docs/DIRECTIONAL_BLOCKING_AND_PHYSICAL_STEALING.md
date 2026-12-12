# Directional blocking and physical stealing

In ordinary Quick Match, hold **K** or **BLOCK** to enter the existing timed block. A field player raises one arm and uses the other for surface sculling. The defender evaluates the threat against the rendered facing and its lateral axis. The initial side uses a small central dead zone. A larger threshold governs a change during the hold, and the old arm descends before the other becomes active. Height and eggbeater effort increase for a nearby, high incoming ball. Ordinary sustained blocks retain the existing effort and recovery timings. The existing AI nomination, mark, movement restriction and fake reaction determine when the same pose is used by teammates or opponents.

The ball’s fixed step uses a sweep against the committed palm and distal forearm. The actual phase, opposing touch, field exit, goal crossing and closing velocity still gate the result. The field arm can deflect a shot or pass with an appropriate contact. It does not claim a shot or overwrite a successful receive. The Rigidbody and the existing body colliders handle ordinary physical contact.

Use **F** or **STEAL** for a brief reach. The arm is chosen from the actual ball side and relative shoulder reach and stays selected through the action. The shoulder and elbow advance the calibrated hand toward the near hemisphere of the ball. The palm follows the actual moving ball where the reach allows. Carrier shielding, range, angle, acquisition protection and goalkeeper station protection remain in BallController. Contact can transfer a held ball or send an exposed dribble back into play. An accessible floating ball is collected through the normal pickup path. A committed reach can deflect an opposing pass through the same field deflection path. Existing automatic pickup and swept receiving also remain active and can win those situations first.

The existing contextual mobile PASS/STEAL slot offers STEAL when a loose ball is near enough for an attempt, including after the defending team last had possession.

**FOUL** and **G** retain the existing physical challenge and intentional hold commands. MatchRules decides ordinary, exclusion and penalty outcomes and applies advantage. A failed steal alone is not submitted as a foul. World Aquatics Part Six §§10.1.4 and 11.1.1.4 distinguish impeding a dribbling or non-holding opponent from ball-only contact and address behind-the-shooter interference. Articles 10.1.2 and 11.1.2 cover two-handed blocking. [November rulebook](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf)

Athlete Studio shows both directions using the shared arm solve. Its staged ball follows the selected movement for inspection. See the [manual review guide](MILESTONE_33A5D_MANUAL_TEST_GUIDE.md) for the corresponding live situations.

## Assigned pressure and real contact

The nominated AI presser closes on the actual ball and reads a physical reach when timing, facing, height and stamina permit. The same action can miss, play the ball, or submit actual arm or actively driven body contact to MatchRules. See [defensive behavior](INTELLIGENT_DEFENSIVE_AGGRESSION.md) and [contact rules](NATURAL_FOUL_AND_ADVANTAGE_EVALUATION.md).
