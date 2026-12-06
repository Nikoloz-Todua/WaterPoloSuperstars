# Milestone 33A.5B live handoff

## Production candidate awaiting developer sign-off

Started on `main` at `c81dc37b552241276abbec9fabdf10c8f3eca3c8` with the outstanding 33A.5A and 33A.5A.1 work and the unrelated dynamic fallback font change. Preserve these changes. The saved arena and its production WPS Athlete 002 setup are the test target.

The recorded starting collider diameter was 0.280 m and the visual axes were about 0.279–0.280 m. The Studio had independently used the same oversized diameter. World Aquatics' November 2026 Part Six §21.2 gives 68–71 cm circumference and 400–450 g. The saved arena and Studio now use a nominal 0.220 m sphere with the original yellow branded art. The rigidbody remains 0.450 kg.

The Blender/Unity calibration maps the source mesh's skin groups to the imported hand vertices. The shared prefab holds five finger chains with measured axes, a palm surface anchor and a bounded grip per side. The right-hand fit is used for field possession. The final live fit held the ball through three headings at zero center error, sampled a 0.71 mm palm clearance and 1.72 mm maximum sampled finger penetration, and preserved the real profile and backup hashes. The palm supports the ball from below and behind. A tapered wet gather reaches earlier, keeps ownership and allows an immediate shot.

Task B uses the existing authoritative phase, an earlier torso drive, a compact passing arm path, charge-dependent preparation and a release-oriented palm. The first calibrated dry catch frame preserves the physical contact point. Studio depicts recognition, contact, absorption and preview flight with the same solver. Windows tests passed three dry catches, a wet center entry, a backhand, quick and charged shots, fake-to-shot, charge cancellation, a staged legal steal, swept keeper deflection and the separate scored-ball replay. Strict compilation and production validation passed. Unity is in saved Edit Mode with Boot as normal Play entry and zero Console errors or warnings.

Review the hand in **Team > Athlete Studio > Possession > Hands** and advance **Receive**, **Pass** and **Shoot** at **¼×**. Then inspect the reach-to-gather and release in ordinary Quick Match. The sharpness of some fingertip silhouettes and the initial wet-reach gap remain visual review items. Use the report for exact test limits and the current status of unverified conditions. Stop here for developer review.

[Final report](MILESTONE_33A5B_FINAL_REPORT.md) · [Manual guide](MILESTONE_33A5B_MANUAL_TEST_GUIDE.md) · [Evidence](Evidence/Milestone33A5B/) · [Exact changed files](MILESTONE_33A5B_FILES.txt)
