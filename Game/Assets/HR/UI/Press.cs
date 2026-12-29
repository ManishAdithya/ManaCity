using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class Press : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action over, click, leave;
        /// Position inside the area, 0..1 from the left, for sliders.
        public Action<float> clickAt;
        public bool Down { get; private set; }
        public bool Over { get; private set; }
        public void OnPointerEnter(PointerEventData e) { Over = true; if (e.delta.sqrMagnitude>0) over?.Invoke(); }
        public void OnPointerExit(PointerEventData e) { Over = Down = false; leave?.Invoke(); }
        public void OnPointerDown(PointerEventData e) => Down = e.button==PointerEventData.InputButton.Left;
        public void OnPointerUp(PointerEventData e) => Down = false;
        void OnDisable() => Over = Down = false;
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button!=PointerEventData.InputButton.Left) return;
            over?.Invoke();
            if (clickAt!=null)
            {
                var r = (RectTransform)transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out var p);
                clickAt(Mathf.InverseLerp(r.rect.xMin,r.rect.xMax,p.x));
            }
            click?.Invoke();
        }
    }
}
