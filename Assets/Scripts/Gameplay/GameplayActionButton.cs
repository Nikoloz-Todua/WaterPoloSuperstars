using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ToduStudios.WaterPolo
{
    public enum MobileMatchAction { Shoot,Pass,Sprint,Switch,Steal,Lob,Collect,Strategy,ShotMode,Fake,Block,Foul,RestartToss,RestartWater,RestartTaker }
    /// <summary>Pointer ownership supports real holds and simultaneous joystick/sprint/shoot touches.</summary>
    [DisallowMultipleComponent]
    public sealed class GameplayActionButton : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler,ICancelHandler,IDragHandler
    {
        [SerializeField] private MobileMatchControls controls;
        [SerializeField] private MobileMatchAction action;
        [SerializeField] private Graphic background;
        [SerializeField] private TMP_Text label;
        private float passPressedAt;
        private Vector2 passStart;
        private bool directedPass, lobGesture;
        [SerializeField] private bool contextual;
        [SerializeField] private Graphic inset;
        private Color baseColor;
        private int pointer=int.MinValue;
        private TouchControl fakeTouch;
        private int fakeTouchId;
        private bool available,initialized,availabilitySet;
        public MobileMatchAction Action=>action;
        public bool Available=>available;
        private void Awake(){baseColor=background.color;initialized=true;}
        internal void SetAction(MobileMatchAction next)
        {
            if (action != next) CancelInput();
            action = next;
            SetCaption(next == MobileMatchAction.Shoot && controls.ShotMode != ShotType.Normal && !controls.RestartMode
                ? (controls.ShotMode == ShotType.Skip ? "SHOOT\nSKIP" : "SHOOT\nHIGH")
                : next switch
                {
                    MobileMatchAction.Shoot => "SHOOT", MobileMatchAction.Pass => "PASS",
                    MobileMatchAction.Fake => "FAKE", MobileMatchAction.Foul => "FOUL",
                    MobileMatchAction.Steal => "STEAL", MobileMatchAction.Block => "BLOCK",
                    MobileMatchAction.RestartToss => "SELF\nTOSS", MobileMatchAction.RestartWater => "RELEASE\nTO WATER",
                    MobileMatchAction.RestartTaker => "CHANGE\nTAKER", _ => "SPRINT"
                });
        }
        private void RefreshColor()
        {
            bool pressed = pointer != int.MinValue;
            background.color = available ? (pressed ? Color.Lerp(baseColor, Color.white, .42f) : baseColor)
                : new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * .48f);
            if (inset != null) inset.color = pressed ? new Color(.03f,.09f,.16f,.19f) : new Color(.03f,.09f,.16f,.42f);
        }
        public void SetAvailable(bool value)
        {
            if(!initialized){baseColor=background.color;initialized=true;}
            if(availabilitySet && value==available)return;availabilitySet=true;available=value;
            label.color=value?Color.white:new Color(0.72f,0.8f,0.86f,0.85f);
            if(!value)CancelInput();
            RefreshColor();
        }
        public void SetCaption(string caption){if(label.text!=caption)label.text=caption;}
        public void OnPointerDown(PointerEventData e)
        {
            if(pointer!=int.MinValue || e.button!=PointerEventData.InputButton.Left || !available || !controls.CanUse(action))return;
            passStart=e.position;
            lobGesture=false;
            if (action == MobileMatchAction.Pass && controls.OpeningPass)
            {
                controls.ReleasePass(true);
                return;
            }
            if(action==MobileMatchAction.Pass){passPressedAt=Time.unscaledTime;directedPass=false;}
            else if(!controls.Begin(action))return;
            pointer=e.pointerId;
            if (action == MobileMatchAction.Fake && e is ExtendedPointerEventData touch && touch.pointerType == UIPointerType.Touch)
            {
                fakeTouch = touch.control?.parent as TouchControl;
                fakeTouchId = touch.touchId;
                if ((fakeTouch == null || fakeTouch.touchId.ReadValue() != fakeTouchId) && touch.device is Touchscreen screen)
                    foreach (var contact in screen.touches)
                    {
                        if (contact.touchId.ReadValue() != fakeTouchId) continue;
                        fakeTouch = contact;
                        break;
                    }
            }
            RefreshColor();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            pointer=int.MinValue;
            if (action==MobileMatchAction.Pass)
            {
                controls.ReleasePass(!directedPass && Time.unscaledTime-passPressedAt >= .32f);
                controls.EndPassAim();
            }
            else if (contextual && action == MobileMatchAction.Shoot)
            {
                CheckLob(e.position);
                if (lobGesture) controls.Begin(MobileMatchAction.Lob);
                else controls.End(action, !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, e.position, e.pressEventCamera));
            }
            else if (action == MobileMatchAction.Fake)
            {
                controls.End(action, fakeTouch != null && (!fakeTouch.device.added ||
                    fakeTouch.phase.ReadValue() == TouchPhase.Canceled));
                fakeTouch = null;
            }
            else controls.End(action,false);
            RefreshColor();
        }

        private void Update()
        {
            if (fakeTouch == null) return;
            if (!fakeTouch.device.added || fakeTouch.touchId.ReadValue() != fakeTouchId)
            {
                CancelInput();
                return;
            }
            var phase = fakeTouch.phase.ReadValue();
            if (phase == TouchPhase.Canceled || phase == TouchPhase.None)
                CancelInput();
            else if (phase == TouchPhase.Ended)
            {
                controls.End(MobileMatchAction.Fake, false);
                fakeTouch = null;
                pointer = int.MinValue;
                RefreshColor();
            }
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            if (contextual && action == MobileMatchAction.Shoot) CheckLob(e.position);
            if (action != MobileMatchAction.Pass) return;
            Vector2 delta = e.position - passStart;
            float threshold = Mathf.Max(12f, Screen.height * .035f);
            if (delta.sqrMagnitude < threshold * threshold) return;
            directedPass = true;
            controls.SetPassAim(delta);
        }
        private void CheckLob(Vector2 position)
        {
            if (controls.RestartMode) return;
            Vector2 delta = position - passStart;
            if (lobGesture || delta.y < Mathf.Max(18f, Screen.height * .075f) || delta.y < Mathf.Abs(delta.x) * 1.25f) return;
            lobGesture = true;
            controls.End(MobileMatchAction.Shoot, true);
        }

        public void OnPointerExit(PointerEventData e){if(!contextual && pointer==e.pointerId && action!=MobileMatchAction.Pass)CancelInput();}
        public void OnCancel(BaseEventData e)=>CancelInput();
        public void CancelInput()
        {if(pointer==int.MinValue)return;pointer=int.MinValue;fakeTouch=null;if(action==MobileMatchAction.Pass)controls.EndPassAim();controls.End(action,true);RefreshColor();}
        private void OnDisable()=>CancelInput();
    }
}
