# Milestone 33A.3B manual test guide

Start in saved Edit Mode with normal **Boot.unity** Play. Select **Team > Athlete Studio**. The blue cap and original gray suit are shown on WPS Athlete 002. The studio has no effect on the match roster or saved appearance.

| Control | Behavior |
| --- | --- |
| Drag inside the preview | Full horizontal orbit, limited vertical pitch. |
| Wheel or two-finger pinch | Zoom in and out. |
| Full, Upper, Cap, Hands, Suit | Frame the named region. The current yaw and pitch are kept. |
| Reset | Restore the full front view and default zoom. |
| Primary, Accent, Cap swatches | Change the local team kit. The Accent row colors the side stripe when enabled. |
| Solid / Side Stripe | Switch garment designs. |
| Cap On / Cap Off | Toggle the cap, printed number and cap-on scalp target. |
| Reset Kit | Restore the original gray fabric and default blue cap. |
| Movement buttons | Choose and start a motion immediately. A ball-pose label marks procedural previews. |
| Play, Pause, Replay, 1×, ½×, ¼× | Inspect or repeat the selected movement without leaving the page. |
| X, Escape, gamepad Back | Return to Team, then to MainLobby. |

For recovery inspection select Swimming or Sprint, switch to Upper, slow the clip, drag to a three-quarter view on either side and pause. Compare forearm and finger shape with Hands. For Shoot, replay the ball pose and orbit through preparation and release. The dry stage shows visual posing only. The live arena evidence uses the actual physics and possession path.

If regenerating the asset, open the baseline Blend with Blender and run `Tools/Art/FinishAnatomicalPilot.py`. The script regenerates the Studio FBX, mask and 33A.3B Blend. Keep any separate artist edits in a working copy. In saved Unity Edit Mode use **Tools > Water Polo > Main Lobby > Set Up Athlete Studio**. The setup updates the isolated prefab and catalog and wires the saved MainLobby.

Editor verification sources are `Tools/Verification/AthleteStudioVerification.cs`, `AthleteStudioAnatomyVerification.cs` and `AthleteStudioGameplayVerification.cs`. The playable fixtures launch exact production scenarios, mount the Studio prefab in memory, and leave the saved roster untouched. Use `script run` for the asynchronous methods. Restore **Tools > Water Polo > Use Boot as Editor Play Entry** when leaving fixture Play.
