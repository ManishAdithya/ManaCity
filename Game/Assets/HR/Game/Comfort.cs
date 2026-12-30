using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// The first ride on a slower computer: when it is not smooth, the picture quality goes down a step and the
    /// player is told. Never again once a quality has been chosen, by the player or by this.
    public sealed class Comfort : MonoBehaviour, IGameSystem
    {
        public const float Settle = 6, Window = 4, Slow = 1/40f;
        public static Comfort Main;
        public int Order => 210;
        public int lowered;
        readonly float[] frames = new float[512];
        int count, slow, good, mine;
        float wait = Settle, seen;

        public void Begin(WorldData w)
        {
            Main = this;
            // -ease lets a scripted run show it. Nothing is kept then.
            enabled = Streets.Arg("-ease")!=null || !Ride.Automatic && !Settings.Chosen(Setting.Quality);
        }

        void Update()
        {
            if (Ride.Main.screen!=ScreenMode.Playing || Ride.Main.browsing || Photo.On || Replay.Showing || !Application.isFocused || !Hub.WorldReady())
            {
                count = 0;
                seen = 0;
                wait = Mathf.Max(wait,2);
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (wait>0) { wait -= dt; return; }
            // The player has been in the settings meanwhile.
            if (lowered==0 ? Settings.Chosen(Setting.Quality) : Settings.Get(Setting.Quality)!=mine) { enabled = false; return; }
            seen += dt;
            if (count<frames.Length) frames[count++] = dt;
            if (seen<Window) return;
            float usual = Median(frames,count);
            bool dragging = usual>Slow;
            count = 0;
            seen = 0;
            slow = dragging ? slow+1 : 0;
            good = dragging ? 0 : good+1;
            if (good==4) { enabled = false; return; }
            if (slow<2) return; // one bad moment is not a slow computer
            slow = 0;
            int now = Settings.Get(Setting.Quality);
            if (now==0) { enabled = false; return; }
            Settings.Set(Setting.Quality,mine = usual>1/30f ? 0 : now-1);
            lowered++;
            wait = Settle;
            Debug.Log($"HR EASE picture quality {now} -> {mine}");
        }

        /// Half of the frames took longer. Single hitches do not move it.
        public static float Median(float[] list,int n)
        {
            if (n==0) return 0;
            System.Array.Sort(list,0,n);
            return list[n/2];
        }
    }
}
