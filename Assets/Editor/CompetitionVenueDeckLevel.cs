using System;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        const string DeckLevelFinish = "Deck-level competition finish";
        const float DeckLevel = .700f;
        const float BasinHalfWidth = 12.50f;
        const float BasinHalfLength = 25.00f;
        const float RimWidth = .060f;
        const float GutterWidth = .280f;
        const float DeckJoint = .020f;
        const float DeckOffset = RimWidth + GutterWidth + DeckJoint;

        [MenuItem("Tools/Water Polo/Arena/Apply Deck-Level Competition Finish")]
        public static void ApplyDeckLevelFinish()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");

            var venue = Required(RootName);
            var finish = venue.Find(PoolsideFinish);
            if (finish == null)
                throw new InvalidOperationException("Apply Upper Bowl and Poolside Finish first.");
            if (finish.Find(DeckLevelFinish) != null)
            {
                ApplyCompetitionSideFinish();
                return;
            }

            var setup = new CompetitionVenueSetup { assetPath = PoolsideAssets, root = finish };
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(PoolsideAssets))
                if (asset != null) setup.stored[asset.name] = asset;
            setup.BuildDeckLevelFinish();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The deck-level competition finish did not save.");
        }

        void BuildDeckLevelFinish()
        {
            Hide(root.Find("Access side shot clocks"));
            Hide(root.Find("Recessed perimeter overflow"));
            root = Child(root, DeckLevelFinish);
            BuildFlushOverflow();
            BuildCompetitionSideFinish();
        }

        void BuildFloorShotClocks(Transform group)
        {
            var enclosure = (Material)stored["Shot clock midnight enclosure"];
            var surround = (Material)stored["Shot clock anodized bezel"];
            var display = (Material)stored["Poolside fixed 30 shot clock"];
            var housings = new Parts(this, group);

            foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
            {
                // Mirror the floor markings on both long sides, with a slight turn towards midfield.
                var foot = new Vector3(side * 13.54f, DeckLevel, end * 16.24f);
                var towardPool = new Vector3(-side, 0, -end * .22f).normalized;
                var yaw = Quaternion.LookRotation(towardPool);
                var lean = Quaternion.LookRotation(towardPool + Vector3.down * .095f);
                var body = foot + Vector3.up * .296f;

                foreach (int shoe in new[] { -1, 1 })
                    housings.Bevel(enclosure, foot + yaw * new Vector3(shoe * .277f, .028f, -.018f),
                        new Vector3(.116f, .056f, .46f), .019f, yaw);
                housings.Bevel(enclosure, body, new Vector3(.825f, .455f, .337f), .036f, lean);
                housings.Bevel(surround, body + lean * new Vector3(0, 0, .163f),
                    new Vector3(.779f, .410f, .034f), .019f, lean);
                foreach (int cheek in new[] { -1, 1 })
                {
                    housings.Bevel(surround, body + yaw * new Vector3(cheek * .411f, .064f, -.048f),
                        new Vector3(.022f, .067f, .136f), .009f, yaw);
                    housings.Box(enclosure, body + yaw * new Vector3(cheek * .424f, .064f, -.048f),
                        new Vector3(.009f, .026f, .089f), yaw);
                }

                var glass = body + lean * new Vector3(0, 0, .183f);
                var right = lean * Vector3.right * .368f;
                var up = lean * Vector3.up * .182f;
                var face = new ChampionshipArenaMesh();
                face.Face(glass - right - up, glass + right - up, glass + right + up, glass - right + up,
                    lean * Vector3.forward, Vector2.right, Vector2.zero, Vector2.up, Vector2.one);
                Draw(group, $"Floor shot clock {side} {end}", face, display, true);
            }
            housings.Save(true);
        }

        void BuildFlushOverflow()
        {
            var formerDeck = Required("C Competition Deck Circulation and Coping");
            Hide(RendererFor(formerDeck, "Navy Event Rubber").transform);
            Hide(RendererFor(formerDeck, "Midnight Marine Enamel").transform);

            // Reshape the render surfaces at the water edge. The referee, entry and bulkhead authorities stay in place.
            foreach (string name in new[] { "Corner Team Entry Landings", "Movable Bulkheads and Competition End Access" })
            foreach (var surface in Required(name).GetComponentsInChildren<MeshRenderer>())
            {
                if (!surface.enabled || !surface.TryGetComponent<MeshFilter>(out _) ||
                    (surface.bounds.max.x < 12.501f && surface.bounds.min.x > -12.501f))
                    continue;
                UpdateVertices(surface, surface.name + " inside the coping", p =>
                {
                    p.x = Mathf.Clamp(p.x, -12.502f, 12.502f);
                    return p;
                });
            }

            ClearDeckStrips();
            FinishPoolWallMarkers();
            BuildOverflowSurfaces(Child(root, "Flush overflow and wet edge"));
        }

        void FinishPoolWallMarkers()
        {
            var ropes = Required("Continuous Competition Ropes and Reentry Rectangles");
            foreach (string material in new[] { "Competition Polymer", "Competition Red", "Competition Yellow" })
            {
                var marker = RendererFor(ropes, material);
                UpdateVertices(marker, marker.name + " with flush wall references", p =>
                {
                    // The distance colours retain their authored Z positions. Only flatten the raised wall plates.
                    if (Mathf.Abs(p.x) > 12.45f)
                        p.x = Mathf.Sign(p.x) * Mathf.Lerp(12.495f, 12.504f, Mathf.InverseLerp(12.4525f, 12.5075f, Mathf.Abs(p.x)));
                    return p;
                });
            }
        }

        void BuildOverflowSurfaces(Transform group)
        {
            var deckFinish = RendererFor(Required("C Competition Deck Circulation and Coping"), "Navy Event Rubber").sharedMaterial;
            var blue = (Material)AssetDatabase.LoadAllAssetsAtPath(Assets).Single(asset => asset.name == "Competition cobalt resilient deck");
            var porcelain = Lit("Wet edge satin porcelain", "LED Black", new Color(.61f, .71f, .76f), .32f);
            var wetWall = Lit("Pool coping blue grey ceramic riser", "LED Black", new Color(.26f, .38f, .48f), .25f);
            var recess = Lit("Recessed overflow trough liner", "LED Black", new Color(.13f, .19f, .23f), .29f);
            var grate = Lit("White interlocking overflow grating", "LED Black", new Color(.94f, .97f, .98f), .29f,
                Save(OverflowSlats()), Vector2.one);
            var deck = new Parts(this, group);

            var outerWidth = BasinHalfWidth + DeckOffset;
            var outerLength = BasinHalfLength + DeckOffset;
            foreach (int side in new[] { -1, 1 })
            {
                deck.Floor(deckFinish, new Vector3(side * (56f + outerWidth) * .5f, DeckLevel, 0), 56f - outerWidth, 140f);
                deck.Floor(deckFinish, new Vector3(0, DeckLevel, side * (70f + outerLength) * .5f), outerWidth * 2, 70f - outerLength);
            }

            // Section across the continuous ring, starting at the existing tiled basin wall.
            RingBand(deck.Part(wetWall), -.003f, .270f, -.003f, .667f, true);
            RingBand(deck.Part(porcelain), -.003f, .667f, .026f, DeckLevel, true);
            RingBand(deck.Part(porcelain), .026f, DeckLevel, RimWidth, DeckLevel, false);
            RingBand(deck.Part(recess), RimWidth, DeckLevel, RimWidth, .574f, false);
            RingBand(deck.Part(recess), RimWidth, .574f, RimWidth + GutterWidth, .574f, false);
            RingBand(deck.Part(recess), RimWidth + GutterWidth, .574f, RimWidth + GutterWidth, DeckLevel, true);
            RingBand(deck.Part(porcelain), RimWidth + GutterWidth, DeckLevel, DeckOffset, DeckLevel, false);
            RingBand(deck.Part(grate), RimWidth + .004f, .692f, RimWidth + GutterWidth - .004f, .692f, false);
            RingBand(deck.Part(blue), DeckOffset, .704f, .721f, .704f, false, false);
            deck.Save(true);
        }

        void ClearDeckStrips()
        {
            var introduction = Required("E Athlete Entrance and Anthem Presentation");
            Hide(RendererFor(introduction, "Brushed Marine Alloy").transform);
            Hide(introduction.Find("Anthem Standing Marks"));
            var circulation = Required("Flush competition deck circulation");
            Hide(RendererFor(circulation, "Pale aggregate").transform);
            Hide(RendererFor(circulation, "Satin teal fascia").transform);
            foreach (var facility in Object.FindObjectsByType<VenueTeamFacility>())
                TrimMesh(facility.transform, "Ice Blue Inlay", facility.name + " clear deck approach", p => p.y < .74f);
        }

        void UpdateVertices(MeshRenderer renderer, string label, Func<Vector3, Vector3> change)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = label;
            var t = filter.transform;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = t.InverseTransformPoint(change(t.TransformPoint(vertices[i])));
            mesh.vertices = vertices;
            var indices = mesh.triangles;
            var bounds = new Bounds(vertices[indices[0]], Vector3.zero);
            foreach (int index in indices) bounds.Encapsulate(vertices[index]);
            mesh.bounds = bounds;
            filter.sharedMesh = Save(mesh);
        }

        static void RingBand(ChampionshipArenaMesh mesh, float inner, float innerHeight, float outer, float outerHeight,
            bool poolNormal, bool modularUv = true)
        {
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                var a = Corner(i, inner, innerHeight);
                var b = Corner(next, inner, innerHeight);
                var c = Corner(next, outer, outerHeight);
                var d = Corner(i, outer, outerHeight);
                var radial = Vector3.ProjectOnPlane((a + b) * .5f, Vector3.up).normalized;
                var normal = poolNormal ? -radial : inner == outer ? radial : Vector3.up;
                var along = (b - a).normalized;
                // World distance on both sides of the mitre keeps the bars perpendicular to the gutter.
                if (modularUv)
                    mesh.Face(a, b, c, d, normal, Vector2.zero, new Vector2(0, Vector3.Dot(b - a, along) / .52f),
                        new Vector2(1, Vector3.Dot(c - a, along) / .52f), new Vector2(1, Vector3.Dot(d - a, along) / .52f));
                else mesh.Face(a, b, c, d, normal);
            }

            static Vector3 Corner(int i, float offset, float y) => new Vector3(
                (i is 0 or 3 ? -1 : 1) * (BasinHalfWidth + offset), y,
                (i < 2 ? -1 : 1) * (BasinHalfLength + offset));
        }

        static Texture2D OverflowSlats()
        {
            const int width = 128, length = 256;
            var texture = new Texture2D(width, length, TextureFormat.RGBA32, true)
            {
                name = "White overflow slats with rebated joints", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = .35f
            };
            var pixels = new Color32[width * length];
            for (int y = 0; y < length; y++)
            for (int x = 0; x < width; x++)
            {
                float across = (x + .5f) / width;
                float run = (y + .5f) / length;
                float rib = Mathf.Repeat(run * 24f, 1f);
                float edge = Mathf.Min(across, 1f - across);
                float shadow = 1f - Ramp(.09f, .21f, Mathf.Abs(rib - .5f));
                float slot = Ramp(.043f, .072f, edge) * Ramp(.014f, .032f, Mathf.Abs(across - .5f));
                float tone = .965f - .44f * shadow * slot;
                if (y < 2 || y >= length - 2) tone *= .76f;
                pixels[y * width + x] = new Color(tone, tone, tone, 1f);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;

            static float Ramp(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));
        }

        void CloseBalconyGaps(Transform group)
        {
            var midnight = (Material)stored["Recessed navy joints"];
            var cladding = (Material)stored["Satin navy balcony fascia"];
            var lining = (Material)stored["Blue grey acoustic wall"];
            var parts = new Parts(this, group);

            Balcony(32.2f, 46.8f, 6.16f, 8.02f);
            Balcony(43.2f, 57.8f, 13.89f, 15.54f);

            // A single continuous west media wall covers the disconnected shelf ends. The live screen
            // is in front of this wall, and the animated upper ribbon runs through the horizontal reveal.
            parts.Box(cladding, new Vector3(-40.72f, 7.42f, 0), new Vector3(.31f, 2.65f, 20.7f));
            parts.Box(lining, new Vector3(-42.93f, 11.61f, 0), new Vector3(.28f, 4.66f, 20.7f));
            parts.Box(cladding, new Vector3(-42.25f, 19.56f, 0), new Vector3(.29f, .64f, 21.4f));
            foreach (int side in new[] { -1, 1 })
            {
                parts.Box(midnight, new Vector3(-43.54f, 11.64f, side * 10.51f), new Vector3(2.18f, 4.63f, .34f));
                parts.Box(cladding, new Vector3(-42.17f, 17.45f, side * 10.51f), new Vector3(.52f, 4.18f, .61f));
                parts.Box(lining, new Vector3(side * 54.3f, 31.86f, 0), new Vector3(.72f, 1.42f, 137.98f));
                parts.Box(lining, new Vector3(0, 31.86f, side * 69.08f), new Vector3(108.2f, 1.42f, .72f));
            }

            var sections = Required("F Three Tier Spectator Bowl").GetComponentsInChildren<VenueSeatingSection>(true);
            foreach (int tier in new[] { 0, 1 })
            {
                var ring = sections.Where(s => s.tier == tier).OrderBy(s => Mathf.Atan2(s.transform.position.z, s.transform.position.x)).ToArray();
                for (int i = 0; i < ring.Length; i++)
                {
                    var a = ring[i];
                    var b = ring[(i + 1) % ring.Length];
                    var aToB = b.transform.position - a.transform.position;
                    var edgeA = a.transform.position + a.transform.right * (Mathf.Sign(Vector3.Dot(aToB, a.transform.right)) * AisleEdge(a));
                    var edgeB = b.transform.position - b.transform.right * (Mathf.Sign(Vector3.Dot(aToB, b.transform.right)) * AisleEdge(b));
                    float span = Vector3.Distance(edgeA, edgeB);
                    if (span < 1.9f || span > 10.2f || Vector3.Dot(aToB, edgeB - edgeA) <= 0f) continue;
                    var center = (edgeA + edgeB) * .5f;
                    if ((tier == 0 && center.z < -34f && Mathf.Abs(center.x) < 10f) ||
                        (tier > 0 && center.x < -30f && Mathf.Abs(center.z) < 10.5f)) continue;
                    var facing = (a.transform.forward + b.transform.forward).normalized;
                    var rotation = Quaternion.LookRotation(facing);
                    // Recess the finished wall well behind the aisle mouth so the access lights and steps remain clear.
                    var back = center - facing * 3.7f;
                    float opening = Mathf.Min(span, 3.9f);
                    float ground = tier == 0 ? DeckLevel : center.y - .18f;
                    float head = ground + 2.6f;
                    parts.Box(lining, new Vector3(back.x, ground + 1.25f, back.z), new Vector3(opening, 2.50f, .20f), rotation);
                    parts.Box(cladding, new Vector3(back.x, head, back.z) + facing * .36f,
                        new Vector3(opening + .16f, .33f, 1.06f), rotation);
                    foreach (int side in new[] { -1, 1 })
                        parts.Box(midnight, new Vector3(back.x, ground + 1.29f, back.z) + rotation * new Vector3(side * opening * .5f, 0, .37f),
                            new Vector3(.19f, 2.58f, .94f), rotation);
                }
            }
            parts.Save(true);

            void Balcony(float x, float z, float low, float high)
            {
                var path = new[] {new Vector2(x, -31.7f), new Vector2(x, 31.7f), new Vector2(18.8f, z), new Vector2(-18.8f, z),
                    new Vector2(-x, 31.7f), new Vector2(-x, -31.7f), new Vector2(-18.8f, -z), new Vector2(18.8f, -z)};
                for (int i = 0; i < path.Length; i++)
                {
                    var a = path[i];
                    var b = path[(i + 1) % path.Length];
                    var inset = (a + b).normalized * .34f;
                    a += inset;
                    b += inset;
                    var start = new Vector3(a.x, low, a.y);
                    var end = new Vector3(b.x, low, b.y);
                    var direction = (end - start).normalized;
                    var facing = Vector3.Cross(direction, Vector3.up);
                    var rotation = Quaternion.LookRotation(facing);
                    parts.Box(cladding, (start + end) * .5f + Vector3.up * ((high - low) * .5f),
                        new Vector3(Vector3.Distance(start, end) + .20f, high - low, .23f), rotation);
                    parts.Box(lining, (start + end) * .5f + Vector3.up * (high - low),
                        new Vector3(Vector3.Distance(start, end) + .14f, .105f, .29f), rotation);
                }
            }
        }
    }
}
