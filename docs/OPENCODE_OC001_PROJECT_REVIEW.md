# OpenCode OC.001 — Recovery, Anatomy and Project Review

- Task: OC.001 — read-only recovery/inspection of the Water Polo Superstars working tree.
- Agent: OpenCode (DeepSeek V4.1 Flash Free), fresh session.
- Date: 9 December 2026.
- Mode: **read-only**. No Git writes, no source/scene/asset/settings changes, no deletions, no backups created.
- Only artifact produced by this task: this file. Nothing else in the repository was modified.
- Unity: 6000.6.7f1, Universal Render Pipeline 17.6.0, Input System 1.20.1, `com.unity.pipeline` 0.9.1-exp.1, CLI 1.3.0.

---

## 1. Verdict in one paragraph

The repository is healthy and buildable but **has no committed checkpoint for the last three milestones**. `HEAD` still points at **33A.6**; all 33A.5E restart work, all 33A.5E.1 defensive-AI work and the in-progress 33A.7A anatomy work exist only as uncommitted working-tree changes. 33A.7A is **not integrated and not finished**: the production FBX, prefab and Blender source are byte-identical to `HEAD`, the after-change candidate mesh no longer exists anywhere in the project, and the only after-change evidence that survives is an import summary plus pose-metric CSVs. Those CSVs show the candidate made the hip/thigh deformation **numerically worse than the current production mesh in every pose**, so the partial anatomy work must not be promoted as an improvement. Recommended next step is a small, isolated anatomy correction pass with Edit Mode regression fixtures — not the next milestone.

---

## 2. What was and was not done

Performed (read-only):

- `git status`, `git rev-parse`, `git log`, `git diff --stat`, `git diff -- <path>`, blob-hash comparison, remote/branch inspection.
- Reading `plan.md`, `AGENTS.md`, all current milestone handoffs/reports, `docs/PRODUCTION_ATHLETE_ARCHITECTURE.md`, `docs/FUTURE_BACKEND_AND_ECONOMY.md`, `docs/CURRENT_DEVELOPMENT_TOOLS.md`.
- Parsing every 33A.7A evidence file and recomputing all pose statistics from the CSVs.
- Visual inspection of the available rendered evidence (see §7.5 for the exact images).
- Editor status queries through the Unity CLI (`editor status`, `scene list_open`, `console get`, `recompile_status`, `test list`) — observation only.

Not performed:

- No Play Mode entry, no scene save, no asset import, no prefab binding, no build.
- No Git index/ref/working-tree/remote mutation; no checkpoint or stash.
- No Blender run, no mesh authoring, no scene or inspector changes.
- No `plan.md` / `AGENTS.md` / `old-plan.md` edits.
- No device (Android/iOS) testing.

A correction to an earlier suspicion in this session: the two numbers `28,139,992` and `28,145,784` in the 33A.7A import summaries are **`Profiler.GetRuntimeMemorySizeLong(mesh)`**, i.e. Unity runtime mesh memory, not file sizes. The delta is therefore **+5,792 bytes of runtime mesh memory**, which is consistent with two extra vertices and slightly larger skin/blend-shape buffers. Nothing is missing from disk because of those numbers.

---

## 3. Repository state

| Item | Value |
|---|---|
| Branch | `main` |
| `HEAD` | `9ee25d12be699356877c473eb47dde5985bce47b` — "Milestone 33A.6 - Interactive Practice Pool and realistic aquatic interaction checkpoint" (7 Dec 2026) |
| Commits on `main` | 57 |
| Tags | none |
| Remote | `origin` → `Nikoloz-Todua/WaterPoloSuperstars` |
| Modified tracked files | 34 (~768 insertions / 301 deletions) |
| Untracked entries | 21 (files + 3 evidence directories) |
| Staged files | none |
| Unmerged/conflicted | none |
| Editor state at inspection | ready, not compiling, Play Mode stopped, `OlympicMatchArena` open and clean |

`HEAD` is a real, self-consistent checkpoint for 33A.6. Nothing after it is committed.

### 3.1 Milestone commit status

