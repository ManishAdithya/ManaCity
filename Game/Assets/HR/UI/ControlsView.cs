using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// The real keys, each in two places. Enter listens for a new one.
    public sealed class ControlsView : MonoBehaviour
    {
        public Act[] acts;
        public KeyCap[] caps; // two for each action
        public Press[] areas;
        public TextMeshProUGUI[] labels;
        public Image[] marks;
        public Fade note;
        public TextMeshProUGUI noteTitle, noteText;
        int row, slot;
        bool listening;
        KeyCode clash;
        int since;
        public bool Busy => listening;

        void Awake()
        {
            for (int i=0; i<areas.Length; i++)
            {
                int k = i;
                areas[i].over = () => { if (listening || Keys.Fixed(acts[k/2])) return; row = k/2; slot = k%2; Draw(); };
                areas[i].click = () => { if (!listening && !Keys.Fixed(acts[k/2])) Listen(); };
            }
        }
        const int Riding = 8; // actions in the first column

        public (KeyCode[],string)[] Hints => listening
            ? new[] { (new[] { KeyCode.Escape },"Keep the old key") }
            : new[] { (new[] { KeyCode.Return },"Change key"),(new[] { KeyCode.Delete },"Clear"),(new[] { KeyCode.F5 },"Restore defaults"),(new[] { KeyCode.Escape },"Back") };

        public void Draw()
        {
            for (int a=0; a<acts.Length; a++)
            {
                bool own = a==row, locked = Keys.Fixed(acts[a]);
                marks[a].color = own ? Make.Alpha(Palette.Amber,.16f) : Color.clear;
                for (int s=0; s<2; s++)
                {
                    var cap = caps[a*2+s];
                    if (locked) { if (s==0) { cap.Set(KeyCode.Escape); cap.Look("key-locked",Color.white,Palette.Granite); } continue; }
                    var key = Keys.Get(acts[a],s);
                    bool here = own && s==slot;
                    if (here && listening && clash==KeyCode.None) { cap.Set(KeyCode.None,"Press a key"); cap.Look("key-listening",Color.white,Palette.Asphalt); }
                    else if (here && listening) { cap.Set(clash); cap.Look("key-conflict",Color.white,Palette.Ivory); }
                    else
                    {
                        cap.Set(key);
                        cap.Look(key==KeyCode.None ? "key-empty" : "key-default",here ? key==KeyCode.None ? new Color(3.1f,2.3f,.42f) : Palette.Amber : Color.white,here ? Palette.Amber : Palette.Ivory);
                    }
                }
            }
            note.Show(listening);
        }

        void Listen()
        {
            listening = true;
            clash = KeyCode.None;
            since = Time.frameCount;
            noteTitle.text = Keys.Label(acts[row]);
            noteText.text = "Press the key you want. Esc keeps the old one.";
            Draw();
        }
        public void Stop() { listening = false; note.Show(false); }

        void Hear()
        {
            if (Time.frameCount==since) return;
            if (Nav.Back) { Stop(); Draw(); return; }
            var key = Keys.Pressed();
            if (key==KeyCode.None) return;
            if (!Keys.Allowed(key)) return;
            if (key!=clash && Keys.Used(key,acts[row],slot,out var owner))
            {
                clash = key;
                noteText.text = $"{Keys.Name(key)} is already used for {Keys.Label(owner)}. Press it again to move it here.";
                Draw();
                return;
            }
            Keys.Set(acts[row],slot,key);
            Debug.Log($"HR KEY {acts[row]} {slot} is now {key}");
            Stop();
            Draw();
        }

        public void Tick()
        {
            if (listening) { Hear(); return; }
            int before = row*2+slot, last = acts.Length-1;
            bool second = row>=Riding;
            if (Nav.Up) row = second ? row>Riding ? row-1 : last-1 : row>0 ? row-1 : Riding-1;
            else if (Nav.Down) row = second ? row<last-1 ? row+1 : Riding : row<Riding-1 ? row+1 : 0;
            else if (Nav.Right) { if (slot==0) slot = 1; else { slot = 0; row = second ? row-Riding : Mathf.Min(row+Riding,last-1); } }
            else if (Nav.Left) { if (slot==1) slot = 0; else { slot = 1; row = second ? row-Riding : Mathf.Min(row+Riding,last-1); } }
            else if (Nav.Enter) { Listen(); return; }
            else if (Streets.Down(KeyCode.Delete) || Streets.Down(KeyCode.Backspace)) { Keys.Set(acts[row],slot,KeyCode.None); Debug.Log($"HR KEY {acts[row]} {slot} cleared"); }
            if (before!=row*2+slot) Draw();
        }
    }
}
