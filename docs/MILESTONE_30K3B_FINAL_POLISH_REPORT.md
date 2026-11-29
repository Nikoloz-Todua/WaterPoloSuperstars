# 30K.3B final presentation polish

The existing pre-match sequence now shows all seven human-team starters, cuts the long deck walk and independently stages each team's entry into its marked competition half. The configured introduction is **65.40 seconds**, down from **95.16 seconds**. The 29.76-second reduction includes 2.78 additional seconds of lineup coverage.

## Implemented

**Task A.** A 0.85-second group lineup with both teams and officials leads into seven 0.79-second waist-up shots. Each shot follows the evaluated head and upper chest of one resolved starting athlete, with a shallow lateral camera move, 32° vertical field of view and the existing standing motion. The camera reads the human selection and the active cinematic cast. The observed Blue order is below. The existing stadium, matchup plate, simultaneous walkout, opposing coverage, physical pennants and full-team greeting sampler are carried forward.

| Shot | Cap | Occupied role |
| --- | ---: | --- |
| 1 | 2 | Left wing |
| 2 | 13 | Goalkeeper |
| 3 | 3 | Centre back |
| 4 | 4 | Left flat |
| 5 | 5 | Right flat |
| 6 | 7 | Right wing |
| 7 | 1 | Centre forward and captain |

The prior route used the longest athlete's journey as a shared gate, and both paths gathered at the same inner aisle. The new routing shows 1.12 seconds of departure, then uses a cut to omit the long walk. After the cut, the two groups are independently walking along separate segments of the same long facility-side deck. The near group uses a 2.65 m approach and the far group uses a 5.10 m approach, based on the procession heading and facility side. Blue's entry clock begins at 2.756 seconds and White's at 4.268 seconds into the entry stage. The observed White lead moved another 1.17 m on its own route while Blue had already started its pool approach. The later timing affects overall ceremony completion. Both coaches keep their existing facility assignment and camera-cut handoff.

**Task B.** The two `GoalMouth` transforms establish the field length axis, halfway and defended ends. `PoolBounds` supplies the 20 × 25 m marked field. The 25 × 50 m water renderer remains authoritative for the first water contact and the existing physical basin. Both facilities use the same long edge, on their own halves. The water-side edge of the existing officials' walking deck provides the real launch lip inside the outer railing. No production scene geometry was moved.

Coordinates below are in the presentation field frame, with lateral zero at the centre between the sidelines and positive depth measured from halfway toward the team's own goal.

| Geometry or sampled position | Field-local result |
| --- | --- |
| Marked field half | Lateral −10 to +10 m, depth 0 to 12.50 m |
| Both launch sections | Lip at lateral +12.15 m, depth 2.10, 3.65, 5.20, 6.75, 8.30, 9.85 and 11.40 m in each half |
| First evaluated sole contact | Around lateral +11.18 m, in the side strip along the appropriate field half |
| Resurfacing | All fourteen evaluated heads first emerged inside their assigned half |
| Sampled warm-up | Lateral −7.42 to +8.20 m and depth 2.18 to 11.38 m, with minimum teammate root spacing 1.18 m |

The approved takeoff and airborne arc remain. Momentum carries each swimmer across the short side strip underneath the field marker before resurfacing. Warm-up uses individual destinations, speeds and stroke phases. Some swimmers turn back, some settle into eggbeater, and the keepers warm up in front of their own goals. The extended end water remains part of the production basin and live rules.

## Automatically verified

- Unity 6000.6.7f1 compiled the project and the isolated verification scripts. The first production run observed seven unique human-team close-ups, two physical pennant transfers and 49 validated unique greeting contacts across 49 attempts. Pausing held the clock during both a featured shot and the independent approach.
- The final field run measured 14 sole impacts, 14 underwater cues and 14 in-field resurfacings. Across 17,598 warm-up root samples, zero were outside the athlete's own marked half. The clock was held, the live ball was unowned during the presentation, and the natural handoff restored the gameplay camera and ran one Q1 sprint followed by physical ball acquisition.
- The production **Skip Intro** button handler passed nine windows: formal lineup, athlete close-up, moving greetings, the edited bench walk, independent approach, preparation, airborne, submerged and warm-up. Cast, pennants and camera cleaned up and one sprint started in each. Wet Restart and isolated match-menu Exit passed. The neutral thrust rose 0.422 m above baseline and returned to it. Injected keyboard input from the automated test did not reach the Game View. Direct physical keyboard input remains for manual review.
- No full-duration match or Android performance test ran.

## Rendered and inspected

The supplied visual references were reviewed. The close framing in references 2 and 9 informed the head and upper-body shots. Reference 10 informed the short formal group view, and reference 12 reinforced the relationship between deck, team facilities and waterline. [Local reference set](References/PrematchPresentation/)

All evidence uses advancing Unity Game View in the production arena. The two contact sheets combine actual frames with captions. The clean overhead view keeps the boundary ropes, goals and extended end water visible.

