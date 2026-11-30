using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ToduStudios.WaterPolo
{
    [DisallowMultipleComponent]
    public sealed class SubstitutionCoachPanel : MonoBehaviour
    {
        [SerializeField] PrototypeMatch match;
        [SerializeField] MatchMenuController menu;
        [SerializeField] TMP_FontAsset font;
        RectTransform panel;
        TMP_Text heading, outgoing, incoming, accept, decline;
        float completedUntil;
        string lastOut, lastIn;

        void Start()
        {
            if (match == null || menu == null) { enabled = false; return; }
            panel = Rect((RectTransform)transform, "Coach substitution prompt", new Vector2(25f, -16f), new Vector2(430f, 171f));
            panel.anchorMin = panel.anchorMax = new Vector2(0f, .81f);
            panel.pivot = new Vector2(0f, 1f);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(.025f, .077f, .139f, .96f);
            background.raycastTarget = false;
            heading = Text(panel, "Reason", new Vector2(0f, 52f), new Vector2(386f, 33f), font, 22f);
            heading.color = new Color(.39f, .85f, 1f);
            outgoing = Text(panel, "Outgoing athlete", new Vector2(0f, 16f), new Vector2(394f, 34f), font, 18f);
            incoming = Text(panel, "Incoming athlete", new Vector2(0f, -20f), new Vector2(394f, 34f), font, 18f);
            accept = MakeButton(panel, "Accept", new Vector2(-101f, -60f), new Vector2(180f, 38f), font,
                () => match.Rules.ResolveSubstitutionOffer(true));
            decline = MakeButton(panel, "Decline", new Vector2(101f, -60f), new Vector2(180f, 38f), font,
                () => match.Rules.ResolveSubstitutionOffer(false));
            accept.text = "ACCEPT";
            decline.text = "DECLINE";
            panel.gameObject.SetActive(false);
            match.Rules.SubstitutionCompleted += Completed;
        }

        void OnDestroy()
        {
            if (match != null && match.Rules != null) match.Rules.SubstitutionCompleted -= Completed;
        }

        void Completed(SwimmerIdentity slot, string oldName, string newName)
        {
            lastOut = "OUT  " + oldName;
            lastIn = "IN  " + newName;
            completedUntil = match.PresentationTime + 3.4f;
        }

        void LateUpdate()
        {
            if (panel == null) return;
            var offer = match.Rules.CoachOffer;
            bool complete = match.PresentationTime < completedUntil && match.IsPlaying;
            bool visible = !menu.Visible && !match.GoalPresentationActive && (offer.HasValue || complete);
            if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
            if (!visible) return;
            if (offer is SubstitutionOffer cue)
            {
                heading.text = cue.Reason switch
                {
                    SubstitutionReason.Exclusion => "COACH · EXCLUSION REPLACEMENT",
                    SubstitutionReason.Fatigue => "COACH · LOW STAMINA",
                    SubstitutionReason.PersonalFouls => "COACH · PERSONAL FOULS",
                    _ => "MANDATORY REPLACEMENT"
                };
                outgoing.text = "OUT  " + cue.OutgoingDetails;
                incoming.text = "IN  " + cue.IncomingDetails;
            }
            else
            {
                heading.text = "SUBSTITUTION";
                outgoing.text = lastOut;
                incoming.text = lastIn;
            }
            accept.transform.parent.gameObject.SetActive(offer.HasValue);
            decline.transform.parent.gameObject.SetActive(offer is { Mandatory: false });
        }

        static RectTransform Rect(RectTransform parent, string objectName, Vector2 position, Vector2 size)
        {
            var child = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            child.anchorMin = child.anchorMax = new Vector2(.5f, .5f);
            child.anchoredPosition = position;
            child.sizeDelta = size;
            return child;
        }

        static TMP_Text Text(RectTransform parent, string objectName, Vector2 position, Vector2 size,
            TMP_FontAsset useFont, float sizePt)
        {
            var label = Rect(parent, objectName, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            if (useFont != null) label.font = useFont;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = label.fontSizeMax = sizePt;
            label.fontSizeMin = 14f;
            label.enableAutoSizing = true;
            label.raycastTarget = false;
            return label;
        }

        internal static TMP_Text MakeButton(RectTransform parent, string objectName, Vector2 position, Vector2 size,
            TMP_FontAsset useFont, UnityEngine.Events.UnityAction action)
        {
            var child = Rect(parent, objectName, position, size);
            var image = child.gameObject.AddComponent<Image>();
            image.color = new Color(.08f, .27f, .47f);
            var button = child.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            return Text(child, "Label", Vector2.zero, size - new Vector2(10f, 4f), useFont, 18f);
        }
    }
}
