using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>One stable choice for a single created match. Scene reloads reuse it.</summary>
    public sealed class PrematchPresentationPlan
    {
        public readonly PrematchVariantId VariantId;
        public readonly int Seed;
        public readonly bool Forced;
        public readonly bool Recorded;
        public PrematchVariant Definition => PrematchVariantCatalog.Get(VariantId);
        public string VariantKey => Definition.key;
        public string DisplayName => Definition.displayName;

        internal PrematchPresentationPlan(PrematchVariantId variant, int seed, bool forced, bool recorded)
        {
            VariantId = variant;
            Seed = seed;
            Forced = forced;
            Recorded = recorded;
        }
    }

    /// <summary>
    /// Seeded shuffle rotation over the four cinematic directions. Presentation-only state
    /// lives in PlayerPrefs, never in the progression profile. Direct arena play and development
    /// previews never consume the ordinary rotation.
    /// </summary>
    public static class PrematchVariantSelection
    {
        public const string StorageKey = "ToduStudios.WaterPolo.Prematch.v1";
        const int RecentLimit = 6;
        // Restore the shuffle only when alternative films are approved.
        static readonly bool RotationEnabled = false;
        static PrematchPresentationPlan pending;

        [Serializable] sealed class State
        {
            public int version = 1;
            public string cycle = "";
            public int index;
            public int last = -1;
            public string recent = "";
            public int seed = 11235813;
        }

        public static bool HasPending => pending != null;
        public static PrematchPresentationPlan Pending => pending;

        /// <summary>Called once when a match is created. Ordinary play uses the approved production default.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => pending = null;

        public static PrematchPresentationPlan BeginNewMatch(bool decidingFixture = false)
        {
            pending = Create(true, decidingFixture);
            return pending;
        }

        /// <summary>The plan for the running presentation. Reused across internal scene reloads.</summary>
        public static PrematchPresentationPlan ForPresentation() => pending ??= Create(false);

        /// <summary>Verification and development previews only.</summary>
        public static void ClearPending() => pending = null;

        /// <summary>Development tooling: forget the rotation without touching player progression.</summary>
        public static void ResetHistory()
        {
            PlayerPrefs.DeleteKey(StorageKey);
            PlayerPrefs.Save();
            pending = null;
        }

        static PrematchPresentationPlan Create(bool record, bool decidingFixture = false)
        {
            int? forced = PrematchVariantOverride.RequestedVariant;
            int seeded = PrematchVariantOverride.RequestedSeed;
            if (forced.HasValue && PrematchVariantCatalog.Contains(forced.Value))
            {
                // A forced preview is fully reproducible and leaves ordinary history untouched.
                return new PrematchPresentationPlan((PrematchVariantId)forced.Value,
                    seeded >= 0 ? seeded : 4871, true, false);
            }

            if (!RotationEnabled)
                return new PrematchPresentationPlan(PrematchVariantId.GrandOpening,
                    seeded >= 0 ? seeded : 4871, false, false);

            var state = LoadState();
            int shuffle = NextSeed(state);
            int seed = seeded >= 0 ? seeded : shuffle;
            var cycle = ParseCycle(state.cycle);
            var recent = ParseList(state.recent);
            if (cycle == null || state.index < 0 || state.index >= cycle.Length ||
                cycle[state.index] == state.last || (state.index > 0 && cycle[state.index - 1] != state.last))
            {
                cycle = BuildCycle(new[] { state.last }, shuffle);
                state.index = 0;
            }
            // Promote only an unused member of the bag. Never steal from the next cycle.
            int premium = (int)PrematchVariantId.ChampionshipAtmosphere;
            int position = Array.IndexOf(cycle, premium, state.index);
            if (decidingFixture && position > state.index && state.last != premium)
                (cycle[position], cycle[state.index]) = (cycle[state.index], cycle[position]);
            int variant = cycle[state.index];
            state.index++;
            if (state.index >= cycle.Length)
            {
                // The next cycle starts immediately; BuildCycle avoids a boundary repeat.
                var last = new List<int>(recent) { variant };
                cycle = BuildCycle(last.ToArray(), Mix(shuffle, state.index + 7));
                state.index = 0;
            }
            state.cycle = string.Join(",", cycle);
            state.last = variant;
            recent.Add(variant);
            while (recent.Count > RecentLimit) recent.RemoveAt(0);
            state.recent = string.Join(",", recent);
            if (record)
            {
                state.version = 1;
                SaveState(state);
            }
            return new PrematchPresentationPlan((PrematchVariantId)variant, seed, false, record);
        }

        /// <summary>Deterministic shuffle of all four variants, avoiding an immediate repeat.</summary>
        public static int[] BuildCycle(int[] recent, int seed)
        {
            var cycle = new int[PrematchVariantCatalog.Count];
            for (int i = 0; i < cycle.Length; i++) cycle[i] = i;
            var rng = new System.Random(seed);
            for (int i = cycle.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cycle[i], cycle[j]) = (cycle[j], cycle[i]);
            }
            int last = recent != null && recent.Length > 0 ? recent[recent.Length - 1] : -1;
            if (cycle[0] == last && cycle.Length > 1)
            {
                int swap = 1 + rng.Next(cycle.Length - 1);
                (cycle[0], cycle[swap]) = (cycle[swap], cycle[0]);
            }
            return cycle;
        }

        /// <summary>Recent variants, oldest first, for documentation and the future Studio.</summary>
        public static int[] Recent()
        {
            var state = LoadState();
            return ParseList(state.recent).ToArray();
        }

        public static string Describe()
        {
            var state = LoadState();
            var plan = pending;
            var text = new System.Text.StringBuilder();
            text.Append("Prematch variant state — ").Append(VariantLabel(state.last)).AppendLine();
            text.Append("Cycle: ").Append(string.IsNullOrEmpty(state.cycle) ? "(new)" : state.cycle)
                .Append(" at index ").Append(state.index).AppendLine();
            text.Append("Recent: ").Append(string.IsNullOrEmpty(state.recent) ? "(none)" : state.recent).AppendLine();
            text.Append("Seed counter: ").Append(state.seed).AppendLine();
            var forced = PrematchVariantOverride.RequestedVariant;
            text.Append("Development override: ").Append(forced.HasValue ? VariantLabel(forced.Value) : "Grand Opening (production default)").AppendLine();
            int seeded = PrematchVariantOverride.RequestedSeed;
            text.Append("Seed override: ").Append(seeded >= 0 ? seeded.ToString(CultureInfo.InvariantCulture) : "(none)").AppendLine();
            if (plan != null)
                text.Append("Current match: ").Append(plan.DisplayName).Append(" seed ").Append(plan.Seed)
                    .Append(plan.Forced ? " (forced, history untouched)" : plan.Recorded ? " (recorded)" : " (direct play)");
            return text.ToString();
        }

        static string VariantLabel(int id) =>
            PrematchVariantCatalog.Contains(id) ? PrematchVariantCatalog.Get(id).displayName : "(none)";

        static State LoadState()
        {
            var state = new State();
            try
            {
                string json = PlayerPrefs.GetString(StorageKey, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var loaded = new State { version = 0 };
                    JsonUtility.FromJsonOverwrite(json, loaded);
                    if (loaded.version == 1) state = loaded;
                }
            }
            catch (ArgumentException) { state = new State(); }
            if (state.seed == 0 || string.IsNullOrEmpty(state.cycle)) state.seed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            if (!PrematchVariantCatalog.Contains(state.last)) state.last = -1;
            return state;
        }

        static void SaveState(State state)
        {
            PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        static int NextSeed(State state)
        {
            state.seed = Mix(state.seed, 1);
            return state.seed;
        }

        static int Mix(int value, int salt)
        {
            unchecked
            {
                uint hash = (uint)value * 1664525u + 1013904223u + (uint)salt * 2246822519u;
                hash ^= hash >> 15;
                hash *= 2246822519u;
                hash ^= hash >> 13;
                return (int)(hash & 0x7fffffff);
            }
        }

        static List<int> ParseList(string value)
        {
            var list = new List<int>();
            if (string.IsNullOrEmpty(value)) return list;
            foreach (var part in value.Split(','))
                if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) &&
                    PrematchVariantCatalog.Contains(id))
                    list.Add(id);
            return list;
        }

        static int[] ParseCycle(string value)
        {
            var parsed = ParseList(value);
            if (parsed.Count != PrematchVariantCatalog.Count) return null;
            var seen = new bool[PrematchVariantCatalog.Count];
            foreach (var id in parsed)
            {
                if (seen[id]) return null;
                seen[id] = true;
            }
            return parsed.ToArray();
        }
    }

    /// <summary>
    /// Development-only variant preview. EditorPrefs keeps the override out of player builds
    /// and away from the player's saved progression.
    /// </summary>
    public static class PrematchVariantOverride
    {
        public const string VariantKey = "WaterPolo.Prematch.VariantOverride";
        public const string SeedKey = "WaterPolo.Prematch.SeedOverride";

#if UNITY_EDITOR
        public static int? RequestedVariant
        {
            get
            {
                string value = UnityEditor.EditorPrefs.GetString(VariantKey, "");
                return int.TryParse(value, out var id) && PrematchVariantCatalog.Contains(id) ? id : null;
            }
        }

        public static int RequestedSeed
        {
            get
            {
                string value = UnityEditor.EditorPrefs.GetString(SeedKey, "");
                return int.TryParse(value, out var seed) ? seed : -1;
            }
        }

        public static void Force(int? variant)
        {
            if (variant.HasValue && PrematchVariantCatalog.Contains(variant.Value))
                UnityEditor.EditorPrefs.SetString(VariantKey, variant.Value.ToString(CultureInfo.InvariantCulture));
            else UnityEditor.EditorPrefs.DeleteKey(VariantKey);
        }

        public static void SetSeed(int seed)
        {
            if (seed >= 0) UnityEditor.EditorPrefs.SetString(SeedKey, seed.ToString(CultureInfo.InvariantCulture));
            else UnityEditor.EditorPrefs.DeleteKey(SeedKey);
        }
#else
        public static int? RequestedVariant => null;
        public static int RequestedSeed => -1;
#endif
    }
}
