# Milestone 30K.4A final report

## Task A — Reserve roster and populated benches

OlympicMatchArena now presents fifteen athletes per side by default. The fourteen existing starters remain the only active swimmer slots, with six field players and one goalkeeper on each side. Seven field reserves and one goalkeeper occupy eight of each facility's nine existing reserve chairs. The two coach seats, both professional coaches and both referees remain in the arena. Per-team reserve role counts can be configured on `Poolside reserve benches`. The smaller configuration test produced four Blue and two White reserves, including the single configured keeper, while retaining fourteen active slots and one ball.

The default isolated official profile had nine owned athletes and a selected starting seven. Its Blue bench used two owned catalog athletes, Alex Foam `Blue/catalog/wp_009` as goalkeeper at cap 8 and Kian Harbor `Blue/catalog/wp_008` as a field reserve at cap 6. Six Blue guests filled the other chairs. The unowned opponent used five existing prototype catalog choices, including its team-scoped Alex Foam record at cap 8, and three guests. In the direct arena fixture, both sides used five catalog templates and three guests each. The visible default uses team-scoped stable IDs and unique cap numbers within each side. Guests have no rating, collection ownership, economy effects or fabricated match statistics. The common face remains the production face. [Roster and appearance architecture](PROFESSIONAL_RESERVE_ROSTER_ARCHITECTURE.md)

Reserves attach at the original named floor anchors. The chair top is approximately 0.48 m above the rubber platform and adjacent centres are 0.78 m apart. Existing kit sources provide field and keeper cap materials, briefs and skin. Independent idle poses and phases vary the line. The representative seated pelvis sat about 0.56 m above the floor, with the ankle joint 0.087 m above it. Inspected frames show soles resting on the platform and a controlled forward load, extension, gesture and return to the same chair. The pelvis moved roughly 0.37 m vertically and 0.45 m forward during the stand. Fingers, wrist contacts, a few shoulders and close-up shadows still need the animation polish pass. Reserves start seated and stay outside the seven-player formal procession, jump, practice, huddle, formation and sprint. At accelerated halftime the Blue actors moved from the south facility to the north with one end switch. Sixteen actors remained after the swap.

### Editable animation inventory

The separate editable source is `SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_ReserveBench_001.blend`. Source authoring uses `Tools/Art/AuthorReserveBench.py` and the unchanged 66-bone ceremony rig. Each Action below is imported as a Humanoid FBX of the same name under `Assets/Resources/BenchMotion/`. The production Avatar, modular equipment and texture assets are shared.

| Blender Action and Unity FBX stem | Purpose |
| --- | --- |
| `Bench_Seated_Relaxed` | Seated breathing and observation |
| `Bench_Seated_Focused` | Forward focus and lower hand placement |
| `Bench_Seated_Attentive` | Upright observation |
| `Bench_Seated_Posture_Adjust` | Weight and hand adjustment |
| `Bench_Seated_Clap` | Applause from the assigned chair |
| `Bench_StandUp` | Forward transfer and leg extension |
| `Bench_Stand_Cheer` | Brief raised-arm response while standing |
| `Bench_SitDown` | Controlled lowering to the original chair |
| `Bench_Disappointed` | Restrained head and trunk response |

### Rendering and animation cost

The current equipped model is 15,738 triangles, above the previously documented estimate. Sixteen bench copies total 251,808 source triangles if all render at once, 64 skinned renderers and 16 Animators. The copies use four unique meshes, eleven existing material references including the two kit and keeper combinations, and no new per-reserve material instances or texture files. One property block selects each cap number. An upper bound of 30 Hz and a camera-frustum test limit manual pose evaluations. The bench contains zero reserve colliders, swimmer motors, ball interactions, tactical AI and selection components. Reuse of the rig preserves its animation cost in close-ups.

A same-view Windows Editor sample used two runs of 100 frames, with no vsync cap. Median total frame interval was 7.69 ms with reserves enabled and 6.56 ms with that presentation disabled. This is a short close bench view on the full arena and includes scene/render frame time. Visibility, camera angle and Editor scheduling affect the result. No Android frame-time or thermal conclusion was measured.

## Task B — Confirmed goal reactions and perspective formation

