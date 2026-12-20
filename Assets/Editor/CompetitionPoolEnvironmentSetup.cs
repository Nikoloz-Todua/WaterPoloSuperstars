using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.WaterVisuals;

public static class CompetitionPoolEnvironmentSetup
{
    const string Arena = "Assets/Scenes/OlympicMatchArena.unity";
    const string Folder = "Assets/Arena/CompetitionVenue";

    [MenuItem("Tools/Water Polo/Arena/Apply Professional Pool Environment")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Use saved Edit Mode.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != Arena || scene.isDirty) throw new System.InvalidOperationException("Open the saved OlympicMatchArena first.");
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
        Material deck = null, tile = null, ink = null, cord = null;
        foreach (var r in renderers)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial == null) continue;
            var m = r.sharedMaterial;
            if (r.name.Contains("Competition deck surface - Competition cobalt") ||
                r.name.Contains("Flush overflow and wet edge - Competition cobalt"))
            {
                deck ??= Finish(m,"Professional light blue deck",new Color(.28f,.57f,.83f),.13f,new Vector2(2.7f,2.7f));
                r.sharedMaterial=deck;
            }
            else if (r.name.Contains("Flush overflow and wet edge - Muted concourse") ||
                r.name.Contains("Flush competition deck circulation - Concourse slate"))
            {
                deck ??= Finish(m,"Professional light blue deck",new Color(.28f,.57f,.83f),.13f,new Vector2(2.7f,2.7f));
                // Match the immediate surround to the competition flooring, retaining outer architecture.
                if(r.name.Contains("Flush competition deck circulation")) r.sharedMaterial=deck;
            }
            else if (r.name == "B Water Basin 50m Installation Poolceramic")
            {
                tile ??= Finish(m,"Professional pool ceramic",new Color(.82f,.95f,1f),.30f,new Vector2(1.15f,1.15f));
                r.sharedMaterial=tile;
            }
            else if (r.name == "Inlaid Swimming Lane T Markings Underwater Anthracite Ceramic")
            {
                ink ??= Finish(m,"Professional inlaid navy markings",new Color(.016f,.043f,.083f),.25f,Vector2.one);
                r.sharedMaterial=ink;
            }
            else if(r.name == "Inlaid Swimming Lane T Markings Ice Blue Inlay") r.enabled=false;
        }

        foreach (var mouth in Object.FindObjectsByType<GoalMouth>())
        {
            var root=mouth.transform.Find("Competition Goal Visual");
            var net=root.Find("Enclosing Woven Net");
            var filter=net.GetComponent<MeshFilter>();
            bool firstSetup=filter.sharedMesh.name!="Professional competition net";
            var renderer=net.GetComponent<MeshRenderer>();
            cord ??= Finish(renderer.sharedMaterial,"Professional blue net cord",new Color(.045f,.16f,.32f),.34f,Vector2.one);
            renderer.sharedMaterial=cord;
            filter.sharedMesh=SaveMesh(BuildNet(mouth.Width,mouth.Height,mouth.Depth),"Professional competition net");
            root.Find("Float Supports and Stays").GetComponent<Renderer>().enabled=false;
            // Existing premium floats, rear frame and stays are the one support assembly.
            if(firstSetup)
            {
                var reaction=mouth.GetComponent<GoalNetReaction>();
                var so=new SerializedObject(reaction);
                so.FindProperty("maximumDeformation").floatValue=.26f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        var landings=GameObject.Find("Corner Team Entry Landings");
        if(landings!=null) landings.SetActive(false);
        foreach(var facility in Object.FindObjectsByType<VenueTeamFacility>())
        {
            int end=facility.defendedEnd;
            var route=facility.accessRoute;
            route[4].position=new Vector3(13.05f,.70f,end*14.20f);
            route[5].SetPositionAndRotation(new Vector3(12.50f,.70f,end*14.20f),Quaternion.LookRotation(Vector3.right));
            route[6].position=new Vector3(12.15f,.25f,end*14.20f);
            route[7].position=new Vector3(11.88f,0,end*14.20f);
            facility.poolExitLip=route[5];
            foreach(var r in facility.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.name != facility.name+" Navy Event Rubber") continue;
                var mesh=r.GetComponent<MeshFilter>();
                if(mesh.sharedMesh.name.Contains("Clear pool access")) continue;
                var copy=Object.Instantiate(mesh.sharedMesh);
                var v=copy.vertices;
                var tris=copy.triangles;
                var kept=new List<int>();
                bool InPool(int i) {
                    Vector3 p=mesh.transform.TransformPoint(v[i]);
                    return p.x<12.49f && Mathf.Abs(p.z)>13.3f && Mathf.Abs(p.z)<14.8f;
                }
                for(int i=0;i<tris.Length;i+=3)
                {
                    if(InPool(tris[i]) && InPool(tris[i+1]) && InPool(tris[i+2])) continue;
                    kept.Add(tris[i]); kept.Add(tris[i+1]); kept.Add(tris[i+2]);
                }
                copy.SetTriangles(kept,0);
                mesh.sharedMesh=SaveMesh(copy,facility.name+" Clear pool access");
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static Material Finish(Material source,string name,Color color,float smooth,Vector2 scale)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m!=null) return m;
        m=new Material(source);
        AssetDatabase.CreateAsset(m,path);
        m.name=name;
        m.color=color;
        m.SetFloat("_Smoothness",smooth);
        m.mainTextureScale=scale;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Folder+"/"+name+".asset";
        mesh.name=name;
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
        EditorUtility.CopySerialized(mesh,saved);
        Object.DestroyImmediate(mesh);
        return saved;
    }

    static Mesh BuildNet(float width,float height,float depth)
    {
        var vertices=new List<Vector3>();
        var indices=new List<int>();
        float half=width*.5f, front=.08f, bottom=-.10f;
        int columns=Mathf.RoundToInt(width/.10f), rows=Mathf.RoundToInt((height-bottom)/.10f), levels=Mathf.RoundToInt((depth-front)/.10f);
        Vector3 Node(float x,float y,float z)
        {
            float along=Mathf.InverseLerp(front,depth,z);
            float up=Mathf.InverseLerp(bottom,height,y);
            float across=Mathf.Sin(Mathf.InverseLerp(-half,half,x)*Mathf.PI);
            // Modest tensioned sag, shared at all panel boundaries.
            return new Vector3(x+Mathf.Sign(x)*Mathf.Abs(x/half)*.15f*along,
                y-.08f*along*up-.025f*across*Mathf.Sin(along*Mathf.PI)*up,
                z+.04f*along*along*across*Mathf.Sin(up*Mathf.PI));
        }
        void Tube(Vector3 a,Vector3 b)
        {
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*.0038f;
            Vector3 v=Vector3.Cross(axis,u);
            int first=vertices.Count;
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3f;
                Vector3 offset=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                vertices.Add(a+offset); vertices.Add(b+offset);
            }
            for(int i=0;i<6;i++)
            {
                int j=(i+1)%6, x=first+i*2,y=first+j*2;
                indices.Add(x);indices.Add(y);indices.Add(x+1);
                indices.Add(y);indices.Add(y+1);indices.Add(x+1);
            }
        }
        float X(int i)=>Mathf.Lerp(-half,half,i/(float)columns);
        float Y(int i)=>Mathf.Lerp(bottom,height,i/(float)rows);
        float Z(int i)=>Mathf.Lerp(front,depth,i/(float)levels);
        // Back panel, including its perimeter.
        for(int x=0;x<=columns;x++) for(int y=0;y<rows;y++) Tube(Node(X(x),Y(y),depth),Node(X(x),Y(y+1),depth));
        for(int y=0;y<=rows;y++) for(int x=0;x<columns;x++) Tube(Node(X(x),Y(y),depth),Node(X(x+1),Y(y),depth));
        // Side panels share the rear edge with the back panel.
        foreach(float x in new[]{-half,half})
        {
            for(int z=0;z<levels;z++) for(int y=0;y<rows;y++) Tube(Node(x,Y(y),Z(z)),Node(x,Y(y+1),Z(z)));
            for(int y=0;y<=rows;y++) for(int z=0;z<levels;z++) Tube(Node(x,Y(y),Z(z)),Node(x,Y(y),Z(z+1)));
        }
        // Roof shares the side and rear edges. Mouth is completely open.
        for(int x=1;x<columns;x++) for(int z=0;z<levels;z++) Tube(Node(X(x),height,Z(z)),Node(X(x),height,Z(z+1)));
        for(int z=0;z<levels;z++) for(int x=0;x<columns;x++) Tube(Node(X(x),height,Z(z)),Node(X(x+1),height,Z(z)));
        var mesh=new Mesh {name="Professional competition net"};
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }
}