- [Starting seven contact sheet](Evidence/Milestone30K3BFinalPolish/Starting-Seven.jpg) and [opposition walkout](Evidence/Milestone30K3BFinalPolish/01-Opponent-Walkout.png)
- [Moving high-fives](Evidence/Milestone30K3BFinalPolish/02-Full-Team-High-Fives.png) and [continuous departure](Evidence/Milestone30K3BFinalPolish/03-Procession-Departure.png)
- [Blue facility approach](Evidence/Milestone30K3BFinalPolish/04-Human-Bench-Approach.png), [independent approach](Evidence/Milestone30K3BFinalPolish/05-Independent-Approach.png) and [human preparation](Evidence/Milestone30K3BFinalPolish/06-Human-Preparation.png)
- [Blue long-side entry](Evidence/Milestone30K3BFinalPolish/07-Long-Side-Human.png), [White long-side entry beside its facility](Evidence/Milestone30K3BFinalPolish/10-Long-Side-Opposition.png) and [overhead entry](Evidence/Milestone30K3BFinalPolish/11-Long-Side-Overhead.png)
- [Preparation to freestyle sequence](Evidence/Milestone30K3BFinalPolish/Field-Entry-Sequence.jpg) and [clean overhead competition halves](Evidence/Milestone30K3BFinalPolish/13-Competition-Halves-Overhead.png)

## Verification limits and acceptance

The developer personally accepted the prior simultaneous walkout, coaches, stadium, tunnel, matchup, exchange, full-team procession and aquatic animations. They rejected the long shared march, visible waiting and behind-goal warm-up. Personal review of this correction is pending. The initial implementation exposed a rail crossing and overly narrow spread. Both were corrected and recaptured. Existing face and clothing assets are still shared. Full mirrored or future venue coverage, legal substitution routes, broad replay/device testing and continuous coach travel remain open. [Diagnostics](MILESTONE_30K3B_FINAL_POLISH_DIAGNOSTIC_REPORT.md)

## Editor review and preservation

- **Tools > Water Polo > Test Lab > Prematch Presentation > Individual Starting Athlete Showcase**
- **Tools > Water Polo > Test Lab > Prematch Presentation > Independent Team Progression**
- **Tools > Water Polo > Test Lab > Aquatic Transitions > Competition Field Long-Side Entry**
- **Tools > Water Polo > Test Lab > Aquatic Transitions > Explosive Vertical Thrust**

Unity 6000.6.7f1, starting HEAD `fbfc464df3cd94bc6501588d6c280e7eb13ad3d0`, clean worktree. OlympicMatchArena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. Real profile SHA-256 `C35B023B298F3928E084E48D2CCAE838FF983D868C496A88F8DAFC16B6B5E1DA`. The saved arena, Boot Play entry and historical files are preserved. Final Unity Console reported zero current errors and warnings. OlympicMatchArena was saved and stopped in Edit Mode with `Assets/Scenes/Boot.unity` as the normal Play entry. The final arena GUID, profile fingerprint and HEAD match the baseline. No Git writes were performed. [Manual guide](MILESTONE_30K3B_FINAL_POLISH_MANUAL_TEST_GUIDE.md) · [Changed-file inventory](MILESTONE_30K3B_FINAL_POLISH_FILES.txt)

## Deferred and next authorization

When 30K.3C is authorized, extend the current field-half sampler with roster-selected passers, shooters and keepers. Keep practice balls isolated from the live match. Film coach observation, then stage aquatic speeches, huddles, synchronized thrust and chants before formation cards and Q1. The standing deck huddle stays suppressed. Existing unresolved animation, hand contact, swimwear, arena, replay, gameplay and Android items remain in the plan.

The 30K.4 and 32 roadmap now records seven active athletes and eight configurable reserves per team, including one reserve goalkeeper, plus one coach per team. Plan shared rendering, lightweight seated poses, event-driven bench reactions and activation through authoritative eligibility. Research the current competition rules before building legal substitutions and entry or exit routes. No reserve prefabs, UI or bench simulation were added. [Roadmap and handoff](../plan.md)

## Suggested Git commit message

```text
30K.3B Feature the starting seven and correct competition-field entry

Frame every human-team starter during the formal lineup using the
evaluated head and chest of the existing roster cast. Keep the
opposition walkout, pennant exchange and moving team greetings.

Cut the long dry transit after the procession while keeping separate
bench approaches, entry clocks and destinations for both teams. Use
the existing water-side deck and marked field to stage both long-side
entries. Preserve the jump, sole-triggered splash and underwater
recovery, then spread swimmers across their own halves.

Record seven close-ups, the complete greeting contact count, both
team entries and the single Q1 pickup in the production Test Lab.
Keep developer visual and Android review pending and document the
configurable future reserve and bench system for 30K.4 and 32.
```

