# Milestone 30L.1A final report

## Lateral fake

The developer's open session was in `CentreRestartReady`. The selected athlete owned the ball and had a supported evaluated grip. The HUD made PASS available and FAKE unavailable. Both J and FAKE route through the same live-possession gate. The centre restart now says **B / PASS to resume play**. Live-play faking begins once the restart has been taken and the selected athlete owns the ball.

Live play had a separate timing defect. The previous tap completion applied only during the first 0.20 seconds of lift. Releasing after that cutoff but before the outward peak interrupted the gesture, which could leave an ordinary tap or click looking like a slight lift. A measured 250 ms press now finishes the first outward-and-inward cycle. The revised cycle uses a 0.17 s lift, 0.60 s lateral motion and 0.24 s settle. A continuing hold repeats, and release after the first full cycle settles from its current lateral position.

A legal request can wait up to 0.32 seconds for the existing ball gather and evaluated grip. During a sprint dribble, the request prioritizes gather and protected carry. Shooting and passing can still take over from the visible pose. The standing fake uses the existing two-bone arm solve, chest rotation, waterline lift and final palm grip. There is no new Animator state. The revised pose measured **0.408 m** of body-relative lateral travel and **0.000 m** peak error to the evaluated grip during the sampled held cycle. The latter compares the physics/rendered ball to the existing grip target. Individual finger contact and mesh deformation remain part of the future athlete pass. [Broadcast sequence](Evidence/Milestone30L1A/fake-sequence.jpg) · [Outward close-up](Evidence/Milestone30L1A/18-fake-close-out.jpg) · [Inward close-up](Evidence/Milestone30L1A/19-fake-close-in.jpg)

## Physical steal

F and the HUD STEAL both reached the physical challenge path. The old path used the right arm for every reach, tested a short interval against a single sampled ball position, checked the defender's facing against the opposing body root, and broadly rejected rear-side angles. A real reachable ball could move past the only accepted hand or the timing window. The new path chooses the nearer shoulder at the start, turns the upper body toward the ball, and evaluates the actual arm and hand through a continuous relative sweep. Protected approaches still require a clear path past the carrier's body.

| Setting | Before | After in OlympicMatchArena |
| --- | --- | --- |
| Evaluated gesture duration | 0.38 s | 0.53 s, including a 0.20 s recovery fade |
| Time from input to full reach | 0.13 s | 0.105 s |
| Legal hand contact interval | 0.09–0.27 s | 0.078–0.385 s |
| Arm | Fixed right arm | Nearer shoulder, fixed for that attempt |
| Tested reach | Arm pose and center-facing dot ≥ 0.34 | Evaluated arm plus 1.8 m carrier-root cap. Facing dot ≥ −0.05 toward the actual ball. No defender translation from the action. |
| Ball contact tolerance | Radius + 0.035 m at a point | Radius + 0.065 m, swept from adjacent frames. Clean acquisition uses radius + 0.015 m. |
| Body protection | Rear exposure dot below −0.25 blocked outright | Existing −0.25 dot distinguishes rear coverage. The physical lane from shoulder to ball must clear the torso. |
| Recent acquisition protection | 1.0 s | Up to 0.38 s on the evaluated path. Near-goal keeper protection remains in force. |
| Cooldown | 1.6 s | 1.0 s from input at the current arena value, computed as 62.5% of the serialized setting. |
| Outcome | Direct hand transfer on contact | Clean contact can transfer. A glancing or sprint-leading contact can knock the same ball loose, with 0.10 s collection grace and 0.32 s protection against instant reacquisition by the former carrier. |

The saved arena values remain 1.8 m range, 65° legacy facing, 1.6 s cooldown, 1.0 s acquisition protection and −0.25 exposure. The new numbers apply in the shared evaluated reach path for human and AI. Existing tactical AI decision restrictions, ordinary stamina costs and player attributes remain in place. FOUL uses the separate torso reach and MatchRules. BLOCK continues along its own held-input path.

## Actual gameplay bindings

