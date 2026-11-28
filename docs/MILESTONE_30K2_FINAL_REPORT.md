# Milestone 30K.2 final report

The center-play foundation and temporary two-post offense are implemented in the production gameplay code. Focused Windows Editor runs verified legal rear contact, a live move into fronting, physical wet reception by the center and by the defender in separate runs, three deliberate center finishes, the ordinary offensive push-off, and an open-side drive with formation recovery. The exclusion and delayed-penalty cases remain open. The recorded views are available for the developer's visual review.

## Task A · Center play

- The center adjusts its working position from the actual attacking goal, ball angle, shot clock and fronting defender. The marker uses rear coverage, either side shade or a physical route to the front. Existing planar contact resolves separation. The motor applies bounded resistance toward the opposing body and keeps lateral, turning and escape input available. Motor capability and stamina contribute to the contest. Dedicated strength and center technique ratings are deferred.
- Close contact blends torso bracing and independent sculls on the production eggbeater and 66-bone rig. No authored prerequisite was found for this first overlay, so there is no new Blender Action or imported rig. The inspection-camera sheets show the poses and transitions. The more forceful paired effort and step-out presentation need developer review.
- A directional wet pass may use a screened placement on a reachable center side. The existing queue carries the placement into physical flight. The center and its marked defender can pursue the same real landing, and BallController decides acquisition. The close normal shot can use a compact step-out after the intended center wins that wet entry, a rear-facing right-hand backhand, or a side-on turning finish. Each has a different evaluated hand path. Selected human players still require a valid explicit pass or shot command. Shot variants already attached to explicit shot types keep their normal route.
- MatchRules adjudicates a confirmed palm/body contact from the existing contact command and uses the current phase, possession, position and shooting context. The validated path is an ordinary offensive push-off. The center hold and rear-interference paths remain incompletely verified. The center-specific goal-area check uses the post-defined region, ball line and a short dwell. Coverage of exceptions is limited and has no dedicated passing fixture outcome.

## Task B · Team tactics

- The shared team tactic samples about every 0.20 seconds. It screens both candidate sides by passing direction, range, lane clearance, receiver reach, defender clearance and keeper position. Denied entries can fall through to ordinary circulation or a different attacking decision. When the shot is poor, a center can choose an open perimeter outlet. The new center placement is for wet entries. Ordinary dry, elevated and lob passes retain their existing eligibility and targeting.
- Perimeter support gives the center working room. When wide possession creates an open route and enough time remains, the attack can reserve a far-side gate, shift the primary center to the other post, and let an eligible unselected driver become a temporary second center. Numerical eligibility changes, a blocked route during the drive, a shot, loss of possession or an expiring opportunity can clear the roles. The test verified distinct marks and cancellation on a deliberate shot. Other cancellation paths were inspected in source.
- Press and Zone share the existing assignment pass. Primary and secondary center threats reserve distinct markers. Incumbent assignments carry a commitment cost. The remaining defenders retain perimeter or help coverage through the established tactics. The paired defender assignment is verified in the tested formation. A deliberate Press/Zone comparison and a separate live assignment exchange remain open.

## Ownership and research

BallController (−140), goalkeeper interception (−120) and PrototypeMatch (−100) keep their existing fixed order. PrototypeRoster (−80) refreshes both team contexts immediately before the existing SwimmerContactSolver. SwimmerMotor remains the only movement pipeline. The procedural pose and existing replay recorder read the evaluated athlete. BallController owns physical acquisition and release, MatchRules owns adjudication, PrototypeMatch owns phases and PlayerSelection owns human selection. No HUD controls, scene serialization, roster assets, progression data or Animator Controllers were changed. [Technical architecture](PROFESSIONAL_CENTER_PLAY_AND_TACTICS.md)

Reviewed the official **26 November 2026** World Aquatics Competition Regulations, Part Six, through the full PDF downloaded from the official publication page. Relevant sections include advantage, push-off and goal-area offenses, holding and restriction, probable-goal prevention and rear interference on an ongoing shot. The project uses the narrower current goal-area geometry and the separate 6 m penalty corridor. The classifier is limited to the contact the simulation can observe. Sinking, ball-under and more general restriction still need their own validated observations. Coaching sources informed active legs, rear and side leverage, fronting, leg-driven separation and the open-center drive. [Research links and article numbers](MILESTONE_30K2_DIAGNOSTIC_REPORT.md)

## Focused verification

Each row is a short production-arena run or a manual fixture explicitly left open. Unity advanced during the captured frames. No full match was run. Personal developer approval is pending throughout.

