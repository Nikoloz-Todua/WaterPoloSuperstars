# Milestone 33A.7B.2.1 live handoff

Task A starts with production ball recovery and receiving. Warm-up continuity and the arena refinements follow. The opening sprint cinematic remains deferred. Git access is read-only.

Starting checkpoint is a258133 (full Git ID a2581332c8a1cc6f303c1375713624c1b773f6fa). The 33A.7B.2 scene, scripts, atlas and evidence were local, including the banner reference follow-up. Starting restores preserve that working state. The exact reference inspected is SourceAssets/References/Arena/WPS_Banner_Reference.png.

Production baseline through Boot and Quick Match logged 30 surface trials and 12 deliveries. Left recovery was 1/3; backward rejection was 3/3. Dry catches were 5/6 and wet recovery 6/6. A sprint loose ball travelled 1.625 m before control in one trial. The source also used different wrist frames for eligibility and the animated catch, and only polled surface pickup before PhysX. The candidate keeps BallController authority and checks the current reachable ball again when a surface collision occurs.

## Implementation and findings

- Surface recovery now rechecks the same candidate rules after real swimmer collisions. The field reach test uses a stable cross-body plane and the calibrated wrist, while keeping the backward gate. Initial candidate results were 3/3 left and right, 3/3 sprint with no forward displacement, and 3/3 backward rejections.
- The short dry miss was traced past pass release. At launch it had already lost the intended receiver, so the ball took the directional fallback. The authored hand offset and the late aim-cone recheck disagreed with a valid outlet from the swimmer's body. The final change separately checks the athlete's aim to the receiver and the forward direction of the actual launch.
- The reserve cast is created for a second long-side entry wave and reused for water activity. The existing launch trajectory carries both groups past the rope. Reserve warm-up is a short outer-lane repeat plus stationary sculling groups. Passing pauses until the partner is in a receiving stance. Shots retain one in flight per team.
- The saved finish uses brighter blue on the surrounding concourse, technical areas and backstage floor. The existing entrance routes and stairs stay in place. The old rear graphic fascia was 21.4 m by 5.7 m. Its replacement is a 10.7 m by 0.49 m graphic surface in a 10.85 m by 0.62 m housing. Live scoreboards retain their existing authority and references. The reference-inspired atlas is retained and the moving panes now blend their seam and ease into the hold.
