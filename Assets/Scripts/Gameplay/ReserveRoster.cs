using System;
using System.Collections.Generic;
using System.Linq;
using ToduStudios.WaterPolo.Hub;

namespace ToduStudios.WaterPolo
{
    /// <summary>Immutable match presentation data. Collection ownership and active eligibility live upstream.</summary>
    public sealed class ReserveRosterMember
    {
        internal ReserveRosterMember(PrototypeTeam team, int cap, bool goalkeeper,
            AthleteDefinition definition, OwnedAthlete owned, int placeholderSlot, string stableId = null)
        {
            Team = team;
            CapNumber = cap;
            Goalkeeper = goalkeeper;
            CollectionDefinitionId = definition?.id;
            MatchAthleteId = stableId ?? (definition != null ? $"{team}/catalog/{definition.id}" :
                $"{team}/guest/{(goalkeeper ? "gk" : "field")}/{placeholderSlot}");
            Name = definition?.name ?? (goalkeeper ? "Reserve goalkeeper" : $"Reserve #{cap}");
            Position = definition?.role ?? (goalkeeper ? "Goalkeeper" : "Field player");
            Overall = definition?.Overall(owned?.level ?? 1);
            IsOwned = owned != null;
        }

        public string MatchAthleteId { get; }
        public string CollectionDefinitionId { get; }
        public PrototypeTeam Team { get; }
        public int CapNumber { get; }
        public bool Goalkeeper { get; }
        public string Name { get; }
        public string Position { get; }
        public int? Overall { get; }
        public bool IsOwned { get; }
        public bool IsTemporary => CollectionDefinitionId == null;
    }

    internal static class ReserveRoster
    {
        internal static ReserveRosterMember[] Resolve(PrototypeRoster roster, MatchRules rules, PrototypeTeam team,
            int fieldCount, int keeperCount, int capacity)
        {
            var starters = roster.Members.Where(p => p.Team == team).ToArray();
            var activeIds = starters.Select(p => p.CollectionDefinitionId).ToHashSet();
            var caps = starters.Select(p => p.CapNumber).ToHashSet();
            var candidates = rules.SeatedReserveCandidates(team).ToArray();
            // Protect the caps of actual match candidates, including candidates beyond the configured chair count.
            foreach (var player in candidates) caps.Add(player.Cap);
            var snapshot = HubApplication.Instance?.Progression?.Snapshot;
            bool collectionTeam = snapshot?.activeMatch != null &&
                starters.Any(p => snapshot.activeMatch.lineup.Contains(p.CollectionDefinitionId));
            var result = new List<ReserveRosterMember>(capacity);
            Fill(true, keeperCount - rules.ConsumeReserveSeats(team, AthleteRole.Goalkeeper, caps));
            Fill(false, fieldCount - rules.ConsumeReserveSeats(team, AthleteRole.FieldPlayer, caps));
            return result.ToArray();

            void Fill(bool goalkeeper, int requested)
            {
                int left = Math.Min(requested, capacity - result.Count);
                foreach (var player in candidates)
                {
                    if (left <= 0) break;
                    if (player.Definition.goalkeeper != goalkeeper || !activeIds.Add(player.Definition.id)) continue;
                    var owned = collectionTeam ? snapshot.collection.Find(o => o.playerId == player.Definition.id) : null;
                    result.Add(new ReserveRosterMember(team, player.Cap, goalkeeper, player.Definition, owned, 0));
                    left--;
                }
                int guest = 0;
                for (int cap = 2; cap <= 63 && left > 0; cap++)
                {
                    if (!caps.Add(cap)) continue;
                    result.Add(new ReserveRosterMember(team, cap, goalkeeper, null, null, ++guest));
                    left--;
                }
            }
        }
    }
}
