# Milestone 30K.3A final report

The saved production arena now has two Humanoid coaches, a local tunnel fitout, close athlete and coach cameras, role-based casting and an animated matchup graphic. The normal 31.4-second introduction reached one physical Q1 sprint pickup in the Windows Editor. Developer visual acceptance is pending.

## Implemented

**Task A.** Both coaches share the supplied body and face, with a navy and a cool slate polo. The independent coach rig preserves 10,396 triangles and a 1.820 m bind height. Unity validated both Humanoid instances. The three shared 2K runtime textures carry albedo and polo mask, normal, and metallic with inverse-roughness smoothness. The project deck stand and walk Actions retarget to the coach. The coach controller adds ball tracking and a short direction cue, follows the respective entrance lane and reuses the same actors beside the matching poolside facilities. The coach shot features the human-controlled team's staff. [Exact source and production paths, appearance and pose inventory](PROFESSIONAL_COACHES_AND_TEAM_PRESENTATION.md)

**Task B.** Seven timed stages include a 6.75-second stadium opening with wide, pool-level and threshold shots. The subsequent sequence covers the head-on lead, three-quarter arrival, opponent arrival, both teams at the marks, the human captain, full lineup, existing exchange, human coach, starting sevens and the current sprint transition. The saved data asset controls ten camera shots. The original exchange, live starters, refs and sprint use their existing authorities. The two-lane tunnel trim, localized lights and batched sole contacts operate in the ceremony. A tuned route, independent stride and stand phases and bounded gaze create visible changes across the advancing Game View frames. The safe-area plate reads the team names and marks, with official division and round when present. [Shot timing and setup](CINEMATIC_PREMATCH_STADIUM_AND_WALKOUT.md)

Casting resolves each lineup from the current occupied roster slots and camera allegiance from the live human-team identity. The eligible centre-forward remains captain under the current policy and the goalkeeper remains a distinct role. The two seed fixtures select different leading athletes without changing authored scene references. Profiles and appearance data are consumed through their existing paths. [Casting contract](DYNAMIC_ROSTER_BASED_CINEMATIC_CASTING.md)

## Automatically verified in the Windows Editor

| Check | Result |
| --- | --- |
| Model, rig and ownership | Two valid coach avatars, 10,396 triangles per instance, zero staff colliders and fourteen fixed athlete roster entries. |
| Natural ceremony | All ten shots advanced, Q1 clock and input stayed gated, game view restored to the selected Sideline Broadcast and one sprint plus one pickup occurred. |
| Input and cleanup | Pointer pause and resume froze the camera and staff. Enter and empty-space click advanced one stage. Pointer and keyboard skip from stadium, walkout and lineup led to one sprint per fresh run. Confirmed restart cleaned the ceremony. Canceled restart kept the paused stage. |
| Matchup and bounds | Windows Game View rendered at the normal landscape size, 1280 × 960 and 1560 × 720. The plate and Skip were within the Editor safe area. The plate has a CanvasRenderer and leaves pointer input to the existing overlay. |
| Official profile and Exit | Boot opened MainLobby. The in-memory Division 1, Match 1 used its collection lineup and displayed the same official metadata. Confirming Exit during the walkout returned to MainLobby. The coaches, copied cast and deck contacts were released. No result or reward was applied. |
| Alternate selection | Direct seed zero featured `prototype-blue-2`. The alternate Test Lab run featured `prototype-blue-4` in the same production scene. |
| Prior center gameplay | The isolated 30K.2 Double-Center Attack fixture retained two distinct defender assignments, 3.00 m attacker spacing and correctly cleared the temporary roles on the shot. |

## Rendered and inspected

All evidence is under `docs/Evidence/Milestone30K3A/`. The PNGs show actual advancing production Game View frames. The source contact sheet shows the downloaded, textured coach before binding.

