using System.IO;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Around the picture in photo mode: the keys, the lens, the time of day, and where the picture was saved.
    public sealed class PhotoView : MonoBehaviour
    {
        public Fade fade, saved;
        public HintRow move, look;
        public TextMeshProUGUI lens, hour, weather, blur, savedText;
        public Image[] corners;
        static readonly string[] hours = { "Morning","Evening","Sunset","Night" };
        float until;
        bool was;

        void OnEnable() => Photo.Saved += Saved;
        void OnDisable() => Photo.Saved -= Saved;
        void Saved(string path)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(path));
            savedText.text = "Saved in "+(path.Contains("Pictures") ? "Pictures, "+folder : folder);
            until = Time.unscaledTime+3.5f;
        }

        void Update()
        {
            bool on = Photo.On;
            if (on && !was)
            {
                fade.Show(true); // the words can only be measured once they are there
                move.Set((new[] { KeyCode.W,KeyCode.A,KeyCode.S,KeyCode.D },"Move"),(new[] { KeyCode.Q,KeyCode.E },"Down, up"),(new[] { KeyCode.LeftShift },"Faster"),(new[] { KeyCode.Mouse2 },"Lens"),(new[] { KeyCode.Z,KeyCode.X },"Tilt"));
                look.Set((new[] { KeyCode.T },"Time of day"),(new[] { KeyCode.R },"Rain"),(new[] { KeyCode.B },"Soft background"),(new[] { KeyCode.H },"Hide this"),(new[] { KeyCode.Mouse0 },"Take picture"),(new[] { KeyCode.P },"Back"));
            }
            if (!on && was) Photo.Blur = 0;
            was = on;
            fade.Show(on && !Photo.Hidden);
            saved.Show(on && Time.unscaledTime<until);
            if (!on) return;
            if (Streets.Down(KeyCode.T)) HR.Game.Settings.Step(Setting.Hour,1);
            if (Streets.Down(KeyCode.R)) HR.Game.Settings.Step(Setting.Monsoon,1);
            if (Streets.Down(KeyCode.B)) Photo.Blur = Photo.Blur<.25f ? .5f : Photo.Blur<.75f ? 1 : 0;
            // what is sharp is the rider, or the nearest thing ahead when the rider is out of the picture
            var eye = Hub.Camera.transform;
            var rider = Relief.Lift(Hub.Player.position)+Vector3.up;
            var to = rider-eye.position;
            float ahead = Vector3.Dot(to,eye.forward);
            Photo.Focus = ahead>.4f && ahead>to.magnitude*.6f ? ahead : 9;
            Say(lens,Mathf.RoundToInt(Photo.Fov)+"°");
            Say(hour,hours[(int)Hub.Hour]);
            Say(weather,Hub.Monsoon ? "Rain" : "Dry");
            Say(blur,Photo.Blur<.25f ? "Off" : Photo.Blur<.75f ? "Some" : "Strong");
        }
        static void Say(TextMeshProUGUI t,string s) { if (t.text!=s) t.text = s; }
    }
}
