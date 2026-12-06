# Milestone 33A.5B professional physical ball handling

The calibrated WPS Athlete 002 and regulation-size ball are active in ordinary Quick Match and Athlete Studio. The current candidate includes one-hand possession, individual finger articulation, receive and absorption, compact and longer passes, and charge-driven overarm shooting. The match still has one authoritative ball. Developer visual sign-off remains open.

## Starting state and preservation

Started on `main` at `c81dc37b552241276abbec9fabdf10c8f3eca3c8`. The working tree already contained local 33A.5A and 33A.5A.1 reports, tools, evidence and production athlete changes, plus a local TextMesh Pro fallback asset change. The new fixture used isolated memory profiles. Its normal Quick Match runs and return to MainLobby verified that the real profile and backup hashes matched. No Git writes took place.

Production still uses the same prefab and mesh for 14 starters and 16 configured reserves. The arena retains GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. The arena data change is limited to the ball's visual scale and sphere radius. The current 33A.5A.1 Blender source and production FBX retain their starting bytes. The source Meshy collection, hip and shoulder fit, swimwear, cap, numbering, Animator clips, approved leg, elbow and swimming wrist paths, player IDs, stages and enabled build order remain in place.

## Ball size

World Aquatics' November 2026 Competition Regulations, Part Six §21.2, prescribe 68–71 cm circumference and 400–450 g for the men's match ball. These correspond to a diameter of 21.65–22.60 cm. The target is 22.0 cm, approximately 69.12 cm circumference. [Current rules](https://www.worldaquatics.com/rules/competition-regulations) · [Relevant rulebook page](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf#page=251)

| Configuration | Previous | Current |
| --- | --- | --- |
| Arena sphere diameter | 280.000 mm | 220.000 mm |
| Arena branded mesh extent X/Y/Z | 279.193 / 279.762 / 279.440 mm | 219.552 / 220.000 / 219.746 mm |
| Rigidbody mass | 0.450 kg | 0.450 kg |
| Ball root and parent scale | 1 / 1 / 1 | 1 / 1 / 1 |
| Mesh child uniform world scale | 0.280000 | 0.220187 |
| Studio ball, nominal diameter | 280 mm | 220 mm |
| Recorded replay mesh extent X/Y/Z | Previously copied the live 28 cm geometry | 219.552 / 220.000 / 219.746 mm in the recorded goal |

The collider and preview literal were genuinely oversized. Parent scaling was one. The mesh and collider had already matched within tessellation tolerance, and both now share the correct scale. The ball artwork is the original branded yellow and black. The float center, mass and existing trajectory parameters carry forward. Pickup, sprint-leading, physical pass catches, a keeper deflection, goal crossing and the replay path were exercised with the new radius. The staged goal did not exhaustively test every net or skip impact.

[Saved arena and live dimensions](Evidence/Milestone33A5B/Ball-dimensions-after.txt) · [Baseline dimensions](Evidence/Milestone33A5B/Ball-dimensions-before.txt) · [Live visual comparison](Evidence/Milestone33A5B/Live-Grip.png)

## Palm and fingers

The previous grip approximated a palm center from knuckles and used a common curl with no opposing thumb in the throw solver. The preview's old action caller also asked the rig to reach toward an unrelated zero point. The 66-bone renderer and 52-channel Humanoid Avatar include all 30 mapped phalanges. The base layer has no IK pass. The upper-body ball and keeper layer runs its existing IK pass with the UpperBody mask. The hand fit works after the existing bind-pose fallback and before the evaluated grip commit. Stroke and keeper hand pose paths remain the existing ones.

The new serialized calibration anchors the grip to the weighted palm surface, with a separate flexion and spread fit on each finger joint. The data is authored on each hand from the Blender mesh and Unity bind frames. The fit limits thumb and digit angles and penalizes local edge distortion. The active field contact uses the right hand. A thin skin crease and some pointed original finger silhouettes remain visible in tight oblique views. The calibrated fingers share the load along the thumb and pads. The resting palm now supports the ball from behind and below.

| Sample of the evaluated Unity skin | Maximum palm intrusion or nearest clearance | Finger result |
| --- | ---: | --- |
| Baseline Studio Possession | 16.63 mm intrusion | Thumb 17.51 mm intrusion. Index tip 56.68 mm and middle tip 59.56 mm from the surface. |
| Current Studio Possession | 0.92 mm clearance | Deepest sampled finger intrusion 1.50 mm at the thumb. All five tip regions have a sampled point within 0.9 mm of the sphere. |
| Current live settled possession across three headings | 0.71 mm clearance | Deepest sampled finger intrusion 1.72 mm at the thumb. Closest sampled tips range from about 0.02 to 0.66 mm. All five digits and the palm have points within 3 mm. |
| Short and long live catch samples | 0.76 mm palm clearance on both | Thumb about 0.8 mm inside the vertex-sampled sphere. Other digits are still open before wrapping. |

These are signed distances from selected evaluated skin vertices to the sphere. The 3 mm contact window allows for the source tessellation. The counts do not imply every triangle stays outside the sphere. The ball and solved center matched to measurement precision in all three settled headings. Sprint-leading kept the ball ahead near the float center. One recorded wet gather left a 263 mm center-to-grip gap during the initial reach and settled to contact while retaining ownership. The short tested shot immediately after gathering launched the same ball.

[Four-angle Studio possession](Evidence/Milestone33A5B/Studio-Possession.png) · [Live possession and gather trace](Evidence/Milestone33A5B/After-Live-possession.txt) · [Evaluated live hand distances](Evidence/Milestone33A5B/After-Live-contact.csv) · [Fit and edge measurements](Evidence/Milestone33A5B/Grip-fit.json)

## Receiving, passing and shooting

The receive solve uses the existing projected contact and opens the hand during approach. Long reaches adapt palm orientation to the arm length. The first dry catch keeps the real contact point, then the elbow gives and the fingers close as the established gather settles. The existing catch and interception eligibility still decides ownership.

The compact pass leads with a raised elbow and a short turn into delivery. Longer passes retain loading. The shot winds up in proportion to actual charge, rotates the torso ahead of arm drive and reorients the palm towards the queued aim. Fingers open through follow-through once the physical release has occurred. The current eggbeater and body rise pose continue underneath. The ball's release still requires a valid authoritative pending action and uses the normal physical launch. The keeper and distinct center motion branches carry forward. [Coaching and implementation notes](PROFESSIONAL_THROWING_AND_RECEIVING.md)

- Human 3.4 m and 8.5 m dry passes and a 6.2 m TacticalAI pass physically reached their receivers. The sampled catch frames in the final run matched the solved ball center. The active receiver also launched a quick shot after catching.
- Quick, medium and high charge at 0.05, 0.34 and 0.73 seconds launched once each. The final sampled outgoing speeds were 12.74, 16.71 and 22.17 m/s. The fixture changed heading during the longer preparations. Canceled preparation retained possession, and the fake held the ball before a single subsequent shot. The staged steal transferred ownership through the ball API.
- A wet center entry was physically collected and the back-facing center used its distinct backhand motion. A separate staged goal deflection produced a real scoring event and moving replay. The replay used the competition ball extent, retained all fourteen sampled right-hand finger hierarchies and used a render-only copy. The existing High Keeper Save fixture separately registered one swept keeper deflection with the new radius. [Keeper flight](Evidence/Milestone33A5B/Keeper-flight-verification.txt) · [Keeper view](Evidence/Milestone33A5B/Keeper-Deflection.png)
- All four authoritative pass launches and six shot launches in the final action run recorded 0.000 mm origin error to the evaluated grip at the event. The replay goal shot was separately checked. Fixture frame pacing affects observed request-to-event intervals. The existing shot power, charge rules and maximum durations remain the production source.

[Action verification](Evidence/Milestone33A5B/Live-actions.txt) · [Release trace](Evidence/Milestone33A5B/Release-trace.csv) · [Goal and replay verification](Evidence/Milestone33A5B/Live-replay.txt) · [Recorded replay](Evidence/Milestone33A5B/Goal-Replay.png)

## Review evidence

- [Studio receive](Evidence/Milestone33A5B/Studio-Receive.png), [Studio pass](Evidence/Milestone33A5B/Studio-Pass.png), [Studio shoot](Evidence/Milestone33A5B/Studio-Shoot.png) and [Studio fake](Evidence/Milestone33A5B/Studio-Fake.png) show old and new poses on the same character, at the same sampled times. The old Studio path was reproduced from the archived caller with the original radius and uncalibrated pose. The revised dry stage remains an animation preview.
- [Short pass](Evidence/Milestone33A5B/Short-Pass-live.png), [long pass](Evidence/Milestone33A5B/Long-Pass-live.png), [long receive](Evidence/Milestone33A5B/Long-Pass-receive.png) and [charged shot](Evidence/Milestone33A5B/Charged-Shot-live.png) show the actual advancing production fixture, including delivery and recovery. The real Game view is shown separately. [Quick Match](Evidence/Milestone33A5B/After-Quick-Match.png)
- The focused probes used selected-athlete commands and staged field positions within the real saved arena. Manual sustained input, diverse contested catches, the swept field-steal gesture, pressured shooting, center turns, keeper catches and distribution, and device performance remain review items. Full keeper hand animation and the Practice Pool remain deferred.

## Performance and final state

On the sampled Windows Editor possession, the arm solver's aggregate marker was 0.018 ms median and 0.020 ms p95. Calibrated fingers were 0.005 ms median and 0.007 ms p95 over 48 frames. Whole-Editor frame interval was 19.47 ms median and 23.57 ms p95. Whole-frame allocations also include the Editor and fixture. The grip retains per-instance bind data and has no managed allocations in its per-frame contact loop. It adds no renderers, materials, physics objects or per-frame mesh bakes to the player. [Performance trace](Evidence/Milestone33A5B/Editor-performance.txt)

Unity 6000.6.7f1 strict compilation and the production validator passed. The final Console showed zero errors and warnings. Unity is in saved OlympicMatchArena Edit Mode with Boot as the normal Play entry. [Final audit](Evidence/Milestone33A5B/Production-audit.txt)

For developer sign-off, launch **Team > Athlete Studio > WPS Athlete 002 > Possession > Hands**, orbit around the palm and thumb and replay **Receive**, **Pass** and **Shoot** at **¼×**. Then use **Play > Quick Match > Skip Intro** to check pickup, dribble/gather and a shot from ordinary input. [Exact manual guide](MILESTONE_33A5B_MANUAL_TEST_GUIDE.md) · [Modified files and purpose](MILESTONE_33A5B_FILES.txt)

## Proposed Git commit message

```text
Fit regulation water polo ball and production field-player grip

Use a 22 cm competition sphere in the arena and Studio while retaining
the 450 g rigidbody and branded mesh. Calibrate both hand rigs against
the evaluated skin and apply the right-hand contact fit to field play.

Synchronize wet gather, dry reception and ordinary pass and shot
presentation with the existing ownership and physical release clock.
Add charge-dependent prep, individual wraps and a matching dry Studio
preview. Record matched Windows Editor evidence and profile-safe
Quick Match, center play, keeper and replay verification.
```
