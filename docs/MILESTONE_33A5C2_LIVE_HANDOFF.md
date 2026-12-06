# Milestone 33A.5C.2 live handoff

Started from `68043de27c8138db120eb678737d0db92bc5200d` on `main` with a clean working tree. Unity is pinned to `6000.6.7f1`. Work covers contextual hand contact, fouls, goalkeeper water control, and continuous receiving into existing throws. Developer visual review remains pending.

The analysis starts with the evaluated WPS Athlete 002 mesh and the production arena. BallController retains gameplay authority. Preserve the 220 mm, 450 g ball, the approved athlete and fake, existing rules, Boot entry, and the real profile and backup. Git inspection is read-only.

## Investigation

- `RiggedSwimmerVisual.Awake` explicitly gives live goalkeepers a null hand fit. Their hold uses the knuckle estimate, generic four-digit pose and no opposing thumb. The keeper save and swept interception paths are separate.
- `BallController.UsesEvaluatedGrip` covers play and ordinary free throws. Goal and corner throws, penalties and centre restarts can carry on the legacy anchor while the animator presents a different hand. Ordinary foul reassignment also resets all gather state and relocates the taker at the restart mark.
- The wet blend can move the ball before the reach closes. The old dry blend stores the catch in athlete-local space, finishes within the command gather, and ends at ordinary carry before a queued return develops its own load.
- The current source and Unity bind export were compared using Blender 5.2 in background mode. Athlete 002's right knuckle span is 74.7 mm and the wrist-to-knuckle landmark is 102.4 mm. The prior calibrated joint targets place all five distal regions within 1 mm at their closest sampled points in the offline pose. The old generic keeper path does not use that fit. Live pose and scale comparisons are required.

## Candidate and verification

- Unity baked the old keeper palm 15.89 mm inside the ball with the index through little finger 17–44 mm clear of it. The calibrated water hold has 0.93 mm palm clearance and at most 1.16 mm sampled penetration. Wrist, finger and parent scales stayed effectively one. The controlled layer test independently applies wrist, arm and finger rotations to an authored frame with the ball and camera fixed.
- Ordinary free throw, goal throw and corner throw reached the fitted hand and passed legally. The keeper distributed through the authoritative pass path. Sprint-leading and gather completed. The saved arena retains fourteen starters, sixteen reserves and its existing GUID.
- The 3.4 m and 8.5 m two-player relay fixtures delivered, absorbed and returned the physical ball. Further production runs completed right and left angles, a real miss, and a defender's contested interception. The original action fixture exercised TacticalAI, charge, fake, steal, centre wet entry and backhand. The replay fixture used a staged keeper contact and advanced the recorded render-only ball.
- A separate early follow-through clearance uses the fitted joint sample points. The dry Studio preview and actual Quick Match Game views were captured. The production fixtures used memory profiles and checked the real file and backup. Exact evidence and follow-up limits are in the final report.

## Deferred work

Progressive faking begins with the approved controlled fake, builds speed, lateral span and upper-body involvement while held, spends additional stamina, falls rapidly when unsustainable, and builds again after recovery while held. It must preserve immediate throws and secure possession. An indicator and exact timings remain design choices.

33A.5C.3 owns deeper rearward shot load, coordinated torso, shoulder and elbow motion, aquatic elevation, acceleration, wrist release and follow-through. Study a separate ball-side hip lean into water-surface control and coordinated elevation while respecting underwater ball rules and physically plausible propulsion. Preserve the current shot power.
