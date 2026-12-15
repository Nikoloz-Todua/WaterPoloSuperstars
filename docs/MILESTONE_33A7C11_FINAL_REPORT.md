# Milestone 33A.7C.1.1 report

Started from HEAD `ee0285ca5b537577b465bf1ea5f868e2b2841c25` with the accepted 33A.7C.1 changes already in the working tree. Production remains Boot → Play → Quick Match in the existing OlympicMatchArena scene. No Git writes or source athlete edits occurred.

## Corrections

- Both original world-space tactical formation presentations again follow starter warm-up. The existing canvas, card design, pitch locations, camera glide, staggered rise and exit are retained. Names and ratings use the match's occupied starter slots and effective levels, including the opponent's existing assignments. The cards also display each assigned cap and tactical position with one captain and one goalkeeper per side.
- Captains approach, exchange both flags, complete the greeting, release, turn and walk forward to the team marks. The separately timed team applause starts once they return. Seeded staggered palm-target bursts run alongside separate gaze and acknowledgment.
- Land poses distribute attention, waves and shoulder or wrist preparations across more athletes. The gait still uses the production human rig and distance-driven stride. Pivot steps give low-speed turns their own foot placements, and the knee solve follows part of the authored bend. The existing stance lock, rear tunnel composition, arena color, reserve staging and starter aquatic choreography carry forward.
- The restored presentation adds time for both formations, a full captain return and the dedicated applause beat.

## Restart investigation

A fresh production Quick Match reached genuine slow motion at scale 0.938. Exiting restored 1.000 scale and the exact 0.020 s physics step. The staged repeat after an induced exclusion still stalled earlier in SprintSetup. The diagnostic found Blue's goalkeeper at (1.403, 0, -12.100) against its start station (2.540, 0, -12.740). The formation remained unsettled for 20 seconds and the ball was unavailable. This isolates the observed failure to staging after this sequence of in-place restart trials. It does not establish that an ordinary opening or the slow-motion exit path regressed. No opening sprint code changed. [Staged lab](Evidence/Milestone33A7C11/Contact-lab.txt) · [Fresh exit](Evidence/Milestone33A7C11/Fresh-slow-motion-exit.txt)

## Verification limits

Walking and hand quality still require developer visual judgment. The contact probe samples fitted palm centers, not fingertip surface penetration. Foot metrics use flat-support proxy points and do not represent all swing or toe clearance. Android and iOS hardware were not tested.

## Verified in production

- The final unskipped Quick Match took **60.87 seconds** to opening setup and advanced to live possession. It showed both restored seven-card formations, preserved the rear and diagonal walkout views, seated sixteen reserves after the empty opening overview, and kept all fourteen starters in entry and warm-up. The sampled warm-up recorded four passes, four catches and two shots, followed by cleanup to one competition ball.
- Both pennants transferred and the captain greeting registered. Both captains reached their own team marks. Twenty moving return samples showed zero backward travel. Twelve athletes registered opposed palms within 20 mm during applause. The focused advancing palm probe reached about 6 mm at contact with opposed normals on those twelve athletes.
- The full-cast walk sample averaged 0.89 m/s and recorded a 34.9 mm maximum flat-support excursion, compared with 154.6 mm in the previous milestone's different-seed run. In the same-run controlled comparison on two matching routes, p95 was 32.64 mm with the legacy contact settings and 4.85 mm with the revised settings. The flat-support probe recorded 0.0 mm vertical penetration at its precision.
- Six skips passed on the restored layout before the final hand and settling timing tune. This included simulated Backspace in the overview, the applause Skip Intro button callback and direct skips in both formations. An ordinary shot, goal, advancing replay, centre restart and Practice Pool smoke also passed during the correction.
- Final strict compile and all six existing Edit Mode tests passed. The final Console reported no current errors or warnings. Unity is in saved Edit Mode on OlympicMatchArena with Boot as normal Play entry and scale 1. The arena GUID, real profile and backup were preserved.

Both default Quick Match teams draw their occupied starter definitions from the same existing catalog. Their names can therefore repeat across teams while role, cap and team binding stay specific to the match. No opponent roster redesign was part of this correction.

[Full video and evidence](Evidence/Milestone33A7C11/README.md) · [Manual review](MILESTONE_33A7C11_MANUAL_TEST_GUIDE.md)
