# Milestone 30K.2 live handoff

This checkpoint covers center contests, receiving and finishes, then center entry, drives and assignments. Verification used the saved production arena and short Test Lab fixtures.

## Starting state

HEAD 59a17b2, approved 30K plus lateral fake. Pre-existing untracked `old-plan.md` and `tatus`. Unity 6000.6.7f1, Boot as Play entry, arena in a pre-existing hub-linked Play session at QuarterBreak. Arena GUID 5c4d3741df6b7f54e8cfd34d391d78d1, scene SHA-256 D56ACEEBF0923F53F70EB3D6B371D7B18FB2DB3AADFAC41F99A8547D51A6F2EF, real profile SHA-256 13ABCECDA5A7472B855C0C1323F0F3C209A19A66D4D4977DE2379244CB88E0B4.

BallController (-140), goalkeeper interception (-120), PrototypeMatch (-100) and roster contact (-80) keep their execution order. PrototypeTeamTactics currently supplies center-back positioning as an offset from the marked center forward. The existing roster separation projects kinematic movement; authority belongs to BallController for pickup/release, MatchRules for fouls, PrototypeMatch for phases, and PlayerSelection for human control. The executable skill proxies are live stamina, authored movement tuning and tactical role. Collection progression is untouched. The existing production Test Lab provides stage and camera scaffolding. Contact poses and temporal transitions are the main risks.

Next build a bounded paired context inside the existing two team tactics components, then feed forward intent and local contact resistance through the existing AI and motor. Stage 1 research is underway.

The open Editor session was a hub-linked match at QuarterBreak. It was stopped without recording a result. The real profile hash was rechecked immediately after stopping and matched.

## Task A source checkpoint

Center context and pair movement are in the existing team tactics and roster fixed step. The motor gates only closing propulsion, with the original contact solver retaining separation and basin constraints. The existing pose layer supplies upright paired sculling. Wet placement uses the normal release/flight/collection path. The contextual normal-shot branch provides step-out, backhand and turning motions. Explicit near-body actions feed MatchRules while live contact alone remains legal. The November 2026 primary PDF was downloaded and Part Six extracted locally. Reviewed articles 3.5.7, 8.2.7–8.2.15, 10.1.4–10.1.5 and 11.1.1, and definitions 2.27/2.34/2.42. Fixture outcomes are pending. Next complete AI entry selection and perimeter reservations, then use short isolated staged controls in the production arena.

## Task B source checkpoint and first probes

The tactical plan screens center wet placements, reserves perimeter water, supports a kick-out, and opens a two-post rotation when a far-side driver has a route. The normal defense cache assigns distinct marks to both centers. Unity compiled with the saved arena. Initial short probes passed legal rear contact, human backhand and turning releases, and a real far-post drive with two distinct marks. First attempts found a wet-placement scoring error and a pressing assignment that could pull the center back away from a viable pair. Both were corrected before the targeted rerun.

## Stage 6 · Verification and recovery

Rear contact and fronting, wet physical pickup by the center and by the defender, step-out, backhand, turning shot, the ordinary offensive push-off, and double-center recovery on shot all passed focused runs. The lateral-fake regression passed. The exclusion reach missed its contact threshold and the penalty scenario produced a goal without observing a pending penalty. Unity compiled with zero current Console errors or warnings and is in saved Edit Mode with Boot as the Play entry. Both fingerprints and the arena GUID matched. [Fixture results](MILESTONE_30K2_FINAL_REPORT.md) · [Rendered Game View sheets](Evidence/Milestone30K2/) · [Exact file list](MILESTONE_30K2_FILES.txt)

Resume with **Tools > Water Polo > Test Lab > Center Play > Defender Exclusion**. Inspect the hand and the torso surface together at the strike of the small contact animation. Reproduce the qualifying contact and both outcomes of delayed adjudication. Use direct arena fixtures, stop Play between cases, and restore **Tools > Water Polo > Recovery > Use Boot as Editor Play Entry**. Keep the existing production scene and real profile outside the fixture setup.