`PrototypeMatch` publishes the confirmed crossing with the match GUID, distinct shot ID, scoring team, score margin and decisive late flag. The presenter deduplicates by match and increasing shot ID. Score-side reserves sit and clap or stand and celebrate with independent arrival times. The conceding bench uses controlled forward poses and head drops. The two existing coaches react with applause or a restrained downward gesture and return to their established observation poses. The camera cut fits within the original celebration time and the existing camera, replay, Skip and centre-restart paths. Bench recovery can finish during replay or centre restart. Replay uses its existing recorded ball and active swimmers, so a bench visible in the background can reflect its current pose. [Reaction, cutaway and replay architecture](REACTIVE_TEAM_BENCHES_AND_COACH_REACTIONS.md)

The seven role-bound cards for each team now stand in world space above the pool. The camera looks about 27° below horizontal from behind the currently defended goal, with a small lateral offset and drift. The nearest card measured roughly 1.81 times the screen height of the farthest. Cards use original beveled shields, team identity, number, tactical role and keeper/captain treatment. They display authentic names, ratings and portraits if bound and available. The official sandbox rendered seven names and seven ratings with cap fallbacks. The unbound opponent used role names and cap numbers. Both views retain the pool and stadium depth. The established title, pause, advance and skip controls remain on the safe-area overlay. [Formation implementation](PREMIUM_WORLD_SPACE_FORMATION_PRESENTATION.md)

## Research

The current November 2026 World Aquatics Part Six match start list has seven to fourteen players, with a maximum of twelve field players and two designated goalkeepers, subject to event exceptions. The regulations generally keep substitutes seated near their team during play and specify authorized re-entry and flying substitution routes. World Aquatics Masters specifies seven to fifteen. Paris 2024 had twelve match players with one alternate. USA Water Polo publishes fifteen for national and regional event rosters and twenty for sanctioned events. Fifteen is this game's configurable presentation target. Brief rises during a confirmed-goal stoppage are a presentation choice. [World Aquatics regulations](https://www.worldaquatics.com/rules/competition-regulations) · [Paris 2024 format](https://www.worldaquatics.com/competitions/paris-2024-water-polo-info) · [USA Water Polo event roster limits](https://usawaterpolo.org/sports/2018/12/18/clubs.aspx)

Inspected the thirteen supplied screenshots and used reference 3 for receding card scale and stadium depth, reference 4 for coach framing and reference 12 for water polo deck conduct. World Aquatics coverage informed restrained applause and the difference between ordinary bench behavior and end-of-match celebrations. EA's published NHL 25 presentation example informed short coach cutaways. All game card geometry and assets remain original to Water Polo Superstars. [Water polo final coverage](https://www.worldaquatics.com/news/4321905/spain-regain-worlds-best-mens-water-polo-crown) · [EA SPORTS presentation reference](https://www.ea.com/games/nhl/nhl-25/news/nhl-25-grudgematch-deep-dive)

## Automatically verified in the Windows Editor

- Direct arena ran with seven active swimmers and eight reserves per team, one reserve keeper per team, both coaches and one official ball. All sixteen cap atlas selections matched their record and all positions matched a reserve anchor in the correct facility. Smaller configuration, pause-aware time, Restart, accelerated halftime ownership and official Exit through MainLobby were exercised in focused fixtures.
- A natural approximately 92-second pre-match run reached one physical practice goal and zero confirmed goals or bench reactions. The official score and clock stayed unchanged during practice. It continued into one Q1 sprint and opening pickup, with sixteen reserves and fourteen active slots.
- Physical Blue and White goal fixtures confirmed 1–0 and 0–1 separately. Both produced one bench observation, froze on Pause, entered replay without a second observation, and restored the camera and centre restart after virtual Backspace input. Goal-specific testing stopped during the first quarter.
- All seven planes were vertical and tied to the correct starting side. The rendered official Blue card layouts stayed inside the safe area with zero bounds overlaps at 894 × 463, 1280 × 960 and 1560 × 720. The opposing orientation was checked at 894 × 463. The custom graphics had CanvasRenderers. A virtual mouse clicked the real Skip Intro control. World-card cleanup, Q1 start, active pickup, selection, pass release and official Exit passed. The same isolated fixture confirmed reserve actors provide neither a selectable identity nor a pass target.
- The repeat-safe setup command refreshed the saved arena links twice and kept a single bench controller and the existing configuration. Official progression checks used an in-memory repository. [Verification entry points](../Tools/Verification/Milestone30K4AVerification.cs) · [Diagnostic report](MILESTONE_30K4A_DIAGNOSTIC_REPORT.md)

## Rendered and inspected

