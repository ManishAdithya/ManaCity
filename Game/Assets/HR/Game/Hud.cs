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
        StreetMap minimap;
        Text speed, goal, points, timer, title, summary, quality, alert;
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
            for (int i=0; i<speeds.Length; i++) speeds[i] = i.ToString("000");
            BuildDash(root);
            BuildStart(root);
            menu = Panel(root,0,0,570,550,Ink);
            title = Label(menu,"",0,205,510,58,40,Gold);
            summary = Label(menu,"",0,141,530,72,20,Color.white);
            resume = Action(menu,"RESUME",0,58,460,55,()=>ride.Show(ScreenMode.Playing),true);
            Action(menu,"RESTART",0,-10,460,55,()=>ride.StartRide(ride.rush));
            quality = Action(menu,"",0,-78,460,55,ChangeQuality).GetComponentInChildren<Text>();
            Action(menu,"CHANGE START",0,-146,460,55,()=>ride.Show(ScreenMode.Start));
            Label(menu,"F9  REPLAY      F10  CINEMATIC",0,-220,500,30,17,Gold);
            Sync();
        }

        void BuildDash(RectTransform root)
        {
            dash = Box(root,0,0,1600,900);
            var panel = Panel(dash,-620,-272,286,288,Ink);
            minimap = Map(panel,0,12,270,248,false);
            Label(panel,Credit,0,-128,280,24,15,Color.white);
            var dial = Panel(dash,650,-350,215,130,Ink);
            speed = Label(dial,"000",0,12,200,90,72,Color.white);
            Label(dial,"K M / H",0,-40,160,26,18,Gold);
            race = Panel(dash,0,376,730,80,Ink);
            goal = Label(race,"", -202,0,310,74,22,Color.white);
            timer = Label(race,"",30,0,140,68,36,Gold);
            points = Label(race,"",230,0,256,68,22,Color.white);
            alert = Label(dash,"",0,295,640,50,28,Gold);
        }

        void BuildStart(RectTransform root)
        {
            start = Panel(root,0,0,1220,788,Ink);
            Label(start,"HYDERABAD RUSH",-307,320,580,85,48,Color.white);
            Label(start,"N O R T H   E D I T I O N",-307,269,500,42,19,Gold);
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
            Label(start,"WASD / ARROWS   RIDE      SPACE   REAR BRAKE\nH   HORN     C   LOOK BACK     V   SWITCH     R   RESET\nESC   MENU     F9   REPLAY     F10   CINEMATIC",-307,-309,568,100,17,Color.white);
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

        void ChangeQuality()
        {
            Rider.Quality = (Rider.Quality+1)%3;
            Hub.ApplyQuality(Rider.Quality);
            Sync();
        }

        void Update()
        {
            if (Time.unscaledTime<refresh) return;
            refresh = Time.unscaledTime+.1f;
            Sync();
        }

        void Sync()
        {
            bool playing = ride.screen==ScreenMode.Playing;
            bool choosing = ride.screen==ScreenMode.Start;
            dash.gameObject.SetActive(playing && !RiderView.Cinematic);
            start.gameObject.SetActive(choosing);
            menu.gameObject.SetActive(!playing && !choosing);
            if (!playing)
            {
                if (choosing) return;
                bool paused = ride.screen==ScreenMode.Paused;
                resume.gameObject.SetActive(paused);
                title.text = paused ? "PAUSED" : ride.screen==ScreenMode.Finished ? "ARRIVED" : "TIME UP";
                summary.text = ride.rush ? $"{ride.score} PTS    {ride.metres:0} M\n{ride.collisions} COLLISIONS    {ride.reds} RED LIGHTS" : "FREE ROAM";
                quality.text = "QUALITY    /    "+Levels[Rider.Quality];
                return;
            }
            minimap.SetVerticesDirty();
            int kph = Mathf.Clamp(Mathf.RoundToInt(Hub.PlayerSpeed*3.6f),0,100);
            if (kph!=lastSpeed) speed.text = speeds[lastSpeed=kph];
            race.gameObject.SetActive(ride.rush);
            alert.text = ride.wrong ? "WRONG SIDE" : "";
            if (!ride.rush) return;
            goal.text = $"{map.names[ride.goal]}\n{ride.distance:0} M";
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
