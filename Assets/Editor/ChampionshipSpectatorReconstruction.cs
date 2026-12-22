using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    /// <summary>Reconstructs only spectator architecture and the ceremony entrance in the production arena.</summary>
    public static class ChampionshipSpectatorReconstruction
    {
        const string Folder = "Assets/Arena/Championship33B2";
        const string Name = "Championship Spectator Bowl 33B2";
        const float Deck = .70f;
        const float Run = .83f;
        const float Spacing = .60f;
        static Material structure, navy, blue, dark, steel, seat, seatAlt, pale, light, deck, artwork, upperBand;
        static readonly List<VenueSeatingSection> sections = new();
        static readonly List<Renderer> ribbons = new();
        static readonly List<Transform> retired = new();

        [MenuItem("Tools/Water Polo/Arena/Reconstruct Championship Spectator Bowl (33B.2)")]
        public static void Apply() => Apply(false);

        public static void Refresh() => Apply(true);

        [MenuItem("Tools/Water Polo/Arena/Build Compact Championship Entrance (33B.2B)")]
        public static void ApplyCompactEntrance()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path!=OlympicArenaSetup.ScenePath)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var root=GameObject.Find(Name).transform;
            var anchors=Object.FindAnyObjectByType<VenueIntroductionAnchors>();
            Material Shared(string path,string name)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Single(m=>m.name==name);
            Material Rebuild(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Arena/ChampionshipRebuild/Materials/"+name+".mat");
            const string competition="Assets/Arena/CompetitionVenue/Competition Venue.asset";
            structure=Shared("Assets/Arena/ChampionshipVenue/Venue Geometry.asset","Pale aggregate");
            navy=Shared("Assets/Arena/CompetitionVenue/Poolside Finish.asset","Satin navy balcony fascia");
            blue=Shared(competition,"Satin cobalt portal frames");
            dark=Rebuild("Acoustic Midnight Panels"); steel=Rebuild("Brushed Marine Alloy");
            pale=Rebuild("Competition Polymer"); light=Rebuild("Frosted Architectural LEDs");
            artwork=Shared(competition,"Backstage archway print");
            seat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Graphite stadium shell.mat");
            seatAlt=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Slate stadium shell.mat");
            upperBand=Shared(competition,"Upper ribbon soft renewal");
            // Regenerate only the existing lower material batches. Their scene renderers,
            // seat markers and crowd sector meshes keep their existing references.
            var temporary=Child("Lower geometry authoring",null);
            sections.Clear(); ribbons.Clear();
            BuildTier(temporary,0,23f,37f,8f,2.05f,13,.39f,Shared(competition,"Lower ribbon segmented change"));
            Object.DestroyImmediate(temporary.gameObject);
            sections.Clear(); ribbons.Clear();
            if(anchors.championshipEntrance != null) Object.DestroyImmediate(anchors.championshipEntrance.gameObject);
            BuildCompactEntrance(root,anchors);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Arena save failed.");
        }

        static void BuildCompactEntrance(Transform root,VenueIntroductionAnchors anchors)
        {
            const string folder=Folder+"/CompactEntrance";
            if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Folder,"CompactEntrance");
            Material Ink(string name,string hex)
            {
                string path=folder+"/"+name+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};AssetDatabase.CreateAsset(m,path);}
                ColorUtility.TryParseHtmlString(hex,out var color);m.SetColor("_BaseColor",color);return m;
            }
            var indigo=Ink("Indigo","#2E2A78");var mid=Ink("Mid blue","#4A66D6");
            var bright=Ink("Bright blue","#4F82FF");var sky=Ink("Light blue","#78A8FF");var deep=Ink("Navy","#0E1F66");
            var node=Child("Compact championship entrance 33B2B",root);
            // South-west corner. Facade x increases to the viewer's right (world -X).
            const float doorX=-15f,front=-30.85f;
            node.position=new Vector3(doorX,Deck,front);
            anchors.championshipEntrance=node;
            var batch=new ChampionshipArenaBatch(node);
            Vector3 P(float x,float y,float z=0)=>new(3.4f-x,y,-z);
            void Block(Material m,float x0,float x1,float y0,float y1,float z0,float z1)=>
                batch.Box(m,P((x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f),new Vector3(x1-x0,y1-y0,z1-z0));
            float graphicDepth=-.006f;
            void Shape(Material m,params Vector2[] points)
            {
                graphicDepth-=.00015f;
                for(int i=1;i<points.Length-1;i++)batch.Part(m).Triangle(P(points[0].x,points[0].y,graphicDepth),P(points[i].x,points[i].y,graphicDepth),P(points[i+1].x,points[i+1].y,graphicDepth),Vector3.forward);
            }
            void Arc(Material m,float cx,float cy,float rx,float ry,float from,float to)
            {
                for(int i=0;i<24;i++)
                {
                    float a=Mathf.Lerp(from,to,i/24f)*Mathf.Deg2Rad,b=Mathf.Lerp(from,to,(i+1)/24f)*Mathf.Deg2Rad;
                    Shape(m,new Vector2(cx,cy),new Vector2(cx+rx*Mathf.Cos(a),cy+ry*Mathf.Sin(a)),new Vector2(cx+rx*Mathf.Cos(b),cy+ry*Mathf.Sin(b)));
                }
            }
            Block(indigo,0,1.9f,0,3.9f,0,.4f);Block(indigo,1.9f,5.45f,3,3.9f,0,.4f);
            Block(bright,4.9f,5.45f,0,3,0,.4f);Block(indigo,5.45f,7.05f,0,4.1f,0,.4f);
            Shape(mid,new(0,.8f),new(1.1f,2.65f),new(1.9f,2.65f),new(1.9f,0),new(0,0));
            Shape(sky,new(1.1f,2.65f),new(1.9f,2.65f),new(1.9f,3.3f),new(1.1f,3.3f));
            Shape(sky,new(.45f,1.32f),new(1.9f,1.32f),new(1.9f,2f),new(.85f,2f));
            Arc(indigo,1.9f,0,.89f,1.32f,90,180);
            Shape(mid,new(1.9f,3),new(3.45f,3),new(3.45f,3.3f),new(1.9f,3.3f));
            Arc(bright,4.47f,3,.97f,.87f,0,180);
            Shape(sky,new(5.45f,0),new(7.05f,0),new(7.05f,1.85f));
            Shape(mid,new(5.45f,1.75f),new(7.05f,1.75f),new(7.05f,3.45f));
            Arc(bright,5.45f,4.1f,1.6f,1.65f,270,360);
            // Dark recessed jambs and right-side backstage approach. The crest is
            // behind the reveal area; athletes enter from the open side in front of it.
            Block(deep,1.66f,1.9f,0,3.2f,.4f,2.8f);
            Block(deep,4.9f,5.14f,0,3.2f,.4f,.85f);
            Block(deep,1.9f,4.9f,3,3.2f,.4f,2.8f);
            Block(mid,1.9f,4.9f,0,3.2f,1.35f,1.55f);
            Block(deep,4.9f,7.05f,0,3.2f,1.35f,1.55f);
            Block(deep,7.05f,7.24f,0,3.2f,.42f,1.55f);
            batch.Save(folder,true);
            var display=Child("Live team entrance graphics",node).gameObject.AddComponent<VenueCrestDisplay>();
            display.teamCaption=Label(display.transform,"WATER POLO SUPERSTARS",node.position+P(3.4f,3.50f,-.025f),Vector3.forward,3.8f,.64f,3.85f);
            display.teamCaption.fontStyle=FontStyles.Bold|FontStyles.Italic;
            display.teamCaption.enableAutoSizing=true;display.teamCaption.fontSizeMin=1.8f;display.teamCaption.fontSizeMax=4.2f;
            display.teamCaption.color=new Color(1f,.827f,.961f);
            display.fallback=Label(display.transform,"WPS",node.position+P(3.4f,2.1f,1.32f),Vector3.forward,2f,1.4f,8f);
            display.frameSize=new Vector2(2f,1.4f);
            var screen=Child("Recessed team display",display.transform);screen.position=node.position+P(3.4f,2.1f,1.30f);
            var screenBatch=new ChampionshipArenaBatch(screen);
            var crestMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Arena/ChampionshipRebuild/Materials/Replaceable Club Crest Artwork.mat");
            screenBatch.Part(crestMaterial).Face(new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0),Vector3.forward,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
            display.image=screenBatch.Save(folder).Single();display.image.enabled=false;anchors.crest=display;
            foreach(var route in new[]{anchors.blueEntranceRoute,anchors.whiteEntranceRoute})
            {
                // Legacy variants start their already assembled groups on the clear
                // short-end apron. The edited entrance uses the individual doorway route.
                float lane=route==anchors.blueEntranceRoute?-8.2f:8.2f;
                for(int i=0;i<3;i++)
                {
                    var p=route[i].position;p.x=lane;
                    if(i==1)p.z=-30.65f;else if(i==2)p.z=-28.6f;
                    route[i].position=p;
                }
            }
            var eye=node.position+new Vector3(-3f,2.1f,9f);
            anchors.introductionCamera.SetPositionAndRotation(eye,Quaternion.LookRotation(node.position+Vector3.up*2f-eye));
        }

        static void Apply(bool refresh)
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != OlympicArenaSetup.ScenePath)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var existing = GameObject.Find(Name);
            if (existing != null)
            {
                if (!refresh) return;
                Object.DestroyImmediate(existing);
            }
            var quality = Object.FindAnyObjectByType<ArenaQualityController>();
            var old = quality.transform.Find("Olympic Championship Venue M20");
            var venue = old.GetComponent<ChampionshipVenuePresentation>();
            var anchors = old.GetComponentInChildren<VenueIntroductionAnchors>(true);
            var aquatic = GameObject.Find("Aquatic Series Competition Venue").transform;
            var finish = GameObject.Find("Championship Venue Finish").transform;
            const string competition = "Assets/Arena/CompetitionVenue/Competition Venue.asset";
            const string poolsideFinish = "Assets/Arena/CompetitionVenue/Poolside Finish.asset";
            const string venueGeometry = "Assets/Arena/ChampionshipVenue/Venue Geometry.asset";
            const string rebuildMaterials = "Assets/Arena/ChampionshipRebuild/Materials/";
            Material Shared(string path,string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Single(m=>m.name==name);
            Material Rebuild(string name) => AssetDatabase.LoadAssetAtPath<Material>(rebuildMaterials+name+".mat");
            Material lowerRibbon = Shared(competition,"Lower ribbon segmented change");
            Material upperRibbon = Shared(competition,"Upper ribbon soft renewal");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Arena", "Championship33B2");
            if (!AssetDatabase.IsValidFolder(Folder + "/Meshes")) AssetDatabase.CreateFolder(Folder, "Meshes");
            structure = Shared(venueGeometry,"Pale aggregate");
            navy = Shared(poolsideFinish,"Satin navy balcony fascia");
            blue = Shared(competition,"Satin cobalt portal frames");
            dark = Rebuild("Acoustic Midnight Panels");
            steel = Rebuild("Brushed Marine Alloy");
            pale = Rebuild("Competition Polymer");
            light = Rebuild("Frosted Architectural LEDs");
            deck = AssetDatabase.LoadAssetAtPath<Material>("Assets/Arena/CompetitionVenue/Professional light blue deck.mat");
            artwork = Shared(competition,"Backstage archway print");
            seat = MakeSeat("Graphite stadium shell", structure, new Color(.075f,.105f,.14f));
            seatAlt = MakeSeat("Slate stadium shell", structure, new Color(.15f,.23f,.30f));
            upperBand = upperRibbon;
            var root = Child(Name, null);
            sections.Clear(); ribbons.Clear(); retired.Clear();

            // Only these explicitly named, superseded structures are retired.
            foreach (string path in new[] {"F Three Tier Spectator Bowl", "G Inter Tier Digital Ribbons",
                "Low Upper Bowl Representation", "Full Upper Bowl Seating", "Lower Bowl Crowd Core",
                "Medium Venue Detail/Middle and Upper Audience", "High Venue Detail/High Audience Density",
                "Medium Venue Detail/Upper Commentary Gallery"})
                Retire(old.Find(path));
            foreach (string path in new[] {"Grandstand risers, aisle nosings and guards", "Gallery soffits and balcony guards"})
                Retire(finish.Find(path));
            var upperFinish = aquatic.Find("Upper bowl and poolside finish");
            foreach (string path in new[] {"Continuous balconies and circulation returns", "Gallery back walls and scoreboard enclosure",
                "Deck-level competition finish/Continuous balconies and circulation returns",
                "Deck-level competition finish/Competition sideline and upper aisle finish/Upper gallery aisle landings"})
                Retire(upperFinish.Find(path));
            // Also retire the later supplemental aisles, which belong to the old seating geometry.
            foreach (var t in upperFinish.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Aisle infill", StringComparison.OrdinalIgnoreCase) ||
                    t.name.Contains("Aisle and", StringComparison.OrdinalIgnoreCase) ||
                    t.name.Contains("Stair continuity", StringComparison.OrdinalIgnoreCase))
                    Retire(t);

            var lower = Child("Lower spectator tier", root);
            var upper = Child("Upper spectator tier", root);
            BuildTier(lower, 0, 23f, 37f, 8f, 2.05f, 13, .39f, lowerRibbon);
            BuildTier(upper, 1, 34.0f, 48.0f, 10f, 8.55f, 15, .43f, lowerRibbon);
            // Continuous upper wall and rear gallery, aligned with the existing shell and scoreboard.
            BuildRearWall(root, 46.7f, 60.7f, 10f, 15.0f);

            // Existing animated graphic materials retain their shader schedules and property-block owner.
            venue.ribbonPanels = ribbons.ToArray();
            venue.lowUpperSeats = null;
            venue.fullUpperSeats = null;

            BuildEntrance(root, anchors, aquatic, old);
            UnifyDeck(aquatic);
            ChampionshipVenueSetup.RebuildSpectatorsForArchitecture(sections.ToArray(), Folder + "/Audience.asset");
            // The baseline scene and all source assets remain available. Remove the superseded scene objects
            // so the production scene no longer keeps their meshes loaded on mobile.
            foreach(var previous in retired)
                if(previous!=null) Object.DestroyImmediate(previous.gameObject);
            retired.Clear();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh!=null)
                {
                    MeshUtility.SetMeshCompression(filter.sharedMesh, ModelImporterMeshCompression.Low);
                    EditorUtility.SetDirty(filter.sharedMesh);
                }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Arena save failed.");
            Debug.Log($"33B.2 saved {sections.Count} seat blocks, {sections.Sum(s=>s.SeatCount)} seats and {ribbons.Count} continuous ribbon spans.");
        }

        static Material MakeSeat(string name, Material source, Color color)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(source) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", Color.black);
            material.SetFloat("_Smoothness", .28f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Transform Child(string name, Transform parent)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        static void Retire(Transform node)
        {
            if (node == null || retired.Contains(node)) return;
            node.gameObject.SetActive(false);
            retired.Add(node);
        }

        static Vector3[] Polygon(float x, float z, float corner) => new[]
        {
            new Vector3(-x,0,-z+corner), new Vector3(-x,0,z-corner),
            new Vector3(-x+corner,0,z), new Vector3(x-corner,0,z),
            new Vector3(x,0,z-corner), new Vector3(x,0,-z+corner),
            new Vector3(x-corner,0,-z), new Vector3(-x+corner,0,-z)
        };

        static void BuildTier(Transform tierRoot, int tier, float x, float z, float corner, float firstY, int rows, float rise, Material ribbon)
        {
            var ring = Polygon(x,z,corner);
            for (int side=0; side<ring.Length; side++)
            {
                Vector3 a=ring[side], b=ring[(side+1)%ring.Length];
                Vector3 direction=(b-a).normalized;
                Vector3 inward=Vector3.Cross(Vector3.up,direction);
                var rotation=Quaternion.LookRotation(inward);
                float length=Vector3.Distance(a,b);
                var node=Child($"Tier {tier+1} sector {side+1}",tierRoot);
                var batch=new ChampionshipArenaBatch(node);
                Vector3 P(float along,float y,float depth)
                {
                    // Parallel offset of the octagon: every row shares its exact miter with the adjoining sector.
                    var offset = Polygon(x+depth,z+depth,corner+.5857864f*depth);
                    return Vector3.LerpUnclamped(offset[side],offset[(side+1)%8],along/length)+Vector3.up*y;
                }
                void Box(Material material,float start,float end,float y,float depth,float height,float run)
                {
                    if(end-start>.02f) batch.Box(material,P((start+end)*.5f,y,depth),new Vector3(Vector3.Distance(P(start,y,depth),P(end,y,depth)),height,run),rotation);
                }

                bool entrance=tier==0 && side==6;
                bool media=tier==1 && side==0;
                // The near-left portal occupies the western half of the south straight.
                var spans = new List<Vector2>();
                if(entrance) { spans.Add(new Vector2(.65f,10.5f)); spans.Add(new Vector2(27.8f,length-.65f)); }
                else if(media) { spans.Add(new Vector2(.6f,length*.5f-9f)); spans.Add(new Vector2(length*.5f+9f,length-.6f)); }
                else spans.Add(new Vector2(.62f,length-.62f));

                foreach(var span in spans)
                {
                    float available=span.y-span.x;
                    int count=Mathf.Max(1,Mathf.RoundToInt(available/9.4f));
                    float unit=available/count;
                    for(int block=0;block<count;block++)
                    {
                        float start=span.x+block*unit;
                        float end=start+unit;
                        bool tunnel=block>0 && block%2==0;
                        float gap=block==0?0:tunnel?4.85f:1.45f;
                        float seatStart=start+gap;
                        if(end-seatStart<1.5f) continue;
                        SeatBlock(node,batch, tier, rows, rise, firstY, P,rotation,seatStart,end);
                        if(block>0)
                        {
                            if(tunnel) AccessTunnel(batch,P,rotation,start,seatStart,firstY,rows,rise,tier);
                            else Stair(batch,P,rotation,start,seatStart,firstY,rows,rise);
                        }
                        // Guard the front of every elevated seating block, leaving the aisles and portals clear.
                        float guardStart=seatStart+.12f, guardEnd=end-.12f;
                        if(tier>0 && guardEnd>guardStart)
                        {
                            batch.Tube(steel,P(guardStart,firstY+.97f,-.40f),P(guardEnd,firstY+.97f,-.40f),.025f);
                            batch.Tube(steel,P(guardStart,firstY+.48f,-.40f),P(guardEnd,firstY+.48f,-.40f),.018f);
                            int postCount=Mathf.CeilToInt((guardEnd-guardStart)/1.75f);
                            for(int post=0;post<=postCount;post++)
                            {
                                float along=Mathf.Lerp(guardStart,guardEnd,(float)post/postCount);
                                batch.Tube(steel,P(along,firstY,-.40f),P(along,firstY+.97f,-.40f),.021f);
                            }
                        }
                        if(tier>0)
                            Box(navy,seatStart,end,firstY-.55f,-.12f,1.12f,.56f);
                    }
                }

                if(tier==0)
                {
                    Box(blue,0,length,(firstY+Deck)*.5f,-.22f,firstY-Deck,.42f);
                    Box(navy,0,length,firstY-.15f,-.47f,.15f,.09f);
                    batch.Tube(steel,P(0,firstY+.97f,-.40f),P(length,firstY+.97f,-.40f),.025f);
                    batch.Tube(steel,P(0,firstY+.48f,-.40f),P(length,firstY+.48f,-.40f),.018f);
                    int frontPosts=Mathf.CeilToInt(length/1.75f);
                    for(int post=0;post<=frontPosts;post++)
                    {
                        float along=length*post/frontPosts;
                        batch.Tube(steel,P(along,firstY,-.40f),P(along,firstY+.97f,-.40f),.021f);
                    }
                }

                // Continuous segmented rear landing and mitered corners.
                float lastY=firstY+(rows-1)*rise;
                float rear=(rows-1)*Run+.45f;
                float landing=1.8f;
                var outer=Polygon(x+rear+landing,z+rear+landing,corner+.5857864f*(rear+landing));
                var inner=Polygon(x+rear,z+rear,corner+.5857864f*rear);
                Vector3 At(Vector3 p,float y)=>p+Vector3.up*y;
                batch.Part(structure).Face(At(inner[side],lastY),At(inner[(side+1)%8],lastY),
                    At(outer[(side+1)%8],lastY),At(outer[side],lastY),Vector3.up);
                batch.Tube(steel,At(outer[side],lastY+1.02f),At(outer[(side+1)%8],lastY+1.02f),.035f);
                int posts=Mathf.CeilToInt(Vector3.Distance(outer[side],outer[(side+1)%8])/1.5f);
                for(int i=0;i<=posts;i++){var p=Vector3.Lerp(outer[side],outer[(side+1)%8],(float)i/posts);
                    batch.Tube(steel,At(p,lastY),At(p,lastY+1.02f),.025f);}

                // Mitered stair strips join the adjacent tiers at all eight corner seams.
                foreach (var edge in new[] {new Vector2(0,.62f),new Vector2(length-.62f,length)})
                {
                    for (int row=0; row<rows; row++)
                    {
                        float y=firstY+row*rise, d=row*Run-.415f;
                        Vector3 p0=P(edge.x,y,d), p1=P(edge.y,y,d);
                        Vector3 p2=P(edge.y,y,d+Run), p3=P(edge.x,y,d+Run);
                        batch.Part(structure).Face(p0,p1,p2,p3,Vector3.up);
                        batch.Part(navy).Face(p0,p1,p1-Vector3.up*rise,p0-Vector3.up*rise,inward);
                    }
                }

                if(media)
                {
                    float middle=length*.5f;
                    for(int row=0;row<5;row++)
                    {
                        float y=firstY+row*.56f,d=row*1.40f;
                        Box(navy,middle-8.6f,middle+8.6f,y-.24f,d,.48f,1.40f);
                        Box(structure,middle-8.3f,middle+8.3f,y+.01f,d,.04f,1.34f);
                        Box(blue,middle-8.2f,middle+8.2f,y+.71f,d-.42f,.20f,.12f);
                        Box(dark,middle-8.2f,middle+8.2f,y+.76f,d-.13f,.08f,.53f);
                        for(int seatIndex=0;seatIndex<16;seatIndex++)
                            Seat(batch,P(middle-7.5f+seatIndex,y,d+.27f),rotation,seatAlt);
                    }
                    Label(node,"MEDIA  /  CHAMPIONSHIP",P(middle,firstY-.37f,-.54f),inward,13,.45f,3.0f);
                }

                // Balcony fronts sit at the upper-tier edge and follow exactly the same polygon.
                if(tier==1)
                {
                    float bottom=firstY-1.62f,top=firstY-.48f;
                    Box(navy,0,length,(top+bottom)*.5f,-.47f,top-bottom,.52f);
                    Box(dark,0,length,bottom-.31f,.75f,.24f,2.7f);
                    Box(blue,0,length,top-.08f,-.76f,.16f,.12f);
                    AddRibbon(batch,ribbon,P(0,bottom+.59f,-.75f),P(length,bottom+.59f,-.75f),inward,.82f,side);
                    int labels=Mathf.Max(1,Mathf.FloorToInt(length/16f));
                    for(int label=0;label<labels;label++)
                    {
                        float along=length*(label+.5f)/labels;
                        Box(dark,along-3.25f,along+3.25f,bottom+.59f,-.78f,.44f,.035f);
                        Label(node,(side+label)%2==0?"WATER POLO SUPERSTARS":"AQUATIC SERIES",P(along,bottom+.59f,-.81f),inward,6.45f,.38f,2.1f);
                    }
                    // Smaller upper advertising fascia, visually enclosing the rear gallery.
                    Vector3 topA=At(inner[side],lastY+.55f),topB=At(inner[(side+1)%8],lastY+.55f);
                    var topInward=Vector3.Cross(Vector3.up,(topB-topA).normalized);
                    var topRotation=Quaternion.LookRotation(topInward);
                    batch.Box(navy,(topA+topB)*.5f,new Vector3(Vector3.Distance(topA,topB),.75f,.30f),topRotation);
                    AddRibbon(batch,upperBand,topA+topInward*.16f,topB+topInward*.16f,topInward,.56f,side);
                }
                else
                {
                    // Second band is integral to the front retaining wall, away from competition circulation.
                    
                }
                var rendered=batch.Save(Folder+"/Meshes");
                ribbons.AddRange(rendered.Where(r=>r.sharedMaterial==ribbon || r.sharedMaterial==upperBand));
            }
        }

        static void SeatBlock(Transform node,ChampionshipArenaBatch batch,int tier,int rows,float rise,float firstY,
            Func<float,float,float,Vector3> point,Quaternion rotation,float start,float end)
        {
            float middle=(start+end)*.5f;
            var section=Child("Seat block "+sections.Count,node);
            section.SetPositionAndRotation(point(middle,firstY,0),rotation);
            var marker=section.gameObject.AddComponent<VenueSeatingSection>();
            marker.tier=tier; marker.rows=rows; marker.seatSpacing=Spacing; marker.rowRun=Run; marker.rowRise=rise;
            marker.rowSeatCounts=new int[rows]; marker.rowSeatOffsets=new float[rows];
            sections.Add(marker);
            float floor=tier==0?Deck:firstY-1.62f;

            for(int row=0;row<rows;row++)
            {
                float y=firstY+row*rise,d=row*Run;
                var center=point(middle,y,d);
                float width=Vector3.Distance(point(start,y,d),point(end,y,d));
                int count=Mathf.Max(1,Mathf.FloorToInt((width-.31f)/Spacing));
                marker.rowSeatCounts[row]=count;
                marker.rowSeatOffsets[row]=Vector3.Dot(center-section.TransformPoint(new Vector3(0,row*rise,-d)),section.right);
                if(row==0) marker.seatsPerRow=count;
                // Front terrace seats are on solid risers; the rear terrace is carried above a circulation void.
                float bottom=row<7?floor:y-.44f;
                var p0=point(start,y,d-.415f); var p1=point(end,y,d-.415f);
                var p2=point(end,y,d+.415f); var p3=point(start,y,d+.415f);
                batch.Part(structure).Face(p0,p1,p2,p3,Vector3.up);
                batch.Part(structure).Face(p0,p1,p1-Vector3.up*(y-bottom),p0-Vector3.up*(y-bottom),rotation*Vector3.forward);
                foreach(var edge in new[]{start,end})
                {
                    var q=point(edge,y,d-.415f);var r=point(edge,y,d+.415f);
                    batch.Part(structure).Face(q,r,r-Vector3.up*(y-bottom),q-Vector3.up*(y-bottom),rotation*Vector3.right);
                    if(row==7 || row==rows-1)
                        batch.Box(navy,point(edge,(y+floor)*.5f,d),new Vector3(.22f,y-floor,.35f),rotation);
                }
                batch.Box(navy,point(middle,y-.04f,d-.421f),new Vector3(width-.03f,.06f,.022f),rotation);
                for(int col=0;col<count;col++) Seat(batch,marker.SeatFloor(row,col),rotation,(row+col)%7==0?seatAlt:seat);
            }
            batch.Box(blue,point(middle,(floor+firstY)*.5f,-.37f),new Vector3(end-start,firstY-floor,.19f),rotation);
        }

        static void Seat(ChampionshipArenaBatch batch,Vector3 p,Quaternion rotation,Material material)
        {
            Vector3 P(float x,float y,float z)=>p+rotation*new Vector3(x,y,z);
            batch.Box(steel,P(0,.21f,-.04f),new Vector3(.10f,.42f,.23f),rotation);
            batch.Box(material,P(0,.455f,.018f),new Vector3(.50f,.105f,.45f),rotation);
            batch.Box(material,P(0,.77f,-.25f),new Vector3(.50f,.53f,.075f),rotation*Quaternion.Euler(-8,0,0));
        }

        static void Stair(ChampionshipArenaBatch batch,Func<float,float,float,Vector3> point,Quaternion rotation,
            float start,float end,float firstY,int rows,float rise)
        {
            float c=(start+end)*.5f,w=end-start-.09f;
            for(int step=0;step<rows*2;step++)
            {
                float d=step*Run*.5f-.21f, y=firstY+step*rise*.5f;
                float width=Vector3.Distance(point(start,y,d),point(end,y,d))-.05f;
                float bottom=step<14?(firstY>4?firstY-1.62f:Deck):y-.40f;
                batch.Box(structure,point(c,(y+bottom)*.5f,d),new Vector3(width,y-bottom,Run*.5f+.012f),rotation);
                batch.Box(pale,point(c,y+.008f,d-.18f),new Vector3(width-.08f,.016f,.045f),rotation);
            }
            // Entry steps join the deck to the initial seating elevation.
            float baseY=firstY>4?firstY-.45f:Deck;
            int steps=firstY>4f?Mathf.CeilToInt((firstY-baseY)/.19f):0;
            for(int n=0;n<steps;n++)
            {
                float y=baseY+(n+1)*(firstY-baseY)/steps;
                batch.Box(structure,point(c,(y+baseY)*.5f,-.62f-(steps-1-n)*.28f),new Vector3(w,y-baseY,.29f),rotation);
            }
            foreach(float edge in new[]{start+.08f,end-.08f})
            {
                for(int row=0;row<rows;row+=2)
                {
                    var p=point(edge,firstY+row*rise,row*Run);
                    batch.Tube(steel,p,p+Vector3.up*.95f,.022f);
                }
                batch.Tube(steel,point(edge,firstY+.95f,0),point(edge,firstY+(rows-1)*rise+.95f,(rows-1)*Run),.026f);
            }
        }

        static void AccessTunnel(ChampionshipArenaBatch batch,Func<float,float,float,Vector3> point,Quaternion rotation,
            float start,float end,float y,int rows,float rise,int tier)
        {
            float c=(start+end)*.5f,baseY=tier==0?Deck:y-.43f,header=baseY+2.54f;
            float opening=2.10f;
            batch.Box(dark,point(c,baseY-.075f,2.90f),new Vector3(opening,.15f,6.7f),rotation);
            foreach(float sign in new[]{-1f,1f})
            {
                batch.Box(blue,point(c+sign*(opening*.5f+.20f),baseY+1.24f,.08f),new Vector3(.40f,2.50f,.77f),rotation);
                batch.Box(dark,point(c+sign*(opening*.5f+.11f),baseY+1.20f,2.9f),new Vector3(.22f,2.4f,5.1f),rotation);
            }
            batch.Box(blue,point(c,header,.12f),new Vector3(opening+.86f,.48f,1.42f),rotation);
            var left=point(c-1.43f,header-.20f,-.61f);
            var right=point(c+1.43f,header-.20f,-.61f);
            batch.Part(artwork).Face(left,right,right+Vector3.up*.40f,left+Vector3.up*.40f,rotation*Vector3.forward,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
            batch.Box(dark,point(c,header+.02f,3.15f),new Vector3(opening,.22f,5.5f),rotation);
            batch.Box(light,point(c,header-.25f,.15f),new Vector3(opening-.14f,.035f,.075f),rotation);
            batch.Box(light,point(c,header-.14f,2.9f),new Vector3(opening-.35f,.035f,.075f),rotation);
            // Dark rear screen conceals a lateral connection, leaving a walkable turn at the back.
            batch.Box(dark,point(c,baseY+1.0f,6.4f),new Vector3(opening,2f,.22f),rotation);
            
            for(int row=8;row<rows;row++)
                batch.Box(structure,point(c,y+row*rise-rise*.5f,row*Run),new Vector3(opening+.25f,rise,Run+.02f),rotation);
            // Parallel stair flights bypass the tunnel on either side.
            Stair(batch,point,rotation,start,c-opening*.5f-.22f,y,rows,rise);
            Stair(batch,point,rotation,c+opening*.5f+.22f,end,y,rows,rise);
        }

        static void AddRibbon(ChampionshipArenaBatch batch,Material material,Vector3 a,Vector3 b,Vector3 inward,float height,int side)
        {
            var v=Vector3.up*height*.5f;
            float width=Vector3.Distance(a,b);
            batch.Part(material).Face(a-v,b-v,b+v,a+v,inward,new Vector2(side*.4f,0),new Vector2(side*.4f+width/6.1f,0),
                new Vector2(side*.4f+width/6.1f,1),new Vector2(side*.4f,1));
        }

        static void BuildRearWall(Transform root,float x,float z,float corner,float startY)
        {
            var batch=new ChampionshipArenaBatch(Child("Continuous upper gallery enclosure",root));
            var ring=Polygon(x,z,corner);
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i];var b=ring[(i+1)%8];var inward=Vector3.Cross(Vector3.up,(b-a).normalized);
                // Leave the existing west scoreboard face and its associated services accessible.
                float height=7.5f;
                batch.Box(dark,(a+b)*.5f+Vector3.up*(startY+height*.5f),new Vector3(Vector3.Distance(a,b)+.1f,height,.35f),Quaternion.LookRotation(inward));
                batch.Box(blue,(a+b)*.5f+Vector3.up*(startY+.45f),new Vector3(Vector3.Distance(a,b)+.08f,.90f,.40f),Quaternion.LookRotation(inward));
            }
            batch.Save(Folder+"/Meshes");
        }

        static void BuildEntrance(Transform root,VenueIntroductionAnchors anchors,Transform aquatic,Transform old)
        {
            foreach(var t in anchors.transform.Cast<Transform>().ToArray())
            {
                if(t.GetComponent<Renderer>()!=null || t.name=="Cinematic Entrance Fitout" || t.name.Contains("Club Crest"))
                    Retire(t);
            }
            Retire(aquatic.Find("Aquatic Series Blue Competition Identity/Backstage portals and landings"));
            Retire(aquatic.Find("Aquatic Series Blue Competition Identity/Integrated Aquatic Series entrance display"));
            var premium=old.Find("Championship Arena Premium Finish/Championship Architectural Finish");
            if(premium!=null) foreach(var renderer in premium.GetComponentsInChildren<Renderer>(true))
                if(renderer.sharedMaterial?.name=="Championship Portal Graphic") Retire(renderer.transform);
                else if(renderer.sharedMaterial?.name=="Ice Blue Inlay") RemoveOldPortalTrim(renderer);
            foreach(var text in premium.GetComponentsInChildren<TMP_Text>(true))
                if(text.transform.position.z<-30 && Mathf.Abs(text.transform.position.x)<12) Retire(text.transform);

            BuildCompactEntrance(root,anchors);
        }

        static TMP_Text Label(Transform parent,string value,Vector3 position,Vector3 inward,float width,float height,float fontSize)
        {
            var t=Child(value,parent);
            t.SetPositionAndRotation(position,Quaternion.LookRotation(-inward));
            var text=t.gameObject.AddComponent<TextMeshPro>();
            text.font=TMP_Settings.defaultFontAsset;text.text=value;text.fontSize=fontSize;text.fontStyle=FontStyles.Bold;
            text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(width,height);
            text.color=new Color(.90f,.95f,1f);text.textWrappingMode=TextWrappingModes.NoWrap;
            return text;
        }

        static void RemoveOldPortalTrim(Renderer renderer)
        {
            var filter=renderer.GetComponent<MeshFilter>();
            var source=filter.sharedMesh;
            if(source==null) return;
            string path=Folder+"/Meshes/Existing shell trim without former portal.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null)
            {
                var copy=Object.Instantiate(source);
                var vertices=copy.vertices;
                var indices=copy.triangles;
                var kept=new List<int>();
                for(int i=0;i<indices.Length;i+=3)
                {
                    var center=renderer.transform.TransformPoint((vertices[indices[i]]+vertices[indices[i+1]]+vertices[indices[i+2]])/3f);
                    if(Mathf.Abs(center.x)<12f && Mathf.Abs(center.z+33f)<.2f && center.y<12f) continue;
                    kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);
                }
                copy.triangles=kept.ToArray();copy.RecalculateBounds();
                copy.name="Existing shell trim without former portal";
                AssetDatabase.CreateAsset(copy,path);saved=copy;
            }
            filter.sharedMesh=saved;
        }

        static void UnifyDeck(Transform aquatic)
        {
            foreach(var renderer in aquatic.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.name.Contains("Flush overflow and wet edge - Muted concourse paving") ||
                    renderer.name=="Deck joints stanchions and concourse thresholds - Speckled rubber flooring")
                    renderer.sharedMaterial=deck;
            }
        }
    }
}


