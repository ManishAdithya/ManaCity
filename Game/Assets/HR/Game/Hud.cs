using HR.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.Game
{
    public sealed class Hud : MonoBehaviour, IGameSystem
    {
        public int Order => 300;
        public static readonly Color32 Gold = new(255,201,46,255);
        static readonly Color32 Ink = new(12,19,26,238), Slate = new(34,48,59,255);
        static readonly string[] Levels = { "LOW", "MEDIUM", "HIGH" };
        const string Credit = "© OpenStreetMap contributors";
        Font font;
        Ride ride;
        Streets map;
        RectTransform start, menu, dash, race;
        StreetMap minimap, atlas;
        RectTransform sheet;
        Text location, instruction, compass, status;
        readonly Text[] labels = new Text[24];
        Vector2 dragStart, prior;
        Vector3 lastPosition;
        float lastYaw;
        bool dragging, moved, relabel;
        static readonly string[] Bearings = { "N","NE","E","SE","S","SW","W","NW" };
        Text speed, goal, points, timer, title, summary, quality, pace, alert;
        Button resume;
        readonly Button[] rows = new Button[8], pins = new Button[8];
        float refresh;
        int lastSpeed = -1;
        readonly string[] speeds = new string[101];

        public void Begin(WorldData w)
        {
            map = Streets.Map;
            ride = Ride.Main;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!EventSystem.current) new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
            var canvas = new GameObject("Rider HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = (RectTransform)canvas.transform;
            for (int i=0; i<speeds.Length; i++) speeds[i] = i.ToString();
            BuildDash(root);
            BuildStart(root);
            menu = Panel(root,0,0,570,686,Ink);
            title = Label(menu,"",0,273,510,58,40,Gold);
            summary = Label(menu,"",0,209,530,72,20,Color.white);
            resume = Action(menu,"RESUME",0,126,460,55,()=>ride.Show(ScreenMode.Playing),true);
            Action(menu,"RESTART",0,58,460,55,()=>ride.StartRide(ride.rush));
            quality = Action(menu,"",0,-10,460,55,ChangeQuality).GetComponentInChildren<Text>();
            pace = Action(menu,"",0,-78,460,55,()=>{ steady = !steady; PlayerPrefs.SetInt("steady",steady ? 1 : 0); Pace(); Sync(); }).GetComponentInChildren<Text>();
            Action(menu,"CHANGE START",0,-146,460,55,()=>ride.Show(ScreenMode.Start));
            Action(menu,"QUIT GAME",0,-214,460,55,Quit);
            Label(menu,"M  MAP      B  REVERSE      F9  REPLAY      F10  CAMERA",0,-288,500,30,17,Gold);
            steady = Streets.Arg("-fps")!="free" && (ride.automation || PlayerPrefs.GetInt("steady",1)==1);
            Pace();
            BuildAtlas(root);
            if (Streets.Arg("-map")!=null && ride.screen==ScreenMode.Playing) ToggleMap();
            Sync();
        }

        void BuildDash(RectTransform root)
        {
            dash = Box(root,0,0,1600,900);
            var panel = Panel(dash,-682,320,212,236,Ink);
            minimap = Map(panel,0,10,200,204,false);
            Label(panel,Credit,0,-105,212,20,11,Color.white);
            location = Label(Panel(dash,-583,174,410,42,Ink),"",0,0,396,40,18,Color.white);
            instruction = Label(Panel(dash,-478,306,184,78,Ink),"",0,0,176,72,18,Gold);
            compass = Label(panel,"N",-78,90,40,30,18,Gold);
            var dial = Panel(dash,-508,396,124,84,Ink);
            speed = Label(dial,"0",0,10,120,60,46,Color.white);
            Label(dial,"KM/H",0,-27,110,20,14,Gold);
            race = Panel(dash,0,376,730,80,Ink);
            goal = Label(race,"", -202,0,310,74,22,Color.white);
            timer = Label(race,"",30,0,140,68,36,Gold);
            points = Label(race,"",230,0,256,68,22,Color.white);
            alert = Label(dash,"",0,295,640,50,28,Gold);
        }

        void BuildStart(RectTransform root)
        {
            start = Panel(root,0,0,1220,788,Ink);
            Label(start,Hub.Title,-307,320,580,85,48,Color.white);
            Label(start,"NORTH HYDERABAD     /     CHOOSE A START",-307,269,500,42,19,Gold);
            Map(start,280,23,610,690,true);
            Label(start,Credit,280,-343,560,30,17,Color.white);
            for (int i=0; i<rows.Length; i++)
            {
                int index = i;
                rows[i] = Action(start,$"{i+1:00}    {map.names[i]}",-307,207-i*48,460,42,()=>Select(index));
                map.starts[i].Pose(out var p,out _);
                var coord = StreetMap.Pin(p);
                pins[i] = Action(start,(i+1).ToString(),280+coord.x,23+coord.y,30,30,()=>Select(index));
            }
            Select(map.selected);
            Action(start,"FREE ROAM",-426,-210,221,66,()=>ride.StartRide(false));
            Action(start,"RUSH HOUR",-188,-210,221,66,()=>ride.StartRide(true),true);
            Action(start,"QUIT",-552,372,96,34,Quit);
            Label(start,"WASD / ARROWS   RIDE      SPACE   REAR BRAKE\nH   HORN     C   LOOK BACK     V   SWITCH     R   RESET\nB   REVERSE     M   MAP     ESC   MENU",-307,-309,568,100,17,Color.white);
        }

        void Select(int index)
        {
            map.Select(index);
            for (int i=0; i<rows.Length; i++)
            {
                Highlight(rows[i],index==i);
                Highlight(pins[i],index==i);
            }
        }

        static void Highlight(Button b,bool selected)
        {
            b.image.color = selected ? Gold : Slate;
            b.GetComponentInChildren<Text>().color = selected ? (Color)Ink : Color.white;
        }

        bool steady;
        /// Steady: every picture is shown for the same number of screen refreshes, close to 60 a second, so motion is even and the laptop stays cooler.
        void Pace()
        {
            float hz = (float)Screen.currentResolution.refreshRateRatio.value;
            QualitySettings.vSyncCount = steady && hz>0 ? Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4) : 1;
        }
        static void Quit() { Debug.Log("HR QUIT"); Application.Quit(); }

        void ChangeQuality()
        {
            Rider.Quality = (Rider.Quality+1)%3;
            Hub.ApplyQuality(Rider.Quality);
            Sync();
        }

        void BuildAtlas(RectTransform root)
        {
            sheet = Panel(root,0,0,1600,900,Ink);
            sheet.anchorMin = Vector2.zero;
            sheet.anchorMax = Vector2.one;
            sheet.sizeDelta = Vector2.zero;
            atlas = Map(sheet,165,0,1250,880,false);
            atlas.full = true;
            for (int i=0; i<labels.Length; i++)
            {
                var label = labels[i] = Label(atlas.rectTransform,"",0,0,205,26,16,Color.white);
                label.gameObject.AddComponent<Outline>().effectColor = Color.black;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            Label(sheet,Hub.Title,-625,377,330,60,32,Color.white);
            Label(sheet,"SET DESTINATION",-625,313,300,42,17,Gold);
            for (int i=0; i<map.names.Length; i++)
            {
                int index = i;
                Action(sheet,map.names[i],-625,255-i*52,270,45,()=>Route(map.starts[index],map.names[index]));
            }
            status = Label(sheet,"",-625,-198,310,96,19,Gold);
            Label(sheet,"Click a road to route\nDrag to pan   /   Scroll to zoom",-625,-292,315,68,17,Color.white);
            Action(sheet,"M    BACK TO RIDE",-625,-372,270,54,ToggleMap,true);
            Label(sheet,Credit,610,-411,340,32,16,Color.white);
            Label(sheet,"N  ^",741,402,70,44,22,Gold);
            sheet.gameObject.SetActive(false);
        }

        void Route(Lane lane,string name)
        {
            if (!ride.Navigate(lane,name)) { status.text = "No connected route"; return; }
            status.text = name+"\n"+ride.distance.ToString("0")+" m";
            atlas.SetVerticesDirty();
            relabel = true;
        }

        void ToggleMap()
        {
            ride.browsing = !ride.browsing;
            Time.timeScale = ride.browsing ? 0 : 1;
            sheet.gameObject.SetActive(ride.browsing);
            dragging = false;
            if (ride.browsing)
            {
                atlas.focus = Hub.Player.position;
                status.text = ride.guiding ? ride.targetName+"\n"+ride.distance.ToString("0")+" m" : "";
                relabel = true;
            }
            minimap.SetVerticesDirty();
            Sync();
        }

        void MapInput()
        {
            if (relabel && !dragging)
            {
                Canvas.ForceUpdateCanvases();
                int used = 0;
                void Mark(Vector3 world,string caption,Color color)
                {
                    var at = atlas.MapPoint(world);
                    if (used>=labels.Length || Mathf.Abs(at.x)>525 || Mathf.Abs(at.y)>385 ||
                        (at-atlas.MapPoint(Hub.Player.position)).sqrMagnitude<2400) return;
                    for (int j=0; j<used; j++)
                    {
                        var delta = labels[j].rectTransform.anchoredPosition-at;
                        if (labels[j].text==caption || Mathf.Abs(delta.x)<210 && Mathf.Abs(delta.y)<35) return;
                    }
                    var label = labels[used++];
                    label.rectTransform.anchoredPosition = at;
                    label.color = color;
                    label.text = caption;
                }
                if (ride.guiding) Mark(ride.destination,ride.targetName,Gold);
                foreach (var point in map.places) Mark(new Vector3(point.x,0,point.z),point.name,Gold);
                foreach (var edge in atlas.named)
                {
                    RoadMath.Sample(edge,edge.length*.5f,out var mid,out _);
                    Mark(mid,edge.name,Color.white);
                }
                foreach (var point in map.landmarks) Mark(new Vector3(point.x,0,point.z),point.name,Color.cyan);
                for (; used<labels.Length; used++) labels[used].text = "";
                relabel = false;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(atlas.rectTransform,Input.mousePosition,null,out var mouse);
            if (!dragging && !atlas.rectTransform.rect.Contains(mouse)) return;
            if (Input.GetMouseButtonDown(0)) { dragging = true; moved = false; prior = dragStart = mouse; }
            Vector3 offset = new(mouse.x,0,mouse.y);
            float wheel = Input.mouseScrollDelta.y;
            if (wheel!=0)
            {
                var under = atlas.focus+offset/atlas.zoom;
                atlas.zoom = Mathf.Clamp(atlas.zoom*Mathf.Pow(1.22f,wheel),.11f,2);
                atlas.focus = under-offset/atlas.zoom;
            }
            if (dragging && (mouse-dragStart).sqrMagnitude>16) moved = true;
            if (dragging && moved)
            {
                atlas.focus += new Vector3(prior.x-mouse.x,0,prior.y-mouse.y)/atlas.zoom;
                prior = mouse;
            }
            if (wheel!=0 || dragging && moved)
            {
                atlas.SetVerticesDirty();
                if (!relabel) foreach (var label in labels) label.text = "";
                relabel = true;
            }
            if (!dragging || Input.GetMouseButton(0)) return;
            dragging = false;
            if (moved) return;
            var p = atlas.focus+offset/atlas.zoom;
            var lane = map.Nearest(p);
            string name = Streets.Street(map.world,lane.edge);
            if (name.Length==0) name = map.Neighbourhood(p);
            Route(lane,name.Length==0 ? "Map pin" : name);
        }

        void Update()
        {
            if (ride.screen==ScreenMode.Playing && Streets.Down(KeyCode.M)) ToggleMap();
            if (ride.browsing) { MapInput(); return; }
            if (Time.unscaledTime<refresh) return;
            refresh = Time.unscaledTime+.1f;
            Sync();
        }

        void Sync()
        {
            bool playing = ride.screen==ScreenMode.Playing;
            bool choosing = ride.screen==ScreenMode.Start;
            dash.gameObject.SetActive(playing && !ride.browsing && !RiderView.Cinematic);
            start.gameObject.SetActive(choosing);
            menu.gameObject.SetActive(!playing && !choosing);
            if (!playing)
            {
                if (choosing) return;
                bool paused = ride.screen==ScreenMode.Paused;
                resume.gameObject.SetActive(paused);
                title.text = paused ? Hub.Title : ride.screen==ScreenMode.Finished ? "ARRIVED" : "TIME UP";
                summary.text = ride.rush ? $"{ride.score} PTS    {ride.metres:0} M\n{ride.collisions} COLLISIONS    {ride.reds} RED LIGHTS" : "FREE ROAM";
                quality.text = "QUALITY    /    "+Levels[Rider.Quality];
                pace.text = "FRAME RATE    /    "+(steady ? "STEADY 60" : "AS FAST AS POSSIBLE");
                return;
            }
            float yaw = Hub.Player.eulerAngles.y;
            if ((Hub.Player.position-lastPosition).sqrMagnitude>.25f || Mathf.Abs(yaw-lastYaw)>.5f)
            {
                lastPosition = Hub.Player.position;
                lastYaw = yaw;
                minimap.SetVerticesDirty();
            }
            compass.text = Bearings[Mathf.RoundToInt(yaw/45)%8];
            location.text = ride.location;
            location.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(ride.location));
            instruction.text = ride.guiding ? $"{ride.nav.instruction}  {ride.UntilTurn:0} m\n{ride.targetName}" : "M    MAP";
            if (Rider.Main.state.controls.reverse) instruction.text = Rider.Main.auto ? "REVERSE" : "ROLLBACK";
            int kph = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(Hub.PlayerSpeed)*3.6f),0,100);
            if (kph!=lastSpeed) speed.text = speeds[lastSpeed=kph];
            race.gameObject.SetActive(ride.rush);
            alert.text = !Hub.WorldReady() ? "LOADING THE CITY" : ride.wrong ? "WRONG SIDE" : "";
            if (!ride.rush) return;
            goal.text = $"{ride.targetName}\n{ride.distance:0} M";
            int time = Mathf.CeilToInt(ride.remaining);
            timer.text = $"{time/60:00}:{time%60:00}";
            points.text = $"{ride.score} PTS\nCOMBO  x{ride.combo}";
        }

        static RectTransform Box(RectTransform parent,float x,float y,float w,float h)
        {
            var rect = (RectTransform)new GameObject("UI",typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
            return rect;
        }

        static RectTransform Panel(RectTransform parent,float x,float y,float w,float h,Color tint)
        {
            var rect = Box(parent,x,y,w,h);
            rect.gameObject.AddComponent<Image>().color = tint;
            return rect;
        }

        static StreetMap Map(RectTransform parent,float x,float y,float w,float h,bool overview)
        {
            var clip = Panel(parent,x,y,w,h,Slate);
            clip.gameObject.AddComponent<RectMask2D>();
            var graphic = Box(clip,0,0,w,h).gameObject.AddComponent<StreetMap>();
            graphic.overview = overview;
            graphic.raycastTarget = false;
            return graphic;
        }

        Text Label(RectTransform parent,string caption,float x,float y,float w,float h,int size,Color tint)
        {
            var rect = Box(parent,x,y,w*1.12f,h);
            rect.localScale = new Vector3(.88f,1,1);
            var text = rect.gameObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = font;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = size;
            text.color = tint;
            text.text = caption;
            return text;
        }

        Button Action(RectTransform parent,string caption,float x,float y,float w,float h,UnityAction click,bool accent=false)
        {
            var rect = Panel(parent,x,y,w,h,accent ? Gold : Slate);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(click);
            Label(rect,caption,0,0,w,h,20,accent ? (Color)Ink : Color.white);
            return button;
        }
    }
}
