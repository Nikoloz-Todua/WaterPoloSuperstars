using System;
using UnityEngine;
using ToduStudios.WaterPolo.Hub;

namespace ToduStudios.WaterPolo
{
    [Serializable]
    public sealed class PrematchTeamIdentity
    {
        public string displayName;
        public Sprite crest;
        public Color accent;
        public string emblem;
        public AudioClip chantClip;

        public PrematchTeamIdentity(string displayName, Color accent, string emblem)
        {
            this.displayName = displayName;
            this.accent = accent;
            this.emblem = emblem;
        }

        internal static string FixtureLabel()
        {
            var progression = HubApplication.Instance?.Progression;
            var session = progression?.Snapshot.activeMatch;
            if (session == null) return string.Empty;
            if (session.mode == "training") return "TRAINING";
            if (session.mode != "division" || progression.Divisions == null) return string.Empty;
            int index = progression.Divisions.Index(session.divisionId);
            if (index < 0) return string.Empty;
            string competition = progression.Divisions.divisions[index].title;
            return session.round > 0 ? $"{competition}   /   MATCH {session.round}" : competition;
        }

        internal static int CastingSeed()
        {
#if UNITY_EDITOR
            int labSeed = UnityEditor.SessionState.GetInt("WaterPolo.30K3A.CastingSeed", -1);
            if (labSeed >= 0) return labSeed;
#endif
            var id = HubApplication.Instance?.Progression?.Snapshot.activeMatch?.id;
            if (string.IsNullOrEmpty(id)) return 0;
            int hash = 17;
            foreach (char c in id) hash = unchecked(hash * 31 + c);
            return hash & int.MaxValue;
        }
    }
}
