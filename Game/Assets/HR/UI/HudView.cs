using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// What is shown while riding. Everything comes from the ride itself and is written only when it changes.
    public sealed class HudView : View
    {
        public CanvasScaler scaler;
        public Fade way, where, map, dial, hint, race, message;
        public Image arrow;
        public TextMeshProUGUI turnDistance, turnText, turnMore;
        public TextMeshProUGUI area, towards, clock;
        public TeluguName areaTelugu;
        public RectTransform whereBox, clockLine;
        public RoadMap small;
        public MapMarks marks;
        public Image player;
        public RectTransform north;
        public TextMeshProUGUI strip, stripDistance;
        public TextMeshProUGUI speed, gear, gearName;
        public HintRow hints;
        public RectTransform hintBox;
        public TextMeshProUGUI timer, score, combo;
        public Image messageIcon;
        public TextMeshProUGUI messageTitle, messageText;
        public Sprite[] turns; // in the order of Turn
        Ride ride;
        float refresh, messageUntil, started, still, moved, cinematicSince, zoom = RoadMap.SmallZoom;
        int kph = -1, reroutes, arrivals;
        bool wrong, mapUsed, routed;
        string hinted = "", lastTarget;
        List<Vector3> path;
        Vector3 pathEnd;

        void Awake()
        {
            ride = Ride.Main;
            small.offset = new Vector2(0,-52);
            Size();
        }
        void Size() => scaler.referenceResolution = new Vector2(1920,1080)/HR.Game.Settings.Size;

        public override void Show()
        {
            base.Show();
            refresh = 0;
            kph = -1;
            Size();
            areaTelugu.Set("");
            area.text = "";
        }
        /// A new ride: old messages and hints are forgotten.
        public void Fresh()
        {
            started = Time.unscaledTime;
            reroutes = ride.reroutes;
            arrivals = ride.arrivals;
            wrong = mapUsed = false;
            still = moved = messageUntil = 0;
            lastTarget = null;
            routed = ride.guiding;
            small.focus = Hub.Player.position;
            small.Refresh(true);
        }
        public void UsedMap() => mapUsed = true;
        public override void Redraw() { Size(); area.text = ""; refresh = 0; }

        void Update()
        {
            if (!Open || !ride) return;
            int level = HR.Game.Settings.Get(Setting.Display);
            bool on = ride.screen==ScreenMode.Playing && !ride.browsing && level>0, film = RiderView.Cinematic;
            bool playing = Replay.Showing;
            way.Show(on && !film && !playing && ride.guiding && ride.nav.steps.Count>0);
            where.Show(on && !film && level>1);
            map.Show(on && !film && level>1);
            dial.Show(on && !film);
            race.Show(on && !film && ride.rush);
            if (!film) cinematicSince = Time.unscaledTime;
            if (!on) { hint.Show(false); message.Show(false); return; }
            Dial();
            if (map.Shown) MoveMap();
            Messages();
            if (Time.unscaledTime<refresh) return;
            refresh = Time.unscaledTime+.1f;
            Write();
            Hints(film,playing);
        }

        static void Say(TextMeshProUGUI t,string s) { if (t.text!=s) t.text = s; }

        void Dial()
        {
            int now = Mathf.RoundToInt(Mathf.Abs(Hub.PlayerSpeed)*3.6f);
            if (now==kph) return;
            kph = now;
            speed.SetText("{0}",now);
        }

        void MoveMap()
        {
            var t = Hub.Player;
            small.focus = t.position;
            bool turning = HR.Game.Settings.On(Setting.Turning);
            float yaw = t.eulerAngles.y;
            small.turn = turning ? yaw : 0;
            // further ahead at speed
            zoom = Mathf.Lerp(zoom,Mathf.Lerp(RoadMap.SmallZoom,.5f,Mathf.InverseLerp(6,19,Mathf.Abs(Hub.PlayerSpeed))),1-Mathf.Exp(-Time.unscaledDeltaTime*1.2f));
            small.zoom = zoom;
            small.offset = new Vector2(0,turning ? -52 : 0);
            if (ride.nav.points!=path || ride.nav.points.Count!=pathCount || pathCount>0 && ride.nav.points[^1]!=pathEnd || pathCount>0 && ride.nav.points[0]!=pathStart)
            {
                path = ride.nav.points;
                pathCount = path.Count;
                if (pathCount>0) { pathEnd = path[^1]; pathStart = path[0]; }
                small.Route(path);
            }
            small.Refresh();
            marks.Step();
            player.rectTransform.anchoredPosition = small.offset;
            player.rectTransform.localRotation = Quaternion.Euler(0,0,turning ? 0 : -yaw);
            north.localRotation = Quaternion.Euler(0,0,small.turn);
        }
        int pathCount;
        Vector3 pathStart;

        void Write()
        {
            // where: the area people would name, then where the road leads
            string second = ride.towards.Length>0 ? "Towards "+ride.towards : ride.location;
            if (area.text!=ride.area || towards.text!=second)
            {
                area.text = ride.area;
                towards.text = second;
                bool two = areaTelugu.Set(ride.area.StartsWith("Near ") ? "" : ride.area);
                float a = area.GetPreferredValues().x, width = Mathf.Max(214,Mathf.Max(a+(two ? 14+areaTelugu.Width : 0),towards.GetPreferredValues().x));
                areaTelugu.picture.rectTransform.anchoredPosition = new Vector2(24+a+14,areaTelugu.picture.rectTransform.anchoredPosition.y);
                whereBox.sizeDelta = new Vector2(width+24+24+150,whereBox.sizeDelta.y);
            }
            Say(clock,Directions.Clock(ride.clock));
            if (ride.guiding && ride.nav.steps.Count>0)
            {
                var step = ride.nav.steps[0];
                arrow.sprite = turns[(int)step.turn];
                Say(turnDistance,ride.UntilTurn<10 ? "Now" : Directions.Distance(ride.UntilTurn));
                Say(turnText,Directions.Say(step,ride.targetName));
                string more = Directions.Detail(step);
                Say(turnMore,more);
                ((RectTransform)way.transform).sizeDelta = new Vector2(520,more.Length>0 ? 146 : 120);
            }
            string below = ride.guiding ? ride.targetName : ride.location!=towards.text ? ride.location : "";
            if (below.Length==0 && map.Shown) below = marks.Nearest(700) is { Length: >0 } known ? "Near "+known : "";
            Say(strip,below);
            Say(stripDistance,ride.guiding ? Directions.Distance(ride.distance) : "");
            strip.rectTransform.sizeDelta = new Vector2(ride.guiding ? 158 : 254,strip.rectTransform.sizeDelta.y);
            var c = Rider.Main.state.controls;
            bool back = c.reverse;
            Say(gear,back ? Rider.Main.auto ? "R" : "–" : RideAudio.Gear.ToString());
            Say(gearName,back && !Rider.Main.auto ? "Rolling" : "Gear");
            if (!ride.rush) return;
            Say(timer,PauseView.Time(ride.remaining));
            timer.color = ride.remaining<15 ? Palette.Warning : Palette.Amber;
            Say(score,ride.score.ToString());
            Say(combo,ride.combo>0 ? "x"+ride.combo : "–");
        }

        void Tell(string icon,Color tint,string title,string text,float seconds)
        {
            messageIcon.sprite = Kit.Main.Sprite("Icons/"+icon);
            messageIcon.color = tint;
            messageTitle.text = title;
            messageText.text = text;
            messageUntil = Time.unscaledTime+seconds;
        }
        void Messages()
        {
            if (ride.wrong!=wrong)
            {
                wrong = ride.wrong;
                if (wrong) Tell("warning",Palette.Warning,"Wrong side","Keep left of the divider",9999);
                else messageUntil = 0;
            }
            if (ride.guiding) lastTarget = ride.targetName;
            if (ride.arrivals!=arrivals) { arrivals = ride.arrivals; Tell("location",Palette.Amber,"You have arrived",lastTarget ?? "",6); }
            else if (ride.reroutes!=reroutes) { reroutes = ride.reroutes; if (!wrong) Tell("route",Palette.Amber,"New route","You left the old one",4); }
            else if (ride.guiding && !routed && !ride.rush) Tell("route",Palette.Amber,ride.targetName,Directions.Distance(ride.distance)+", there at "+Directions.Clock(ride.clock+ride.SecondsLeft),4);
            routed = ride.guiding;
            message.Show(Time.unscaledTime<messageUntil && !Replay.Showing);
        }

        /// Quiet reminders, only when they help: how to set off, how to get free, where the map is.
        void Hints(bool film,bool playing)
        {
            int mode = HR.Game.Settings.Get(Setting.Hints);
            float now = Time.unscaledTime;
            if (Mathf.Abs(Hub.PlayerSpeed)>1.5f) moved = now;
            bool pushing = Keys.Held(Act.Throttle);
            still = pushing && Mathf.Abs(Hub.PlayerSpeed)<.6f ? still+.1f : Mathf.Max(0,still-.05f);
            KeyCode K(Act a) => Keys.Shown(a);
            string want = "";
            if (playing) want = "replay";
            else if (film) want = now-cinematicSince<5 || mode==2 ? "film" : "";
            else if (mode>0)
            {
                if (still>1.2f) want = "stuck";
                else if (moved<started) want = now-started>1.2f ? "go" : "";
                else if (!mapUsed && !ride.guiding && !ride.rush && now-started>14 && now-started<30) want = "map";
                else if (mode==2) want = "all";
            }
            if (mode==0 && !playing) want = "";
            string key = want+K(Act.Throttle)+K(Act.Reverse)+K(Act.Reset)+K(Act.Map)+K(Act.Replay)+K(Act.Cinematic)+K(Act.LookBack);
            hint.Show(want.Length>0); // before the words are measured
            if (want.Length>0 && key!=hinted)
            {
                hinted = key;
                switch (want)
                {
                    case "replay": hints.Set((new[] { K(Act.Replay) },"Stop the replay"),(new[] { K(Act.Cinematic) },RiderView.Cinematic ? "Rider's view" : "From outside")); break;
                    case "film": hints.Set((new[] { K(Act.Cinematic) },"Rider's view")); break;
                    case "stuck": hints.Set((new[] { K(Act.Reverse) },Rider.Main.auto ? "Reverse" : "Roll back"),(new[] { K(Act.Reset) },"Reset to lane")); break;
                    case "go": hints.Set((new[] { K(Act.Throttle) },"Throttle"),(new[] { K(Act.FrontBrake) },"Brake")); break;
                    case "map": hints.Set((new[] { K(Act.Map) },"Map")); break;
                    case "all": hints.Set((new[] { K(Act.Map) },"Map"),(new[] { K(Act.LookBack) },"Look back")); break;
                }
                hintBox.sizeDelta = new Vector2(hints.Width+32,64);
            }
        }

        public override void Tick()
        {
            if (Nav.Back) { Flow.Main.Pause(); return; }
            if (Replay.Showing) return;
            if (Keys.Down(Act.Map)) { mapUsed = true; Flow.Main.Go(Flow.Main.map); }
            else if (Keys.Down(Act.Display)) HR.Game.Settings.Step(Setting.Display,-1);
        }
    }
}
