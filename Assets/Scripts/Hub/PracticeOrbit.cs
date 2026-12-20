using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ToduStudios.WaterPolo.Hub
{
    [DefaultExecutionOrder(320)]
    public sealed class PracticeOrbit : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IScrollHandler, IInitializePotentialDragHandler
    {
        private static readonly string[] Frames = { "Body", "Shoulders", "Hands", "Legs" };
        private GameplayCamera gameplay;
        private PoolBounds pool;
        private Camera lens;
        private SwimmerIdentity athlete;
        private Vector3 focus;
        private float yaw, pitch = 15f, distance = 3.3f, gameplayFov;
        private int frame, dragPointer = int.MinValue;
        private float pinchDistance;
        public bool Inspecting { get; private set; }
#if UNITY_EDITOR
        internal Transform EntrySubject { get; set; }
#endif

        internal void Configure(GameplayCamera view, PoolBounds bounds)
        {
            gameplay = view;
            pool = bounds;
            lens = view.GetComponent<Camera>();
        }

        internal void Follow(SwimmerIdentity swimmer)
        {
            athlete = swimmer;
            focus = swimmer.transform.position;
        }

        internal void SetInspection(bool value)
        {
            Inspecting = value;
            if (value)
            {
                gameplayFov = lens.fieldOfView;
                gameplay.LockPracticeMovementFrame(true);
                gameplay.enabled = false;
                yaw = lens.transform.eulerAngles.y;
                lens.fieldOfView = 47f;
                focus = athlete.transform.position;
                gameObject.SetActive(true);
            }
            else
            {
                gameObject.SetActive(false);
                lens.fieldOfView = gameplayFov;
                gameplay.LockPracticeMovementFrame(false);
                gameplay.enabled = true;
                gameplay.SnapToTarget();
            }
        }

        internal string NextFocus()
        {
            frame = (frame + 1) % Frames.Length;
            distance = frame == 0 ? 3.3f : frame == 3 ? 2.1f : 1.45f;
            return Frames[frame];
        }

        private void LateUpdate()
        {
            if (!Inspecting || athlete == null) return;
#if UNITY_EDITOR
            if (EntrySubject)
            {
                Vector3 look = EntrySubject.position;
                look.y = Mathf.Max(pool.Waterline - .28f, look.y);
                var offset = new Vector3(-2.55f,1.18f,-3.1f);
                lens.transform.SetPositionAndRotation(look + offset, Quaternion.LookRotation(-offset));
                return;
            }
#endif
            var visual = athlete.Interaction.Visual;
            Vector3 root = athlete.transform.position;
            Vector3 target = frame switch
            {
                1 when visual != null => visual.UpperTorso,
                2 when visual != null && visual.RightHand != null => visual.RightHand.position,
                3 => root - athlete.transform.forward * .37f - Vector3.up * .42f,
                _ => root + Vector3.up * .04f
            };
            focus = Vector3.Lerp(focus, target, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = focus - rotation * Vector3.forward * distance;
            Vector3 limited = pool.ClampPosition(desired, .26f);
            desired.x = limited.x;
            desired.z = limited.z;
            desired.y = Mathf.Max(pool.Waterline - 1.05f, desired.y);
            lens.transform.SetPositionAndRotation(desired, Quaternion.LookRotation(focus - desired));
        }

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        private float ReadPinch()
        {
            var screen = Touchscreen.current;
            if (screen == null) return 0f;
            var zone = (RectTransform)transform;
            Vector2 first = default;
            bool found = false;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed || !RectTransformUtility.RectangleContainsScreenPoint(zone, touch.startPosition.ReadValue()))
                    continue;
                Vector2 point = touch.position.ReadValue();
                if (found) return Vector2.Distance(first, point);
                first = point;
                found = true;
            }
            return 0f;
        }

        private void Update()
        {
            float next = ReadPinch();
            if (next > 8f && pinchDistance > 8f) Zoom(Mathf.Log(pinchDistance / next));
            pinchDistance = next;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (dragPointer == int.MinValue) dragPointer = data.pointerId;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != dragPointer || data is ExtendedPointerEventData { pointerType: UIPointerType.Touch } && ReadPinch() > 8f)
                return;
            yaw = Mathf.Repeat(yaw - data.delta.x * .33f, 360f);
            pitch = Mathf.Clamp(pitch + data.delta.y * .25f, -28f, 73f);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == dragPointer) dragPointer = int.MinValue;
        }

        public void OnScroll(PointerEventData data) => Zoom(-Mathf.Clamp(data.scrollDelta.y, -1f, 1f) * .14f);
        private void Zoom(float step) => distance = Mathf.Clamp(distance * Mathf.Exp(step), 1.02f, 8.2f);
        private void OnDisable() { dragPointer = int.MinValue; pinchDistance = 0f; }
    }
}
