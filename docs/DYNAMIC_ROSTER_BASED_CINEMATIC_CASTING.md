# Dynamic roster-based cinematic casting

The 30K.3B final polish samples the current human side through `PrematchCast.StartingLine` during the formal lineup. Every occupied cast slot receives its own head- and chest-relative shot once. The repeated shots depend on the resolved starting identities, including the goalkeeper and captain under the existing captain selection policy. Future portraits or formation shots can reuse the same cast accessors. [Current evidence](Evidence/Milestone30K3BFinalPolish/Starting-Seven.jpg)


`PrematchCast` samples the current eligible occupied positions from `PrototypeRoster.Members` once at the beginning of the introduction. It resolves the goalkeeper and six field players for each team. Current captain selection uses the centre-forward role with the first eligible field player as fallback. Cap number and scene player ID provide stable ordering. No camera or mark serializes a particular player object. `PlayerSelection.HumanTeam` controls who gets the featured cameras.

The first two eligible noncaptain field candidates drive the featured entrance alternate. Official sessions seed the choice from their match ID. Direct launches use seed zero. The selected featured field player leads the route with the keeper and supporting athletes following across existing marks. Captain and keeper identities stay separately accessible. Test Lab's **Dynamic Cinematic Casting** uses seed one on the same saved arena and restores normal behavior when Play Mode stops. The existing Hub bridge assigns collection identity to occupied slots before the introduction runs. The presentation reads the assigned definition and keeps it distinct from the stable scene player ID.

`PresentationVisualCopy` is shared with the established presentation and replay architecture. It copies the evaluated skinned renderer structure, UV-bearing shared assets, cap number, goalkeeper cap, swimwear, and material property block. Deck posing remains local to the copied hierarchy. The coach actors have a separate presentation-only appearance asset associated with the two current team slots, but use the same camera roles and phase time. `PrematchTeamIdentity` is the presentation input for team name, color, crest and original fallback emblem. Division name and round are read from the existing session and division catalog. A direct arena launch supplies only team identity.

Future roster selection can replace the current eligible-slot resolver with the selected starting seven and explicit captain data. Future athletes and coaches keep their own visual sources; stage roles continue to resolve to those sources. A later warm-up stage can extend the existing role enum and resolver for shooter, receiver or goalkeeper. New ceremony stages can use the same duration, camera and cleanup pipeline.

[Sequence and setup](CINEMATIC_PREMATCH_STADIUM_AND_WALKOUT.md) · [Verification](MILESTONE_30K3A_FINAL_REPORT.md)

