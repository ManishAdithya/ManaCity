using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class MenuView : View
    {
        public MenuList list;
        public TextMeshProUGUI about;
        public Stepper start, vehicle, hour, weather;
        public HintRow startKeys, vehicleKeys, hourKeys, weatherKeys, hints;
        static readonly string[] notes =
        {
            "Ride anywhere, as long as you like.",
            "See the city, choose where to go and ride there.",
            "Picture, sound, keys and what is shown while you ride.",
            "Leave the game."
        };

        void Awake()
        {
            list.moved = i => about.text = notes[i];
            list.chosen = Choose;
            list.Fill("Ride","Map","Settings","Quit");
            hour.step = by => HR.Game.Settings.Step(Setting.Hour,by);
            weather.step = by => HR.Game.Settings.Step(Setting.Monsoon,by);
            start.step = by => Flow.Main.ChangeStart(by);
            vehicle.step = _ => Swap();
        }
        void Choose(int i)
        {
            if (i==0) Flow.Main.Ride();
            else if (i==1) Flow.Main.Go(Flow.Main.map);
            else if (i==2) Flow.Main.Go(Flow.Main.settings);
            else Flow.Main.Quit();
        }
        void Swap() { Rider.Main.Switch(!Rider.Main.auto); HR.Game.Ride.Main.Park(); Redraw(); }
        public override void Show() { base.Show(); Redraw(); }
        public override void Redraw()
        {
            start.value.text = Streets.Map.names[Streets.Map.selected];
            vehicle.value.text = Rider.Main.auto ? "Auto rickshaw" : "Motorcycle";
            hour.value.text = HR.Game.Settings.Air[0].choices[HR.Game.Settings.Get(Setting.Hour)];
            weather.value.text = HR.Game.Settings.On(Setting.Monsoon) ? "Monsoon rain" : "Dry";
            hourKeys.Set((new[] { KeyCode.T },""));
            weatherKeys.Set((new[] { KeyCode.R },""));
            startKeys.Set((new[] { KeyCode.Q,KeyCode.E },""));
            vehicleKeys.Set((new[] { Keys.Shown(Act.Vehicle) },""));
            hints.Set((new[] { KeyCode.UpArrow,KeyCode.DownArrow },"Choose"),(new[] { KeyCode.Return },"Select"));
        }
        public override void Tick()
        {
            list.Tick();
            if (Streets.Down(KeyCode.Q)) Flow.Main.ChangeStart(-1);
            else if (Streets.Down(KeyCode.E)) Flow.Main.ChangeStart(1);
            else if (Streets.Down(KeyCode.T)) HR.Game.Settings.Step(Setting.Hour,1);
            else if (Streets.Down(KeyCode.R)) HR.Game.Settings.Step(Setting.Monsoon,1);
            else if (Keys.Down(Act.Vehicle)) Swap();
        }
    }
}
