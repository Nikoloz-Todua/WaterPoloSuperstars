# Milestone 33A.7B.3 live handoff

## Starting checkpoint

The milestone was explicitly authorized on 2026-12-14. `main` started at `85e6a9c0ea449f3d477fc9282c1825babd3a70c7`. The only reported working-tree modification was `Assets/Arena/CompetitionVenue/Poolside Finish.asset`. Preserve that developer edit. Git inspection is read-only.

## Current state

Recovered the saved production arena at GUID `5c4d3741df6b7f54e8cfd34d391d78d1` and the running Unity 6000.6.7f1 Editor. The starting console cursor was 21 with zero errors. The saved `PeriodSprintOff` is wired to `PrototypeMatch`, but its human path accepted manual steering and stopped without input. It used tap effort and staged the keeper in the middle. Its race path used separate manual acquisition calls and kept the clock stopped until ownership. The existing loose-ball recovery, restart, substitution and presentation authorities will carry the new feature.

Read the November 2026 standard seven-a-side regulations, Part Six, §§4.2, 6, 8, 9.4, 10.1.4, 12 and 15. The head starts behind the line, there is approximately one metre of player spacing and at least one metre from a post, and only one swimmer may be between the posts. The central field sprinter occupies that slot and the keeper starts outside a post. The match clock starts on first touch, and the shot clock starts on possession. The centered device release remains neutral. A biased release calls for a neutral throw. Actual impeding is distinct from incidental contact. [Official regulations](https://resources.fina.org/fina/document/2026/11/26/a63658dd-6078-4ef8-ab2a-2da081347f6b/_2026-11-26_World-Aquatics_CR.pdf)

## Integrated gameplay checkpoint

The saved arena pause panel and dynamic Team tab are wired. Strict Editor compilation and all six Edit Mode tests passed before the cinematic and reserve changes. The production Quick Match passed through all four starts on the isolated profile, including a pause assignment and the reversal at Q3. The human measured 4.00 m/s baseline and 6.00 m/s held sprint, with 0.898 stamina after the sample and 1.000 for the supporting teammate. Keeper recovery movement measured 1.82 m. All four first possessions in that particular mixed-input run were White. A full-effort human start and close-race quick release still need separate trials.

The formation is now staged through the normal movement solver. Athletes move laterally in front of the posts before entering their assigned goal-line lanes. That corrected the first fixture's staging jam. The loose-ball authority now enables its existing surface reach path in the opening, and tracks first touch separately from secure possession. The keyboard and HUD call a bounded PASS request. A deliberate sprint interference command uses the existing evaluated challenge palm and restart logic. Its live contact and restart remain unverified.

The in-progress presentation uses the existing GameplayCamera, a proximity-triggered time multiplier with the original physics timestep, and same-side framing after reversal. Reserves now have separate short-end entry paths and exercise slots between the end ropes and the basin wall. The reserve pair reuses the starter warm-up pose, ball flight and sweep. Compile and full-intro checks for these latest changes are pending.

## Production verification updates

- The integrated Windows Quick Match completed four starts again after the camera and time changes. A simulated Touchscreen Sprint hold won Blue possession at Q2. White won Q1, Q3 and Q4 in that run. Q4 entered 0.570×, paused at zero, resumed from 1.000× and returned to 1.000×, with the 0.020 s physics step carried through.
- The staged contact lab confirmed a Blue B press and a backward wet launch from the evaluated hand. The release used open water. An unavailable Blue racer resolved to an eligible fallback. A displaced initial drop triggered the neutral restart. A physical H challenge produced an exclusion and the existing White free-throw-ready state.
- The complete warm-up recorded 14 starter and 16 reserve entry contacts, 30 warm-up swimmers, 12 isolated practice balls and 14 reserve catches from 14 reserve passes. The overhead Game view showed both groups in the short-end water. The reserve passing and opposition previews were captured. A rerun covers the extra reserve entry cutaway and the bench transition.
- The six Edit Mode tests passed. Fresh live regression runs confirmed 27 expected pickups, three rejected backward attempts and all six dry and six wet passes. The warm-up skip cleared every practice ball and restored sixteen seats. Editor medians were 22.51 ms for warm-up, 17.43 ms for the race and 19.57 ms for live play, with one camera in all three samples.

## Saved handoff

The final contact lab confirmed a targeted Blue backward release recovered by White, a White AI backward release and exact simulation restoration on exit during the close-camera window. The later smoke test exercised a normal goal, advancing replay, centre restart and the Studio route into Practice Pool Free Swim and Ball Handling. The full intro located eight reserves per bench, including two reserve keepers across both benches.

Strict compilation returned zero errors and warnings. The final Editor Console showed zero errors and 11 repeated FMOD audio output-device warnings. Five advancing clips, nine stills and the associated telemetry are indexed. The production scene was left saved in Edit Mode with Boot as the Play entry, the expected arena GUID, scale 1 and the original 0.020 s fixed step. Profile and backup hashes matched in the fixtures. The developer's initial poolside asset edit remains present. Git HEAD is unchanged and no Git writes occurred.

The next step is developer review through Boot, Play and Quick Match. Inspect the starting head clearance and cinematic camera at the whistle, try the full and skipped introductions, and listen for the whistle on a working output device. Hardware, additional landscape safe areas and the untested live scenarios are listed in the final report. Stop with this milestone.

## Next steps

1. Trace production period starts, roster identity, input, acquisition, restart and presentation authority.
2. Implement and verify the interactive race and sprinter assignment through the saved arena.
3. Apply camera, timing, HUD and targeted warm-up refinements after the gameplay path is working.
4. Capture evidence, document coverage and restore saved Edit Mode with Boot as Play entry.
