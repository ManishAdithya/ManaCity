using System.Collections;
using System.Collections.Generic;
using HR.Core;
using HR.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// Which screen is up, and the way between them.
    public sealed class Flow : MonoBehaviour, IGameSystem
    {
        public int Order => 300;
        public static Flow Main;
        internal MenuView menu;
        internal HudView hud;
        internal MapView map;
        internal PauseView pause;
        internal SettingsView settings;
        ControlsKey keys;
        static LoadingView loading;
        readonly Stack<View> stack = new();
        View Top => stack.Count>0 ? stack.Peek() : null;
        Ride ride;
        RawImage still;
        RenderTexture blurred;
        Image dim;
        bool ready, covered = true, held;
        static bool started;
        public static bool Started => started;
        float changeAt = -1;
        ScreenMode was;

        /// The name of the game is on the screen before the city is read from disk.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early() { Bootstrap.Starting -= First; Bootstrap.Starting += First; }
        static void First()
        {
            loading = Spawn<LoadingView>("Loading");
            loading.splash = true;
            loading.Show();
            // the name is drawn before anything heavy starts, so it moves evenly; test runs do not wait for it
            started = false;
            Bootstrap.Wait = System.Environment.GetCommandLineArgs().Length<2 || Splashed ? () => !loading || loading.Drawn : null;
            Bootstrap.WaitToSetUp = Bootstrap.Wait==null ? null : () => !loading || loading.OnTheRoad;
            if (Streets.Arg("-at")!=null) loading.StartCoroutine(Pictures(true));
        }
        static T Spawn<T>(string name) where T : Component
        {
            var made = Instantiate(Resources.Load<GameObject>("UI/"+name));
            made.name = name;
            return made.GetComponentInChildren<T>(true);
        }

        public void Begin(WorldData w)
        {
            Main = this;
            ride = HR.Game.Ride.Main;
            if (!EventSystem.current)
            {
                var input = new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
                input.GetComponent<EventSystem>().sendNavigationEvents = false; // the screens read the arrow keys themselves
            }
            HR.Game.Settings.Load();
            HR.Game.Settings.ApplyAll();
            var back = Spawn<RawImage>("Backdrop");
            still = back;
            dim = back.transform.parent.Find("Dim").GetComponent<Image>();
            still.enabled = dim.enabled = false;
            hud = Spawn<HudView>("RidingHud");
            menu = Spawn<MenuView>("MainMenu");
            map = Spawn<MapView>("MapPlanner");
            pause = Spawn<PauseView>("PauseMenu");
            settings = Spawn<SettingsView>("Settings");
            keys = Spawn<ControlsKey>("ControlsKey");
            Spawn<PhotoView>("PhotoMode");
            keys.fade.Show(false,true);
            keys.area.click = Controls;
            if (!loading) First();
            foreach (var v in new View[] { hud,menu,map,pause,settings }) v.Hide(true);
            HR.Game.Settings.Changed += Redraw;
            Keys.Changed += RedrawKeys;
            was = ride.screen;
            // straight into a ride when the command line asks for one
            if (ride.screen==ScreenMode.Playing) { stack.Push(hud); hud.Fresh(); }
            else stack.Push(menu);
            started = true;
            if (Streets.Arg("-at")!=null) { Streets.Zero = float.PositiveInfinity; StartCoroutine(Pictures(false)); }
            StartCoroutine(Clicks());
            StartCoroutine(Typing());
        }
        void OnDestroy() { HR.Game.Settings.Changed -= Redraw; Keys.Changed -= RedrawKeys; if (blurred) blurred.Release(); }
        void Redraw(Setting s) { foreach (var v in stack) if (v.Open) v.Redraw(); }
        void RedrawKeys() => Redraw(default);

        // ---- the way between screens

        public void Go(View next)
        {
            var from = Top;
            if (from!=null && from!=hud) from.Hide();
            stack.Push(next);
            next.Show();
            Veil();
        }
        public void Back()
        {
            if (stack.Count<2) return;
            stack.Pop().Hide();
            // the ride waited while the keys were on the screen
            if (held) { held = false; ride.Show(ScreenMode.Playing); was = ScreenMode.Playing; }
            Top.Show();
            Veil();
        }
        /// The list of keys, from wherever the player is, and from there straight back.
        public void Controls()
        {
            if (busy || covered) return;
            if (Top==settings) { if (!settings.ShowsKeys) settings.ShowKeys(); else if (!settings.Listening) Back(); return; }
            settings.first = 3;
            if (ride.screen!=ScreenMode.Playing) { Go(settings); return; }
            held = true;
            ride.Show(ScreenMode.Paused);
            was = ScreenMode.Paused;
            StartCoroutine(Freeze(settings,Top));
        }
        public void Pause()
        {
            if (ride.screen!=ScreenMode.Playing) return;
            ride.Show(ScreenMode.Paused);
            was = ScreenMode.Paused;
            pause.Fresh();
            StartCoroutine(Freeze(pause));
        }
        public void Resume()
        {
            ride.Show(ScreenMode.Playing);
            was = ScreenMode.Playing;
            BackToRide();
        }
        public void BackToRide()
        {
            while (stack.Count>0 && Top!=hud) stack.Pop().Hide();
            if (ride.screen==ScreenMode.Paused) { ride.Show(ScreenMode.Playing); was = ScreenMode.Playing; }
            if (stack.Count==0) stack.Push(hud);
            hud.Show();
            Veil();
        }
        public void Ride()
        {
            changeAt = -1;
            foreach (var v in stack) v.Hide();
            stack.Clear();
            ride.StartRide();
            was = ride.screen;
            stack.Push(hud);
            hud.Show();
            hud.Fresh();
            Veil();
            if (!Hub.WorldReady()) Cover();
        }
        public void ToMenu()
        {
            foreach (var v in stack) v.Hide();
            stack.Clear();
            ride.Show(ScreenMode.Start);
            was = ScreenMode.Start;
            stack.Push(menu);
            menu.Show();
            Veil();
            if (!Hub.WorldReady()) Cover();
        }
        public void Quit() { Debug.Log("HR QUIT"); Application.Quit(); }

        /// Q and E in the menu. The city moves there once the player stops choosing.
        public void ChangeStart(int by)
        {
            int n = Streets.Map.names.Length;
            Streets.Map.Select((Streets.Map.selected+by+n)%n);
            changeAt = Time.unscaledTime+.55f;
            menu.Redraw();
        }

        void Cover() { covered = true; loading.splash = false; loading.Show(); }

        // ---- the picture behind menus

        /// Pausing keeps the last picture of the ride, softened, so the words stay readable and nothing moves.
        IEnumerator Freeze(View next,View over = null)
        {
            hud.fade.Show(false,true);
            keys.fade.Show(false,true);
            stack.Push(next);
            busy = true;
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var full = RenderTexture.GetTemporary(w,h,0);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
            var a = full;
            int[] steps = { 2,4,8,16,8,4 };
            foreach (int s in steps)
            {
                var b = RenderTexture.GetTemporary(w/s,h/s,0,a.format);
                b.filterMode = FilterMode.Bilinear;
                Graphics.Blit(a,b);
                RenderTexture.ReleaseTemporary(a);
                a = b;
            }
            if (blurred && (blurred.width!=a.width || blurred.height!=a.height)) { blurred.Release(); Destroy(blurred); blurred = null; }
            if (!blurred) blurred = new RenderTexture(a.width,a.height,0,a.format) { filterMode=FilterMode.Bilinear };
            Graphics.Blit(a,blurred);
            RenderTexture.ReleaseTemporary(a);
            still.texture = blurred;
            still.uvRect = SystemInfo.graphicsUVStartsAtTop ? new Rect(0,1,1,-1) : new Rect(0,0,1,1);
            busy = false;
            if (over!=null && over!=hud) over.Hide(true);
            next.Show();
            Veil();
        }
        bool busy;
        void Veil()
        {
            bool stopped = ride.screen!=ScreenMode.Playing && ride.screen!=ScreenMode.Start;
            still.enabled = stopped;
            dim.enabled = stopped || Top==settings;
            dim.color = Make.Alpha(Chowrastha.UI.Palette.Night,Make.Shade(Top==settings ? .68f : .55f));
            hud.fade.Show(ride.screen==ScreenMode.Playing && Top==hud);
        }

        /// The scene behind the main menu changes from one slow camera move to the next through a short dark moment.
        void LateUpdate()
        {
            if (!started || still.enabled || ride.screen!=ScreenMode.Start) return;
            float a = Mathf.Max(Top==settings ? Make.Shade(.68f) : 0,RiderView.Cut);
            dim.enabled = a>.002f;
            dim.color = Make.Alpha(Chowrastha.UI.Palette.Night,a);
        }

        void Update()
        {
            if (!started) return;
            if (covered)
            {
                bool there = Hub.WorldReady() && loading.Finished;
                if (HR.Game.Ride.Main.automation || Streets.Arg("-press")!=null && !Splashed) there = Hub.WorldReady();
                if (!there) return;
                covered = false;
                if (float.IsInfinity(Streets.Zero)) Streets.Zero = Time.unscaledTime;
                loading.Hide();
                if (!ready) { ready = true; Top?.Show(); Veil(); if (Top==hud && Streets.Arg("-map")!=null) Go(map); }
                Debug.Log($"HR UI in the city after {Time.realtimeSinceStartup:F1} s");
            }
            if (changeAt>0 && Time.unscaledTime>changeAt)
            {
                changeAt = -1;
                ride.Park();
                if (!Hub.WorldReady()) { Cover(); return; }
            }
            if (ride.screen!=was)
            {
                was = ride.screen;
                if (ride.screen==ScreenMode.Playing && Top!=hud && Top!=map) BackToRide();
            }
            // while riding the pointer shows itself only when the mouse is moved
            if ((Input.mousePosition-mouse).sqrMagnitude>4) { mouse = Input.mousePosition; mouseAt = Time.unscaledTime; }
            if (!Photo.On) Cursor.visible = Top!=hud || Time.unscaledTime-mouseAt<2.5f || keys.area.Over;
            Button();
            // photo mode has its own keys; the one that closes it must not pause the ride as well
            if (Photo.On) photoAt = Time.frameCount;
            if (busy || Time.frameCount-photoAt<2) return;
            if (Keys.Down(Act.Controls) && !(Top==settings && settings.Listening)) { Controls(); return; }
            Top?.Tick();
        }
        Vector3 mouse;
        float mouseAt = -9;
        int photoAt = -9;
        void Button()
        {
            bool riding = Top==hud;
            bool on = !busy && !covered && !Photo.On && !(Top==settings && settings.ShowsKeys) && (!riding || ride.screen==ScreenMode.Playing && HR.Game.Settings.Get(Setting.Display)>0 && !RiderView.Cinematic && !Replay.Showing);
            // under the name of the place while riding, left of the round buttons on the map, in the corner otherwise
            float right = riding ? 48 : Top==map ? 200 : 96, top = riding ? HR.Game.Settings.Get(Setting.Display)>1 ? 160 : 48 : Top==map ? 50 : 84;
            keys.Place(on,right,top,riding ? HR.Game.Settings.Size : 1);
        }
        static bool Splashed => Streets.Arg("-splash")!=null;

        /// Pictures for test runs: -shots <folder> -at menu@2,map@5 saves menu.png two seconds after the city is there, and leaves after the last one.
        /// Names that start with "load" count from the start of the game instead.
        static IEnumerator Pictures(bool early)
        {
            string folder = Streets.Arg("-shots");
            System.IO.Directory.CreateDirectory(folder);
            foreach (var one in Streets.Arg("-at").Split(','))
            {
                var p = one.Split('@');
                if (p[0].StartsWith("load")!=early) continue;
                float when = float.Parse(p[1],System.Globalization.CultureInfo.InvariantCulture);
                while ((early ? Time.realtimeSinceStartup : Streets.Clock)<when) yield return null;
                yield return new WaitForEndOfFrame();
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,p[0]+".png"),image.EncodeToPNG());
                Destroy(image);
                var ride = HR.Game.Ride.Main;
                Debug.Log(early ? "HR PICTURE "+p[0] : $"HR PICTURE {p[0]} {ride.screen} speed {Rider.Main.state.speed*3.6f:F0} area {ride.area} towards {ride.towards}");
            }
            if (!early) Application.Quit();
        }

        /// Words for test runs: -type "Alwal@6" writes into the search field of the map.
        IEnumerator Typing()
        {
            string spec = Streets.Arg("-type");
            if (string.IsNullOrEmpty(spec)) yield break;
            foreach (var one in spec.Split(','))
            {
                var p = one.Split('@');
                while (Streets.Clock<float.Parse(p[1],System.Globalization.CultureInfo.InvariantCulture)) yield return null;
                map.field.ActivateInputField();
                yield return null;
                yield return null;
                map.field.text = p[0];
            }
        }

        /// Clicks for test runs: -click 1200,500@9 clicks there, from the top left of the window, nine seconds after the start.
        IEnumerator Clicks()
        {
            string spec = Streets.Arg("-click");
            if (string.IsNullOrEmpty(spec)) yield break;
            foreach (var one in spec.Split('|'))
            {
                var p = one.Split('@');
                var xy = p[0].Split(',');
                float N(string s) => float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
                while (Streets.Clock<N(p[1])) yield return null;
                var data = new PointerEventData(EventSystem.current) { position=new Vector2(N(xy[0]),Screen.height-N(xy[1])), button=PointerEventData.InputButton.Left };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(data,hits);
                string what = "nothing";
                if (hits.Count>0)
                {
                    data.pointerCurrentRaycast = data.pointerPressRaycast = hits[0];
                    var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                    what = target ? target.name : hits[0].gameObject.name;
                    if (map.Open && target==map.surface.gameObject)
                    {
                        var r = (RectTransform)map.road.transform;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(r,data.position,null,out var at);
                        map.Click(at-r.rect.center);
                    }
                    else if (target) ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);
                }
                Debug.Log($"HR CLICK {one} {what}");
            }
        }
    }
}
