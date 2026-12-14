using TMPro;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Pointer commands enter existing gameplay APIs. SwimmerInput remains the only human movement writer.</summary>
    [DefaultExecutionOrder(-15),DisallowMultipleComponent]
    public sealed class MobileMatchControls : MonoBehaviour
    {
        [SerializeField,HideInInspector] private int interfaceVersion;
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PlayerSelection selection;
        [SerializeField] private BallController ball;
        [SerializeField] private PrototypeTeamTactics humanTeam;
        [SerializeField] private MatchMenuController menus;
        [SerializeField] private GameObject gameplayRoot;
        [SerializeField] private VirtualSwimJoystick joystick;
        [SerializeField] private GameplayActionButton[] buttons;
        [SerializeField] private TMP_Text restartInstruction;
        [SerializeField] private TMP_Text defenseSetting, shotSetting;
        [SerializeField] private bool refinedLayout;
        private SwimmerIdentity observed;
        private ShotCharge charge,heldCharge;
        private SwimmerPassing passing;
        private LobPassing lob;
        private SwimmerSteal steal;
        private SwimmerStamina stamina;
        private SwimmerCombatActions combat;
        private bool passAim;
        public ShotType ShotMode {get;private set;}
        public bool SprintHeld {get;private set;}
        public bool Contextual => interfaceVersion >= 2;
        public bool Attacking => (ball.Owner != null ? ball.Owner.Identity.Team : match.ShotClock.PossessionTeam) == selection.HumanTeam;
        private bool Usable=>!match.IsPaused && (menus == null || !menus.Visible) && !selection.InputLocked && observed!=null && observed==selection.ActivePlayer && observed.EligibleForPlay;
        public bool CanMove => Usable && !match.IsPeriodSprint && (match.CanSwim || match.Phase == MatchPhase.PenaltyReady ||
            match.Rules.HumanRestart || match.Rules.OrdinaryFreeThrow && match.Rules.CanMove(observed));
        internal bool RestartMode => match.Rules.IsRulePhase;
        public float KeeperLean => !match.IsPaused && match.Phase == MatchPhase.PenaltyReady ? joystick.Value.x : 0f;
        public Vector2 MovementFor(SwimmerMotor motor)=>CanMove && observed.Motor==motor?joystick.Value:Vector2.zero;
        public bool SprintFor(SwimmerMotor motor)=>Usable && (match.IsSprintRace || CanMove) && observed.Motor==motor && SprintHeld;
        internal bool OpeningPass => Usable && match.SprintOff?.CanQuickPass(observed) == true;
        internal bool IsPassAiming(SwimmerMotor motor) => passAim && Usable && observed.Motor == motor;
        internal void SetPassAim(Vector2 screenDirection)
        {
            if (!CanUse(MobileMatchAction.Pass)) return;
            if (OpeningPass) return;
            if (match.Rules.HumanRestart)
            {
                Vector2 aimed = match.GameplayView.ScreenToRestartDirection(screenDirection.normalized);
                match.Rules.SetRestartPassDirection(new Vector3(aimed.x, 0f, aimed.y));
                return;
            }
            Vector2 direction = match.GameplayView.ScreenToWorldMovement(screenDirection.normalized);
            observed.Motor.SetControlAim(new Vector3(direction.x, 0f, direction.y));
            passAim = true;
        }
        internal void EndPassAim() => passAim = false;
        private void OnEnable(){match.PauseChanged+=Paused;match.Changed+=Phase;}
        private void OnDisable(){match.PauseChanged-=Paused;match.Changed-=Phase;ResetInputs();}
        private void Paused(bool paused){if(paused)ResetInputs();}
        private void Phase(){ResetInputs();}
        private void OnApplicationFocus(bool focus){if(!focus)ResetInputs();}
        private void OnApplicationPause(bool paused){if(paused)ResetInputs();}
        private void ResetInputs()
        {
            SprintHeld=false;passAim=false;joystick?.ResetInput();
            if(heldCharge!=null)heldCharge.CancelCharge();heldCharge=null;
            if(buttons!=null)foreach(var b in buttons)if(b!=null)b.CancelInput();
        }
        private void Update()
        {
            if(observed!=selection.ActivePlayer)
            {
                ResetInputs();observed=selection.ActivePlayer;
                if(observed!=null){charge=observed.GetComponent<ShotCharge>();passing=observed.GetComponent<SwimmerPassing>();lob=observed.GetComponent<LobPassing>();steal=observed.GetComponent<SwimmerSteal>();stamina=observed.GetComponent<SwimmerStamina>();combat=observed.GetComponent<SwimmerCombatActions>();}
            }
            bool visible=!match.IsPreMatchPresentation && !match.GoalPresentationActive && (menus == null || !menus.Visible) && !match.IsPaused && match.Phase!=MatchPhase.PreMatch && match.Phase!=MatchPhase.FullTime;
            if(gameplayRoot.activeSelf!=visible)gameplayRoot.SetActive(visible);
            if(!CanMove)joystick.ResetInput();
            if (joystick.gameObject.activeSelf == match.IsPeriodSprint)
                joystick.gameObject.SetActive(!match.IsPeriodSprint);
            if (Contextual)
            {
                if (menus != null && menus.Page == MatchMenuPage.Controls)
                {
                    defenseSetting.text = humanTeam.DefenseMode == DefenseStrategy.Press ? "DEFENSE: PRESS" : "DEFENSE: ZONE";
                    shotSetting.text = ShotMode == ShotType.Normal ? "TOUCH SHOT: NORMAL" :
                        ShotMode == ShotType.Skip ? "TOUCH SHOT: SKIP" : "TOUCH SHOT: HIGH";
                }
                if (RestartMode)
                {
                    bool ours = match.Rules.HumanRestart;
                    bool penaltyRestart = match.Rules.IsPenalty;
                    UpdateSlot(0, penaltyRestart ? MobileMatchAction.Shoot : MobileMatchAction.RestartWater,
                        ours && (!penaltyRestart || match.Phase != MatchPhase.PenaltyFlight));
                    UpdateSlot(1, MobileMatchAction.Pass, ours && !penaltyRestart);
                    UpdateSlot(2, ours ? MobileMatchAction.RestartToss : MobileMatchAction.Block, !penaltyRestart);
                    UpdateSlot(3, MobileMatchAction.RestartTaker, ours && match.Rules.CanChangeTaker);
                    return;
                }
                bool attackingContext = Attacking;
                bool reachingLooseBall = ball.Owner == null && combat != null && combat.CanSteal;
                bool penalty = match.Rules.IsPenalty;
                bool sprint = match.IsPeriodSprint;
                bool ballDrill = !match.IsPractice || ball.isActiveAndEnabled;
                UpdateSlot(0, attackingContext ? MobileMatchAction.Shoot : MobileMatchAction.Foul,
                    !sprint && (!match.IsPractice || attackingContext) && (!penalty || match.Rules.Taker?.Team == selection.HumanTeam));
                UpdateSlot(1, OpeningPass || attackingContext && !reachingLooseBall ? MobileMatchAction.Pass : MobileMatchAction.Steal,
                    OpeningPass || ballDrill && !sprint && !penalty);
                UpdateSlot(2, attackingContext ? MobileMatchAction.Fake : MobileMatchAction.Block, ballDrill && !sprint && !penalty);
                UpdateSlot(3, MobileMatchAction.Sprint, !penalty);
                if (restartInstruction.text.Length != 0) restartInstruction.text = "";
                return;
            }
            bool centre=match.IsCentreRestart;
            bool hasBall=observed!=null && observed.Interaction.HasBall;
            bool attacking=hasBall || match.ShotClock.PossessionTeam==selection.HumanTeam;
            foreach(var b in buttons)
            {
                bool show=b.Action==MobileMatchAction.Shoot?(refinedLayout?attacking:hasBall):
                    b.Action==MobileMatchAction.Steal?!(refinedLayout?attacking:hasBall):
                    b.Action==MobileMatchAction.Pass?(refinedLayout?attacking:hasBall):
                    b.Action==MobileMatchAction.Lob?(refinedLayout?attacking:hasBall) && !centre:
                    b.Action==MobileMatchAction.ShotMode?hasBall && !centre:
                    b.Action==MobileMatchAction.Collect?ball.Owner==null && match.IsPlaying:true;
                if (match.Rules != null && match.Rules.IsPenalty) show = b.Action == MobileMatchAction.Shoot && match.Rules.Taker.Team == selection.HumanTeam;
                if(match.IsPeriodSprint)show=b.Action==MobileMatchAction.Sprint||b.Action==MobileMatchAction.Pass&&OpeningPass;
                if(b.gameObject.activeSelf!=show)b.gameObject.SetActive(show);
                b.SetAvailable(CanUse(b.Action));
                if(b.Action==MobileMatchAction.ShotMode)b.SetCaption(ShotMode==ShotType.Skip?"SKIP":ShotMode==ShotType.High?"HIGH":"NORMAL");
                if(b.Action==MobileMatchAction.Strategy)b.SetCaption(humanTeam.DefenseMode==DefenseStrategy.Press?"DEFENSE: PRESS":"DEFENSE: ZONE");
            }
            string instruction=centre?(match.Phase==MatchPhase.CentreRestartSetup?"CENTRE RESTART  |  WAIT FOR WHISTLE":
                match.CentreTaker.Team==selection.HumanTeam?"PASS TO RESTART  |  B OR PASS":"WHITE CENTRE PASS"):
                match.Phase==MatchPhase.FreeThrowReady?"FREE THROW  |  B / PASS OR L / LOB":
                match.Phase==MatchPhase.PenaltyReady?"PENALTY  |  HOLD / RELEASE SHOOT":"";
            if(refinedLayout)instruction=""; // The unified event banner owns all set-piece instructions.
            if(restartInstruction.text!=instruction)restartInstruction.text=instruction;
        }
        private void UpdateSlot(int index, MobileMatchAction action, bool visible)
        {
            var button = buttons[index];
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
            button.SetAction(action);
            button.SetAvailable(visible && CanUse(action));
        }

        public void ToggleDefenseSetting() => humanTeam.SetDefense(humanTeam.DefenseMode == DefenseStrategy.Press
            ? DefenseStrategy.Zone : DefenseStrategy.Press);
        public void CycleShotMode() => ShotMode = ShotMode == ShotType.Normal ? ShotType.Skip :
            ShotMode == ShotType.Skip ? ShotType.High : ShotType.Normal;

        internal void TapJoystick()
        {
            if (Contextual && !RestartMode && CanUse(MobileMatchAction.Switch)) selection.SelectNext();
        }

        public bool CanUse(MobileMatchAction action)
        {
            if(!Usable)return false;
            if (action == MobileMatchAction.RestartTaker) return match.Rules.CanChangeTaker;
            if (action is MobileMatchAction.RestartToss or MobileMatchAction.RestartWater)
                return observed.Interaction.HasBall && match.Rules.OrdinaryFreeThrow &&
                    match.Rules.CanRelease(observed.Interaction, BallReleaseKind.Drop);
            if (action == MobileMatchAction.Block && match.Rules.OrdinaryFreeThrow && !match.Rules.HumanRestart)
                return observed.IsFieldPlayer;
            if(action==MobileMatchAction.Switch&&selection.SwitchingLocked)return false;
            bool hasBall=observed.Interaction.HasBall;
            if(action==MobileMatchAction.Shoot || action==MobileMatchAction.ShotMode)return hasBall && match.Rules.CanRelease(observed.Interaction,BallReleaseKind.Shot);
            if(action==MobileMatchAction.Pass)return OpeningPass || hasBall && match.Rules.CanRelease(observed.Interaction,BallReleaseKind.Pass);
            if(action==MobileMatchAction.Lob)return hasBall && match.Rules.CanRelease(observed.Interaction,BallReleaseKind.Lob);
            if(match.IsSprintRace)return action==MobileMatchAction.Sprint&&stamina!=null&&stamina.SprintAllowed || action==MobileMatchAction.Collect&&ball.CanCollect;
            if(!match.IsPlaying)return false;
            if(action==MobileMatchAction.Sprint)return stamina!=null && stamina.SprintAllowed;
            if (Contextual)
            {
                if (action == MobileMatchAction.Fake) return combat != null && combat.CanFake;
                if (action == MobileMatchAction.Block) return !Attacking && combat != null && combat.CanBlock;
                if (action == MobileMatchAction.Steal) return combat != null && combat.CanSteal;
                if (action == MobileMatchAction.Foul) return !Attacking && combat != null && combat.CanChallenge;
            }
            if(action==MobileMatchAction.Steal)return !hasBall && ball.Owner!=null && ball.Owner.Identity.Team!=selection.HumanTeam;
            if(action==MobileMatchAction.Collect)return ball.CanCollect;
            return true;
        }
        public bool ReleasePass(bool wet)
        {
            if (!CanUse(MobileMatchAction.Pass)) return false;
            charge.CancelCharge();
            return passing.TryPass(wet && match.IsPlaying ? PassDelivery.Wet : PassDelivery.Dry);
        }
        public bool Begin(MobileMatchAction action)
        {
            if(!CanUse(action))return false;
            switch(action)
            {
                case MobileMatchAction.Shoot:
                    if (match.Rules.IsPenalty) return match.Rules.TryHumanPenaltyShot();
                    if (charge.BeginCharge(ShotMode, this)) { heldCharge = charge; return true; }
                    return false;
                case MobileMatchAction.Sprint:SprintHeld=true;return true;
                case MobileMatchAction.Pass:return ReleasePass(false);
                case MobileMatchAction.Lob:charge.CancelCharge();return lob.TryPass();
                case MobileMatchAction.Switch:selection.SelectNext();return true;
                case MobileMatchAction.Steal:if (Contextual) return combat.BeginChallenge(false);steal.TrySteal();return true;
                case MobileMatchAction.Foul:return combat.BeginChallenge(true);
                case MobileMatchAction.Fake:return combat.BeginFake(this);
                case MobileMatchAction.Block:return match.Rules.RestartBlockAllowed(observed) && combat.BeginBlock(this);
                case MobileMatchAction.Collect:return observed.Interaction.TryCollect();
                case MobileMatchAction.Strategy:humanTeam.ToggleDefense();return true;
                case MobileMatchAction.ShotMode:CycleShotMode();return true;
                case MobileMatchAction.RestartTaker:return match.Rules.SelectNextRestartTaker();
                case MobileMatchAction.RestartToss:return match.Rules.TryPutRestartInPlay(true);
                case MobileMatchAction.RestartWater:return match.Rules.TryPutRestartInPlay(false);
                default:return false;
            }
        }
        public void End(MobileMatchAction action,bool cancel)
        {
            if(action==MobileMatchAction.Sprint)SprintHeld=false;
            if(action==MobileMatchAction.Fake)combat?.EndFake(this,cancel);
            if(action==MobileMatchAction.Block)combat?.EndBlock(this,cancel);
            if(action!=MobileMatchAction.Shoot || heldCharge==null)return;
            var pending=heldCharge;heldCharge=null;
            if(cancel || !CanUse(action))pending.CancelCharge();else pending.ReleaseCharge(this);
        }
    }
}