| Milestone | Implemented in tree | Committed | Notes |
|---|---|---|---|
| ≤ 33A.5D | yes | yes (≤ `9ee25d1`) | committed history is intact |
| **33A.5E** — professional restarts, aim cameras | yes, with evidence | **no** | 22 gameplay files + 8 docs modified, `MatchRules.Restarts.cs` untracked |
| **33A.5E.1** — intelligent defensive aggression | yes, with evidence | **no** | rides on the same modified gameplay files; `DefensivePressureVerification.cs` untracked |
| **33A.6** — aquatic interaction / Practice Pool | yes | **yes** (`HEAD`) | `plan.md` top handoff |
| **33A.7A** — remaining anatomical corrections | partial, candidate only | **no** | in progress; not integrated; see §7 |

Consequence: a single commit would mix three milestones. The developer should decide the commit boundaries manually; this review deliberately proposes nothing that touches Git.

### 3.2 Uncommitted changes, grouped

**A. 33A.5E — restarts, aiming, penalties (gameplay, tracked, modified)**

`BallController.ProfessionalThrows.cs`, `BallController.cs`, `BallInteractionInput.cs`, `GameplayActionButton.cs`, `GameplayCamera.cs`, `MatchAtmosphere.cs`, `MatchNotificationBanner.cs`, `MatchRules.Boundaries.cs`, `MatchRules.ExclusionDecisions.cs`, `MobileMatchControls.cs`, `PenaltyAimIndicator.cs`, `PlayerSelection.cs`, `PrototypeGoalkeeper.cs`, `PrototypeMatch.cs`, `SwimmerCombatActions.cs`, `SwimmerInput.cs`, `SwimmerPassing.cs`, `WaterSurfaceDisplacement.cs`.

**B. 33A.5E.1 — defensive AI / contact (same tracked set, overlapping)**

`PrototypeSwimmerAI.cs`, `PrototypeTeamTactics.cs`, `SwimmerContactSolver.cs`, plus the AI-facing parts of `MatchRules.cs`, `SwimmerCombatActions.cs` and `BallController.cs`.

**C. 33A.7A — anatomy (tracked, modified)**

`Assets/Scripts/WaterVisuals/AthletePoseCorrectives.cs` (dynamic-fit/corrective hooks), `Tools/Art/Athlete002Articulation.json` is **not** modified — the fit JSON is only rewritten by the offline scripts.

**D. New source (untracked)**

- `Assets/Scripts/Gameplay/MatchRules.Restarts.cs` + `.meta` — restart partial class.
- `Tools/Verification/ProfessionalRestartVerification.cs`, `Tools/Verification/DefensivePressureVerification.cs` — milestone verifiers.
- `Tools/Verification/AnatomicalReconstructionVerification.cs` — 33A.7A verifier (capture/bind/import/quick-match).
- `Tools/Art/FitAthleteMuscleVolume.py` — 33A.7A offline fit driver.

**E. New documentation (untracked)**

`docs/PROFESSIONAL_RESTART_RULES.md`, `docs/CONTINUOUS_RESTART_POSITIONING.md`, `docs/SET_PIECE_CAMERA_AND_AIMING.md`, `docs/NATURAL_FOUL_AND_ADVANTAGE_EVALUATION.md`, `docs/INTELLIGENT_DEFENSIVE_AGGRESSION.md`, `docs/MILESTONE_33A5E_{LIVE_HANDOFF, FINAL_REPORT, MANUAL_TEST_GUIDE, FILES.txt}`, `docs/MILESTONE_33A5E1_{LIVE_HANDOFF, MANUAL_TEST_GUIDE}`, `docs/MILESTONE_33A7A_LIVE_HANDOFF.md`.

**F. Modified documentation (tracked)**

`plan.md`, `docs/BALL_PHYSICS_AND_BOUNDARY_RESTARTS.md`, `docs/CONTEXTUAL_MOBILE_GAMEPLAY_CONTROLS.md`, `docs/CURRENT_DEVELOPMENT_TOOLS.md`, `docs/DIRECTIONAL_BLOCKING_AND_PHYSICAL_STEALING.md`, `docs/MATCH_BROADCAST_AND_CAMERAS.md`, `docs/MILESTONE_30L1_RULESET.md`, `docs/PENALTIES_EXCLUSIONS_AND_CAMERA.md`, `docs/PLAYER_CONTACT_AND_CONTROL_AUTHORITY.md`, `docs/PROFESSIONAL_CENTER_PLAY_AND_TACTICS.md`.

