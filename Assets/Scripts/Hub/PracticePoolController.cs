using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ToduStudios.WaterPolo.Hub
{
    [DefaultExecutionOrder(310)]
    public sealed class PracticePoolController : MonoBehaviour
    {
        private enum Drill { FreeSwim, BallHandling, Shooting, Passing, Defense, Goalkeeper }
        private static readonly string[] Labels = { "Free Swim", "Ball Handling", "Shooting", "Passing", "Defense", "Goalkeeper" };
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private BallController ball;
        [SerializeField] private PlayerSelection selection;
        [SerializeField] private PoolBounds pool;
        [SerializeField] private WaterInteractionEffects water;
        [SerializeField] private SwimmerIdentity athlete, partner, opponent, keeper, shootingKeeper;
        [SerializeField] private GameObject productionAppearance;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private MobileMatchControls mobile;
        private Drill drill;
        private SwimmerIdentity controlled;
        private bool useKeeper, usePartner = true, feedShot, returnPass;
        private float feedUntil;
        private int feedSide;
        private Button extra, repeat, ballReset, shotStyle, frameButton;
        private TMP_Text instruction, pauseLabel, cameraLabel, extraLabel, repeatLabel, modeLabel, shotStyleLabel, frameLabel;
        private PracticeOrbit orbit;
        private InputAction back;
        private bool exiting;
        AthleteTeamKit practiceKit;

        private void Start()
        {
            match.GameplayView.SetView(MatchCameraView.Lengthwise);
            var draft = HubApplication.Instance != null ? HubApplication.Instance.PracticeDraft : default;
            if (draft.Prefab != null)
            {
                practiceKit = new AthleteTeamKit(draft.Colors);
                foreach (var player in new[] { athlete, keeper })
                {
                    var visual = player.GetComponentInChildren<RiggedSwimmerVisual>(true);
                    if (draft.Prefab != productionAppearance) visual.Wear(draft.AppearanceId);
                }
            }
            BuildControls();
            SetDrill(Drill.FreeSwim);
            back = new InputAction("Exit Practice Pool", InputActionType.Button, "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
        }

        private void BuildControls()
        {
            var zone = HubWidgets.Rect(safeArea, "PracticeOrbitArea", .21f, .14f, .58f, .68f);
            zone.gameObject.AddComponent<Image>().color = Color.clear;
            orbit = zone.gameObject.AddComponent<PracticeOrbit>();
            orbit.Configure(match.GameplayView, pool);
            zone.gameObject.SetActive(false);

            var top = HubWidgets.Panel(safeArea, "PracticeToolbar", .018f, .895f, .964f, .088f, HubWidgets.Navy);
            HubWidgets.Button(top, "ExitPractice", "X  STUDIO", .012f, .14f, .106f, .72f, Exit);
            HubWidgets.Text(top, "PracticeTitle", "PRACTICE POOL", .132f, .20f, .154f, .62f, 28, HubWidgets.Cyan);
            modeLabel = Label(HubWidgets.Button(top, "PracticeMode", Labels[0] + "  ›", .29f, .14f, .155f, .72f,
                () => SetDrill((Drill)(((int)drill + 1) % Labels.Length))));
            cameraLabel = Label(HubWidgets.Button(top, "CameraMode", "Inspect", .45f, .14f, .115f, .72f, ToggleCamera));
            pauseLabel = Label(HubWidgets.Button(top, "PracticePause", "Pause", .57f, .14f, .092f, .72f, TogglePause));
            ballReset = HubWidgets.Button(top, "ResetBall", "Reset Ball", .667f, .14f, .125f, .72f, ResetBall);
            HubWidgets.Button(top, "ResetAthlete", "Reset Position", .797f, .14f, .187f, .72f, ResetPosition);

            var row = HubWidgets.Rect(safeArea, "PracticeOptions", .018f, .82f, .964f, .065f);
            extra = HubWidgets.Button(row, "PracticePartner", "Keeper Off", 0f, .05f, .14f, .84f, ToggleExtra);
            extraLabel = Label(extra);
            repeat = HubWidgets.Button(row, "PracticeRepeat", "Return Pass", .145f, .05f, .142f, .84f, Repeat);
            repeatLabel = Label(repeat);
            shotStyle = HubWidgets.Button(row, "PracticeShotStyle", "Shot: Normal", .292f, .05f, .141f, .84f, CycleShot);
            shotStyleLabel = Label(shotStyle);
            frameButton = HubWidgets.Button(row, "PracticeFrame", "Focus: Body", .438f, .05f, .145f, .84f, NextFocus);
            frameLabel = Label(frameButton);
            var hint = HubWidgets.Panel(safeArea, "PracticeHint", .235f, .029f, .53f, .044f, HubWidgets.Navy);
            instruction = HubWidgets.Text(hint, "PracticeInstructions", "", .02f, .05f, .96f, .90f, 24, Color.white,
                TextAlignmentOptions.Center);
        }

        private static TMP_Text Label(Button button) => button.GetComponentInChildren<TMP_Text>();

        private void SetDrill(Drill next)
        {
            match.SetPaused(false);
            pauseLabel.text = "Pause";
            if (ball.gameObject.activeSelf) ball.ResetForRestart(pool.transform.position);
            drill = next;
            bool isKeeper = drill == Drill.Goalkeeper;
            controlled = isKeeper ? keeper : athlete;
            SetParticipant(athlete, !isKeeper);
            SetParticipant(keeper, isKeeper);
            if (practiceKit != null)
            {
                var draft = HubApplication.Instance.PracticeDraft;
                var kit = controlled.GetComponentInChildren<AthleteStudioKit>();
                kit.Bind(practiceKit, numberValue: draft.Number);
                kit.WearCap(draft.CapOn);
            }
            SetParticipant(opponent, drill is Drill.Defense or Drill.Goalkeeper);
            SetParticipant(shootingKeeper, drill == Drill.Shooting && useKeeper);
            SetParticipant(partner, drill == Drill.Passing && usePartner || isKeeper);
            feedSide = 0;
            ball.gameObject.SetActive(drill != Drill.FreeSwim);
            selection.SelectPracticeAthlete(controlled);
            orbit.Follow(controlled);
            ResetPosition();
            modeLabel.text = Labels[(int)drill] + "  ›";
            RefreshControls();
        }

        private static void SetParticipant(SwimmerIdentity player, bool active)
        {
            player.PermanentlyRemoved = !active;
            player.gameObject.SetActive(active);
        }

        private void RefreshControls()
        {
            ballReset.gameObject.SetActive(drill != Drill.FreeSwim);
            extra.gameObject.SetActive(drill is Drill.Shooting or Drill.Passing);
            extraLabel.text = drill == Drill.Shooting ? (useKeeper ? "Keeper On" : "Keeper Off") :
                (usePartner ? "Partner On" : "Partner Off");
            repeat.gameObject.SetActive(drill is Drill.Goalkeeper or Drill.Defense || drill == Drill.Passing && usePartner);
            repeatLabel.text = drill == Drill.Passing ? "Return Pass" : "Feed Shot";
            shotStyle.gameObject.SetActive(drill is Drill.Shooting or Drill.BallHandling);
            frameButton.gameObject.SetActive(orbit.Inspecting);
            instruction.text = orbit.Inspecting ? "Drag to orbit   •   Scroll / pinch to zoom" : drill switch
            {
                Drill.FreeSwim => "WASD to swim   •   Shift to sprint",
                Drill.BallHandling => "E to gather   •   Hold J to fake",
                Drill.Shooting => "Space to shoot   •   Q skip   •   R high",
                Drill.Passing => "Aim at partner   •   B pass   •   Q+B wet pass   •   L lob",
                Drill.Defense => "K block   •   F steal   •   Feed Shot for a live attempt",
                _ => "Feed Shot to start   •   Move across goal   •   B or L to distribute"
            };
        }

        private void ToggleExtra()
        {
            if (drill == Drill.Shooting) useKeeper = !useKeeper;
            if (drill == Drill.Passing) usePartner = !usePartner;
            SetDrill(drill);
        }

        private void ToggleCamera()
        {
            orbit.SetInspection(!orbit.Inspecting);
            cameraLabel.text = orbit.Inspecting ? "Gameplay" : "Inspect";
            RefreshControls();
        }

        private void NextFocus()
        {
            frameLabel.text = "Focus: " + orbit.NextFocus();
        }

        private void TogglePause()
        {
            match.SetPaused(!match.IsPaused);
            pauseLabel.text = match.IsPaused ? "Resume" : "Pause";
        }

        private void CycleShot()
        {
            mobile.CycleShotMode();
            shotStyleLabel.text = "Shot: " + mobile.ShotMode;
        }

        private void Position(SwimmerIdentity player, Vector3 point, Vector3 facing)
        {
            point.y = pool.Waterline;
            player.Motor.ResetPose(point, Quaternion.LookRotation(facing));
            player.GetComponent<SwimmerStamina>().ResetStamina();
            player.GetComponent<SwimmerCombatActions>()?.ResetFakeEffort();
        }

        private void ResetPosition()
        {
            Vector3 centre = pool.transform.position;
            var blue = match.Team(PrototypeTeam.Blue);
            var white = match.Team(PrototypeTeam.White);
            Vector3 attack = blue.AttackDirection;
            Vector3 across = Vector3.Cross(Vector3.up, attack);
            Vector3 start = drill == Drill.Shooting ? blue.AttackingGoal.transform.position - attack * 5.2f : centre - attack * 1.8f;
            if (drill == Drill.Goalkeeper) start = white.AttackingGoal.transform.position + attack * .58f;
            Position(controlled, start, attack);
            if (partner.gameObject.activeSelf)
            {
                // Pickup travel varies with the pose and arm reach. Leave room for a targeted pass
                // after the gather while preserving the original pilot and goalkeeper drills.
                bool libraryDrill = drill == Drill.Passing && practiceKit != null &&
                    controlled.Interaction.Visual && controlled.Interaction.Visual.AppearanceId != AthleteLibrary.Baseline;
                float distance = libraryDrill ? 5.6f : 4.1f;
                Position(partner, start + attack * distance + across * .35f, -attack);
            }
            if (opponent.gameObject.activeSelf)
                Position(opponent, drill == Drill.Goalkeeper ? start + attack * 5.8f : start + attack * 1.18f, -attack);
            if (shootingKeeper.gameObject.activeSelf)
                Position(shootingKeeper, blue.AttackingGoal.transform.position - attack * .58f, -attack);
            ResetBall();
            if (!orbit.Inspecting) match.GameplayView.SnapToTarget();
        }

        private void ResetBall()
        {
#if UNITY_EDITOR
            EndEntry();
#endif
            feedShot = returnPass = false;
            match.ResetPracticeActions();
            controlled.GetComponent<ShotCharge>()?.CancelCharge();
            controlled.GetComponent<BallInteractionInput>()?.ResetAfterMenu();
            controlled.GetComponent<SwimmerInput>()?.ResetAfterMenu();
            water.ResetPracticeEffects();
            if (!ball.gameObject.activeSelf) return;
            SwimmerIdentity starter = opponent.gameObject.activeSelf ? opponent : controlled;
            Vector3 mark = starter.Motor.Position + starter.Motor.Facing * (starter == opponent ? .40f : 1.48f);
            ball.ResetForRestart(mark);
            if (starter == opponent && !match.IsPaused) starter.Interaction.TryCollect();
        }

        private void Repeat()
        {
            if (match.IsPaused) TogglePause();
            feedUntil = match.PresentationTime + 2.8f;
            if (drill == Drill.Passing)
            {
                returnPass = ball.Owner == partner.Interaction;
                if (!returnPass) return;
            }
            else
            {
                ResetPosition();
                feedSide = (feedSide + 1) % 3;
                feedShot = true;
            }
        }

        private void LateUpdate()
        {
            if (back != null && back.WasPressedThisFrame()) { Exit(); return; }
#if UNITY_EDITOR
            if (!orbit.Inspecting && inspection != null) EndEntry();
#endif
            if (match.IsPaused) return;
#if UNITY_EDITOR
            if (orbit.Inspecting && drill == Drill.FreeSwim) InspectEntry();
#endif
            if (match.PresentationTime >= feedUntil) feedShot = returnPass = false;
            if (returnPass && ball.Owner == partner.Interaction && Aim(partner, athlete.Motor.Position))
                returnPass = !partner.GetComponent<SwimmerPassing>().TryPassTo(athlete, BallActionSource.PracticePartner);
            if (!feedShot || ball.Owner != opponent.Interaction || match.PresentationTime < ball.OwnershipStartedAt + .30f) return;
            var goal = match.Team(PrototypeTeam.White).AttackingGoal;
            Vector3 target = goal.transform.position + goal.transform.right * ((feedSide - 1) * .78f);
            if (Aim(opponent, target))
                feedShot = !opponent.Interaction.TryShoot(12.4f, ShotType.Normal, BallActionSource.TacticalAI);
        }

        private static bool Aim(SwimmerIdentity player, Vector3 target)
        {
            Vector3 direction = PrototypeTeamTactics.Planar(target - player.Motor.Position).normalized;
            player.Motor.SetFacingDirection(direction);
            return Vector3.Dot(player.Motor.Facing, direction) > .999f;
        }

        private void Exit()
        {
            if (exiting) return;
            exiting = true;
            match.SetPaused(false);
            HubApplication.Ensure().ExitPractice();
        }

#if UNITY_EDITOR
        PrematchAquatic inspection;
        PrematchCast.Athlete copy;
        GameObject liveAlignment;
        float lastEntryTime, entryTime;

        private void InspectEntry()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit7Key.wasPressedThisFrame) BeginEntry(0);
                else if (keyboard.digit8Key.wasPressedThisFrame) BeginEntry(1);
                else if (keyboard.digit9Key.wasPressedThisFrame) BeginEntry(2);
            }
            if (inspection == null) return;
            float time = match.PresentationTime - entryTime;
            if (!inspection.Inspect(time,time-lastEntryTime)) EndEntry();
            lastEntryTime = time;
        }

        private void BeginEntry(int style)
        {
            EndEntry();
            var visual = athlete.Interaction.Visual;
            var poolVisual = FindAnyObjectByType<PoolWaterVisuals>();
            if (!PrematchAquatic.Ready || !poolVisual || !poolVisual.waterSurface || !visual) return;
            var bounds = poolVisual.waterSurface.bounds;
            if (bounds.extents.x - pool.Width * .5f < 2.4f) return;
            AnimationClip crawl = null, tread = null;
            foreach (var clip in visual.Animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == "StudioHeadUpFreestyle") crawl = clip;
                if (clip.name == "WaterPoloEggbeater") tread = clip;
            }
            if (!crawl || !tread) return;
            var lip = new Vector3(bounds.max.x, pool.Waterline + .72f, bounds.center.z - 4f);
            copy = new PrematchCast.Athlete(athlete, null, athlete.transform, lip, false, null, true);
            inspection = new PrematchAquatic(copy,pool,water,lip,crawl,tread,style);
            orbit.EntrySubject = copy.Chest;
            liveAlignment = visual.alignmentRoot.gameObject;
            liveAlignment.SetActive(false);
            water.ResetPracticeEffects();
            entryTime = match.PresentationTime;
            lastEntryTime = 0f;
        }

        private void EndEntry()
        {
            if (inspection == null) return;
            if (orbit) orbit.EntrySubject = null;
            if (liveAlignment) liveAlignment.SetActive(true);
            copy.Dispose();
            if (copy.Root)
            {
                copy.Root.gameObject.SetActive(false);
                Destroy(copy.Root.gameObject);
            }
            inspection = null;
            copy = null;
        }
#endif

        private void OnDestroy()
        {
#if UNITY_EDITOR
            EndEntry();
#endif
            back?.Dispose();
        }
    }
}
