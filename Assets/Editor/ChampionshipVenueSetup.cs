using System;
using System.Collections.Generic;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static class ChampionshipVenueSetup
    {
        const string ScenePath = "Assets/Scenes/OlympicMatchArena.unity";
        const string Folder = "Assets/Arena/ChampionshipVenue/";
        const string AssetPath = Folder + "Venue Geometry.asset";
        const string RootName = "Championship Venue Finish";
        const string Rebuild = "Assets/Arena/ChampionshipRebuild/Materials/";
        const string Field = "Assets/Arena/AuthenticField/Materials/";

        [MenuItem("Tools/Water Polo/Arena/Apply Championship Venue Finish (33A.7B)")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode before applying the finish.");
            var root = scene.GetRootGameObjects().FirstOrDefault(o => o.name == RootName);
            if (root != null) return;

            var quality = Find<ArenaQualityController>().Single();
            var match = Find<PrototypeMatch>().Single();
            var ball = Find<BallController>().Single();
            var goals = Find<GoalMouth>().OrderBy(g => g.transform.position.z).ToArray();
            var sections = Find<VenueSeatingSection>().OrderBy(s => s.tier)
                .ThenBy(s => s.transform.position.x).ThenBy(s => s.transform.position.z).ToArray();
            var shader = Shader.Find("Water Polo/Championship Spectators");
            if (shader == null || sections.Length != 90 || goals.Length != 2)
                throw new InvalidOperationException("Expected the production seating bowl, goals and spectator shader.");

            var finish = new GameObject(RootName).transform;
            var assets = new VenueAssets();
            try
            {
                var audience = Child(finish, "Sector-batched spectators");
                var spectatorMaterial = assets.Save(new Material(shader) { name = "Spectators" });
                var spectators = BuildSpectators(sections, audience, spectatorMaterial, assets, out var population, out var lowDetail);
                var crowd = audience.gameObject.AddComponent<ChampionshipCrowd>();
                var state = new SerializedObject(crowd);
                state.FindProperty("match").objectReferenceValue = match;
                state.FindProperty("ball").objectReferenceValue = ball;
                state.FindProperty("quality").objectReferenceValue = quality;
                state.FindProperty("audienceMaterial").objectReferenceValue = spectatorMaterial;
                Assign(state.FindProperty("goals"), goals);
                Assign(state.FindProperty("sectors"), spectators);
                Assign(state.FindProperty("lowDetail"), lowDetail);
                state.ApplyModifiedPropertiesWithoutUndo();

                BuildArchitecture(finish, sections, assets);
                BuildCompetitionFitout(finish, goals, assets);
                RetireCrowd(quality);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Unity did not save the production venue.");
                Debug.Log($"Championship venue saved with {string.Join("/", population)} spectators by tier in {spectators.Count} sectors.");
            }
            catch
            {
                // The scene is only saved after the complete finish has been authored.
                Object.DestroyImmediate(finish.gameObject);
                throw;
            }
        }

        static T[] Find<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static void Assign<T>(SerializedProperty property, IReadOnlyList<T> objects) where T : Object
        {
            property.arraySize = objects.Count;
            for (int i = 0; i < objects.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
        }

        static MeshRenderer Renderer(Transform parent, Mesh mesh, Material material)
        {
            var child = Child(parent, mesh.name);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        internal static void RefreshSpectatorGeometry()
        {
            var crowd = Object.FindAnyObjectByType<ChampionshipCrowd>();
            if (crowd == null || crowd.SectorCount != 23)
                throw new InvalidOperationException("Expected the saved 33A.7B audience.");
            var material = crowd.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var sections = Find<VenueSeatingSection>().OrderBy(s => s.tier)
                .ThenBy(s => s.transform.position.x).ThenBy(s => s.transform.position.z).ToArray();
            BuildSpectators(sections, crowd.transform, material, new VenueAssets(), out _, out _);
        }

        internal static void RebuildSpectatorsForArchitecture(VenueSeatingSection[] sections, string assetPath)
        {
            var crowd = Object.FindAnyObjectByType<ChampionshipCrowd>();
            if (crowd == null) throw new InvalidOperationException("The production crowd is required.");
            var state = new SerializedObject(crowd);
            var material = (Material)state.FindProperty("audienceMaterial").objectReferenceValue;
            var previousSectors = crowd.transform.Cast<Transform>().ToArray();
            var root = Child(crowd.transform, "33B2 spectator sectors");
            var renderers = BuildSpectators(sections, root, material, new VenueAssets(assetPath), out var population, out var lowDetail);
            Assign(state.FindProperty("sectors"), renderers);
            Assign(state.FindProperty("lowDetail"), lowDetail);
            state.ApplyModifiedPropertiesWithoutUndo();
            foreach (var previous in previousSectors) Object.DestroyImmediate(previous.gameObject);
            Debug.Log($"33B.2 audience: {string.Join("/", population)} spectators in {renderers.Count} animated sectors.");
        }
        static List<MeshRenderer> BuildSpectators(VenueSeatingSection[] sections, Transform root,
            Material material, VenueAssets assets, out int[] population, out Mesh[] lowDetail)
        {
            var random = new System.Random(33702);
            var sectors = new SortedDictionary<int, ChampionshipSpectatorMesh>();
            var proxies = new Dictionary<int, ChampionshipSpectatorMesh>();
            population = new int[3];
            foreach (var section in sections)
            {
                var offset = section.transform.position;
                float angle = Mathf.Atan2(offset.z, offset.x);
                int sector = Mathf.FloorToInt(Mathf.Repeat(angle + Mathf.PI + Mathf.PI / 8, Mathf.PI * 2) / (Mathf.PI / 4));
                int key = section.tier * 8 + sector;
                if (!sectors.TryGetValue(key, out var mesh))
                    sectors.Add(key, mesh = new ChampionshipSpectatorMesh());

                ChampionshipSpectatorMesh proxy = null;
                if (section.tier == 0 && !proxies.TryGetValue(key, out proxy))
                    proxies.Add(key, proxy = new ChampionshipSpectatorMesh());
                int team = offset.z >= 0 ? 1 : 0;
                double density = section.tier == 0 ? .875 : section.tier == 1 ? .80 : .74;
                density += (random.NextDouble() - .5) * .13;
                for (int row = 0; row < section.rows; row++)
                {
                    bool detailed = section.tier == 0 && row < 5;
                    for (int seat = 0; seat < section.SeatsInRow(row); seat++)
                    {
                        if (random.NextDouble() > density) continue;
                        mesh.Add(section.SeatFloor(row, seat), section.transform.rotation, section.tier, detailed, team, random, proxy);
                        population[section.tier]++;
                    }
                }
            }

            lowDetail = new Mesh[sectors.Count];
            var renderers = new List<MeshRenderer>(sectors.Count);
            foreach (var (key, geometry) in sectors)
            {
                string name = $"Spectators tier {key / 8 + 1} sector {key % 8 + 1}";
                var mesh = assets.Save(geometry.Build(name));
                var previous = root.Find(name);
                if (proxies.TryGetValue(key, out var proxy))
                    lowDetail[renderers.Count] = assets.Save(proxy.Build(name + " low"));
                renderers.Add(previous != null ? previous.GetComponent<MeshRenderer>() : Renderer(root, mesh, material));
            }
            return renderers;
        }

        static void RetireCrowd(ArenaQualityController quality)
        {
            foreach (var group in new[] { quality.mediumAudience, quality.highAudience })
                if (group != null)
                    foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>(true))
                        renderer.enabled = false;

            foreach (var group in Find<Transform>().Where(t => t.name == "Lower Bowl Crowd Core" ||
                         t.name == "Middle and Upper Audience" || t.name == "High Audience Density"))
                foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
        }

        static Material MaterialAt(string folder, string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(folder + name + ".mat");

        static Material Finish(VenueAssets assets, Material source, string name, Color color, float smoothness, float emission = 0)
        {
            var material = new Material(source) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emission > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            return assets.Save(material);
        }

        static void BuildArchitecture(Transform root, VenueSeatingSection[] sections, VenueAssets assets)
        {
            var alloy = MaterialAt(Rebuild, "Brushed Marine Alloy");
            var acoustic = MaterialAt(Rebuild, "Acoustic Midnight Panels");
            var stone = Finish(assets, MaterialAt(Rebuild, "Precast Bowl Ceramic"), "Pale aggregate", new Color(.51f, .58f, .63f), .24f, .075f);
            var decking = Finish(assets, MaterialAt(Rebuild, "Navy Event Rubber"), "Concourse slate", new Color(.22f, .32f, .40f), .27f, .04f);
            var warm = Finish(assets, MaterialAt(Rebuild, "Competition Polymer"), "Warm access lighting", new Color(.88f, .77f, .56f), .38f, .88f);
            var trim = Finish(assets, MaterialAt(Rebuild, "Cobalt Architectural Enamel"), "Satin teal fascia", new Color(.06f, .31f, .40f), .36f, .10f);

            var decor = new SurfaceBatches(Child(root, "Grandstand risers, aisle nosings and guards"), assets);
            var elevated = new SurfaceBatches(Child(root, "Gallery soffits and balcony guards"), assets);
            foreach (var section in sections)
            {
                var batch = section.tier == 0 ? decor : elevated;
                var t = section.transform;
                float half = (section.seatsPerRow - 1) * section.seatSpacing * .5f + .55f;
                float width = half * 2;
                float top = (section.rows - 1) * section.rowRise;
                float depth = (section.rows - 1) * section.rowRun;
                Box(stone, new Vector3(0, -.16f, .433f), new Vector3(width, .33f, .17f));
                Box(trim, new Vector3(0, -.169f, .54f), new Vector3(width - .09f, .15f, .031f));
                Box(acoustic, new Vector3(0, -.39f, .46f), new Vector3(width - .09f, .22f, .12f));

                for (int row = 0; row < section.rows; row++)
                {
                    float y = row * section.rowRise;
                    float z = -row * section.rowRun;
                    Box(stone, new Vector3(0, y - .056f, z + .345f), new Vector3(width - .075f, .095f, .046f));
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = side * (half + .35f);
                        for (int step = 0; step < 2; step++)
                        {
                            float stepY = y - step * section.rowRise * .5f;
                            float stepZ = z + step * section.rowRun * .5f;
                            Box(stone, new Vector3(x, stepY + .009f, stepZ), new Vector3(.58f, .024f, section.rowRun * .5f - .032f));
                            Box(warm, new Vector3(x, stepY + .022f, stepZ + .165f), new Vector3(.49f, .013f, .036f));
                        }
                    }
                }

                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (half + .75f);
                    Tube(alloy, new Vector3(x, .54f, .05f), new Vector3(x, top + .54f, -depth), .021f);
                    Box(stone, new Vector3(side * (half - .23f), .20f, .43f), new Vector3(.21f, .88f, .17f));
                    Box(warm, new Vector3(side * (half - .23f), .48f, .531f), new Vector3(.106f, .088f, .018f));
                    Box(acoustic, new Vector3(side * (half - .25f), top - .24f, -depth - .74f), new Vector3(.30f, .38f, .30f));
                    Box(warm, new Vector3(side * (half - .25f), top - .21f, -depth - .565f), new Vector3(.17f, .05f, .018f));
                }

                if (section.tier > 0)
                {
                    Box(stone, new Vector3(0, -.65f, .235f), new Vector3(width + .12f, .29f, .65f));
                    Box(warm, new Vector3(0, -.726f, .571f), new Vector3(width * .87f, .038f, .019f));
                    Box(trim, new Vector3(0, -.59f, .572f), new Vector3(width * .91f, .079f, .018f));
                    // A restrained, perforation-like cadence beneath the continuous ribbon.
                    for (int slot = 0; slot < section.seatsPerRow; slot++)
                        Box(acoustic, new Vector3((slot - (section.seatsPerRow - 1) * .5f) * section.seatSpacing,
                            -.53f, .511f), new Vector3(.34f, .078f, .026f));
                }
                else
                {
                    Box(decking, new Vector3(0, .705f - t.position.y, .99f), new Vector3(width + .95f, .014f, 1.00f));
                    Box(stone, new Vector3(0, .714f - t.position.y, 1.47f), new Vector3(width + .92f, .012f, .055f));
                    // Guarded front edge stops at the access stairs on both sides.
                    float guard = width * .31f;
                    Tube(alloy, new Vector3(-guard, .42f, .49f), new Vector3(guard, .42f, .49f), .021f);
                    Tube(alloy, new Vector3(-guard, .16f, .49f), new Vector3(guard, .16f, .49f), .016f);
                    for (int post = -2; post <= 2; post++)
                        Tube(alloy, new Vector3(guard * post * .5f, -.29f, .49f),
                            new Vector3(guard * post * .5f, .43f, .49f), .017f);
                }

                void Box(Material m, Vector3 center, Vector3 size) => batch.Part(m).Box(t.TransformPoint(center), size, t.rotation);
                void Tube(Material m, Vector3 a, Vector3 b, float radius) =>
                    batch.Part(m).Tube(t.TransformPoint(a), t.TransformPoint(b), radius, 6);
            }

            var routes = new SurfaceBatches(Child(root, "Flush competition deck circulation"), assets);
            foreach (int side in new[] { -1, 1 })
            {
                var x = side * 20.35f;
                routes.Part(decking).Box(new Vector3(x, .704f, 0), new Vector3(1.65f, .013f, 56.4f));
                for (int strip = -5; strip <= 5; strip++)
                    routes.Part(stone).Box(new Vector3(x, .713f, strip * 5.2f), new Vector3(1.61f, .004f, .026f));
                foreach (float edge in new[] { -.78f, .78f })
                    routes.Part(trim).Box(new Vector3(x + edge, .713f, 0), new Vector3(.043f, .007f, 56.4f));
            }

            decor.Save();
            elevated.Save();
            routes.Save();

            // Rebalance the existing seating wash. The competition key and light budget stay intact.
            foreach (var light in Find<Light>().Where(l => l.name == "Seating Cobalt Wash"))
            {
                light.color = new Color(.64f, .77f, .96f);
                light.intensity = 112;
                light.spotAngle = Mathf.Max(74, light.spotAngle);
                EditorUtility.SetDirty(light);
            }
        }

        static void BuildCompetitionFitout(Transform root, GoalMouth[] goals, VenueAssets assets)
        {
            var frame = MaterialAt(Field, "Competition White");
            var brushed = MaterialAt(Field, "Brushed Alloy");
            var lining = MaterialAt(Field, "Navy Non Slip");
            var cobalt = MaterialAt(Rebuild, "Cobalt Architectural Enamel");
            var cord = Finish(assets, MaterialAt(Field, "Woven Goal Cord"), "Woven ivory goal cord", new Color(.78f, .82f, .79f), .25f, .06f);
            var details = new SurfaceBatches(Child(root, "Goal frame fittings and anchor hardware"), assets);
            var sourceNet = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Arena/AuthenticField/Meshes/Enclosing Woven Net.asset");
            foreach (var goal in goals)
            {
                var net = goal.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "Enclosing Woven Net");
                var netMesh = Object.Instantiate(sourceNet);
                netMesh.name = "Contoured competition goal net";
                Vector3[] vertices = netMesh.vertices;
                var bounds = netMesh.bounds;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = vertices[i];
                    float z = Mathf.InverseLerp(bounds.min.z, bounds.max.z, p.z);
                    float y = Mathf.InverseLerp(bounds.min.y, bounds.max.y, p.y);
                    float across = Mathf.Max(0f, 1f - Mathf.Abs(p.x) / (goal.Width * .5f));
                    float midHeight = Mathf.Sin(y * Mathf.PI);
                    // Rear knot lines relax across the panel. The mouth verticals and crossbar stay attached.
                    p.y -= z * y * (.018f + .104f * across);
                    p.z += .050f * z * z * across * midHeight;
                    p.x += Mathf.Sign(p.x) * .042f * Mathf.Sin(z * Mathf.PI) * midHeight * (1 - across);
                    vertices[i] = p;
                }
                netMesh.vertices = vertices;
                netMesh.RecalculateBounds();
                netMesh.RecalculateNormals();
                netMesh.RecalculateTangents();
                net.sharedMesh = assets.Save(netMesh);
                net.GetComponent<Renderer>().sharedMaterial = cord;

                float w = goal.Width * .5f, d = goal.Depth, h = goal.Height;
                var t = goal.transform;
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (w + .17f);
                    Box(lining, new Vector3(x, .075f, d * .53f), new Vector3(.159f, .014f, .65f));
                    Box(frame, new Vector3(x, .056f, -.12f), new Vector3(.18f, .07f, .09f));
                    Box(cobalt, new Vector3(x, .096f, d * .53f), new Vector3(.133f, .020f, .26f));
                    for (int clamp = 0; clamp < 3; clamp++)
                        Box(brushed, new Vector3(x, .081f, .22f + .23f * clamp), new Vector3(.19f, .025f, .041f));
                    for (int tie = 0; tie < 6; tie++)
                    {
                        float y = .095f + tie * (h - .17f) / 5f;
                        var anchor = t.TransformPoint(new Vector3(side * (w + .028f), y, .02f));
                        var netEdge = t.TransformPoint(new Vector3(side * (w - .009f), y, .12f));
                        details.Part(cord).Tube(anchor, netEdge, .007f, 5);
                    }
                }

                void Box(Material m, Vector3 point, Vector3 size) =>
                    details.Part(m).Bevel(t.TransformPoint(point), size, .017f, t.rotation);
            }

            foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
            {
                // Protective mount and tension spool at the existing end-rope wall run.
                var anchor = new Vector3(side * 12.41f, .105f, end * 12.80f);
                details.Part(lining).Bevel(anchor, new Vector3(.19f, .18f, .29f), .035f);
                details.Part(brushed).Tube(anchor - Vector3.right * .24f * side,
                    anchor + Vector3.right * .075f * side, .045f, 9);
                details.Part(frame).Bevel(anchor + new Vector3(0, .087f, 0), new Vector3(.18f, .037f, .25f), .019f);
            }

            // Existing display faces remain the live equipment. Place service hardware outside the officials' path.
            foreach (int end in new[] { -1, 1 })
            {
                var station = new Vector3(-18.75f, .70f, end * 16.5f);
                details.Part(lining).Bevel(station + Vector3.up * .09f, new Vector3(.88f, .17f, .46f), .05f);
                details.Part(cobalt).Bevel(station + Vector3.up * .31f, new Vector3(.76f, .46f, .38f), .033f);
                details.Part(brushed).Box(station + Vector3.up * .55f, new Vector3(.76f, .042f, .42f));
                foreach (int x in new[] { -1, 1 })
                    details.Part(brushed).Box(station + new Vector3(x * .33f, .27f, .207f), new Vector3(.038f, .39f, .022f));
            }
            details.Save();
        }

        sealed class VenueAssets
        {
            readonly Dictionary<string, Object> objects = new Dictionary<string, Object>();

            readonly string path;

            public VenueAssets(string path = AssetPath)
            {
                this.path = path;
                var geometry = AssetDatabase.LoadAssetAtPath<ChampionshipVenueGeometry>(path);
                if (geometry == null)
                {
                    geometry = ScriptableObject.CreateInstance<ChampionshipVenueGeometry>();
                    geometry.name = "Venue Geometry";
                    if (AssetDatabase.LoadMainAssetAtPath(path) == null) AssetDatabase.CreateAsset(geometry, path);
                    else
                    {
                        AssetDatabase.AddObjectToAsset(geometry, path);
                        AssetDatabase.SetMainObject(geometry, AssetPath);
                        EditorUtility.SetDirty(geometry);
                    }
                }
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path).Where(a => a != null))
                    objects[asset.name] = asset;
            }

            public T Save<T>(T value) where T : Object
            {
                if (objects.TryGetValue(value.name, out var existing))
                {
                    EditorUtility.CopySerialized(value, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(value);
                    return (T)existing;
                }

                AssetDatabase.AddObjectToAsset(value, path);
                objects.Add(value.name, value);
                return value;
            }
        }

        sealed class SurfaceBatches
        {
            readonly Transform root;
            readonly VenueAssets assets;
            readonly Dictionary<Material, ChampionshipArenaMesh> parts = new Dictionary<Material, ChampionshipArenaMesh>();

            public SurfaceBatches(Transform root, VenueAssets assets)
            {
                this.root = root;
                this.assets = assets;
            }

            public ChampionshipArenaMesh Part(Material material)
            {
                if (!parts.TryGetValue(material, out var mesh)) parts.Add(material, mesh = new ChampionshipArenaMesh());
                return mesh;
            }

            public void Save()
            {
                foreach (var part in parts)
                    Renderer(root, assets.Save(part.Value.Mesh(root.name + " - " + part.Key.name)), part.Key);
            }
        }
    }
}

