# Contextual ball grip and receiving

`BallController` owns the 220 mm, 450 g ball. `MatchRules` and `PrototypeMatch` decide the legal taker, readiness and release. The animator and `RiggedSwimmerVisual` evaluate the athlete. `WaterPoloThrowPose` supplies a wrist pose, an anatomical pocket and individual phalanx rotations. The ball controller accepts the evaluated center only from the current eligible presentation path. Replay samples the resulting pose and the physical ball through its render-only history.

## Hand and context

`AthleteHandPresentation` stores wrist-relative palm geometry and a carry and water-surface fit for each hand. The production throw and receive use the right hand. The Blender Python fitter imports Unity bind positions from the exact production renderer, maps them to the editable body and uses weighted palm, digit and distal-pad regions. It fits a 110 mm sphere with independent proximal spread and flexion at all three joints of every digit. The water pose has a wider spread and a separately fitted thumb. Unity blends calibrated angles over the existing animation and follows the same wrist-local center through the arm solve and ball commit. Changes in forearm twist and wrist orientation carry this frame into the correct pose. The hand evaluator adds no runtime mesh bake, bone scaling or finger colliders.

| Context | Presentation |
| --- | --- |
| Floating ball and sprint gather | The wrist lowers under a ball beyond reach, giving its pads room below the surface path. The ball closes the remaining distance along the water. After contact it lifts with the solved hand. |
| Ordinary carry | The lower palm and individual pads support the ball from the rear side. Motion, protected carry and turning keep the same wrist-relative center. |
| Keeper surface control | The bent arm puts the calibrated palm over the ball with the wider water fit. The arm turns into the raised grip during distribution. The original save and swept palm geometry stay separate. |
| Restart | The legal taker uses the same fitted hand. It supports a ready carry during the stopped phase. Existing boundary and centre deliveries keep their immediate release clock and consume the evaluated grip when available. The penalty path retains the existing five-metre release calculation. |
| Raised, fake and throw | Carry opens into the existing fake or throw sequence. The compact delivery lowers and withdraws its hand in early follow-through. The existing launch still occurs once inside BallController. |

At an edge pickup, ownership is acquired by the existing eligibility checks. BallController captures the Rigidbody position at that event. A held ball can take a short surface path before touching the hand. A command received in that interval queues normally. If its preparation would begin before the reach closes, the visible drive starts after contact. Normal dry gather and command timings stay in use. The catch path and the surface path both move the same held ball.

## Dry reception and return

1. The current pass prediction provides a reachable point and the incoming direction. The palm turns towards the lane and the digits spread. The reserve and eligibility rules still decide who can intercept.
2. The existing swept contact establishes ownership once. Its world-space center seeds the initial hand pose, with the palm presented and the distal fingers still partially open.
3. The arm and upper torso yield in the incoming direction. The speed controls the depth and duration of the yield. The catcher rotates the hand and retracts the elbow into a supported preparation. The initial world-space catch point then follows the moving athlete.
4. The same receive pose blends into the queued pass, charge, fake or normal carry. A quick return request enters the existing queue while the arm is yielding. The physical throw and shot power continue to come from the existing command.

Athlete Studio runs representative timed choreography for Receive and Goalkeeper with the same hand solver and existing motion selector. The Hands view follows the wrist and nearby ball, and the preview stays local to Studio.

For a few frames after an authoritative release, the visual solver can withdraw the wrist from the departing rendered sphere. The offline fit chooses clearance points on the weighted skin. The correction preserves the elbow line and wrist orientation and leaves the launch frame and trajectory to BallController.

## Calibration and review

Export Unity bind measurements with `ProfessionalBallHandlingVerification.Audit` and run `Tools/Art/FitAthleteBallGrip.py` against that body's editable source. `--write` updates calibration. Only an explicit skin refit changes mesh weights. Serialized calibration is bound through existing athlete setup. Future athlete hands can carry different fit data. Production reception uses the current right-hand policy.

Inspect the full consecutive-frame trace, including the closest signed sample by palm, thumb and each digit. Negative values show sampled penetration. The distal region can be intentionally open during approach and release. Sampled points and a 3 mm band describe the rendered skin without establishing triangle-to-sphere contact across every surface. [Verification report](MILESTONE_33A5C2_FINAL_REPORT.md)

## Milestone 33A.5D keeper fit

The production keeper uses the previous surface calibration with a local palm-depth adjustment and small digit-specific relaxation. The ball continues to follow the authoritative evaluated pickup and release. See [keeper biomechanics](PROFESSIONAL_GOALKEEPER_BIOMECHANICS.md) and the [measured contact evidence](Evidence/Milestone33A5D/Keeper-Grip-contact.csv).

## 33A.7B.2.1 surface recovery and receiving

BallController remains the possession and Rigidbody authority. Surface recovery uses the same eligibility, cooldown, boundary and velocity rules in the fixed update and after a real athlete collision. The fitted field hand keeps a hard rear exclusion and checks the current ball position against the wrist. The cross-body plane derives from arm length, so the last rendered shoulder swing cannot move the forward cutoff substantially between two otherwise identical attempts. A controlled keeper deflection can be recovered at the surface outside the goal pocket.

A directed pass chooses its target from the swimmer's aim to the eligible teammate. The physical release must still point forward. This preserves an aimed short outlet when the moving palm shifts the actual flight vector. The airborne catch uses the evaluated wrist frame transformed into the physics pose and the existing swept contact order. An intended receiver has a small catch-station tolerance inside that reach check. A missed dry delivery remains eligible for normal surface recovery, and a wet-pass receiver pursues the predicted floating ball under the shared movement rules.
