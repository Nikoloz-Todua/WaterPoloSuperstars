# Athlete Studio architecture

The dry Studio now provides **Practice Pool** under the viewport. The practice scene uses live physics and restores the draft on return. [Practice architecture](INTERACTIVE_PRACTICE_POOL_ARCHITECTURE.md) ? [Walkthrough](MILESTONE_33A6_MANUAL_TEST_GUIDE.md)


The 33A.5D Goalkeeper preview cycles high central, high left, high right, low left, low right and descending lob reaches before the surface grip and outlet. Block and Steal alternate left and right, and the Hands camera follows the active hand. The sequences use the calibrated production arm and digits with choreographed dry ball movement. [Manual review](MILESTONE_33A5D_MANUAL_TEST_GUIDE.md)

The 33A.5C.2 Receive preview uses the shared reach, catch, yield and return-pass solve. The existing Goalkeeper control illustrates the lower water fit and distribution after the save lead-in. Hands framing follows the wrist and nearby ball. Local kit controls continue through the same preview. [Contextual grip and receiving](CONTEXTUAL_BALL_GRIP_AND_RECEIVING.md)

33A.5C.3 keeps the existing movement controls. Shoot rehearses compact, medium, full and hip-load sequences in order. Fake rehearses build, aggressive movement, reduction, recovery and renewed effort through one hold. Goalkeeper shows palm-down water control before raising the ball. The dry stage owns these presentation clocks. [Shot variations](PROFESSIONAL_SHOOTING_VARIATIONS.md) · [Fake effort](PROGRESSIVE_FAKE_AND_STAMINA.md)

## Current production binding

The MainLobby Studio catalog points to `WPS Athlete 002.prefab`, the same appearance bound to all fourteen saved arena swimmers. Studio keeps its separate preview camera, manual graph, input handling and scope-local kit draft. Its shared prefab contains the body-specific Animator and visual components. The scene adds the live presentation driver only to arena instances. Earlier pilot descriptions below preserve the development history. Use **Tools > Water Polo > Development > Rebuild Athlete 002 and Studio Binding** for an intentional asset refresh. [Production architecture](PRODUCTION_ATHLETE_ARCHITECTURE.md)

The current prefab includes the 33A.5A.1 hip fit and the 33A.5C.1 anatomical hand frame and refitted right-arm surface response. Possession, Receive, Pass, Shoot and Fake use the production pose solver and 0.220 m competition ball mesh. Studio offers scripted dry flight and absorption with the shared held grip. Swimming and Sprint apply the shared stroke-driven upper-back, collarbone and neck motion. Quick Match owns physical outcomes. [Ball actions and review](MILESTONE_33A5C1_MANUAL_TEST_GUIDE.md)

`HubView` presents **Athlete Studio** from the Team page and owns its route and Back history. The saved MainLobby points to an `AthleteStudioCatalog`. Each ready athlete entry holds a prefab and height. The initial catalog contains WPS_Athlete_002. The catalog also binds the real source clips, legacy hand-pose modes and the branded ball visual. Unprepared athletes are kept out of the catalog.

## Studio presentation

`AthleteStudioStage` mounts the selected prefab and one three-light dry stage while the page is active. Its dedicated orthographic camera sees the preview layer and renders into a viewport-aspect target up to 640 pixels high. The orbit changes camera yaw and pitch while the athlete keeps a fixed facing. Pointer IDs drive both desktop drag and two-touch pinch. The existing uGUI EventSystem handles the inputs with no global registration from the stage.

The stage owns a manual PlayableGraph. Standing, walking, sitting, eggbeater, freestyle, sprint, block, goalkeeper, jump and celebration use production clips. Possession, shoot, pass, receive, fake and steal reuse the existing procedural pose solver with a local ball visual. Those actions have deterministic preview timing. The shot and pass ball visual leaves the evaluated grip and follows a local display trajectory. Match physics and scoring stay in the match context. Play, Pause, Replay and speed changes are stage-local.

`AthleteHandPresentation` runs before the procedural gameplay visual driver. Legacy action entries select a neutral, open, cupped or stroke pose built from the body-specific bind rotations. Authored hand mode passes clip evaluation through. The old production rig and animation assets keep their existing behavior. The candidate's eight shoulder targets still use `AthletePoseCorrectives`, and six now include local edge-length correction.

Exiting the page disables and destroys the stage, releases and destroys the render texture and destroys the graph. Staged kit bindings unsubscribe when disabled. The screen owns the page-local draft and launches without a profile write.

## Equipment

`AthleteTeamKit` broadcasts one `AthleteKitColors` draft to compatible `AthleteStudioKit` bindings. Kit fields include original-fabric selection, primary and secondary garment colors, cap and trim colors, side stripe, and a future logo reference. Cap resolution accepts an optional competition override, otherwise gives goalkeepers the red variant. The binding reuses shared materials and cached property blocks, with no per-frame material creation. Applying a draft to actual team identities or persisting it will require a future validated hub transaction.

The pilot's source UV atlas uses one two-channel mask. The red channel marks garment coverage and the green channel places the side stripe. The body shader also gates recoloring using the original albedo's chroma near UV seams. Matte fabric keeps the supplied albedo detail and original sculpted garment. Future athletes need their own atlas coverage and design mapping.

The cap shell follows the sampled head surface. Its profile specifies the aperture angle, rear and side coverage, ear center, projected print rectangle and the route beneath the jaw. A cap-only scalp target suppresses small overlaps at the crown. Cap off resets that target and hides the number and shell. Number UVs use the same atlas convention as `AthleteEquipment`.

## Future Practice Pool

Add an alternate stage context at the Studio route. Reuse the selected equipment and orbit surface, but mount the production swimmer motor and ball/keeper/rules interfaces inside an isolated practice session. Keep ownership, contact and physical release with the real match authorities. Use the production water system and avoid official receipts or progression updates. This checkpoint contains only the dry preview.
