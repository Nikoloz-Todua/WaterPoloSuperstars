# Professional throwing and receiving

The 33A.5C.2 receiving sequence starts from the swept, world-space catch. It yields according to incoming momentum and enters the existing queued return or shot from the current prepared arm. See the current contact and preview details before using the earlier movement notes below. [Current contextual grip and receiving](CONTEXTUAL_BALL_GRIP_AND_RECEIVING.md)

33A.5C.3 extends the existing shooting branch with charge-dependent rear loading, a synchronized leg press and a contextual hip load. Dry reception and passing continue to use the same catch and throw interfaces. [Professional shooting variations](PROFESSIONAL_SHOOTING_VARIATIONS.md)

## Movement reference

Water polo overarm delivery uses the eggbeater for support, trunk rotation ahead of arm drive, forearm extension into release and a wrist and finger follow-through. A short pass uses a compact preparation with the elbow up. The receiving hand opens towards the incoming ball, then yields as the shoulder and elbow absorb contact. [LA84 water polo coaching manual, chapters 2 and 4](https://la84.s3.amazonaws.com/assets/LA84WaterPolo_2021.pdf#page=20) · [Biomechanical assessment of the overarm water polo shot](https://www.mdpi.com/2076-3417/12/15/7856)

## Live presentation

- **Receive.** The existing predicted receive point and approach time orient the throwing hand and open the fingers. The physical swept catch still decides whether the athlete gains ownership. At the first calibrated dry catch frame the authoritative ball center remains at its contact point. As the existing gather progresses, the elbow retracts, palm rotates into carry and finger closure grows. Misses and interceptions depend on the existing physical rules.
- **Pass.** The compact pass uses a shorter load with a high elbow. The long pass has more trunk turn and a longer loading phase. The elbow pole advances before the palm, and the left arm sets a water-level support pose. Existing pass selection, aim, turnaround and launch calculations keep their roles.
- **Shoot.** The wind-up grows with actual charge. Rear shoulder turn and elevated preparation lead a trunk-first drive, elbow extension, and late palm rotation toward the queued aim. The fitted grip stays through release. The digits peel in early recovery and blend back to the active aquatic pose. Existing charge and release timing determine when the action transitions.
- **Release.** The visual arm runs before the final hand sample. `BallController.CommitEvaluatedGrip` checks the current owner and pending throw, then launches that same ball at the evaluated center through the existing shot, pass or lob API. A release event advances the visual follow-through and has no independent physics command. GoalReplayBuffer captures the posed local transforms, including finger rotations, and the real ball pose through its render-only copies.

The staged center backhand, turn and step-out have their existing distinct motion branches. The fitted contact is shared across ordinary field poses. The goalkeeper continues through the original hand, save and distribution branches.

## Athlete Studio

The existing dry stage uses the same production character, competition ball geometry and calibrated pose solver. Possession samples the actual carry stance. Receive illustrates open approach, contact and absorption. Pass and Shoot show preparation, acceleration, contact, flight and follow-through. Fake uses the existing lateral pump. The preview has a scripted clock and ball flight for visual review. Live match tests establish pickup, physical catch, rules and release outcomes.

[Manual review](MILESTONE_33A5C1_MANUAL_TEST_GUIDE.md) · [Biomechanics](WATER_POLO_GRIP_AND_THROWING_BIOMECHANICS.md) · [Physical ball handling](PROFESSIONAL_BALL_HANDLING.md)
