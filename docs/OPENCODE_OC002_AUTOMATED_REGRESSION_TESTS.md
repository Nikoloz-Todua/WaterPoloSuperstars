# OC.002 — Automated anatomical regression tests

- Task: OC.002, authorized limited programming task.
- Agent: OpenCode (DeepSeek V4.1 Flash Free).
- Date: 9 December 2026.
- Unity: 6000.6.7f1. Unity Test Framework **1.8.0** (builtin, already resolved as a transitive dependency of `com.unity.collections`; nothing was installed).
- Scope executed: isolated Edit Mode test assembly plus this report. No production gameplay, mesh, prefab, scene, package, profile or Git change.

---

## 1. Result

| Item | Value |
|---|---|
| Test assembly | `WaterPolo.Tests.EditMode` (Editor only) |
| Tests discovered | **6** |
| Passed | **6** |
| Failed | **0** |
| Total wall time | 3.62 s for the full suite |
| Known 33A.7A candidate rejected | **Yes** — all three metric gates flag it, and the evidence audit rejects the submission |
| Compilation | `completed`, no errors; `console groundTruth.compilationFailed = false`, `consoleErrors = 0` |
| Editor left in | stopped Edit Mode, clean scene, no Play Mode entry |

The suite passes while still proving rejection: the gate tests feed the historical 33A.7A `After` capture through the comparison logic and assert that it is rejected, while feeding `Before` against itself and asserting acceptance. A future regressive candidate therefore fails these tests; the shipped bad dataset does not.

---

## 2. Files created

Only these were added (plus Unity `.meta` files):

```text
Assets/Tests.meta
Assets/Tests/EditMode.meta
Assets/Tests/EditMode/WaterPolo.Tests.EditMode.asmdef
Assets/Tests/EditMode/WaterPolo.Tests.EditMode.asmdef.meta
Assets/Tests/EditMode/AnatomicalEvidence.cs
Assets/Tests/EditMode/AnatomicalEvidence.cs.meta
Assets/Tests/EditMode/AnatomicalGate.cs
Assets/Tests/EditMode/AnatomicalGate.cs.meta
Assets/Tests/EditMode/AnatomicalRegressionTests.cs
Assets/Tests/EditMode/AnatomicalRegressionTests.cs.meta
docs/OPENCODE_OC002_AUTOMATED_REGRESSION_TESTS.md
```

`git status` after the task shows exactly `?? Assets/Tests.meta` and `?? Assets/Tests/` added to the pre-existing tree. `WPS Athlete 002.prefab`, `StudioAthleteArticulation.fbx`, both evidence CSVs and all nine previously untracked documentation files are untouched.

---

## 3. Assembly design and why production types are not referenced

`Assembly-CSharp` cannot be referenced from an `.asmdef` (Unity resolves asmdef → asmdef; predefined assemblies are downstream consumers, not references). Rather than restructure the project — explicitly forbidden — the tests avoid production types entirely:

- **Live inspection** uses `AssetDatabase.LoadAssetAtPath<GameObject>` plus `GetComponentsInChildren<SkinnedMeshRenderer>`, `Mesh` and `Animator`/`Avatar` APIs from `UnityEngine`.
- **Corrective wiring** is read through `SerializedObject` on the `MonoBehaviour` whose `m_Script` path ends with `AthletePoseCorrectives.cs`, then `fit.groups[].channels[].shape`. This inspects the production prefab without a compile-time dependency.
- **Historical checks** parse the recorded CSVs and compare them with a pure C# gate.

Assembly definition:

```json
{
  "name": "WaterPolo.Tests.EditMode",
  "references": [ "UnityEngine.TestRunner", "UnityEditor.TestRunner" ],
  "includePlatforms": [ "Editor" ],
  "overrideReferences": true,
  "precompiledReferences": [ "nunit.framework.dll" ],
  "autoReferenced": false,
  "defineConstraints": [ "UNITY_INCLUDE_TESTS" ]
}
```

