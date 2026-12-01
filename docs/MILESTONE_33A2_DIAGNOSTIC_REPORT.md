# Milestone 33A.2 diagnostics

## Shoulder and axilla

The original Blender source is one connected, closed, manifold surface. Its 13,044 triangles have no measured degenerates. The calibrated A-pose reconstructs the input vertices within approximately 0.00000041 m. The severe dark regions appear when the skinned pose departs from that reference.

The original sampler mixed chest and upper-arm influence across a 14 mm minimum band and diverted substantial intermediate influence into the clavicle. The production upper-arm and chest axes take different paths away from the fitted A-pose. In the charged side view the affected surface visibly folds around the upper arm and chest. A matched standing probe with the correctives and lighting removed retained the axilla outline discontinuity. With lighting restored, the folded surface reads as a much darker shoulder patch. This implicates the dynamic skinning and the shading of folded surfaces. The test does not independently separate tangent deformation from geometric-normal changes or count all self-intersections.

Unity sampled the full evaluated bone matrices for the lowered arms, two recoveries and the raised keeper. The right loaded sample uses the previously calibrated physical grip. The 33A.2 bake broadens the axilla blend and prepares local shape targets from those matrices. The first measured variant used Laplacian smoothing, which compressed detail and performed poorly in the standing and swimming area checks. The retained variant constrains source edge stretch and reduces the amplitude of the lowered shape. It preserves the original proportions and keeps four normalized influences and the 66-bone hierarchy.

The numeric area check counts triangles within 0.15 m of the bind upper-arm joint whose posed area falls below 35% of their own bind area. The two meshes have slightly different evaluated bind regions. This is a deformation indicator. It does not certify contour quality, self-intersection or appearance.

## Hands and animation

Blender half-frame sampling of the original Actions measured peak hand-to-forearm bend of 127.1° in normal freestyle and 125.2° in sprint. Unity reproduced 125.3° and 123.0° from the imported clips on the production Avatar without runtime gameplay IK. The bad hand angles therefore originate in the authored motion and persist through Humanoid retargeting. The finger paths exist but the Humanoid Avatar does not map the measured knuckles. The probes use the actual skeleton child transforms.

The Unity pilot limits free-stroke swing to 19° at full weight and softly guides roll against the elbow plane. The separate Blender Action variants reach approximately 19.2° at half-frame samples. Neither path changes ball grip timing or the rest hand on other moves.

Normal locomotion uses in-place Animator Normal timing, Rigidbody Interpolate, a three-point Move blend tree, a 0.16 s parameter damping value and a separate action mask. The integrated variant adds a smooth sprint-intent component without changing motor speed. No base-layer reset was observed during the sampled original, pilot and match runs. The standalone scene removes the normal controller while the manual graph supplies the clip. Before that change, a paused manual sample could be overwritten by the controller.

## Equipment

The source UV raster places the brief region near the original molded waist and leg openings. Coloring the source atlas keeps one body material and avoids a garment/body geometric seam. The raster preserves occupied texels outside the mask before encoding. Close renders still expose isolated edge traces from the original UV boundaries and filtered color transition. Device mip and compression behavior is open.

The fitted cap uses skull rays with a maximum displacement bound, localized ear-guard adjustments, re-seated number patches and a cap-only scalp morph. The original hairstyle returns when the morph is zero. Inspect the brow, lateral hairline, ear contours and chin-strap junction before accepting the fit.

[Sampled poses, Action measurements and Game View captures](Evidence/Milestone33A2/)
