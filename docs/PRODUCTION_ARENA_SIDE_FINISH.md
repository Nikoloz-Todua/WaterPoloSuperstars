# Production arena sideline and upper aisle handoff

The saved `OlympicMatchArena` continues the deck-level polish. Review it through **Boot > Play > Quick Match**. The opening sprint cinematic remains deferred.

## What changed

- All four shot clock cases share mirrored deck positions and a 12-degree turn toward midfield. Their housings went from 1.115 m to 0.825 m wide and from 0.497 m to 0.337 m deep. The bench-side pair stays beside the team entries. The officials-side pair now lines up opposite those cases along the outside of the colored zones. The low amber faces show a fixed **30**. The HUD, arena scoreboards and two desk readouts retain live timing.
- Both thin poolside rails and their posts are hidden as complete visual assemblies. The former narrow deck strips give way to matching jade, amber and carmine rubber panels, with chamfered ends, subtle grain, dark edge seals and ivory center and end markings. The rubber meets the porcelain rim at a narrow joint. The old walking-deck shells are also hidden so their skirts clear the water-facing coping. All six existing grate, coping and blue deck meshes match the prior saved geometry.
- Stepped floors, closed risers and rear landings connect the wider openings between angled upper seating blocks. They meet the existing rear walks and leave the stair access and the west scoreboard bay open. The prior balcony fascia, seat geometry, crowd quality allocations and animated ribbons carry forward.

## Saved setup

`CompetitionVenueSideFinish.cs` adds the new scene treatment through the existing arena builder. The four clock faces and their housing meshes are updated in place in `Poolside Finish.asset`. The new lane and aisle geometry uses seven material-batched renderers and adds no colliders or runtime behaviours. **Tools > Water Polo > Arena > Apply Competition Sideline and Upper Aisle Finish** applies this finish in the saved arena. Opening the saved scene and repeating setup left the file unchanged.

## Verification and review

Strict compilation in Unity 6000.6.7f1 passed with zero errors or warnings, and all six Edit Mode tests passed. The advancing 1776 × 1035 Windows Editor Game view covered the overview, walkout, pool entry, warm-up, starting seven and live play. Inspection included the bench and officials’ sides, swimmer height, wide broadcast views and the upper tier. A saved-scene Quick Match rerun confirmed the cleaned-up coping junction and all four fixed **30** faces while the HUD and desk clocks advanced. [Full Quick Match checks](Evidence/ProductionArenaSideFinish/Quick-Match-Checks.txt) · [Saved arena checks](Evidence/ProductionArenaSideFinish/Saved-Arena-Checks.txt)

The unskipped intro showed 14 starters and 16 reserves entering, 30 swimmers and ten practice balls in warm-up, and 16 reserve visuals at the starting-seven showcase. Live play began with 14 official players. Escape opened pause through Unity Input System, Resume passed a Game-view pointer raycast and click, and exit returned to the Lobby. A controlled goal exercised celebration, broadcast and goal-line replay and the return to centre. The real profile and backup hashes matched. The Low preset used its existing coarser upper seating. Unity ended in saved Edit Mode with Boot as the normal Play entry and zero new Console errors. [Replay checks](Evidence/ProductionArenaSideFinish/Replay-Checks.txt) · [Goal and replay footage](Evidence/ProductionArenaSideFinish/Goal-and-replay.mp4)

The short Windows Editor sample taken before hiding the two old deck shells recorded 1,002 live and 2,072 wide draw calls. The previous pass recorded 998 live and 2,078 wide. Median and p95 frame times were 18.00 and 20.68 ms live, and 20.47 and 25.15 ms wide. Device performance and phone-size clock readability remain open. [Editor sample](Evidence/ProductionArenaSideFinish/Editor-Performance.txt)

Use **F8** in the Windows Editor to cycle the existing arena inspection angles. Review the overview and starting-seven reveal, then compare both long sides from deck and swimmer height. Upper concourse aisle lighting is a later polish item.

[Overview comparison](Evidence/ProductionArenaSideFinish/Overview-before-and-after.jpg) · [Upper side comparison](Evidence/ProductionArenaSideFinish/UpperSide-before-and-after.jpg) · [Bench access comparison](Evidence/ProductionArenaSideFinish/BenchAccess-before-and-after.jpg) · [Officials’ lane comparison](Evidence/ProductionArenaSideFinish/OfficialsLane-before-and-after.jpg) · [Lane detail comparison](Evidence/ProductionArenaSideFinish/LaneDetail-before-and-after.jpg)

[Walkout](Evidence/ProductionArenaSideFinish/Walkout.jpg) · [Pool entry](Evidence/ProductionArenaSideFinish/PoolEntry.jpg) · [Starting seven](Evidence/ProductionArenaSideFinish/Formation.jpg) · [East swimmer view](Evidence/ProductionArenaSideFinish/SwimmerEast.jpg) · [West swimmer view](Evidence/ProductionArenaSideFinish/SwimmerWest.jpg) · [Clock and coping](Evidence/ProductionArenaSideFinish/WestClock.jpg) · [Corner](Evidence/ProductionArenaSideFinish/Corner.jpg) · [Wide play](Evidence/ProductionArenaSideFinish/Wide.jpg)
