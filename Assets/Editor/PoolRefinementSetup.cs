using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ToduStudios.WaterPolo;
using Object = UnityEngine.Object;

public static class PoolRefinementSetup
{
    const string Folder = "Assets/Arena/CompetitionVenue";
    const string Arena = "Assets/Scenes/OlympicMatchArena.unity";
    const string Practice = "Assets/Scenes/PracticePool.unity";
    const string Root = "Professional Segmented Field Floats";

    [MenuItem("Tools/Water Polo/Arena/Apply Clear Water Equipment to Both Pools")]
    public static void ApplyBoth()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Use saved Edit Mode.");
        string previous = EditorSceneManager.GetActiveScene().path;
        foreach (string path in new[] { Arena, Practice })
        {
            EditorSceneManager.OpenScene(path);
            Apply(path == Arena);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(previous);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Boot.unity");
    }

    static void Apply(bool arena)
    {
        var pool = Object.FindAnyObjectByType<PoolBounds>();
        var fx = Object.FindAnyObjectByType<WaterInteractionEffects>();
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var goals = Object.FindObjectsByType<GoalMouth>();
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
        var bobbing = new List<Transform>();
        var net = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/Professional competition net.asset");
        var cord = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Professional blue net cord.mat");
        foreach (var mouth in goals)
        {
            var visual = mouth.transform.Find("Competition Goal Visual");
            var panel = visual.Find("Enclosing Woven Net");
            bool firstNet = panel.GetComponent<MeshFilter>().sharedMesh != net;
            panel.GetComponent<MeshFilter>().sharedMesh = net;
            panel.GetComponent<MeshRenderer>().sharedMaterial = cord;
            visual.Find("Float Supports and Stays").GetComponent<Renderer>().enabled = false;
            if (firstNet)
            {
                var reaction = new SerializedObject(mouth.GetComponent<GoalNetReaction>());
                reaction.FindProperty("maximumDeformation").floatValue = .26f;
                reaction.ApplyModifiedPropertiesWithoutUndo();
            }
            bobbing.Add(visual);
            var engineering = renderers.Where(r => r.name.StartsWith(mouth.name + " Professional Goal Engineering") &&
                (r.name.EndsWith("Competition Polymer") || r.name.EndsWith("Cobalt Architectural Enamel")));
            foreach (var r in engineering) bobbing.Add(r.transform);
        }
        foreach (var r in renderers)
        {
            if (r.name == "B Water Basin 50m Installation Poolceramic")
                r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Professional pool ceramic.mat");
            if (r.name == "Inlaid Swimming Lane T Markings Underwater Anthracite Ceramic")
                r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Professional inlaid navy markings.mat");
            if (r.name == "Inlaid Swimming Lane T Markings Ice Blue Inlay") r.enabled = false;
        }

        var root = pool.transform.Find(Root);
        if (root == null)
        {
            root = new GameObject(Root).transform;
            root.SetParent(pool.transform,false);
            // Keep the authored metal end stays and the wall references in the
            // arena. Replace only their old continuous coloured float bodies.
            if (arena)
            {
                foreach (var r in renderers.Where(r => r.enabled &&
                    r.name.StartsWith("Continuous Competition Ropes and Reentry Rectangles Competition ")))
                    RetainWallReferences(r, pool.Width*.5f);
            }
            else
            {
                var anchor = new GameObject("Competition Rope End Anchors",typeof(MeshFilter),typeof(MeshRenderer));
                anchor.transform.SetParent(root,false);
                anchor.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                    "Assets/Arena/ChampionshipRebuild/Meshes/Continuous Competition Ropes and Reentry Rectangles Brushed Marine Alloy.asset");
                anchor.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Arena/ChampionshipRebuild/Materials/Brushed Marine Alloy.mat");
            }

            string[] colors = { "Red", "Yellow", "Green", "White" };
            var meshes = BuildRopes(pool.Width*.5f,pool.Length*.5f);
            for (int i = 0; i < colors.Length; i++)
            {
                string label = "Professional " + colors[i] + " segmented floats";
                var filter = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer)).GetComponent<MeshFilter>();
                filter.transform.SetParent(root,false);
                filter.sharedMesh = SaveMesh(meshes[i],label);
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = Plastic(colors[i]);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        if (arena)
            foreach (var r in renderers.Where(r => r.enabled &&
                r.name.StartsWith("Continuous Competition Ropes and Reentry Rectangles Competition ") &&
                r.GetComponent<MeshFilter>().sharedMesh.name.EndsWith("retained wall references")))
                RetainWallReferences(r, pool.Width*.5f);
        var movement = root.GetComponent<FloatingPoolEquipment>() ?? root.gameObject.AddComponent<FloatingPoolEquipment>();
        movement.water = fx;
        movement.match = match;
        movement.pool = pool;
        movement.ropes = root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.EndsWith("segmented floats")).OrderBy(f=>f.name).ToArray();
        movement.goalVisuals = bobbing.OrderBy(t=>t.parent.name).ThenBy(t=>t.name).ToArray();
        EditorUtility.SetDirty(movement);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static void RetainWallReferences(MeshRenderer renderer,float halfWidth)
    {
        var filter = renderer.GetComponent<MeshFilter>();
        var original = filter.sharedMesh;
        var vertices = original.vertices;
        var indices = original.triangles;
        var kept = new List<int>();
        for (int i = 0; i < indices.Length; i+=3)
        {
            bool FloatVertex(int j) => Mathf.Abs(filter.transform.TransformPoint(vertices[indices[j]]).x) < halfWidth+.15f;
            if (FloatVertex(i) && FloatVertex(i+1) && FloatVertex(i+2)) continue;
            kept.Add(indices[i]); kept.Add(indices[i+1]); kept.Add(indices[i+2]);
        }
        if (kept.Count == 0) { renderer.enabled = false; return; }
        // Compact the retained marker geometry. The old coloured floats
        // were a large shared batch, so unused vertices must not remain
        // resident in the new marker-only asset.
        var used = kept.Distinct().OrderBy(i=>i).ToArray();
        if (used.Length == original.vertexCount && original.name.EndsWith("retained wall references")) return;
        var map = new int[vertices.Length];
        for (int i=0;i<used.Length;i++) map[used[i]]=i;
        var normals=original.normals;
        var tangents=original.tangents;
        var uv=original.uv;
        var copy = new Mesh();
        copy.vertices=used.Select(i=>vertices[i]).ToArray();
        if(normals.Length==vertices.Length) copy.normals=used.Select(i=>normals[i]).ToArray();
        if(tangents.Length==vertices.Length) copy.tangents=used.Select(i=>tangents[i]).ToArray();
        if(uv.Length==vertices.Length) copy.uv=used.Select(i=>uv[i]).ToArray();
        copy.SetTriangles(kept.Select(i=>map[i]).ToArray(),0);
        copy.RecalculateBounds();
        filter.sharedMesh = SaveMesh(copy,renderer.sharedMaterial.name+" retained wall references");
    }

    static Material Plastic(string color)
    {
        string path = Folder + "/Professional " + color + " float polymer.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var original = AssetDatabase.LoadAssetAtPath<Material>("Assets/Arena/AuthenticField/Materials/Competition " + color + ".mat");
        material = new Material(original);
        material.SetFloat("_Metallic",0f);
        material.SetFloat("_Smoothness",.31f);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path = Folder+"/"+name+".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        mesh.name = name;
        if (existing == null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
        EditorUtility.CopySerialized(mesh,existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    // Same field boundaries as the accepted premium arena. A narrow
    // polymer core connects short flanged plastic float modules.
    static Mesh[] BuildRopes(float width,float half)
    {
        var batches = Enumerable.Range(0,4).Select(_=>new RopeMesh()).ToArray();
        void Rope(Vector3 a, Vector3 b,int color)
        {
            Vector3 direction = (b-a).normalized;
            float length = Vector3.Distance(a,b);
            int count = Mathf.CeilToInt(length/.108f);
            for (int i=0;i<count;i++)
            {
                float spacing=length/count;
                Vector3 start=a+direction*spacing*i;
                batches[color].Tube(start,start+direction*spacing,.014f,.014f);
                Vector3 centre=start+direction*spacing*.5f;
                float span=spacing*.83f;
                // Four radii form raised rims and a recessed centre.
                batches[color].Float(centre,direction,span);
            }
        }
        foreach(int side in new[]{-1,1})
        {
            foreach(int end in new[]{-1,1})
            {
                float z=end*half;
                Rope(new Vector3(side*width,.008f,z),new Vector3(side*width,.008f,z-end*2),0);
                Rope(new Vector3(side*width,.008f,z-end*2),new Vector3(side*width,.008f,z-end*6),1);
                Rope(new Vector3(side*width,.008f,z-end*6),new Vector3(side*width,.008f,end*.09f),2);
                Rope(new Vector3(side*width,.008f,z),new Vector3(side*width,.008f,z+end*.30f),0);
            }
            Rope(new Vector3(side*width,.008f,-.09f),new Vector3(side*width,.008f,.09f),3);
        }
        foreach(int end in new[]{-1,1})
        {
            float z=end*(half+.30f);
            foreach(int side in new[]{-1,1})
            {
                Rope(new Vector3(side*1.65f,.008f,z),new Vector3(side*3.6f,.008f,z),0);
                Rope(new Vector3(side*3.6f,.008f,z),new Vector3(side*8,.008f,z),3);
                Rope(new Vector3(side*8,.008f,z),new Vector3(side*width,.008f,z),side>0?0:3);
            }
            float rear=z+end*.80f;
            Rope(new Vector3(width-2,.008f,z),new Vector3(width-2,.008f,rear),0);
            Rope(new Vector3(width-2,.008f,rear),new Vector3(width,.008f,rear),0);
            Rope(new Vector3(width,.008f,z),new Vector3(width,.008f,rear),0);
        }
        return batches.Select(b=>b.Mesh()).ToArray();
    }

    sealed class RopeMesh
    {
        readonly List<Vector3> vertices=new();
        readonly List<int> triangles=new();
        const int Sides=8;

        public void Tube(Vector3 a,Vector3 b,float startRadius,float endRadius)
        {
            int first=vertices.Count;
            Vector3 axis=(b-a).normalized;
            Vector3 across=Vector3.Cross(axis,Vector3.up);
            for(int i=0;i<Sides;i++)
            {
                float angle=i*Mathf.PI*2/Sides;
                Vector3 radial=Vector3.up*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                vertices.Add(a+radial*startRadius);
                vertices.Add(b+radial*endRadius);
            }
            for(int i=0;i<Sides;i++)
            {
                int v=first+i*2, n=first+((i+1)%Sides)*2;
                triangles.Add(v);triangles.Add(n+1);triangles.Add(v+1);
                triangles.Add(v);triangles.Add(n);triangles.Add(n+1);
            }
        }
        public void Float(Vector3 centre,Vector3 axis,float length)
        {
            float[] radius={.039f,.068f,.043f,.068f,.039f};
            for(int ring=0;ring<4;ring++)
                Tube(centre+axis*(length*(ring*.25f-.5f)),
                    centre+axis*(length*((ring+1)*.25f-.5f)),radius[ring],radius[ring+1]);
        }
        public Mesh Mesh()
        {
            var result=new Mesh {indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            result.SetVertices(vertices);
            result.SetTriangles(triangles,0);
            result.RecalculateNormals();
            result.RecalculateBounds();
            return result;
        }
    }
}
