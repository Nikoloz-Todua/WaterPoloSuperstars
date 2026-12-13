using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        const string CompactDisplay = "Integrated Aquatic Series entrance display";

        [MenuItem("Tools/Water Polo/Arena/Apply Competition Floor and Entrance Display (33A.7B.2.1)")]
        public static void ApplyCompetitionContinuity()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var venue=Required(RootName).Find(BlueVenue);
            if(venue==null) throw new InvalidOperationException("Apply the Blue Competition Identity first.");
            if(venue.Find(CompactDisplay)!=null) return;
            new CompetitionVenueSetup().BuildContinuity(scene,venue);
        }

        void BuildContinuity(Scene scene,Transform venue)
        {
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(Assets))
                if(asset!=null) stored[asset.name]=asset;
            var original=Required("Championship Architectural Finish");
            var display=Object.FindAnyObjectByType<WaterVisuals.ArenaEventDisplay>();
            font=display.primaryClock.font;
            glyphs=display.primaryClock.fontSharedMaterial;
            graphicAtlas=(Texture2D)stored["Aquatic Series geometric ink atlas"];

            ColorFinish("Muted concourse paving",new Color(.075f,.235f,.49f));
            ColorFinish("Technical indigo rubber",new Color(.10f,.305f,.60f));
            ColorFinish("Backstage blue aggregate",new Color(.105f,.31f,.57f));

            foreach(var renderer in original.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer.name.EndsWith("Championship Portal Graphic",StringComparison.Ordinal) ||
                    renderer.TryGetComponent<TMPro.TextMeshPro>(out _) && IsEntranceScreen(renderer.transform.position))
                {
                    renderer.enabled=false;
                    continue;
                }
                if(!renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh==null ||
                    !renderer.name.EndsWith("Ice Blue Inlay",StringComparison.Ordinal)) continue;
                var source=filter.sharedMesh;
                var vertices=source.vertices;
                var triangles=source.triangles;
                var retained=new System.Collections.Generic.List<int>(triangles.Length);
                for(int i=0;i<triangles.Length;i+=3)
                {
                    Vector3 center=(vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3f;
                    if(IsEntranceScreen(filter.transform.TransformPoint(center))) continue;
                    retained.Add(triangles[i]); retained.Add(triangles[i+1]); retained.Add(triangles[i+2]);
                }
                if(retained.Count==triangles.Length) continue;
                var mesh=Object.Instantiate(source);
                mesh.name="Championship facade inlays without legacy screen";
                mesh.SetTriangles(retained,0);
                filter.sharedMesh=Save(mesh);
            }

            var group=Child(venue,CompactDisplay);
            var surfaces=new ChampionshipArenaMesh();
            Panel(surfaces,new Vector3(0,3.99f,-31.365f),Vector3.forward,10.7f,.49f,new Vector2(0,2));
            Panel(surfaces,new Vector3(0,3.99f,-31.62f),Vector3.back,10.7f,.49f,new Vector2(2,4));
            var enclosure=(Material)stored["Satin cobalt portal frames"];
            var frame=new Parts(this,group);
            frame.Bevel(enclosure,new Vector3(0,3.96f,-31.49f),new Vector3(10.85f,.62f,.235f),.038f);
            frame.Save();
            Draw(group,"Entrance display artwork",surfaces,Graphic("Entrance display arches",0,0,1,0,1,.64f));
            var backing=new ChampionshipArenaMesh();
            Panel(backing,new Vector3(0,3.99f,-31.357f),Vector3.forward,3.0f,.33f,new Vector2(0,1));
            Panel(backing,new Vector3(0,3.99f,-31.629f),Vector3.back,3.0f,.33f,new Vector2(0,1));
            Draw(group,"Entrance display title plaques",backing,enclosure);
            Label(group,"AQUATIC SERIES",new Vector3(0,3.99f,-31.345f),Vector3.forward,2.95f,1.70f,Color.white);
            Label(group,"AQUATIC SERIES",new Vector3(0,3.99f,-31.641f),Vector3.back,2.95f,1.70f,Color.white);

            TransitionDuration("East perimeter horizontal change",1.73f);
            TransitionDuration("West perimeter vertical and goal",1.86f);
            TransitionDuration("Lower ribbon segmented change",1.99f);
            TransitionDuration("Upper ribbon soft renewal",1.76f);
            TransitionDuration("Short display geometry wipe",1.51f);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("The competition refinement did not save.");
        }

        static bool IsEntranceScreen(Vector3 p) => Mathf.Abs(p.z+33f)<.40f && p.y>4.5f && p.y<10.8f;

        void ColorFinish(string name,Color tone)
        {
            var material=(Material)stored[name];
            material.SetColor("_BaseColor",tone);
            EditorUtility.SetDirty(material);
        }

        void TransitionDuration(string name,float seconds)
        {
            var material=(Material)stored[name];
            var schedule=material.GetVector("_Schedule");
            schedule.y=seconds;
            material.SetVector("_Schedule",schedule);
            EditorUtility.SetDirty(material);
        }
    }
}
