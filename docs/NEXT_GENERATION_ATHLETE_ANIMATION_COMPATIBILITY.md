# Next-generation athlete animation compatibility

The 33A.3 anatomical candidate uses a separate body-specific Avatar with the production mapping and 66 named bones. Its isolated clip verification exposed an additional fixed finger curl that appears after Unity pose evaluation. Its comparison harness restores neutral digit bind transforms for diagnostic renders. Keep those results separate from the production-avatar pilot results below. Match-side grip, release and goalkeeper contact for the new bind remain pending. [33A.3 diagnostic report](MILESTONE_33A3_DIAGNOSTIC_REPORT.md)

The pilot uses the production 66-bone hierarchy, valid Humanoid Avatar and existing Animator/rig drivers. The Unity import checks the complete bone paths and the cloned rig's relative rest matrices before it copies the render bindings. The source animation FBXs, controllers, masks and procedural rig algorithms remain shared. The rear-loaded grip is explicitly enabled only for the pilot. The original model keeps its existing throw profile.

| Family | Fresh Windows evidence | Limits |
| --- | --- | --- |
| Stand and walk | Advancing production Deck Stand and Deck Walk on the same Avatar. | The side-by-side stage samples the clip directly. It has no floor probe or distance-controlled stride. |
| Bench and celebrations | Real sit, seated idle, rise and cheer clips advance on the pilot and fallback. The sit/rise images expose hips, thigh openings and compressed shoulders. | Chair fit, physical bench transfer and score-triggered playback with the pilot need further route coverage. |
| Ceremonial interaction | Pennant and both high-five production clips advance. The original ceremony played with the pilot in the walkout and formal lineup and registered a pool entry contact. | No fresh paired palm/pennant alignment measurement on the pilot. |
| Jump, exit and thrust | Production entry, pool-exit and neutral thrust clips advance and appear in the comparison. | The standalone samples have no physical pool wall, registered exit route or fixed coping reference. |
| Tread and swimming | Four production aquatic clips advance, including ball tread, eggbeater, head-up freestyle and sprint. The live motor advances through eggbeater, freestyle and sprint for 7.34 m, reaches locomotion 2.00 and turns 75°. Live sprint dribble also engaged. | Wider directional coverage and all-stroke self-intersection checks remain open. |
| Passing, receiving and keepers | Pass and Save advance in the clip sampler. The live pilot released an evaluated pass, acquired a teammate's physical pass in a separate fixture, and caught a staged dry ball as a White keeper. | More receiving angles, keeper shot dives in all directions and distribution after a catch remain open. |
| Shooting and center | Shoot advances in the clip sampler. Live charge at three headings produces a physical shot from the matching evaluated grip. The center fixture releases one `CenterBackhand` through the actual center selection logic. | Extreme +Z/−Z, penalty elevation, skip/high variants, every lean and contested release have not all been exercised on the pilot. |
| Fake, steal and block | The live fake retained ownership and moved laterally 0.390 m. A separate swept reach acquired the exposed opponent's ball. Block advances in the clip sampler. | Raised-carrier, turning-carrier, multi-contact and every block trajectory remain open. |
| Exclusion | The existing evaluated center hold produced a real award. The equipped pilot traveled to the physical gate with its exclusion still running. | Full sanction, legal reentry, recorded underwater and surface transition, roster admission and outgoing pool exit have separate prior baseline evidence and remain unverified end to end on the pilot. |
| Ordinary match | One in-memory pilot participated in the standard AI opening with 14 athletes and one official ball. | The targeted 33A check stopped in Q1. Full Time, replay pose coverage and receipt flow use earlier milestone evidence. |

The side-by-side run recorded twenty advancing production clips. `Animator.applyRootMotion` was off on the pilot, and the Avatar matched the original reference. Authored local hip translation is still visible in pool entry and exit. The movable reference stage does not establish production contact or land foot placement. The live match retains the existing motor, ball, rules, camera, waterline, movement colliders and gameplay attachment points.

## Pose and deformation findings

- Geometry and weight checks found a 66-bone rig, four normalized influences or fewer per vertex, no zero-sum weights and no degenerate mesh faces. Measured shoulder correction removed the large rest-fitting spikes from the first iteration.
- Extreme shoulder and axilla compression remains visible in the loaded shooting and some stroke shots. Front-crown fit and separate briefs remain intact in sampled poses. The lower garment and cap edges need more close inspection during prolonged flexion and physical transitions.
- The nearest rendered right-hand vertex was about 17 mm inside the ball surface in the measured charge poses. The evaluated contact point and render ball center agreed to the precision reported. Fingertip articulation and contact polish remain open. Sampled screenshots show where to start.

[Comparison clip trace](Evidence/Milestone33A/unity-comparison-trace.txt) · [Live contact sheet](Evidence/Milestone33A/Unity-Live-Contact-Sheet.jpg) · [Deck and pool clip sheet](Evidence/Milestone33A/Unity-Deck-and-Pool-Clip-Sheet.jpg) · [Manual guide](MILESTONE_33A_MANUAL_TEST_GUIDE.md)
