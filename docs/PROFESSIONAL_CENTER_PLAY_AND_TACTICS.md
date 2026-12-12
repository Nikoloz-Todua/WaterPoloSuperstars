# Professional center play and tactics

## Authority and positional control

`PrototypeRoster.FixedUpdate` refreshes the live team's plan and the defending team's two center pairs immediately before `SwimmerContactSolver.Step`. The existing BallController, keeper interception and match fixed orders remain −140, −120 and −100. Roster processing remains −80. The two pairs share their defender assignments with `PrototypeTeamTactics`. Each pair stores the players, actual relative axis, defensive target, posture, effort and advantage. Ineligible players are removed from the pairing. Tactics clear when live possession stops.

Centers use goal-local stations outside the restricted region. The center back aims behind or beside the attacker under normal coverage. Press may choose the front if keeper cover, ball angle and depth allow. While close, the defender steers through angular waypoints around the attacker. The original solver still handles body separation and basin limits. The motor reduces only movement intent toward the opponent, preserves tangential and outward travel, and applies a brief fatigue cost when pushing into opposition. Role, current endurance and authored acceleration contribute bounded capability. Continuous input still belongs to the selected athlete.

## Pose and finishing

The existing evaluated 66-bone pose uses a torso brace and two low, offset sculls when the shared contact weight rises. The free hands stay away from the opponent. Eggbeater and blend-tree locomotion still supply the underlying motion. Throw and catch layers keep their normal precedence.

A wet pass can use a center placement inside the existing pass cone. Both proposed receiving sides must remain reachable and clear of immediate defenders and keeper reach. After release the pass uses the usual physical ballistic and water paths. The center and its current marker can use the predicted approach; collection is the existing BallController authority. The selected athlete retains movement control.

A normal shot from close range can use the wider compact step-out after a physical wet reception, the rearward right-arm backhand from a back-to-goal setup, or the turning motion when the center is side-on and aims goalward. The backhand releases from the evaluated right palm while the swimmer remains rear-facing. A neutral rear-facing human command uses the nearby goal, while an explicit incompatible direction keeps the ordinary shot. Power, Skip, High, lob and existing ordinary releases keep their existing commands and physics.

## Tactical movement

Team support projects perimeter targets away from the immediate center workplaces. A short-clock, shorthanded or blocked setup can use normal circulation. When the ball and open water support it, a far-side driver reserves a gate and separate post. The primary center shifts to the other side. Once the driver reaches the post, the shared defensive marking pass reserves another defender, weights incumbent assignments, and keeps the other players in their existing Press or Zone shape. Losing possession or exceeding the opportunity window cancels the temporary role. A center with a poor shot can choose a kick-out using space and progression instead of forcing a finish.

## Contact adjudication

At the center, G issues an intentional off-ball engagement. On offense it can become an ordinary push-off. On defense it may cause exclusion when the opponent is not holding the ball. FOUL/H uses the existing reach. The referee receives a confirmed palm/body contact and checks the field, possession, orientation and shooting action. A qualifying rear interference checks actual head positions in the 6 m penalty corridor and waits for the ongoing shot. Existing scoring resolves or cancels the deferred decision. The two-metre check uses the post-aligned goal region and ball line, and leaves physical swimming untouched. See the diagnostic report for the rule edition and limitations.

The scoped change keeps the established right-hand collection and release. Left-hand possession, full movement-restriction classification, independent ratings, exhaustive replay, device performance and human visual approval remain open.


The existing center pairing stays in charge of fronting, shoulder routes and switching. A paired defender with a reachable center possession can use the same timed reach as on the perimeter while retaining the center assignment. [Defensive pressure and recovery](INTELLIGENT_DEFENSIVE_AGGRESSION.md)
