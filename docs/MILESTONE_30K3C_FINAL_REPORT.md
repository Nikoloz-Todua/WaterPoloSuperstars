# Milestone 30K.3C final report

## Implemented

**Task A.** The cinematic cast stages separate drills within the two marked field halves. Each team has **five branded practice balls** by default, with a three-to-six Inspector range. One athlete keeps swimming, two work a short partner exchange, two shoot, a retriever pursues reserved loose balls, and the actual starting goalkeeper tracks the shot lane. Both coaches stay attached to their current team facilities. The human coach gets a stand-alone observation and instruction view.

Each practice object reuses the competition ball's mesh and materials. Its local water, held, flight and net states keep ownership separate from receiver and recovery reservations. Hand contact is swept against the evaluated receive or keeper palms. The approved throw solver supplies the actual release point. The trajectory helper handles gravity and the existing goalmouth geometry accepts genuine crossings. A low-speed keeper catch can become a return pass. Faster contact parries the ball. Water impacts use the existing pooled renderer. Shot readiness and actual ball or keeper events drive the close cuts. Live BallController, selection, replay, player stamina, score and rules receive no practice events.

**Task B.** Practice balls clear as both teams swim into independent in-water circles. Each cast captain addresses six teammates with a concise hand gesture and head movement. Listeners tread or nod on staggered phases. Each cheer reuses the existing neutral thrust Action, raises all seven swimmers, emits bounded individual splash cues and returns to eggbeater. The existing team identity supplies the chant event, team name and optional clip. The production clip fields remain empty. The ordinary arena crowd ambience remains available and no named voice line or lip-sync is claimed.

The two formation views reuse seven lightweight uGUI cards and bind each team in turn. The real attack direction orients the field. Current tactical roles determine placement, with a modest projected spacing allowance for readable cards. Cap, role, goalkeeper and captain indicators come from the cast. Catalog-linked names and existing overall ratings appear when available. A number tile fills the portrait area and the role name serves as the fallback label. Missing ratings are omitted. The catalog now exposes an optional portrait sprite. Team crest or monogram and color come from existing identity. Both sides have a staggered entry and clean exit.

The usual ceremony was **65.40 s** before this milestone. The configured stages and the measured 6.97 s gather-and-cheer yield about **90.37 s** in the production default. The former post-entry swim was shortened by **7.45 s**. The new montage adds 19.0 s and the formation hold adds 6.45 s across both teams. Group duration follows arrival geometry. Skip and tap-to-advance remain available.

## Research and design

American Water Polo's drill index includes pass-and-retrieve, passing on the move and shooting from a cross pass. That informed small concurrent stations and immediate recovery after misses. USA Water Polo describes goalkeeper prep built around reactive position, repeated fundamentals and leg-driven rise. That informed one incoming shot lane with physical parries and an occasional catch. Eggbeater research supports preserving active legs through the standing-height transitions. The supplied references 3–7 informed readable field graphics, coach framing and short training cuts, and reference 11 informed the compact aquatic circle. The huddle and chant are team presentation options. [American Water Polo coaching drills](https://americanwaterpolo.org/tip-of-the-week-offense/) · [USA Water Polo goalkeeper coaching](https://usawaterpolo.org/news/2020/9/16/general-covid-forces-goalie-coach-back-into-the-classroom-10-1-social-distanced-goalie-training-revelations.aspx) · [Eggbeater research](https://pmc.ncbi.nlm.nih.gov/articles/PMC4120455/) · [World Aquatics regulations index](https://www.worldaquatics.com/rules/competition-regulations) · [Developer reference set](References/PrematchPresentation/)

## Automatically verified

- Task A baseline passed with ten simultaneous practice balls, no sampled duplicate ownership and no out-of-half participants. Flight and stage time froze on pause. The final integrated run produced 13 loose collections, 27 passes, 19 passing catches, four shots, three valid keeper contacts including one catch, one valid practice goal and five loose-ball recoveries. The score and stopped clock remained unchanged. The final isolated practice fixture reproduced these counts in 2,158 presentation frames, including zero duplicate owners, zero out-of-half samples and a frozen active flight during pause.
- Both huddles had all seven starters, cast captains 1 and 3, a minimum final root spacing of 1.50 m and zero sampled out-of-half participants. The observed neutral root rise was about 42.5 cm. All seven rose past the measured threshold inside 0.086 s per team. Both chant events fired and all 14 thrust splash cues ran.
- The normal stage sequence from the production aquatic fixture showed seven unique cards per side, dismissed the cast and cards, restored the gameplay camera, and reached one official sprint and one physical opening pickup. Only the single authoritative BallController remained.
- Eight Skip Intro handler scenarios passed across pass flight, goalkeeper flight, coach, gathering, speech, thrust and the two card windows. Restart during practice flight cleared presentation state and started one sprint.
- Official Exit used an isolated memory profile from Boot. Both practice and formation exited to MainLobby without incrementing games, coins or gems. The formation fixture bound all seven names and ratings from the catalog. Both 1280 × 960 and 1560 × 720 passed the settled safe-area check with zero card overlaps.

## Rendered and inspected

[Practice montage](Evidence/Milestone30K3C/Practice-Montage.jpg) · [Aquatic cheer sequence](Evidence/Milestone30K3C/Aquatic-Cheer-Sequence.jpg)

