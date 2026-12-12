# Evidence storage and cleanup review

## Inventory at the start of Milestone 33A.7A.2

There were 1,799 files totaling 839,182,601 bytes (800.3 MiB). The inventory had 1,457 images, 11 MP4 videos, 127 CSV files and 204 other files. SHA-256 identified 55 exact-duplicate groups with 90 extra copies totaling 12.9 MiB. The documentation scan found 567 files named by exact evidence-relative path. Folder links and dynamically constructed references can cover additional files.

| Largest directories | MiB |
| --- | ---: |
| Milestone33A7A1 | 97.0 |
| Milestone33A2 | 53.1 |
| Milestone33A4D | 46.4 |
| Milestone33A4B | 45.8 |
| Milestone33A4C | 45.0 |
| Milestone30B | 43.6 |

Largest files include the 3.86 MiB penalty selection video, the 3.64 MiB 33A4B baseline skin matrices, the 2.66 MiB 33A4D Boot capture and the 2.65 MiB Practice Pool workflow video. The matrices support fitting. The videos and Boot capture document distinct behavior.

## Retention and cleanup candidates

| Classification | Recommendation |
| --- | --- |
| Essential | Keep the historical Milestone33A7A Before and After CSVs and import summaries used by all six Edit Mode tests. Preserve the intentionally incomplete After evidence state, which the completeness test uses. Keep 33A7A1 motion CSVs, trial pose CSVs, import summaries and fitted-asset verification definitions. |
| Useful history | Keep accepted anatomy comparisons, production and Practice Pool recordings, original pose matrices used by fit scripts, the 33A7A1 matched views and representative frames of each failed approach. |
| Redundant candidate media | Review the 64 Trial and Flexion contact sheets first. They total 24.6 MiB. Keep representative failed standing, walking, sitting and eggbeater views and their full telemetry. Keep Surface and Curvature comparison sheets with the corresponding recipe and residual defects. |
| Exact duplicates | At most 12.9 MiB across the tree, before overlapping other cleanup groups. Keep an original and update each direct reference before removing any copy. For example, 33A7A1 Before, Flexion and Surface standing hip sheets have identical bytes. 33A4 After-Swimming-Recovery and 33A4B Before-Swimming-Recovery also have identical bytes and different historical link roles. |
| Older nonessential captures | Review repeated unreferenced screenshots of equivalent camera states for each milestone. A missing exact-path hit is only a review signal. |
| Temporary diagnostics | Keep per-frame images, duplicate viewpoints, captures used solely to tune a detector and disposable candidate imports in Temp. Before retiring any historical media, preserve the CSVs and retain a compact comparison that shows the failure. |
| Further inspection | Inspect near-duplicates visually before approval. Keep unique MP4 timelines, profile-safe regression evidence and historical comparisons that a replacement summary cannot reproduce. |

The tracked 5,734-byte root file is named 'erstoduaUnityProjectsWaterPoloSuperstars' followed by private-use character U+F022. It is plain-text shell output containing 19 warning lines and local project paths. A content scan found no common credential markers. No runtime or documentation reference was found at the start. Its name and output are consistent with accidental redirection, but the originating command is unknown. Recommend removing it in a developer-owned cleanup after inspection.

The root-level Assets/Wps33A7A1Trial.fbx GUID resolves only to its own metadata in assets. The standalone verification script explicitly loads this path. Keep it with its associated evidence until a reproducibility package exists. The final report records the identified candidate and fit requirements.

## New evidence budget

Use approximately 8–15 final images or comparisons and 3–5 short clips when those establish the behavior. Keep complete numerical samples, test outputs and a compact index. Take intermediate or per-frame captures under Temp. Keep semantic baseline and failure examples even when an exact duplicate can be represented by a reference. Historical tracked removals require developer approval.