| Fixture or regression | Actual result |
| --- | --- |
| Center versus Rear Defender / Legal Contact Without Foul | Passed in the rear fixture. Closest root separation 0.78 m, largest sampled root step 0.06 m, marker travelled 1.54 m, no whistle. Rendered and inspected. The dedicated legal menu remains available. |
| Center Defender Fronting | Passed. The marker travelled 3.25 m, reached the ball side, held the front within the test window and no whistle occurred. Closest separation 0.68 m. Rendered and inspected. |
| Establishing Position / Left and Right Side Defense / Center Regaining Position / Center Disengagement and Recovery | Fixtures available. The fronting sheet shows a recovering and reorienting center. Standalone posture, bilateral side and human disengagement outcomes were not individually asserted. |
| Center Wet Entry Pass / Intelligent Wet Entry Targeting | Passed through the center entry fixture. Real wet placement was 0.93 m from the starting center. The selected center acquired through normal pickup and made no automatic release. Rendered and inspected. Standalone intelligent targeting menu available. |
| Step-Out and Immediate Shot | Passed. After physical acquisition, deliberate input released one `CenterStepOut`. Rendered and inspected. |
| Backhand Center Shot | Passed. One `CenterBackhand` release from human input with the swimmer remaining rear-facing. Rendered and inspected. |
| Turning Center Shot | Passed. One deliberate `CenterTurn` release. Rendered and inspected. |
| Defender Winning Entry Pass | Passed after the probe tracked the rolling ball following splash. The selected defender physically gained exclusive ownership and retained human control without an outgoing release. Rendered and inspected. |
| Center Offensive Foul | Passed. Actual reach was adjudicated as `Ordinary / Push` and awarded White the free throw. Rendered and inspected. |
| Defender Exclusion | Failed the specified outcome. The closest monitored hand gap was 0.219 m in the latest run, above the contact threshold. The referee did not whistle. |
| Center Penalty Situation | Failed the specified outcome. The shot scored. The fixture never observed the pending penalty and did not verify the rule outcome or duplicate-event protection. |
| Wing Drive and Center Rotation / Double-Center Attack / Failed Drive and Formation Recovery | Passed in the double-center fixture. BlueField3 reached the far post, attackers stayed 3.28 m apart, the marks were distinct, and an explicit shot cleared both temporary roles. Standard Game View rendered and inspected. A deliberately blocked drive was not separately verified. |
| Perimeter Center Support / Blocked Entry and Ball Circulation / Center Kick-Out Pass | Menu fixtures available. Perimeter shape was visible in the double-center run. Standalone circulation and outlet decisions were not asserted. |
| Defensive Assignment Switching / Press and Zone Help Defense | Two distinct simultaneous assignments verified in the drive. Standalone covering switches, Zone help, reverse ends and eligibility change were not individually asserted. |
| Continuous lateral fake regression | Passed the existing Windows probe. A 6.65-second hold, protected travel and rotation, concurrent simulated touches, touch cancel, tap, release, fake-to-shot/pass and loss of possession. |
| Other relevant regressions | Standard movement, receiving, selection, physical shooting, scoring and free-throw transition were exercised incidentally by the targeted runs. Dedicated steal, keeper, pause, fatigue, goal-area and replay cases remain unrun. Windows Editor performance was not profiled in this session. Android testing remains open. |

## Rendered evidence and manual inspection

- [Center Contact and Fronting](Evidence/Milestone30K2/Center-Contact-and-Fronting.jpg) shows the rear guard and the marker taking the front with advancing frames from the close inspection camera.
- [Wet Entry and Step-Out](Evidence/Milestone30K2/Wet-Entry-and-Step-Out.jpg) shows real flight, pickup and deliberate release.
- [Center Finishes](Evidence/Milestone30K2/Center-Finishes.jpg) shows the backhand and turning setups and releases.
- [Defender Wins Entry](Evidence/Milestone30K2/Defender-Wins-Entry.jpg) shows the defender pursuing an opposing entry and taking control after normal pickup.
- [Offensive Contact](Evidence/Milestone30K2/Offensive-Contact.jpg) shows the off-ball attempt and the White free-throw state.
- [Drive and Double Center](Evidence/Milestone30K2/Drive-and-Double-Center.jpg) follows the rotation and shot-triggered exit from the standard gameplay camera.

Open **Tools > Water Polo > Test Lab > Center Play** or **Tools > Water Polo > Test Lab > Advanced Team Tactics**. The guide lists all 24 exact entries, staging and controls. Use **F8** to switch camera and **C** to change the selected field player. Use **T** in the staged wet-pass entry or **Q+B** with directional aim for a regular wet pass. Pursue the real landing with the joystick or movement keys. Turn toward goal and tap **Space** after winning the entry. The defender-win setup gives control of the marker. Move into the landing area while the ball is in flight and use the existing contact opportunities. For rules review, **G** requests the off-ball body action and **H** is the existing defensive challenge. [Manual test guide](MILESTONE_30K2_MANUAL_TEST_GUIDE.md)

## Saved state and continuation

Unity 6000.6.7f1 compiled. The current Console had 0 errors and 0 warnings. The Editor is in Edit Mode with a clean `OlympicMatchArena.unity` and `Assets/Scenes/Boot.unity` as the normal Play entry. All verification processes stopped. The production arena GUID is `5c4d3741df6b7f54e8cfd34d391d78d1`. The initial and final arena SHA-256 were `D56ACEEBF0923F53F70EB3D6B371D7B18FB2DB3AADFAC41F99A8547D51A6F2EF`. The initial and final real profile SHA-256 were `13ABCECDA5A7472B855C0C1323F0F3C209A19A66D4D4977DE2379244CB88E0B4`.

See the [exact changed-file inventory](MILESTONE_30K2_FILES.txt), [live handoff](MILESTONE_30K2_LIVE_HANDOFF.md) and [diagnostic report](MILESTONE_30K2_DIAGNOSTIC_REPORT.md). No Git write operation was performed. The pre-existing `old-plan.md` and `tatus` were left alone.

Review the paired pose and right-hand finish in a short manual run. Continue with a measured contact frame in the exclusion and delayed-penalty cases, then verify both attacking ends, Zone help, and representative replay and fatigue behavior. Milestone 30L remains outside this handoff.