| Game View evidence | Coverage |
| --- | --- |
| [Bench-Human.png](Evidence/Milestone30K4A/Bench-Human.png), [Bench-Opponent.png](Evidence/Milestone30K4A/Bench-Opponent.png) | Both populated facilities and coaches |
| [Bench-Closeups.jpg](Evidence/Milestone30K4A/Bench-Closeups.jpg) | Both reserve keepers, chair fit, planted feet and variation |
| [Bench-Transitions.jpg](Evidence/Milestone30K4A/Bench-Transitions.jpg) | Seated, forward load, stand, gesture and controlled return |
| [Goal-Reactions.jpg](Evidence/Milestone30K4A/Goal-Reactions.jpg) | Scoring and conceding sides, coach applause, recovery and production cutaways |
| [Formation-Catalog-1560x720.png](Evidence/Milestone30K4A/Formation-Catalog-1560x720.png), [Formation-Catalog-1280x960.png](Evidence/Milestone30K4A/Formation-Catalog-1280x960.png), [Formation-Opponent.png](Evidence/Milestone30K4A/Formation-Opponent.png) | Upright seven-card views, actual bindings, orientation and depth |

Use **Tools > Water Polo > Test Lab > Reserve Athletes and Benches** for the twelve bench fixtures. The full menu labels are in the manual guide. The same guide lists the existing **Tools > Water Polo > Test Lab > Team Huddles and Formation** entries. [Manual Test Lab review](MILESTONE_30K4A_MANUAL_TEST_GUIDE.md)

## Partial, deferred and developer acceptance

Legacy provisional replacement paths still exist. Professional exclusion signals, exclusion and substitution journeys, fly-in and re-entry authority, reserve preparation and return, goalkeeper substitution, statistics continuity and substitution HUD work are outside this milestone. Bench replay recording, Android testing, physical keyboard testing, distinct faces and final animation quality remain pending. The existing presentation allows a small desk to obscure an edge of some wide bench compositions. The roster may reuse a prototype catalog template between teams, while each resulting match identity stays unique.

The developer personally accepted the 30K.3C checkpoint for continuation and rejected its flat overhead formation graphics. Developer acceptance for the new 30K.4A visuals remains pending. The Editor evidence supports review of the implementation. It covers focused paths and does not substitute for the mandatory pre-release art and animation pass.

Preserve unresolved walking and standing motion, foot planting, hand and finger deformation, swimwear fitting, coach deformation, continuous coach bench travel and tunnel detail. Preserve lateral fake refinement, palm-to-ball contact, neutral possession and rotation, left-hand catching, receiving-hand transfers, goalkeeper and penalty balancing, centre exclusion and penalty verification, Press/Zone switching, reverse-end tactics, live contact high-fives, net clipping, water effects, deck rebound, keyboard review, spoken chants, pacing, physical ropes, authorized underwater crossing, comprehensive replays, Android testing and general optimization.

## Editor and preservation

- Start and end HEAD `34fec73cdf6b45f2940b2ecd7b1c479e9f745df3`. The pre-existing Blue and White briefs changes are outside the implementation inventory. `old-plan.md` was untouched. No Git writes were performed.
- Arena GUID before and after `5c4d3741df6b7f54e8cfd34d391d78d1`. Real `profile-v1.json` SHA-256 before and after `06064A56EA407566697877B003BD4BE88C508F5A10F4A088B67D71928A2D9933`.
- Unity `6000.6.7f1` compiled successfully. Final Editor is stopped in saved OlympicMatchArena in Edit Mode, with `Assets/Scenes/Boot.unity` as Play entry. Final Console contained zero current errors and zero warnings. [Exact changed-file inventory](MILESTONE_30K4A_FILES.txt) · [Live handoff](MILESTONE_30K4A_LIVE_HANDOFF.md)

## Continuation when 30K.4B is authorized

1. Read `plan.md`, this report and the current World Aquatics Part Six §§ 2.5 and 10 and relevant competition exceptions.
2. Open saved OlympicMatchArena and reproduce the existing centre exclusion and penalty fixtures. Inspect `MatchRules.Substitutions.cs`, `MatchRules`, `PeriodSprintOff`, `VenueTeamFacility` and the referee presentation before adjusting authorities.
3. Define exclusion signals, the actual waiting/re-entry route, timing and legal authorization on `PrototypeMatch` and `MatchRules`. Verify temporary and permanent cases, third personal fouls and man-up/down shape on both ends. Keep the reserve actor and seat records available for the later 30K.4C route. [Current World Aquatics regulations](https://www.worldaquatics.com/rules/competition-regulations)
