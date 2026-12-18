#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.EventSystems;

namespace ToduStudios.WaterPolo
{
    // Commit on release so a drag cannot allocate repeated replacement casts.
    public sealed class StudioScrub : MonoBehaviour, IPointerUpHandler, IPointerDownHandler, IDragHandler
    {
        internal System.Action<float> Commit;
        public void OnPointerDown(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData) { }
        public void OnPointerUp(PointerEventData eventData)
        {
            var track=(RectTransform)transform;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(track,eventData.position,eventData.pressEventCamera,out var p))
                Commit?.Invoke(Mathf.InverseLerp(track.rect.xMin,track.rect.xMax,p.x));
        }
    }
}
#endif