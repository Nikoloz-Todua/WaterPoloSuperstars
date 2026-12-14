using System;
using System.Collections.Generic;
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
        const string PoolsideFinish = "Upper bowl and poolside finish";
        const string PoolsideAssets = "Assets/Arena/CompetitionVenue/Poolside Finish.asset";

        [MenuItem("Tools/Water Polo/Arena/Apply Upper Bowl and Poolside Finish")]
        public static void ApplyPoolsideFinish()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var venue = Required(RootName);
            if (venue.Find(PoolsideFinish) != null)
            {
                ApplyDeckLevelFinish();
                return;
            }
            if (venue.Find(BlueVenue + "/" + CompactDisplay) == null)
                throw new InvalidOperationException("Apply the Competition Floor and Entrance Display first.");
            new CompetitionVenueSetup { assetPath = PoolsideAssets }.BuildPoolsideFinish(scene, venue);
        }

        void BuildPoolsideFinish(Scene scene, Transform venue)
        {
            var bowl = Required("F Three Tier Spectator Bowl");
            var deck = Required("C Competition Deck Circulation and Coping");
            var thresholds = venue.Find("Deck joints stanchions and concourse thresholds");
            var oldTimers = venue.Find("Four poolside possession timers");
            var display = Object.FindAnyObjectByType<ArenaEventDisplay>().primaryClock;
            font = display.font;
            glyphs = display.fontSharedMaterial;
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
            {
                var geometry = ScriptableObject.CreateInstance<ChampionshipVenueGeometry>();
                geometry.name = "Poolside Finish";
                AssetDatabase.CreateAsset(geometry, assetPath);
            }
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (asset != null) stored[asset.name] = asset;

            root = Child(venue, PoolsideFinish);
            FinishUpperBowl(bowl);
            FinishGalleryBackWalls(bowl);
            FinishOverflowDeck(deck, thresholds);
            FinishDeckThresholds(thresholds);
            InstallPoolsideClocks(venue.GetComponent<CompetitionVenueOperations>(), oldTimers);
            BuildDeckLevelFinish();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The poolside finish did not save.");
        }

        void FinishGalleryBackWalls(Transform bowl)
        {
            var structure = bowl.Find("Bowl Structure Concourses and Portal Frames");
            TrimMesh(structure, "Precast Bowl Ceramic", "Bowl structure without exposed upper ledges",
                p => p.x < -40.95f && Mathf.Abs(p.z) < 14.87f && p.y > 14.28f && p.y < 14.76f);
            var columns = RendererFor(structure, "Midnight Marine Enamel").GetComponent<MeshFilter>();
            var abbreviated = Object.Instantiate(columns.sharedMesh);
            abbreviated.name = "Gallery columns below the acoustic lining";
            var vertices = abbreviated.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i].y = Mathf.Min(vertices[i].y, 20.35f);
            abbreviated.vertices = vertices;
            abbreviated.RecalculateBounds();
            columns.sharedMesh = Save(abbreviated);

            var wall = (Material)stored["Blue grey acoustic wall"];
            var fascia = (Material)stored["Satin navy balcony fascia"];
            var recess = (Material)stored["Recessed navy joints"];
            var galleries = new Parts(this, Child(root, "Gallery back walls and scoreboard enclosure"));
            BackGallery(33.45f, 49.4f, .71f, 6.25f);
            BackGallery(44.55f, 60.35f, 6.27f, 13.87f);

            // The reserved west scoreboard bay and the south walkout keep their clear openings.
            galleries.Box(fascia, new Vector3(-43.65f, 12.95f, 0), new Vector3(.28f, 10.8f, 21.7f));
            galleries.Box(recess, new Vector3(-43.47f, 13.04f, 0), new Vector3(.12f, 8.9f, 17.2f));
            galleries.Box(fascia, new Vector3(0, 5.63f, -39.05f), new Vector3(20.0f, 2.63f, .32f));
            galleries.Save();

            void BackGallery(float halfWidth, float halfLength, float foot, float ceiling)
            {
                float y = (foot + ceiling) * .5f;
                float height = ceiling - foot;
                foreach (int sign in new[] { -1, 1 })
                {
                    galleries.Box(wall, new Vector3(sign * halfWidth, y, 0), new Vector3(.18f, height, halfLength * 2));
                    galleries.Box(wall, new Vector3(0, y, sign * halfLength), new Vector3(halfWidth * 2, height, .18f));
                }
            }
        }

        void FinishDeckThresholds(Transform thresholds)
        {
            // Remove the duplicate end floor overlays that covered the middle of the new grate.
            TrimMesh(thresholds, "Speckled rubber flooring", "Clear end overflow thresholds", p => Mathf.Abs(p.x) < 12f);
            TrimMesh(Required("E Athlete Entrance and Anthem Presentation"), "Brushed Marine Alloy", "Unbroken athlete entry approach",
                p => Mathf.Abs(p.x) > 10.6f && Mathf.Abs(p.z + 28.8f) < 1.27f);
            foreach (var facility in Object.FindObjectsByType<VenueTeamFacility>())
                TrimMesh(facility.transform, "Ice Blue Inlay", facility.name + " without raised lane ticks",
                    p => p.y < .74f && p.x > 13.2f && p.x < 14.7f);
        }

        void FinishUpperBowl(Transform bowl)
        {
            var structure = bowl.Find("Bowl Structure Concourses and Portal Frames");
            // The isolated third gallery ledges hung above the accessible rows, in front of the rear shell.
            TrimMesh(structure, "Precast Bowl Ceramic", "Bowl structure without exposed upper ledges", p => p.y > 22.5f);
            TrimMesh(structure, "Acoustic Midnight Panels", "Bowl structure without isolated upper windows", p => p.y > 22.5f);
            Hide(RendererFor(structure, "Ice Blue Inlay").transform);

            var lining = Lit("Blue grey acoustic wall", "LED Black", new Color(.13f, .19f, .27f), .16f);
            var fascia = Lit("Satin navy balcony fascia", "LED Black", new Color(.095f, .155f, .235f), .26f);
            var reveals = Lit("Recessed navy joints", "LED Black", new Color(.055f, .085f, .13f), .15f);
            var treads = Lit("Stadium aisle infill", "LED Black", new Color(.15f, .21f, .28f), .20f);
            var shell = new Parts(this, Child(root, "Upper bowl wall lining"));

            // The side and end lining sits beyond the last seat and rear guard. Wide acoustic bays
            // absorb the old shell's high-contrast framing in both upper-seat quality representations.
            foreach (int sign in new[] { -1, 1 })
            {
                BackWall(new Vector3(sign * 54.6f, 0, 0), -sign * Vector3.right, 138.4f, 14);
                BackWall(new Vector3(0, 0, sign * 69.2f), -sign * Vector3.forward, 109.2f, 12);
            }
            shell.Save();

            var sections = bowl.GetComponentsInChildren<VenueSeatingSection>(true);
            foreach (int tier in new[] { 0, 1, 2 })
            {
                var tierParts = new Parts(this, Child(root, $"Tier {tier + 1} fascia and aisle infill"));
                var local = sections.Where(section => section.tier == tier).ToArray();
                foreach (var section in local) CloseStairUnderside(tierParts, section, fascia);
                AddInfillTreads(tierParts, local, treads);
                tierParts.Save();
            }

            void BackWall(Vector3 origin, Vector3 inward, float length, int bays)
            {
                var rotation = Quaternion.LookRotation(inward);
                var across = rotation * Vector3.right;
                const float bottom = 14.55f, top = 31.25f, lowerCourse = 21.15f;
                shell.Box(reveals, origin + Vector3.up * ((bottom + top) * .5f), new Vector3(length, top - bottom, .22f), rotation);
                float bay = length / bays;
                for (int i = 0; i < bays; i++)
                {
                    var p = origin + across * ((i + .5f) * bay - length * .5f) + inward * .13f;
                    shell.Box(fascia, p + Vector3.up * ((bottom + lowerCourse) * .5f), new Vector3(bay - .055f, lowerCourse - bottom - .04f, .10f), rotation);
                    shell.Box(lining, p + Vector3.up * ((lowerCourse + top) * .5f), new Vector3(bay - .055f, top - lowerCourse - .045f, .10f), rotation);
                }
                shell.Box(fascia, origin + Vector3.up * top + inward * .22f, new Vector3(length, .28f, .48f), rotation);
            }
        }

        static float AisleEdge(VenueSeatingSection section) => (section.seatsPerRow - 1) * section.seatSpacing * .5f + 1.23f;

        static void CloseStairUnderside(Parts parts, VenueSeatingSection section, Material material)
        {
            var t = section.transform;
            var mesh = parts.Part(material);
            float width = AisleEdge(section);
            float rise = (section.rows - 1) * section.rowRise;
            float run = (section.rows - 1) * section.rowRun;
            float bottom = section.tier == 0 ? .71f - t.position.y : section.tier == 1 ? -2.24f : -2.41f;
            const float front = .45f;
            float back = -run - .52f;
            Vector3 Point(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z));
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (width - .018f);
                // Follow the stepped landings, leaving nosings and rails above the fascia.
                for (int step = 0; step < section.rows * 2; step++)
                {
                    float z = front - step * section.rowRun * .5f;
                    float edge = Mathf.Max(back, z - section.rowRun * .5f);
                    float y = (step - 1) * section.rowRise * .5f - .12f;
                    mesh.Face(Point(x, bottom, z), Point(x, bottom, edge),
                        Point(x, y, edge), Point(x, y, z), side * t.right);
                }
            }
            mesh.Face(Point(-width, bottom, front), Point(width, bottom, front),
                Point(width, -.33f, front), Point(-width, -.33f, front), t.forward);
            mesh.Face(Point(width, bottom, back), Point(-width, bottom, back),
                Point(-width, rise - .24f, back), Point(width, rise - .24f, back), -t.forward);
        }

        static void AddInfillTreads(Parts parts, VenueSeatingSection[] sections, Material material)
        {
            foreach (var first in sections)
            foreach (var next in sections)
            {
                var t = first.transform;
                if (Vector3.Dot(t.forward, next.transform.forward) < .999f) continue;
                var offset = t.InverseTransformPoint(next.transform.position);
                float gap = offset.x - AisleEdge(first) - AisleEdge(next);
                // Only bridge adjacent, parallel stair flights. Portals and cross aisles remain open.
                if (gap <= .05f || gap > 1.20f || Mathf.Abs(offset.z) > .04f) continue;
                float x = AisleEdge(first) + gap * .5f;
                float stepRun = first.rowRun * .5f, stepRise = first.rowRise * .5f;
                for (int step = 0; step < first.rows * 2; step++)
                {
                    var center = t.TransformPoint(new Vector3(x, (step - 1) * stepRise - .13f, .43f - step * stepRun));
                    parts.Box(material, center, new Vector3(gap + .027f, stepRise, stepRun), t.rotation);
                }
            }
        }

        void FinishOverflowDeck(Transform deck, Transform thresholds)
        {
            TrimMesh(deck, "Midnight Marine Enamel", "Pool coping without raised drain slots", p => p.y > .72f);
            Hide(RendererFor(deck, "Brushed Marine Alloy").transform);
            Hide(RendererFor(deck, "Ice Blue Inlay").transform);
            Hide(RendererFor(deck, "Competition Polymer").transform);
            Hide(RendererFor(thresholds, "Slate powdercoat").transform);
            Hide(RendererFor(thresholds, "Brushed stainless steel").transform);
            Hide(RendererFor(Required("Corner Team Entry Landings"), "Ice Blue Inlay").transform);

            var finish = Child(root, "Recessed perimeter overflow");
            var rails = Lit("Ivory overflow frame", "LED Black", new Color(.72f, .80f, .82f), .26f);
            var shadow = Lit("Overflow channel rebate", "LED Black", new Color(.12f, .17f, .21f), .17f);
            var coping = Lit("Textured blue ceramic coping", "Competition Polymer", new Color(.29f, .46f, .59f), .24f);
            var insert = Lit("Moulded overflow panels", "LED Black", new Color(.86f, .93f, .94f), .25f,
                Save(OverflowPattern()), Vector2.one);
            var profile = new Parts(this, finish);
            var panels = new ChampionshipArenaMesh();
            const float halfX = 13.10f, halfZ = 25.60f, width = .218f, edge = .021f;
            foreach (int sign in new[] { -1, 1 })
            {
                var side = new Vector3(sign * halfX, 0, 0);
                var end = new Vector3(0, 0, sign * halfZ);
                Run(side, Quaternion.identity, halfZ * 2 - width);
                Run(end, Quaternion.Euler(0, 90, 0), halfX * 2 - width);
                foreach (int corner in new[] { -1, 1 })
                    profile.Box(rails, new Vector3(side.x, .704f, corner * halfZ), new Vector3(width, .016f, width));
                profile.Floor(coping, new Vector3(sign * 12.84f, .7025f, 0), .297f, 49.987f);
                profile.Floor(coping, new Vector3(0, .7025f, sign * 25.24f), 25.97f, .493f);
            }
            profile.Save();
            Draw(finish, "Moulded overflow panel surfaces", panels, insert);

            void Run(Vector3 center, Quaternion rotation, float length)
            {
                Vector3 Point(float x, float y, float z) => center + rotation * new Vector3(x, y, z);
                profile.Box(shadow, Point(0, .693f, 0), new Vector3(width - .013f, .026f, length), rotation);
                foreach (int side in new[] { -1, 1 })
                    profile.Box(rails, Point(side * (width - edge) * .5f, .702f, 0), new Vector3(edge, .020f, length), rotation);

                // A single mipmapped insert avoids raised bars and preserves a stable view at distance.
                float half = width * .5f - edge - .004f;
                float run = length * .5f;
                float repeats = Mathf.Round(length / .72f);
                panels.Face(Point(-half, .7065f, -run), Point(half, .7065f, -run),
                    Point(half, .7065f, run), Point(-half, .7065f, run), Vector3.up,
                    Vector2.zero, Vector2.right, new Vector2(1, repeats), new Vector2(0, repeats));
            }
        }

        static Texture2D OverflowPattern()
        {
            const int width = 64, length = 256;
            var texture = new Texture2D(width, length, TextureFormat.RGBA32, true)
            {
                name = "Overflow insert staggered slots", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            var pixels = new Color32[width * length];
            for (int y = 0; y < length; y++)
            for (int x = 0; x < width; x++)
            {
                float across = (x + .5f) / width, along = (y + .5f) / length;
                int lane = Mathf.Min(2, (int)(across * 3));
                float u = Mathf.Abs(across * 3 - lane - .5f);
                float v = Mathf.Abs(Mathf.Repeat(along * 10 + lane * .5f, 1) - .5f);
                var roundedSlot = new Vector2(Mathf.Max(u - .13f, 0), Mathf.Max(v - .065f, 0));
                float distance = roundedSlot.magnitude;
                float light = distance < .09f ? .37f : distance < .125f ? .68f : .96f;
                if (y < 3 || y >= length - 3) light *= .73f;
                pixels[y * width + x] = new Color(light, light, light, 1);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        void InstallPoolsideClocks(CompetitionVenueOperations venue, Transform oldTimers)
        {
            Hide(oldTimers);
            venue.clockFaces = venue.clockFaces.Where(face => face != null && !face.transform.IsChildOf(oldTimers)).ToArray();
            var group = Child(root, "Access side shot clocks");
            var cabinet = Lit("Shot clock midnight enclosure", "LED Black", new Color(.075f, .105f, .14f), .28f);
            var surround = Lit("Shot clock anodized bezel", "LED Black", new Color(.31f, .39f, .44f), .31f);
            var fixedFace = new Material(Shader.Find("Water Polo/Competition Timing Segments")) { name = "Poolside fixed 30 shot clock" };
            fixedFace.SetFloat("_FixedShotThirty", 1);
            fixedFace = Save(fixedFace);
            var housings = new Parts(this, group);
            foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
            {
                // Put the pedestal just outside the gate opening on the shoulder of the board run.
                var point = new Vector3(side > 0 ? 14.52f : -14.70f, 2.07f, end * (side > 0 ? 16.21f : 4.05f));
                var forward = new Vector3(-side, 0, -end * .16f).normalized;
                var rotation = Quaternion.LookRotation(forward);
                housings.Bevel(cabinet, new Vector3(point.x, .746f, point.z), new Vector3(.45f, .076f, .35f), .025f, rotation);
                housings.Box(surround, new Vector3(point.x, 1.24f, point.z), new Vector3(.10f, .96f, .12f), rotation);
                housings.Bevel(cabinet, point, new Vector3(1.02f, .65f, .22f), .048f, rotation);
                housings.Bevel(surround, point + forward * .108f, new Vector3(.96f, .59f, .04f), .017f, rotation);
                var face = point + forward * .132f;
                var mesh = new ChampionshipArenaMesh();
                Panel(mesh, face, forward, .895f, .518f, new Vector2(1, 0));
                Draw(group, $"Shot clock face {side} {end}", mesh, fixedFace);
                Label(group, "SHOT CLOCK", face + forward * .005f + Vector3.up * .228f, forward, .62f, .32f, Color.white);
            }
            housings.Save();
        }

        static MeshRenderer RendererFor(Transform group, string materialLabel) => group.Cast<Transform>()
            .Single(child => child.name.EndsWith(materialLabel, StringComparison.Ordinal)).GetComponent<MeshRenderer>();

        void TrimMesh(Transform group, string materialLabel, string label, Func<Vector3, bool> remove)
        {
            var filter = RendererFor(group, materialLabel).GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = label;
            var vertices = mesh.vertices;
            var source = mesh.triangles;
            var kept = new List<int>(source.Length);
            for (int i = 0; i < source.Length; i += 3)
            {
                int a = source[i], b = source[i + 1], c = source[i + 2];
                var center = filter.transform.TransformPoint((vertices[a] + vertices[b] + vertices[c]) / 3f);
                if (remove(center)) continue;
                kept.Add(a);
                kept.Add(b);
                kept.Add(c);
            }
            if (kept.Count == source.Length)
            {
                Object.DestroyImmediate(mesh);
                return;
            }
            if (kept.Count == 0)
                throw new InvalidOperationException("Unexpected geometry in " + filter.name);
            mesh.SetTriangles(kept, 0);
            var bounds = new Bounds(vertices[kept[0]], Vector3.zero);
            foreach (int index in kept) bounds.Encapsulate(vertices[index]);
            mesh.bounds = bounds;
            filter.sharedMesh = Save(mesh);
        }
    }
}
