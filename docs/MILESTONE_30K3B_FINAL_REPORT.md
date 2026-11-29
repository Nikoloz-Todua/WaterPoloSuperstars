# Milestone 30K.3B final report

The production OlympicMatchArena now opens the walkout on both teams, uses pose-validated grips for the captain pennants and takes both teams from the dry lineup to a short head-up swim. The existing Q1 sprint remains the live handoff. The new neutral aquatic thrust is independently available in Test Lab.

## Implemented

**Task A.** Both teams and both coaches advance together before any individual focus cut. The new opening angle shows both lanes. A closer, asymmetric view favors the human team before the brief opposing-side shot. The two render-only referee copies walk to their marks. Roster-cast captains approach, brake, turn, carry their own pennants, exchange them at the grips, and high-five with free hands. Both follow separate-depth crossover and return routes and greet each of the six other opposing starters. Pennants Only, Captain Greeting and Full Sportsmanship are selectable in the PreMatchPresentation component. The default is Full Sportsmanship. [Paired poses, props and exact setup](PROFESSIONAL_CAPTAIN_EXCHANGE_AND_PAIRED_INTERACTIONS.md)

**Task B.** Fourteen spaced routes approach the measured south coping. One authored compact, feet-first entry aligns to the existing pause clock and continues through flight, an evaluated sole crossing, resistance underwater, resurfacing and the approved freestyle blend. The original contact renderer provides rings, foam-like highlights, droplets and a short underwater cue with its existing budgets. The neutral thrust has its own authored leg drive and arm posture. It blends from and back into existing eggbeater. The coaches and officials stay on deck. [Entry geometry and water effects](AUTHENTIC_POOL_ENTRY_AND_AQUATIC_TRANSITIONS.md) · [Neutral thrust](PROFESSIONAL_AQUATIC_VERTICAL_THRUST.md)

The editable Blender file is `SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_CeremonyTransitions_001.blend`. It retained the 66-bone rig and added the five 60 Hz Actions below. The animation-only exports have the same names with the `.fbx` extension in `Assets/Resources/CeremonialMotion/`. The existing production Humanoid Avatar is used on import with the motion baked in place.

| Action | Source frames |
| --- | ---: |
| WPS_Ceremony_Pennants | 0–108 |
| WPS_Ceremony_HighFiveLeft | 0–54 |
| WPS_Ceremony_HighFiveRight | 0–54 |
| WPS_Aquatic_Entry | 0–162 |
| WPS_Aquatic_VerticalThrust | 0–90 |

| Default ceremony order | Seconds |
| --- | ---: |
| Existing stadium opening | 6.75 |
| Shared walkout with team focus cuts | 10.80 |
| Formal lineup | 3.60 |
| Captain approach, exchange and reciprocal greeting | 5.80 |
| Captain crossover and greetings | 13.00 |
| Existing coach hold | 2.65 |
| Existing starting sevens | 3.80 |
| Group pool entry and first strokes | 8.20 |
| Match-start camera return | 1.20 |
| **Total** | **55.80** |

## Automatically verified

| Short Windows Editor check | Observed outcome |
| --- | --- |
| Full production introduction | Both leads progressed during the same walkout interval. Two transfers and 13 greetings were counted. Fourteen athletes and two coaches remained in the expected roles. |
| Contact alignment | Both pennants transferred once. A focused geometry sample found minimum paired palm gaps of approximately 26 and 27 mm with opposed grip faces. |
| Group pool entry | One event for each of the 14 entrants. The feature's impact was visible. A separate 28-ankle sample estimated at least 3.7 cm above the lip, 1.07 m above the pool floor and 1.05 m between same-team lanes. These are pose-landmark measurements. The sampled submerged interval advanced 0.78 m, the sampled head reached about 0.23 m below water and the subsequent freestyle head was about 0.12 m above the surface. |
| Neutral thrust | Chest and head rose 0.44–0.47 m across samples. Hips rose 0.43–0.46 m and the last sampled shoulder rose about 0.47 m. The right hand was about 0.41 m below that shoulder at peak. The recovered chest was within 0.03–0.07 m of the initial tread sample. |
| Match handoff | Ceremony held the live clock. Size and identity of the roster were retained, camera view restored to Sideline Broadcast, the cast cleared, and one physical opening pickup followed one sprint. |
| Cancellation and restart | Pointer Skip while the pennants were held in the contact window. Backspace in separate airborne and submerged runs. Pause and resume preserved the wet-stage time, camera and contact count. Wet Restart restored one sprint and two poolside coaches. |
| Boot to official match and Exit | In-memory Division 1 session opened from MainLobby. Exit during actual submersion returned to MainLobby and disposed of all presentation and arena effects. Games, coins and gems delta were zero. |
| Regressions | Alternate seed featured `prototype-blue-4` in the production arena. The right-side keeper made one parry with 0.21 m of lift and returned to neutral. The live power-shot fixture released Powerful with 0.60 m peak head rise from the precharge sample. Crawl, sprint and eggbeater used their existing clips at about 4, 6 and 0 m/s. The existing wake counter still advanced. |

