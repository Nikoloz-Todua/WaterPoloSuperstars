# Realistic aquatic interaction

OlympicMatchArena and PracticePool use the same `PoolWaterVisuals`, `WaterInteractionEffects`, `WaterContactPresentation` and `WaterContactMesh`. The existing water material still supplies animated normals, depth color, caustics, baked reflections and the quality-dependent screen-space refraction. The nominal physical waterline remains `PoolBounds.Waterline`. `WaterInteractionEffects.VisualSurfaceHeight` samples the rendered height for presentation. It must never be used for ball flotation, scoring, reaching or swimmer collision.

## Immersion and water coverage

- The live free-stroke alignment lowers up to another 28 mm as the crawl blend rises. This uses the rig alignment transform. The head remains level with the existing calibrated height path, with a two-degree downward gaze correction at full crawl and a small increase in stroke-driven upper-back roll. The fitted elbow, leg, foot and upright animation sources remain shared. The free-hand gate excludes evaluated possession, throwing support, receiving, blocking and stealing poses.
- The sampler reads evaluated hands, shoulders, elbows, upper chest and feet after the late rig solve. A hand must rearm above the line before a subsequent downward crossing can stamp a splash. Entry location is interpolated between evaluated frames. Entry velocity, locomotion and sprint effort scale spray. Emergence has shorter, smaller droplets and airborne release shed is gated near the water.
- Each hand entry opens a brief wash interval for that arm. The corresponding shoulder and elbow must approach the water. The disturbance moves from the outside shoulder toward the upper spine as it disperses. The same transparent pool surface rises through the lowest back and shoulder geometry. A bounded tessellated surface and smooth height envelope approximate the crest. There is no separate blue sheet, fluid simulation, or skin overlay.
- Recorded wakes follow recent motor travel. Turn response uses changes in velocity, and flutter bubbles rely on actual foot depth and crawl blend. Calm treading uses low-strength hand sculls. Chest movement produces a wider surge for sufficiently fast upright rises and descents. Existing passing, faking, field blocking and goalkeeper poses influence these contacts through their motion.
- Authoritative water/skip impacts, dry hand releases, saves near the surface, dribble bow, gathering and floating still use the existing ball observer. The diameter and mass remain 220 mm and 450 g. The skin shader adds modest smoothness to exposed skin through the existing material property block on live rigs. The dry Studio sets the original finish.
- Replays rebuild visual patches, ripples and spray from the existing contact history and playback time. Leaving replay clears the field and contact batch. Replay pose and ball geometry are still reconstructed by the existing director.

The back wash is a thin time-limited rise with overlap capped at 15.5 cm. Strong contact and visual quality affect visibility. An entirely elevated surface receives no painted coating. Individual forearm surface entries currently contribute through hand crossings and shoulder/elbow wash eligibility. Wetness is a steady skin highlight on live rigs. It has no separate per-limb drying simulation. Shallow underwater inspection uses the existing renderer and does not model an underwater volume.

## References used

- Snyder, chapter 3, pp. 34–38. The text and descriptions of photographs show quick outboard hand entries, elbows high, forward field vision, short flutter kicks and transitions to eggbeater. [LA84 copy](https://la84.s3.amazonaws.com/assets/LA84WaterPolo_2021.pdf#page=35)
- USA Water Polo skill outlines, head-up crawl, eggbeater, dribbling, and vertical passing. [Splashball coaching materials](https://s3.us-east-2.amazonaws.com/sidearm.nextgen.sites.usawaterpolo.org/documents/2025/10/28/Skill_Outlines_Splashball.pdf#page=3)
- The World Aquatics introductory video page was accessible. Comparative playback of professional footage angles was unavailable through the research reader. [World Aquatics](https://www.worldaquatics.com/videos/4312297/what-is-water-polo-rules-positions-how-the-game-works-world-aquatics-championships-singapore)
- Reviewed URP 6.6 performance controls, camera rendering order, and particles material surface options. [URP performance](https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance) · [Camera render order](https://docs.unity.cn/Manual/urp/cameras-advanced.html) · [Particles Unlit](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/built-in/shaders-in-universalrp/reference/particles-unlit-shader)


## Competition surface finish

33A.6A tunes the existing UberStylizedWater runtime material clones through PoolWaterVisuals. Both normal production pools use that finish, while the dry Studio has no pool. The physical waterline and the bounded contact field keep their existing roles. [Active binding and verification](MILESTONE_33A6A_FINAL_REPORT.md)
