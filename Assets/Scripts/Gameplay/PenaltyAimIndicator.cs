using TMPro;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    [DefaultExecutionOrder(220)]
    public sealed class PenaltyAimIndicator : MonoBehaviour
    {
        public PrototypeMatch match;
        public PlayerSelection selection;
        public Camera lens;
        public TMP_Text mark;
        private static readonly Color PenaltyColor = new(1f, .79f, .32f);
        private static readonly Color PassColor = new(.46f, .95f, 1f);
        private int displayedCap = -1;
        private void Awake()
        {
            mark.fontSize = 32f;
            mark.outlineColor = new Color32(3, 14, 22, 255);
            mark.outlineWidth = .19f;
        }
        void LateUpdate()
        {
            var rules = match.Rules;
            bool penalty = match.Phase is MatchPhase.PenaltySetup or MatchPhase.PenaltyReady;
            bool visible = rules.HumanRestart && match.GameplayView.enabled && (penalty || rules.OrdinaryFreeThrow);
            mark.enabled = visible;
            if (!visible) return;
            var receiver = penalty ? null : rules.RestartPassTarget;
            Vector3 point = penalty ? rules.PenaltyAimPoint : receiver != null
                ? receiver.Motor.Position + Vector3.up * .92f
                : rules.Taker.Motor.Position + rules.RestartAim * 3.4f + Vector3.up * .28f;
            Vector3 screen = lens.WorldToScreenPoint(point);
            var safe = Screen.safeArea;
            const float inset = 20f;
            if (screen.z <= 0f || screen.x < safe.xMin + inset || screen.x > safe.xMax - inset ||
                screen.y < safe.yMin + inset || screen.y > safe.yMax - inset)
            { mark.enabled = false; return; }
            mark.color = penalty ? PenaltyColor : PassColor;
            int cap = receiver != null ? receiver.CapNumber : 0;
            if (displayedCap != cap)
            {
                displayedCap = cap;
                mark.text = cap > 0 ? $"#{cap}" : "+";
            }
            mark.rectTransform.position = screen;
        }
    }
}