## Rendered and inspected

The Game View advanced through each named pose. The three contact sheets collect the original numbered PNGs under `docs/Evidence/Milestone30K3B/`.

- Both lanes, closer human-side focus and the opponent cut. [Walkout and paired ceremony](Evidence/Milestone30K3B/Paired-Ceremony-Sequence.jpg)
- Approach, grips before contact, hand contact, the new holders, free-hand captain greeting and reciprocal visits. [Contact frame](Evidence/Milestone30K3B/07-Pennants-Contact.png) · [Walking greeting](Evidence/Milestone30K3B/11-Visiting-High-Five.png)
- Dry preparation, takeoff, impact, underwater continuation, resurfacing, head-up freestyle, grouped entry and gameplay handoff. [Aquatic sequence](Evidence/Milestone30K3B/Aquatic-Transition-Sequence.jpg)
- Tread, thrust preparation, peak, descent and recovery. [Thrust sequence](Evidence/Milestone30K3B/Vertical-Thrust-Sequence.jpg)

## Partial, failed during development and deferred

The prop join offset preserves its sampled position at the transfer moment. The body work and grip look still depend on the current hand mesh, skinning and limited finger articulation. The approach and return arc are bounded for the existing arena and tested character dimensions. The final coach transfer to their far facilities still uses a camera cut. The first contact probe missed both transfers and the first flight camera cropped the lead. Both were corrected and recaptured. One initial synthesized-input check failed while setting focus immediately before the key event. The strict immediate-cancel retries used prepared focus, actual pointer input for hand contact and actual key events for aquatic skips. [Diagnostics and primary references](MILESTONE_30K3B_DIAGNOSTIC_REPORT.md)

Physical mesh clearance, all possible proportions and aspect ratios, full replay coverage, full matches and Android behavior were outside the short verification scope. The old deck huddle remains bypassed. Warm-up, articulated team speeches, chant, synchronized thrust, formation cards, substitutions and exclusion re-entry await separate authorization. Current player rig fit, coach hand and clothing work, more tunnel detail and the previous gameplay backlog remain open. 

The developer personally accepts the previous 30K.3A foundation for now and reported the early opponent visibility problem addressed here. The former standing deck huddle remains rejected. Personal approval of the new 30K.3B animation and presentation is pending.

## Handoff

Review **Tools > Water Polo > Test Lab > Prematch Presentation > Full Current Prematch Presentation**. Use the dedicated Ceremonial Interactions and Aquatic Transitions groups to inspect contact and recovery without replaying the whole introduction. With new authorization for 30K.3C, start after PoolEntry by retaining the existing cast for warm-up. Reuse the freestyle, paired response and neutral thrust entry points for the water-based sequence, then keep the same single handoff to PrototypeMatch. [Exact Test Lab paths](MILESTONE_30K3B_MANUAL_TEST_GUIDE.md) · [File inventory](MILESTONE_30K3B_FILES.txt) · [Live handoff](MILESTONE_30K3B_LIVE_HANDOFF.md)

## Suggested Git commit

```text
30K.3B Stage physical captain greetings and aquatic entry

Show both walkout lanes from the opening frames while preserving human-team
focus and the accepted stadium, lineup and coach presentation.

Retarget five editable Blender Actions on the production Humanoid. Pair
both captains through approach, evaluated pennant grips, free-hand
contact and reciprocal visits to the opposing starters. Keep each
pennant attached to its current holder until measured contact.

Add staggered feet-first entry at the measured south coping, contact-
driven water effects, submerged momentum, a freestyle blend and a
separate low-hand aquatic thrust. Keep roster, clocks, camera restoration
and opening sprint under their existing authorities.

Verify advancing Windows frames, both transfers, all greetings and
entry contacts, skip and restart, isolated official Exit and short live
motion regressions. Retain the cut to the coach facilities. Leave hand
and mesh polish, further water choreography, replay and Android review
open.
```


## Final project state

| Item | Result |
| --- | --- |
| Unity compilation | 6000.6.7f1, revision b22767f04f04. Latest compile succeeded and the current Console has zero errors and warnings. |
| Edit and Play entry | Saved OlympicMatchArena in Edit Mode, with Assets/Scenes/Boot.unity still the default. |
| Arena GUID | 5c4d3741df6b7f54e8cfd34d391d78d1 before and after. |
| Scene SHA-256 | 8CD30D7AB97CE5CB18EAB7F5EE8D167B35D6E227648F91C71C6C21C35B74531C before, 301767CC603005437DBECEA7505F0372E8B0DD95C803FA2E815043EA559B14CA after. Repeating setup preserved both scene and shot-list bytes. |
| Real profile SHA-256 | 531ABC78807CD2CD8FCB8A8CF8222283F8C8CD418F90B28DF8D502F6D2960563 before and after. |
| Git | HEAD 5beafb23581964aa0715ee5978793d3cfeec48ec. Git stayed read-only. The checkout was clean at intake. |

Unity skill references used include the Unity Pipeline skill and the CLI Play-mode verification loop. C# runtime probes used the Pipeline script run command. Historical diagnostics are retained in the report.
