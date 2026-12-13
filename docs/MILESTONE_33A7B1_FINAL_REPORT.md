# Milestone 33A.7B.1 final report

The production Quick Match arena now uses the **Aquatic Series** visual identity. The work started from human checkpoint `5da78f2e75757625bc69fea63f5e9efbfa617e18` with a clean working tree and Unity **6000.6.7f1**. The original `OlympicMatchArena` GUID is `5c4d3741df6b7f54e8cfd34d391d78d1`. Artistic approval remains with the developer.

## Architecture and design

- Existing advertising bays and both grandstand ribbons carry interlocking arcs, angular dividers, aquatic blues, and restrained sand accents. The deck contains selected Aquatic Series and ToduStudios plaques plus fictional Pelagic Equipment and Tideline Sport marks. The repeated nameplates are retired in the affected areas. An original URP shader moves the geometry slowly with the pause-aware presentation clock. Printed bench and entrance graphics use the same art with motion disabled.
- The two athlete galleries have steel-framed portals, divided circulation, modular soffits, diffusers, lower impact panels, ventilation slots and recessed rear service doors. Each entrance is approximately **6.2 m clear by 2.5 m high**. The corridor runs approximately **12.8 m** from the threshold to the rear wall. The furthest inward service fitting is over **1.1 m behind** the original X ±3.60 m, Z −43.00 m starting anchors. The production walkout, camera list, marks and deck heights retain their saved coordinates.
- Slip-resistant porcelain uses a repeating ~36 cm square texture with subtle grout and tone variation. Technical and bench zones use low-gloss rubber aggregate. Stainless drainage covers, edge joints, service cases and protective details give the deck readable boundaries. The seat anchors and bench access routes remain in their existing positions. Lightweight new shell backs and team-colored panels sit behind the current reserves. Both facility treatments follow the match's defended ends at halftime.
- The tier geometry and key pool lights retain the 33A.7B foundation. The pass adds warmer material accents to access and tunnel surfaces and changes the visual hierarchy through material contrast. The existing reflection rig is reused. No additional realtime lights or reflection cameras are needed. New loose deck fittings are presentation geometry.

## Competition operations

- Four seated, clothed staff work behind a narrower operations table. Period and possession operators each have a live timing display, the secretary has a static work screen, and the replay operator has a dedicated monitor. Keypads, a paper station, cables and monitor brackets use venue-scale geometry. Gaze and hand movement are offset by role and sampled at a bounded rate. The two active gameplay referees retain their original assignments.
- The replay monitor shows a field schematic, a moving ball marker and the current live or replay stage. During replay it consumes the existing replay director's playback position. This station is a schematic representation of the recording. It has no rendered video feed, review decision or rules authority.
- Two compact west-side platforms replace the large combined media boxes. Each has an operator, tripod, viewfinder, lens assembly, cable and bounded pan-and-tilt toward play. The south unit has the higher mount. They are decorative equipment, with the established gameplay and replay camera paths in use.
- Four housings behind the poolside barriers display large amber possession seconds and smaller period time. Two desk faces use the same data. The readout samples `PrototypeMatch.ShotClock.Remaining` and `Clock.DisplayRemaining` and uses the same ceiling rule as the HUD. Replay shows the held live timers with a replay indicator. The main time-and-score display continues to show the authoritative match. The 28-second clock and 18-second resets remain rules values.

## Spectators and rendering

The 6,142 occupied locations and 23 sectors carry through. Nearby geometry uses tailored shoulders and torsos, rounder head shapes, and more varied hairlines. The lower-cost crowd and all existing goal, save, near-miss, attack and replay cues are retained. Detailed crowd geometry is 640,814 triangles and the Low configuration is 265,360 before culling. Both levels retain the animated identity, operations facilities and physical timing units.

The new venue hierarchy has 91 renderers including six clothed skinned actors, about 41,274 vertices in its new static mesh filters, and zero lights, cameras, colliders or missing scripts. Reusable native assets and a common material pipeline avoid separate video textures and per-panel update scripts. Staff poses use inexpensive, staggered updates. No packages or source athlete replacements were required.

## Verification and performance

See the [Windows Editor results](Evidence/Milestone33A7B1/README.md). The normal Boot and Quick Match route used memory-only profiles for match fixtures. The profile and backup hashes matched during those checks. The full walkout exercised the real introductions, entry, warm-up, formations and opening possession, followed by return through the existing match exit. One physical goal exercised celebration and both advancing replay angles with live time held. Besides the normal live and pause checks, rendered timing was sampled at the centre restart. Both normal camera modes kept the selected athlete and pause button visible in the 16:9 and 20:9 Editor checks. The saved-scene audit found two original goal mouths at Z ±12.50 m, 3.00 × 0.90 m, with 1.00 m depth. Original actors, pool and rope physics, water and rules components were reviewed against the starting serialization.

