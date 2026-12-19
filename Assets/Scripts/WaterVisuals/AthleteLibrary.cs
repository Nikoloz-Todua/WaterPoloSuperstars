using System;
using System.Collections.Generic;
using UnityEngine;
using ToduStudios.WaterPolo.Hub;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    // Only the approved fallback is a hard dependency. Entries are addresses, never owned players.
    public sealed class AthleteLibrary : ScriptableObject
    {
        public const string Baseline = "WPS_Athlete_002";
        [Serializable]
        public struct Entry
        {
            public string id, resource;
            public float height;
            public bool ready;
        }
        [Serializable]
        public struct Binding
        {
            public string key, appearance;
        }

        public GameObject fallback;
        public Entry[] entries;
        public Binding[] showcase;
        public bool developmentRoster = true;
        public int maxBodyShapes = 68;
        static AthleteLibrary current;
        public static AthleteLibrary Current => current ? current : current = Resources.Load<AthleteLibrary>("AthleteLibraryIndex");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLibrary() => current = null;

        public int Count => entries.Length;
        public int IndexOf(string id)
        {
            for (int i = 1; i < entries.Length; i++)
                if (entries[i].ready && entries[i].id == id) return i;
            return 0;
        }

        public GameObject Resolve(int index)
        {
            if (index <= 0 || index >= Count || !entries[index].ready || string.IsNullOrEmpty(entries[index].resource))
                return fallback;
            var prefab = Resources.Load<GameObject>(entries[index].resource);
            return prefab && prefab.TryGetComponent<Animator>(out var actor) && actor.avatar &&
                actor.avatar.isHuman && actor.avatar.isValid && prefab.TryGetComponent<AthleteStudioKit>(out _) &&
                prefab.TryGetComponent<AthletePoseCorrectives>(out var fit) && fit.Body &&
                fit.Body.sharedMesh && fit.Body.sharedMesh.blendShapeCount <= maxBodyShapes &&
                prefab.TryGetComponent<AthleteLegPresentation>(out _) &&
                prefab.TryGetComponent<AthleteHandPresentation>(out var hands) && hands.RightBallGrip != null
                ? prefab : fallback;
        }

        internal string ForKey(string key)
        {
            if (key != null && key.StartsWith("Blue/catalog/", StringComparison.Ordinal))
                key = key.Substring("Blue/catalog/".Length);
            if (developmentRoster && (Application.isEditor || Debug.isDebugBuild))
                foreach (var binding in showcase)
                    if (binding.key == key) return entries[IndexOf(binding.appearance)].id;
            return Baseline;
        }

        // Resolve against the same ordering as HubMatchBridge before the presentation cast is copied.
        internal string Starter(SwimmerIdentity slot)
        {
            var app = HubApplication.Instance;
            if (!app || app.Progression == null || !developmentRoster || !(Application.isEditor || Debug.isDebugBuild))
                return Baseline;
            var snapshot = app.Progression.Snapshot;
            var lineup = snapshot.activeMatch?.lineup;
#if UNITY_EDITOR || DEBUG
            if (app.PreviewPlan != null) lineup = snapshot.lineup;
#endif
            if (lineup == null) return Baseline;
            if (slot.Team != PrototypeTeam.Blue) return ForKey(slot.PlayerId);
            int place = slot.IsFieldPlayer ? 1+(int)slot.FieldPosition : 0;
            return place < lineup.Count ? ForKey(lineup[place]) : Baseline;
        }

        // Preserve scene references, the animation driver and the actual bone Transform objects.
        // The Editor importer validates the hierarchy. Remap skin palettes even if FBX order differs.
        internal static void CopySurface(Transform template, Transform target, bool rest)
        {
            var nodes = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var node in target.GetComponentsInChildren<Transform>(true))
                if (node != target) nodes.Add(node.name, node);
            if (rest)
            {
                foreach (var bone in template.GetComponentsInChildren<Transform>(true))
                {
                    if (bone == template) continue;
                    var live = nodes[bone.name];
                    live.SetLocalPositionAndRotation(bone.localPosition, bone.localRotation);
                    live.localScale = bone.localScale;
                }
            }
            foreach (var source in template.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var live = nodes[source.name].GetComponent<SkinnedMeshRenderer>();
                var bones = source.bones;
                for (int i = 0; i < bones.Length; i++) bones[i] = nodes[bones[i].name];
                live.sharedMesh = source.sharedMesh;
                live.bones = bones;
                live.rootBone = source.rootBone ? nodes[source.rootBone.name] : null;
                live.localBounds = source.localBounds;
                if (source.name == "AthleteBody") live.sharedMaterials = source.sharedMaterials;
                for (int i = 0; i < source.sharedMesh.blendShapeCount; i++)
                    live.SetBlendShapeWeight(i, source.GetBlendShapeWeight(i));
            }
        }

        // Used only while creating a detached reserve or exchange copy. No motor or gameplay objects.
        internal readonly struct CopySource : IDisposable
        {
            readonly GameObject staging;
            internal readonly RiggedSwimmerVisual Visual;
            internal CopySource(RiggedSwimmerVisual original, string key, int number)
            {
                Visual = original;
                staging = null;
                if (key == null || !Current || !original.LibraryRoster) return;
                var id = Current.ForKey(key);
                if (id == original.AppearanceId) return;
                staging = new GameObject("Reserve appearance source");
                var actor = Instantiate(Current.Resolve(Current.IndexOf(id)), staging.transform);
                actor.transform.SetLocalPositionAndRotation(original.transform.localPosition, original.transform.localRotation);
                actor.transform.localScale = original.transform.localScale;
                Visual = actor.AddComponent<RiggedSwimmerVisual>();
                Visual.alignmentRoot = staging.transform;
                Visual.deckWalk = original.deckWalk;
                actor.GetComponent<AthleteStudioKit>().BindMatch(original.identity.Team, !original.identity.IsFieldPlayer, number);
            }
            public void Dispose()
            {
                if (!staging) return;
                staging.SetActive(false);
                Destroy(staging);
            }
        }
    }
}
