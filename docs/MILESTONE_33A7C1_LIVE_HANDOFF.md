# Milestone 33A.7C.1 live handoff

## Starting checkpoint

Started at ee0285ca5b537577b465bf1ea5f868e2b2841c25 on Unity 6000.6.7f1 with a clean working tree. The preceding interactive start was provisionally accepted by the developer. The published prematch baseline is 14 starter entrants, 16 reserve entrants, 30 warm-up swimmers and 12 presentation balls. Published Windows Editor warm-up median was 22.51 ms.

## Current state

Repository recovery is in progress. Read the 33A.7B.3 report, guide and live handoff, the production poolside report and the current plan. The reported issues are active reserve drills, repetitive camera coverage, unconvincing land gait and greetings, simultaneous-looking entries and a warm-up presentation that diverges from live gameplay.

## Continuation

Inspect the production directors, roster handoff, existing live fixtures and rig before changing gameplay-facing code. Preserve Boot, the arena GUID, live sprint rules and isolated profile testing.

## Implementation checkpoint

The production shot asset now supplies a compact Grand Opening with stable IDs, two arena views, rear and diagonal walkout, a tracking lineup, an opposition captain and one captain exchange. The saved scene uses a compact captain greeting instead of the two-team procession and removes the second water-lineup presentation. The cut to the existing competition-side entry marks compresses the off-camera transit. Entry trajectories and rope clearance remain shared with the existing system.

The warm-up reserve cast, entry lanes and reserve drills were removed. The existing bench gate opens when the overview ends and still opens immediately after a skip. The warm-up uses fourteen starters and four isolated practice balls. It retains the existing fitted WaterPoloThrowPose and BallTrajectory path, with added catch absorption and an earlier shooting window. There are no changes to authoritative ball, match or sprint scripts.

The existing Humanoid deck graph applies pelvis load shifts and chest compensation before the leg contact solve. Support correction is stronger in prematch, while the coach and referee keep their existing solver settings. Seeded and phase-gated actions add paired attention, claps, one-handed crowd acknowledgment and wrist/shoulder preparation. The coach greeting uses an optional proximity-gated palm target. Greeting additives release at the end of contact.

The baseline Quick Match completed and reproduced 14 starter entries, 16 reserve entries, 30 warm-up swimmers and 12 practice balls. It restored the profile and backup hashes. The bundled strict Roslyn compile passed. Unity's scene reload dialog was accepted for the saved arena and the Editor compile then completed. See the evidence directory for current fixture results.

## Verification checkpoint

The first full saved-arena run completed the 46.50-second introduction and recorded eight passes, seven catches and two shots. The second take used a larger Game view and reached opening setup at 46.99 seconds, then actual first possession. It recorded four passes, four catches and two shots. The six-phase skip fixture confirmed the starter count, reserve identities, one active camera and no practice objects. The controlled gameplay checks reproduced all four period starts, halftime reversal, the 0.570 contest, time restoration, a live goal and replay, centre restart, Practice Pool and twelve normal passes. The staged contact lab confirmed both teams' backward release and the randomized eligibility and restart checks. Its last close-camera exit subtrial timed out on both attempts after the staged exclusion. See the final report for boundaries.

Continue by reviewing the actual Quick Match cinematic with the developer. Look particularly at the walk turns, clap and coach contacts and the cut from ceremony to the entry deck. The phase fixture is `Tools/Verification/CanonicalPrematchVerification.cs`. The historical opening fixture must be directed to Temp if run again to retain the published evidence. Do not begin the subsequent variants or Studio milestone.

The full walkout trace measured 0.89 m/s mean active root speed and a 154.6 mm maximum proxy heel excursion. The matched two-rig control reduced p95 flat-support excursion from 28.82 mm to 3.98 mm. Review tails and turns in the footage. All 27 intended ball pickups and three backward rejections passed. The Backspace synthetic keyboard trial and the other five phase skips passed. The shared Practice Pool rubber was restored and the arena-only material was rebound to 39 production renderers.

The final saved-arena take completed in 46.93 seconds and advanced through live possession. The evidence was refreshed from that take. Unity is stopped in the clean saved arena with Boot as Play entry. All six existing Edit Mode tests passed after the final color correction. Stop for developer inspection through Boot > Play > Quick Match.
