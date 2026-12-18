# Directing a Water Polo Superstars introduction

## Production route

HubApplication creates one presentation plan after a successful match transaction. HubMatchBridge creates a new plan on a genuine match restart. ForPresentation reuses the same plan on a scene reload. A direct arena start can create an unrecorded choice. PreMatchPresentation owns the presentation on the saved OlympicMatchArena. PrototypeMatch owns the stopped phase, the live clocks and the transition to PeriodSprintOff.

The production scene references Championship Sequence.asset. Its compact sequence flag and default shots remain compatible with the previous Grand Opening. PrematchVariantCatalog overrides the authored coverage by stage and normalized shot start. The director still runs shared physical interactions, entry, water cameras, both world-space passes and the gameplay camera blend. Author a unique shot ID, stage, normalized start, subject, beginning and ending eye and look offsets, lens and optional identity plate. The first shot of each authored stage starts at zero. Eye offsets are mirrored by team except for fixed venue, official and lineup compositions.

| Key | Direction | Water coverage | Card time per side |
| --- | --- | --- | --- |
| grand-opening | Elevated corner, waterline, rear follow, diagonal arrival and coach | Passing, fake, finish and keeper | 5.8 s |
| competitive-focus | Opposite corner, lateral entrance, paired rival captains | Straight from staggered entry to cards | 5.2 s |
| athletic-preparation | Water first, end line, low tracking, close captain | Extended swimming, progressive fake and throwing drill | 5.8 s |
| championship-atmosphere | Crowd, officials, match ball, rear track and goalkeeper | Short shooting and opposing coverage | 5.8 s |

Every production variant keeps both sevens, applause, two transferred pennants, a captain greeting, the paired crossover, staggered water entry, both card reveals and the opening transition. Only the separate warm-up is optional. Never use the ceremony as a new ball authority. PrematchGallery copies the competition surface mesh and scale into a renderer without a collider. It lifts from the cradle only when the posed hand puts the grip within 28 mm. The production ball stays hidden throughout. Practice balls have separate state, a swept palm test, a scheduled catch location, real trajectory equations and no competitive transactions. Both hosts are retired before setup.

## Identity and direction

Team names, accents and badges use the two PrematchTeamIdentity values indexed by actual side. Both the original crest display and saved team definitions have unassigned sprites. The original shield silhouette and a monogram provide the fallback. There is no shipped club selector with a roster of external clubs. Attach authorized sprites to the two identity slots or populate them from a future club selection before the director starts. Training and division labels come from the active session. Other fixtures use the event wordmark.

The world cards query StartingAthleteCard on the occupied identities. A missing portrait uses the real cap number. Goalkeeper, centre back, flats, wings and centre forward reveal in waves. Field points use PresentationFormation and attack direction. No new ratings or rarity thresholds are computed.

## Rotation

PlayerPrefs key ToduStudios.WaterPolo.Prematch.v1 stores a shuffled four-entry bag, index, last pick, recent list and independent seed state. Each valid bag contains each ID once. A fresh installation seeds the presentation generator independently. A new bag excludes the previous last pick at its head. The last allowable match in an actual division run can move an unused Championship pick forward, respecting the boundary. This is a deciding-round heuristic. There is no final or playoff flag. Supply reliable context at BeginNewMatch if one becomes available. Never draw from UnityEngine.Random.

The emergency Editor window is under Tools > Water Polo > Prematch Variants > Variant Control... . Choose Randomized rotation and Clear seed for normal play. Forcing a variant skips persistent selection entirely. A seed override alone fixes presentation details and allows the bag to keep rotating. Avoid Reset rotation memory unless intentionally discarding presentation preferences.


## Preview clock and ownership

MainLobby > Team > Presentation Studio passes an in-memory plan through HubApplication. It uses a snapshot lineup in HubMatchBridge and never subscribes to results. The competitive launch path, persistent variant bag and profile stay separate. Editor and DEBUG compilation guard the preview. The runtime also requires the Editor or a debug build. The saved hub and arena already reference the components which build the controls, so no serialized scene changes are needed.

StudioSession reads the saved director durations and authored shot definitions. The common high-five, transfer to the pool, drill, formation and opening transition use stable per-variant cue IDs. The shot label follows the active ball camera during the drill. Drill cues are landmarks. Contact and the goalkeeper determine the live lens switch. The shared director evaluates at a 30 Hz presentation step. Speed scales the accumulator. Pausing holds that clock. A forward seek continues evaluation. A backward seek replaces the presentation cast and its props, resets graphics, then samples from the start. Reconstruction runs at most 40 samples per update and shows a cueing screen. Cost grows with seek time, with no accumulating history. The camera returns to the directed pose before each sample. The final transition holds instead of invoking FinishPreMatch.

Ambient stadium animation and short-lived water particles are outside the frame history. Cueing clears transient splashes. The deterministic contract covers actor choices, directed choreography and local drill state on the same catalog and arena. It does not promise identical GPU pixels across devices or continuous negative-rate playback.