`includePlatforms: Editor` and `UNITY_INCLUDE_TESTS` keep the assembly out of player builds. No `Assembly-CSharp` change, no production script moved.

---

## 4. Metric definitions validated before comparison

Taken from `Tools/Verification/AnatomicalReconstructionVerification.cs` (`Record`, `Area`, `InHipRegion`), not inferred:

| Column | Definition | Recorded precision |
|---|---|---|
| `hip_area_min` | Per frame, minimum over hip-region triangles of `Area(deformed) / Area(rest)` | `F5` |
| `hip_below_35pct` | Count of hip triangles with ratio `< 0.35` | integer |
| `hip_above_200pct` | Count of hip triangles with ratio `> 2.0` | integer |
| `max_hip_vertex_step_m` | Largest hip-vertex displacement since the previous frame; structurally `0` on frame 0 | `F6` |

`Area` is `Vector3.Cross(b-a, c-a).magnitude`, i.e. twice the geometric area. The factor of two cancels in the ratio, so `hip_area_min = 1.0` means "undeformed" regardless.

These definitions are enforced, not assumed:

- The parser requires the exact 11-column header written by the recorder.
- It requires 16 poses × 32 frames, unique `(pose, frame)`, frames exactly `0..31`, positive finite area ratios, non-negative integer counts, and `step == 0` on frame 0.
- **Definitional cross-check**: any row with `hip_area_min >= 0.35` must report `hip_below_35pct == 0`. This ties the two columns to one measurement and would catch a recorder that changed the threshold or the region without updating its output.

---

## 5. Gate rules and their tolerances

`AnatomicalGate.Compare(baseline, candidate)` compares pose-by-pose and produces three independent finding lists plus a coverage list.

| Metric | Regression rule | Tolerance | Provenance |
|---|---|---|---|
| Area | `candidate.MinArea < baseline.MinArea - 1e-5` | `1e-5` | one unit of the recorder's `F5` output |
| Compression | `candidate.CompressedSum > baseline.CompressedSum` | none | integer counts |
| Displacement | `candidate.MeanStep > baseline.MeanStep + 1e-6` | `1e-6` m | one unit of the recorder's `F6` output |

The tolerances are representational (the smallest difference the CSV can express), not anatomical acceptance targets. No value such as "the ratio must reach 0.9" was invented. The gate answers one question only: **is the candidate measurably worse than the mesh currently in production?** It does not claim the production baseline is ideal.

`MeanStep` excludes frame 0, whose `0` is a recorder convention rather than measured motion, so the comparison measures movement instead of the first-row artefact.

`Compare` also reports coverage findings when the pose sets differ, when a dataset is structurally invalid, or when a pose is missing from either side — a comparison is refused rather than silently partial.

---

## 6. Test catalogue and results

| # | Test | Category | Evidence kind | Requires |
|---|---|---|---|---|
| 1 | `LiveProductionAthlete_MatchesRecordedBaselineAndKeepsValidHumanoidAvatar` | `LiveAsset` | **current production asset** | prefab, mesh, skeleton, shapes, Avatar, corrective wiring |
| 2 | `HistoricalPoseEvidence_IsCompleteAndInternallyConsistent` | `HistoricalEvidence` | recorded CSV | structure, completeness, metric consistency |
| 3 | `HipAreaGate_AcceptsTheBaseline_AndRejectsThe33A7ACandidate` | `HistoricalEvidence` | recorded CSV | area gate, both directions |
| 4 | `HipCompressionGate_AcceptsTheBaseline_AndRejectsThe33A7ACandidate` | `HistoricalEvidence` | recorded CSV | compression gate, both directions |
| 5 | `HipDisplacementGate_AcceptsTheBaseline_AndDetectsCandidateMotionIncrease` | `HistoricalEvidence` | recorded CSV | displacement gate |
| 6 | `CandidateEvidenceAudit_RejectsTheIncomplete33A7ASubmission` | `EvidenceAudit` | recorded artefacts | completeness audit |

### Test 1 — live production athlete

Reads `Before-import.txt` and compares it with the **live** prefab:

- 9,660 vertices, 13,044 triangles, 66 skin bones, 68 blend shapes, exact match with the recorded baseline.
- `Animator.avatar.isValid == true` and `isHuman == true`.
- No `Muscle_*` blend shape. That family is added only by the 33A.7A offline fit (`Tools/Art/FitAthleteMuscleVolume.py`), so its presence would mean the rejected candidate reached the FBX without passing the gate.
- `AthletePoseCorrectives.fit.groups` is non-empty, has shape channels, and every referenced shape name exists in the production mesh (53 distinct names validated).

This is the only test that measures the current project. It proves **asset identity**, not runtime deformation: recreating the pose metrics requires the Play Mode Studio capture.

### Test 2 — historical evidence structure

Both CSVs must parse to 512 rows (16 × 32), cover frames `0..31` per pose, share the same pose set, and satisfy the `0.35` consistency rule. This is the "validate the metric definitions" gate; it runs before any comparison is trusted.

### Tests 3–5 — the regression gate, in both directions

Each test first runs `Before` against itself and asserts **no findings** (the gate is not a blanket rejector), then runs the 33A.7A `After` capture against `Before` and asserts rejection with the documented pattern:

- **Area**: findings in **16 of 16 poses**, including `Sitting`. Worst documented values: Sitting `0.1833 → 0.0633`, Jump `0.1184 → 0.0507`, Goalkeeper `0.1500 → 0.0597`, Block `0.1287 → 0.0728`.
- **Compression**: findings in **11 poses**, total `hip_below_35pct` `2,384 → 4,186` (Sitting `1,063 → 1,806`, Pass `160 → 289`, Goalkeeper `85 → 153`).
- **Displacement**: findings in at least **5 poses**, including `Walking` (`0.018169 → 0.020369` m per frame, ≈ +2.2 mm). This confirms the test can detect motion regressions; the 33A.7A case trips it, so the "no new jitter" conclusion in OC.001 holds only for the averaged standing/celebrate poses, not for walking, swimming or sprint.

The exact counts above are what the passing assertions require: `report.Area.Count == before.PoseCount`, `report.Compression.Count >= 11`, `report.Displacement.Count >= 5`, each with a named-pose requirement.

### Test 6 — incomplete evidence is rejected

The audit separates **baseline** evidence (the two inputs a comparison needs) from **candidate** evidence (everything required before integration). The required candidate list mirrors what 33A.5E, 33A.5E.1 and 33A.6 actually shipped — final report, manual test guide, files manifest, a 14-athlete live capture and rendered views — not a new anatomical standard.

Result on the 33A.7A submission:

| Requirement | 33A.7A `After` |
|---|---|
| import summary | present |
| pose samples | present |
| 14-athlete live capture | **missing** |
| rendered `After` views | **missing** (the image sheets went to `Temp/Wps33A7A`, now deleted) |
| `MILESTONE_33A7A_FINAL_REPORT.md` | **missing** |
| `MILESTONE_33A7A_MANUAL_TEST_GUIDE.md` | **missing** |
| `MILESTONE_33A7A_FILES.txt` | **missing** |

`Before` satisfies the baseline requirement set and is accepted as a comparison input; `After` satisfies only that smaller set and is rejected as a candidate. This is the distinction between "we have enough data to measure" and "we have enough evidence to integrate".

---

## 7. Commands used

All through the existing Unity pipeline CLI, from the project root. Nothing was invoked through Git.

```text
unity command script recompile --caller plugin --skill unity-pipeline --non-interactive
unity command script recompile_status --caller plugin --skill unity-pipeline --non-interactive
unity command test list --mode editor --caller plugin --skill unity-pipeline --non-interactive
unity command test run --mode editor --caller plugin --skill unity-pipeline --non-interactive
```

Per-test confirmation:

```text
unity command test run --mode editor --filter <TestName> --caller plugin --skill unity-pipeline --non-interactive
```

Observed results:

