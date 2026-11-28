# Milestone 30K.2 diagnostic report

## Starting checkpoint and scope

HEAD was `59a17b2`. The only pre-existing untracked entries were `old-plan.md` and `tatus`. Unity 6000.6.7f1 began in an existing hub-linked run at QuarterBreak with Boot as the usual Play entry. Stopping the open session left the profile fingerprint unchanged. The center fixtures use the saved arena directly with no hub context. The starting scene and profile fingerprints are in the live handoff.

## Design and risks

The old center defense was an offset from the standard defensive mark. One roster fixed step now refreshes the two existing team tactics and passes their paired contact observations to the same motor and solver. Profiles, scalar ratings and avatar assets are shared with the approved checkpoint. The contact model uses published live motor and stamina proxies. Dedicated strength, balance and difficulty tuning are absent from this scoped implementation.

The physical pass remains in the usual trajectory and surface-acquisition path. The center and marker use shared placement and predicted interception space. Reach eligibility, physical arrival time and nearest eligible pickup remain decisive. The contextual shot variants change the evaluated pose and release origin. They reuse normal ball flight and the existing pose capture path. Replay playback remains a separate verification item.

The no-whistle case is deliberate. Ordinary motor separation or close proximity is insufficient to infer holding or pushing off. The contact command supplies body location and initiation. Fouls, discipline, delay and restart outcomes still belong to MatchRules. The simulation has no dedicated sinking and grappling model. The goal-area check uses the Part Six definition, current goal frame, post edges, and ball line, with a short debounce and release exit allowance.

## Primary research

- Read the published **26 November 2026 World Aquatics Competition Regulations** directly from the official distribution. The browser reader rejected the 40 MB file. It was downloaded and text-extracted locally without a project package. Reviewed Part Six 3.5.7, 8.2.7–8.2.15, 10.1.4–10.1.5 and 11.1.1, and definitions 2.27, 2.34 and 2.42. The project models the ordinary push-off and attacking interference distinction, exclusion for intentional restriction of an unheld or dribbled opponent, and delayed adjudication for qualifying rear shooting interference. The current implementation uses a limited contact classifier, not the complete sport ruleset. [Regulations and current edition](https://www.worldaquatics.com/rules/competition-regulations)
- The center-back direction changes and leg-driven bracing follow the emphasis on position and active legs. The open-drive pattern informs the distinct post reservations and optional double center. The simulated step-out uses leg-driven propulsion and excludes the push-off described in the drill. [Schroeder center defense](https://www.waterpoloplanet.com/fundamentals-of-the-center-defender/) · [Center-back drill](https://www.jes-waterpolo.com/animated/ddefensedrill-centreback.html) · [Center entry finishing drill](https://www.jes-waterpolo.com/waterpolo/placentershotaroundtheworld.html) · [Open-center drive](https://www.jes-waterpolo.com/waterpolo/plaopenthecenterdrive.html) · [American Water Polo defense](https://americanwaterpolo.org/defense-tip-of-the-week/)
- The step-out video and the author's backhand description were available as indexed metadata. Playback and the American Water Polo offense page were unavailable via the reader. The World Aquatics Singapore 2025 match report provided competition context. No full match was watched. [Step-out demonstration](https://www.youtube.com/watch?v=rldZZwE-HhA) · [Backhand reference](https://www.youtube.com/watch?v=rr5Yf42cjcA) · [Singapore 2025](https://www.worldaquatics.com/news/4311797/second-day-of-mens-preliminary-water-polo-matches)

## Reproduction gaps

The first defender-win probe steered to the intended splash point and stopped gaining on the rolling ball. Tracking its live surface motion allowed the selected marker to gain possession via normal physical pickup. The exclusion fixture measured a 0.219 m gap between the evaluated palm and sampled torso contact point in the best observed frame. The penalty fixture scored but never observed an active delayed decision. Debugging should correlate the physical contact frame, possession state and current release phase before changing threshold values. The positive rear, front, offensive and shooting samples used the same saved production systems. [Fixture results](MILESTONE_30K2_FINAL_REPORT.md)

