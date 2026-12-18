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
            fixture.text = string.IsNullOrEmpty(competition) ? "WATER POLO SUPERSTARS" : competition;
            fixture.enabled = true;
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
            var badge=(RectTransform)monograms[index].transform.parent;
            if (!badge.GetComponentInChildren<FormationCardPlate>(true))
            {
                var rim=new GameObject("Club shield",typeof(RectTransform),typeof(FormationCardPlate));
                var rect=(RectTransform)rim.transform;
                rect.SetParent(badge,false);
                rect.SetAsFirstSibling();
                rect.sizeDelta=new Vector2(58,66);
                var graphic=rim.GetComponent<FormationCardPlate>();
                graphic.raycastTarget=false;
                graphic.Configure(team.accent,team.accent);
                if(badge.TryGetComponent<Image>(out var panel)) panel.enabled=false;
            }
        }

        public void Present(bool visible, float delta)
        {
            visibility = Mathf.MoveTowards(visibility, visible ? 1f : 0f, delta * 2.5f);
            float weight = Mathf.SmoothStep(0f, 1f, visibility);
            group.alpha = weight;
            float safeWidth = ((RectTransform)plate.parent).rect.width;
            plate.localScale = Vector3.one * Mathf.Clamp((safeWidth - 180f) / plate.rect.width, .56f, 1.38f);
            for(int i=0;i<2;i++)
            {
                var badge=(RectTransform)monograms[i].transform.parent;
                badge.anchoredPosition=new Vector2((i==0?-1:1)*Mathf.Lerp(332,278,weight),-10);
                badge.localScale=Vector3.one*Mathf.Lerp(.78f,1.25f,weight);
            }
            plate.anchoredPosition = new Vector2(0f, Mathf.Lerp(95f, 112f, weight));
        }

        public void ResetPlate()
        {
            visibility = group.alpha = 0f;
            plate.anchoredPosition = new Vector2(0f, 95f);
        }
    }
}
