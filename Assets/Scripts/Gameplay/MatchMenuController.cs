using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ToduStudios.WaterPolo
{
    public enum MatchMenuPage { None, Pause, Settings, RestartConfirmation, ExitConfirmation, Landing, Transition, Controls, Substitutions, Sprinter }
    /// <summary>UI navigation only. PrototypeMatch owns suspension, resets and all competitive phases.</summary>
    [DefaultExecutionOrder(-110), DisallowMultipleComponent]
    public sealed class MatchMenuController : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private GamePreferences preferences;
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private GameObject pausePanel,settingsPanel,confirmationPanel,landingPanel,transitionPanel,pauseButton;
        [SerializeField] private TMP_Text confirmationTitle,confirmationBody,transitionTitle,transitionBody;
        [SerializeField] private GameObject continueButton,resultRestartButton;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private TMP_Text pauseSummary;
        [SerializeField] private GameObject substitutionPanel;
        [SerializeField] private TMP_Text outgoingLabel, incomingLabel, substitutionMessage;
        [SerializeField] private GameObject sprinterPanel;
        [SerializeField] private TMP_Text sprinterCurrent, sprinterCandidate, sprinterStatus;
        [SerializeField] private UnityEngine.UI.Button sprinterButton, sprinterApply;
        private SwimmerIdentity[] sprinterCandidates;
        private int sprinterIndex;
        private SwimmerIdentity[] substitutionSlots;
        private string[] available;
        private int outgoingIndex, incomingIndex;
        private SubstitutionRoute route;
        private TMP_Text modeLabel, routeLabel;

        public void OpenSprinter()
        {
            var sprint = match.SprintOff;
            if (!match.IsPaused || sprinterPanel == null || sprint == null) return;
            returnPage = MatchMenuPage.Pause;
            sprinterCandidates = sprint.HumanCandidates.ToArray();
            sprinterIndex = 0;
            Show(MatchMenuPage.Sprinter);
            RefreshSprinter();
        }

        public void NextSprinter()
        {
            if (sprinterCandidates == null || sprinterCandidates.Length == 0) return;
            sprinterIndex = (sprinterIndex + 1) % sprinterCandidates.Length;
            RefreshSprinter();
        }

        public void AssignSprinter()
        {
            if (sprinterCandidates == null || sprinterCandidates.Length == 0) return;
            bool assigned = match.SprintOff.AssignNextPeriod(sprinterCandidates[sprinterIndex]);
            RefreshSprinter();
            if (assigned) sprinterStatus.text = "Assigned for the next eligible period of this match.";
        }

        private void RefreshSprinter()
        {
            var sprint = match.SprintOff;
            var preferred = sprinterCandidates.FirstOrDefault(p => PeriodSprintOff.AthleteKey(p) == sprint.PreferredAthleteId);
            var last = sprint.HumanSprinter;
            string current = last != null ? match.Rules.ActiveAthleteDetails(last) : "Awaiting formation";
            sprinterCurrent.text = $"PERIOD SPRINTER\n{current}";
            var candidate = sprinterCandidates.Length > 0 ? sprinterCandidates[sprinterIndex] : null;
            sprinterCandidate.text = candidate != null ? match.Rules.ActiveAthleteDetails(candidate) : "No eligible field players";
            sprinterApply.interactable = candidate != null && sprint.CanAssign;
            sprinterStatus.text = !sprint.CanAssign ? "The current race is locked." :
                (preferred == null ? "Choose an active field player. " : $"Next preference: #{preferred.CapNumber}. ") +
                "Changes apply at the next period start.";
        }

        public void OpenSubstitutions()
        {
            returnPage = Page;
            substitutionSlots = match.Rules.MatchMembers.Where(p => p.Team == match.Selection.HumanTeam).ToArray();
            if (substitutionSlots.Length == 0) return;
            outgoingIndex = 0;
            RefreshReserves();
            Show(MatchMenuPage.Substitutions);
        }
        public void NextOutgoing()
        {
            outgoingIndex = (outgoingIndex + 1) % substitutionSlots.Length;
            RefreshReserves();
        }
        public void NextIncoming()
        {
            if (available.Length == 0) return;
            incomingIndex = (incomingIndex + 1) % available.Length;
            ShowReserve();
        }
        void RefreshReserves()
        {
            var slot = substitutionSlots[outgoingIndex];
            outgoingLabel.text = "OUT   " + match.Rules.ActiveAthleteDetails(slot);
            available = match.Rules.Replacements(slot);
            incomingIndex = 0;
            ShowReserve();
            var stage = match.Rules.GetSubstitutionStage(slot);
            substitutionMessage.text = stage != SubstitutionStageKind.Complete
                ? $"{stage} · {match.Rules.IncomingSubstitution(slot)}" :
                slot.Interaction.HasBall ? "The exchange will wait for the ball carrier to release." :
                available.Length == 0 ? "No available replacement for this slot." : "Tap a row to change your selection.";
            if (modeLabel != null) modeLabel.text = "COACH  " + match.Rules.CoachMode.ToString().ToUpperInvariant();
            if (routeLabel != null) routeLabel.text = "VIA  " + route.ToString().ToUpperInvariant();
        }
        void ShowReserve()
        {
            incomingLabel.text = available.Length == 0 ? "IN   —" : "IN   " +
                match.Rules.ReserveAthleteDetails(substitutionSlots[outgoingIndex], available[incomingIndex]);
        }
        public void ConfirmReplacement()
        {
            if (available.Length == 0) return;
            bool accepted = match.Rules.RequestSubstitution(substitutionSlots[outgoingIndex], available[incomingIndex], route);
            RefreshReserves();
            substitutionMessage.text = accepted ? "Queued. The reserve enters when the exchange is legal." : "This exchange is unavailable.";
        }
        private InputAction back;
        private MatchMenuPage returnPage;
        public MatchMenuPage Page {get;private set;}
        public bool Visible=>Page!=MatchMenuPage.None;
        private void Awake()
        {
            back=new InputAction("PauseOrBack",InputActionType.Button,"<Keyboard>/escape");
            back.AddBinding("<Gamepad>/start");
        }
        private void OnEnable(){back.Enable();match.Changed+=MatchChanged;match.PauseChanged+=Paused;}
        private void Start()
        {
            MatchChanged();
            if (substitutionPanel == null || !match.Rules.ProfessionalExclusions) return;
            var parent = (RectTransform)substitutionPanel.transform;
            var font = outgoingLabel.font;
            modeLabel = SubstitutionCoachPanel.MakeButton(parent, "Coach mode", new Vector2(-219f, -293f),
                new Vector2(205f, 52f), font, () =>
                {
                    var mode = (SubstitutionMode)(((int)match.Rules.CoachMode + 1) % 3);
                    match.Rules.SetSubstitutionMode(mode);
                    RefreshReserves();
                });
            routeLabel = SubstitutionCoachPanel.MakeButton(parent, "Exchange route", new Vector2(0f, -293f),
                new Vector2(205f, 52f), font, () =>
                {
                    route = route == SubstitutionRoute.Corner ? SubstitutionRoute.Flying : SubstitutionRoute.Corner;
                    RefreshReserves();
                });
            SubstitutionCoachPanel.MakeButton(parent, "Cancel pending", new Vector2(219f, -293f),
                new Vector2(205f, 52f), font, () =>
                {
                    bool cancelled = match.Rules.CancelSubstitution(substitutionSlots[outgoingIndex]);
                    RefreshReserves();
                    substitutionMessage.text = cancelled ? "Request cancelled." : "Only queued changes can be cancelled.";
                }).text = "CANCEL PENDING";
            foreach (var name in new[] { outgoingLabel, incomingLabel })
            {
                name.enableAutoSizing = true;
                name.fontSizeMin = 16f;
                name.fontSizeMax = 26f;
            }
        }
        private void OnDisable(){back.Disable();match.Changed-=MatchChanged;match.PauseChanged-=Paused;preferences.Save();match.SetPaused(false);}
        private void OnDestroy()=>back?.Dispose();
        private void OnApplicationPause(bool paused){if(paused && match.Phase!=MatchPhase.PreMatch && match.Phase!=MatchPhase.FullTime)OpenPause();}
        private void OnApplicationFocus(bool focused){if(!focused && Application.platform!=RuntimePlatform.WindowsEditor && Application.platform!=RuntimePlatform.OSXEditor)OnApplicationPause(true);}
        private void Update()
        {
            if(back.WasPressedThisFrame())Back();
            float target=Visible?1f:0f;
            overlay.alpha=Mathf.MoveTowards(overlay.alpha,target,Time.unscaledDeltaTime/0.12f);
            // Raycasts block immediately, before the fade; hidden panels never accept input.
        }
        private void Paused(bool paused){if(paused)Show(MatchMenuPage.Pause);else MatchChanged();}
        private void MatchChanged()
        {
            if(match.IsPaused){if(Page==MatchMenuPage.None)Show(MatchMenuPage.Pause);return;}
            if(match.Phase==MatchPhase.PreMatch)Show(MatchMenuPage.Landing);
            else if(match.Phase==MatchPhase.QuarterBreak || match.Phase==MatchPhase.HalfTime || match.Phase==MatchPhase.FullTime)
            {
                transitionTitle.text=match.Phase==MatchPhase.FullTime?match.Result=="WIN"?"VICTORY":match.Result=="LOSE"?"DEFEAT":"DRAW":
                    match.Phase==MatchPhase.HalfTime?"HALFTIME":$"QUARTER {match.Clock.Quarter} COMPLETE";
                transitionBody.text=$"BLUE  {match.BlueScore} : {match.WhiteScore}  WHITE\n"+
                    (match.Phase==MatchPhase.FullTime?"FULL TIME  |  THANK YOU FOR PLAYING":match.Phase==MatchPhase.HalfTime?"Teams change ends when you continue.":$"Next up: Quarter {match.Clock.Quarter+1}");
                bool hub=Hub.HubMatchBridge.Active;
                continueButton.SetActive(match.Phase!=MatchPhase.FullTime || hub);resultRestartButton.SetActive(match.Phase==MatchPhase.FullTime && !hub);
                var nextLabel=continueButton.GetComponentInChildren<TMP_Text>();
                if(nextLabel!=null)nextLabel.text=hub && match.Phase==MatchPhase.FullTime?"REWARDS & LOBBY":"CONTINUE MATCH";
                Show(MatchMenuPage.Transition);
            }
            else Show(MatchMenuPage.None);
        }
        private void Show(MatchMenuPage page)
        {
            if(page==MatchMenuPage.Pause && pauseSummary!=null)
            {
                int seconds=Mathf.CeilToInt(match.Clock.DisplayRemaining);
                pauseSummary.text=$"BLUE {match.BlueScore} : {match.WhiteScore} WHITE   •   Q{match.Clock.Quarter}  {seconds/60:0}:{seconds%60:00}";
            }
            if (substitutionPanel != null) substitutionPanel.SetActive(page == MatchMenuPage.Substitutions);
            if (sprinterPanel != null) sprinterPanel.SetActive(page == MatchMenuPage.Sprinter);
            if (sprinterButton != null) sprinterButton.gameObject.SetActive(match.SprintOff != null && !match.IsPractice);
            Page=page;pausePanel.SetActive(page==MatchMenuPage.Pause);settingsPanel.SetActive(page==MatchMenuPage.Settings);
            confirmationPanel.SetActive(page==MatchMenuPage.RestartConfirmation || page==MatchMenuPage.ExitConfirmation);
            if(controlsPanel!=null)controlsPanel.SetActive(page==MatchMenuPage.Controls);
            landingPanel.SetActive(page==MatchMenuPage.Landing);transitionPanel.SetActive(page==MatchMenuPage.Transition);
            overlay.blocksRaycasts=overlay.interactable=Visible;
            pauseButton.SetActive(page==MatchMenuPage.None && match.Phase!=MatchPhase.PreMatch && match.Phase!=MatchPhase.FullTime);
            // Avoid a focused Resume button consuming the same Space used to shoot after resuming.
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents=Visible;
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
        public void OpenPause(){if(Page==MatchMenuPage.Substitutions || Page==MatchMenuPage.Settings || Page==MatchMenuPage.Controls || Page==MatchMenuPage.RestartConfirmation || Page==MatchMenuPage.ExitConfirmation)return;match.SetPaused(true);}
        public void Resume(){preferences.Save();match.SetPaused(false);}
        public void OpenSettings(){returnPage=Page;Show(MatchMenuPage.Settings);}
        public void OpenControls(){returnPage=Page;Show(MatchMenuPage.Controls);}
        public void AskRestart(){returnPage=Page;confirmationTitle.text="RESTART MATCH?";confirmationBody.text="Score, clocks and player states will reset.\nYour settings will be kept.";Show(MatchMenuPage.RestartConfirmation);}
        public void AskExit(){returnPage=Page;confirmationTitle.text="EXIT MATCH?";confirmationBody.text=Hub.HubMatchBridge.Active?
            match.Phase==MatchPhase.FullTime?"Return to the lobby with your completed match result.":"Return to the lobby.\nAbandoned matches earn no rewards.":
            "Return to the match menu.\nCurrent match progress will be closed.";Show(MatchMenuPage.ExitConfirmation);}
        public void Cancel(){preferences.Save();Show(returnPage);}
        public void Confirm()
        {
            var request=Page;preferences.Save();
            if(request==MatchMenuPage.RestartConfirmation)match.RestartMatch();
            else if(request==MatchMenuPage.ExitConfirmation)
            {
                if(Hub.HubMatchBridge.Active){if(!SaveHubResult())return;match.SetPaused(false);Hub.HubApplication.Instance.ReturnToLobby(true);}
                else match.ReturnToPrototype();
            }
        }
        public void StartMatch(){preferences.Save();match.RestartMatch();}
        private bool SaveHubResult()
        {
            if(match.Phase!=MatchPhase.FullTime)return true;
            var bridge=match.GetComponent<Hub.HubMatchBridge>();
            if(bridge!=null && bridge.TrySaveResult())return true;
            transitionBody.text="Rewards could not be saved. Restore storage access and retry REWARDS & LOBBY.";Show(MatchMenuPage.Transition);return false;
        }
        public void Continue()
        {
            preferences.Save();
            if(match.Phase==MatchPhase.FullTime)
            {
                if(Hub.HubMatchBridge.Active){if(SaveHubResult())Hub.HubApplication.Instance.ReturnToLobby(false);}
                else match.ReturnToPrototype();
            }
            else match.ContinueMatch();
        }
        public void Back()
        {
            if(Page==MatchMenuPage.Sprinter || Page==MatchMenuPage.Substitutions || Page==MatchMenuPage.Settings || Page==MatchMenuPage.Controls || Page==MatchMenuPage.RestartConfirmation || Page==MatchMenuPage.ExitConfirmation)Cancel();
            else if(match.IsPaused)Resume();
            else if(Page==MatchMenuPage.None)OpenPause();
            else if(Page==MatchMenuPage.Transition)Continue();
            else if(Page==MatchMenuPage.Landing)StartMatch();
        }
    }
}
