# Professional coaches and team presentation

The production OlympicMatchArena uses two independently posed team coaches. Both are rendered from the same supplied model. Their polos have different colors, their timing and observation are independent, and their facility association follows the current defended ends.

## Source and runtime assets

The five original files remain in `SourceAssets/Coaches/WPS_Coach_001/Meshy_AI_Navy_Polo_Athletic_Outfit_20261129_texture_fbx/`. The filename stem is `Meshy_AI_Navy_Polo_Athletic_Outfit_20261129_texture`. The set is one FBX, its base-color PNG and the normal, roughness and metallic PNGs. The import was a closed single A-pose mesh, with one UV layer and one material, 5,200 welded vertices and 10,396 triangles. Blender measured 1.820 m, facing −Y with world-level soles and unit scale.

The editable rig and packed source PBR images are in `SourceAssets/Coaches/WPS_Coach_001/Blender/WPS_Coach_001.blend`. The production model is `Assets/Equipment/ProfessionalCoach/WPS_Coach_001.fbx`. The export retains 10,396 triangles and 1.820 m of bind geometry. Blender fit an independent copy of the reference hierarchy to the coach's arms and legs, aligned the arm mesh for the Humanoid calibration pose and applied up to four normalized regional weights. Camera inspection shows viable standing, bent knees, arm swing and a direction cue. The hands are palm-weighted. Close finger articulation and extreme shoulder poses need their own art pass.

To regenerate, open the existing `PoolsideOfficial.blend` read-only in background Blender and run `Tools/Art/PrepareProfessionalCoach.py`, which saves the separate coach blend and runtime FBX. Then run **Tools > Water Polo > Arena > Set Up Professional Coaches** in saved Edit Mode. Unity builds its own valid Humanoid Avatar through the shared naming map. The athlete Avatar, blend, clips and production skeleton remain independent.

## Materials and movement

`CoachColor.png` holds the original surface color and a polo-only alpha mask derived from its UV-mapped garment region and fabric chroma. The opaque coach shader blends team color through that mask while retaining fold and seam shading. `CoachNormal.png` imports as a normal map. `CoachMetalSmooth.png` packs the source metallic value in red and the inverted, bounded roughness in alpha. Both are interpreted as data. The two Unity appearance assets share the geometry and all three textures. The color path uses sRGB and the Android override follows the existing 1024-wide ASTC character convention. Desktop imports retain the 2048² maps.

Both actors retarget the existing Humanoid WPSDeckStand and WPSDeckWalk Actions. The route controls physical position. The sampled gait uses distance and current stride, with the established deck contact solver on the coach ankle and toe measurements. Torso and head observation, a brief controlled arm cue and separate timing layer over the pose. Poolside gaze follows the live ball. Folded-arm and hands-behind-back posture variants remain to be authored. During the introduction both coaches travel down their corresponding lanes and turn outboard during lineup. The camera then shows the human team's coach from a front-side angle.

The same transforms become poolside staff when the introduction closes. The cut places each coach on a clear dry mark beside the assigned facility. A continuously filmed journey from the entrance deck to the bench remains open. Halftime facility selection uses the existing end assignment. Coaches have no play colliders, motor, inventory, input or roster identity. The appearance asset references the model, named identity and team material for later staff customization.

[Technical evidence](Evidence/Milestone30K3A/) · [Test Lab guide](MILESTONE_30K3A_MANUAL_TEST_GUIDE.md)

