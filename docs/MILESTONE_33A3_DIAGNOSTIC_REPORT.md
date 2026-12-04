# Milestone 33A.3 diagnostic report

## Shoulder foundation

The original covered Meshy surface is the visual reference. The previous pilot reconstructed it in one calibrated pose by inverting blended production transforms. Its narrow chest-to-arm transition and clavicle redistribution allowed retargeted arm rotation to pull the chest, axilla and trapezius region with the humerus. The subsequent outline and normal-map shading exaggerated the folds. Under equal lighting the candidate recovers the rounded shoulder at rest, supporting a deformation cause. Tangent contributions and local self-intersection counts remain unmeasured.

The 33A.2 corrective generator applies its inner-loop stretch constraint only after the neighbor loop has ended. This leaves the final neighbor as the only tested edge. The 33A.3 Blender experiment uses a body-specific direct bind with no inverse-skinned rest geometry. It keeps the 66-bone hierarchy, fits the clavicles, arms, wrists, hands and legs by landmark, and broadens weights over the connected deltoid and axilla. The original wrist and finger landmarks now carry one fitted palm frame. A source connectivity cut below 1.36 m separates the torso and limbs. The audit found 28 torso or leg vertices with old arm influence and five arm vertices with incomplete arm influence below 1.32 m in the reused historical base sampler. Connected-source weights remove the observed leg spikes.

Eight localized blend shapes approximate dual-quaternion volume support using actual Unity matrices. Standard linear skinning remains active in both engines. The sampled body has 13,044 triangles, 6,524 Blender vertices, zero degenerate faces, 52 weighted bones, and at most four influences per vertex. The editable blend stores the original geometry as a hidden reference and keeps the candidate neutral in the authored bind pose.

## Wrist and digits

Historical authoring diagnostics measured about 127° in freestyle and 125° in sprint. Isolated Unity samples still reach about 115–117° on the new Avatar. Applying the existing pilot free-stroke swing limit holds the bone-angle probe at 19° on both rigs. Stand, eggbeater and keeper poses retain their own evaluated wrist angles. This check measures the forearm-to-middle-finger base direction, so roll and ball alignment require visual and contact review.

The new rig also picks up a fixed curl during clip evaluation. The index phalanges deviate by about 34.5°, 36.5° and 36.5° from local bind with essentially zero positional shift. The cumulative finger transform reaches about 106.7° relative to the palm. The rendered wrist close-ups use an explicitly instrumented neutral-digit probe that restores bind-local poses after evaluation. That isolates the finger distortion and demonstrates the surface with the original hand posture. It does not establish an import-level fix or grip compatibility. A trial with additional optional Humanoid finger mappings produced the same distortion.

## Remaining gate

The standing and elevated shoulder contours improved. Read the opposing freestyle views and sprint cycle for remaining axilla folds. Several dynamic compression peaks still meet or exceed the 33A.2 comparison. Both candidates use their own bind-coordinate shoulder neighborhoods, so the sampled area ratio is an indicator and not a direct volume or intersection measurement. The standalone Shoot and Pass clips do not exercise the procedural charge, release or evaluated ball contact. Those gates and the candidate's match-side attachment integration remain open.

[Bind and Unity evidence](Evidence/Milestone33A3/)
