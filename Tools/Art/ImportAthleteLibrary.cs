using System;
using System.IO;
using System.Linq;
using System.Text;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Run through Unity Pipeline in saved Edit Mode. Does not rebuild the shared pilot.
public static class ImportAthleteLibrary
{
    const string Art = "Assets/AthleteLibrary/";
    const string Pilot = AthleteStudioSetup.Folder + "/";
    const string Destination = "Assets/Resources/AthleteLibrary/";
    public static string BatchA() => Run("005", "007");
    public static string BatchB() => Run("003", "004", "006", "008");
    public static string BatchC() => Run("U001", "U002", "U003", "U004");
    public static string All() => Run(Directory.GetDirectories(Art, "WPS_*").Select(Path.GetFileName).ToArray());

    public static string Index()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        const string path = "Assets/Resources/AthleteLibraryIndex.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<AthleteLibrary>(path);
        if (!catalog)
        {
            catalog = ScriptableObject.CreateInstance<AthleteLibrary>();
            AssetDatabase.CreateAsset(catalog,path);
        }
        catalog.fallback = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.PrefabPath);
        int maxShapes = catalog.fallback.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Max(r=>r.sharedMesh.blendShapeCount);
        var existing = (catalog.entries ?? Array.Empty<AthleteLibrary.Entry>()).ToDictionary(e=>e.id);
        var entries = new System.Collections.Generic.List<AthleteLibrary.Entry> {
            new AthleteLibrary.Entry {id=AthleteLibrary.Baseline, height=1.9f, ready=true}
        };
        foreach (string file in Directory.GetFiles(Destination,"WPS_*.prefab").OrderBy(p=>p,StringComparer.Ordinal))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            // Retain an explicit replacement address and never promote a newly discovered source.
            existing.TryGetValue(id, out var previous);
            var address = string.IsNullOrEmpty(previous.resource) ? "AthleteLibrary/"+id : previous.resource;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/"+address+".prefab");
            if (!prefab) throw new InvalidDataException("Missing appearance " + address);
            var avatar = prefab.GetComponent<Animator>().avatar;
            if (!avatar || !avatar.isHuman || !avatar.isValid) throw new InvalidDataException(id);
            var body = prefab.GetComponentsInChildren<SkinnedMeshRenderer>().Single(m=>m.name=="AthleteBody");
            float height = body.sharedMesh.bounds.size.z;
            if (height < 1.6f || height > 2.2f) throw new InvalidDataException(id+" height "+body.sharedMesh.bounds.size);
            maxShapes = Math.Max(maxShapes, body.sharedMesh.blendShapeCount);
            entries.Add(new AthleteLibrary.Entry {id=id, height=height, resource=address, ready=previous.ready});
        }
        catalog.entries = entries.ToArray();
        catalog.maxBodyShapes = maxShapes;
        if (catalog.showcase == null || catalog.showcase.Length==0)
        {
            var bindings = new System.Collections.Generic.List<AthleteLibrary.Binding>();
            void Link(string key, string code)
            {
                string prefix = code.StartsWith("U") ? "WPS_Unique_Athlete_" : "WPS_Athlete_";
                bindings.Add(new AthleteLibrary.Binding { key=key, appearance=prefix+code.TrimStart('U') });
            }
            var blue = new[] {"005","007","002","003","004","006","008","U002","U003","U004","U001","005"};
            for (int i=0;i<blue.Length;i++)
            {
                Link($"wp_{i+1:000}",blue[i]);
                Link($"White/catalog/wp_{i+1:000}",blue[(i+5)%blue.Length]);
            }
            Link("prototype-white-goalkeeper","U001");
            var white = new[] {"U002","U003","U004","005","007","003"};
            for (int i=0;i<white.Length;i++) Link("prototype-white-"+(i+1),white[i]);
            foreach (var team in new[]{"Blue","White"})
                for (int i=1;i<=8;i++)
                    foreach (var role in new[]{"field","gk"})
                        Link($"{team}/guest/{role}/{i}",blue[(i+(team=="Blue"?5:2))%blue.Length]);
            catalog.showcase = bindings.ToArray();
        }
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        return string.Join(", ",entries.Select(e=>e.id+" "+e.height.ToString("F3")));
    }

    static string Run(params string[] ids)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        Directory.CreateDirectory(Destination);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var log = new StringBuilder();
        foreach (string key in ids)
        {
            string id = key.StartsWith("WPS_") ? key : key.StartsWith("U") ? "WPS_Unique_Athlete_" + key.Substring(1) : "WPS_Athlete_" + key;
            Build(id, log);
        }
        return log.ToString();
    }

    static Texture2D Map(string folder, string name)
    {
        string path = folder + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool skin = name == "Skin";
        importer.textureType = name == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = skin;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.isReadable = false;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = skin ? 2048 : name == "Gloss" ? 512 : 1024;
        foreach (var platform in new[] { "Android", "iPhone", "Standalone" })
        {
            var m = importer.GetPlatformTextureSettings(platform);
            m.overridden = true;
            m.maxTextureSize = importer.maxTextureSize;
            m.format = platform == "Standalone" ?
                (skin ? TextureImporterFormat.DXT1 : name == "Gloss" ? TextureImporterFormat.DXT5 : TextureImporterFormat.BC5) :
                (name == "Gloss" ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6);
            importer.SetPlatformTextureSettings(m);
        }
        if (AssetDatabase.WriteImportSettingsIfDirty(path))
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Build(string id, StringBuilder log)
    {
        var folder = Art + id + "/";
        string path = folder + "Body.fbx";
        var model = (ModelImporter)AssetImporter.GetAtPath(path);
        var description = ((ModelImporter)AssetImporter.GetAtPath(Pilot+"StudioAthleteArticulation.fbx")).humanDescription;
        description.skeleton = Array.Empty<SkeletonBone>();
        model.animationType = ModelImporterAnimationType.Human;
        model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        model.humanDescription = description;
        model.importAnimation = false;
        model.preserveHierarchy = true;
        model.importBlendShapes = true;
        model.importBlendShapeNormals = ModelImporterNormals.Calculate;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.isReadable = false;
        model.SaveAndReimport();
        var skin = AssetDatabase.LoadAssetAtPath<Material>(folder+"Skin.mat");
        if (!skin)
        {
            skin = new Material(AssetDatabase.LoadAssetAtPath<Material>(Pilot+"Studio Skin.mat"));
            AssetDatabase.CreateAsset(skin,folder+"Skin.mat");
        }
        skin.SetTexture("_BaseMap", Map(folder,"Skin"));
        skin.SetTexture("_BumpMap", Map(folder,"Normal"));
        skin.SetTexture("_MetallicGlossMap", Map(folder,"Gloss"));
        skin.SetTexture("_GarmentMask", Map(folder,"Garment"));
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssetIfDirty(skin);
        var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        try
        {
            actor.name = id;
            var animator = actor.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidDataException(id+" invalid Avatar");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.PrefabPath);
            animator.runtimeAnimatorController = template.GetComponent<Animator>().runtimeAnimatorController;
            var parts = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            var body = parts.Single(r => r.name=="AthleteBody");
            var cap = parts.Single(r => r.name=="WaterPoloCap");
            var number = parts.Single(r => r.name=="CapNumber");
            var nodes = actor.GetComponentsInChildren<Transform>().Skip(1).ToDictionary(t=>t.name);
            foreach (var bone in template.GetComponentsInChildren<Transform>().Skip(1))
            {
                if (!nodes.TryGetValue(bone.name,out var target) ||
                    (bone.parent!=template.transform && target.parent.name!=bone.parent.name))
                    throw new InvalidDataException("Hierarchy mismatch: "+bone.name);
            }
            foreach (var renderer in parts)
                if (renderer.bones.Any(b=>!b) || renderer.bones.Length!=renderer.sharedMesh.bindposes.Length)
                    throw new InvalidDataException("Broken skin "+renderer.name);
            body.sharedMaterial = skin;
            Material Number(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/ProductionAthletes/Materials/"+name+" Number.mat");
            cap.sharedMaterials = new[]{ AssetDatabase.LoadAssetAtPath<Material>(Pilot+"Studio Cap Fabric.mat"),
                                        AssetDatabase.LoadAssetAtPath<Material>(Pilot+"Studio Cap Trim.mat") };
            number.sharedMaterial = Number("Chalk");
            actor.AddComponent<AthleteStudioKit>().Configure(body,cap,number,Number("Ink"),true);
            var hands = actor.AddComponent<AthleteHandPresentation>();
            hands.Configure(body);
            hands.ConfigureBallGrip(File.ReadAllText(folder+"Grip.json"));
            actor.AddComponent<AthleteLegPresentation>().Configure(body);
            EditorUtility.CopySerialized(template.GetComponent<AthleteStrokePresentation>(),actor.AddComponent<AthleteStrokePresentation>());
            actor.AddComponent<AthletePoseCorrectives>().SetBody(body);
            if (!PrefabUtility.SaveAsPrefabAsset(actor,Destination+id+".prefab")) throw new IOException(id);
            log.AppendLine($"{id} {animator.avatar.humanDescription.human.Length} human mappings, {nodes.Count} nodes, {body.sharedMesh.vertexCount} vertices, {body.sharedMesh.blendShapeCount} shapes, {body.bones.Length} weighted bones");
        }
        finally { Object.DestroyImmediate(actor); }
    }
}
