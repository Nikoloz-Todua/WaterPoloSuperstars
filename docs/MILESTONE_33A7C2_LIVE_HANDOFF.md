# 33A.7C.2 live handoff

Milestone 33A.7C.2 — four professional prematch cinematic variants, intelligent selection and gameplay-quality warm-up.

Started from Git HEAD `455a502` (Milestone 33A.7C.1). Working tree contained one pre-existing tracked change:
`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`. It is preserved and not touched.

Git writes are prohibited in this milestone. All inspection has been read-only.

## Scope being implemented

1. Shared variant architecture (`PrematchVariantCatalog`) with four complete cinematic variants reusing the saved arena, roster, cast, ceremonies, pool entry, warm-up and formation cards.
2. Stable shot identifiers per stage per variant; no duplicated scenes or athlete casts.
3. `PrematchVariantSelection`: seeded shuffle cycle over all four variants, no immediate repetition, persisted recent history in the existing non-progression `PlayerPrefs` mechanism, isolated presentation seed.
4. Development-only forced variant override (`Tools > Water Polo > Prematch Variants`), plus a fixed presentation seed option. Forced previews do not consume or corrupt ordinary history.
5. Warm-up reuse of the validated gameplay foundations: `ProgressiveFake`/`PumpPose` pump fakes, receiver tracking of the incoming ball, multi-player passing combinations, emphasis-driven shot and keeper coverage, variant-specific warm-up camera coverage.
6. Documentation, evidence and plan update.

## Baseline (accepted 33A.7C.1.3 production sequence)

- Full unskipped introduction to live possession: **73.95 s** (33A.7C.1.3). Applause 20.03 s, pennants 23.19 s, crossover 29.05 s, pool entry 42.13 s.
- 33A.7C.1 measured 46.50–46.99 s before opening setup for the shorter no-procession sequence.
- Saved asset `Assets/Arena/CinematicPrematch/Championship Sequence.asset`, `sequenceId: grand-opening`, shots for ArenaIntro (2), TeamWalkout (3), FormalLineup (2), CaptainExchange (2), TeamApplause (1).
- Stage seconds in the saved scene: arena 6.75, walkout 10.8, lineup 3.6, exchange 2.6, applause 3.2, greetings 13, pool entry computed, warm-up 19, formations 3.65/2.8.

## Status log

- [x] Repository, handoffs, director, shot asset, cast, warm-up and selection seams inspected.
- [x] Live handoff created.
- [ ] Variant catalog.
- [ ] Selection, persistence and development override.
- [ ] Director integration.
- [ ] Warm-up upgrades.
- [ ] Verification (compile, Edit Mode tests, forced-variant runs).
- [ ] Documentation, evidence, plan update.

## Continuation instructions

Read this file first, then `docs/MILESTONE_33A7C1_FINAL_REPORT.md`, `docs/MILESTONE_33A7C13_LIVE_HANDOFF.md` and the newest `plan.md` handoff. The saved production arena is `Assets/Scenes/OlympicMatchArena.unity` (GUID `5c4d3741df6b7f54e8cfd34d391d78d1`), normal Play entry is `Boot.unity`. Do not perform Git writes. Preserve the pre-existing LiberationSans fallback asset change.

## Recovery on 18 December 2026

HEAD 455a502bd04925d4903457ac6a87c1bdb1a0705b. Inherited tracked edits to PreMatchPresentation, PrematchCast, PrematchWarmup, HubApplication, HubMatchBridge and the unrelated TMP fallback. Inherited untracked variant catalog, selector, menu, fixture, telemetry, this handoff and all twenty SourceAssets references. Reviewed all twenty visually in numeric order including 19, 20 and 28. No imported references. Read the C1 report and three corrections. Saved arena GUID matches. The source already initialized local. The old Unity Pipeline package reported up_to_date. Fresh Unity Roslyn compilation with the active Bee Assembly-CSharp.rsp, -warnaserror+ and both outputs redirected to Temp passed. Boot was Play entry and auto tick already on. The first script eval timed out, subsequent calls worked. No second Editor.

