using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// The button of the kit in its three weights, with its pictures for pointing, pressing and being unavailable.
    public sealed class KitButton : MonoBehaviour
    {
        public Image face;
        public Press area;
        public TextMeshProUGUI label;
        public KeyCap cap;
        public string look = "secondary";
        public bool usable = true;
        public Action click;
        string now;
        void Awake() => area.click = () => { if (usable) click?.Invoke(); };
        void Update()
        {
            string want = look+"-"+(!usable ? "disabled" : area.Down ? "pressed" : area.Over ? "hover" : "default");
            if (want==now) return;
            now = want;
            face.sprite = Kit.Main.Sprite("Buttons/"+want);
            Color text = !usable ? (Color)Palette.Granite : look=="quiet" ? (Color)Palette.Ivory : (Color)Palette.Asphalt;
            label.color = text;
            label.rectTransform.anchoredPosition = new Vector2(label.rectTransform.anchoredPosition.x,Base-(area.Down && usable ? 6 : 0));
            if (cap) cap.Look(look=="quiet" ? "key-default" : "key-on-amber",usable ? Color.white : Make.Alpha(Color.white,.35f),text);
        }
        float home = float.NaN;
        float Base => float.IsNaN(home) ? home = label.rectTransform.anchoredPosition.y : home;
    }
}