| What to inspect | Evidence |
| --- | --- |
| Coach source, standing and avatars | [Blender source angles](Evidence/Milestone30K3A/Blender-Source-Coach.jpg), [front at Blue facility](Evidence/Milestone30K3A/Coach-Front-Poolside.png), [side](Evidence/Milestone30K3A/Coach-Side.png), [rear](Evidence/Milestone30K3A/Coach-Rear.png), [White facility](Evidence/Milestone30K3A/Coach-Alternate-Poolside.png) |
| Coach motion and kit | [Advancing walking frames](Evidence/Milestone30K3A/Coach-Walking-Sequence.jpg), [instruction](Evidence/Milestone30K3A/Coach-Instruction.png), [both uniforms](Evidence/Milestone30K3A/Coach-Uniform-Comparison.png), [production coach shot](Evidence/Milestone30K3A/15-Coach-Cue.png) |
| Stadium and tunnel | [Establishing view](Evidence/Milestone30K3A/01-Stadium.png), [pool level](Evidence/Milestone30K3A/02-Pool-Level.png), [threshold](Evidence/Milestone30K3A/03-Tunnel.png) |
| Athlete walkout and lineup | [Advancing arrival frames](Evidence/Milestone30K3A/Athlete-Walkout-Sequence.jpg), [opponent](Evidence/Milestone30K3A/10-Opponent.png), [captain](Evidence/Milestone30K3A/12-Captain-And-Lineup.png), [both teams and officials](Evidence/Milestone30K3A/13-Lineup-And-Officials.png) |
| Matchup and live transition | [Official matchup](Evidence/Milestone30K3A/20-Official-Matchup.png), [4:3](Evidence/Milestone30K3A/Matchup-1280x960.png), [wide](Evidence/Milestone30K3A/Matchup-1560x720.png), [camera return](Evidence/Milestone30K3A/17-Transition.png), [sprint setup](Evidence/Milestone30K3A/18-Q1-Sprint.png), [live possession](Evidence/Milestone30K3A/19-Live-Gameplay.png) |

## Partial, deferred and acceptance status

The club has one supplied coach face. The hands are palm-weighted, and some wrist, cloth and foot-contact details merit direct art review. Folded-arm and hands-behind-back variants remain open. The arriving coaches visibly walk out and take the lineup-side marks. They relocate to their facilities during the cut to gameplay. The full bench route and live halftime swap were not followed over a full match. Editor landscape simulation cannot establish Android system-safe-area behavior or performance. Full replay coverage, broader rule fixtures, live halftime facility review and Android remain open.

Early probes exposed coach and keeper occlusion, an inaccurate test accessor for the non-readable mesh and one scene-unload shadow lifetime exception. These were addressed and the affected short checks were rerun. Temporary setup output, diagnostic findings and the 13 reference-image findings are recorded separately. [Diagnostic report](MILESTONE_30K3A_DIAGNOSTIC_REPORT.md)

The developer personally accepts the preceding 30K.2 center behavior for now and rejected the former standing deck huddle. The new sequence bypasses it. The upcoming aquatic sequence, physical captain and team greetings, and exclusions and bench work remain deferred. No 30K.3A shot or motion has personal developer approval recorded.

## Handoff

Review **Tools > Water Polo > Test Lab > Prematch Presentation > Full Current Prematch Presentation** and **Tools > Water Polo > Test Lab > Coaches > Coach Professional Walking**. The dedicated guide enumerates all fixture paths and controls. With explicit authorization for 30K.3B, start from the existing captain exchange and staff-independent cast. Replace the physical pennant and greeting interactions, then stage pool entry, real water contact, underwater movement and resurfacing, keeping the existing restart and sprint authority. [Manual guide](MILESTONE_30K3A_MANUAL_TEST_GUIDE.md) · [Live handoff](MILESTONE_30K3A_LIVE_HANDOFF.md) · [File inventory](MILESTONE_30K3A_FILES.txt)


## Final project state

| Item | Result |
| --- | --- |
| Unity | 6000.6.7f1 (b22767f04f04). Final compilation succeeded. The current Console reported zero errors and zero warnings. |
| Arena GUID | `5c4d3741df6b7f54e8cfd34d391d78d1` before and after. |
| Scene serialization | Final SHA-256 `8CD30D7AB97CE5CB18EAB7F5EE8D167B35D6E227648F91C71C6C21C35B74531C`. Reapplying both setup menus produced identical saved scene bytes. |
| Real profile | SHA-256 before and after `63D690AFA8C1A65A34B9DF8389754108312B9278B074E1B7725E78A7B1585299`. |
| Editor startup | Saved OlympicMatchArena in Edit Mode, with `Assets/Scenes/Boot.unity` as normal Play entry. |
| Git | HEAD remains `002c9a10faabe4d390592836a284e109a153ef2b`. No stage, commit, push or other Git writes. |
| Existing local inputs | The pre-existing coach download and 13 references remain as originally provided. Neither is in runtime builds. |

Unity CLI command usage was checked against the Unity skill's `common-workflows.md`, `playmode-verification-loop.md` and the Unity Pipeline skill. Advancing captures and stage timing used `script run` for asynchronous probes. Prior probe errors remain listed in diagnostics.
