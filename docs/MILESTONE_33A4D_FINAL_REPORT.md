# Milestone 33A.4D final report

## Starting checkpoint and preservation

Started on `main` at `cd5102f7859b884d2dcdb3ea1cbb53a476010530`. This commit includes both 33A.4B and 33A.4C. A read-only remote query found the same commit at `origin/main`. The initial working tree showed one local TextMesh Pro fallback font asset modification and zero nonignored untracked files. Unity subsequently refreshed the dynamic fallback asset and the initial diff dropped out of status. The milestone contains no intentional font asset edit.

The arena retains GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. Boot, MainLobby, the Android build profile, ProjectSettings, original Meshy source, remaining athlete source collection, editable 33A.4C Blender file, and production animation Actions were preserved. Blender MCP opened the body and motion libraries for inspection and found the editable armature and the retained normal and sprint Actions. No source models were batch processed. There were no purchases, new recovery copies or Git writes.

## Production integration

The authoritative asset is `Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab`, moved with GUID `a5a7f291dadfc4d4fb8f141992795d96` from the 33A.4C prefab. It holds the body-specific 66-bone Avatar from `StudioAthleteArticulation.fbx`, 53 body blend shapes, fitted cap, shared number atlas, integrated garment and anatomical hand and leg components. The shared controller uses the approved `StudioHeadUpFreestyle` and `StudioSprintFreestyle` Humanoid clips. The production arena adds its existing visual driver on each instance. [Asset and authority map](PRODUCTION_ATHLETE_ARCHITECTURE.md)

- Saved and verified six fields and one goalkeeper on each side. The twelve field players and two keepers use the shared body, Avatar, stroke controller and evaluated grip. The approved visual offset follows each original motor. The actual scene retains the roster, player attributes, selection, goalkeeper roles, possession and collision authorities.
- Blue and White fields keep their kit colors and both keepers wear red caps. The integrated garment uses one masked skin surface. Correct cap cells were checked on all active slots. A close-up exposed reversed digits on the fitting, and the shared binding now corrects the horizontal UV sample. Render-only copies preserve this orientation when their number changes.
- All sixteen reserve bodies, including the two reserve keepers, resolve to the same mesh. The existing bench presentation supplies seated, rise and reaction motion. The actors sample fitted deformation with their pose. Coaches and officials retain their own models. [Reserve bench](Evidence/Milestone33A4D/Reserve-Benches.png)
- All fourteen prematch cast actors resolve to the same body and no cast actor owns live gameplay. Shared cast creation covers the tunnel, lineups, greetings, close-ups, warm-up and physical exchange choreography. The first lineup visual check exposed excessive darkness on the integrated shader and washed-out indexed cap colors. Ceremony-only fill and preserved material overrides corrected those regressions. [Lineup](Evidence/Milestone33A4D/Prematch-Lineup.png)
- The Studio uses the exact same body, Avatar and shared art, with a separate PlayableGraph and local kit state. Normal Editor Play reaches Boot and MainLobby. **Play > Quick Match** opens the saved arena directly. No manual mounting step is needed. [Boot](Evidence/Milestone33A4D/Boot.png) · [MainLobby](Evidence/Milestone33A4D/Boot-to-MainLobby.png) · [Studio](Evidence/Milestone33A4D/Athlete-Studio.png) · [Quick Match launch](Evidence/Milestone33A4D/Play-Quick-Match.png)

## Fresh Windows verification

