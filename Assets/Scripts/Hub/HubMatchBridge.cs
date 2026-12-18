using System.Linq;
using UnityEngine;

namespace ToduStudios.WaterPolo.Hub
{
    /// <summary>Observes the existing phase authority. Direct scene tests never initialize hub progress.</summary>
    public sealed class HubMatchBridge : MonoBehaviour
    {
        PrototypeMatch match;string sessionId,mode,divisionId;bool completed;
        public static bool Active=>HubApplication.Instance!=null&&HubApplication.Instance.Progression!=null;
        void Start()
        {
            if(!Active){enabled=false;return;}
            match=GetComponent<PrototypeMatch>();if(match.IsPractice){enabled=false;return;}var p=HubApplication.Instance.Progression.Snapshot;
#if UNITY_EDITOR || DEBUG
            if(HubApplication.Instance.PreviewPlan!=null)
            {
                BindLineup(p.lineup);
                enabled=false;
                return;
            }
#endif
            if(p.activeMatch==null){enabled=false;return;}sessionId=p.activeMatch.id;mode=p.activeMatch.mode;divisionId=p.activeMatch.divisionId;
            BindLineup(p.activeMatch.lineup);
            match.Changed+=Observe;match.NewMatch+=Restarted;Observe();
        }
        void BindLineup(System.Collections.Generic.IReadOnlyList<string> lineup)
        {
            var roster=FindAnyObjectByType<PrototypeRoster>();var blue=roster.Members.Where(x=>x.Team==PrototypeTeam.Blue).OrderBy(x=>x.IsFieldPlayer?1:0).ThenBy(x=>(int)x.FieldPosition).ToArray();
            for(int i=0;i<blue.Length&&i<lineup.Count;i++)blue[i].SetCollectionDefinition(lineup[i]);
            match.SprintOff?.SetTeamPreference(HubApplication.Instance.Progression.OpeningSprinterId);
            match.RefreshOpeningLineup();
            foreach(var tactics in FindObjectsByType<PrototypeTeamTactics>())if(tactics.Team==PrototypeTeam.Blue)tactics.SetDefense(HubApplication.Instance.Progression.Snapshot.tactics=="Press"?DefenseStrategy.Press:DefenseStrategy.Zone);
        }
        void Restarted()
        {
            var service=HubApplication.Instance.Progression;
            string message;bool ok=mode=="division"?service.BeginDivisionMatch(divisionId,out message):service.BeginMatch(mode,out message);
            if(ok){sessionId=service.Snapshot.activeMatch.id;completed=false;PrematchVariantSelection.BeginNewMatch(mode=="division" && service.Snapshot.activeMatch.round==service.Divisions.matchLimit);}else Debug.LogError(message);
        }
        void Observe()
        {
            if(!completed&&match.Phase==MatchPhase.FullTime)TrySaveResult();
        }
        public bool TrySaveResult()
        {
            if(completed)return true;
            if(match==null||match.Phase!=MatchPhase.FullTime)return false;
            if(HubApplication.Instance.Progression.CompleteMatch(sessionId,match.BlueScore,match.WhiteScore,out var message))completed=true;
            else Debug.LogWarning(message);
            return completed;
        }
        void OnDestroy(){if(match!=null){match.Changed-=Observe;match.NewMatch-=Restarted;}}
    }
}
