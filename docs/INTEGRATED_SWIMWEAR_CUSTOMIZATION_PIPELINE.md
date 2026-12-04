# Integrated swimwear customization

## Runtime team kit for the 33A.3B Studio

The anatomical Studio candidate keeps the original body atlas and fitted garment. Its Blender export paints coverage and side stripes into the two channels of a linear mask using source coordinates and albedo. The runtime garment shader combines the per-athlete mask and shared kit colors, guards against coloring skin at seams, and retains the original gray and fabric details. One draft can propagate to multiple prepared body bindings using shared materials and property blocks. Future shapes need per-athlete mask authoring and review.

Caps use the head dimensions, print region and strap path in `Tools/Art/Athlete002StudioHead.json`. The cap and cap number can be removed independently of the integrated suit. Red goalkeeper and optional competition caps resolve in the equipment binding. The Studio draft is in memory. The older baked variations described below remain historical alternatives. [Studio architecture and lifecycle](ATHLETE_STUDIO_ARCHITECTURE.md)

WPS_Athlete_002 imports as one closed welded body with one UV set and one material. The gray swimsuit forms part of the same 13,044-triangle surface as the skin. The original atlas contains both regions. It includes garment shading in albedo and a normal and roughness map. The pilot retains the original normal map and independently packs a matte garment smoothness value into the alpha of the URP Lit metallic/smoothness texture.

The pilot uses a per-athlete texture mask. A material split would follow triangle edges and cross the finer texture boundary. Extraction would require a new seam on an already continuous covered surface. The mask keeps the original fit, topology, UVs and single body material slot. The old standalone competition briefs and all three 33A.1 alternatives remain available.

## Bake a kit

Run Blender 5.2.3 LTS in the project root.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' -b --python-exit-code 1 --python Tools/Art/BuildIntegratedPilot.py
```

The bake rasterizes the body region into the source UV triangles and classifies the cloth by chroma within that region. It projects pattern placement from normalized garment coordinates to each texel. The same panel recipe can be reapplied to a different UV layout after calibrating that athlete's garment bounds and color mask. Eight gutter pixels extend the design into unoccupied UV space. Occupied skin outside the selected mask retains its input color values before encoding.

The supplied presets are Navy, Red, White, Black, Stripes, Two Tone and Wave. The Wave preset includes a small front-hip crest position. Pass `-- --logo <RGBA.png>` to supply artwork for that location. Use `-- --palettes <json>` to define primary and secondary hex colors and choose `plain`, `stripes`, `two-tone` or `wave`. Include `Navy` for the Blender review body and all seven named assets when rebuilding the supplied Unity comparison.

**Tools > Water Polo > Test Lab > Next-Generation Athletes > Pilot Animation Refinement > Build Integrated Pilot Assets** sets import and creates the integrated appearance and review. Blue and White live slots select their respective baked body materials through existing kit bindings. The review cycles all seven presets. Each preset is a complete body albedo, so seven simultaneously loaded options multiply albedo residency. The live prototype references two team palettes, and the texture import specifies 1024 ASTC on Android. Runtime painting, saved player customization and a shared cross-body atlas are future work.

For another athlete, verify colored and white kits at the skin boundary, UV seams and both legs in motion and at multiple texture mips. Replace body-space/chroma calibration only after inspecting that athlete's source maps. The two unique source identities remain unresolved because their FBX and texture bytes match despite different references.
