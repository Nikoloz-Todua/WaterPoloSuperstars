# Milestone 30K.4C diagnostic report

## Starting checkpoint

HEAD `178fb177841a14b091d3195ca2ddace23166831a`. The accepted 30K.4B work was present as local modifications and additions. No unrelated files appeared in the starting read-only inventory. The production scene started with GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and SHA-256 `A2E9FEBA9EAFFF5D08EFE2A35B8AFBEF97C1E455F1B9E95AE45F3F2E3CBFF48E`. The real `profile-v1.json` started at SHA-256 `895520D6AB309C61877EC00C1CD9B910B5059368EE13A9A6761146B66791BFC6`. Unity `6000.6.7f1` was advancing MainLobby through Boot with zero current Console errors or warnings. The initial inspection used the saved production arena and the same production character bindings.

## Findings and corrections

| Finding | Evidence and response |
| --- | --- |
| Exterior departure detours | The old route passed behind the net even when departure and the waiting gate shared one side. Same-side routing now takes the short exterior lane. Cross-width movement still goes behind the net. |
| Submergence exceeded rope clearance | The old generic proximity window kept the dip active further from the crossing. Exit and return now use the signed rope distance and quicker resurfacing. The original live swimmer motor still owns movement. |
| Same-whistle holds were processed individually | Validated close-contact reports now group in one physics interval and share restart context. A possession case ran with equal reduced team strength, retained possession and clock, and paired authorization after possession changed. The neutral case uses a loose restart ball. |
| Improper entry lacked a complete penalty receipt | A staged body crossing after a genuine exclusion produced exactly one additional personal foul and one penalty. The original exclusion receipt stayed active. Animation hand overlap never triggers this check. |
| Center penalty verification ended at a goal during advantage | A separate run released a wide shot while the physical rear contact was evaluated. The pending decision issued one penalty after the miss. The correct non-human taker released a physical penalty and play reached the resulting goal restart. |
| Static initialization invoked Unity's Resources API | The first roster integration smoke test raised an exception on scene start. Clip loading now runs once per `MatchRules` instance through its runtime path. Subsequent Play sessions passed their startup checks. |
| First pool-exit capture intersected the ramp | The access route pointed to the sloping entry ramp. The current reserve jump and climb use the adjacent vertical platform lip. The authored climb has bounded deck palm alignment at runtime. Contact quality and clearance are recorded separately from the successful roster transfer in the final report. |
| Presentation copy raised its feet above the crossing lane | The presentation actor now uses a contextual streamlined kick and body clearance over the crossing depth window. The live excluded swimmer still uses its existing rig and signed rope path. |

The current rule version, exact sources, and differences between real procedure and game abstractions are in the [rules matrix](PROFESSIONAL_SUBSTITUTIONS_AND_ROSTER_TRANSITIONS.md). Reproduction steps and observed results are in the [manual guide](MILESTONE_30K4C_MANUAL_TEST_GUIDE.md) and [implementation report](MILESTONE_30K4C_FINAL_REPORT.md).
