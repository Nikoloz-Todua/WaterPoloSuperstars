# Production arena deck-level polish handoff

The saved `OlympicMatchArena` continues the existing blue competition venue. Review it through **Boot > Play > Quick Match**. The marked-up screenshots and drainage references mentioned in the request were unavailable in the conversation and workspace. Placement and finish followed the written directions and the previous arena’s Game-view baseline.

## What changed

- Four floor-mounted timing cases now sit ahead of the advertising boards at the east team entries and west officials’ access. Each display faces the water and sits about 30 cm above the deck, down from about 1.37 m. The two officials’ desk monitors, scoreboards and HUD continue to read the authoritative clocks. The four cases use the existing fixed **30** material setting.
- The white overflow insert moves to within 60 mm of the basin wall and expands to 280 mm. It sits 8 mm below the coping and deck joint. Mitred corners, a visible shadow rebate, and a single mipmapped transverse-slat pattern connect both long sides and both ends. The blue deck meets the outside joint. Short approach strips and old threshold pieces were removed. Existing referee field colours and distance references read as narrow, near-flush inlays.
- Continuous balcony fascia joins the bands around the seating tiers. Recessed returns back the wider gaps between sections, and the west media wall covers the exposed shelf ends around the live scoreboard. Stairs, handrails, athlete and spectator access, crowd geometry and animated ribbons stay on their existing paths.

## Saved setup

`CompetitionVenueDeckLevel.cs` uses the existing arena mesh builder and `Poolside Finish.asset`. The production scene keeps its GUID. The added groups are render-only and add no colliders or runtime behaviours. The preceding finish and evidence remain in the project. **Tools > Water Polo > Arena > Apply Deck-Level Competition Finish** applies the continuation to a saved arena with the upper-bowl and poolside finish installed. Reopening the saved scene and invoking the menu again left the file unchanged.

## Verification and review

Unity 6000.6.7f1 strict compilation reported zero errors and warnings. All six Edit Mode tests passed. The visual review used the advancing 1776 × 1035 Quick Match Game view, from the overview and walkout through live broadcast, wide, sideline and swimmer-height views. Both long sides showed readable **30** displays while the HUD and desk clock counted down. The view along the grate and around the basin corner showed the continuous blue-deck junction and no duplicate raised threshold strips.

The unskipped run verified 14 starter and 16 reserve entries, 30 warm-up athletes with ten practice balls, sixteen seats occupied at the starting-seven showcase, and fourteen official athletes playing. Escape opened the pause menu through Unity Input System. Resume passed a Game-view pointer raycast and click, and exit returned to the Lobby. A separate controlled goal exercised celebration, broadcast and goal-line replay and the centre restart. The real profile and backup hashes matched after both fixtures. The Low preset selected its existing upper-seat representation. Existing crowd geometry measured 640,814 High and 265,360 Low triangles before culling. The final scoreboard plinth extension was then checked in saved-arena Quick Match. Unity ended in saved Edit Mode with Boot as Play entry and zero Console errors. [Quick Match checks](Evidence/ProductionArenaDeckLevel/Quick-Match-Checks.txt) · [Replay checks](Evidence/ProductionArenaDeckLevel/Replay-Checks.txt) · [Saved arena checks](Evidence/ProductionArenaDeckLevel/Saved-Arena-Checks.txt)

The short desktop sample before the final plinth extension recorded 998 live and 2,078 wide draw calls, compared with 1,004 and 2,092 in the previous pass. Median and p95 frame times were 18.49 and 22.26 ms live, and 20.27 and 25.39 ms wide. These are whole-frame Windows Editor samples with harness overhead. [Editor sample](Evidence/ProductionArenaDeckLevel/Editor-Performance.txt)

Use **F8** in the Windows Editor to cycle the existing arena inspection angles. For a visual inspection, watch the overview and walkout, check the east and west floor cases from the water, and follow the grate through the entry junction and around a basin corner. Upper concourse lighting and on-device readability, rendering and performance are follow-up items. The opening sprint cinematic remains deferred.

[Overview comparison](Evidence/ProductionArenaDeckLevel/Overview-before-and-after.jpg) · [Walkout comparison](Evidence/ProductionArenaDeckLevel/Walkout-before-and-after.jpg) · [Stands comparison](Evidence/ProductionArenaDeckLevel/NorthStand-before-and-after.jpg) · [Entry comparison](Evidence/ProductionArenaDeckLevel/Entry-before-and-after.jpg) · [Corner comparison](Evidence/ProductionArenaDeckLevel/Corner-before-and-after.jpg)

[East swimmer view](Evidence/ProductionArenaDeckLevel/SwimmerEast.jpg) · [West swimmer view](Evidence/ProductionArenaDeckLevel/SwimmerWest.jpg) · [Flush grate detail](Evidence/ProductionArenaDeckLevel/DeckGrate.jpg) · [Scoreboard bay](Evidence/ProductionArenaDeckLevel/Scoreboard.jpg) · [Wide gameplay view](Evidence/ProductionArenaDeckLevel/Wide.jpg) · [Goal and replay footage](Evidence/ProductionArenaDeckLevel/Goal-and-replay.mp4)
