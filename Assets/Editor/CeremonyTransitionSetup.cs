using System;
using System.IO;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static class CeremonyTransitionSetup
    {
        [MenuItem("Tools/Water Polo/Match UX/Set Up Ceremonial Interactions and Aquatic Transitions")]
        public static void Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=OlympicArenaSetup.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved production arena in Edit Mode.");
            var avatar=AssetDatabase.LoadAllAssetsAtPath(AnimatedAthleteImport.Root+"/Models/WaterPoloAthlete.fbx")
                .OfType<Avatar>().Single(a=>a.isValid && a.isHuman);
            foreach(string path in Directory.GetFiles("Assets/Resources/CeremonialMotion","*.fbx"))
                ImportMotion(path.Replace(Path.DirectorySeparatorChar,'/'),avatar);

            var intro=Object.FindAnyObjectByType<PreMatchPresentation>();
            var settings=new SerializedObject(intro);
            var list=(PrematchShotList)settings.FindProperty("shotList").objectReferenceValue;
            if(list==null) throw new InvalidOperationException("Install the existing cinematic presentation first.");
            var enabled=settings.FindProperty("physicalCeremony");
            if(!enabled.boolValue)
            {
                enabled.boolValue=true;
                settings.FindProperty("exchangeSeconds").floatValue=5.8f;
                var affected=new[]{PreMatchStage.TeamWalkout,PreMatchStage.CaptainExchange,PreMatchStage.CaptainGreetings};
                list.shots=list.shots.Where(s=>!affected.Contains(s.stage)).Concat(PrematchShotList.CeremonialInteractions()).ToArray();
                EditorUtility.SetDirty(list);
                AssetDatabase.SaveAssetIfDirty(list);
            }
            var aquatic=settings.FindProperty("poolEntryEnabled");
            if(!aquatic.boolValue)
            {
                var venue=AssetDatabase.LoadAssetAtPath<ChampionshipVenueLayout>(
                    "Assets/Arena/ChampionshipRebuild/Settings/ChampionshipVenue.asset");
                var pool=Object.FindAnyObjectByType<PoolBounds>();
                var water=Object.FindAnyObjectByType<ArenaQualityController>().water.waterSurface.bounds;
                if(venue==null || pool==null || Mathf.Abs(water.center.y-pool.Waterline)>.03f ||
                    Mathf.Abs(water.size.z-venue.basinLength)>.1f)
                    throw new InvalidOperationException("The saved water mesh and venue rules must agree before adding entry sites.");
                aquatic.boolValue=true;
                settings.FindProperty("entryPool").objectReferenceValue=pool;
                settings.FindProperty("entryEffects").objectReferenceValue=Object.FindAnyObjectByType<WaterInteractionEffects>();
                settings.FindProperty("entryEdge").floatValue=water.min.z;
                settings.FindProperty("entryDeck").floatValue=pool.Waterline+venue.deckHeight;
                settings.FindProperty("entryDepth").floatValue=venue.waterDepth;
                settings.FindProperty("entryFreestyle").objectReferenceValue=ExistingStroke("WaterPoloFreestyle");
                settings.FindProperty("entryEggbeater").objectReferenceValue=ExistingStroke("WaterPoloEggbeater");
                list.shots=list.shots.Concat(PrematchShotList.AquaticTransitions()).ToArray();
                EditorUtility.SetDirty(list);
                AssetDatabase.SaveAssetIfDirty(list);
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static AnimationClip ExistingStroke(string name) => AssetDatabase.LoadAllAssetsAtPath(
            AuthenticAthleteMotionSetup.Root+"/"+name+".fbx").OfType<AnimationClip>()
            .Single(clip=>clip.humanMotion && !clip.name.StartsWith("__preview__",StringComparison.Ordinal));

        static void ImportMotion(string path,Avatar avatar)
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if(importer.animationType==ModelImporterAnimationType.Human && importer.sourceAvatar==avatar) return;
            importer.animationType=ModelImporterAnimationType.Human;
            importer.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar=avatar;
            importer.importAnimation=true;
            importer.preserveHierarchy=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips)
            {
                clip.name=Path.GetFileNameWithoutExtension(path);
                clip.loopTime=false;
                clip.lockRootHeightY=true;
                clip.lockRootPositionXZ=true;
                clip.lockRootRotation=true;
                clip.keepOriginalPositionY=true;
                clip.keepOriginalPositionXZ=true;
                clip.keepOriginalOrientation=true;
            }
            importer.clipAnimations=clips;
            importer.SaveAndReimport();
        }
    }
}