| Action | Keyboard |
| --- | --- |
| Swim | WASD or arrows |
| Aim in place | Hold Left Alt with a movement direction |
| Independent aim while moving | Numpad 8 / 2 / 4 / 6 |
| Sprint or stroke in opening sprint | Left Shift |
| Switch athlete | C |
| Collect loose ball | E, alongside automatic pickup |
| Standard or charged shot | Hold and release Space. Charge controls power. |
| Skip shot | Q + Space |
| High shot | R + Space |
| Dry pass or restart pass | B |
| Wet pass | Q + B |
| Lob pass | L |
| Lateral fake | J tap or hold |
| Physical steal | F |
| Block | K hold and release |
| Contextual foul challenge | H |
| Intentional hold | G |
| Press or Zone | Z |
| Penalty aim or defending keeper lean | Aim with movement keys. Keeper leans left/right with A/D or the horizontal arrows. |
| Gameplay camera mode | F6 |
| Pause or Back | Escape |
| Advance intro or goal presentation | Enter |
| Skip intro or goal presentation | Backspace |

T is a Test Lab reset or drill advance in the listed practice fixtures. The production bindings came from the Input System action declarations and the saved movement asset.

## Windows verification

Keyboard and mouse events were queued through the Unity Input System in advancing Play Mode. The mouse went through the actual EventSystem, HUD raycast and pointer handlers. Fixture staging supplied positions and starting possession. Gameplay actions and their outcomes used the live systems.

| Check | Result |
| --- | --- |
| J and FAKE | A 250 ms J press reached both peaks of one cycle. A separate mouse click triggered a complete gesture. Mouse hold repeated three outward peaks, mouse-up settled, and the ball stayed owned. |
| Fake into shot and pass | Space and B both released through human authority from the established throw pipeline. Holding Shift with J gathered the dribbling ball and produced the outward pose. |
| Exposed and protected steals | F took the ball with the two bodies 0.93 m apart. A click on STEAL also took a stationary exposed ball. The protected rear attempt registered OutOfRange, preserved the opponent's possession, produced no whistle and allowed the defender to swim again. |
| Sprint dribble | F dislodged the moving ball. The defender swam to the loose ball and recovered it via normal pickup. |
| Turning and raised ball | A carrier turning through the motor kept possession after a hand fell short. In a separate raised power-shot preparation, the ball lifted by 0.99 m. The reach missed, the defender stayed eligible and the physical shot released. |
| Normal short match | Blue won a physical opening and J produced the outward pose with both teams' normal AI. In a separate opening White won the ball, C switched to a defender, and F acquired possession after the approach at a measured 1.58 m to the ball at input time. |
| Existing rule paths | H produced one ordinary foul. G in the existing center contest produced one exclusion and removed live eligibility. Q+B sent a wet center entry which the center physically recovered. |

[Steal and recovery sequence](Evidence/Milestone30L1A/steal-sequence.jpg) · [Close fake phases](Evidence/Milestone30L1A/18-fake-close-out.jpg) · [Normal-match F result](Evidence/Milestone30L1A/17-normal-match-steal.jpg)

The raised and turning checks observed misses. Successful steals in those two specific poses remain for further playtesting. Physical keyboard hardware, Android touch and device ergonomics remain for manual review. The complete 30L.1 suite was outside this focused retest. [Raised ball at challenge](Evidence/Milestone30L1A/21-raised-shot-challenge.jpg)

## Test Lab and preservation

**Tools > Water Polo > Test Lab > Fake and Steal > Practice Fake and Steal** cycles the stationary fake, exposed hold, sprint carrier and protected hold with T. **Tools > Water Polo > Test Lab > Fake and Steal > Steal Against Sprint Dribble** repeats just the moving case. Existing focused shortcuts and exact probe commands are in the [manual guide](MILESTONE_30L1A_MANUAL_TEST_GUIDE.md). [File inventory](MILESTONE_30L1A_FILES.txt)

Unity 6000.6.7f1 compiled and ended with zero current Console errors and warnings. OlympicMatchArena is open in saved Edit Mode with Boot as the normal Play entry. Arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`, scene SHA-256 `F472AF286BA46D317496B454E8DBC43591F2FF3D86D89BD6A7E8AE60FB176509`, real profile and backup all matched their starting fingerprints. Source and evidence preserve the preceding working-tree changes. No Git write occurred. 33A remains pending authorization. [Initial fingerprints](MILESTONE_30L1A_LIVE_HANDOFF.md)
