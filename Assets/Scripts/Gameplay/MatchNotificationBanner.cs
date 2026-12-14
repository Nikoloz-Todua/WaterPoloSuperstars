using TMPro;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>One presentation slot for authoritative events. No rule decisions, clocks or queued stale events.</summary>
    [DisallowMultipleComponent]
    public sealed class MatchNotificationBanner : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private MatchMenuController menus;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title, context;
        [SerializeField] private UnityEngine.UI.Graphic accent;
        private MatchPhase phase;
        private int blue,white,quarter,priority;
        private float until;
        private bool centre, boundary;
        private bool restartPrompt;
        private SwimmerIdentity lastPromptTaker;
        private int lastPromptSeconds = -1;
        private MatchPhase lastPromptPhase;
        private SwimmerIdentity openingBlue, openingWhite;
        private static readonly Color Cyan=new Color(0.22f,0.85f,1f),Gold=new Color(1f,0.78f,0.3f);
        public string Title=>title.text;
        private void OnEnable()
        {
            blue=match.BlueScore;white=match.WhiteScore;quarter=match.Clock.Quarter;phase=match.Phase;
            match.Changed+=Changed;match.NewMatch+=Clear;match.Rules.Decided+=Decision;
        }
        private void OnDisable(){match.Changed-=Changed;match.NewMatch-=Clear;match.Rules.Decided-=Decision;group.alpha=0f;}
        private void Clear(){until=0f;priority=0;centre=boundary=restartPrompt=false;lastPromptTaker=null;blue=white=0;quarter=1;group.alpha=0f;title.text=context.text="";}
        private void Show(string heading,string detail,Color color,int importance,float duration,bool force=false)
        {
            if(!force && match.PresentationTime<until && importance<priority)return;
            title.text=heading;context.text=detail;accent.color=title.color=color;
            priority=importance;until=match.PresentationTime+duration;
        }
        private void Changed()
        {
            var next=match.Phase;
            if(match.BlueScore>blue || match.WhiteScore>white)
            {
                bool scoredBlue=match.BlueScore>blue;
                Show("GOAL",$"{(scoredBlue?"BLUE":"WHITE")}  •  {match.BlueScore} : {match.WhiteScore}",scoredBlue?Cyan:Gold,100,2.5f,true);
            }
            else if(next!=phase)
            {
                if(next==MatchPhase.SprintSetup)Show($"QUARTER {match.Clock.Quarter}","Wait for the starting whistle",Cyan,75,30f,true);
                else if(next==MatchPhase.SprintRace)Show("SPRINT FOR THE BALL","Automatic swim  •  Hold SHIFT / SPRINT to accelerate",Gold,75,30f,true);
                else if(match.IsCentreRestart)
                {
                    centre=true;bool human=match.CentreTaker!=null && match.CentreTaker.Team==PrototypeTeam.Blue;
                    Show("CENTER RESTART",next==MatchPhase.CentreRestartSetup?"Wait for the referee":human?"B / PASS to resume play":"WHITE  •  Center pass",Cyan,75,3f,true);
                }
                else if(next==MatchPhase.FreeThrowReady && match.Rules.BoundaryRestart is BoundaryRestartAward restart)
                {
                    bool human=match.Rules.Taker != null &&
                        match.Rules.Taker.GetComponent<BallInteractionInput>()?.isActiveAndEnabled == true;
                    Show(restart.Caption,$"{restart.Team.ToString().ToUpperInvariant()}  /  {(human?"PASS to restart":"Ready to restart")}",Cyan,85,3f,true);
                }
                else if(next==MatchPhase.TurnoverRestart)Show("SHOT CLOCK VIOLATION","Possession awarded by the referee",Gold,85,2.8f,true);
                else if(next==MatchPhase.QuarterBreak)Show("PERIOD END",$"Quarter {quarter} complete",Gold,100,3f,true);
                else if(next==MatchPhase.HalfTime)Show("HALFTIME","Teams change ends when you continue",Gold,100,3f,true);
                else if(next==MatchPhase.FullTime)Show("FULL TIME",$"BLUE {match.BlueScore} : {match.WhiteScore} WHITE",Gold,100,4f,true);
                else if(next==MatchPhase.Playing)
                {
                    if(phase==MatchPhase.SprintRace)Show("PLAY ON","Swim, switch or play the ball",Cyan,35,.9f,true);
                    if(centre || boundary){until=match.PresentationTime+0.2f;centre=boundary=false;}
                    if(match.Clock.Quarter!=quarter || phase==MatchPhase.PreMatch)
                        Show($"QUARTER {match.Clock.Quarter}","Neutral ball  •  Swim for possession",Cyan,30,1.8f,true);
                }
            }
            blue=match.BlueScore;white=match.WhiteScore;quarter=match.Clock.Quarter;phase=next;
        }
        private void Decision(RefereeEvent e)
        {
            string player=e.Player!=null?$"{e.Player.Team.ToString().ToUpperInvariant()} #{e.Player.CapNumber}":"";
            switch(e.Decision)
            {
                case RefereeDecision.Penalty:Show("PENALTY",e.Player?.ActiveExclusion?.Permanent == true
                    ? $"{player}  •  PF {e.Player.PersonalFouls}  •  Out for the match"
                    : $"{e.AwardedTeam.ToString().ToUpperInvariant()}  •  Await referee whistle",Gold,90,3.8f);break;
                case RefereeDecision.Exclusion:Show("EXCLUSION",player+
                    (e.Player.PermanentlyRemoved?$"  •  PF {e.Player.PersonalFouls}  •  Out for the match":$"  •  PF {e.Player.PersonalFouls}  •  {Mathf.CeilToInt(e.Player.ExclusionRemaining)} live seconds"),Gold,80,3.4f);break;
                case RefereeDecision.BallOut:
                    if(match.Rules.BoundaryRestart is BoundaryRestartAward restart)
                    {
                        boundary=true;
                        Show(restart.Caption,$"{restart.Team.ToString().ToUpperInvariant()}  /  BALL OUT",Gold,85,3f,true);
                    }
                    break;
                case RefereeDecision.Ordinary:
                case RefereeDecision.FreeThrow:Show("FREE THROW",$"{e.AwardedTeam.ToString().ToUpperInvariant()}  •  Put the ball in play",Cyan,60,2.8f);break;
                case RefereeDecision.NeutralThrow:Show("NEUTRAL THROW","Ball returns to halfway",Cyan,85,2.1f,true);break;
                case RefereeDecision.Reentry:Show("RE-ENTRY",player+"  •  Back in play",Cyan,20,1.7f);break;
                case RefereeDecision.PenaltyWarning:Show("PENALTY POSITION",player+"  •  Move clear",Gold,95,1.4f,true);break;
                case RefereeDecision.PenaltyRetake:Show("PENALTY RETAKE",player+"  •  Early encroachment",Gold,95,2f,true);break;
                case RefereeDecision.RestartDelay:Show("DELAY",e.AwardedTeam.ToString().ToUpperInvariant()+"  •  Free throw",Gold,95,1.7f,true);break;
            }
        }
        private void Update()
        {
            if(menus.Visible || match.GoalPresentationActive || match.IsPreMatchPresentation){group.alpha=0f;return;}
            var rules = match.Rules;
            if (match.Phase == MatchPhase.SprintSetup)
            {
                var blueSprinter = match.SprintOff.Sprinter(PrototypeTeam.Blue);
                var whiteSprinter = match.SprintOff.Sprinter(PrototypeTeam.White);
                if (openingBlue != blueSprinter || openingWhite != whiteSprinter || !context.text.Contains("WHITE"))
                {
                    openingBlue = blueSprinter;
                    openingWhite = whiteSprinter;
                    context.text = $"BLUE  {rules.OpeningAthleteCaption(blueSprinter)}   •   WHITE  {rules.OpeningAthleteCaption(whiteSprinter)}";
                }
            }
            var taker = rules.Taker;
            bool activeRestart = rules.HumanRestart && match.Phase != MatchPhase.PenaltyFlight;
            if (activeRestart)
            {
                int seconds = Mathf.CeilToInt(rules.RestartSecondsLeft);
                if (!restartPrompt || lastPromptTaker != taker || seconds != lastPromptSeconds || lastPromptPhase != match.Phase)
                {
                    string heading = rules.IsPenalty ? "PENALTY" : rules.BoundaryRestart?.Caption ?? "FREE THROW";
                    string instruction = rules.IsPenalty ? rules.ShotInstruction(taker) :
                        rules.WaitingForCornerClearance ? "CLEAR THE GOAL AREA" :
                        match.Phase == MatchPhase.FreeThrowSetup ? "MOVING TO THE MARK" : rules.ShotInstruction(taker);
                    Show(heading, seconds > 0 ? $"#{taker.CapNumber}   •   {instruction}   •   {seconds}" :
                        $"#{taker.CapNumber}   •   {instruction}", rules.IsPenalty ? Gold : Cyan, 90, .3f, true);
                    lastPromptTaker = taker;
                    lastPromptSeconds = seconds;
                    lastPromptPhase = match.Phase;
                }
            }
            else if (restartPrompt && (match.IsPlaying || match.Phase == MatchPhase.PenaltyFlight))
                until = match.PresentationTime;
            restartPrompt = activeRestart;
            string limit = match.IsPlaying ? rules.RestartShotRestriction : "";
            if (limit.Length > 0 && context.text != limit)
                Show("RESTART IN PLAY", limit, Cyan, 30, 1.2f);
            bool show=!menus.Visible && (match.PresentationTime<until || centre && match.IsCentreRestart || boundary && match.Rules.BoundaryRestart.HasValue);
            show |= restartPrompt;
            group.alpha=Mathf.MoveTowards(group.alpha,show?1f:0f,Time.unscaledDeltaTime/(show?0.12f:0.2f));
        }
    }
}