The before and after Windows Editor samples use 90 advancing frames per live and wide view. They report frame time, Editor draw calls, visible triangle estimate and whole-frame managed allocations. These are Editor observations at the same nominal Game-view resolution. Natural actor and ball positions differ between runs. The candidate also has a prematch sample. The Editor frame samples showed the following ranges for this run.

| Camera | Baseline median / p95 | Candidate median / p95 | Draw calls before / after | Visible triangles before / after |
| --- | --- | --- | --- | --- |
| Live | 17.74 / 23.45 ms | 17.34 / 21.51 ms | 929 / 989 | 2.08M / 2.23M |
| Wide | 20.47 / 23.63 ms | 20.08 / 24.33 ms | 2,035 / 2,079 | 4.26M / 4.46M |

The visible counts rose about 7% in live play and 5% wide. These short Editor samples establish the cost direction for the scene content. A framerate improvement remains unconfirmed. Separate comparable GPU timing, device thermal and memory measurements were unavailable in this run. [Baseline numerical sample](Evidence/Milestone33A7B1/Before-Performance.txt) · [Candidate numerical sample](Evidence/Milestone33A7B1/After-Performance.txt)

The prior cyan athlete frame was used as a positive control. The same crop and color threshold found 2,819 cyan pixels there and zero in the sampled transition frames of the baseline and new venue. This was a finite High-to-Low switching test. The transient was not reproduced and its cause remains open. Existing URP quality asset selection and athlete material ownership were deliberately kept intact.

| Verification | Fresh result |
| --- | --- |
| Live clocks and graphics | Six faces matched at rendered samples in prematch, live play, pause, goal, replay and centre restart. Accelerated period endings verified halftime end reversal, bench identities and a zero period display at full time. |
| Match actions | Existing profile-safe action fixture passed four physical passes and six shots, charge variations, a fake-to-shot, staged legal stealing, a physical center pickup and backhand release. Practice Pool passed keyboard swim and sprint, touch simulation, shots, passing and re-entry. |
| Officiating and substitutions | Existing ordinary free throw, both physical corners, and a five-metre-origin penalty goal passed. A separate exclusion fixture checked eligibility, paused timing and the new clocks. Goalkeeper #8 replaced #13 through the original substitution flow and slot. Save and near-miss cues passed with the score held. |
| Build and saved Editor state | Strict C# compilation and 6 of 6 Edit Mode tests passed. Final active Console reported zero errors and warnings. Unity is stopped in saved Edit Mode with the production arena open and Boot configured as Play entry. No Git writes were performed. |

The older combined defense fixture stopped at its penalty-placement assertion. The current penalty fixture and a separate exclusion fixture passed. A legacy substitution fixture required a Test Lab entry, so the production goalkeeper-substitution fixture supplied the final evidence. An initial Quick Match launch immediately after asset work timed out in the Editor. Fresh Boot runs then loaded the production arena and passed. Coverage is focused on the existing paths exercised in the evidence, with no separate timeout phase in the saved match controller.

## Review limits

The mid and upper crowd still uses stylized simplified people. Staff movement is deliberately restrained, and it is not a full referee or bench-animation pass. Deck graphics use the existing scene reflection policy and do not generate a separate reflected video feed. Android and iOS performance, graphics-driver behavior and physical touch verification remain open. The opening sprint cinematic, detailed walk and hand animations, water refinements and athlete collection remain future work.

References for art and engine integration include the Unity craft art direction, lighting and visual scorecard guidance, the Pipeline play-mode loop, World Aquatics venue references and official competition regulations. Graphics are original and use the venue references for material and composition cues. [Paris Aquatics Centre](https://www.worldaquatics.com/competitions/paris-2024-venues-aquatics-centre) · [World Aquatics regulations](https://www.worldaquatics.com/rules/competition-regulations) · [Unity 6.6 render pipeline manager](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Rendering.RenderPipelineManager.html)

[Manual test guide](MILESTONE_33A7B1_MANUAL_TEST_GUIDE.md) · [Live handoff](MILESTONE_33A7B1_LIVE_HANDOFF.md) · [Changed-file manifest](MILESTONE_33A7B1_FILES.txt)