```text
test list  -> EditMode Count 6, Assembly WaterPolo.Tests.EditMode
test run   -> 6/6 passed (EditMode, 3.62s)

LiveProductionAthlete...                   1/1 passed (3.07s)
HistoricalPoseEvidence...                  1/1 passed (3.11s)
HipAreaGate...                             1/1 passed (3.07s)
HipCompressionGate...                      1/1 passed (3.00s)
HipDisplacementGate...                     1/1 passed (2.98s)
CandidateEvidenceAudit...                  1/1 passed (2.90s)
```

Three compile iterations were required while building the assembly (missing `using System;` for `FormattableString`, interpolated-string concatenation not convertible to `FormattableString`, and `Assert.Multiple` absent from the bundled NUnit build). All were fixed inside the new files; the final compile is clean. The eight console error entries with timestamps 18:36–18:37 are those superseded compiler messages; current `console get` ground truth reports `compilationFailed: false` and `consoleErrors: 0`.

---

## 8. Environmental warnings observed

- **Burst JIT blocked by Windows code-integrity policy** (`Smart App Control / WDAC`) — repeated warning, pre-existing, unrelated to these tests. Burst jobs recompile instead of loading cached DLLs.
- **Audio device reset warning** — pre-existing environment noise.
- No test-related warnings or errors were emitted.

The bundled NUnit build lacks `Assert.Multiple`; other NUnit versions would accept it. The suite avoids it so it stays portable across Unity's `com.unity.ext.nunit 2.1.0`.

---

## 9. What this does and does not prove

Proven:

- The production prefab, mesh, skeleton and Avatar are exactly the recorded 33A.7A `Before` state, and the corrective component's shape references resolve against that mesh.
- The recorded pose evidence is structurally complete and internally consistent.
- The comparison gate accepts the baseline against itself and rejects the 33A.7A candidate on all three metrics.
- A 33A.7A-style submission that lacks renders, a final report, a guide or a manifest is rejected before integration.

Not proven:

- **Visual anatomical realism.** These are numeric and structural checks. A candidate could pass every number and still look wrong, or fail a number while looking better in one pose. Visual acceptance remains a developer review with rendered evidence.
- **Live deformation of the current mesh.** Reproducing `hip_area_min` requires Play Mode Studio capture (`AnatomicalReconstructionVerification.Before/After`), which was outside this task. Test 1 substitutes asset-identity checking, which is necessary but not sufficient.
- **That the 33A.7A candidate is reproducible.** Its FBX and `Temp/Wps33A7A` no longer exist; the `After` CSV is the only surviving measurement and is treated as historical evidence.
- **Device or performance behaviour.** Untouched by this task.

---

## 10. Repository state afterwards

- `git status` adds only `Assets/Tests.meta` and `Assets/Tests/` (10 files including metadata). All pre-existing uncommitted 33A.5E / 33A.5E.1 / 33A.7A work is intact.
- Production FBX, prefab, Blender source, scenes and profiles are unchanged; Git reports no modification to any of them.
- Editor: `status: ready`, `compiling: false`, `playMode: stopped`.
- No test wrote to the project. The suite is read-only over assets and evidence.
- Git state was not touched. Any commit remains the developer's decision.

---

## 11. Recommended usage

1. Run the suite before integrating any athlete candidate:
   `unity command test run --mode editor --filter AnatomicalRegressionTests`
2. Run it in CI or as a pre-commit manual step once the developer has established commit boundaries.
3. When a candidate is legitimately accepted and integrated, re-capture `Before`/`After` and **update the recorded baseline in the same change** — the current tests intentionally pin the 33A.7A `Before` capture so an unvalidated integration fails loudly.

End of OC.002. No further changes were made.


## 33A.7A.2 usage

The six historical tests continue to use the original 33A.7A baseline and rejected candidate. The current isolated Curvature trial has a separate export and report. It retains the known walking regression and has not superseded the baseline. New live diagnostics and compact evidence are indexed in the [33A.7A.2 report](MILESTONE_33A7A2_FINAL_REPORT.md).
