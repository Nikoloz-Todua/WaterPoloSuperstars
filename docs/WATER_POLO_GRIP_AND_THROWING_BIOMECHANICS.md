# Water polo grip and throwing biomechanics

## Coaching references

- The USA Water Polo Splashball outlines describe an underneath pickup, a catching hand that yields toward a stable throwing position, and a loaded elbow near or behind the shoulder with the off hand sculling. They also show how the short wrist and push passes differ from an overarm shot. The older Skill Cards URL returned 404. [USA Water Polo Splashball skill outlines](https://s3.us-east-2.amazonaws.com/sidearm.nextgen.sites.usawaterpolo.org/documents/2025/10/28/Skill_Outlines_Splashball.pdf#page=6) · [Splashball handbook](https://s3.us-east-2.amazonaws.com/sidearm.nextgen.sites.usawaterpolo.org/documents/2019/12/27/Final_Splashball_Handbook.pdf#page=27)
- Water Polo Planet's passing resource shows catch and turn variations and a push-pass sequence with a submerged pickup, hand rotation, and drive. Its shooting resource emphasizes aligning the body and arm, loading in balance, then driving forward through release. American Water Polo's offense page provides supporting offensive drill context. [Passing the Ball](https://www.waterpoloplanet.com/html_monte_pages2mn06_learning_the_basics1-html/) · [How to Teach Shooting](https://www.waterpoloplanet.com/how-to-teach-shooting/) · [Offensive Fundamentals & Tactics](https://americanwaterpolo.org/tip-of-the-week-offense/)
- Snyder's biomechanics chapter describes the sequence through torso, shoulder, elbow and wrist, including forearm pronation and the timing of elbow extension. The ranges inform the motion curve and leave room for quick, long and lateral deliveries. [Water Polo for Players and Teachers of Aquatics, chapter 2](https://collegiatewaterpolo.org/wp-content/uploads/2023/05/Snyder-water-polo-book.pdf#page=21)
- The Shaquatics balance drill preview frames show the hand raised above the shoulder with the off arm available to stabilize the body. The World Aquatics Spain–Hungary gold-medal highlight listing was located. The exposed preview thumbnails did not show a usable throwing sequence, so no full-match motion was measured from it. [Shaquatics Up and Forward drill](https://www.youtube.com/watch?v=fHHIEyxRzDU) · [World Aquatics 2025 men's final highlights](https://www.worldaquatics.com/videos/4322734/highlights-spain-vs-hungary-mens-gold-medal-match-world-aquatics-championships-2025)

## Four contact states

The 33A.5C.2 continuation uses the measured water grip for the keeper and the low gather. Following dry contact, the arm yields along the incoming lane before the elbow and torso prepare the next action. [Current contextual grip and receiving](CONTEXTUAL_BALL_GRIP_AND_RECEIVING.md)

| State | Athletic cue | Applied pose |
| --- | --- | --- |
| Wet approach and recovery | Show a reaching hand and leave room for the ball to settle into it. | Open digits and an upward-facing hand track a surface approach. After the real pickup, the arm and ball follow the shared world-space recovery path. |
| Controlled possession | Hold the ball where a passer can see the field and raise it without a large scooping movement. | Athlete-relative shoulder-height carry, with palm and pads supporting the rear-side region. A moving holder can lower the arm. |
| Preparation | Set the elbow and turn the throwing shoulder back, with the opposite hand available for balance. | The compact pass uses a shorter rear target. The shot uses a higher and farther-back target with a preceding trunk turn. |
| Acceleration and release | Drive the elbow, turn the palm into the direction of travel, and let the fingers finish. | Torso and elbow advance ahead of late palm turn. The real launch starts at the current evaluated center. The outer digits and thumb start to peel before the inside pads in follow-through. |

Dry reception starts with an open hand facing the lane. The predicted approach guides the arm. The authoritative catch provides the actual contact center. The forearm yields and the fingers wrap as the ball settles into the rear-side carry. The same angle or hand height can vary with reach, ball height, existing player facing, and whether a quick follow-on action is requested.

## Anatomy and authority

The hand fit uses a wrist-local contact point and separate unit directions toward the palmar surface, the knuckle row, and the thumb side. The Blender fit writes these from weighted surface and bind-bone samples. Individual phalanges retain their own rest rotations, flexion axes, opening spread and wrap. The mesh refit inherited from 33A.5C separates the resulting digit contours. The production evaluator blends on the animated anatomy, including forearm rotation, and the pose solve runs before the authoritative grip commit.

The right clavicle contributes to reach before the two-link arm solves the elbow and wrist. The elbow pole leads the hand during drive. Axial rotation is shared with the forearm under a bounded roll. The opposite arm prepositions for balance. Existing fitted shoulder, elbow and wrist shape channels were refitted using 43 evaluated Studio samples. During contact, the old right-arm relief channels yield to the updated response. The arm blend channels carry no physics responsibility.

The wet path can begin beyond physical arm reach because the existing automatic pickup distance is longer than the visible arm. The ball transitions continuously from the original world-space float point as the arm reaches. The .13-second gameplay gather and throw queue carry forward. The surface presentation has a .22-second blend window. A catch or shot can still be issued from normal input while the pose is settling. The ball controller retains all eligibility, momentum, ownership and launch decisions.

Swimming and sprint add small alternating upper-back and collarbone rotations from the actual stroke. The neck counterbalances the motion and largely preserves the authored forward gaze. The existing aquatic clips, leg drive and elbow recovery timing continue to supply the stroke.
