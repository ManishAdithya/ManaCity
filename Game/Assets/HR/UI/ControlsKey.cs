using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// The button at the top of every screen that opens the list of keys. While riding it hangs under the name of the place.
    public sealed class ControlsKey : MonoBehaviour
    {
        public CanvasScaler scaler;
        public Fade fade;
        public Press area;
        public Image icon;
        public TextMeshProUGUI label;
        public KeyCap cap;
        KeyCode shown = KeyCode.None;
        bool lit;

        void Awake() => Look(false);
        /// Where it hangs, from the top right corner of the 1920 x 1080 drawing.
        public void Place(bool on,float right,float top,float size)
        {
            if (on) { fade.Home = new Vector2(-right,-top); scaler.referenceResolution = new Vector2(1920,1080)/size; }
            if (fade.Shown!=on) fade.Show(on);
            if (!on) return;
            var key = Keys.Shown(Act.Controls);
            if (key!=shown || cap.gameObject.activeSelf!=(key!=KeyCode.None)) { shown = key; cap.gameObject.SetActive(key!=KeyCode.None); if (key!=KeyCode.None) cap.Set(key); Fit(); }
            if (area.Over!=lit) Look(area.Over);
        }
        void Look(bool on)
        {
            lit = on;
            Color c = on ? Palette.Amber : Palette.Ivory;
            icon.color = label.color = c;
            cap.Look("key-default",on ? (Color)Palette.Amber : Color.white,c);
        }
        void Fit()
        {
            float x = 64+label.GetPreferredValues().x+16;
            if (cap.gameObject.activeSelf) { cap.frame.rectTransform.anchoredPosition = new Vector2(x,cap.frame.rectTransform.anchoredPosition.y); x += cap.Width+10; }
            ((RectTransform)transform).sizeDelta = new Vector2(x,60);
        }
    }
}
