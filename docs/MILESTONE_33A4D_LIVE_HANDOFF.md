# Milestone 33A.4D live handoff

## Starting checkpoint

- Local branch main at cd5102f7859b884d2dcdb3ea1cbb53a476010530. This commit contains both 33A.4B and 33A.4C.
- The local tracking comparison reported main aligned with origin/main. Remote verification is pending.
- One pre-existing modification, Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset. No untracked files reported at intake.
- Task A comes first. Preserve the arena GUID, profile, asset sources and gameplay authorities. Character dependency deletion is gated on default Quick Match verification.

- Remote origin/main was verified at the same HEAD with git ls-remote.
- Editor 6000.6.7f1 was stopped. The Editor Play entry was unset at intake. The project had 31 scenes.
- Existing arena GUID 5c4d3741df6b7f54e8cfd34d391d78d1. A serialized Editor scan found fourteen old visual prefab instances with no inbound scene references to their subtrees. Each was on an independent alignment root with the same local transform.
- Starting real profile SHA-256 7745885D9042BA541646E25961AF005C8EE0994C30E755C132CF000059C6DD39. Backup SHA-256 260C89CD20F2E16BED29FE03729D994CF23A314C8346E22D9E7271E647422477.
- The authorized body is StudioAthleteArticulation.fbx and NextGenerationPilot_33A4C.blend. Its appearance prefab GUID is a5a7f291dadfc4d4fb8f141992795d96.

## Task A gate

- Moved the accepted 33A.4C prefab to WPS Athlete 002.prefab while preserving the prefab GUID and Studio catalog reference. Saved 14 instances into the original arena. All four categories of copy consume the production geometry, rig and kit. Prematch and reserve copies evaluate fitted deformation. Replay stores quantized fitted blend-shape history.
- First normal Boot run used a memory profile and pointer interactions for Studio, Play, Quick Match and Skip Intro. Verified 12 fields, two goalkeepers, 16 reserves, 14-person prematch cast, both current kits, cap atlas cells, live grip, and return to MainLobby. The Windows frame samples and Game views are in docs/Evidence/Milestone33A4D. Visual review identified a prematch lighting regression. The integrated garment now uses ceremony-only fill, and cap exposure preserves and uses the indexed cap colors.
- Cleanup gate cleared. Unity counted 295 unique Water Polo commands and 31 tracked scenes plus five ignored local Unity recovery scenes at intake. Planned deletion excludes local recovery files and their asset dependencies.

## Final state

- Boot, actual Studio pointer controls and standard Quick Match passed after cleanup. The accelerated four-period match saved an isolated receipt and returned through the result page. The Studio preview, live starters, reserves, prematch cast and replay all resolve to the same cleared production prefab.
- Verified field and goalkeeper substitutions, timed exclusion and legal return, third-personal replacement, center contact and physical penalty flight. The retained fixtures use the saved arena. The measured warm-up and both replay angles passed.
- Corrected horizontal cap-number orientation on the fitted binding and confirmed the visible keeper #13 in the live arena.
- Removed 26 tracked scenes, seven old prefabs, nine disposable generated FBXs and the asset/script paths in the deletion manifest. 31 to five tracked scenes and 295 to 28 Water Polo commands. Retained the five pre-existing ignored recovery scenes and their dependencies. The working-tree Assets footprint decreased by about 135.1 MB.
- Unity is in saved OlympicMatchArena Edit Mode with Boot entry restored and auto-tick disabled. Final Console 0 errors and 0 warnings. Android build validation and compilation of 35 Android managed assemblies passed.
- Real profile and backup fingerprints matched intake. Original sources, active editable athlete file and Actions were preserved. The dynamic TMP fallback modification reported at intake was cleared by Unity's asset refresh. No backup copies or Git writes occurred.
- Stop at the 33A.4D integration baseline. The final report covers remaining appearance and device review. Old prototype reports retain their historical settings and evidence.
