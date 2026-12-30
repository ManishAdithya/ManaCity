using System;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public enum Setting { Quality, Pace, Window, Brightness, Shake, Display, Size, Hints, Turning, Telugu, Volume, Engine, Wind, Horns, Hour, Monsoon, Crowd, PhotoFov }
    public enum Kind { Choice, Slider, Switch }

    /// Player settings. Each one is applied as soon as it changes and kept in PlayerPrefs.
    public static class Settings
    {
        public const int Steps = 20; // blocks on a slider
        public sealed class Entry
        {
            public Setting id; public Kind kind; public string label, about; public string[] choices; public int normal;
            public int Bottom => id==Setting.PhotoFov ? 12 : 0;
            public int Top => id==Setting.PhotoFov ? 100 : kind==Kind.Slider ? Steps : kind==Kind.Switch ? 1 : choices.Length-1;
        }

        public static readonly Entry[] Display =
        {
            new() { id=Setting.Quality, label="Picture quality", choices=new[] { "Low","Medium","High" }, normal=2, about="How far and how finely the city is drawn. High is made for a laptop like an RTX 3050 at 1080p." },
            new() { id=Setting.Pace, label="Frame pace", choices=new[] { "As fast as possible","Steady 60" }, normal=1, about="Steady 60 shows every picture for the same time. Motion is even and the laptop stays cooler." },
            new() { id=Setting.Window, label="Screen", choices=new[] { "Window 720p","Window 1080p","Full screen" }, normal=2, about="Full screen uses the size of your display." },
            new() { id=Setting.Brightness, kind=Kind.Slider, label="Brightness", normal=10, about="How bright the city looks. The middle is how it was made." },
            new() { id=Setting.Shake, kind=Kind.Slider, label="Camera shake", normal=10, about="How much the view trembles with the engine and bad roads. Set it to zero if it makes you feel unwell." },
            new() { id=Setting.Display, label="Riding display", choices=new[] { "Hidden","Only what helps","Full" }, normal=2, about="What is shown while you ride. Only what helps keeps the speed and the next turn." },
            new() { id=Setting.Size, label="Display size", choices=new[] { "70%","80%","90%","100%","110%","120%","130%" }, normal=3, about="Size of the panels shown while you ride." },
            new() { id=Setting.Hints, label="Key hints", choices=new[] { "Off","When useful","Always" }, normal=1, about="Small reminders of the keys, above the speed." },
            new() { id=Setting.Turning, kind=Kind.Switch, label="Minimap turns with the bike", normal=1, about="On, the way ahead is always up. Off, north is always up." },
            new() { id=Setting.Telugu, kind=Kind.Switch, label="Place names in Telugu", normal=1, about="Shows the names of areas in Telugu next to the English ones." }
        };
        public static readonly Entry[] Sound =
        {
            new() { id=Setting.Volume, kind=Kind.Slider, label="Overall volume", normal=20, about="Everything you hear in the game." },
            new() { id=Setting.Engine, kind=Kind.Slider, label="Engine", normal=20, about="Your own engine." },
            new() { id=Setting.Wind, kind=Kind.Slider, label="Wind, tyres and bumps", normal=20, about="Air at speed, tyres in hard corners and braking, and knocks." },
            new() { id=Setting.Horns, kind=Kind.Slider, label="Horns", normal=20, about="Your horn and the horns of the traffic around you." }
        };

        public static readonly Entry[] Air =
        {
            new() { id=Setting.Hour, label="Time of day", choices=new[] { "Morning","Evening","Sunset","Night" }, normal=1, about="When you ride. It changes at once, also in the middle of a ride. At night the street lamps, shops and head lights are on." },
            new() { id=Setting.Monsoon, label="Monsoon rain", kind=Kind.Switch, about="Rain, standing water and far thunder, at any time of day. Wet roads need a little more room to stop." },
            new() { id=Setting.Crowd, label="Traffic", choices=new[] { "Quiet","Usual","Rush hour" }, normal=1, about="How many vehicles share the road with you. There is no clock in any of them." },
            new() { id=Setting.PhotoFov, label="Photo lens", kind=Kind.Slider, normal=55, about="The lens photo mode starts with, from a long lens on the left to a wide one on the right. Press P while riding to open photo mode." }
        };

        static int[] values;
        /// Raised after a setting has been applied. Screens listen to show it.
        public static event Action<Setting> Changed;
        /// While a test run holds the picture settings still, nothing is read or written.
        static bool Scripted => Streets.Arg("-shots")!=null && Streets.Arg("-settings")==null || Streets.Arg("-perf")!=null || Streets.Arg("-tour")!=null;

        static Entry Find(Setting id)
        {
            foreach (var e in Display) if (e.id==id) return e;
            foreach (var e in Sound) if (e.id==id) return e;
            foreach (var e in Air) if (e.id==id) return e;
            return null;
        }

        public static void Load()
        {
            values = new int[Enum.GetValues(typeof(Setting)).Length];
            foreach (var set in new[] { Display,Sound,Air })
                foreach (var e in set)
                    values[(int)e.id] = Scripted ? e.normal : Mathf.Clamp(PlayerPrefs.GetInt("set."+e.id,e.normal),e.Bottom,e.Top);
            if (Enum.TryParse(Streets.Arg("-hour"),true,out Hour hour) && Enum.IsDefined(typeof(Hour),hour))
                values[(int)Setting.Hour] = (int)hour;
            if (Streets.Arg("-monsoon")!=null) values[(int)Setting.Monsoon] = 1;
            if (int.TryParse(Streets.Arg("-crowd"),out int crowd)) values[(int)Setting.Crowd] = Mathf.Clamp(crowd,0,2);
            if (Streets.Arg("-rush")!=null) values[(int)Setting.Crowd] = 2;
            if (int.TryParse(Streets.Arg("-quality"),out int quality)) values[(int)Setting.Quality] = Mathf.Clamp(quality,0,2);
            foreach (var e in Air) WriteAir(e.id);
            Hub.ApplyAir();
            // Pictures of places are taken without the riding display: -display 0
            if (Scripted && int.TryParse(Streets.Arg("-display"),out int shown)) values[(int)Setting.Display] = Mathf.Clamp(shown,0,2);
        }

        static void WriteAir(Setting id)
        {
            switch (id)
            {
                case Setting.Hour: Hub.Hour = (Hour)Get(id); break;
                case Setting.Crowd: Hub.Crowd = Get(id); break;
                case Setting.Monsoon: Hub.Monsoon = On(id); break;
                case Setting.PhotoFov: Photo.Fov = Get(id); break;
            }
        }

        // The photo and weather screens can also change the public Hub fields
        // directly. Keep only changes, so command-line overrides remain temporary.
        internal static void KeepAir()
        {
            if ((int)Hub.Hour!=Get(Setting.Hour)) Set(Setting.Hour,(int)Hub.Hour);
            if (Hub.Crowd!=Get(Setting.Crowd)) Set(Setting.Crowd,Hub.Crowd);
            if (Hub.Monsoon!=On(Setting.Monsoon)) Set(Setting.Monsoon,Hub.Monsoon ? 1 : 0);
            int lens = Mathf.RoundToInt(Photo.Fov);
            if (lens!=Get(Setting.PhotoFov)) Set(Setting.PhotoFov,lens);
        }

        public static int Get(Setting id) { if (values==null) Load(); return values[(int)id]; }
        /// The player, or an earlier ride, has set it. Until then it is as the game comes.
        public static bool Chosen(Setting id) => !Scripted && PlayerPrefs.HasKey("set."+id);
        public static bool On(Setting id) => Get(id)>0;
        public static float Part(Setting id) => id==Setting.PhotoFov ? Mathf.InverseLerp(12,100,Get(id)) : Get(id)/(float)Steps;
        public static string Text(Entry e) => e.kind==Kind.Choice ? e.choices[Get(e.id)] : e.kind==Kind.Switch ? (On(e.id) ? "On" : "Off") : Get(e.id).ToString();

        public static void Set(Setting id,int value)
        {
            var e = Find(id);
            value = Mathf.Clamp(value,e.Bottom,e.Top);
            if (value==Get(id)) return;
            values[(int)id] = value;
            if (!Scripted) { PlayerPrefs.SetInt("set."+id,value); PlayerPrefs.Save(); }
            Apply(id);
            Changed?.Invoke(id);
        }

        /// Left and right on a choice go round; sliders stop at the ends.
        public static void Step(Setting id,int by)
        {
            var e = Find(id);
            int v = Get(id)+by;
            if (e.kind!=Kind.Slider) v = (v+e.Top+1)%(e.Top+1);
            Set(id,v);
        }

        public static void Restore(Entry[] set) { foreach (var e in set) Set(e.id,e.normal); }

        public static void ApplyAll()
        {
            foreach (var e in Display) if (e.id!=Setting.Window || Get(e.id)!=e.normal) Apply(e.id);
            foreach (var e in Sound) Apply(e.id);
        }

        public static float Size => .7f+.1f*Get(Setting.Size);

        static void Apply(Setting id)
        {
            switch (id)
            {
                case Setting.Hour: case Setting.Monsoon: case Setting.Crowd: case Setting.PhotoFov:
                    WriteAir(id);
                    Hub.ApplyAir();
                    break;
                case Setting.Quality:
                    Rider.Quality = Get(id);
                    Hub.ApplyQuality(Rider.Quality);
                    break;
                case Setting.Pace:
                    // Steady: every picture is shown for the same number of screen refreshes, close to 60 a second.
                    float hz = (float)Screen.currentResolution.refreshRateRatio.value;
                    bool steady = Get(id)==1 && Streets.Arg("-fps")!="free";
                    QualitySettings.vSyncCount = steady && hz>0 ? Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4) : 1;
                    break;
                case Setting.Window:
                    if (Streets.Arg("-shots")!=null) break;
                    if (Get(id)==2) { var own = Screen.currentResolution; Screen.SetResolution(own.width,own.height,FullScreenMode.FullScreenWindow); }
                    else Screen.SetResolution(Get(id)==0 ? 1280 : 1920,Get(id)==0 ? 720 : 1080,FullScreenMode.Windowed);
                    break;
                case Setting.Brightness: Hub.Brightness = (Get(id)-10)*.1f; break;
                case Setting.Shake: RiderView.Shake = Get(id)*.1f; break;
                case Setting.Volume: AudioListener.volume = Part(id)*Part(id); break;
                case Setting.Engine: RideAudio.EngineGain = Part(id)*Part(id); break;
                case Setting.Wind: RideAudio.WindGain = Part(id)*Part(id); break;
                case Setting.Horns: RideAudio.HornGain = Part(id)*Part(id); break;
            }
        }
    }
}
