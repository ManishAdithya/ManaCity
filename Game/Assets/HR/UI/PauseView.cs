using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Pause, and the end of a rush hour ride.
    public sealed class PauseView : View
    {
        public TextMeshProUGUI title, cardTitle;
        public MenuList list, starts;
        public RectTransform card;
        public TextMeshProUGUI[] names, values;
        public GameObject[] lines;
        public HintRow hints;
        public Fade cardFade, startsFade;
        bool choosing;
        Ride ride;

        void Awake()
        {
            ride = HR.Game.Ride.Main;
            list.chosen = Choose;
            starts.chosen = i => { Streets.Map.Select(i); Flow.Main.Ride(ride.rush); };
            starts.Fill(Streets.Map.names);
        }
        bool Over => ride.screen==ScreenMode.Finished || ride.screen==ScreenMode.Failed;
        void Choose(int i)
        {
            string word = list.items[list.index].text;
            switch (word)
            {
                case "Resume": Flow.Main.Resume(); break;
                case "Restart ride": case "Ride again": Flow.Main.Ride(ride.rush); break;
                case "Map": Flow.Main.Go(Flow.Main.map); break;
                case "Settings": Flow.Main.Go(Flow.Main.settings); break;
                case "Change start": Pick(true); break;
                case "Quit to menu": Flow.Main.ToMenu(); break;
            }
        }
        void Pick(bool on)
        {
            choosing = on;
            cardFade.Show(!on);
            startsFade.Show(on);
            if (on) starts.Move(Streets.Map.selected);
            Redraw();
        }
        public void Fresh() => list.index = 0;
        public override void Show()
        {
            base.Show();
            if (Over) list.Fill("Ride again","Settings","Change start","Quit to menu");
            else list.Fill("Resume","Restart ride","Map","Settings","Change start","Quit to menu");
            Pick(false);
        }
        public override void Redraw()
        {
            title.text = ride.screen==ScreenMode.Finished ? "You made it" : ride.screen==ScreenMode.Failed ? "Time is up" : "Paused";
            cardTitle.text = "This ride";
            var rows = new List<(string,string)>();
            if (ride.guiding || Over) rows.Add(("Going to",ride.targetName));
            else rows.Add(("You are in",ride.area));
            if (ride.guiding && !Over) rows.Add(("Left to ride",Directions.Distance(ride.distance)));
            if (ride.rush)
            {
                rows.Add(("Time left",Time(ride.remaining)));
                rows.Add(("Score",ride.score.ToString()));
                rows.Add(("Knocks and red lights",ride.collisions+" and "+ride.reds));
            }
            else rows.Add(ride.guiding ? ("Arrival",Directions.Clock(ride.clock+ride.SecondsLeft)) : ("Clock",Directions.Clock(ride.clock)));
            rows.Add(("Ridden so far",Directions.Distance(ride.ridden)));
            for (int i=0; i<names.Length; i++)
            {
                lines[i].SetActive(i<rows.Count);
                names[i].text = i<rows.Count ? rows[i].Item1 : "";
                values[i].text = i<rows.Count ? rows[i].Item2 : "";
            }
            card.sizeDelta = new Vector2(card.sizeDelta.x,108+62*rows.Count);
            var choose = (new[] { KeyCode.UpArrow,KeyCode.DownArrow },"Choose");
            if (choosing) hints.Set(choose,(new[] { KeyCode.Return },"Start here"),(new[] { KeyCode.Escape },"Back"));
            else if (Over) hints.Set(choose,(new[] { KeyCode.Return },"Select"));
            else hints.Set(choose,(new[] { KeyCode.Return },"Select"),(new[] { KeyCode.Escape },"Resume"));
        }
        public static string Time(float s) { int t = Mathf.Max(0,Mathf.CeilToInt(s)); return $"{t/60}:{t%60:00}"; }
        public override void Tick()
        {
            if (choosing)
            {
                if (Nav.Back) { Pick(false); return; }
                starts.Tick();
                return;
            }
            if (Nav.Back) { if (!Over) Flow.Main.Resume(); return; }
            if (Keys.Down(Act.Map) && !Over) { Flow.Main.Go(Flow.Main.map); return; }
            list.Tick();
        }
    }
}
