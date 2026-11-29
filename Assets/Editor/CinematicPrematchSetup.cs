using System;
using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class MatchUxSetup
    {
        const string PrematchArt = "Assets/Arena/CinematicPrematch";

        [MenuItem("Tools/Water Polo/Match UX/Set Up Cinematic Pre-Match")]
        public static void SetUpCinematicPrematch()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != OlympicArenaSetup.ScenePath)
                throw new InvalidOperationException("Open the saved production arena in Edit Mode.");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            var anchors = Object.FindAnyObjectByType<VenueIntroductionAnchors>();
            if (intro == null || anchors == null)
                throw new InvalidOperationException("The production ceremony and venue anchors are required.");
            if (!AssetDatabase.IsValidFolder(PrematchArt))
                AssetDatabase.CreateFolder("Assets/Arena", "CinematicPrematch");

            var settings = new SerializedObject(intro);
            var shotProperty = settings.FindProperty("shotList");
            if (shotProperty.objectReferenceValue == null)
            {
                shotProperty.objectReferenceValue = LoadShotList();
                settings.FindProperty("arenaSeconds").floatValue = 6.75f;
                settings.FindProperty("walkoutSeconds").floatValue = 10.8f;
                settings.FindProperty("lineupSeconds").floatValue = 3.6f;
                settings.FindProperty("holdSeconds").floatValue = 2.65f;
            }
            if (settings.FindProperty("matchup").objectReferenceValue == null)
                settings.FindProperty("matchup").objectReferenceValue =
                    BuildMatchup(((GameObject)settings.FindProperty("overlay").objectReferenceValue).transform);
            if (settings.FindProperty("deckContactMaterial").objectReferenceValue == null)
            {
                string path = PrematchArt + "/Deck Contact.mat";
                var contact = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (contact == null)
                {
                    contact = new Material(Shader.Find("Water Polo/Ceremony Deck Contact"));
                    AssetDatabase.CreateAsset(contact,path);
                }
                settings.FindProperty("deckContactMaterial").objectReferenceValue = contact;
            }
            if (anchors.crest != null)
            {
                var blue = settings.FindProperty("blueTeam").FindPropertyRelative("crest");
                var white = settings.FindProperty("whiteTeam").FindPropertyRelative("crest");
                if (blue.objectReferenceValue == null) blue.objectReferenceValue = anchors.crest.blueCrest;
                if (white.objectReferenceValue == null) white.objectReferenceValue = anchors.crest.whiteCrest;
            }
            BuildTunnel(anchors);
            if (settings.FindProperty("ceremonyLights").objectReferenceValue == null)
                settings.FindProperty("ceremonyLights").objectReferenceValue = BuildLights(anchors);
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static PrematchShotList LoadShotList()
        {
            string path = PrematchArt + "/Championship Sequence.asset";
            var list = AssetDatabase.LoadAssetAtPath<PrematchShotList>(path);
            if (list != null) return list;
            list = ScriptableObject.CreateInstance<PrematchShotList>();
            list.shots = PrematchShotList.ChampionshipSequence();
            AssetDatabase.CreateAsset(list, path);
            return list;
        }

        static PrematchMatchup BuildMatchup(Transform overlay)
        {
            var bottom = new Vector2(.5f, 0f);
            var plate = Panel(overlay, "Team Matchup", bottom, new Vector2(0,95), new Vector2(676,102),
                new Color(.028f,.059f,.105f,.96f));
            plate.pivot = bottom;
            plate.SetAsFirstSibling();
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;
            var matchup = plate.gameObject.AddComponent<PrematchMatchup>();
            var settings = new SerializedObject(matchup);
            settings.FindProperty("group").objectReferenceValue = group;
            settings.FindProperty("plate").objectReferenceValue = plate;
            var label = Text(plate, "Competition", "", new Vector2(0,31), new Vector2(530,22), 15, new Color(.66f,.84f,.92f));
            label.characterSpacing = 3f;
            settings.FindProperty("fixture").objectReferenceValue = label;
            var divider = Text(plate, "Versus", "VS", new Vector2(0,-10), new Vector2(52,36), 16, new Color(.65f,.75f,.83f));
            divider.fontStyle = FontStyles.Bold;
            var names = new TMP_Text[2];
            var monograms = new TMP_Text[2];
            var crests = new Image[2];
            var accents = new Image[2];
            for (int i=0; i<2; i++)
            {
                float sign = i == 0 ? -1 : 1;
                Color textColor = new Color(.95f,.98f,1f);
                names[i] = Text(plate,"Team " + i,"",new Vector2(165*sign,-10),new Vector2(174,41),28,textColor);
                names[i].fontStyle = FontStyles.Bold;
                names[i].enableAutoSizing = true;
                names[i].fontSizeMin = 17f;
                names[i].fontSizeMax = 28f;
                names[i].textWrappingMode = TextWrappingModes.NoWrap;
                var badge = Panel(plate,"Emblem " + i,Vector2.one*.5f,new Vector2(278*sign,-10),
                    new Vector2(60,54),new Color(.09f,.16f,.23f));
                monograms[i] = Text(badge,"Monogram","",Vector2.zero,new Vector2(54,49),32,textColor);
                monograms[i].fontStyle = FontStyles.Bold;
                var art = Rect(badge,"Crest",Vector2.one*.5f,Vector2.zero,new Vector2(52,46));
                crests[i] = art.gameObject.AddComponent<Image>();
                crests[i].raycastTarget = false;
                crests[i].preserveAspect = true;
                var accent = Rect(plate,"Accent " + i,new Vector2(.5f,0f),new Vector2(161*sign,4),
                    new Vector2(306,3));
                accents[i] = accent.gameObject.AddComponent<Image>();
                accents[i].raycastTarget = false;
            }
            SetMatchupArray(settings,"names",names);
            SetMatchupArray(settings,"monograms",monograms);
            SetMatchupArray(settings,"crests",crests);
            SetMatchupArray(settings,"accents",accents);
            settings.ApplyModifiedPropertiesWithoutUndo();
            return matchup;
        }

        static void SetMatchupArray(SerializedObject settings,string name,Object[] entries)
        {
            var list = settings.FindProperty(name);
            list.arraySize = entries.Length;
            for (int i=0;i<entries.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue = entries[i];
        }

        static void BuildTunnel(VenueIntroductionAnchors anchors)
        {
            const string name = "Cinematic Entrance Fitout";
            if (anchors.transform.Find(name) != null) return;
            var tunnel = new GameObject(name);
            tunnel.transform.SetParent(anchors.transform,false);
            var batch = new ChampionshipArenaBatch(tunnel.transform);
            Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Arena/ChampionshipRebuild/Materials/" + name + ".mat");
            var dark = Load("Acoustic Midnight Panels");
            var blue = Load("Cobalt Architectural Enamel");
            var pale = Load("Competition Polymer");
            var light = Load("Frosted Architectural LEDs");
            var metal = Load("Brushed Marine Alloy");
            float apron = anchors.blueEntranceRoute[1].position.z + 1.34f;

            batch.Box(dark,new Vector3(0f,3.95f,apron-5.15f),new Vector3(14.1f,.24f,10.4f));
            batch.Box(blue,new Vector3(0f,3.65f,apron),new Vector3(14.1f,.60f,.34f));
            batch.Box(light,new Vector3(0f,3.35f,apron+.18f),new Vector3(14.02f,.045f,.04f));
            for (int side=-1;side<=1;side+=2)
            {
                float x=3.6f*side;
                batch.Box(dark,new Vector3(side*6.92f,2.14f,apron-5.0f),new Vector3(.18f,2.9f,10.1f));
                batch.Box(blue,new Vector3(side*6.92f,2.04f,apron),new Vector3(.42f,2.68f,.4f));
                batch.Box(pale,new Vector3(side*6.67f,2.09f,apron+.22f),new Vector3(.075f,2.5f,.03f));
                for (int section=0;section<5;section++)
                {
                    float z=apron-.59f-section*1.91f;
                    batch.Box(light,new Vector3(x,3.79f,z),new Vector3(4.45f,.034f,.09f));
                    batch.Box(blue,new Vector3(side*6.81f,1.12f,z-.54f),new Vector3(.026f,.46f,1.47f));
                    batch.Box(metal,new Vector3(side*6.79f,1.46f,z-.54f),new Vector3(.022f,.065f,1.47f));
                }
            }
            float deck = anchors.blueLineup[0].position.y;
            batch.Box(metal,new Vector3(0f,deck+.007f,apron+.16f),new Vector3(13.48f,.014f,.09f));
            batch.Box(blue,new Vector3(0f,deck+.006f,apron+.43f),new Vector3(13.48f,.012f,.085f));
            batch.Save(PrematchArt);
            var title = new GameObject("Water Polo Superstars tunnel wordmark",typeof(TextMeshPro));
            title.transform.SetParent(tunnel.transform,false);
            title.transform.SetPositionAndRotation(new Vector3(0f,3.68f,apron+.177f),Quaternion.Euler(0f,180f,0f));
            var text = title.GetComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = "W A T E R   P O L O   S U P E R S T A R S";
            text.fontSize = 3.25f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(13.6f,.52f);
            text.color = new Color(.82f,.93f,1f);
        }

        static GameObject BuildLights(VenueIntroductionAnchors anchors)
        {
            var root = new GameObject("Ceremony light rig");
            root.transform.SetParent(anchors.transform,false);
            float z = anchors.blueEntranceRoute[1].position.z;
            for (int side=-1;side<=1;side+=2)
            {
                var source = new GameObject(side < 0 ? "West soft key" : "East soft key").AddComponent<Light>();
                source.transform.SetParent(root.transform,false);
                source.transform.position = new Vector3(6.4f*side,4.2f,z+6.5f);
                source.transform.LookAt(new Vector3(5.35f*side,1.89f,z-1.0f));
                source.type = LightType.Spot;
                source.color = side < 0 ? new Color(1f,.93f,.85f) : new Color(.84f,.93f,1f);
                source.intensity = 8.2f;
                source.spotAngle = 84f;
                source.innerSpotAngle = 60f;
                source.range = 22f;
                source.shadows = LightShadows.None;
            }
            root.SetActive(false);
            return root;
        }
    }
}
