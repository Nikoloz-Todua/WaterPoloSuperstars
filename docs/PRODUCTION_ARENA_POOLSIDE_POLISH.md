# Production arena polish handoff

The saved `OlympicMatchArena` is ready for developer visual inspection through **Boot > Play > Quick Match**. This pass covers the production environment. The opening sprint cinematic remains deferred, and normal Editor Play starts at `Boot.unity`.

## What changed

- The upper bowl has continuous acoustic wall panels, enclosed gallery backing, and fascia beneath the seating stairs. The old suspended upper slabs and exposed extensions above the seat rows are gone. Narrow gaps between adjacent, parallel flights now have matching stepped infill. The original stair nosings, handrails, portals, spectator meshes, and quality switches are retained.
- A light 218 mm overflow grate wraps the pool with matching corner pieces, a recessed panel surface and a mipmapped staggered slot pattern. The two old grate treatments and the conflicting end-deck overlay were retired. The wet-side coping has a continuous blue ceramic finish. The blue competition deck, coloured officials' markings, pool structures, and water surface carry forward. Stray raised strips were cleared from the athlete approach.
- Two poolside clocks face the water beside the east team-access gaps. Two flank the west officials' opening. Each prop shows a fixed amber **30**. The officials' desk faces, scoreboards and HUD display the actual match time and possession countdown through their existing timing paths.

## Implementation

`CompetitionVenuePoolsidePolish.cs` authors the finish through the existing arena mesh builder. `Poolside Finish.asset` holds the finish meshes, materials and one shared grate texture. The production scene retains its GUID. The newly built objects add no colliders or runtime behaviours. The existing timing shader has a fixed display setting used only by the poolside clocks, and `CompetitionVenueOperations.clockFaces` now holds the two live desk displays. The existing venue verification fixture checks both kinds of display.

**Tools > Water Polo > Arena > Apply Upper Bowl and Poolside Finish** applies the finish to the saved production arena in Edit Mode. The installed version is already saved. Reopening the scene and invoking this menu again left the scene clean and the saved file unchanged.

## Windows Editor review

Strict compilation reported zero errors and warnings. All six Edit Mode tests passed. The 1776 × 1035 Quick Match runs used a temporary profile and matched the real profile and backup hashes afterward. The unskipped run reached both entry waves, 30 warm-up athletes with ten practice balls, sixteen seated reserves by the starting-seven showcase, and opening possession with fourteen official athletes. Escape opened the pause UI through Unity Input System. Resume and return-to-Lobby callbacks passed.

The new finish was reviewed in the actual Game view from the prematch overview, athlete walkout, warm-up, broadcast, grandstands, corner coping and waterline. The four physical faces held 30 while the live desk and HUD continued their countdown. Low quality retained the new finish and selected the existing coarse upper-seat representation. A separate controlled shot scored, played the broadcast and goal-line replays, and reached the centre restart. The desk replay marker followed the recorded ball. The Console reported zero errors at handoff.

The short Windows Editor sample measured 17.68 ms median and 21.67 ms p95 in live play, with 1,004 draws. The wide view measured 20.84 ms median and 25.36 ms p95, with 2,092 draws. The previous same-resolution milestone reported 982 and 2,073 draws in those views. The existing crowd counts were 640,814 High and 265,360 Low triangles before culling. These are whole-frame Editor measurements with harness overhead. [Editor samples](Evidence/ProductionArenaPoolsidePolish/Editor-Performance.txt) · [Quick Match checks](Evidence/ProductionArenaPoolsidePolish/Quick-Match-Checks.txt) · [Replay checks](Evidence/ProductionArenaPoolsidePolish/Replay-Checks.txt)

## Developer inspection

- Run **Boot > Play > Quick Match** and let the introduction advance through walkout and warm-up. Inspect the stairs and retaining walls in the overview, then look along the white grate and toward the clocks from the water and the entry gates. In the Windows Editor, **F8** cycles the existing arena inspection angles.
- Future arena work can refine the upper concourse lighting and portal detail and check poolside materials and digit readability on Android and iOS. The existing crowd quality budgets are retained. Device GPU cost, display readability in motion on a phone, and touch were outside this Windows Editor review.

[Overview before and after](Evidence/ProductionArenaPoolsidePolish/Overview-before-and-after.jpg) · [Upper stands before and after](Evidence/ProductionArenaPoolsidePolish/NorthStand-before-and-after.jpg) · [Overflow corner before and after](Evidence/ProductionArenaPoolsidePolish/Corner-before-and-after.jpg) · [Team entry clock](Evidence/ProductionArenaPoolsidePolish/Entry.jpg) · [Officials' access clocks](Evidence/ProductionArenaPoolsidePolish/OfficialsAccess.jpg)

[Walkout](Evidence/ProductionArenaPoolsidePolish/Walkout.jpg) · [Warm-up](Evidence/ProductionArenaPoolsidePolish/Warmup.jpg) · [Starting-seven showcase](Evidence/ProductionArenaPoolsidePolish/Formation.jpg) · [Advancing goal and replay footage](Evidence/ProductionArenaPoolsidePolish/Goal-and-replay.mp4)