**G. Unrelated / incidental**

`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` is modified. This is almost certainly an automatic TMP asset regeneration, not an authored change. It should be reviewed before any commit but must not be silently discarded (line-ending churn is flagged by Git on several of these files).

**H. Evidence (untracked)**

`docs/Evidence/Milestone33A5E/` (41 artifacts incl. editor delivery log, video/JPG, telemetry), `docs/Evidence/Milestone33A5E1/` (fixtures, summaries, starting state), `docs/Evidence/Milestone33A7A/` (7 files — see §7.1).

---

## 4. Build, compile and test status

- Editor reports `compiling: false`, domain reload idle, console readable; the only recurring warnings are Burst JIT DLLs blocked by Windows Smart App Control. That warning is environmental (code-integrity policy), not a project defect, but it means Burst-compiled jobs may recompile rather than load cached code.
- `test list --mode editor` returns **0 tests**. There are **no** Edit Mode or Play Mode NUnit tests in the project (`Assets/Tests` does not exist).
- Verification is instead 105 static-entry scripts under `Tools/Verification/`, invoked with:
  `unity command script run --caller plugin --skill unity-pipeline --file Tools/Verification/<File>.cs --entry <Entry>`
- There are **no `.asmdef` files**; everything compiles into `Assembly-CSharp`, including the `Tools/Verification` scripts (they therefore only compile inside the Editor project, which is fine, but it means a test assembly does not exist yet).
- `com.unity.test-framework` is present transitively (1.8.0 builtin via `com.unity.collections`, with `com.unity.ext.nunit 2.1.0`; another entry pins 1.4.6). Adding real Edit Mode tests would need an explicit dependency and an `.asmdef` — a deliberate, small change, not a drift-free one.
- I did not run a recompile, Play Mode or any verifier, so this section records **observed status**, not fresh verification.

---

## 5. Rules and authority model (as documented and observed)

`PrototypeMatch` is the single phase/clock authority; period, possession and exclusion clocks advance only during `Playing`. `FreeThrowSetup/Ready` and `PenaltySetup/Ready/Flight` are stopped phases, with penalty flight permitting physical ball/keeper resolution. `MatchRules` owns contact decisions, foul eligibility and history; `MatchAtmosphere` only observes. `BallController` alone owns possession and ball flight. Cameras, the referee and water effects observe authoritative events and never decide outcomes.

33A.5E adds a `MatchRules.Restarts` partial that routes goal-line, sideline and exclusion awards through one approach/replacement flow, and extends `BallController.ProfessionalThrows` to schedule self-play and uninterrupted penalty attempts through the evaluated hand pose. 33A.5E.1 changes defender target selection and the shared reach, with `PrototypeSwimmerAI`/`PrototypeTeamTactics`/`SwimmerContactSolver` participating.

That layering is consistent with the documented rules in `AGENTS.md`, and none of the uncommitted gameplay files appears to move phase authority out of `PrototypeMatch`. I did not audit every diff line; this is a structural judgement from the file set and the handoffs.

---

## 6. 33A.6 baseline (committed) — what "current production" actually is

Per the `HEAD` handoff and `docs/MILESTONE_33A6_FINAL_REPORT.md`:

- Boot → MainLobby → OlympicMatchArena / PracticePool, six drills, explicit practice context, no result bridge.
- Shared interactive water: crests from sampled hand entries and shoulder depth, bounded wakes/spray/replay history, wet-skin finish.
- Practice verified through recorded Windows Editor runs (`docs/Evidence/Milestone33A6`), including keyboard swim/sprint, pointer orbit, wheel zoom, simulated touch, wet pickup, physical shots with keeper.
- Device performance and device touch remain explicitly unverified.

This is the state that 33A.7A is trying to improve on top of.

---

## 7. 33A.7A anatomical reconstruction — findings

