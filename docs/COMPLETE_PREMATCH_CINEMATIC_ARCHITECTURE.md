# Complete pre-match cinematic architecture

## Current production workflow

The persisted arena uses the shared WPS Athlete 002 for every starter and the copied prematch cast. The consolidated presentation fixtures are under Tools > Water Polo > Test Lab > Presentation and Substitutions. [Current tools](CURRENT_DEVELOPMENT_TOOLS.md) · [Production athlete](PRODUCTION_ATHLETE_ARCHITECTURE.md)

## Practice actors and props

PreMatchPresentation retains the single camera, input handling and paused match clock. The 30K.3B entry sampler finishes on the existing cinematic copies. PrematchWarmup chooses the real keeper and distributes the remaining cast among a paired passing drill, two shooters, a retrieving athlete and a swimmer. Station matching uses initial water positions and the cast seed for tie order. Teams use separate marked-field halves and independent drill timing.

Five visible practice balls per team is the default. The director exposes a three-to-six count. Each object shares the branded competition mesh and materials and carries only its visual components. Water, held, air and contained goal movement are local states. A reservation is distinct from a receiving target and from ownership. Both the player and ball track held state for exclusivity. Pickup, catch and keeper saves require swept proximity to evaluated palms. The approved throw, catch and keeper solvers shape the cast rig. BallTrajectory handles release flight, GoalMouth tests the actual goal crossing, and the existing visual-effects pool handles water contact. A shot lane reservation prevents shots from crowding the keeper. Misses and parries can become reserved loose balls and be physically retrieved. Practice goals and frame hits resolve on this local simulation.

Visible practice actors do not use SwimmerMotor, SwimmerPassing, GoalkeeperInterception or live player AI. The practice props never register with BallController, PrototypeMatch, replay, selection or progression. Warm-up can be skipped while moving or holding a ball. Leaving the stage clears local ownership and removes the visual rack.

## Camera and coaches

The warm-up camera covers both halves, a low freestyle track, collection and partner passing, actual shooter loading, ball flight and keeper reaction, and the human coach. The director can fall back to water-level activity when the proposed shot is unavailable. Coaches use their existing facility anchors, observation, body turn and a single restrained instruction cue. The facility cut remains the handoff between the deck ceremony and the coach's warm-up position.

## Huddles and the chant

PrematchHuddles retains each athlete's last warm-up point. It fits seven slightly varied circle slots to actual approach bearings in each field half. Each team swims in, brakes, faces its own captain or group center, and settles into active eggbeater. The captain supplies short head and hand gestures and team members nod at different times. The existing aquatic Action and root envelope generate the low-hand group rise. Individual offsets are fractions of a tenth of a second and use local splash latches. Each team has its own speech and cheer times.

PrematchTeamIdentity supplies the team name and optional authored chant clip. The event fires once per group and drives the team-name title at the cheer. There are no supplied spoken team-name recordings. Voice, lip-sync and directed vocal performances remain future authoring. The huddle has an Inspector toggle and describes team presentation rather than a required competition ceremony.

## Starting cards and match handoff

The same seven reusable uGUI cards bind to the current cast when the human and opposing stages open. The overhead camera aligns to the actual attack direction. Tactical coordinates from the team's active FieldFormation drive positions on the field. Names and overall ratings appear with an available catalog binding. Cap number and role always come from the starting athlete. The goalkeeper and captain have explicit roles. Missing portraits use a cap-number tile, and missing ratings are omitted. Catalog athletes can supply a future portrait sprite. Team identity provides the real crest or monogram and accent color.

The existing overlay and safespace constrain projected field coordinates. Staggered fades, motion and scaling share the director's pause clock. Formation sprites and labels carry no gameplay authority. The same presentation cleanup removes the cards, cast, effects, reservations and temporary audio. PrototypeMatch alone enters the existing Q1 sprint and physical opening acquisition. A tap that leaves entry before the swimmers are ready jumps to formation, avoiding a warm-up with land actors.

The future configurable 30K.4 reserve roster is outside this binding. Only the starting seven receive cards. Reuse the current presentation audio, portrait and position inputs as customization expands.


## 33A.7B.2 reserve chronology

The overview and walkout now use a single staged cast. The arena and walkout shots use the same level entry positions at the cut. Existing starter greetings, entry, physical drills, huddle and formation cards remain in the prematch sequence.

`PoolsideReserveBenches` uses the match's existing reserve resolver and facility capacity. It defers seated copies until the first starting-seven stage or when the match leaves prematch. This gates initial load and both skips without changing the live substitutions, exclusions or team end switches. The official roster is still six field athletes and one goalkeeper per team.

`PrematchReserveSwimmers` resolves those same match identities, including both reserve keepers, and binds visual copies of the shared production athlete. It samples existing swim and eggbeater presentation in outer lanes at bounded rates. The ten practice balls remain attached to the starter drill system. The reserve copies have no official body, collision, slot or match statistics. Reserve participation is framed as having joined the pool across the entry cut. At the end of warm-up they swim toward the coping. Their water copies are removed on the close huddle or formation cut, and their original reserve identities populate the chairs. The camera cuts omit individual reserve jumps and climb-outs.

## 33A.7B.2.1 reserve entry and warm-up

The fourteen starter walkout actors retain their ceremony roles. The sixteen reserve copies are staged for the second long-side entry wave after the existing deck travel cut. Their queued positions sit outside the starter file and they use the same measured launch, rope crossing and resurfacing trajectory. Starter and reserve surface contacts are counted independently. The roster stays fourteen and the reserve actors keep their stable identities as they move from entry to warm-up and later to the bench handoff.

The warm-up has a ready-checked passing pair, two scheduled shooting stations, one shot at a time per defended goal, a goalkeeper, a retriever and a short crawl repeat. Outer reserve groups either repeat a short stroke segment or settle into eggbeater stations. Warm-up ball ownership and flights stay within the presentation. Goal and save reactions use the local drills and have no path to the official match state.
