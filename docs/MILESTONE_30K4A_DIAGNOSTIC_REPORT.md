# 30K.4A diagnostic report

## Checkpoint and environment

- Starting HEAD `34fec73cdf6b45f2940b2ecd7b1c479e9f745df3`. The two local changes were the production Blue and White briefs materials. The developer accepted 30K.3C as a stable prototype and rejected the overhead formation presentation.
- Unity `6000.6.7f1` and Pipeline CLI `1.1.0`. Initial Editor was in Edit Mode with the Olympic arena loaded. The Play-entry override was empty at first inspection and was restored to Boot. Initial Pipeline capture contained zero errors and seven historical warnings, with no compile in progress.
- Blender MCP answered on the configured endpoint and confirmed Blender `5.2.3 LTS`. It reported protocol 16 with 17 expected. The existing connection successfully read the source library. A separate background Blender process authored the new Actions from a read-only open of the existing source and saved the new path. The interactive Blender scene was left in place. No generator or credit-consuming tool was used.
- Baseline arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`. Baseline real profile SHA-256 `06064A56EA407566697877B003BD4BE88C508F5A10F4A088B67D71928A2D9933`.

## Observations and corrections

- The current equipped athlete is approximately 15,738 triangles (body 10,536, briefs 2,688, cap 2,322, cap number 192). The athlete scene hierarchy also has disabled production fallback renderers. Bench actors copy the visible skinned geometry and share its existing meshes. The existing rig exposes 66 bones.
- Both chair rows already exist on a raised rubber platform. Each seat is 0.54 m wide and 0.49 m deep, with a top 0.4775 m above its original floor anchor. Usable centre spacing is 0.78 m. The coach pose occupies the apron on the pool-facing side of the row. Early views hid a keeper behind the coach, so the bench framing was moved along the row. The small equipment desk can still cover part of the far end of a wide low shot.
- An early triangle diagnostic attempted to read the optimized mesh index array at runtime. Unity reported unreadable-mesh errors. The diagnostic now uses `Mesh.GetIndexCount` over the existing submeshes. Production mesh importer settings were kept in place.
- An early attempt to launch Test Lab after a compile or setup hit the existing saved-scene guard. The arena was saved with the intended wiring. New setup writes one bench object and its references. Unity also serialized the prior 30K.3C warm-up and chant default values when saving the scene.
- The first rendered world-space formation showed only cards nearer than the pool's transparent sort point. The fix uses one shared card material and one shared font material with queues above both water passes. The final spread investigation addressed the initially visible overlap between the left wing and flat. See the final report for the post-correction renders and actual format results.
- The official verification uses a memory repository after Boot. One preparatory test tried to add players the default profile already owns and correctly hit collection validation. The corrected run used the existing nine owned players. Direct-arena tests use no hub progression service.
- The first passing check tried to use a rule-restart award in Playing and then a verification-only throw in an official session. Existing authority correctly rejected both. The final fixture collected the ball normally and released the targeted pass through the human command path. The initial accelerated halftime check also hit the existing possession-clock step cap. The final fixture used the last 0.10 s of Q2 and observed the natural halftime transition and defended-end swap.

## Remaining diagnostic limits

The bench rig has shared facial geometry and the existing swimwear fit and hand deformation. Brief stand and sit samples show good floor and seat alignment in the saved arena, with stiff fingers and close-up posture polish remaining. The poolside coach overlay is restrained and reuses existing bone motion. Historical replay reconstruction of bench poses remains future work. No Android device measurements, physical keyboard inspection, full-duration match, professional substitution or exclusion verification were run. [Final implementation and evidence](MILESTONE_30K4A_FINAL_REPORT.md)
