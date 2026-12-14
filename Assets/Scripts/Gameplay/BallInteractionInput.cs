using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ToduStudios.WaterPolo
{
    [DisallowMultipleComponent, RequireComponent(typeof(SwimmerBallInteraction))]
    public sealed class BallInteractionInput : MonoBehaviour
    {
        private SwimmerBallInteraction interaction;
        private InputAction collect;
        private InputAction shoot;
        private InputAction pass;
        private InputAction steal;
        private InputAction hold;
        private InputAction skipModifier, highModifier, wetModifier;
        private SwimmerPassing passing;
        private SwimmerSteal stealing;
        private ShotCharge charge;
        private bool blockShootUntilRelease;
        private InputAction fake, block, foul;
        private bool fakeWasHeld;
        private SwimmerCombatActions combat;
        private SwimmerIdentity identity;
        private int enabledFrame;
        private InputAction lob;
        private LobPassing lobPassing;
        private static readonly Unity.Profiling.ProfilerMarker RestartInput = new("WaterPolo.RestartInput");

        private void Awake()
        {
            interaction = GetComponent<SwimmerBallInteraction>();
            passing = GetComponent<SwimmerPassing>();
            stealing = GetComponent<SwimmerSteal>();
            charge = GetComponent<ShotCharge>();
            combat = GetComponent<SwimmerCombatActions>();
            identity = GetComponent<SwimmerIdentity>();
            fake = new InputAction("PumpFake", InputActionType.Button, "<Keyboard>/j");
            block = new InputAction("ManualBlock", InputActionType.Button, "<Keyboard>/k");
            foul = new InputAction("ContactChallenge", InputActionType.Button, "<Keyboard>/h");
            lobPassing=GetComponent<LobPassing>();lob=new InputAction("LobPass",InputActionType.Button,"<Keyboard>/l");
            collect = new InputAction("CollectBall", InputActionType.Button, "<Keyboard>/e");
            collect.AddBinding("<Gamepad>/buttonWest");
            shoot = new InputAction("ShootBall", InputActionType.Button, "<Keyboard>/space");
            shoot.AddBinding("<Gamepad>/buttonSouth");
            pass = new InputAction("PassBall", InputActionType.Button, "<Keyboard>/b");
            pass.AddBinding("<Gamepad>/buttonNorth");
            steal = new InputAction("AttemptSteal", InputActionType.Button, "<Keyboard>/f");
            hold = new InputAction("IntentionalHold", InputActionType.Button, "<Keyboard>/g");
            skipModifier=new InputAction("SkipShotModifier",InputActionType.Button,"<Keyboard>/q");
            wetModifier=new InputAction("WetPassModifier",InputActionType.Button,"<Keyboard>/q");
            wetModifier.AddBinding("<Gamepad>/leftShoulder");
            highModifier=new InputAction("HighShotModifier",InputActionType.Button,"<Keyboard>/r");
        }

        private void OnEnable()
        {
            collect.Enable();
            shoot.Enable();
            pass.Enable();
            steal.Enable();
            hold.Enable();
            skipModifier.Enable();highModifier.Enable();wetModifier.Enable();
            lob.Enable();
            fake.Enable(); block.Enable(); foul.Enable();
            fakeWasHeld = false;
            foreach (var control in fake.controls)
                if (control is ButtonControl button && button.isPressed) fakeWasHeld = true;
            enabledFrame = Time.frameCount;
            blockShootUntilRelease = false;
            foreach (var control in shoot.controls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.isPressed)
                    blockShootUntilRelease = true;
        }

        private void Update()
        {
            // A control handoff must not replay another athlete's button press/held charge.
            if (interaction.Ball.Match != null && interaction.Ball.Match.IsPaused)
            {
                fakeWasHeld = fake.IsPressed();
                return;
            }
            if (Time.frameCount == enabledFrame) return;
            var match = interaction.Ball.Match;
            var rules = match != null ? match.Rules : null;
            if (match != null && match.IsPeriodSprint)
            {
                if (match.IsSprintRace && pass.WasPressedThisFrame()) passing?.TryPass();
                if (match.IsSprintRace && foul.WasPressedThisFrame()) combat?.BeginChallenge(true);
                return;
            }
            if (rules != null && rules.IsRulePhase)
            {
                using var sample = RestartInput.Auto();
                charge?.CancelCharge();
                if (!shoot.IsPressed()) blockShootUntilRelease = false;
                var keyboard = Keyboard.current;
                if (rules.HumanRestart && rules.Taker == identity)
                {
                    if (rules.IsPenalty)
                    {
                        if (!blockShootUntilRelease && shoot.WasPressedThisFrame()) rules.TryHumanPenaltyShot();
                    }
                    else if (pass.WasPressedThisFrame()) passing?.TryPass();
                    else if (lob.WasPressedThisFrame()) lobPassing?.TryPass();
                    else if (keyboard != null && keyboard.tKey.wasPressedThisFrame) rules.TryPutRestartInPlay(true);
                    else if (keyboard != null && keyboard.yKey.wasPressedThisFrame) rules.TryPutRestartInPlay(false);
                    else if (keyboard != null && keyboard.tabKey.wasPressedThisFrame ||
                        Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame) rules.CycleRestartTarget();
                }
                else if (block.WasPressedThisFrame() && rules.RestartBlockAllowed(identity)) combat?.BeginBlock(this);
                else if (block.WasReleasedThisFrame()) combat?.EndBlock(this);
                return;
            }
            if (combat != null)
            {
                bool held = fake.IsPressed();
                if (!fakeWasHeld && (held || fake.WasPressedThisFrame())) combat.BeginFake(this);
                if (!held && (fakeWasHeld || fake.WasReleasedThisFrame())) combat.EndFake(this);
                fakeWasHeld = held;
                if (block.WasPressedThisFrame()) combat.BeginBlock(this);
                if (block.WasReleasedThisFrame()) combat.EndBlock(this);
                if (foul.WasPressedThisFrame()) combat.BeginChallenge(true);
            }
            if (blockShootUntilRelease)
            {
                if (!shoot.IsPressed()) blockShootUntilRelease = false;
            }
            else if (shoot.WasPressedThisFrame())
                charge?.BeginCharge(skipModifier.IsPressed()?ShotType.Skip:highModifier.IsPressed()?ShotType.High:ShotType.Normal);
            if (!blockShootUntilRelease && shoot.WasReleasedThisFrame())
                charge?.ReleaseCharge();
            else if (pass.WasPressedThisFrame())
            { charge?.CancelCharge(); passing?.TryPass(wetModifier.IsPressed()?PassDelivery.Wet:PassDelivery.Dry); }
            else if(lob.WasPressedThisFrame())
            {charge?.CancelCharge();lobPassing?.TryPass();}
            else if (steal.WasPressedThisFrame())
            {
                if (combat != null) combat.BeginChallenge(false);
                else stealing?.TrySteal();
            }
            else if (hold.WasPressedThisFrame())
                identity.Rules?.TryHold(identity);
            else if (collect.WasPressedThisFrame())
                interaction.TryCollect();
        }

        public void ResetAfterMenu()
        {
            charge?.CancelCharge(); enabledFrame = Time.frameCount;
            blockShootUntilRelease = shoot != null && shoot.IsPressed();
            fakeWasHeld = fake != null && fake.IsPressed();
            combat?.EndFake(this, true);
        }

        private void OnApplicationFocus(bool focused) { if (!focused && isActiveAndEnabled) ResetAfterMenu(); }
        private void OnApplicationPause(bool paused) { if (paused && isActiveAndEnabled) ResetAfterMenu(); }

        private void OnDisable()
        {
            charge?.CancelCharge();
            combat?.EndFake(this,true); combat?.EndBlock(this,true);
            fake?.Disable(); block?.Disable(); foul?.Disable();
            collect?.Disable();
            shoot?.Disable();
            pass?.Disable();
            steal?.Disable();
            hold?.Disable();
            skipModifier?.Disable();highModifier?.Disable();wetModifier?.Disable();
            lob?.Disable();
        }

        private void OnDestroy()
        {
            fake?.Dispose(); block?.Dispose(); foul?.Dispose();
            collect?.Dispose();
            shoot?.Dispose();
            pass?.Dispose();
            steal?.Dispose();
            hold?.Dispose();
            skipModifier?.Dispose();highModifier?.Dispose();wetModifier?.Dispose();
            lob?.Dispose();
        }
    }
}
