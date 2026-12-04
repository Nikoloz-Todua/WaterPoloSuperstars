# Professional swimming biomechanics

## Athlete 002

Head-up water polo crawl uses forward gaze, a compact recovery and a continuous flutter kick. The animated hips stay high relative to the shoulders while the torso sits lower in the pool. The normal take is 1.40 seconds per two-arm cycle, and the sprint take is 1.083 seconds. Sprint uses a shorter reach and deeper catch, alongside the more active kick in the existing sprint flutter data. These are visual cadences. The swimmer motor retains its existing speed, stamina and turning inputs. [Water polo front-crawl study](https://pubmed.ncbi.nlm.nih.gov/22409603/)

The arm authoring preserves the wrist path through reach, entry, catch, pull and push. Exit and recovery use a higher, outward elbow pole with a continuous periodic spline. The prior wrist target and pole approached collinearity around 76% of the recovering arm's cycle, at which point the bend plane rotated rapidly. This happened in the original editable Actions and survived the older wrist-only pass. The hand follows the forearm with mild flexion and continuous dorsal alignment. The candidate's legacy hand guard still bounds retargeted wrist motion and preserves the scoped finger correction. Ball poses continue to use their own hand solver. [Task B diagnostics](MILESTONE_33A4_DIAGNOSTIC_REPORT.md)

The prone flutter carries the pelvis and legs through three kicks per leg per stroke cycle. The hips initiate the kick and the knees flex moderately with opposite-phase legs. The candidate foot fit derives its ankle-to-toe segment and anatomical dorsal frame from the imported bind, sets it against the exposed anterior of the prone shin, and blends that fit in at swim speed. There is no global foot reversal or change to the deck foot setup. The Studio now applies the same prone movement foundation as the live pilot.

The higher, outward eggbeater knee pole keeps a clear bending plane. The two shins alternate within a mostly horizontal sweep, and the ankle travels in a bounded range. The upper-body and sculling tracks in the accepted tread clip stay in use. The parameters are visual choices inspired by measured hip flexion/abduction, knee flexion and extension, and the importance of foot pitch during out-kick. [Eggbeater kinematics study](https://pubmed.ncbi.nlm.nih.gov/25599265/) · [Eggbeater foot angle study](https://pubmed.ncbi.nlm.nih.gov/34711136/)

## Runtime and source

`WPS_AquaticMotion_33A4.blend` retains the original takes, the professional lower-body Actions and the 33A.2 wrist-aligned versions. `AuthorAthleteStudioSwim.py` builds `StudioHeadUpFreestyle` and `StudioSprintFreestyle` from those source Actions. It reuses the authored flutter geometry and records half-frame kinematics. The runtime assets are the two looping Humanoid FBXs at 60 Hz. Both the existing Animator controller and the Studio's independent manual graph use the new takes for this pilot. The match-specific `Studio Swim.overrideController` shares the original blend tree and actions, and overrides exactly two clips.

The original movement blend, time-based evaluation, hold states and gameplay transitions still drive the live presentation. The pilot drops its visual head anchor by up to 0.026 m during free strokes. Possession, gather, throw and defensive support keep their existing elevation rules. The new pitch, torso roll and neck compensation come from the Action. Water surface wash and splash synchronization are 33A.5 work.

The arm and kick Actions are reusable, while the bind frame and skinning remain body-specific. Review visible axilla folds during fast forward reach. Device frame pacing and a full steering or contact matrix are still open. [Rendered evidence and measured limits](MILESTONE_33A4_FINAL_REPORT.md)
