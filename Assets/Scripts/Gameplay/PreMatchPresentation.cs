using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    public enum PreMatchStage
    {
        ArenaIntro, TeamWalkout, FormalLineup, CaptainExchange, PresentationHold, TeamRoster,
        TeamHuddle, MatchStartTransition, Complete, CaptainGreetings, PoolEntry, VerticalThrust, Warmup,
        WaterHuddle, HumanFormation, OpponentFormation, TeamApplause
    }

    /// <summary>Pause-aware ceremony timeline. PrototypeMatch grants and completes the stoppage.</summary>
    [DefaultExecutionOrder(315), DisallowMultipleComponent]
    public sealed partial class PreMatchPresentation : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PrototypeRoster roster;
        [SerializeField] private VenueIntroductionAnchors anchors;
        [SerializeField] private RefereeVisual[] referees;
        [SerializeField] private PoolsideCoaches coaches;
        [SerializeField] private PrematchShotList shotList;
        [SerializeField] private PrematchMatchup matchup;
        [SerializeField] private GameObject ceremonyLights;
        [SerializeField] private Material deckContactMaterial;
        [SerializeField] private bool physicalCeremony;
        [SerializeField] private CeremonyGreetingStyle greetingStyle=CeremonyGreetingStyle.FullSportsmanship;
        [SerializeField, Min(6f)] private float greetingsSeconds=13f;
        [SerializeField] private bool poolEntryEnabled;
        [SerializeField] private PoolBounds entryPool;
        [SerializeField] private WaterInteractionEffects entryEffects;
        [SerializeField] private AnimationClip entryFreestyle, entryEggbeater;
        internal AnimationClip ExchangeSwim => entryFreestyle;
        internal AnimationClip ExchangeTread => entryEggbeater;
        [SerializeField] private float entryEdge, entryDeck, entryDepth;
        [SerializeField, Min(7f)] private float entrySeconds=8.2f;
        [SerializeField, Range(2,6)] private int practiceBallsPerTeam=5;
        [SerializeField, Range(8f,25f)] private float warmupSeconds=19f;
        [SerializeField] private bool inWaterHuddles=true;
        [SerializeField] private PrematchTeamIdentity blueTeam = new("BLUE", new Color(.27f,.78f,1f), "B");
        [SerializeField] private PrematchTeamIdentity whiteTeam = new("WHITE", new Color(.90f,.94f,1f), "W");
        [SerializeField] private bool useRefinedDeckWalking = true;
        [SerializeField] private Material bluePennant, whitePennant;
        [SerializeField] private GameObject overlay, lineups;
        [SerializeField] private TMP_Text title, subtitle, blueLines, whiteLines;
        [SerializeField] private RectTransform progress;
        [SerializeField, Min(.5f)] private float arenaSeconds=2.3f, walkoutSeconds=5.4f, lineupSeconds=2.1f,
            exchangeSeconds=2.6f, holdSeconds=2.2f, rosterSeconds=3.8f, huddleSeconds=3.3f, transitionSeconds=1.2f;
        private Camera lens;
        private GameplayCamera gameplay;
        private PrematchCast cast;
        private PrematchWarmup warmup;
        private const float HuddleWideSeconds=1.65f;
        internal bool ReserveSeatsReady => Stage is not (PreMatchStage.ArenaIntro or PreMatchStage.Complete);
        public int WarmupAthletes => Stage == PreMatchStage.Warmup ? cast?.Count ?? 0 : 0;
        private PrematchHuddles huddles;
        private PrematchFormationCards formation;
        private InputAction next, skip;
        private CanvasGroup[] liveHud;
        private float[] previousAlpha;
        private bool[] previousRaycasts;
        private bool hidden;
        private TMP_Text deckCaption;
        private string previousCaption;
        private Renderer[] liveModels;
        private bool[] previousModelHidden;
        private float started, stageStarted, acceptAfter;
        private Vector3 stageCentre, fromEye;
        private Quaternion fromRotation;
        private float fromFov;
        private float originalNear, lastPresented, shotChangedAt;
        private int castingSeed;
        private PrematchShot currentShot;
        private PrototypeTeam human, opponent;
        private PrematchCast.Athlete humanEntrance, opponentEntrance;
        private PrematchDeckShadows deckShadows;
        private BroadcastCameraSnapshot opening;
        private PrematchPresentationPlan plan;
        private PrematchVariant variant;
        [SerializeField] private ChampionshipBroadcastSettings championshipBroadcast=new();
        private ChampionshipBroadcastSequence broadcastSequence;
        private ChampionshipBroadcastGraphics broadcastGraphics;
        private MatchAtmosphere broadcastAtmosphere;
        private float broadcastTimeOffset;
        private bool IsBroadcast=>variant?.id==PrematchVariantId.GrandOpening && anchors.championshipEntrance!=null;
        internal bool ShowBroadcastCradle=>IsBroadcast && Stage==PreMatchStage.ArenaIntro;

        public PreMatchStage Stage { get; private set; }=PreMatchStage.Complete;
        public bool Active => Stage!=PreMatchStage.Complete;
        public int CastCount => cast?.Count ?? 0;
        public int PennantTransfers => cast?.PennantTransfers ?? 0;
        public int Greetings => cast?.Greetings ?? 0;
        public int ExpectedMovingGreetings => cast?.ExpectedGreetings ?? 0;
        public int AttemptedMovingGreetings => cast?.AttemptedGreetings ?? 0;
        public int MovingGreetings => cast?.MovingGreetings ?? 0;
        public int PoolEntryContacts => cast?.Aquatic?.EntryContacts ?? 0;
        public int ReserveEntryContacts => 0;
        public bool FeaturedWaterContact => cast?.Aquatic?.FocusEntryContact == true;
        public string AquaticPhase => cast?.Aquatic?.FocusPhase.ToString();
        public string CurrentSequence => variant?.key ?? shotList?.SequenceId;
        public string CurrentShotId => currentShot?.id;
        public string CurrentShot => Stage==PreMatchStage.Warmup ? warmup?.View : currentShot?.name;
        public string CurrentVariantId => variant?.key;
        public string CurrentVariantName => variant?.displayName;
        public int PresentationSeed => plan?.Seed ?? 0;
        public bool VariantForced => plan?.Forced == true;
        public PrematchVariant PresentationVariant => variant;
        public bool OfficialCollected => cast?.Gallery?.Collected==true;
        public int VisibleCards => formation?.VisibleCount ?? 0;
        public int PracticeBallCount => warmup?.ActiveBalls ?? 0;
        public int WarmupPasses => warmup?.Passes ?? 0;
        public int WarmupCatches => warmup?.Catches ?? 0;
        public int ReserveWarmupPasses => 0;
        public int ReserveWarmupCatches => 0;
        public int WarmupShots => warmup?.Shots ?? 0;
        public int WarmupSaves => warmup?.Saves ?? 0;
        public int WarmupFakes => warmup?.Fakes ?? 0;
        public SwimmerIdentity FeaturedEntrancePlayer => IsBroadcast&&Stage==PreMatchStage.TeamWalkout?broadcastSequence?.Featured(StageElapsed)?.Identity:humanEntrance?.Identity;
        public SwimmerIdentity FeaturedLineupPlayer => Stage==PreMatchStage.FormalLineup ? cast?.Captain(human).Identity : null;
        public SwimmerIdentity Captain(PrototypeTeam side) => cast?.Captain(side).Identity;
        public SwimmerIdentity Goalkeeper(PrototypeTeam side) => cast?.Goalkeeper(side).Identity;
        public float StageElapsed => Active ? DirectorTime-stageStarted : 0;
        private float DirectorTime
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                if(studio!=null) return studio.Time;
#endif
                return match.PresentationTime;
            }
        }
        private bool Previewing
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                return studio!=null;
#else
                return false;
