# Advanced shooting and pump fakes

The current production fake retains the controlled lateral stroke and adds bounded aggression, stamina cost and recovery on the player physics step. The original 30K movement notes remain below. [Current tuning and controls](PROGRESSIVE_FAKE_AND_STAMINA.md) · [Current shooting](PROFESSIONAL_SHOOTING_VARIATIONS.md)

The editable action is procedural C# in `SwimmerCombatActions.cs`, `WaterPoloThrowPose.cs` and `RiggedSwimmerVisual.cs`. It uses the production 66-bone Humanoid rig, existing aquatic idle and eggbeater, and the evaluated grip from 30D onward. No Blender Action was needed for this implementation. The stock editable aquatic animation assets remain in the project.

The 30K polish replaces the forward drive with a continuous lateral fake. The athlete loads for about 0.20 seconds, then moves the ball outward and inward in a smooth 0.62-second cycle relative to the athlete's rendered body. The normal rear-loaded shooting pose defines the inward position. The outward variation keeps the arm bent and moves the elbow target, shoulder, forearm and palm together. A small torso lean and turn accompany the lateral reach. The mesh waterline raises and settles the shoulders while the existing eggbeater and free-arm scull provide support.

BallController keeps the current owner. A fake requested during ball-leading movement gathers it from the water through the established gather path. The active fake intercepts ball-leading and sprint requests while allowing protected movement, retreat and independent aim. The final solved wrist and palm place the same ball after the visual pose. A short tap completes one full lateral gesture. Releasing a hold begins a 0.24-second settle at the current phase. An intentional shot or pass snapshots the current load and lateral offset. The existing release queue then blends toward the approved throwing motion and releases from the evaluated hand.

A short tap uses the compact quick shot. A normal charge past the existing 65% threshold uses the powerful shot with greater body elevation. A dry reception can use the same compact release while the catch and gather finish. Existing Skip, High, aerial lob pass and standard trajectories are retained. Current lateral lean uses aim-versus-facing and the lateral velocity at release. It affects the actual hand release origin, with the same physical ball trajectory and body/hand block rules. It has no dedicated button.

Keeper and field defenders use the existing raised-ball and credible-goal geometry checks. The lateral arm cue is strongest toward the outward phase. Quality drops on closely repeated fakes and with fatigue. Keeper tuning controls reaction timing and patience. Field defenders commit at most one coverage player and respect recovery. An airborne shot still uses the normal physical save checks.

The hand/ball and upper-body sequencing take inspiration from the coaching references. The motion and UI are original. The supplied pump-fake page was reachable as a title and did not expose article text to the reader used here. [Water Polo Planet shooting](https://www.waterpoloplanet.com/how-to-teach-shooting/) · [Water Polo Planet hand mechanics](https://www.waterpoloplanet.com/smart-hands/) · [Water Polo University pump-fake reference](https://www.waterpolouniversity.com/blog/4addd2c1-1a95-49db-ad31-ffb912f409cb)

See the [lateral fake polish report](MILESTONE_30K_FAKE_POLISH.md) for current verification and the [original final report](MILESTONE_30K_FINAL_REPORT.md) for the earlier 30K checkpoint.

