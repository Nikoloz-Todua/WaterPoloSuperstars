# Interactive Practice Pool architecture

**Boot > Team > Athlete Studio > Practice Pool** opens one permanent player scene. Boot, MainLobby and OlympicMatchArena remain enabled and retain their identities. PracticePool is the fourth enabled scene and the sixth scene under Assets/Scenes. SampleScene and WaterVisualTest retain their previous build status.

The saved practice scene reuses the production field and goal geometry, tiled basin, lighting and water materials, ball, camera and touch prefabs. Five swimmers reference the same WPS Athlete 002 prefab as the arena. Only the participants needed by the active drill are active. The scene has its own camera, audio listener, input, physics objects and contact history. Loading the lobby unloads the practice scene. This keeps the original dry Studio independent and avoids leaving an arena simulation running in the menu.

## Simulation and isolation

`PrototypeMatch.IsPractice` marks this scene. Ordinary swimming and live release gates remain available. Practice stops official clocks and sanctions, and an actual goal crossing can capture the ball in the real net without a match score or replay. `BallController` owns pickup, dribble, the evaluated grip, the physical release and the keeper contact result. The return-pass command uses a practice-only ball action source and obeys the same ownership, facing, passing and reception rules. This source is refused outside a practice context. The controller schedules a representative opponent shot through the existing tactical release API. The current keeper interception logic judges the physical approach.

The visible modes share one environment. Free Swim activates one athlete. Ball Handling enables the ball. Shooting adds an optional opposing keeper. Passing activates an optional teammate and offers Return Pass while that teammate holds the ball. Defense stages an opposing carrier and offers Feed Shot. Goalkeeper selects the Blue keeper without requiring possession, adds a physical opposing feeder and keeps one Blue outlet nearby. The feeder is a repeatable drill actor rather than a full tactical opponent.

The actual match result bridge is absent and also rejects practice if it is accidentally mounted later. The lobby passes a local preview draft through its scene loader. No match session, receipt, result or profile transaction is created by entry, drills or exit. The returned page restores the Studio draft colors, stripe and cap state. The appearance request carries the catalog prefab reference. The scene binds the preview kit only when it matches the mounted, calibrated production appearance. A future different playable prefab needs a production binding before its kit can be applied in the pool.

## Controls and lifecycle

The toolbar uses the saved safe-area Canvas and Input System EventSystem. The original joystick and contextual actions share `SwimmerInput`, `MobileMatchControls` and the production actions. The orbit moves the same camera and preserves the gameplay input projection sampled when inspection begins. Drag, wheel and pinch use the central inspection area, leaving side controls available. The camera follows the athlete or a body landmark. Below-water inspection uses the existing transparent renderer.

Pause calls the authoritative match pause. It suspends physics, rig presentation and contacts together. Slow motion is deferred. Task resets reuse the same ball and clear its movement and ownership through its restart API, refresh shared action state, cancel pending controls and clear old water contacts. Reset Position restores the drill positions and stamina. Exit resumes simulation before unloading and reconstructs Athlete Studio on the new lobby scene.

[Developer walkthrough](MILESTONE_33A6_MANUAL_TEST_GUIDE.md) · [Rendered and runtime evidence](Evidence/Milestone33A6/)