- [Both practice halves](Evidence/Milestone30K3C/Warmup-Both-practice-halves.png), [water-level swim](Evidence/Milestone30K3C/Warmup-Water-level-freestyle.png), [collection and passing](Evidence/Milestone30K3C/Warmup-Collection-and-passing.png) and [completed catch](Evidence/Milestone30K3C/Warmup-First-Catches.png)
- [Shooter loading](Evidence/Milestone30K3C/Warmup-Shooter-on-the-ball.png), [flight near the keeper](Evidence/Milestone30K3C/Warmup-Goalkeeper-Trajectory.png), [keeper parry](Evidence/Milestone30K3C/Warmup-Goalkeeper-Parry.png), [practice goalmouth](Evidence/Milestone30K3C/Warmup-Practice-goalmouth.png) and [coach](Evidence/Milestone30K3C/Warmup-Coach-instruction.png)
- [Both teams gathering](Evidence/Milestone30K3C/Huddle-Both-Teams-Gathering.png), [captain speech](Evidence/Milestone30K3C/Huddle-Human-Captain.png), [group load](Evidence/Milestone30K3C/Huddle-Human-Load.png), [human thrust](Evidence/Milestone30K3C/Huddle-Human-Thrust.png), [opposition thrust](Evidence/Milestone30K3C/Huddle-Opponent-Thrust.png) and [recovery](Evidence/Milestone30K3C/Huddle-Recovery.png)
- [Human card entry](Evidence/Milestone30K3C/Formation-Human-Stagger-In.png), [human formation](Evidence/Milestone30K3C/Formation-Human.png), [opponent formation](Evidence/Milestone30K3C/Formation-Opponent.png) and [official match handoff](Evidence/Milestone30K3C/Official-Match-Handoff.png)
- [Catalog-bound formation at 1280 × 960](Evidence/Milestone30K3C/Formation-Catalog-1280x960.png) and [1560 × 720](Evidence/Milestone30K3C/Formation-Catalog-1560x720.png)

## Test Lab

- **Tools > Water Polo > Test Lab > Professional Warmup > Multi-Ball Warmup Overview**
- **Tools > Water Polo > Test Lab > Professional Warmup > Passing Shooting and Goalkeeper Practice**
- **Tools > Water Polo > Test Lab > Team Huddles and Formation > In-Water Team Gathering and Aquatic Cheer**
- **Tools > Water Polo > Test Lab > Team Huddles and Formation > Human Starting-Seven Formation**
- **Tools > Water Polo > Test Lab > Team Huddles and Formation > Opponent Starting-Seven Formation**
- **Tools > Water Polo > Test Lab > Team Huddles and Formation > Complete Professional Prematch**

## Limits, review and continuation

The developer accepted the 30K.3B presentation as the baseline and previously rejected the deck huddle. This milestone's visual approval is pending personal review. The current warm-up uses direct shot placement and speed variants. A practice skip-shot drill, contact between loose balls and simulated net deformation are outside this implementation. The frame response exists, with no observed frame strike in the focused verification. The keeper catch was verified through physical contact and ownership, and rendered evidence shows the parry. The handoff test starts with actual pool entry in the production fixture. Unrelated live shot, keeper and center suites, physical keyboard, Android and broader replay verification were not repeated. Existing head, hand, clothing, walk and swim polish belongs to the dedicated pre-release review.

No Blender source needed modifying. The existing editable aquatic Actions remain intact. Team-name audio, individual portraits, continuous coach travel and the other prior defects remain open. The next authorized milestone, when requested, should research current competition eligibility and then stage the configurable seven active plus eight reserves per team, including a reserve goalkeeper. Keep substitutions and exclusions in the authoritative roster and match systems. Add lightweight seated presentation, reactions and legal movement only when scoped. Preserve the pre-release animation and device review. [Technical architecture](COMPLETE_PREMATCH_CINEMATIC_ARCHITECTURE.md) · [Manual guide](MILESTONE_30K3C_MANUAL_TEST_GUIDE.md) · [Diagnostics](MILESTONE_30K3C_DIAGNOSTIC_REPORT.md)

## Preserved state

Started clean at `fbbdeeb0ec6b1eedc39c182e7db53e322e2fcbb1`. Unity 6000.6.7f1 compiled successfully. Final Console had zero current errors and warnings after the official Exit rerun. OlympicMatchArena stayed saved and in Edit Mode with `Assets/Scenes/Boot.unity` as normal Play entry. The arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and profile SHA-256 `22123ED00F28425DC7644B0982B6F3E4AC8D4204B8384B485432A2723297BB94` matched their baselines. No Git writes were performed. [Exact changed-file inventory](MILESTONE_30K3C_FILES.txt)

## Suggested Git commit message

```text
30K.3C Complete the aquatic pre-match presentation

Run five branded practice balls per team with local reservations,
swept pickup and receiving, physical release, keeper contact and
practice goal crossing. Keep the live ball, rules, score and clock
under the existing authority. Add trackable warm-up and coach shots.

Gather both starting sevens in the water, use their cast captains
for gestures, and reuse the neutral thrust for synchronized cheers.
Expose optional team audio and show animated roster-based formation
cards with real catalog data and cap-number fallbacks.

Verify practice, pause, cancel, official Exit, both card layouts
and one physical Q1 opening. Document the remaining voice, portrait,
device and animation review work and retain the reserve-bench roadmap.
```