| Area | Observed result |
| --- | --- |
| Normal match | Pointer navigation into Studio and Quick Match, natural lineup, pointer Skip Intro, live C switching and ordinary gameplay passed. Four periods completed through the clock authority with accelerated clocks, one halftime reversal, an in-memory receipt, and pointer return from the result page to MainLobby. |
| Movement and ball | Upright tread, swimming, sprint transitions, 90° turn, automatic physical pickup, sprint dribble and gather passed. Charged grip and physical release-origin deltas measured 0.0000 m in the focused case. Physical passing, lateral fake and swept steal passed. |
| Defense and keeper | The tested manual block reached full pose weight, preserved the opponent's ownership and recovered to tread. An opposing keeper made a physical high deflection. Both keeper instances and red caps passed the production roster check. |
| Center and penalty | Rear center contact approached to 0.78 m without a whistle. A separate missed-advantage check used a real foul, awarded the delayed penalty after the wide shot, and resolved #3's penalty in physical flight. |
| Warm-up | Ten practice balls maximum, 27 passes, 19 catches, 4 shots, 3 saves and 1 warm-up goal. No duplicate possession or out-of-region cases in the sampled run. Pause held the practice ball, and cleanup handed off to a single opening sprint. The fitted ceremony thrust rose 0.452 m and recovered. |
| Substitutions and exclusions | A manual flying swap admitted Blue #6 for #1 after a measured 0.055 m palm gap. Blue #3 received a physical 18-second hold sanction, passed under the rope, reached the external gate and returned after time served. Pause and command eligibility passed. Reserve keeper #8 replaced #13 in the original goalkeeper slot. A third personal foul permanently disqualified #3 and admitted #6 through mandatory replacement. |
| Studio controls | All 16 movements, camera controls, pause and replay, kit, cap and cleanup passed. A 2340 × 1080 simulated safe-area run checked 51 controls for bounds, overlap, CanvasRenderers and text overflow. |
| Goal and replay | The staged physical shot scored once. Both replay angles used all 14 fitted render actors and sampled body shapes without advancing the match clock. The 3.23-second captured clip used a 5,873,352-byte bounded replay history. Skip returned to the centre restart. |

[Post-cleanup runtime results](Evidence/Milestone33A4D/Production-Regression.txt) · [Full match and frame timings](Evidence/Milestone33A4D/Boot-Quick-Match-verification.txt) · [Movement](Evidence/Milestone33A4D/Production-live-swim.txt) · [Possession](Evidence/Milestone33A4D/Production-Possession.png) · [Keeper contact](Evidence/Milestone33A4D/Live-Keeper-Elevation.png) · [Substitution](Evidence/Milestone33A4D/Substitution/Flying-hand-contact-validated.jpg) · [Replay](Evidence/Milestone33A4D/Replay/Replay-Sideline.png)

The accelerated match exercised the four normal period openings and the result transaction. The separate scenario checks supplied gameplay and presentation coverage. The tests did not replay every outcome, substitution variant, body contact, bench reaction, or camera cut.

## Cleanup

| Inventory | Before | After |
| --- | ---: | ---: |
| Tracked Unity scenes | 31 | 5 |
| Enabled build scenes | 3 | 3 |
| Unity-visible scenes including the five pre-existing ignored local recovery scenes | 36 | 10 |
| Unique Water Polo commands | 295 | 28 |

Deleted 26 scenes, 7 obsolete prefabs, 9 generated character FBXs, 12 obsolete PNGs, 17 materials, 11 supporting assets and 8 scripts. The exact manifest contains 178 paths including Unity metadata. The deleted tracked files accounted for 134,699,726 bytes at HEAD, including 134,631,246 bytes under Assets. Including the arena reserialization and newly added project assets, the matching working-tree Assets footprint decreased by about 135.1 MB. The moved production prefab and its metadata are excluded from deletion totals. Git history remains the historical recovery mechanism. [Deleted files and sizes](MILESTONE_33A4D_DELETED_FILES.txt)

Unity dependency inspection covered 1,340 asset paths before deletion. It followed direct dependencies, checked inbound links from retained assets and separately checked the enabled production scenes' full dependency closure. Runtime resource calls, build and template paths, editor asset paths, and current fixture entry points were inspected. Twenty-six old tracked scenes had no remaining protected consumers. The retained five tracked scenes are Boot, MainLobby, OlympicMatchArena, WaterVisualTest and the Unity project template SampleScene. The ignored local Unity recovery copies were already present and preserve their linked legacy equipment. The older numbered animation controller sources, source Avatar, cap atlas and shared data maps remain where the current assets require them. [Retained dependencies](Evidence/Milestone33A4D/Cleanup-Retained-Dependencies.txt) · [Production closure](Evidence/Milestone33A4D/Production-Asset-Dependencies.txt)

