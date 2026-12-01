# Customizable swimwear and cap pipeline

## Briefs

The 002 source uses gray briefs baked across a continuous body mesh, one material and its PBR maps. The pilot clips the covered region along a higher waist and separately shaped front and rear leg openings. The original UVs remain on exposed skin. The covered area becomes a distinct competition garment with its own front/rear UVs and two material regions. It replaces the covered source faces. Identical bind positions and weight math along shared edges avoid the two overlapping surfaces typical of a shrinkwrap over baked clothing. A narrow binding is independently recolorable, and local interior smoothing softens the baked folds while retaining the edge. The editable source retains the original clothed FBX in a hidden collection.

Blue and White pilot kit assets use their own fabric and binding assignments and reuse the respective production cloth textures. The separate UV regions accept contrasting pattern and logo work. Cloth normal strength and smoothness are reduced on the pilot materials. Cap and brief palette changes in the review apply through the shared equipment component. Distinct cuts or removable swimwear would require an appropriate neutral covered base and their own border topology. The supplied cut is designed around this fit and this baked swimsuit.

## Headgear and appearance states

The fitted cap reuses the production premium fabric shell, molded guards, chin strap and two number surfaces. All parts bind to the existing head. The pilot recipe adjusts cap axis scales, center, fore-aft front-crown clearance and number offset for the 002 skull and short hair. The production team, role and number atlas bindings remain in use. White and Blue field kits and the shared keeper-red material are available. `AthleteEquipment.SetCapWorn` hides the cap and number together, revealing the original buzz cut on the unchanged hair-bearing head mesh.

The pilot can use one head surface for both states. Future high or swept hairstyles need individual side/crown fitting. Prefer a distinct cap-compatible scalp or a hideable hair asset where the original hair volume is too large for a close cap, while retaining the original cap-off shape. The two unique folders duplicate the same export. Obtain distinct, confirmed source assets before assessing each person's individual hair and face.

## Review

Use **Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Equipment and Cap Customization**. **H** toggles the cap and **T** switches the pilot between the two kit styles. Use **4** for the face and **6** for the waistband. The supplied model has a fitted front crown, independent binding, and a neutral covered silhouette. Inspect the garment at the interior thighs and around the waistband through bench, eggbeater, sprint, high shoulder movement, entry and exit. Real bench and coping contacts need the physical game routes in addition to the standalone clip sampler.

[Blender front](Evidence/Milestone33A/Blender-Pilot-Briefs-Front.jpg) · [Blender rear](Evidence/Milestone33A/Blender-Pilot-Briefs-Rear.jpg) · [Blender cap](Evidence/Milestone33A/Blender-Pilot-Cap-Fit.jpg) · [Unity Blue](Evidence/Milestone33A/Unity-Pilot-Swimwear-Blue.png) · [Unity White](Evidence/Milestone33A/Unity-Pilot-Swimwear-White.png)