### 7.1 Surviving evidence (complete inventory)

`docs/Evidence/Milestone33A7A/` contains exactly 7 files:

| File | Content |
|---|---|
| `Before-import.txt` | 9,660 vertices, 13,044 triangles, 66 mapped skin bones, 68 shapes, 28,139,992 runtime bytes, Humanoid avatar valid, 16,132 equipped triangles |
| `After-import.txt` | 9,662 vertices, 13,044 triangles, 66 bones, 68 shapes, 28,145,784 runtime bytes, avatar valid, 16,132 equipped triangles |
| `Before-pose-samples.csv` | 16 poses × 32 frames = 512 rows |
| `After-pose-samples.csv` | 16 poses × 32 frames = 512 rows |
| `Source-fit.json` | offline fit diagnostics, shoulder pivots, hip weight audit, isolation matrix |
| `Before-14-athlete-frames.csv` | 180-frame Quick Match timing/allocation capture |
| `Before-Quick-Match.png` | one live arena screenshot |

Missing, relative to every previous anatomy milestone (33A.4C, 33A.5A1, 33A.5E, 33A.5E.1 all shipped full sets):

- no `After-*.png` / after image sheets,
- no after 14-athlete capture,
- no `MILESTONE_33A7A_FINAL_REPORT.md`,
- no `MILESTONE_33A7A_MANUAL_TEST_GUIDE.md`,
- no `MILESTONE_33A7A_FILES.txt`,
- no after Blender/`.blend` or candidate FBX.

### 7.2 Integration state — nothing reached production

Verified directly:

- `StudioAthleteArticulation.fbx` working-tree blob equals `HEAD` blob `cb2fa090a597cfaa849bcc2c367bec8f47fefbbf` (content identical; only mtime changed).
- `WPS Athlete 002.prefab` is **not** in `git status` and its mtime is 6 Dec — untouched by 33A.7A.
- Production mesh still has 9,660 vertices, matching `Before-import.txt`.
- Active Blender source remains `SourceAssets/Athletes/WPS_Athlete_002/Blender/NextGenerationPilot_33A4C.blend` (21,659,883 bytes, 6 Dec 13:58) — no newer `33A7A` blend exists.
- `Temp/Wps33A7A` no longer exists, and no candidate FBX/asset remains anywhere in the project.

Therefore the `After-*` CSVs and `After-import.txt` were produced **while the candidate mesh temporarily occupied the production asset path** (the verifier hard-fails if the Studio mesh differs from the prefab mesh, and the after import reports 9,662 vertices that the current production mesh does not have). They are a private measurement of a candidate that has since been discarded. **They cannot be re-derived without re-running `Tools/Art/FitAthleteMuscleVolume.py` in Blender.**

### 7.3 Numeric result — the candidate regressed hip deformation

`hip_area_min` is the minimum triangle-area ratio in the hip region per frame relative to rest (1.0 = undeformed). Lower is worse. Values below are per-pose: worst frame (min over 32 frames) and mean.

Worst frame:

| Pose | Before | After | Δ |
|---|---|---|---|
| Standing | 0.8603 | 0.8061 | −6.3% |
| Walking | 0.5086 | 0.3978 | −21.8% |
| Sitting | 0.1833 | 0.0633 | −65.5% |
| Eggbeater | 0.1063 | 0.0615 | −42.1% |
| Swimming | 0.8689 | 0.8479 | −2.4% |
| Sprint | 0.8505 | 0.8237 | −3.1% |
| Shoot | 0.0997 | 0.0548 | −45.0% |
| Pass | 0.1076 | 0.0579 | −46.2% |
| Receive | 0.1091 | 0.0566 | −48.1% |
| Possession | 0.1061 | 0.0575 | −45.8% |
| Fake | 0.1086 | 0.0563 | −48.2% |
| Steal | 0.1063 | 0.0645 | −39.3% |
| Block | 0.1287 | 0.0728 | −43.4% |
| Goalkeeper | 0.1500 | 0.0597 | −60.2% |
| Jump | 0.1184 | 0.0507 | −57.2% |
| Celebrate | 0.6871 | 0.6080 | −11.5% |

