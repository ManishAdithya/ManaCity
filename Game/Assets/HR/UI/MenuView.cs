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
        public Stepper start, vehicle;
        public HintRow startKeys, vehicleKeys, hints;
        static readonly string[] notes =
        {
            "Ride anywhere. No clock, no fixed route.",
            "Reach the next area before time runs out. Clean riding scores.",
            "See the city, choose where to go and ride there.",
            "Picture, sound, keys and what is shown while you ride.",
            "Leave the game."
        };

        void Awake()
        {
            list.moved = i => about.text = notes[i];
            list.chosen = Choose;
            list.Fill("Free roam","Rush hour","Map","Settings","Quit");
            start.step = by => Flow.Main.ChangeStart(by);
            vehicle.step = _ => Swap();
        }
        void Choose(int i)
        {
            if (i==0) Flow.Main.Ride(false);
            else if (i==1) Flow.Main.Ride(true);
            else if (i==2) Flow.Main.Go(Flow.Main.map);
            else if (i==3) Flow.Main.Go(Flow.Main.settings);
            else Flow.Main.Quit();
        }
        void Swap() { Rider.Main.Switch(!Rider.Main.auto); HR.Game.Ride.Main.Park(); Redraw(); }
        public override void Show() { base.Show(); Redraw(); }
        public override void Redraw()
        {
            start.value.text = Streets.Map.names[Streets.Map.selected];
            vehicle.value.text = Rider.Main.auto ? "Auto rickshaw" : "Motorcycle";
            startKeys.Set((new[] { KeyCode.Q,KeyCode.E },""));
            vehicleKeys.Set((new[] { Keys.Shown(Act.Vehicle) },""));
            hints.Set((new[] { KeyCode.UpArrow,KeyCode.DownArrow },"Choose"),(new[] { KeyCode.Return },"Select"));
        }
        public override void Tick()
        {
            list.Tick();
            if (Streets.Down(KeyCode.Q)) Flow.Main.ChangeStart(-1);
            else if (Streets.Down(KeyCode.E)) Flow.Main.ChangeStart(1);
            else if (Keys.Down(Act.Vehicle)) Swap();
        }
    }
}
