using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class SettingRow : MonoBehaviour
    {
        public Press area;
        public TextMeshProUGUI label;
        public Stepper stepper;
        public Image[] blocks;
        public RectTransform handle;
        public Press slider;
        public Image toggle;
        public Press toggleArea;
        public GameObject line;
        [System.NonSerialized] public HR.Game.Settings.Entry entry;
        static readonly Color32 DarkOff = new(184,122,14,255);

        public void Bind(HR.Game.Settings.Entry e)
        {
            entry = e;
            label.text = e.label;
            if (stepper) stepper.step = by => HR.Game.Settings.Step(e.id,by);
            if (slider) slider.clickAt = x => HR.Game.Settings.Set(e.id,Mathf.RoundToInt(Mathf.Lerp(e.Bottom,e.Top,x)));
            if (toggleArea) toggleArea.click = () => HR.Game.Settings.Step(e.id,1);
        }
        public void Draw(bool chosen)
        {
            int v = entry.kind==Kind.Slider ? Mathf.RoundToInt(HR.Game.Settings.Part(entry.id)*HR.Game.Settings.Steps) : HR.Game.Settings.Get(entry.id);
            label.color = chosen ? Palette.Asphalt : Palette.Ivory;
            line.SetActive(!chosen);
            if (stepper) { stepper.value.text = HR.Game.Settings.Text(entry); stepper.Tint(chosen ? Palette.Asphalt : Palette.Ivory); }
            if (handle)
            {
                for (int i=0; i<blocks.Length; i++)
                    blocks[i].color = i<v ? i%2==0 ? chosen ? Palette.Asphalt : Palette.Amber : Palette.Ivory : chosen ? DarkOff : Palette.Off;
                handle.anchoredPosition = new Vector2(v*19.2f-7,handle.anchoredPosition.y);
                handle.GetComponent<Image>().color = chosen ? Palette.Asphalt : Palette.Ivory;
            }
            if (toggle)
            {
                toggle.sprite = Kit.Main.Sprite(v>0 ? "Settings/switch-on" : "Settings/switch-off");
                toggle.color = chosen ? Palette.Asphalt : Color.white;
            }
        }
    }
}