Mean over 32 frames:

| Pose | Before | After | Δ |
|---|---|---|---|
| Standing | 0.8760 | 0.8281 | −5.5% |
| Walking | 0.6288 | 0.5611 | −10.8% |
| Sitting | 0.1844 | 0.0643 | −65.1% |
| Eggbeater | 0.2153 | 0.1464 | −32.0% |
| Swimming | 0.9148 | 0.9030 | −1.3% |
| Sprint | 0.9060 | 0.8913 | −1.6% |
| Shoot | 0.2765 | 0.1832 | −33.8% |
| Pass | 0.2236 | 0.1406 | −37.1% |
| Receive | 0.2123 | 0.1497 | −29.5% |
| Possession | 0.2170 | 0.1386 | −36.1% |
| Fake | 0.2166 | 0.1433 | −33.8% |
| Steal | 0.2151 | 0.1470 | −31.7% |
| Block | 0.2641 | 0.1710 | −35.3% |
| Goalkeeper | 0.2882 | 0.1838 | −36.2% |
| Jump | 0.3331 | 0.2011 | −39.6% |
| Celebrate | 0.6871 | 0.6080 | −11.5% |

Compression count (`hip_below_35pct`, summed over 32 frames) roughly doubles:

| Pose | Before | After |
|---|---|---|
| Sitting | 1,063 | 1,806 |
| Eggbeater | 168 | 301 |
| Shoot | 102 | 195 |
| Pass | 160 | 289 |
| Receive | 165 | 303 |
| Possession | 131 | 253 |
| Fake | 176 | 289 |
| Steal | 175 | 296 |
| Block | 100 | 194 |
| Goalkeeper | 85 | 153 |
| Jump | 59 | 107 |

Interpretation: the fit reduced hip triangle area in **every** pose, including poses that were previously acceptable (Standing, Walking, Celebrate). It fixed nothing measurable and made the compression the developer complains about worse. This is the opposite of the milestone goal.

Positive-or-neutral observations: `max_hip_vertex_step_m` is essentially unchanged (largest change ≈ +0.002 m in Walking), so the candidate did not introduce new popping or frame-to-frame jitter, and triangle count/topology/bone count/avatar validity are unchanged. Its failure is purely a volume/weighting problem, not a topology or rigging break.

### 7.4 What the fit actually changed (from `Source-fit.json`)

- 550 vertices had weights modified; maximum weight change 0.0399 (small).
- Channel displacement deltas: shoulder channels ~52–64 mm elevated/loaded, `HipContour` ~71–84 mm, `Muscle_*` ~28–65 mm. These are large surface translations for a corrective that is supposed to be a few millimetres of contour.
- Hip weight audit by sector (after fit): anterior 94 vertices / 258 triangles, mean pelvis weight 0.688; posterior 91/246, pelvis 0.795; lateral 64/173, pelvis 0.467; medial 100/318, pelvis 0.872. Femur edge-jump p95 reaches 0.35–0.49 in posterior/anterior sectors — i.e. neighbouring vertices still disagree strongly about which bone owns them, which is exactly the mechanism that collapses triangles under flexion.
- Shoulder pivots are symmetric to ~0.1 mm, so the arm joints are not mis-sited.

Conclusion: the fit moved already-suspect hip weights further, and the ~80 mm `HipContour` displacement is the plausible direct cause of the area collapse. Any next attempt must reduce, not increase, the femur/pelvis weight disagreement before moving surface vertices.

### 7.5 Visual state (qualitative, from the available renders)

I inspected these files directly; none of them is an after-change render, so they describe the state the developer is rejecting, not the result of 33A.7A:

`docs/Evidence/Milestone33A7A/Before-Quick-Match.png`, `docs/Evidence/Milestone33A4C/Studio-Shoulder-Close.png`, `docs/Evidence/Milestone33A4C/Studio-Swimming-Rear.png`, `docs/Evidence/Milestone33A5A1/Flexion-Sweep.png`, `docs/Evidence/Milestone33A5A1/Swimming.png`, `docs/Evidence/Milestone33A5E1/Fixtures/Practice-{Shoulders,Hand,Goalkeeper,Block,Possession}.png`.

