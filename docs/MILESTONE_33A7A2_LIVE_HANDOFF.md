# Milestone 33A.7A.2 live handoff

Starting checkpoint a512a51 on main, clean working tree. Local origin/main matched at start. Unity is pinned to 6000.6.7f1. The developer provisionally accepted the 33A.7A.1 Practice Pool improvements and reports production parity, swimming torso/neck coordination and backward recovery defects. Git operations are human-only.

## Current findings

The remote main ref was queried read-only and matched a512a516e1682df8ef0d0efba66ea12b93f61abc. All six Edit Mode tests passed. Standard Boot entry was confirmed. The profile and backup hashes were captured before Play.

Normal Quick Match and Practice Pool use the same production controller, fitted rig and 33A.7A.1 raised-carry solver. The saved scenes have identical pilot swim, rear grip and authored waterline switches. The production fixture reproduced two distinct rear claims. The direct command acquired a ball 0.47 m behind the player and the first 30 sampled frames contained a 147-degree upper-arm step. Automatic pickup acquired from 0.45 m behind an opponent. Both claims started from the correct physical sphere position and then triggered the old gather path. The Studio walking clip GUID resolves to the same WPSDeckWalk used by the refined prematch. Route sampling, blend, foot solve and procedural gaze explain the implementation differences.

Implemented a shared fitted surface reach gate for direct and automatic pickup, AI facing while closing, a stroke-driven thorax/neck/clavicle pass reused by Studio, live rigs and prematch, subtler walk blending/gaze and prone-only thigh refinement. Baseline comparison captures and performance samples are under docs/Evidence/Milestone33A7A2 with short render sequences staged in Temp. The Editor reported a socket disconnect during the first post-compile start, so post-change runtime checks need confirmation.

The evidence audit is recorded in docs/EVIDENCE_STORAGE_AND_CLEANUP_REVIEW.md. No historical media or experimental asset was removed.

The complete entry passes reached both formation sequences and opening play. Final sampled deck penetration fell from 141.8 mm to 25.5 mm, and sampled central side-rope envelope contacts fell from 33 to zero. The most conservative measured clearance was 150.7 mm. The remaining deck error is localized during movement. The visual deck is at 0.70 m. Although a serialized tuning field reads 0.62 m, the route baseline already used a 0.70 m root near takeoff. The confirmed primary issue was the changing posed feet and toes below that launch root. The initial deeper dive alone still intersected the rope. Staged lateral braking and earlier underwater pitch resolved the sampled side crossings.

Quick Match overshoot fixtures verified 4.00 and 6.00 m/s. The same authority preserves stationary front, lateral throwing-side, direct rear rejection and opponent automatic rejection. At the Practice Pool front-pickup test, the swimmer nudged the ball into a matching 4 m/s drift. The old speed gate and 1.20 m broadphase could then reject a geometrically reachable ball. Updated automatic eligibility uses relative motion while approaching a surface ball ahead and includes the sphere radius in the fitted field broadphase. Dedicated defended keeper limits remain active.

## Final state

Strict Unity compilation and all six Edit Mode tests passed. The full updated Practice Pool fixture passed. Live Quick Match verified 4 m/s crawl, 6 m/s sprint and moving rear recovery. The action suite recorded four authoritative passes and six shots. Both corners, ordinary restart, penalty and replay completed focused fixtures. The saved Editor is in Edit Mode and Boot is the normal Play entry. The Curvature FBX stays isolated. The next developer inspection should focus on visible hip and armpit folds, aggressive fake wrist and elbow quality, and the residual deck contact in the exact takeoff poses. See the final report for sampling limits and outstanding device, state and camera coverage.
