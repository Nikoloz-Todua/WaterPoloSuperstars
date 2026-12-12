# Production athlete architecture

The permanent Practice Pool shares the current WPS Athlete 002 rig, fitted garment, calibrated hands and water presentation. The original production arena and dry Studio keep their separate roles. [Practice architecture](INTERACTIVE_PRACTICE_POOL_ARCHITECTURE.md)


## Shared appearance

The current 33A.5C.2 prefab retains the same mesh and source. Its hand data includes carry and water-surface fits and sparse clearance points for early release. Field and goalkeeper control share the evaluated pose. The keeper's swept save pose stays on its existing path. [Current contact architecture](CONTEXTUAL_BALL_GRIP_AND_RECEIVING.md)

The current visual definition is `Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab` (GUID `a5a7f291dadfc4d4fb8f141992795d96`). It is the renamed 33A.4C prefab. Both the MainLobby Athlete Studio catalog and the 14 saved arena visual instances reference this asset.

| Asset | Role |
| --- | --- |
| `StudioAthleteArticulation.fbx` | 13,044-triangle integrated body, fitted cap and number carrier, 66-bone Humanoid Avatar and 68 body shape keys |
| `Studio Skin.mat`, `Garment Mask.png` | Source maps, fitted garment and optional stripes. The garment mask gates the recolor. |
| `Studio Cap Fabric.mat`, `Studio Cap Trim.mat` | Shared cap materials. Field team tints and red keeper overrides use indexed renderer property blocks. |
| `Chalk Number.mat`, `Ink Number.mat`, `CapNumbers.png` | Shared atlas. Blue and keeper caps use chalk. White field caps use ink. The active roster or presentation identity selects the atlas cell. |
| `Authentic Athlete Preview.overrideController`, `Studio Swim.overrideController` | Production controller structure and approved stroke overrides |
| `StudioHeadUpFreestyle.fbx`, `StudioSprintFreestyle.fbx` | Current Humanoid crawl and sprint takes |
| `NextGenerationPilot_33A4C.blend` | Editable body, fitting and correctives |
| `WPS_AquaticMotion_33A4.blend` | Editable swimming Actions. Deck, bench and ceremony Actions retain their own source libraries. |

The body and art components live on the shared prefab. Each arena instance adds `RiggedSwimmerVisual` with its existing swimmers, ball, pool, and match references. Its local alignment pivot preserves the approved immersion and grip positioning. The existing late-update sequence evaluates the hand fallback at 175, live rig and evaluated ball grip at 180, surface correctives at 190, then replay at 310. The fitted leg component supplies live kicks, the seated pair and the independent 33A.5A.1 hip contour crossfades. Animator root motion stays off. Collection definitions, ratings and roster IDs remain owned by the existing match and offline hub. [Hip fit](MILESTONE_33A5A1_FINAL_REPORT.md)

The hand skin uses connected-digit weights from 33A.5C. The 33A.5C.1 anatomical grip and higher preparation are shared by field possession, receive, pass, shot and fake. The evaluated right arm drives the refitted shoulder, elbow and wrist channels at 190. The older right shoulder relief fades during calibrated field contact. The stroke driver adds upper-back, collarbone and neck motion in crawl and sprint. BallController maintains the physical grip and receives the surface path only while controlling the existing ball. [Current report](MILESTONE_33A5C1_FINAL_REPORT.md)

## Presentation

- **Athlete Studio** instantiates the same prefab in its isolated camera stage. The Studio's manual PlayableGraph owns preview time. Its local kit draft is independent of the match palette.
- **Prematch and warm-up** copy the active starter renderers and rig. The existing cast owns all deck choreography, aquatic entry, practice balls, formation, and camera timing. It uses the current Humanoid Avatar, fitted crawl and aquatic pose, shoulder and hip corrections, and the match kit.
- **Reserves** copy the appropriate team and role, preserve seating and reaction logic, and print the reserve number. They evaluate fitted hip and shoulder deformation over the bench pose.
- **Physical exchanges** use the same presentation actors. The match rules continue to own departure, crossing, admission, identity swap and sanction timing. A roster cap change refreshes the live visual. Goalkeepers retain their separate tactical and physical authorities.
- **Replay** stores sampled transforms, identity cap cells and body blend weights in a bounded history. Blend weights use one byte per shape per sample. Playback uses render-only copies and interpolates weights alongside pose. Coaches, referees, field authorities and the physical ball have no replay duplicates with gameplay behavior.

**33A.5B field ball handling.** `AthleteHandPresentation` serializes Athlete 002's wrist-local palm anchor and per-joint fits for both hands. `WaterPoloThrowPose` uses the right fit for relevant field-player and Studio actions. The live visual driver commits the evaluated ball center to `BallController`. Arcade timing, pickup, catching, scoring and ownership remain under their existing authorities. The normal arena uses a 0.220 m competition sphere and its branded mesh. Replay's existing transform samples include the fitted finger rotations and ball render scale. [Grip and ball dimensions](PROFESSIONAL_BALL_HANDLING.md)

## Preparing another athlete

Keep the original model, texture set and garment in its source folder. Fit a compatible body-specific Avatar, verify joint paths and bind pose, then author that body's garment mask, cap and corrective calibration. Retarget the shared Humanoid motions and test physical reach, swimming and ceremonies before adding the definition to a roster or Studio listing. Athlete 002's current 1.90 m setup and corrective data are specific to its fitted body. Future Practice Pool can instantiate the shared visual prefab with a local presentation and control context.

Use [the athlete preparation pipeline](REUSABLE_ATHLETE_PRODUCTION_PIPELINE.md) and [current development tools](CURRENT_DEVELOPMENT_TOOLS.md).


## Milestone 33A.7A.2 verified bindings

Normal Quick Match and Practice Pool resolve the same shared prefab, Studio Swim override, fitted hands, live leg driver and post-pose correctives. Studio and walking ceremonies share WPSDeckWalk. Ceremony timing follows route distance and fitted contacts. The production read confirmed 68 body shapes. The Curvature trial FBX stays isolated on verification actors. For the exact per-route pose and ball ownership comparison, see the [production report](MILESTONE_33A7A2_FINAL_REPORT.md).
