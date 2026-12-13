# Milestone 33A.7B manual test guide

1. In Unity **6000.6.7f1**, enter Play Mode with Boot as the entry. Open **Play > Quick Match** and watch the opening wide view before using **Skip Intro**. Look at the tier separation, stair and aisle breaks, color variation and visibility in the corners.
2. In normal live play, inspect the idle crowd and both goal areas. Press **F6** in the Game view to switch normal gameplay views. Use **F8** in the Editor to cycle through the existing arena inspection views and back to live tracking. Confirm the ball, selected swimmer, pool markings and referee lane remain readable.
3. Build an attack inside six metres and try a shot wide of a post, then a shot a keeper can reach. The crowd should respond briefly to danger and settle. Observe the differences between both ends and supporter groups.
4. Score with automatic goal replays enabled. Watch the scoring team's supporters react, the celebration, sideline replay and goal-line replay. Compare the [idle stand](Evidence/Milestone33A7B/After-CrowdIdleDetail.jpg) with the [same stand on a confirmed goal](Evidence/Milestone33A7B/After-CrowdGoalDetail.jpg). After **Skip All** or natural completion, confirm the centre restart appears and control returns.
5. Use the in-match graphics settings to switch between **High**, **Medium** and **Low**. Give the renderer a moment to settle after switching. Check that the lower rows simplify on Low, the bowl stays populated, and color-coded ropes and goal attachments can still be read. Restore the preferred setting.
6. Return to the lobby. Open **Team > Athlete Studio > Practice Pool** and check free swim, a ball drill and return to Studio.

The venue is already installed. For a repeat-safety check, stop Play Mode, open **Assets/Scenes/OlympicMatchArena.unity**, then choose **Tools > Water Polo > Arena > Apply Championship Venue Finish (33A.7B)**. The menu returns immediately when the finish is present.

[Production screenshots and video](Evidence/Milestone33A7B/README.md)
