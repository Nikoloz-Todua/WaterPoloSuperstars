# Milestone 30K live handoff

Started from human checkpoint b91e70d (30I and 30J). Unity 6000.6.7f1. Arena GUID 5c4d3741df6b7f54e8cfd34d391d78d1.

## Stage A source checkpoint

The existing arena Canvas, SafeAreaLayout, right thumb group, joystick and Input System EventSystem are reused. Four existing controls move to fixed positions and remap through MobileMatchControls. Stage A adds pointer cancellation on remap, upward SHOOT swipe for the existing lob, neutral joystick tap for contextual switching and two settings on the existing Controls page. The setup is ready to apply after the shared action component compiles. Next wire the bounded pump and reach timeline to the existing evaluated-hand rig and ball/rule authorities.

## Stages B and C source checkpoint

SwimmerCombatActions supplies a timed rear load, partial drive and recovery to WaterPoloThrowPose. The same evaluated grip moves the ball. The existing throw queue snapshots a fake for a deliberately requested shot/pass. A visible held-ball preparation signal can influence field and keeper positioning without starting shot flight. The defensive commands add an animated reach, contact-gated steal/push, bounded one-arm block and shared team interception steering. BallController still owns contact outcomes. Next confirm compilation, apply saved scene wiring and run short Test Lab checks. No match or live profile session has been launched.

## Stage D integration

The production arena was wired and saved through the existing Canvas and athlete roots. Seventeen Test Lab menu entries share isolated production fixtures. Fourteen distinct probes passed, including two simulated landscape safe areas, held-input remap, fake-to-shot/pass, keeper/field reaction, low and high commitment, catch-and-shoot, lateral direction, exposed and protected steals, timed and mistimed block, an ordinary push decision, center positioning and a physical interception. The [final report](MILESTONE_30K_FINAL_REPORT.md) records what each case exercised. The intercepted pass did not require the new anticipation steer. Use the [manual guide](MILESTONE_30K_MANUAL_TEST_GUIDE.md) to repeat a focused case.

The procedural pump is editable in C#. The production skeleton, body, swimwear and original Blender actions remain the source assets. Recovery starts from the human checkpoint b91e70d and the file inventory identifies the scope. To inspect current code without hub persistence, enter through Test Lab and stop immediately after the staged case.

Unity is stopped in saved Edit Mode with Boot as the normal entry. Arena GUID and profile hash matched the starting values. Current Console errors and warnings were zero. Next action is the developer's short visual review, starting at **Tools > Water Polo > Test Lab > Shooting and Passing > Professional Pump Fake**. Android verification and the next milestone remain separate.
