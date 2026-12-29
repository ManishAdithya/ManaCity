using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// The first thing on the screen: the name of the game, then the way into the city with real progress.
    public sealed class LoadingView : View
    {
        public CanvasGroup brand, road;
        public Image shade, latin, telugu;
        public TextMeshProUGUI place, tip;
        public TeluguName placeTelugu;
        public Image[] kerb;
        public bool splash;
        float began, share;
        static int tips;

        public override void Show()
        {
            began = Time.unscaledTime;
            share = 0;
            brand.alpha = splash ? 1 : 0;
            road.alpha = splash ? 0 : 1;
            string where = Streets.Map ? Streets.Map.names[Streets.Map.selected] : "";
            place.text = where;
            placeTelugu.Set(where);
            tip.text = Tip();
            Kerb(0);
            fade.Show(true,true);
            Draw(splash ? 0 : 9);
        }
        static string Tip()
        {
            string K(Act a) => Keys.Name(Keys.Shown(a));
            string[] all =
            {
                "Keep left. The divider is on your right.",
                $"Stuck? {K(Act.Reverse)} rolls the motorcycle back and puts the auto in reverse.",
                $"{K(Act.Map)} opens the map. Pick any place and ride there.",
                $"Hold {K(Act.LookBack)} to look back before you change lanes.",
                $"{K(Act.Replay)} shows your last minute again, {K(Act.Cinematic)} from outside.",
                "Use both brakes. The front one stops you, the rear one steadies you."
            };
            return all[tips++%all.Length];
        }
        /// The letters are painted one after the other and the shade drops into place behind them, as in the brand's logo motion.
        void Draw(float t)
        {
            latin.fillAmount = Mathf.Clamp01(Mathf.Floor(t/.055f+1)/10);
            telugu.fillAmount = Mathf.Clamp01(Mathf.Floor((t-.55f)/.07f+1)/3);
            float s = Mathf.Clamp01((t-.8f)/.4f), e = 1-Mathf.Pow(1-s,3);
            shade.color = Make.Alpha(Color.white,s>0 ? 1 : 0);
            shade.rectTransform.anchoredPosition = new Vector2(-14,14)*(1-e);
        }
        void Kerb(float part)
        {
            for (int i=0; i<kerb.Length; i++)
                kerb[i].color = (i+.5f)/kerb.Length<part ? i%2==0 ? Palette.Amber : Palette.Ivory : Palette.Off;
        }
        public void Step(float loaded)
        {
            float t = Time.unscaledTime-began;
            if (splash)
            {
                Draw(t);
                // the name stands for a moment before the road takes over
                float over = Mathf.Clamp01((t-1.9f)/.35f);
                brand.alpha = 1-over;
                road.alpha = over;
                if (Streets.Map && place.text.Length==0) { string where = Streets.Map.names[Streets.Map.selected]; place.text = where; placeTelugu.Set(where); }
            }
            share = Mathf.MoveTowards(share,loaded,Time.unscaledDeltaTime*1.6f);
            Kerb(share);
        }
        public bool Finished => share>=.999f && (!splash || Time.unscaledTime-began>2.6f);
    }
}
