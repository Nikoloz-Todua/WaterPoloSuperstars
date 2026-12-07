# Milestone 33A.6 final report

## Starting point and scope

The starting working tree was clean at `4efd3c8ca88366c4bf4cd130d4c49fb8d833b3af`, the 33A.5D defense development checkpoint. The developer had completed a first look. Comprehensive goalkeeper, directional block and steal visual acceptance remains open. This work uses Unity 6000.6.7f1 and stops at 33A.6.

## Aquatic interaction

- The existing URP pool supplied a flat, transparent surface, animated normal detail, screen-space depth and refraction, caustics, baked reflection and quality-dependent reflection. It already had final-pose hand contacts, bounded spray and bubbles, wakes, ball splashes and recorded replay stamps. The new crest displaces the pool mesh itself. The same shader renders the displaced surface, and effects sample that height across the pool. The physical pool waterline remains authoritative for collision and the regulation 220 mm, 450 g ball.
- The free crawl alignment lowers by up to another 28 mm. The live head aims up to two degrees farther down while keeping the authored forward sightline. The shoulder response uses a slightly stronger version of the existing short upper-back counter-rotation. The spine and limbs retain the approved timing and poses. The alignment excludes the evaluated ball grip and upright defensive or throwing work.
- Evaluated hand crossings trigger independent wash intervals. Actual shoulder and elbow depth gate a crest that moves inward and fades. Shorter arm exit droplets, trailing wakes, kick turbulence, small sculls, chest rise and descent, ball entry, bow ripple, wet pickup and float response remain movement-driven. A jump in fake effort alone does not create a splash. Near-surface saves and releases are eligible for water-detail spray. The top skin response uses subtle live smoothness. The fitted garment, dry Studio finish and underwater visibility carry forward.
- Visual approximation and limits are documented. There is one crest field, one contact mesh and no additional water render target. Sharp shoreline features and a separate fluid film, per-body drying, volumetric underwater rendering and independent calibrated forearm crossings remain outside the implementation. [Implementation and references](REALISTIC_AQUATIC_INTERACTION.md)

## Practice Pool

**Boot > Team > Athlete Studio > Practice Pool** opens the new saved scene. Five scene instances use the production Athlete 002 prefab, and only drill participants are active. Four scenes are enabled and six scene files exist. The dedicated scene reuses the competition goals, tiled basin, ball, water and gameplay input. It unloads as a unit on exit. The dry Studio kit preview resumes with the same draft.

| Drill | Implemented and verified behavior |
| --- | --- |
| Free Swim | Keyboard swim/sprint and simulated touch joystick. |
| Ball Handling | Wet pickup, evaluated gather and progressive fake with the physical ball. |
| Shooting | Keyboard physical shots, reset and repeat, optional production goalkeeper. |
| Passing | Physical delivery to a teammate, catch, and physical return and catch. |
| Defense | One-arm block, an attempted physical steal with an out-of-range result, and an opposing shot feed. |
| Goalkeeper | Selectable keeper without possession and repeatable physical incoming shots. Normal save resolution uses the production keeper. |

The same camera switches between gameplay and movable inspection. Pointer drag, wheel and simulated two-finger pinch passed. The input projection stays fixed during inspection. Focus moves among body, shoulders, hands and legs. A shallow underwater angle uses existing transparent rendering. Pause suspends the real simulation and the UI still accepts exit. Slow motion remains deferred.

The Windows Boot walkthrough used real pointer events, gameplay keyboard events and simulated touchscreen events at landscape Game view size. It verified no retained dry camera/target in practice, removal of practice camera, athlete and ball on return, one gameplay camera and audio listener after reentry, restoration of time/audio pause, unchanged progression snapshot, and the draft cap state on return. Physical mobile hardware, the OS Back key and notched layouts remain outside this test. [Walkthrough video](Evidence/Milestone33A6/Practice-Pool-Workflow.mp4) · [Runtime checks](Evidence/Milestone33A6/Practice-results.txt) · [Architecture](INTERACTIVE_PRACTICE_POOL_ARCHITECTURE.md)

## Saved Quick Match regression

Windows shared-arena staging covered physical wet pickup and hold, sprint dribble and stop-to-gather, compact, medium, full and low hip-load shots, both goalkeeper outlets, aggressive fake at three pacing targets, fatigue drop and rebuild, and immediate fake-to-pass and fake-to-shot. Field defense verified right and left presentation, a physical deflection, human and tactical steals, a deliberate miss, a dislodged dribble, swept pass interception, normal dry receive and ordinary close-contact officiating. Both keepers tracked, caught and deflected representative shots. One late lateral shot missed on each end. The full save envelope remains for developer review. [Field fixture](Evidence/Milestone33A6/QuickMatch-Field.txt) · [Keeper fixtures](Evidence/Milestone33A6/QuickMatch-Keepers.txt) · [Shot fixture](Evidence/Milestone33A6/QuickMatch-Shooting.txt) · [Fake fixture](Evidence/Milestone33A6/QuickMatch-Fake.txt)

## Rendered evidence and performance

The original pre-change production run captured 14 athletes moving and close frames for crawl, ball impacts, sprint and treading. The corresponding Windows Editor rerun measured both hands and the retained bounded budgets. Refer to the videos and frame samples to review timing and immersion. Main-thread and GPU numbers include Editor overhead. [Evidence](Evidence/Milestone33A6/) · [Performance and known limits](WATER_RENDERING_PERFORMANCE.md)

## Preservation and next milestone

The original arena GUID is `5c4d3741df6b7f54e8cfd34d391d78d1`. The scene, ball assets, athlete prefab and its editable Blender and original Meshy sources, and Android profile configuration are preserved. The serious hip and upper-thigh deformation is still open, along with the related shoulder, hands, feet, equipment and land-movement backlog. No additional athlete was processed. The reordered roadmap in plan.md keeps 33A.5E after 33A.6, followed by 33A.7A, 33A.7B and 33B. No work began on 33A.5E. No Git writes occurred. [Manual review](MILESTONE_33A6_MANUAL_TEST_GUIDE.md) · [Changed-file manifest](MILESTONE_33A6_FILES.txt)
