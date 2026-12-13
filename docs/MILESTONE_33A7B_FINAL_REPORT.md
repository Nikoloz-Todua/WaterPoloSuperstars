# Milestone 33A.7B final report

The saved `OlympicMatchArena` used by **Boot > Play > Quick Match** now contains the Championship Venue Finish. It uses the same scene GUID, 90 seating sections, 7,586 seat locations, 14-athlete roster, broadcast camera and competition field. Developer visual acceptance is pending.

## Arena and spectators

- Added stepped aisle nosings, secondary handrails, a lower-bowl front guard, new riser and balcony fascias, warmer access lighting, and flush deck circulation lanes. Rebalanced the two existing seating washes so clothing and concourses read more clearly against the cool pool lighting.
- Populated the saved seat locations with **6,142 spectators** across the lower, middle and upper tiers (1,968, 2,279 and 1,895 respectively). Grouped seating, a mixture of neutral and supporter colors, varied build and posture, clothing and skin tones, and scattered scarves and flags give each section a different composition.
- The first five lower-bowl rows have articulated silhouettes and the strongest stand, clap, wave and arm-raise motion. The remaining seats use cheaper meshes. A single observer sends staggered, team-weighted cues to one shared material for threatening attacks, near misses, saves, confirmed goals and replay cuts. The reactions decay into idle. All timing uses the match presentation clock.
- The 23 sectors are independently frustum-culled. The audience has no individual Animator, GameObject, collider or shadow pass. Graphics preference changes swap eight lower-tier meshes on Low, retaining the same occupied seats and the upper-bowl population. The preference snapshot is read on changes, outside the motion update.

## Competition equipment

- Reused the existing goal frames and net reaction. The net mesh now relaxes toward the rear centre, with restrained side slack and the existing mouth attachments. Added visible ties, float pads and goal hardware.
- Added protected tension fittings at the existing end-rope wall positions and deck-side service cases. The scene keeps the existing color sequence and markings for goal line, two metres, five metres, six metres, halfway and re-entry. Live shot and period displays continue to read the existing clock authority.
- Saved mouth positions remain Z ±12.50 m, with a 3.00 × 0.90 m opening and a 1.00 m gameplay pocket. Serialized field and rope placement, collision, scoring, water, swimmer, restart, prematch and replay authorities match the starting scene. The new venue hierarchy adds no colliders, lights or cameras.

## Windows Editor verification

| Check | Result |
| --- | --- |
| Quick Match | Normal Boot and lobby route using the production button callbacks and an in-memory profile. Observed prematch, live opening possession, advancing play and attacking-half buildup. |
| Goal and replay | A staged authoritative pickup and physical shot scored once. Celebration, sideline and goal-line replays advanced through the same clip with the match clock held. Centre restart resumed. |
| Audience | Threatening possession, a physical near miss, confirmed goal and both replay cuts exercised the observer. The save fixture submitted a staged keeper contact through the authoritative ball deflection path. Save and miss left the score unchanged. |
| Practice Pool | Existing pointer, keyboard and simulated touch fixture passed. It exercised Studio entry, swim and sprint, orbit and zoom, pickup, a shot with keeper, round-trip passing, practice defense, pause, exit and re-entry. The attempted steal returned OutOfRange. |
| Fouls and restarts | Existing production fixtures passed the ordinary free throw, both physical end-rope corners, and a physical penalty goal from the five-metre origin. |
| Saved scene | Original production GUID, 90 sections, 14 athletes, one gameplay camera, two unchanged mouths, five production rope meshes and zero missing venue scripts. Reapplying the menu was a no-op. Profile and backup hashes matched in the Quick Match fixtures. |
| Presentation cost | Medium/High crowd contains 601,804 triangles before culling. Low contains 265,360, 56% fewer than the detailed crowd. The 20 retired crowd mesh batches referenced 469,664 triangles across their quality groups. New architecture and fittings contribute 116,304 triangles before culling. These are content counts, not GPU timings. |

The simplified mid and upper tiers read as a crowd at broadcast distance and remain stylized close up. The wide, stand and goal-detail views use the existing arena inspection camera with temporary poses. Gameplay, prematch, celebration and replays use their production camera paths. The paired crowd close-ups use a temporary fixed inspection lens in the running match. Baseline and candidate live positions and poses differ because both games are advancing. Only the wide comparison, goal detail and stand inspections are camera-pose matched.

The first few frames of one Low graphics switch showed cyan athlete shading in the Editor. A fresh run with the venue active showed normal shading after the switch settled. The saved Low evidence shows that settled state. Two Quick Match launch attempts immediately after asset work timed out in the Editor. Subsequent fresh Boot runs loaded the production arena and completed the checks.

Physical Android and iOS frame time, thermal load, driver compatibility and touch behavior remain unmeasured. A device performance claim is open. The opening sprint, referee and prematch systems were outside the presentation changes.

Strict C# compilation passed, the six existing Edit Mode tests passed, and the final active Console showed zero errors and warnings. Unity reserialized unrelated assets during an Editor experiment. Those files were restored byte-for-byte, and the final scene audit retained only the venue objects, existing spectator renderer overrides, net mesh and material references, and the two seating-light settings. No Git writes were performed.

The Unity craft references used were art direction, scene lighting and the visual scorecard, with the Unity CLI and Pipeline play-mode verification loop. The project retained its existing URP lighting and camera stack. Packed mesh authoring used Unity's vertex-buffer API and binary asset serialization. [Unity Mesh.SetVertexBufferParams](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/mesh/setvertexbufferparams) · [Unity PreferBinarySerialization](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/preferbinaryserialization)

[Review evidence](Evidence/Milestone33A7B/README.md) · [Manual test guide](MILESTONE_33A7B_MANUAL_TEST_GUIDE.md) · [Changed-file manifest](MILESTONE_33A7B_FILES.txt)
