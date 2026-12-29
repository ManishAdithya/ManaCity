using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// Shows and hides a part of the screen with the timing of the brand: in 320 ms with a slide, out 200 ms.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Fade : MonoBehaviour
    {
        public Vector2 slide;
        CanvasGroup group;
        Vector2 home;
        float now, wait;
        bool shown, ready;

        void Ready()
        {
            if (ready) return;
            ready = true;
            group = GetComponent<CanvasGroup>();
            home = ((RectTransform)transform).anchoredPosition;
            shown = gameObject.activeSelf;
            now = shown ? 1 : 0;
        }
        public bool Shown { get { Ready(); return shown; } }
        public bool Gone { get { Ready(); return !shown && now<=0; } }
        /// Where it rests; moving it while it is shown is allowed.
        public Vector2 Home { get { Ready(); return home; } set { Ready(); home = value; Draw(); } }

        public void Show(bool on,bool atOnce = false,float after = 0)
        {
            Ready();
            if (on!=shown) wait = after;
            shown = on;
            if (on && !gameObject.activeSelf) gameObject.SetActive(true);
            if (atOnce) { now = on ? 1 : 0; wait = 0; }
            Draw();
        }
        void Update()
        {
            if (shown ? now>=1 : now<=0) { if (!shown) gameObject.SetActive(false); return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime,.05f);
            if ((wait -= dt)>0) return;
            now = Mathf.Clamp01(now+(shown ? dt/.32f : -dt/.2f));
            Draw();
        }
        void Draw()
        {
            float e = shown ? 1-Mathf.Pow(1-now,3.2f) : now*now;
            group.alpha = shown ? Mathf.Clamp01(now*1.8f) : now;
            group.blocksRaycasts = group.interactable = shown;
            ((RectTransform)transform).anchoredPosition = home+slide*(1-e);
            if (!shown && now<=0) gameObject.SetActive(false);
        }
    }
}