Observations relevant to the developer's rejection list in `plan.md`:

- **Inward crease below the garment / upper-thigh transition** — visible as a pinched seam where the swimwear hem meets the upper thigh; the surface turns in sharply instead of continuing the hip's convex sweep. This is the same region the metric table marks as collapsing.
- **Gluteal volume and garment deformation** — the rear silhouette loses roundness towards the hem, and the garment surface flattens rather than stretching over the glute; `Studio-Swimming-Rear.png` shows the flattening clearly in the water pose.
- **Seated compression** — `Sitting` is by far the worst numeric pose (0.18 → 0.06 minimum) and matches the visual: in seated frames the hip region reads as folded rather than compressed.
- **Shoulder contour** — the deltoid outline in `Studio-Shoulder-Close.png` is serviceable but the transition from deltoid into upper arm is soft; there is no hard crease, but no clear deltoid head either.
- **Armpit folds** — in raised-arm frames the armpit closes into a crease with a visible pinch rather than a smooth web.
- **Biceps/forearm** — the upper arm reads as a single tapered tube; the biceps belly and elbow taper are understated. Forearm width is close to symmetric to the upper arm, which flattens the silhouette.
- **Trapezius coordination** — the neck-to-shoulder line is nearly flat; there is little trapezius rise, which makes the shoulders look narrow in the broadcast camera.
- **Palm fit / fingers** — `Practice-Hand.png` shows the ball contacting the palm with visible separation at the finger bases; grip reads as "hand beside ball" at some frames. `Practice-Shoulders.png` shows the raised pass arm with the elbow slightly ahead of the shoulder line.
- **Toe articulation** — not assessable from the available crops; no close-up of the feet exists in the 33A.7A evidence.

Because no after renders exist, **I cannot state whether the candidate improved or worsened any of these visually** — only that the hip metrics got worse.

### 7.6 33A.7A status summary

- Goal: remove inward crease, restore upper-thigh transition, muscle volume, glute/garment deformation, seated compression, shoulder contour, armpit, biceps/forearm, trapezius, palm/finger, digits, toes.
- Delivered: an offline fit script, a verifier, one candidate mesh measured privately, and a live handoff.
- Not delivered: integration, after visuals, final report, manual guide, file manifest, Blender source, reproducible candidate.
- Measured effect: hip area ratio worse in 16/16 poses; compression counts roughly doubled; no new jitter.
- Verdict: **33A.7A is an abandoned partial experiment, not a milestone completion.** Treat the working tree's anatomy state as production 33A.4C.

---

## 8. Risks and hazards

1. **No checkpoint.** Three milestones of work (33A.5E, 33A.5E.1, 33A.7A) sit uncommitted on top of a 33A.6 `HEAD`. A bad edit or editor crash loses them. Only the developer may commit; suggested boundaries are listed in §10.
2. **Mixed milestones in one tree.** Gameplay (33A.5E/5E1) and anatomy (33A.7A) changes are interleaved; `AthletePoseCorrectives.cs` is touched by anatomy, while the restart partial and AI files are gameplay. Reviewing them as one diff hides regressions.
3. **Stale instructions.** `AGENTS.md` still says Milestone 12 / Milestone 11 are the authorized work and that setup must use the M12 hub menu, while `plan.md` and the tree are at 33A.5E/33A.6/33A.7A. A new session following `AGENTS.md` literally would work on the wrong milestone. See §9.
4. **Irreproducible after-evidence.** `After-*.csv` cannot be regenerated because the candidate mesh and `Temp/Wps33A7A` are gone. Any future claim about that candidate is unverifiable.
5. **`plan.md` top handoff is older than the tree.** It documents 33A.5E as "current delivery" and lists 33A.7A as future, while 33A.7A work exists uncommitted and has its own handoff. The ordering is currently: `plan.md` top → 33A.6 → 33A.5D; 33A.5E.1 and 33A.7A handoffs are only discoverable by filename.
6. **No automated tests.** Every verification is a manual-entry static script; a refactor can break gameplay without any test failing.
7. **Environmental Burst warnings.** Smart App Control blocks cached Burst DLLs; this is not a project bug but will slow iteration and can mask genuine Burst errors if ignored.
8. **TMP fallback asset noise.** The modified `LiberationSans SDF - Fallback.asset` should not be committed blindly; confirm whether it is an intended TMP regeneration.
9. **Line-ending churn.** Git warns LF→CRLF on many modified files; the developer's normalisation policy should be applied consistently rather than per-file.
10. **Unverified device behaviour.** 33A.5E/5E1 touch and restart controls are only Windows-Editor verified; nothing here changes that.

