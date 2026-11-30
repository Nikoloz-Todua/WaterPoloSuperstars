# Milestone 30K.4B live handoff

## Starting checkpoint

- HEAD `178fb177841a14b091d3195ca2ddace23166831a` on `main`. The working tree was clean. The developer accepted the 30K.4A reserve, reactive bench and upright formation presentation for now.
- Unity `6000.6.7f1` (`b22767f04f04`). The connected Editor reported Edit Mode, no active compilation, and zero Console errors and warnings.
- Production arena GUID `5c4d3741df6b7f54e8cfd34d391d78d1`, scene SHA-256 `A2E9FEBA9EAFFF5D08EFE2A35B8AFBEF97C1E455F1B9E95AE45F3F2E3CBFF48E`.
- Real `profile-v1.json` SHA-256 `5285FF191B8DFFEE6581D8DE4A270C8B9876014051095B48DB9AA5E663D50713`. This fingerprint is the baseline for this milestone.
- Historical 30K.2 exclusion missed evaluated torso contact by 0.219 m. The penalty fixture observed a goal without observing a pending penalty. Both remain open at baseline. Preserve the earlier milestone's other limitations.

## Inspection in progress

World Aquatics lists its 26 November 2026 regulations as current. Part Six is being checked directly from the official PDF. [Competition regulations](https://www.worldaquatics.com/rules/competition-regulations)

The initial Editor Play override was blank. The existing recovery command set it to `Assets/Scenes/Boot.unity`. The arena uses a 20 × 25 m field, a 22.5 × 28.6 m basin and end ropes 0.30 m behind the corresponding goal lines. Both existing re-entry rectangles are on the facility side, behind their goals. Blender MCP answered with Blender 5.2.3 LTS and the unsaved startup cube. All external generators were off, and no Blender asset was edited.

The first compile finished with zero Console errors and warnings. The historical center exclusion fixture produced an actual evaluated holding contact against Blue #3 and awarded White a free throw. The full advancing probe recorded one call, immediate selection and ball gating, underwater descent, surface arrival at (9.63, 0, −13.18), a held clock during the free-throw setup and an explicit pause, and a physical return after 18 live seconds. The referee and waiting area rendered in Game View. The end-exit route passed visually close to the post, so the correction provides more clearance for the kicking legs. The historical center penalty fixture scored without an observed delayed decision. Its close-contact starting geometry and action timing are under follow-up.

The first stable Task A run established the ordinary physical round trip. Third-foul reserve admission, additional release triggers and special rule cases have separate verification requirements. Task B uses the same authoritative eligibility to select attacking and defensive positions.

## End of this implementation

- The freshly compiled production scene passed the full 18-second route, suspended time, possession and confirmed-goal early return, replay authority, a Q2-to-Q3 gate reversal, and a third-foul reserve transfer from Blue #3 to Blue #6. Two physical holds produced separate receipts with 8.48 s and 13.28 s remaining at the same capture, and displayed White 6 on 4.
- The historical penalty fixture observed the pending decision after a better staged reaching shoulder and both inputs in the same frame. The legal goal cleared it. The taken-penalty case remains open. Press/Zone switching produced no whistle. The separate fronting displacement assertion remains open.
- 4–2, 3–3, compact defense and W control passed in isolated Windows runs. A physical cross pass in the 3–3 fixture moved an observed zone target by 0.75 m. The footage shows representative formation development and the preserved contextual HUD.
- Final arena GUID, arena file hash and real profile hash matched the baseline. The Editor is in saved OlympicMatchArena Edit Mode with Boot as the Play override and first enabled build scene. The final Unity Console had zero current errors and warnings. No Git writes occurred.

Start a continuation by reading the [final report](MILESTONE_30K4B_FINAL_REPORT.md), [special rules and route matrix](PROFESSIONAL_EXCLUSIONS_AND_REENTRY.md), [numerical tactics](MAN_UP_MAN_DOWN_TACTICAL_ARCHITECTURE.md) and [executable fixtures](MILESTONE_30K4B_MANUAL_TEST_GUIDE.md). Same-whistle opposing adjudication, deliberate illegal interference, keeper transfer through another field slot, and full immediate entry and outgoing choreography are open. Developer acceptance is pending. Milestone 30K.4C requires separate authorization.
