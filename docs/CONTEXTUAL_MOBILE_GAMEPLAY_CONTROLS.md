# Contextual mobile gameplay controls

> **33A.5E update.** Restart slots reuse the saved touch HUD. The joystick and PASS drag aim releases. CHANGE TAKER, SELF TOSS and RELEASE TO WATER appear in context. Penalty input now uses one tap on SHOOT after the whistle. [Current restart controls](SET_PIECE_CAMERA_AND_AIMING.md)

The saved OlympicMatchArena uses the established match Canvas, Input System EventSystem, safe-area anchors, control-size and opacity settings, and movement joystick. The scoreboard and pause button remain in their existing locations. The setup command is **Tools > Water Polo > Arena > Set Up Contextual Gameplay Controls** in saved Edit Mode.

| Position | Color | Human-team possession | Opposition possession or neutral opening |
| --- | --- | --- | --- |
| Upper right | Red | SHOOT | FOUL |
| Middle left | Green | PASS | STEAL |
| Lower left | Gold | FAKE | BLOCK |
| Lower right, larger | Blue | SPRINT | SPRINT |

Ball ownership takes precedence. Between touches the possession clock's team keeps the layout stable, including during a pass, a shot or an unsettled loose ball. If no team has earned possession the default is defense. An off-ball teammate sees the attack layout with possession actions disabled. Set-piece availability follows MatchRules. A human penalty has only SHOOT and joystick aim. A period sprint has SPRINT with the existing effort display and automatic pickup. Goal presentation and menus hide the control groups.

| Action | Touch | Keyboard or controller |
| --- | --- | --- |
| Swim or aim | Drag joystick | WASD, arrows, left stick |
| Aim independently while moving | Drag from PASS for the pass direction | Numpad 8/2/4/6. Left Alt plus movement aim holds position |
| Sprint | Hold SPRINT with the joystick. Tap in the opening sprint race | Left Shift |
| Switch athlete | Tap and release inside the joystick dead zone within 220 ms | C or right shoulder |
| Shoot | Press to charge. Release inside SHOOT to fire | Hold and release Space or South |
| Lob pass | Swipe up from SHOOT and release. The normal charge cancels as soon as the swipe qualifies | L |
| Dry pass | Tap PASS, or drag from PASS to choose direction | B or North |
| Wet pass | Hold PASS without dragging for at least 320 ms, then release | Q+B or left shoulder + North |
| Skip or high shot | Pause > Controls > Touch Shot cycles Normal, Skip, High | Q+Space or R+Space |
| Lateral fake | Tap FAKE for one cycle. Hold FAKE to build effort while using the joystick. Release to settle | Tap or hold J while using movement and aim |
| Steal | Tap STEAL | F |
| Block | Hold BLOCK, then release to recover | K |
| Contact challenge | Tap FOUL | H |
| Intentional hold (existing foul-risk action) | Keyboard | G |
| Collect loose ball | Automatic pickup with movement and during the sprint | E or West remains available |
| Press or Zone | Pause > Controls > Defense | Z during live play |
| Pause or Back | Existing pause control | Escape or Start |

The lob threshold is an upward displacement of at least 7.5% of screen height or 18 px, whichever is larger, with the upward distance at least 1.25× its lateral distance. Crossing it cancels the charge even if the restart prevents a lob. Releasing an ordinary SHOOT press outside its target cancels it. The directional PASS drag remains independent of the lob gesture.

Each action button owns one pointer. The joystick and sprint can remain active while a different pointer charges a shot. Changing a slot cancels its old pointer before changing its command. Releasing that pointer after the switch has no effect. Selection changes, phase changes, pause, focus loss, backgrounding and disabled actions clear relevant held input. The shot clock and selected athlete remain authoritative. Touch switching uses the same selection ranking and protection as C.

Fake takes priority over sprint during the lateral cycle and its short recovery. The swimmer keeps raised carry while moving forward, backward, sideways or diagonally. Use the normal aim controls to turn. A long hold builds effort, reduces to the controlled motion when fatigued, and builds again as stamina permits. A new attempt after cancellation needs a fresh press. SHOOT or an intentional pass can take over from the current fake. [Progressive fake and stamina](PROGRESSIVE_FAKE_AND_STAMINA.md)

A normal charge beginning from a recent wet pickup or low possession can use the ball-side hip load. Hold through roughly 40% charge to commit the variation. The existing SHOOT input and charge curve apply. [Shooting variations](PROFESSIONAL_SHOOTING_VARIATIONS.md)

No Android device has been used. Phone touch ergonomics and operating-system interruption behavior remain for device review. See [verification](MILESTONE_30K_FINAL_REPORT.md) and [manual fixtures](MILESTONE_30K_MANUAL_TEST_GUIDE.md).