Removed the Animated Athletes, Legacy Prototype Tools, obsolete Arena and Athletes apply/restore menus, historical comparison launchers, and duplicated Test Lab entries. The exact five-group menu and retained shortcuts are in the current guide. All retained athlete scenarios run in the saved arena with the fitted athlete. Older reports and their visual history remain in the repository. [Current menu and verifier commands](CURRENT_DEVELOPMENT_TOOLS.md) · [Before](Evidence/Milestone33A4D/Menu-Before.txt) · [After](Evidence/Milestone33A4D/Menu-After.txt)

## Performance

Unity 6000.6.7f1 Windows Editor at 1779 × 1030. Each timing case used 120 advancing frames. The two coaches and two officials were part of the arena environment. Bench geometry was present alongside the roster, with bench pose evaluation rate-limited and primarily sampled when visible. The reported texture bytes are unique references per group, counted once for that group.

| Context | Geometry | Skinned renderers | Shared materials | Frame interval median / p95 / max | Animation CPU median / p95 | Correctives median / p95 |
| --- | ---: | ---: | ---: | --- | --- | --- |
| Athlete Studio | 16,132 triangles | 3 | 4 | 1.93 / 2.42 / 69.38 ms | 58.9 / 71.5 µs | 4.3 / 4.9 µs |
| Gameplay starters | 225,848 triangles | 42 | 5 | 8.41 / 9.97 / 116.69 ms | 511.0 / 635.8 µs | 73.3 / 94.1 µs |
| Reserves | 258,112 triangles | 48 | 5 | Included in arena samples | Included | Included |
| Prematch cast, including skinned officials | 242,480 triangles | 44 | 6 | 8.27 / 9.85 / 19.10 ms | 385.1 / 886.6 µs | 91.2 / 182.5 µs |

The three fitted meshes and five textures are reused across starter and bench athletes. Their Windows texture memory estimate is 26,568,800 bytes for the shared set. The prematch cast's eight textures total 45,082,016 bytes including staff. The frame maxima show Editor spikes, especially in gameplay. No GPU deformation or physical Android performance claim follows from these samples.

## Final Editor and Android checks

The post-cleanup audit opened all three build scenes, found zero missing-script components and confirmed the fourteen prefab instances, valid Humanoid Avatar, resolved material and mesh references, and sixteen Studio clips. The enabled scene chain and the production arena GUID passed. Both profile fingerprints matched their intake values. Unity was left in saved OlympicMatchArena Edit Mode with Boot as the Play entry and auto-tick disabled. Strict Editor compilation passed. The final Console showed 0 errors and 0 warnings.

Android build validation accepted the existing target and scene list. Unity compiled 35 Android managed player assemblies including the gameplay assembly. The active Android target and existing build profile were preserved. APK packaging and physical Android testing were outside this verification.

[Final Editor and Android results](Evidence/Milestone33A4D/Final-Editor-And-Android.txt)

## Remaining visual work

Deep-flexion and seated hip creases, thigh volume, integrated hem deformation, shoulder and axilla folds, toe orientation and finger stiffness remain. Further cap fabric, strap and guard work, palm orientation, finger wrapping, professional reception and release, goalkeeper palm direction and contextual one-arm blocking remain for future review. Water sheets, stroke-synchronized splashes, breathing, Practice Pool, and further walking and sitting refinement remain deferred. No final anatomical approval is claimed.

## Delivery and proposed Git message

[Changed paths](MILESTONE_33A4D_FILES.txt) · [Deleted paths](MILESTONE_33A4D_DELETED_FILES.txt) · [Evidence](Evidence/Milestone33A4D/) · [Manual review](MILESTONE_33A4D_MANUAL_TEST_GUIDE.md) · [Live handoff](MILESTONE_33A4D_LIVE_HANDOFF.md)

```text
Promote Athlete 002 to the production roster and consolidate Unity tools

Bind the accepted Athlete 002 visual prefab to all arena slots and Athlete
Studio. Carry the fitted rig, integrated match equipment, corrective poses,
and cap identities into ceremony, warm-up, bench, substitution, and replay
presentation while keeping the existing gameplay authorities.

Expose Quick Match through the ordinary Boot and MainLobby workflow.
Replace historical menu launchers with reusable production-arena scenarios
and remove audited obsolete scenes and generated variants. Record verified
Windows gameplay, scene dependencies, asset removals, and performance.
```