Fresh isolated Boot Quick Match via Temp/BeforeC2.cs (recovered fixture V01, sparse captures under Temp) reached sprint at 72.15 s and live at 78.11 s with 16 reserves, 8 passes, 3 catches, 2 shots, 2 saves. Profile and backup matched. See Recovery-baseline.txt. The saved data is Blue and White with empty crest slots. No club selection system or knockout flag found. Division has real round and match limit. Baseline has a static line gather, common montage, weak receiver consistency and cards appearing together. Next implement timed cues, physical crossover, premium official, original gallery finish, staged cards and contact fixes. Rerun PrematchVariantVerification using unity command script run from Boot Play in an isolated profile before starting Studio.

## First integration

Retained catalog, developer menu and persistent bag. Shuffle now independent of forced seed with last-index checks, reset on subsystem registration and an unused premium promotion on a division's actual last allowed round. Competitive has no practice, Athletic starts at the waterline, Championship uses the two real official copies and mesh-only ball. PrematchCast, PrematchPairedInteractions, PrematchAquatic, PreMatchPresentation, PrematchFormationCards, PrematchGallery, WPSGallery.shader, PrematchMatchup, PrematchWarmup and an internal access point on ProfessionalRefereePose supply staging, procedural trim, contact, distinct card waves, reserved catch point and camera work. No arena edits. First compilation needed WaterVisuals import. First run found an assumed Image missing on the saved badge, now optional. First expanded fixture referenced internal Selection and now looks up PlayerSelection. Next check V04 ball pickup, both sets of cards, contacts and camera frames then AllVariantsWithClips and Skips. Source of truth for current results is the newest checkpoint below.

## Camera and verification checkpoint

First full Championship trial completed in 67.38 s, 49 moving contacts, one captain greeting, both pennants, both seven-card waves, 14 water entries, 4/4 catches, 2 shots and saves. Trial3.txt records that pre-polish run. Visual inspection caught mirrored TextMeshPro lettering and a brief overlap on the second card. Corrected orientation, raised and offset the lens, tightened the official shot, retained carry to the team exchange cut, removed the repeated overhead shot in Athletic Preparation. Recompiled. Selection passed three cycles and invalid storage recovery. Skips passed eleven cases spanning the four variants. The first case used Backspace, others Next then SkipAll, with entry allowed to run naturally for later cuts. Verified-skips.txt records each. AllVariantsWithClips running with Temp/C2Films as scratch. Grand Opening measured 63.84 s and Competitive Focus 54.37 s. The latter omitted practice and still completed both formations. Each logged 49 moving contacts, both pennants and full entry. Next finish the Athletic and Championship takes, run Crossover, WalkTrace and follow with Studio on the proven branch. Archive only encoded footage and selected contacts. The earlier inherited Variant-telemetry.txt and Skip-telemetry.txt are historical inputs.


## Full takes and spacing

Each of the four saved Quick Match runs reached live play. Athletic and Championship reached setup at 65.97 and 67.29 seconds. All four logged 49 moving contacts, two pennants, a captain greeting and 14 water contacts. Both sevens revealed 1, 2, 4, 6, 7. The first normal-render-rate trace identified one lead crowding a teammate to 0.302 m. Adjusted departure staggering. Repeated trace measured 0.656 m minimum on the walk and 0.700 m on the crossover, with 14 clappers and no backward captain samples. See Crossover.txt and Initial-spacing.txt. Controlled sole trace is in Walk-contact.txt. C3 seek exposed a pickup miss. Referee copies now take the local delta and reach from the near side. GameplaySmoke and Passes passed with redirected historical scripts under Temp/C2Regression. Continue keeper, substitution and sprint runs, then check updated takes. Never overwrite old milestone evidence.