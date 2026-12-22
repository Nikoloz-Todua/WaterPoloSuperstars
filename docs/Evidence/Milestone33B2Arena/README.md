# Evidence - Milestone 33B.2

The baseline comparison was captured from the original saved production arena. Edit Mode views use the same camera angles where practical; actual advancing Quick Match views use the production camera or temporary F8 viewpoints on the saved arena. Original full-resolution screenshots and per-frame captures are in Temp/33B2. Images here are compact representative copies.

| View | Baseline | Final |
|---|---|---|
| Architecture overview | [Baseline](Before-Overview.jpg) | [Final](After-Overview.jpg), [live aerial](Final-High-Aerial.jpg), [live opposite side](Final-Full-Spectator.jpg) |
| Portal | [Baseline](Before-Entrance.jpg) | [Live front](Final-Entrance-Front.jpg) |
| Rear walkout | [Baseline](Before-V0-WalkoutC.jpg) | [Final advancing frame](Final-V0-WalkoutC.jpg), [4.3 s recording](Final-Walkout-Reveal.mp4) |
| Low poolside | [Baseline](Before-Poolside.jpg) | [Live poolside](Final-Poolside.jpg), [packed stands](Final-Packed-Stands.jpg) |
| Gameplay | [Baseline](Before-V0-Gameplay.jpg) | [Final](Final-V0-Gameplay.jpg) |
| Replay | [Baseline sideline](Before-Replay-Broadcast.jpg), [baseline goal line](Before-Replay-BehindGoal.jpg) | [Final sideline](Final-Replay-Broadcast.jpg), [final goal line](Final-Replay-BehindGoal.jpg) |

- [Protected scene comparison](Protected-Scene-Check.json)
- [Connected tier edge audit](Geometry-Audit.json)
- [Baseline runtime measurement](Before-runtime.txt)
- [Pre-cleanup candidate variants](After-runtime.txt)
- [Final saved arena runtime test](Final-runtime.txt)
- [Presentation Studio direct cue and camera checks](Studio-Direct.txt)
- [Strict rewind diagnostic](Studio-Rebuild-Diagnosis.txt)

The measured Editor frame intervals describe the tested desktop Game View and are not a mobile device benchmark. The previous candidate and final saved scene have identical stage choreography inputs; the final pass removed obsolete scene objects, finished the fascia and guards, and shifted the portal facade 0.35 m back for clearance.
- [Keyboard and pointer skip](Final-Skip.txt)
- [Field and keeper exchanges](Final-Substitution.txt)
- [Official route](Final-Referee-Route.txt)
- [Exclusion route setup and limitation](Final-Exclusion-Setup.txt), [physical route result](Final-Exclusion.txt)
- [Profile fingerprint equality](Profile-Check.json)
- [Saved state and shader checks](Saved-State-Check.json)
