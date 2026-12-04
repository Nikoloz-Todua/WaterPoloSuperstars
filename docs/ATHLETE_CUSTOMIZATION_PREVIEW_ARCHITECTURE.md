# Athlete Customization preview architecture

Implementation status is pending the 33A.3 rig gate. The anatomical review is an Editor fixture. There is no new MainLobby destination, saved kit configuration or practice pool.

## Character Studio

Add a Team Management sibling destination managed by `HubView`. Reuse the shared frontend shell, including visible close navigation and Input System Back. The page owns the lifetime of an isolated preview instance of the approved candidate prefab. Give that instance a dedicated camera, preview-only lighting and a render target sized to its viewport. Release the target and the instance on page exit. Keep root motion disabled in the dry studio.

Send pointer drags and touch gestures through the same UI surface. Keep model yaw, zoom and reset local to the view. Character Studio starts in standing with the cap worn. A development-gated strip can play, pause or slow existing clips through one playback path. Label displayed clip names and distinguish live procedural actions from standalone clips. Retain all mesh and material bindings in the actual candidate prefab.

## Equipment

The 33A.3 source-bind candidate retains the original gray garment as part of its single body renderer. The existing 33A.2 UV projection and alternate separate briefs remain available for reference. A team kit should represent primary and secondary garment and cap colors, a pattern ID and optional logo references. Resolve team, competition and goalkeeper variants before sending the result to an athlete. Use a per-body UV mask and reusable pattern coordinates in the original atlas. Compare a shared URP material and precomputed variants against the extra memory and draws of existing baked colors. Test outside-mask preservation, seam filtering, mip bleed, white and black fabric response and mobile batching before rollout.

Share the cap design and number atlas while fitting the shell, guard, strap and cap-on hair to each head profile. Keep the original hairstyle visible with the cap off. Author the cap silhouette against the scalp and validate the clearance, brow, guard and chin contact from each side.

Use an in-memory preview selection derived from the team kit. Reset appearance restores its initial values. Changes can be inspected without any local profile write. Future committed team changes should request a validated transaction through the existing profile authority.

## Practice Pool

Give the page a separate mode that mounts a profile-free practice context. Reuse the real swimmer motor, goalkeeper, possession, shot, pass, fake and steal paths. Keep physical ball authority in `BallController` and any practice phase control in the existing match architecture. Character Studio can keep its own camera and equipment controls across the mode switch. Practice results must leave official progression and statistics unchanged.
