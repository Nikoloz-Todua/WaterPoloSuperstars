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
        const string CompetitionSideFinish = "Competition sideline and upper aisle finish";

        [MenuItem("Tools/Water Polo/Arena/Apply Competition Sideline and Upper Aisle Finish")]
        public static void ApplyCompetitionSideFinish()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");

            var deck = Required(RootName).Find(PoolsideFinish + "/" + DeckLevelFinish);
            if (deck == null) throw new InvalidOperationException("Apply the Deck-Level Competition Finish first.");
            if (deck.Find(CompetitionSideFinish) != null) return;

            var setup = new CompetitionVenueSetup { assetPath = PoolsideAssets, root = deck };
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(PoolsideAssets))
                if (asset != null) setup.stored[asset.name] = asset;
            setup.BuildCompetitionSideFinish();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The competition sideline finish did not save.");
        }

        void BuildCompetitionSideFinish()
        {
            BuildFloorShotClocks(root.Find("Floor-mounted shot clocks") ?? Child(root, "Floor-mounted shot clocks"));
            CloseBalconyGaps(root.Find("Continuous balconies and circulation returns") ??
                Child(root, "Continuous balconies and circulation returns"));

            var finish = Child(root, CompetitionSideFinish);
            BuildCompetitionLanes(Child(finish, "Flush competition colour lanes"));
            BuildUpperAisleLandings(Child(finish, "Upper gallery aisle landings"));
        }

        void BuildCompetitionLanes(Transform group)
        {
            var platforms = Required("Elevated Referee Platforms");
            foreach (string side in new[] { "East", "West" })
            {
                var platform = platforms.Find(side + " Platform");
                var rail = RendererFor(platform, "Edge Trim and Outer Safety Rail");
                var formerDeck = RendererFor(platform, "Non Slip Walking Deck");
                if (rail.GetComponentInChildren<Collider>(true) != null || formerDeck.GetComponentInChildren<Collider>(true) != null)
                    throw new InvalidOperationException("The sideline finish has an unexpected physical component.");
                Hide(rail.transform);
                // The continuous blue deck and porcelain rim already cover this footprint.
                Hide(formerDeck.transform);
                foreach (var marker in platform.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("Platform Markers Competition")))
                    Hide(marker.transform);
            }

            var grain = Save(CompetitionLaneGrain());
            var border = Rubber("Graphite blue lane edge", new Color(.088f, .164f, .224f));
            var green = Rubber("Jade competition rubber", new Color(.14f, .62f, .43f));
            var amber = Rubber("Amber competition rubber", new Color(.95f, .735f, .235f));
            var red = Rubber("Carmine competition rubber", new Color(.83f, .185f, .235f));
            var white = Rubber("Ivory line marking", new Color(.88f, .91f, .91f));
            var lanes = new Parts(this, group);
            float half = Object.FindAnyObjectByType<ToduStudios.WaterPolo.PoolBounds>().Length * .5f;
            const float inside = BasinHalfWidth + DeckOffset + .006f;
            const float outside = 13.92f;
            const float colorInside = inside + .028f;
            const float colorOutside = outside - .044f;
            const float colorY = .710f;

            foreach (int side in new[] { -1, 1 })
            {
                // The shared porcelain joint stays exposed beside a narrow dark edge and bonded rubber surface.
                Lane(border, side, inside, outside, -half - .024f, half + .024f, .707f, .105f, .105f);
                Lane(green, side, colorInside, colorOutside, -half + 6.01f, half - 6.01f, colorY);
                foreach (int end in new[] { -1, 1 })
                {
                    Zone(amber, half - 5.99f, half - 2.01f, 0);
                    Zone(red, half - 1.99f, half - .030f, .084f);
                    Line(end * (half - .115f), .058f);

                    void Zone(Material material, float start, float finish, float corner)
                    {
                        float low = Mathf.Min(end * start, end * finish);
                        float high = Mathf.Max(end * start, end * finish);
                        Lane(material, side, colorInside, colorOutside, low, high, colorY,
                            end < 0 ? corner : 0, end > 0 ? corner : 0);
                    }
                }
                Line(0, .073f);

                void Line(float z, float width) => lanes.Floor(white,
                    new Vector3(side * (colorInside + colorOutside) * .5f, colorY + .00125f, z),
                    colorOutside - colorInside - .108f, width);
            }
            lanes.Save(true);

            Material Rubber(string name, Color color) => Lit(name, "Competition Polymer", color, .17f, grain, new Vector2(1.37f, 1.37f));

            void Lane(Material material, int side, float inner, float outer, float first, float last, float y,
                float firstChamfer = 0, float lastChamfer = 0)
            {
                var mesh = lanes.Part(material);
                Quad(inner, outer, first + firstChamfer, inner, outer, last - lastChamfer);
                if (firstChamfer > 0) Quad(inner + firstChamfer, outer - firstChamfer, first, inner, outer, first + firstChamfer);
                if (lastChamfer > 0) Quad(inner, outer, last - lastChamfer, inner + lastChamfer, outer - lastChamfer, last);

                void Quad(float a, float b, float near, float c, float d, float far) => mesh.Face(
                    new Vector3(side * a, y, near), new Vector3(side * b, y, near),
                    new Vector3(side * d, y, far), new Vector3(side * c, y, far), Vector3.up);
            }
        }

        static Texture2D CompetitionLaneGrain()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "Fine stippled competition rubber", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            var random = new System.Random(332117);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float grain = ((float)random.NextDouble() + (float)random.NextDouble()) * .5f;
                byte tone = (byte)Mathf.RoundToInt(Mathf.Lerp(191, 227, grain));
                pixels[i] = new Color32(tone, tone, tone, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        void BuildUpperAisleLandings(Transform group)
        {
            var parts = new Parts(this, group);
            var steps = parts.Part((Material)stored["Stadium aisle infill"]);
            var fascia = parts.Part((Material)stored["Satin navy balcony fascia"]);
            var upper = Required("F Three Tier Spectator Bowl").GetComponentsInChildren<VenueSeatingSection>(true)
                .Where(section => section.tier == 2)
                .OrderBy(section => Mathf.Atan2(section.transform.position.z, section.transform.position.x)).ToArray();

            for (int i = 0; i < upper.Length; i++)
            {
                var a = upper[i];
                var b = upper[(i + 1) % upper.Length];
                var delta = b.transform.position - a.transform.position;
                Vector3 left = Edge(a, delta);
                Vector3 right = Edge(b, -delta);
                float width = Vector3.Distance(left, right);
                // Straight narrow aisle seams already have infill. The 22 m scoreboard bay is an open reserve.
                if (width < 1.22f || width > 6.0f || Vector3.Dot(delta, right - left) <= 0f) continue;

                var facing = (a.transform.forward + b.transform.forward).normalized;
                float run = a.rowRun * .5f;
                float rise = a.rowRise * .5f;
                int risers = (a.rows - 1) * 2 + 1;
                float baseY = left.y - 1.56f;
                for (int j = 0; j < risers; j++)
                {
                    float y = left.y + (j - 1) * rise - .013f;
                    var p = Point(left, a, j * run, y);
                    var q = Point(right, b, j * run, y);
                    var r = Point(right, b, (j + 1) * run, y);
                    var s = Point(left, a, (j + 1) * run, y);
                    steps.Face(p, q, r, s, Vector3.up);
                    var riser = j == 0 ? fascia : steps;
                    float riserFoot = j == 0 ? baseY : y - rise;
                    riser.Face(p, q, At(q, riserFoot), At(p, riserFoot), facing);
                }

                // Finish at the height of the existing rear walk, with its cross access still open.
                float backY = left.y + (a.rows - 1) * a.rowRise + .017f;
                var rearA = Point(left, a, risers * run, backY);
                var rearB = Point(right, b, risers * run, backY);
                var wallA = Point(left, a, risers * run + 1.52f, backY);
                var wallB = Point(right, b, risers * run + 1.52f, backY);
                steps.Face(rearA, rearB, wallB, wallA, Vector3.up);
                fascia.Face(rearA, rearB, rearB - Vector3.up * (rise + .031f), rearA - Vector3.up * (rise + .031f), facing);
                fascia.Face(wallA, wallB, wallB + Vector3.up * 1.08f, wallA + Vector3.up * 1.08f, facing);
            }
            parts.Save(true);

            static Vector3 At(Vector3 p, float y) => new Vector3(p.x, y, p.z);
            static Vector3 Edge(VenueSeatingSection section, Vector3 direction)
            {
                var t = section.transform;
                float side = Mathf.Sign(Vector3.Dot(direction, t.right));
                return t.TransformPoint(new Vector3(side * (AisleEdge(section) - .014f), 0, .43f));
            }
            static Vector3 Point(Vector3 edge, VenueSeatingSection section, float depth, float y) =>
                At(edge - section.transform.forward * depth, y);
        }
    }
}
