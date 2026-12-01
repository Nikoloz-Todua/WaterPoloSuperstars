# Pilot swimming and throwing presentation

The pilot uses the existing head-up freestyle and sprint clips and the authored flutter layer. Free-stroke hand alignment runs after animator and procedural posing and before hand-contact sampling. Curl and finger geometry stay driven by the current rig. Sprint presentation ramps the sprint component of the blend parameter over about 0.18 seconds. The motor still uses its current sprint activation, stamina, speed and dribble behavior.

The base graph uses a time-driven Animator in Normal update mode, an in-place locomotion blend tree at Move 0/1/2, a 0.16-second Move damping setting and a separate action layer. The Rigidbody uses Interpolate. The visual update reads physics velocity and the existing evaluated pose. No periodic restart command was found in the steady production locomotion path. The comparison viewer removes the normal controller while it manually samples its clip, so advancing evidence shows the named clip.

The pilot applies loaded shoulder surface corrections through the existing evaluated shot prep, acceleration, release and 0.22-second follow-through. Charge and physical release timing remain owned by the existing ball path. Wrist alignment is limited to free strokes. The loaded palm contact uses the existing 33A.1 relief target with the integrated body.

Use the comparison's normal and sprint cycles to inspect reach, entry, catch, pull, push, exit and recovery. Use the live fixture to inspect transitions, cloth, wrist and body lean in the actual motor and water. The animation library and existing Blender Actions are available for an authored motion pass if the development review calls for one.

`Tools/Art/AuthorPilotSwimHands.py` creates `SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_AquaticMotion_33A2.blend` with editable normal and sprint wrist-aligned Actions. The new Actions preserve the input body's animation and key both hands at the original sample rate. Their half-frame sampled peak bend is about 19.2°. Unity uses the scoped procedural alignment on the established animation clips. The new Blender Actions are available for further authored refinement.

[Frame pacing, matched phases and shots](Evidence/Milestone33A2/)