---

## 9. Recommended `AGENTS.md` corrections (not applied)

`AGENTS.md` is a permanent-rules document with an embedded milestone paragraph that is now wrong. I did **not** edit it. Recommended replacement of the stale milestone text with a pointer-only statement:

- Replace the Milestone 12 / Milestone 11 authorization paragraph with: "The newest handoff at the top of `plan.md` is the only authorized milestone. Do not infer scope from this file. Current tree may be ahead of `plan.md`; inspect the newest `docs/MILESTONE_*_LIVE_HANDOFF.md` before acting."
- Keep the permanent rules verbatim: human-only Git writes, no deletion of legacy projects, Unity `.meta`/serialized-reference preservation, Android cost awareness, Input System requirement, no milestone skipping without authorization.
- Add one line: "Do not commit automatic checkpoints; propose exact `git` commands for the developer instead."
- Add one line: "Verification must distinguish Blender/offline evidence from Unity evidence and from device evidence."

I also recommend (again, not applied) that `plan.md` gain a short "working tree ahead of HEAD" note pointing at `docs/MILESTONE_33A7A_LIVE_HANDOFF.md`, since the top of `plan.md` currently ends at 33A.6.

---

## 10. Suggested commit boundaries (for the developer to run manually)

Shown for convenience only. **I did not run and will not run these.**

1. 33A.5E gameplay + docs + evidence + plan:
   `Assets/Scripts/Gameplay/*` restart-related files, `MatchRules.Restarts.cs(.meta)`, `Tools/Verification/ProfessionalRestartVerification.cs`, the five restart/AI docs, `docs/Evidence/Milestone33A5E/`, the 33A.5E handoff set, `plan.md`.
2. 33A.5E.1 defensive AI:
   `PrototypeSwimmerAI.cs`, `PrototypeTeamTactics.cs`, `SwimmerContactSolver.cs`, `Tools/Verification/DefensivePressureVerification.cs`, `docs/INTELLIGENT_DEFENSIVE_AGGRESSION.md`, `docs/NATURAL_FOUL_AND_ADVANTAGE_EVALUATION.md`, `docs/Evidence/Milestone33A5E1/`, the 33A.5E.1 docs.
3. 33A.7A anatomy: **do not commit yet** — it is incomplete and numerically regressive. Either finish it or revert `AthletePoseCorrectives.cs` to `HEAD` and keep the fit script/verifier as tooling.
4. Separately review the TMP fallback asset before any of the above.

Because files 1 and 2 overlap, a clean separation likely requires path-level staging plus a follow-up commit; that is a judgement call only the developer can make.

---

## 11. Recommended next small task (one, not a milestone)

**OC.002 — Isolated hip/glute correction with Edit Mode regression fixtures (no production integration until metrics pass).**

Scope, in this order:

1. Add `Assets/Tests/EditMode/` with an `.asmdef` referencing `UnityEngine.TestRunner`/`UnityEditor.TestRunner` and `com.unity.test-framework`, plus `com.unity.test-framework` in `manifest.json`. Ship 4–6 fixtures that read the existing `docs/Evidence/Milestone33A7A/*-pose-samples.csv` baselines as expectations and assert, on the production mesh:
   - `hip_area_min` per pose is **not lower** than the 33A.7A `Before` values,
   - `hip_below_35pct` does not increase,
   - `max_hip_vertex_step_m` stays at or below the `Before` value,
   - vertex count/triangle count/bone count/blend-shape count unchanged.
   This converts the current one-off CSV comparison into a repeatable gate.
