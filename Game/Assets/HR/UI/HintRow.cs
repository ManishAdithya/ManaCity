using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// A row of keys with what they do.
    public sealed class HintRow : MonoBehaviour
    {
        readonly System.Collections.Generic.List<KeyCap> caps = new();
        readonly System.Collections.Generic.List<TextMeshProUGUI> texts = new();
        public float Width { get; private set; }
        /// From the right end instead of the left one.
        public bool right;

        public void Set(params (KeyCode[] keys,string what)[] hints)
        {
            float x = 0;
            int c = 0, t = 0;
            foreach (var (keys,what) in hints)
            {
                if (x>0) x += 32;
                foreach (var key in keys)
                {
                    if (key==KeyCode.None) continue;
                    if (c==caps.Count) caps.Add(Make.Key(transform,0,0));
                    var cap = caps[c++];
                    cap.gameObject.SetActive(true);
                    // mouse actions are written on a key as well, as in the drawings
                    cap.Set(key,key==KeyCode.Mouse0 ? "Click" : key==KeyCode.Mouse1 ? "Drag" : key==KeyCode.Mouse2 ? "Scroll" : null);
                    cap.frame.rectTransform.anchoredPosition = new Vector2(x,0);
                    x += cap.Width+6;
                }
                x += 8;
                if (t==texts.Count) texts.Add(Make.Text(transform,"",0,28,24,Face.Body,Palette.Ivory));
                var text = texts[t++];
                text.gameObject.SetActive(true);
                text.text = what;
                text.rectTransform.anchoredPosition = new Vector2(x,text.rectTransform.anchoredPosition.y);
                x += text.GetPreferredValues().x;
            }
            for (; c<caps.Count; c++) caps[c].gameObject.SetActive(false);
            for (; t<texts.Count; t++) texts[t].gameObject.SetActive(false);
            Width = x;
            var r = (RectTransform)transform;
            r.sizeDelta = new Vector2(x,40);
        }
    }
}
