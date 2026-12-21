# Milestone 33B.1.3 — Evidence index

All gameplay observations here use Windows Unity Editor 6000.6.7f1. Baseline and candidate stills cover saved Quick Match and Practice routes, with scripted motor routes for matched comparisons. The empty-equivalent capture hides the 14 athletes and clears the contact field temporarily. The refraction-disabled diagnostic sets the runtime refraction strength to zero for one capture. Underlying lane geometry is stationary.

## Before/after stills

- [Before empty](Before-Empty.jpg) and [After empty](After-Empty.jpg), [refraction zero diagnostic](After-Refraction-disabled.jpg)
- [Before normal](Before-Normal.jpg) / [After normal](After-Normal.jpg), [Before sprint](Before-Sprint.jpg) / [After sprint](After-Sprint.jpg), [Before stop](Before-Stop.jpg) / [After stop](After-Stop.jpg)
- [Before idle](Before-Idle.jpg) / [After idle](After-Idle.jpg), [Before underwater](Before-Underwater.jpg) / [After underwater](After-Underwater.jpg)
- [Hand and foot](After-Hand-Foot.jpg), [gentle impact](After-Gentle-impact.jpg), [power impact](After-Power-impact.jpg), [skip](After-Skip.jpg)
- [Full broadcast](After-Broadcast.jpg), [shared moving](Shared-moving.jpg), [shared treading](Shared-treading.jpg), [segmented corner ropes](After-Ropes.jpg), [goal](After-Goal.jpg)
- [Before Practice](Before-Practice.jpg) / [After Practice](After-Practice.jpg), [appearance 006](Appearance-006-sprint.jpg), [unique appearance 004](Appearance-U004-sprint.jpg)
- [Entry Blue](Pool-entry-blue.jpg), [Entry White](Pool-entry-white.jpg), [halftime](Halftime.jpg), [keeper exchange](Keeper-Substitution.jpg), [excluded swimmer waiting](Exclusion-Waiting.jpg), [return](Exclusion-Returned.jpg)
- [Practice fake](Practice-Fake.jpg), [shot](Practice-Shot.jpg), [pass](Practice-Pass-Flight.jpg), [catch](Practice-Receive.jpg), [block](Practice-Block.jpg). These input fixture captures precede the final small slope-highlight and distant-droplet refinement.
- [Keeper Blue high-left](Blue-High-Left.jpg), [Keeper White low-right](White-Low-Right.jpg) are staged advancing camera contact sheets from actual production match saves.

## Advancing footage

- [Swim, sprint, stop and underwater](Swimming-sprint-stop-underwater.mp4) — consecutive sampled advancing gameplay sections with cuts between cases.
- [Three hand-entry contact windows](Hand-and-foot-contact-slow.mp4) — 36 actual close advancing capture frames, slowed and cut between event windows.
- [Gentle and power ball contacts](Ball-contacts-slow.mp4) — actual consecutive impact samples, slowed for inspection.
- [Net impact in actual replay](Goal-net-replay.mp4) — sampled advancing behind-goal replay footage.
- [Prematch pool entry](Pool-entry.mp4) — sampled advancing actual in-game ceremony.
- [Repeated fakes in Practice](Practice-repeated-fake.mp4) — two actual active fake holds with a cut between holds.

## Numerical and test records

- [Before performance](Before-Performance.csv), [After performance](After-Performance.csv), [actual graphics presets](FullQuality-Performance.csv), [before surface peaks](Before-Surface-peaks.txt), [after surface peaks](After-Surface-peaks.txt), [shared wave energy](Shared-turbulence.csv).
- [Appearance contacts](Appearance-contacts.csv), [ball impacts](After-Ball-contacts.txt), [hand entries](After-Hand-contacts.txt), [before net](Before-Net-impact.txt), [after net](After-Net-impact.txt).
- [Practice input test including failed assertion](Practice-action-test-first.txt), [Practice repeated fakes and feed follow-up](Practice-feed-probe.txt), [keeper Blue](Keeper-Blue-summary.txt), [keeper White](Keeper-White-summary.txt), [substitution retry](Defense-Substitution-summary.txt), [exclusion return retry](Exclusion-Return-summary.txt).
- [Verification notes](Verification-Notes.txt), [strict Roslyn](StrictCompile.txt), [Edit Mode tests](EditModeTests.json), [scene hashes](SceneHashesAfterRepeat.txt), [profile before](Profile-before-final-tests.sha256), [profile after](Profile-final.sha256), [final Editor](FinalEditorState.json), [final Console](FinalConsole.json).
- Intermediate numerical candidate CSVs and net records retain the actual failed/limited takes. Earlier candidate took a flat cyan transient shader-variant placeholder at low/medium; warmed final capture corrected this. One early warm-up accelerated the gameplay clock and produced zero-speed later routes, so its measurements are historical trial evidence only. The final After values come from the successful warmed motor comparison.

All video files are compressed Game View evidence; the keeper panels use the existing staged render lens. No mobile device performance or developer visual approval claimed.
