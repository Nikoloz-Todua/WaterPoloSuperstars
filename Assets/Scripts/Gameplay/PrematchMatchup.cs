using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ToduStudios.WaterPolo
{
    public sealed class PrematchMatchup : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform plate;
        [SerializeField] TMP_Text fixture;
        [SerializeField] TMP_Text[] names, monograms;
        [SerializeField] Image[] crests, accents;
        float visibility;

        public void Bind(PrematchTeamIdentity human, PrematchTeamIdentity opponent, string competition)
        {
            Set(0, human);
            Set(1, opponent);
            fixture.text = competition;
            fixture.enabled = !string.IsNullOrEmpty(competition);
            ResetPlate();
        }

        void Set(int index, PrematchTeamIdentity team)
        {
            names[index].text = team.displayName;
            accents[index].color = team.accent;
            crests[index].sprite = team.crest;
            crests[index].enabled = team.crest != null;
            monograms[index].text = team.emblem;
            monograms[index].enabled = team.crest == null;
            monograms[index].color = team.accent;
        }

        public void Present(bool visible, float delta)
        {
            visibility = Mathf.MoveTowards(visibility, visible ? 1f : 0f, delta * 2.5f);
            float weight = Mathf.SmoothStep(0f, 1f, visibility);
            group.alpha = weight;
            float safeWidth = ((RectTransform)plate.parent).rect.width;
            plate.localScale = Vector3.one * Mathf.Clamp((safeWidth - 310f) / plate.rect.width, .52f, 1f);
            plate.anchoredPosition = new Vector2(0f, Mathf.Lerp(95f, 112f, weight));
        }

        public void ResetPlate()
        {
            visibility = group.alpha = 0f;
            plate.anchoredPosition = new Vector2(0f, 95f);
        }
    }
}
