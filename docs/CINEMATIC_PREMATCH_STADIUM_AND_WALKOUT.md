# Cinematic pre-match stadium and walkout

## 30K.3B final polish

The formal lineup now opens with a 0.85-second view of both teams, then spends 0.79 seconds on each occupied starting slot of the human-controlled team. Runtime framing follows the evaluated head and upper chest with one regular match camera. Existing standing motion continues through each cut. The older timing table documents the 30K.3A baseline. The current default is about 65.4 seconds across the stadium, walkout, seven portraits, exchange, greetings, edited facility approaches, pool entry, swimming and the handoff. [Current timing and evidence](MILESTONE_30K3B_FINAL_POLISH_REPORT.md)


The saved OlympicMatchArena retains the single GameplayCamera, current PreMatchPresentation director, existing safe-area overlay and PrototypeMatch's stopped match state. Run **Tools > Water Polo > Match UX > Set Up Cinematic Pre-Match** from a saved arena in Edit Mode if the setup needs to be reapplied. The setup preserves an assigned shot list, elapsed-time tuning, team data and the installed tunnel and lights.

| Stage | Default seconds | Coverage |
| --- | ---: | --- |
| Stadium opening | 6.75 | Championship bowl, pool-level drift opposite the goal and entrance threshold |
| Team walkout | 10.80 | Featured human-side athlete tracked head-on, three-quarter approach, opposing arrival, both teams approaching marks |
| Formal lineup | 3.60 | Human captain and adjacent athletes, then the full lineup and two match officials |
| Captain exchange | 2.60 | Existing pennant exchange |
| Coach hold | 2.65 | Human coach medium front-side direction cue |
| Starting sevens | 3.80 | Existing roster cards populated from the cast |
| Match-start transition | 1.20 | Camera eases to the established sprint opening |
| Total | 31.40 | One natural run can be shortened with Skip Intro or stage advance |

The scene binds `Assets/Arena/CinematicPrematch/Championship Sequence.asset`. Each entry selects a stage fraction, world or role-relative anchor, eye and target start and end, FOV, blend duration and matchup visibility. Eye and target ease during a shot. The role is resolved against the same cast for every frame. A stage ends on its tuneable timer or the existing input with a 0.22-second acceptance guard. The list is a local data asset. A scene using the older configuration still has its prior camera path. Pause freezes the shot index, pose, staff time and matchup animation through the authoritative PresentationTime.

The tunnel fitout uses batches of existing championship materials over the existing two entrance lanes: a defined threshold, low ceiling, recessed interior panels, LED-style traces, dark floor, thin coping marks and original venue lettering. These are visual meshes. Two unshadowed spotlights activate during the intro and switch off at the start transition or cancellation. A single bounded quad mesh gives the cast soft sole contacts on the dry deck for readable footing. The route remains the movement source and curves through the exit, with eased acceleration and braking, distance-linked foot sampling, independent stand phases and small head turns. The existing production athlete and official appearances remain in the cast.

The matchup plate enters low on the existing safe area with a position and opacity ease, then exits through the same controller. It keeps the stage controls reachable, supports existing crests or fallback team monograms, and displays competition and round when the active hub session supplies both. The original tap action and explicit Pause and Skip buttons remain active. Confirmation opens the existing match menus. The old standing deck huddle is bypassed by the new sequence. The current captain sequence is retained for 30K.3B. Authentic aquatic warm-up and huddle belong to 30K.3C.

[Dynamic casting](DYNAMIC_ROSTER_BASED_CINEMATIC_CASTING.md) · [Rendered sequence](Evidence/Milestone30K3A/)