#endif
            }
        }

        private void CreateCast()
        {
            cast=new PrematchCast(roster,anchors,referees,bluePennant,whitePennant,useRefinedDeckWalking,castingSeed,human,
                shotList!=null,physicalCeremony,greetingStyle,IsBroadcast?championshipBroadcast:null);
            cast.OfficialLeads=variant.OfficialLeads;
            cast.Gallery=new PrematchGallery(cast.PresentationRoot,anchors,blueTeam,whiteTeam,title.font,
                roster.Members[0].Interaction.Ball,(anchors.blueLineup[6].position+anchors.whiteLineup[6].position)*.5f,variant.OfficialLeads);
            if(poolEntryEnabled) cast.SetUpAquatic(human,entryPool,entryEffects,entryFreestyle,entryEggbeater,
                entryDeck,entryDepth);
            humanEntrance = cast.Featured(human, castingSeed);
            opponentEntrance = cast.Featured(opponent, castingSeed ^ 1);
            stageCentre=cast.Centre;
            if(IsBroadcast)broadcastSequence=new ChampionshipBroadcastSequence(championshipBroadcast,cast,anchors,match,entryPool,lens,
                human,opponent,Team(human),Team(opponent),roster.Members[0].Interaction.Ball,castingSeed,title.font);
        }
        internal bool CanBegin => overlay!=null && PrematchCast.Ready(roster,anchors);

        private void Awake()
        {
            gameplay=match.GameplayView;
            lens=gameplay.GetComponent<Camera>();
            match.AttachPreMatch(this);
            next=new InputAction("Next presentation stage",InputActionType.Button,"<Keyboard>/enter");
            next.AddBinding("<Gamepad>/buttonSouth");
            skip=new InputAction("Skip pre-match presentation",InputActionType.Button,"<Keyboard>/backspace");
            skip.AddBinding("<Gamepad>/buttonEast");
        }

        private void OnEnable()
        {
            next.Enable();
            skip.Enable();
            match.Changed+=OnMatchChanged;
            match.PauseChanged+=OnPaused;
        }

        private void Start()
        {
            if (!match.IsPreMatchPresentation) return;
            try
            {
                human = match.Selection.HumanTeam;
                opponent = human == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
                // One stable cinematic direction per created match. The presentation seed is
                // isolated from gameplay randomness and reused by the Studio.
#if UNITY_EDITOR || DEBUG
                plan=Hub.HubApplication.Instance?.PreviewPlan;
#endif
                plan ??= PrematchVariantSelection.ForPresentation();
                variant = plan.Definition;
                castingSeed = plan.Seed;
                Debug.Log($"Prematch presentation: {variant.displayName} [{variant.key}] seed {plan.Seed}" +
                    (plan.Forced ? " (development preview)" : ""));
                CreateCast();
                if (deckContactMaterial != null) deckShadows = new PrematchDeckShadows(transform, deckContactMaterial);
                matchup?.Bind(Team(human), Team(opponent), PrematchTeamIdentity.FixtureLabel());
                stageCentre=cast.Centre;
                blueLines.text=RosterText(cast.Blue);
                whiteLines.text=RosterText(cast.White);
                CacheHud();
                HideHud();
                HideLiveModels();
                deckCaption=anchors.crest!=null?anchors.crest.teamCaption:null;
                if(deckCaption!=null)
                {
                    previousCaption=deckCaption.text;
                    if (anchors.championshipEntrance != null)
                    {
                        var identity = Team(human);
                        anchors.crest.Present(human, identity.crest);
                        string athleteName = humanEntrance.DisplayName;
                        deckCaption.text = string.IsNullOrWhiteSpace(athleteName)
                            ? identity.displayName + "  /  STARTING SEVEN"
                            : identity.displayName + "  /  " + athleteName.ToUpperInvariant();
                    }
                    else deckCaption.text="OPENING CEREMONY";
                }
                gameplay.CinematicOverride=true;
                originalNear=lens.nearClipPlane;
                if (shotList != null) lens.nearClipPlane=.065f;
                opening=gameplay.GetOpeningPresentationPose();
                lens.transform.SetPositionAndRotation(opening.position,opening.rotation);
                lens.fieldOfView=opening.fieldOfView;
#if UNITY_EDITOR || DEBUG
                if(Hub.HubApplication.Instance?.PreviewPlan!=null)
                {
                    studio=new StudioSession(this);
                    matchup?.Bind(Team(human),Team(opponent),string.Empty);
                }
#endif
                if(IsBroadcast)
                {
                    broadcastGraphics=new ChampionshipBroadcastGraphics((RectTransform)overlay.transform,title.font,Team(human),Team(opponent),
                        Previewing?"FINAL":PrematchTeamIdentity.FixtureLabel(),Previewing);
                    broadcastAtmosphere=FindAnyObjectByType<MatchAtmosphere>();
                    foreach(var control in overlay.GetComponentsInChildren<RectTransform>(true))
                    {
                        if(control.name=="NextHint")
                        {control.anchorMin=control.anchorMax=new Vector2(0,1);control.anchoredPosition=new Vector2(167,-56);}
                        else if(control.name=="ProgressTrack")
                        {control.anchorMin=control.anchorMax=new Vector2(0,1);control.anchoredPosition=new Vector2(190,-91);}
                    }
                }
                started=DirectorTime;
                lastPresented=started;
                if(IsBroadcast)coaches?.PlacePoolside();else coaches?.BeginCeremony();
                Enter(PreMatchStage.ArenaIntro);
#if UNITY_EDITOR || DEBUG
                studio?.Build();
#endif
            }
            catch (Exception exception)
            {
                Debug.LogException(exception,this);
                Clear();
#if UNITY_EDITOR || DEBUG
                if(Hub.HubApplication.Instance?.PreviewPlan!=null)
                {
                    Hub.HubApplication.Instance.LeavePreview(false);
                    return;
                }
#endif
                match.FinishPreMatch(this);
            }
        }

        private void OnDisable()
        {
            next.Disable();
            skip.Disable();
            match.Changed-=OnMatchChanged;
            match.PauseChanged-=OnPaused;
            Clear();
        }

        private void OnDestroy() {next?.Dispose();skip?.Dispose();}
        private void OnMatchChanged() {if(Active&&!match.IsPreMatchPresentation) Clear();}
        private void OnPaused(bool paused)
        {
            if(Active&&overlay!=null)overlay.SetActive(!paused);
            formation?.SetVisible(!paused);
            huddles?.Pause(paused);
            UpdateBroadcastAudio(paused);
        }

        private void CacheHud()
        {
            var siblings=overlay.transform.parent;
            liveHud=new CanvasGroup[siblings.childCount-1];
            previousAlpha=new float[liveHud.Length];
            previousRaycasts=new bool[liveHud.Length];
            int index=0;
            for(int i=0;i<siblings.childCount;i++)
            {
                var child=siblings.GetChild(i);
                if(child==overlay.transform)continue;
                if(!child.TryGetComponent<CanvasGroup>(out var group)) group=child.gameObject.AddComponent<CanvasGroup>();
                liveHud[index++]=group;
            }
        }

        private void HideHud()
        {
            if(hidden || liveHud==null)return;
            hidden=true;
            for(int i=0;i<liveHud.Length;i++)
            {
                var group=liveHud[i];
                previousAlpha[i]=group.alpha;
                previousRaycasts[i]=group.blocksRaycasts;
                group.alpha=0;
                group.blocksRaycasts=false;
            }
        }

        private void HideLiveModels()
        {
            var models=new System.Collections.Generic.List<Renderer>();
            foreach(var athlete in roster.Members) models.AddRange(athlete.GetComponentsInChildren<Renderer>(true));
            foreach(var official in referees) if(official!=null)models.AddRange(official.GetComponentsInChildren<Renderer>(true));
            var ball=roster.Members[0].Interaction.Ball;
            models.AddRange(ball.GetComponentsInChildren<Renderer>(true));
            liveModels=models.ToArray();
            previousModelHidden=new bool[liveModels.Length];
            for(int i=0;i<liveModels.Length;i++)
            {
                previousModelHidden[i]=liveModels[i].forceRenderingOff;
                liveModels[i].forceRenderingOff=true;
            }
        }

        private void Clear()
        {
            if (Active && coaches != null) coaches.PlacePoolside();
            if (Active && entryEffects != null) entryEffects.EndCeremonyEffects();
            if (ceremonyLights != null) ceremonyLights.SetActive(false);
            matchup?.ResetPlate();
            broadcastGraphics?.Dispose();broadcastGraphics=null;broadcastSequence?.Dispose();broadcastSequence=null;
            broadcastAtmosphere?.PresentCrowd(1f,false);broadcastAtmosphere=null;
            currentShot=null;
            warmup?.Dispose();
            warmup=null;
            huddles?.Dispose();
            huddles=null;
            formation?.Dispose();
            formation=null;
            Stage=PreMatchStage.Complete;
            if(overlay!=null)overlay.SetActive(false);
            if(hidden)
            {
                hidden=false;
                for(int i=0;i<liveHud.Length;i++)
                {
                    var group=liveHud[i];
                    if(group==null)continue;
                    group.alpha=previousAlpha[i];
                    group.blocksRaycasts=previousRaycasts[i];
                }
                if(gameplay!=null)gameplay.CinematicOverride=false;
                if(lens!=null && originalNear>0f)lens.nearClipPlane=originalNear;
            }
            if(liveModels!=null)
            {
                for(int i=0;i<liveModels.Length;i++)
                    if(liveModels[i]!=null)liveModels[i].forceRenderingOff=previousModelHidden[i];
                liveModels=null;
            }
            if(deckCaption!=null) deckCaption.text=previousCaption;
            deckCaption=null;
            cast?.Dispose();
            cast=null;
            deckShadows?.Dispose();
            deckShadows=null;
            humanEntrance=opponentEntrance=null;
        }

        private void Finish()
        {
            Clear();
            match.FinishPreMatch(this);
        }

        public void Advance()
        {
            if(!Previewing && Active && !match.IsPaused && DirectorTime>=acceptAfter) EnterNext();
        }

        public void SkipAll()
        {
            if(!Previewing && Active && !match.IsPaused) Finish();
        }

        private void EnterNext()
        {
            if(Stage==PreMatchStage.MatchStartTransition) Finish();
            else if(Stage==PreMatchStage.FormalLineup && IsBroadcast) Enter(PreMatchStage.CaptainExchange);
            else if(Stage==PreMatchStage.FormalLineup && shotList?.Compact==true) Enter(PreMatchStage.TeamApplause);
            else if(Stage==PreMatchStage.TeamApplause) Enter(PreMatchStage.CaptainExchange);
            else if(Stage==PreMatchStage.CaptainExchange && physicalCeremony && greetingStyle==CeremonyGreetingStyle.FullSportsmanship)
                Enter(PreMatchStage.CaptainGreetings);
            else if(Stage==PreMatchStage.CaptainExchange && shotList?.Compact == true && cast?.Aquatic!=null)
                Enter(PreMatchStage.PoolEntry);
            else if(Stage==PreMatchStage.CaptainGreetings)
                Enter(cast?.Aquatic!=null?PreMatchStage.PoolEntry:PreMatchStage.PresentationHold);
            else if(Stage==PreMatchStage.TeamRoster && cast?.Aquatic!=null) Enter(PreMatchStage.PoolEntry);
            else if(Stage==PreMatchStage.PoolEntry && cast?.Aquatic!=null)
                Enter(variant.HasWarmup && StageElapsed>=cast.Aquatic.TransitSeconds+cast.Aquatic.EntryReadyAt ? PreMatchStage.Warmup : PreMatchStage.HumanFormation);
            else if(Stage==PreMatchStage.Warmup)
                Enter(inWaterHuddles && !IsBroadcast ? PreMatchStage.WaterHuddle : PreMatchStage.HumanFormation);
            else if(Stage==PreMatchStage.WaterHuddle) Enter(PreMatchStage.HumanFormation);
            else if(Stage==PreMatchStage.HumanFormation) Enter(PreMatchStage.OpponentFormation);
            else if(Stage==PreMatchStage.OpponentFormation || Stage==PreMatchStage.VerticalThrust) Enter(PreMatchStage.MatchStartTransition);
            else if(Stage==PreMatchStage.TeamRoster && shotList!=null) Enter(PreMatchStage.MatchStartTransition);
            else Enter(Stage+1);
        }

        private PrematchTeamIdentity Team(PrototypeTeam side) => side == PrototypeTeam.Blue ? blueTeam : whiteTeam;

        private void Enter(PreMatchStage value)
        {
            if(IsBroadcast)
            {
                if(value==PreMatchStage.ArenaIntro)broadcastTimeOffset=0;
                else if(Stage is PreMatchStage.CaptainExchange or PreMatchStage.CaptainGreetings)
                    broadcastTimeOffset+=Mathf.Min(StageElapsed,Duration)*(championshipBroadcast.ceremonySpeed-1f);
            }
            if(Stage==PreMatchStage.Warmup)
            {
                warmup?.Dispose();
                warmup=null;
            }
            if(Stage==PreMatchStage.WaterHuddle)
            {
                huddles?.Dispose();
                huddles=null;
            }
            if(Stage==PreMatchStage.OpponentFormation && value!=PreMatchStage.HumanFormation)
            {
                formation?.Dispose();
                formation=null;
            }
            if(value==PreMatchStage.Warmup)
            {
                warmup=PrematchWarmup.Create(cast, match, roster.Members[0].Interaction.Ball, practiceBallsPerTeam,
                    castingSeed, variant);
                if(warmup==null){Enter(PreMatchStage.HumanFormation);return;}
            }
            if(value==PreMatchStage.WaterHuddle)
                huddles=new PrematchHuddles(cast,blueTeam,whiteTeam,(int)human);
            if(value==PreMatchStage.HumanFormation || value==PreMatchStage.OpponentFormation)
            {
                formation??=new PrematchFormationCards((RectTransform)overlay.transform,title.font,cast.StartingLine(human).Count);
                var side=value==PreMatchStage.HumanFormation?human:opponent;
                formation.Bind(cast,match,side,Team(side));
            }
            Stage=value;
            stageStarted=DirectorTime;
            acceptAfter=stageStarted+.22f;
            fromEye=lens.transform.position;
            fromRotation=lens.transform.rotation;
            fromFov=lens.fieldOfView;
            overlay.SetActive(true);
            currentShot=null;
            lineups.SetActive(value==PreMatchStage.TeamRoster);
            if (shotList != null)
                title.transform.parent.gameObject.SetActive(value == PreMatchStage.TeamRoster || value == PreMatchStage.CaptainExchange);
            if(IsBroadcast)title.transform.parent.gameObject.SetActive(false);
            if (ceremonyLights != null) ceremonyLights.SetActive(value != PreMatchStage.MatchStartTransition);
            switch(value)
            {
                case PreMatchStage.ArenaIntro: SetTitle("CHAMPIONSHIP NIGHT","BLUE  /  WHITE"); break;
                case PreMatchStage.TeamWalkout: SetTitle("TEAM ENTRANCE","BLUE  /  WHITE"); break;
                case PreMatchStage.FormalLineup: SetTitle("FORMAL LINEUP","TEAMS AND MATCH OFFICIALS"); break;
                case PreMatchStage.CaptainExchange:
                    SetTitle("PENNANT EXCHANGE",$"{Team(human).displayName} #{Captain(human).CapNumber}     {Team(opponent).displayName} #{Captain(opponent).CapNumber}");
                    break;
                case PreMatchStage.TeamApplause: SetTitle("TEAM APPLAUSE",""); break;
                case PreMatchStage.CaptainGreetings: SetTitle("SPORTSMANSHIP",""); break;
                case PreMatchStage.PoolEntry: SetTitle("POOL ENTRY",""); break;
                case PreMatchStage.Warmup: SetTitle("WARM-UP",""); break;
                case PreMatchStage.WaterHuddle: SetTitle("",""); break;
                case PreMatchStage.PresentationHold: SetTitle("MATCH CEREMONY",""); break;
                case PreMatchStage.TeamRoster: SetTitle("STARTING LINEUPS",""); break;
                case PreMatchStage.TeamHuddle: SetTitle("FINAL PREPARATION","TEAM HUDDLES"); break;
                default: SetTitle("OPENING SPRINT",""); break;
            }
        }

        private void SetTitle(string heading,string detail)
        {
            title.text=heading;
            subtitle.text=detail;
            subtitle.enabled=detail.Length>0;
        }

        private static string RosterText(System.Collections.Generic.IReadOnlyList<PrematchCast.Athlete> players)
        {
            var text=new System.Text.StringBuilder();
            foreach(var athlete in players)
            {
                if(text.Length>0)text.AppendLine();
                var p=athlete.Identity;
                string role=p.IsFieldPlayer?RoleName(p.FieldPosition):"Goalkeeper";
                text.Append("<color=#91D5EB>#").Append(p.CapNumber.ToString("00")).Append("</color>   ");
                text.Append(string.IsNullOrWhiteSpace(athlete.DisplayName)?role:athlete.DisplayName);
                if(athlete.Captain)text.Append("  <color=#F3CD80>C</color>");
                else if(!p.IsFieldPlayer && !string.IsNullOrWhiteSpace(athlete.DisplayName))text.Append("  <color=#F3CD80>GK</color>");
            }
            return text.ToString();
        }

        private static string RoleName(FieldPositionRole role)=>role switch
        {
            FieldPositionRole.CentreForward=>"Centre forward",
            FieldPositionRole.CentreBack=>"Centre back",
            FieldPositionRole.LeftWing=>"Left wing",
            FieldPositionRole.RightWing=>"Right wing",
            FieldPositionRole.LeftFlat=>"Left flat",
            _=>"Right flat"
        };

        private float Duration=>Seconds(Stage);
        internal float Seconds(PreMatchStage stage)=>stage switch
        {
            PreMatchStage.ArenaIntro when IsBroadcast=>championshipBroadcast.overviewSeconds,
            PreMatchStage.TeamWalkout when IsBroadcast=>championshipBroadcast.homeWalkoutSeconds+championshipBroadcast.awayWalkoutSeconds,
            PreMatchStage.FormalLineup when IsBroadcast=>championshipBroadcast.lineupSeconds,
            PreMatchStage.TeamApplause when IsBroadcast=>0f,
            PreMatchStage.CaptainExchange when IsBroadcast=>Mathf.Min(exchangeSeconds,4.65f)/championshipBroadcast.ceremonySpeed,
            PreMatchStage.CaptainGreetings when IsBroadcast=>Mathf.Min(greetingsSeconds,7.45f)/championshipBroadcast.ceremonySpeed,
            PreMatchStage.Warmup when IsBroadcast=>championshipBroadcast.warmupSeconds,
            PreMatchStage.ArenaIntro=>variant!=null?variant.arenaSeconds:arenaSeconds,
            PreMatchStage.TeamWalkout=>Mathf.Min(9.35f,walkoutSeconds),
            PreMatchStage.FormalLineup=>variant?.LineupSeconds ?? lineupSeconds,
            PreMatchStage.CaptainExchange=>Mathf.Min(exchangeSeconds,4.65f),
            PreMatchStage.TeamApplause=>2.55f,
            PreMatchStage.CaptainGreetings=>Mathf.Min(greetingsSeconds,7.45f),
            PreMatchStage.PoolEntry=>Mathf.Max(Mathf.Min(entrySeconds,7.35f),cast?.Aquatic?.EntryReadyAt ?? 0f)+
                (cast?.Aquatic?.PlannedTransit ?? 0f),
            PreMatchStage.Warmup=>variant!=null?variant.warmupSeconds:warmupSeconds,
            PreMatchStage.WaterHuddle=>huddles.Duration,
            PreMatchStage.HumanFormation or PreMatchStage.OpponentFormation=>variant.FormationSeconds,
            PreMatchStage.VerticalThrust=>2.85f,
            PreMatchStage.PresentationHold=>holdSeconds,
            PreMatchStage.TeamRoster=>rosterSeconds,
            PreMatchStage.TeamHuddle=>huddleSeconds,
            _=>transitionSeconds
        };

        private void LateUpdate()
        {
            if (!Active || match.IsPaused) return;
#if UNITY_EDITOR || DEBUG
            if(studio!=null) { studio.Tick();return; }
#endif
            if(skip.WasPressedThisFrame()){SkipAll();return;}
            if(next.WasPressedThisFrame() && match.PresentationTime>=acceptAfter)EnterNext();
            else if(StageElapsed>=Duration)
            {
                float excess=StageElapsed-Duration;
                if(IsBroadcast)SamplePresentation();
                EnterNext();
                if(IsBroadcast && Active)stageStarted-=excess;
            }
            if (!Active) return;
            SamplePresentation();
        }

        private void SamplePresentation(bool draw=true)
        {
            float t=Mathf.Clamp01(StageElapsed/Duration);
            int stageIndex = shotList!=null && Stage==PreMatchStage.MatchStartTransition ? (int)Stage-1 : (int)Stage;
            bool crossover=physicalCeremony && greetingStyle==CeremonyGreetingStyle.FullSportsmanship;
            if(Stage==PreMatchStage.CaptainGreetings) stageIndex=4;
            else if(crossover && stageIndex>=4) stageIndex++;
            int stages=shotList!=null ? (crossover?8:7) : 8;
            if(cast.Aquatic!=null)
            {
                int poolIndex=shotList?.Compact==true && crossover?6:crossover?5:6;
                stageIndex=Stage switch
                {
                    PreMatchStage.TeamApplause=>3,
                    PreMatchStage.CaptainExchange when shotList?.Compact==true=>4,
                    PreMatchStage.CaptainGreetings when shotList?.Compact==true=>5,
                    PreMatchStage.PoolEntry or PreMatchStage.VerticalThrust=>poolIndex,
                    PreMatchStage.Warmup=>poolIndex+1,
                    PreMatchStage.WaterHuddle=>poolIndex+2,
                    PreMatchStage.HumanFormation=>poolIndex+(!variant.HasWarmup?1:inWaterHuddles?3:2),
                    PreMatchStage.OpponentFormation=>poolIndex+(!variant.HasWarmup?2:inWaterHuddles?4:3),
                    PreMatchStage.MatchStartTransition=>poolIndex+(!variant.HasWarmup?3:inWaterHuddles?5:4),
                    _=>stageIndex
                };
                stages=poolIndex+(!variant.HasWarmup?4:inWaterHuddles?6:5);
            }
            progress.localScale=new Vector3((stageIndex+t)/stages,1f,1f);
            float time=DirectorTime;
            float delta=Mathf.Clamp(time-lastPresented,0f,.075f);
            entryEffects?.SetCeremonyTime(time);
            float localScale=IsBroadcast && Stage is PreMatchStage.CaptainExchange or PreMatchStage.CaptainGreetings?championshipBroadcast.ceremonySpeed:1f;
            float localElapsed=Mathf.Min(StageElapsed,Duration)*localScale;
            float localTimeline=time-started+broadcastTimeOffset+(localScale-1f)*localElapsed/localScale;
            if(broadcastSequence?.Sample(Stage,StageElapsed,time-started,delta)!=true)
                cast.Show(Stage,t,localTimeline,shotList!=null,localElapsed,delta*localScale,variant!=null?variant.behaviorBias:0);
            if(IsBroadcast && Stage==PreMatchStage.FormalLineup)broadcastSequence.SampleLineup(StageElapsed);
            if(Stage==PreMatchStage.Warmup)
            {
                warmup.Sample(StageElapsed, localTimeline, delta);
                coaches?.PresentWarmup(StageElapsed,warmup.Observe(0),warmup.Observe(1));
            }
            else if(Stage==PreMatchStage.WaterHuddle)
            {
                huddles.Sample(StageElapsed,localTimeline,delta);
                coaches?.PresentWarmup(0f,huddles.Center(0),huddles.Center(1));
                string chant=huddles.CurrentChant;
                title.transform.parent.gameObject.SetActive(chant!=null);
                if(chant!=null && title.text!=chant) SetTitle(chant,"");
            }
            else if(Stage==PreMatchStage.HumanFormation || Stage==PreMatchStage.OpponentFormation)
                coaches?.PresentWarmup(0f,entryPool.transform.position,entryPool.transform.position);
            else if(!IsBroadcast)coaches?.Present(Stage,t,StageElapsed);
            if (delta > 0f && entryEffects != null && Stage is PreMatchStage.PoolEntry or PreMatchStage.Warmup or PreMatchStage.WaterHuddle)
                entryEffects.SampleCeremony(cast, delta);
            if (!IsBroadcast && Stage==PreMatchStage.TeamWalkout && shotList?.Compact==true && castingSeed%3!=0)
            {
                var line=cast.StartingLine(human);
                coaches?.GreetStarter(human,line[1+(castingSeed%4)]);
            }
            if (draw && deckShadows != null)
            {
                deckShadows.Begin();
                if (Stage != PreMatchStage.ArenaIntro && Stage != PreMatchStage.MatchStartTransition &&
                    Stage != PreMatchStage.PoolEntry && Stage != PreMatchStage.VerticalThrust && Stage != PreMatchStage.Warmup &&
                    Stage != PreMatchStage.WaterHuddle && formation==null)
                {
                    cast.AddFootContacts(deckShadows);
                    coaches?.AddFootContacts(deckShadows);
                }
                deckShadows.Flush();
            }
            if (!FrameShot(t)) FrameCamera(t);
            if(draw) cast.EvaluateDeformation();
            broadcastSequence?.PresentOutfits(Stage,draw);
            matchup?.Present(!IsBroadcast && currentShot?.matchup == true, delta);
            broadcastGraphics?.Present(Stage,StageElapsed,Team(human),Team(opponent));
            if(IsBroadcast&&!Previewing)UpdateBroadcastAudio(false);
            lastPresented=time;
        }

        private void UpdateBroadcastAudio(bool paused)
        {
            if(broadcastAtmosphere==null)return;
            float t=StageElapsed;
            float Swell(float centre,float width)=>Mathf.Exp(-Mathf.Pow((t-centre)/width,2f));
            float gain=Stage==PreMatchStage.ArenaIntro?.75f+.19f*Swell(4f,1.1f)+.25f*Swell(8f,1.4f):
                Stage==PreMatchStage.FormalLineup?.77f+.19f*Swell(3.35f,.65f)+.14f*Swell(6.35f,.9f):.90f;
            broadcastAtmosphere.PresentCrowd(gain,paused);
        }

        private bool FrameShot(float stageProgress)
        {
            if(IsBroadcast && broadcastSequence!=null)
            {
                currentShot=variant.Select(Stage,stageProgress,out _);
                if(broadcastSequence.Frame(Stage,StageElapsed,stageProgress))return true;
            }
            if(Stage==PreMatchStage.WaterHuddle)
            {
                FrameHuddle();
                return true;
            }
            if(formation!=null)
            {
                formation.Present(lens,StageElapsed,Duration);
                return true;
            }
            if(Stage==PreMatchStage.Warmup && warmup!=null)
            {
                FrameWarmup();
                return true;
            }
            if(Stage==PreMatchStage.CaptainGreetings)
            {
                Vector3 pair=(cast.Captain(human).Root.position+cast.Captain(opponent).Root.position)*.5f;
                float sideScale=variant!=null?variant.crossoverSide:1f;
                float heightAdd=variant!=null?variant.crossoverHeight:0f;
                float backAdd=variant!=null?variant.crossoverBack:0f;
                float fovAdd=variant!=null?variant.crossoverFov:0f;
                Vector3 processionEye=stageCentre+new Vector3(Mathf.Lerp(-1.25f,1.25f,stageProgress)*sideScale,2.28f+heightAdd,7.95f+backAdd);
                Vector3 look=stageCentre+Vector3.up*1.13f;
                float processionFov=55f+fovAdd;
                if(stageProgress>.24f && stageProgress<.78f)
                {
                    float track=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.24f,.78f,stageProgress));
                    float facingSide=Vector3.Dot(cast.Captain(human).Root.forward,Vector3.right)>=0f?1f:-1f;
                    processionEye=stageProgress<.51f
                        ? pair+new Vector3(facingSide*Mathf.Lerp(3.85f,2.47f,track)*sideScale,2.0f+heightAdd,1.75f+backAdd)
                        : pair+new Vector3(facingSide*.85f*sideScale,4.05f+heightAdd,2.0f+backAdd);
                    look=pair+new Vector3(0,1.22f,0);
                    processionFov=46f+fovAdd;
                }
                lens.transform.SetPositionAndRotation(processionEye,Quaternion.LookRotation(look-processionEye));
                lens.fieldOfView=processionFov;
                return true;
            }
            if(Stage==PreMatchStage.PoolEntry && cast.Aquatic!=null)
            {
                FrameFacilityEntry();
                return true;
            }
            if (shotList == null && variant == null) return false;
            float local = 0f;
            PrematchShot shot = variant != null ? variant.Select(Stage, stageProgress, out local) : null;
            if (shot == null)
            {
                if (shotList == null) return false;
                shot = shotList.Select(Stage, stageProgress, out local);
            }
            if (shot == null) return false;
            var side = shot.subject == PrematchSubject.OpponentEntrance || shot.subject == PrematchSubject.OpponentCaptain ? opponent : human;
            float mirror = side == PrototypeTeam.Blue ? 1f : -1f;
            Vector3 anchor = shot.subject switch
            {
                PrematchSubject.HumanTunnel => (side == PrototypeTeam.Blue ? anchors.blueEntranceRoute : anchors.whiteEntranceRoute)[1].position,
                PrematchSubject.HumanEntrance => humanEntrance.Root.position,
                PrematchSubject.RearEntrance => humanEntrance.Root.position,
                PrematchSubject.MovingLine => cast.Captain(human).Root.position,
                PrematchSubject.OpponentEntrance => opponentEntrance.Root.position,
                PrematchSubject.HumanCaptain => cast.Captain(human).Root.position,
                PrematchSubject.HumanKeeper => cast.Goalkeeper(human).Root.position,
                PrematchSubject.Official => cast.OfficialFeet,
                PrematchSubject.OpponentCaptain => cast.Captain(opponent).Root.position,
                PrematchSubject.HumanCoach => coaches?.Actor(human)?.position ?? stageCentre,
                PrematchSubject.Lineup => stageCentre,
                PrematchSubject.BothEntrances => Vector3.Lerp(humanEntrance.Root.position,opponentEntrance.Root.position,.46f),
                PrematchSubject.CaptainPair => (cast.Captain(human).Root.position+cast.Captain(opponent).Root.position)*.5f,
                PrematchSubject.PoolEntryAthlete => cast.Aquatic?.Focus.position ?? stageCentre,
                _ => Vector3.zero
            };
            if(shot.subject==PrematchSubject.PoolEntryAthlete && entryPool!=null) anchor.y=entryPool.Waterline;
            if (shot.subject == PrematchSubject.Official || shot.subject == PrematchSubject.Venue || shot.subject == PrematchSubject.Lineup) mirror = 1f;
            if (shot != currentShot)
            {
                currentShot=shot;
                shotChangedAt=StageElapsed;
                fromEye=lens.transform.position;
                fromRotation=lens.transform.rotation;
                fromFov=lens.fieldOfView;
            }
            float ease=Mathf.SmoothStep(0f,1f,local);
            Vector3 Offset(Vector3 a, Vector3 b)
            {
                var offset=Vector3.Lerp(a,b,ease);
                offset.x*=mirror;
                return anchor+offset;
            }
            Vector3 eye=Offset(shot.eye,shot.eyeEnd), target=Offset(shot.target,shot.targetEnd);
            if (shot.subject == PrematchSubject.RearEntrance)
            {
                // Track the entrance axis. At the deck turn the next shot takes over.
                var route = human == PrototypeTeam.Blue ? anchors.blueEntranceRoute : anchors.whiteEntranceRoute;
                Vector3 forward = Vector3.ProjectOnPlane(route[2].position - route[1].position, Vector3.up).normalized;
                Quaternion entryFrame = Quaternion.LookRotation(forward);
                eye = anchor + entryFrame * (eye - anchor);
                target = anchor + entryFrame * (target - anchor);
            }
            if(shot.subject==PrematchSubject.BothEntrances)
                eye.z=Mathf.Max(eye.z,stageCentre.z-1.80f);
            Quaternion direction=Quaternion.LookRotation(target-eye);
            float blend=shot.dissolveSeconds<=0f ? 1f : Mathf.SmoothStep(0f,1f,(StageElapsed-shotChangedAt)/shot.dissolveSeconds);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(fromEye,eye,blend), Quaternion.Slerp(fromRotation,direction,blend));
            float fov = shot.fieldOfView;
            if (lens.aspect < 1.55f && shot.subject != PrematchSubject.Venue)
                fov += Mathf.Lerp(8f,0f,Mathf.InverseLerp(1.2f,1.55f,lens.aspect));
            lens.fieldOfView=Mathf.Lerp(fromFov,fov,blend);
            return true;
        }

        private void FrameHuddle()
        {
            float t=StageElapsed;
            var aquatic=cast.Aquatic;
            var field=aquatic.Venue;
            if(t<HuddleWideSeconds)
            {
                var center=field.FieldCenter;
                lens.transform.SetPositionAndRotation(center+Vector3.up*16.5f,Quaternion.LookRotation(Vector3.down,field.Across));
                lens.fieldOfView=66f;
                return;
            }
            int side=t>=huddles.CheerAt((int)opponent)+.43f ? (int)opponent : (int)human;
            Vector3 centerPoint=huddles.Center(side);
            float local=t-huddles.CheerAt(side);
            bool speaking=local<-.16f && local>-2.15f;
            var captain=huddles.Captain(side);
            Vector3 longitudinal=-field.Along*field.Half[side];
            Vector3 focus=speaking?Vector3.Lerp(centerPoint,captain.position,.65f):centerPoint;
            focus.y=aquatic.Waterline+.28f;
            var eye=speaking
                ? focus+captain.forward*3.35f+captain.right*1.32f+Vector3.up*1.37f
                : focus+aquatic.Heading(side)*5.08f+longitudinal*2.38f+Vector3.up*1.48f;
            FrameWater(eye,focus,speaking?48f:50f);
        }

        private void FrameWarmup()
        {
            var field=cast.Aquatic.Venue;
            Vector3 inside=cast.Aquatic.Heading((int)human);
            Vector3 midfield=-field.Along*field.Half[(int)human];
            float t=StageElapsed;
            if(!variant.HasSwimming && t<(warmup?.EstablishSeconds ?? 1.2f))
            {
                warmup.SetView("Both practice halves");
                var top=field.FieldCenter+Vector3.up*23.5f-inside*.26f;
                lens.transform.SetPositionAndRotation(top,Quaternion.LookRotation(Vector3.down,field.Across));
                lens.fieldOfView=68f;
                return;
            }
            if(warmup.OppositionEmphasis && t>variant.warmupSeconds*.84f)
            {
                warmup.SetView("Opposing warm-up");
                Vector3 anchor=warmup.OppositionShooter.position;
                anchor.y=entryPool.Waterline;
                FrameWater(anchor+inside*3.2f+midfield*2.2f+Vector3.up*1.55f,
                    Vector3.Lerp(anchor+Vector3.up*.45f,warmup.OppositionPoint,.45f),45f);
                return;
            }
            if(warmup.ShotInFlight || warmup.ShowingSave)
            {
                warmup.SetView("Keeper and incoming ball");
                Vector3 anchor=warmup.Keeper.position;
                anchor.y=entryPool.Waterline;
                var eye=anchor+inside*3.55f+midfield*1.78f+Vector3.up*1.40f;
                FrameWater(eye,Vector3.Lerp(anchor+Vector3.up*.50f,warmup.ShotPoint,.36f),47f);
                return;
            }
            if(warmup.RecentGoal is GoalMouth net)
            {
                warmup.SetView("Practice goalmouth");
                Vector3 look=Vector3.Lerp(net.transform.position+Vector3.up*.48f,warmup.RecentGoalBall,.30f);
                FrameWater(look-net.transform.forward*3.6f+field.Across*1.75f+Vector3.up*.78f,look,43f);
                return;
            }
            if(warmup.Shooter!=null)
            {
                warmup.SetView("Shooter on the ball");
                Vector3 anchor=warmup.Shooter.position;
                anchor.y=entryPool.Waterline;
                FrameWater(anchor+inside*2.8f-midfield*1.35f+Vector3.up*1.05f,anchor+Vector3.up*.50f,42f);
                return;
            }
            if(shotList?.Compact != true && t>10.48f && t<12.22f && coaches?.Actor(human) is Transform coach)
            {
                warmup.SetView("Coach instruction");
                Vector3 gaze=coach.position+Vector3.up*1.36f;
                FrameWater(gaze+coach.forward*2.92f+coach.right*.95f+Vector3.up*.06f,gaze,36f);
                return;
            }
            if(t>=PrematchWarmup.PassCameraAt && (t<6.6f || t>8.2f))
            {
                warmup.SetView("Collection and passing");
                Vector3 anchor=Vector3.Lerp(warmup.PassingAthlete.position,warmup.Receiver.position,.46f);
                anchor.y=entryPool.Waterline;
                FrameWater(anchor+midfield*4.25f+inside*.95f+Vector3.up*1.64f,anchor+Vector3.up*.30f,53f);
                return;
            }
            warmup.SetView("Water-level freestyle");
            Vector3 swimmer=warmup.FeaturedSwimmer.position;
            swimmer.y=entryPool.Waterline;
            FrameWater(swimmer+inside*2.9f+midfield*2.55f+Vector3.up*.90f,swimmer+Vector3.up*.21f,41f);
        }

        private void FrameWater(Vector3 eye,Vector3 look,float fov)
        {
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
            lens.fieldOfView=fov;
        }

        private void FrameFacilityEntry()
        {
            var aquatic=cast.Aquatic;
            var venue=aquatic.Venue;
            float homeTime=aquatic.EntryElapsed(StageElapsed,(int)human);
            float awayTime=aquatic.EntryElapsed(StageElapsed,(int)opponent);
            float later=Mathf.Min(homeTime,awayTime);
            if(aquatic.TransitSeconds>0f && StageElapsed<PrematchAquatic.TravelCut)
            {
                var departing=aquatic.Focus;
                var look=departing.position+Vector3.up*.92f;
                var departureEye=look+departing.forward*2.25f+venue.Along*4.25f+Vector3.up*1.45f;
                lens.transform.SetPositionAndRotation(departureEye,Quaternion.LookRotation(look-departureEye));
                lens.fieldOfView=51f;
                return;
            }
            if(later>=5.75f)
            {
                Vector3 water=venue.Water.center;
                // Frame the full basin from below the suspended centre display.
                Vector3 top=water+Vector3.up*(21f+variant.entryWideHeight)-venue.Inward[(int)human]*1.15f;
                lens.transform.SetPositionAndRotation(top,Quaternion.LookRotation(Vector3.down,venue.Across));
                lens.fieldOfView=73f;
                return;
            }
            bool rival=awayTime>=3.28f && awayTime<4.52f && (homeTime<2.50f || homeTime>=3.99f);
            float t=rival?awayTime:homeTime;
            var actor=rival?aquatic.OpponentFocus:aquatic.Focus;
            int side=(int)(rival?opponent:human);
            var inward=aquatic.Heading(side);
            var midfield=-venue.Along*venue.Half[side];
            Vector3 focus=actor.position;
            focus.y=entryPool.Waterline;
            Vector3 eye=t<0f
                ? focus+inward*3.7f+midfield*3.85f+Vector3.up*3.35f
                : focus+inward*2.95f+midfield*2.75f+Vector3.up*Mathf.Lerp(1.88f+variant.entryHeightOffset,1.05f+variant.entryHeightOffset,Mathf.InverseLerp(3.4f,6.3f,t));
            Vector3 target=focus+Vector3.up*(t<3.7f?1.29f:Mathf.Lerp(.72f,.08f,Mathf.InverseLerp(3.7f,5.7f,t)));
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            lens.fieldOfView=t<0f?54f:47f;
        }

        private void FrameCamera(float t)
        {
            Vector3 eye, look;
            float fov;
            if(Stage==PreMatchStage.ArenaIntro)
            {
                eye=opening.position+(opening.rotation*Vector3.forward)*t*2.2f;
                lens.transform.SetPositionAndRotation(eye,opening.rotation);
                lens.fieldOfView=opening.fieldOfView;
                return;
            }
            if(Stage==PreMatchStage.MatchStartTransition)
            {
                float blend=Mathf.SmoothStep(0,1,t);
                lens.transform.SetPositionAndRotation(Vector3.Lerp(fromEye,opening.position,blend),
                    Quaternion.Slerp(fromRotation,opening.rotation,blend));
                lens.fieldOfView=Mathf.Lerp(fromFov,opening.fieldOfView,blend);
                return;
            }

            switch(Stage)
            {
                case PreMatchStage.TeamWalkout:
                    eye=stageCentre+new Vector3(Mathf.Lerp(-1.8f,1.3f,t),3.9f,Mathf.Lerp(9.1f,7.3f,t));
                    look=stageCentre+new Vector3(0,1.25f,Mathf.Lerp(-5.9f,-.6f,t)); fov=55; break;
                case PreMatchStage.CaptainExchange:
                    eye=stageCentre+new Vector3(.78f-1.55f*t,1.8f,5.0f);
                    look=stageCentre+new Vector3(0,1.03f,.8f); fov=42; break;
                case PreMatchStage.TeamRoster:
                    eye=stageCentre+new Vector3(.9f-1.8f*t,3.12f,11.6f);
                    look=stageCentre+Vector3.up*.80f; fov=49; break;
                case PreMatchStage.TeamHuddle:
                    eye=stageCentre+new Vector3(3.0f-3.4f*t,6.1f,9.8f);
                    look=stageCentre+new Vector3(0,.52f,.7f); fov=47; break;
                default:
                    eye=stageCentre+new Vector3(-1f+2f*t,2.84f,10.7f);
                    look=stageCentre+Vector3.up*.90f; fov=49; break;
            }
            Quaternion direction=Quaternion.LookRotation(look-eye);
            float blendIn=Mathf.SmoothStep(0,1,Mathf.Clamp01(StageElapsed/(Stage==PreMatchStage.TeamWalkout?.85f:.55f)));
            lens.transform.SetPositionAndRotation(Vector3.Lerp(fromEye,eye,blendIn),
                Quaternion.Slerp(fromRotation,direction,blendIn));
            lens.fieldOfView=Mathf.Lerp(fromFov,fov,blendIn);
        }
    }
}
