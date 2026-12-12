# Set-piece camera and aiming

OlympicMatchArena uses the same GameplayCamera, uGUI Canvas and Input System EventSystem as live Quick Match. The broadcast camera blends behind or above the selected swimmer. Midfield framing uses the attack and aim directions. Corners turn inward from either sideline. Penalties foreground the throwing arm and frame the goal opening. Routine goal throws keep the broadcast view and share restart controls.

Aim changes the intended direction. The over-water marker shows a moving receiver cap when assistance has found a teammate in range, or a direction mark if no teammate qualifies. Penalties project a gold marker onto the goal plane. The marker guides physical trajectories, and the existing receiver, interception and goalkeeper systems still resolve the result. Normal swimming keeps the broadcast movement projection through the return blend.

| Action | Keyboard and mouse | Touch |
| --- | --- | --- |
| Turn ordinary or corner aim | A/D, Left/Right, numpad 4/6, or right-mouse horizontal drag | Left stick horizontally, or drag from PASS in the desired screen direction |
| Cycle moving pass outlet | Tab | Aim toward the intended receiver and read the cap marker |
| Change taker | C | CHANGE TAKER |
| Quick or aimed pass | B | Tap PASS or release after a PASS drag |
| Self-toss | T | SELF TOSS |
| Release to water | Y | RELEASE TO WATER |
| Aim penalty | WASD, arrows, numpad 4/6/8/2, or hold right mouse and drag | Left stick in two axes |
| Shoot penalty | Press Space after the signal | Tap SHOOT after the signal |

The camera blend never delays an otherwise ready pass or self-restart. Release returns control promptly and blends back to broadcast. The penalty camera holds briefly through immediate flight before returning for a live rebound or handing off to the existing replay director. There is one scene rendering camera throughout. Pause retains its existing menu behavior.