2. Fix the actual cause first: reduce femur/pelvis weight disagreement in the posterior and anterior sectors (currently p95 edge jumps 0.35–0.49) before displacing `HipContour` vertices. Target the crease and glute transition analytically; keep per-vertex channel displacement in the 5–15 mm range, not 70–84 mm.
3. Re-run the capture with the same 16 poses and require the gate from step 1 to pass **before** touching the production FBX/prefab.
4. Only after numeric pass: render after views at all four angles for Standing, Sitting, Eggbeater, Swimming, Goalkeeper and Block, add them to `docs/Evidence/Milestone33A7A/`, and write the missing final report, manual guide and files manifest.

Explicitly out of scope for OC.002: shoulder/armpit/biceps/trapezius, hands, feet, equipment, 33A.7B, 33B, and any gameplay change.

---

## 12. Manual inspection steps (exact)

1. Confirm the tree state yourself:
   `git status --short` and `git log -1 --oneline`.
   Expect `HEAD = 9ee25d1 … 33A.6` and 34 modified + 21 untracked entries.
2. Confirm the production mesh is untouched:
   `git hash-object "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/StudioAthleteArticulation.fbx"`
   Expect `cb2fa090a597cfaa849bcc2c367bec8f47fefbbf`.
3. Confirm the candidate is gone:
   `Test-Path Temp/Wps33A7A` → `False`; no `*.fbx` newer than 8 Dec under `Assets/ProductionAthletes`.
4. Read the 33A.7A numbers yourself:
   `Import-Csv docs/Evidence/Milestone33A7A/Before-pose-samples.csv` and `After-pose-samples.csv`, group by `pose`, compare `hip_area_min` and `hip_below_35pct`.
5. Inspect the pre-change visuals listed in §7.5 (they show the state being rejected).
6. In the Editor, without saving, open `Assets/Scenes/OlympicMatchArena.unity` at `HEAD` mesh state and use **Play > Quick Match** to look at the hip/glute under Sitting, Eggbeater and Block in the broadcast camera. This is the only way to see the real production deformation; no after-change render exists.
7. `unity command editor status` should report `ready`, `compiling=false`, `playMode=stopped`.
8. Decide commit boundaries (§10) and discard or finish 33A.7A (§7.6) before authorizing any later milestone.

---

## 13. Verification accounting (claims discipline)

| Claim | Basis |
|---|---|
| `HEAD` is 33A.6, three milestones uncommitted | fresh `git rev-parse`, `git log`, `git status` |
| Production FBX/prefab/Blender source unchanged | blob hash `git hash-object` + `git status` absence + file mtimes |
| 33A.7A candidate mesh is gone | `Temp/Wps33A7A` absent, no candidate FBX under `Assets` |
| Candidate made hip deformation worse | recomputed from the two 512-row CSVs; tables above |
| No after renders / report / guide / manifest | directory listing of `docs/Evidence/Milestone33A7A` and `docs/` |
| 33A.5E/5E.1 implemented and evidenced | handoffs, final report, 41 + N evidence files, recorded PASS results |
| Editor idle and compiling false | `unity command editor status` at inspection time |
| Zero project tests; no `.asmdef` | `test list --mode editor` returned 0; `Assets/Tests` absent |
| Visual defect descriptions | direct inspection of the named PNG/JPG files, pre-change only |
| 33A.7A did not improve visuals | **not claimed** — unprovable without after renders |
| Android/device behaviour | **not claimed** — not tested |

Not verified by this task: fresh compilation, Play Mode gameplay, restart behaviour, defensive AI behaviour, water rendering, performance on device, any after-change anatomy appearance.

---

## 14. Bottom line for the developer

1. Commit or explicitly park 33A.5E and 33A.5E.1 — they are real, evidenced work sitting on a moving tree.
2. Do not promote 33A.7A. It is an incomplete candidate that made the measured hip deformation worse and left no after visual evidence.
3. Fix the permanent-instruction drift in `AGENTS.md` so the next session reads the newest handoff instead of the M12/M11 paragraph.
4. Authorize one small task: a repeatable Edit Mode gate on the pose metrics, then an analytic hip/glute correction, then integration — before any further milestone.

End of OC.001. No further changes were made.
