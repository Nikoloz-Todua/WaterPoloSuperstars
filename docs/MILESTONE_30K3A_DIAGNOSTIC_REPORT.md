# Milestone 30K.3A diagnostic report

## Baseline and scope

HEAD was `002c9a10faabe4d390592836a284e109a153ef2b`. The two pre-existing untracked inputs were `SourceAssets/Coaches/WPS_Coach_001/Meshy_AI_Navy_Polo_Athletic_Outfit_20261129_texture_fbx/` and `docs/References/PrematchPresentation/`. Blender 5.2.3 LTS was reachable via live MCP and rendered in the separate background process. Unity used the pinned 6000.6.7f1 Editor with the existing render pipeline and Unity CLI 1.1.0. The first scene SHA-256 was `D56ACEEBF0923F53F70EB3D6B371D7B18FB2DB3AADFAC41F99A8547D51A6F2EF`. The production scene GUID is `5c4d3741df6b7f54e8cfd34d391d78d1`. The real profile baseline was SHA-256 `63D690AFA8C1A65A34B9DF8389754108312B9278B074E1B7725E78A7B1585299`.

## Visual exploration

| Local references | Findings applied |
| --- | --- |
| 1, 2 | Player faces and posture read at chest or eye height. Separate subjects with staggered depth and put the plate below faces. |
| 3 | Roster-card layout suggests later formation work. The existing starting sevens remain this milestone. |
| 4 | A medium front-side coach shot makes gaze, posture and kit visible against the venue. |
| 5, 6, 7 | Warm-up frames use closer action views and a moving foreground. Water polo warm-up waits for 30K.3C. |
| 8, 9 | Establish the seating volume and cut to the tunnel. Depth comes from a lit threshold, ceiling repetition and a back wall. |
| 10 | Use both teams and officials, with the competition pool in view and a stable formal stand. |
| 11 | Authentic team huddle is in water. The new timeline bypasses the prior deck huddle. |
| 12, 13 | A poolside coach uses small direction cues. The pennant pose and actual greeting contact require a dedicated physical exchange in 30K.3B. |

External references covered finals venue access, formal attendance roles and bench-based coach behavior. USA Water Polo check-in lineup guidance describes one specific procedure, not a universal entrance script. The coach bench posture and standing zone were used as presentation research. [World Aquatics finals venue](https://www.worldaquatics.com/videos/2665219/behind-the-scenes-of-a-water-polo-game-19th-fina-world-championships) · [USA Water Polo lineup guidance](https://usawaterpolo.org/sports/2021/12/20/safety-policies.aspx) · [World Aquatics captaincy example](https://www.worldaquatics.com/news/3044475/unique-captaincy-roles-in-aussie-sharks-water-polo-team) · [FINA officials manual](https://www.worldaquatics.com/sites/default/files/fina-water-polo-referees-manual-2019-2021-cleanjuly-2020_new.pdf)

## Findings and fixes during the session

- The first isolated coach angle let the live scoreboard obscure the head. Isolated Game View evidence uses the same production assets and pose controller with the Canvas hidden. The ordinary ceremony keeps all controls available.
- The mesh uses non-readable runtime storage. The first verification trace tried to read CPU triangle arrays. The final check uses submesh index counts and verifies 10,396 triangles. No Read/Write setting was changed.
- Early footage exposed the goalkeeper occluding the intended first featured player. Seeded field candidates now lead their corresponding lanes. The dedicated hold initially framed a coach through the athlete line. The two coaches now turn outboard during the formal lineup before the hold.
- Local lights and soft deck contacts improve clarity at the feet. Visible remaining details include bent coach wrists in some poses, slight pose stiffness, simple tunnel surfaces and the shared coach face. The captures are a first close-up art pass. They do not measure every foot contact or every potential camera occlusion.
- Exiting Play Mode during an active cut could destroy the dynamically batched shadow object before the director teardown. Disposal now checks the Unity object lifetime. The official Exit rerun returned to MainLobby without the cast, coaches or contact batch and the in-memory profile granted zero rewards.

## Limits and retained work

The production coach pose uses retargeted stand/walk and a bounded runtime arm cue. The walk to the outboard hold is visible. The final move to the assigned bench-side standing mark occurs on a presentation cut. A continuous bench transfer, folded-arm and hands-behind-back posing, varied hand articulation, more natural fabric, and more extensive shoe/deck contact tuning remain open. Live end and facility association uses the existing facility, with no full match or halftime device test in this pass.

Cap and body differences follow only the roster data and artwork presently available. There is no new competition anthem audio, choreography for official greetings, aquatic huddle, warm-up, animated supporters, next-milestone game mechanics or performance claim. The old reports retain the center exclusion and penalty fixtures, Press/Zone and reverse-end tactical probes, athlete body and gear work, ball release and reception details, keeper balance, net and water details, field rope physics, replay matrices and Android work. [30K.2 report](MILESTONE_30K2_FINAL_REPORT.md) · [Current plan and retained backlog](../plan.md)


Two first-pass Game View sizes were successfully rendered, but a test cleanup used relative indices for a Unity API expecting full list indices. The verification script now uses full indices. Four entries created by those probes were removed, preserving the selected Game View size. The retry captured both formats and left the list clean. Unity's existing generator package printed subscription status as informational diagnostics. The milestone used no generator services.
