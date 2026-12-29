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
        float clock, share, over, worst, total, named = 1;
        int frames, calm;
        /// The drawing of the name is finished.
        public bool Drawn => !splash || clock>=Ends;
        /// The road has taken over from the name; from here on a slow frame does not show.
        public bool OnTheRoad => !splash || over>=1;
        const float Ends = 1.75f, Stays = 2.35f;
        static int tips;

        public override void Show()
        {
            clock = share = over = worst = total = 0;
            frames = calm = 0;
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
        static float Ease(float t,float from,float length) { t = Mathf.Clamp01((t-from)/length); return t*t*(3-2*t); }
        /// The letters are painted from left to right and the shade drops into place behind them, as in the brand's logo motion.
        void Draw(float t)
        {
            latin.fillAmount = Ease(t,.1f,.85f);
            telugu.fillAmount = Ease(t,.65f,.55f);
            float s = Mathf.Clamp01((t-1.05f)/.6f), e = 1-Mathf.Pow(1-s,3);
            shade.color = Make.Alpha(Color.white,Mathf.Clamp01(s*3));
            shade.rectTransform.anchoredPosition = new Vector2(-14,14)*(1-e);
        }
        void Kerb(float part)
        {
            for (int i=0; i<kerb.Length; i++)
                kerb[i].color = (i+.5f)/kerb.Length<part ? i%2==0 ? Palette.Amber : Palette.Ivory : Palette.Off;
        }
        /// Every frame moves the drawing on by at most a thirtieth of a second: a slow frame delays it but never makes it jump.
        void Update()
        {
            float real = Time.unscaledDeltaTime, dt = Mathf.Min(real,1/30f);
            if (splash)
            {
                // the first frames of a program are uneven, so the drawing waits for a few good ones
                if (clock==0 && calm<4 && ++frames<60) { calm = real<.03f ? calm+1 : 0; return; }
                if (clock<Ends)
                {
                    clock += dt;
                    total += real;
                    worst = Mathf.Max(worst,real);
                    Draw(clock);
                    if (clock>=Ends) Debug.Log($"HR SPLASH drawn in {total:F2} s, slowest frame {worst*1000:F0} ms");
                    return;
                }
                // the name stands for a moment, then the road takes over while the city is read
                if ((clock += dt)<Stays) return;
                over = Mathf.MoveTowards(over,1,dt/.4f);
                brand.alpha = 1-over;
                road.alpha = over;
                if (Streets.Map && place.text.Length==0) { string where = Streets.Map.names[Streets.Map.selected]; place.text = where; placeTelugu.Set(where); named = 0; }
                if (named<1) { named = Mathf.MoveTowards(named,1,dt/.3f); place.color = Make.Alpha(place.color,named); placeTelugu.picture.color = Make.Alpha(placeTelugu.picture.color,named); }
            }
            if (!Open) return;
            // reading the city is the first tenth, setting it up the second, the streets around the start the rest
            share = Mathf.MoveTowards(share,Flow.Started ? .2f+.8f*Hub.WorldLoaded() : Bootstrap.Read ? .2f : .1f,dt*(Flow.Started ? 1.6f : .12f));
            Kerb(share);
        }
        public bool Finished => share>=.999f && (!splash || over>=1);
    }
}
