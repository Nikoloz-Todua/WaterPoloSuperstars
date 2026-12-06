# Milestone 33A.5C — Hand contact and upper-body motion

WPS Athlete 002 is saved as the shared Athlete Studio and Quick Match default. The candidate refits the fingers and palm, aligns dry reception with the physical catch, and updates the throwing and swimming upper body. The match ball remains 220 mm in diameter. This is a developer visual-review candidate.

## Hand contact and timing

- The original skin could leave distal vertices attached to the palm or a neighboring finger. The Blender fit follows connected digit surfaces and accounts for duplicate vertices at UV seams. It changed 760 hand-skin vertices across both hands. A sphere fit supplies the palm position, thumb opposition, and three joint rotations per digit. The close comparison shows the revised fingertips through four angles. [Studio possession](Evidence/Milestone33A5C/Studio-Possession.jpg) · [Studio Game view](Evidence/Milestone33A5C/Athlete-Studio-Game-View.png)
- The field pose tips the palm up in settled possession. The fingers start open in reception, close from the base joints through the distal joints during absorption, brace through a fake or load, and open in follow-through. At the sampled Studio possession frame, the wrist bend decreased from 55.0° to 36.1° and the upward component of the palm normal increased from 0.53 to 0.87. [Pose samples](Evidence/Milestone33A5C/Studio-pose-samples.csv) · [Fake](Evidence/Milestone33A5C/Studio-Fake.jpg)
- Studio demonstrates the catch at chest height so the palm stays visible through contact. The live arm solve takes the real incoming center and calculates a reachable wrist target. BallController still owns catch eligibility, possession, gather timing and release. The visual solve runs before the existing evaluated grip commit. [Studio receive](Evidence/Milestone33A5C/Studio-Receive.jpg) · [Quick Match pass and catch](Evidence/Milestone33A5C/Live-Pass-and-Catch.jpg)

## Upper-body motion and deformation

Pass and shot poses interpolate the hand frame and share axial rotation between wrist and forearm. The right clavicle leads the reach. The fitted overarm shot releases slightly farther from the head and lower than the starting pose. Seventeen localized corrective shapes support the right shoulder and armpit, elbow and forearm, and wrist in the evaluated field poses. They use the resulting joint rotations and return to zero in Standing, Swimming and Sprint. [Pass comparison](Evidence/Milestone33A5C/Studio-Pass.jpg) · [Shoot comparison](Evidence/Milestone33A5C/Studio-Shoot.jpg)

The offline fit used 43 evaluated Studio samples. Across the shoulder patch, non-adjacent triangle crossing pairs summed to 1,458 with the new correction and 1,584 on the same poses before that correction. The elbow patch's fifth-percentile edge-length ratio went from 0.692 to 0.715. The shoulder patch's 95th-percentile stretch ratio rose slightly from 1.413 to 1.420, and wrist patch ratios were nearly unchanged. The visible wrist change comes primarily from the pose and roll distribution. Some tight armpit folding remains around the most elevated delivery poses. [Surface fit measurements](Evidence/Milestone33A5C/Upper-surface-fit.json)

Swimming and Sprint use collarbone elevation and protraction driven by each arm's recovery and reach. The neck yields with that motion while the head largely retains its authored gaze. The matched front, side and rear three-quarter rows show the changes through three phases of each stroke. [Swimming](Evidence/Milestone33A5C/Studio-Swimming.jpg) · [Sprint](Evidence/Milestone33A5C/Studio-Sprint.jpg)

## Windows Editor verification

| Check | Observed result |
| --- | --- |
| Athlete Studio | The movement and ¼× buttons advanced Receive, Pass, Shoot and Fake at 0.250×. Captured 29 pose samples, including four close possession angles and three views each of Swimming and Sprint. The color, stripe, cap and reset pointer checks passed. |
| Settled live possession | Three headings at 0.00 mm ball-to-grip center error. Sampled palm clearance was about 0.93 mm, and maximum sampled finger intrusion was 0.95 mm. Points on each digit reached within 3 mm of the ball. |
| Physical pass and receive | Staged human passes of 3.4 m and 8.5 m and a TacticalAI pass of 6.2 m transferred the real ball to their receivers. The first evaluated catch samples were 0.0 mm from the solved grip center. The receiver of the longer pass launched a quick shot. |
| Fake and shot | The fake kept exclusive possession. The following shot launched once. Quick, medium and full charge each released through the same authoritative path. |
| Existing gameplay | The joystick and Sprint pointer handlers moved the selected player in the normal Quick Match route. The staged wet center entry, backhand, canceled charge and steal also completed. |
| Production binding | Fourteen arena starters and sixteen reserve actors were present. Blender comparison confirmed the same 66 rest bones, 6,524 body vertices, 13,044 body polygons, all prior 52 shape keys, UVs, materials, cap and number meshes. Weight changes were confined to hand and finger groups. |

The isolated Quick Match checks returned to MainLobby with matching hashes for the real profile and backup. The sampled launch origin matched the evaluated hand center for all four passes and six shots. [Verification record](Evidence/Milestone33A5C/Verification.txt) · [Live possession](Evidence/Milestone33A5C/Live-Possession.jpg) · [Receive into shot](Evidence/Milestone33A5C/Live-Receive-to-Shot.jpg) · [Fake into shot](Evidence/Milestone33A5C/Live-Fake-to-Shot.jpg) · [Charged shot](Evidence/Milestone33A5C/Live-Charged-Shot.jpg) · [Release trace](Evidence/Milestone33A5C/Release-trace.csv)

The source comparison and matched Standing renders cover the saved art and the visual baseline. The gameplay fixtures stage specific player positions. Pass and catch contact frames used a 20 ms capture step after variable Editor pacing skipped some approach frames in the first recording. Continuous contested play, additional receive angles, and Android performance remain open. The field-arm work uses sparse imported blend shapes and runs in active contact poses. [Standing comparison](Evidence/Milestone33A5C/Studio-Standing.jpg) · [Source comparison](Evidence/Milestone33A5C/Source-invariants.json)

Unity was returned to saved Edit Mode with **Boot** as Editor Play entry. The candidate retains the existing arena, ball authority, hip/thigh fit and customization interface. No Git writes took place. [Manual test guide](MILESTONE_33A5C_MANUAL_TEST_GUIDE.md) · [Changed-file manifest](MILESTONE_33A5C_FILES.txt)
