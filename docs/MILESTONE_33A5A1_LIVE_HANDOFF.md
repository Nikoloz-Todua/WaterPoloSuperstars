# Milestone 33A.5A.1 live handoff

## Awaiting developer visual sign-off

The production WPS Athlete 002 prefab is wired to the corrected `StudioAthleteArticulation.fbx`. The active editable art remains `NextGenerationPilot_33A4C.blend`. The structural pass transfers weight between pelvis and same-side femur on 217 source vertices. The fitted leg driver crossfades four new contour keys, replacing eight historical hip keys. It retains the seated and 33A.4C articulation keys that still help. All bone bind frames, source positions, topology, UVs, existing shoulder and scalp targets, and fitted cap and number have been audited.

Unity compile, production validation, 288 matched Studio samples, a 91-step flexion sweep, unilateral sweeps and normal Quick Match passed. The match used the shared mesh on all 14 starters and retained 16 reserve actors. The pointer-handler swim/sprint run preserved the real profile and backup. Boot is the normal Play entry. Unity is in saved Edit Mode.

The deepest rear three-quarter crease and upper quad contour are visually improved in the matched crop. Compression remains concentrated at maximum flexion and increased by the triangle threshold measure. Review **Sitting > Legs** at **¼×**, pause near 1.50 s, and compare the side and rear three-quarter sheets. Then review the alternating hips in Eggbeater and the other required poses. Keyboard movement and phone behavior remain for manual review.

To reproduce the authoring fit, retain the baseline 33A.5A asset and Unity calibration. The in-progress rollback snapshot and raw capture data are in the local ignored `Temp/Wps33A5A1` directory and can be regenerated while the baseline is available. The fitter stages its output there and the Unity binding entry applies the pruned corrective profile to the shared prefab in Edit Mode. Review the final report before any further anatomy work.

[Final report](MILESTONE_33A5A1_FINAL_REPORT.md) · [Manual guide](MILESTONE_33A5A1_MANUAL_TEST_GUIDE.md) · [Diagnostics](HIP_DEFORMATION_STRUCTURAL_DIAGNOSTICS.md) · [Evidence](Evidence/Milestone33A5A1/) · [Exact files](MILESTONE_33A5A1_FILES.txt)
