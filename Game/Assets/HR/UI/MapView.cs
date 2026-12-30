using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// The whole city from above and a route through it. A route is only tried out here; it is ridden when the player says so.
    public sealed class MapView : View
    {
        public RoadMap road;
        public Press surface;
        public RectTransform labels, scaleBar;
        public TextMeshProUGUI scaleText;
        public Image player, pin, tag;
        public TextMeshProUGUI tagText;
        public TMP_InputField field;
        public Image fieldFace;
        public KeyCap fieldKey;
        public RectTransform list, route;
        public TextMeshProUGUI listTitle, empty;
        public ResultRow[] results;
        public TextMeshProUGUI from, to, toRoad, arrival, minutes, distance, more;
        public TeluguName toTelugu;
        public Image[] stepIcons;
        public TextMeshProUGUI[] stepTexts, stepNotes, stepDistances;
        public GameObject[] stepRows;
        public Press steps;
        public KitButton ride, clear, back;
        public Press zoomIn, zoomOut, centre;
        public HintRow hints;
        public Sprite[] turns;
        Ride game;
        Streets map;
        Places places;
        readonly List<Places.Found> found = new();
        readonly List<Label> pool = new();
        HR.Game.Navigation plan;
        Lane target;
        string targetName;
        int chosen, firstStep;
        bool dragging, moved, own;
        Vector2 dragStart, prior;
        float glide;
        Vector3 glideTo;

        sealed class Label { public RectTransform at; public TextMeshProUGUI text; public TeluguName telugu; public Vector3 place; public float up; }

        void Awake()
        {
            game = Ride.Main;
            map = Streets.Map;
            places = new Places(map);
            for (int i=0; i<results.Length; i++)
            {
                int k = i;
                results[i].area.over = () => { chosen = k; Mark(); };
                results[i].area.click = () => Take(k);
            }
            field.onValueChanged.AddListener(_ => { chosen = 0; Search(); });
            field.onSelect.AddListener(_ => { fieldFace.sprite = Kit.Main.Sprite("Fields/search-field-focus"); chosen = 0; Search(); });
            field.onDeselect.AddListener(_ => { fieldFace.sprite = Kit.Main.Sprite("Fields/search-field"); });
            ride.click = Go;
            clear.click = Clear;
            back.click = Leave;
            zoomIn.click = () => Zoom(1,Vector2.zero);
            zoomOut.click = () => Zoom(-1,Vector2.zero);
            centre.click = Centre;
        }

        Vector3 Me => game.screen==ScreenMode.Start ? Hub.StartPosition : Hub.Player.position;

        public override void Show()
        {
            base.Show();
            game.Browse(true);
            own = game.guiding;
            plan = own ? game.nav : null;
            targetName = game.targetName;
            field.SetTextWithoutNotify("");
            road.offset = Vector2.zero;
            road.turn = 0;
            road.zoom = .3f;
            road.focus = Me;
            glide = 0;
            if (own) FitRoute();
            road.Refresh(true);
            Redraw();
        }
        public override void Hide(bool atOnce = false)
        {
            base.Hide(atOnce);
            field.DeactivateInputField();
            game.Browse(false);
        }
        public override void Redraw()
        {
            clear.cap.Set(KeyCode.X);
            back.cap.Set(Keys.Shown(Act.Map));
            back.label.text = game.screen==ScreenMode.Start ? "Main menu" : "Back to ride";
            ride.cap.Set(KeyCode.Return);
            fieldKey.Set(KeyCode.Tab);
            hints.Set((new[] { KeyCode.Mouse0 },"Set destination"),(new[] { KeyCode.Mouse1 },"Move"),(new[] { KeyCode.Mouse2 },"Zoom"),(new[] { KeyCode.F },"Find me"));
            hints.GetComponent<RectTransform>().anchoredPosition = new Vector2(-48-hints.Width,hints.GetComponent<RectTransform>().anchoredPosition.y);
            Plan();
            Label_();
        }


        void Search()
        {
            string text = field.text;
            if (Places.Plain(text).Length==0)
            {
                found.Clear();
                for (int i=0; i<map.names.Length && i<results.Length; i++)
                {
                    map.starts[i].Pose(out var p,out _);
                    found.Add(new Places.Found { name=map.names[i], note="", at=p });
                }
                listTitle.text = "Well-known areas";
            }
            else
            {
                places.Search(text,Me,found,results.Length);
                listTitle.text = "Search results";
            }
            empty.text = found.Count==0 ? "Nothing here by that name" : "";
            for (int i=0; i<results.Length; i++)
            {
                results[i].gameObject.SetActive(i<found.Count);
                if (i<found.Count) results[i].Set(found[i].name,found[i].note,found[i].note=="Road" ? "" : Directions.Distance(Vector3.Distance(found[i].at,Me)));
            }
            Mark();
            bool open = plan==null || field.isFocused;
            list.gameObject.SetActive(open);
            route.gameObject.SetActive(!open);
        }
        void Mark() { for (int i=0; i<results.Length; i++) results[i].Mark(i==chosen); }

        void Take(int i)
        {
            if (i<0 || i>=found.Count) return;
            var f = found[i];
            field.SetTextWithoutNotify("");
            field.DeactivateInputField();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            Try(places.Lane(f,Me),f.name);
            if (plan!=null) FitRoute();
        }

        void Try(Lane lane,string name)
        {
            var p = game.Plan(lane);
            if (p==null) { empty.text = "No road goes there"; Debug.Log($"HR MAP no route to {name}"); return; }
            plan = p;
            own = false;
            target = lane;
            targetName = name;
            firstStep = 0;
            Debug.Log($"HR MAP route to {name}: {plan.distance:F0} m, {plan.steps.Count} steps, first {Directions.Say(plan.steps[0],name)}");
            Plan();
            Label_();
        }

        void Plan()
        {
            road.Route(plan?.points);
            bool have = plan!=null && plan.points.Count>0;
            if (!have) plan = null;
            ride.usable = have;
            clear.usable = have;
            pin.gameObject.SetActive(have);
            Search();
            if (!have) return;
            from.text = game.screen==ScreenMode.Start ? map.names[map.selected] : game.area.Length>0 ? game.area : "Your place";
            to.text = targetName;
            float w = Mathf.Min(300,to.GetPreferredValues().x);
            toTelugu.picture.rectTransform.anchoredPosition = new Vector2(to.rectTransform.anchoredPosition.x+w+14,toTelugu.picture.rectTransform.anchoredPosition.y);
            toTelugu.Set(targetName);
            var end = plan.points[^1];
            string area = map.areas.Name(end), street = plan.route.Count>0 ? Streets.Street(map.world,plan.route[^1].edge) : "";
            toRoad.text = area.Length>0 && area!=targetName ? street.Length>0 && street!=targetName ? area+", "+street : area : street!=targetName ? street : "";
            float left = own ? game.distance : plan.distance, seconds = own ? game.SecondsLeft : plan.Seconds(Rider.Main.auto);
            float clock = game.screen==ScreenMode.Start ? Directions.Evening : game.clock;
            arrival.text = Directions.Clock(clock+seconds);
            minutes.text = Directions.Minutes(seconds);
            distance.text = Directions.Distance(left);
            tagText.text = targetName;
            tag.rectTransform.sizeDelta = new Vector2(tagText.GetPreferredValues().x+36,52);
            Steps();
        }

        void Steps()
        {
            int n = plan.steps.Count, shown = stepRows.Length;
            firstStep = Mathf.Clamp(firstStep,0,Mathf.Max(0,n-shown));
            float done = own ? Mathf.Max(0,plan.distance-game.distance) : 0;
            for (int i=0; i<shown; i++)
            {
                int k = firstStep+i;
                stepRows[i].SetActive(k<n);
                if (k>=n) continue;
                var s = plan.steps[k];
                float before = k>0 ? plan.steps[k-1].at : done;
                stepIcons[i].sprite = turns[(int)s.turn];
                stepIcons[i].color = k==0 ? Palette.Amber : Palette.Ivory;
                string more = Directions.Detail(s);
                stepTexts[i].text = Directions.Say(s,targetName);
                stepNotes[i].text = more;
                stepTexts[i].rectTransform.anchoredPosition = new Vector2(66,(more.Length>0 ? -21 : -30)+20.8f);
                stepDistances[i].text = Directions.Distance(s.at-before);
            }
            more.text = n>shown ? $"{firstStep+1} to {Mathf.Min(n,firstStep+shown)} of {n}, scroll for more" : "";
        }

        void Go()
        {
            if (plan==null) return;
            if (own) { Leave(); return; }
            var lane = target;
            string name = targetName;
            if (game.screen==ScreenMode.Start) { Flow.Main.Ride(); game.Navigate(lane,name); }
            else { game.Navigate(lane,name); Flow.Main.BackToRide(); }
            Debug.Log($"HR MAP riding to {name} {game.distance:F0} m, arrival {Directions.Clock(game.clock+game.SecondsLeft)}");
        }
        void Clear()
        {
            if (plan==null) return;
            if (own) game.Clear();
            plan = null;
            own = false;
            Plan();
            Label_();
        }
        void Leave() => Flow.Main.Back();
        void Centre() { glideTo = Me; glide = 1; }

        void FitRoute()
        {
            var b = new Bounds(plan.points[0],Vector3.zero);
            foreach (var p in plan.points) b.Encapsulate(p);
            var r = ((RectTransform)road.transform).rect;
            float w = r.width>10 ? r.width : 1340, h = r.height>10 ? r.height : 1080;
            road.zoom = Mathf.Clamp(Mathf.Min((w-320)/Mathf.Max(60,b.size.x),(h-300)/Mathf.Max(60,b.size.z)),.075f,.9f);
            road.focus = b.center;
            glide = 0;
            Label_();
        }

        void Zoom(float wheel,Vector2 mouse)
        {
            var under = road.World(mouse);
            road.zoom = Mathf.Clamp(road.zoom*Mathf.Pow(1.22f,wheel),.075f,2.2f);
            var now = road.World(mouse);
            road.focus += under-now;
            glide = 0;
        }

        public override void Tick()
        {
            if (field.isFocused)
            {
                if (Nav.Back) { field.SetTextWithoutNotify(""); field.DeactivateInputField(); Search(); }
                else if (Streets.Down(KeyCode.DownArrow)) { chosen = Mathf.Min(chosen+1,found.Count-1); Mark(); }
                else if (Streets.Down(KeyCode.UpArrow)) { chosen = Mathf.Max(chosen-1,0); Mark(); }
                else if (Nav.Enter) Take(chosen);
                return;
            }
            if (Nav.Back || Keys.Down(Act.Map)) { Leave(); return; }
            if (Streets.Down(KeyCode.Tab) || Streets.Down(KeyCode.Slash)) { field.ActivateInputField(); return; }
            if (plan==null)
            {
                if (Streets.Down(KeyCode.DownArrow)) { chosen = (chosen+1)%found.Count; Mark(); }
                else if (Streets.Down(KeyCode.UpArrow)) { chosen = (chosen+found.Count-1)%found.Count; Mark(); }
                else if (Nav.Enter) { Take(chosen); return; }
            }
            else if (Nav.Enter) { Go(); return; }
            if (Streets.Down(KeyCode.X)) Clear();
            if (Streets.Down(KeyCode.F)) Centre();
            Mouse();
        }

        /// Test runs click with -click 1200,500@9 in screen dots from the top left.
        void Mouse()
        {
            var rect = (RectTransform)road.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,Input.mousePosition,null,out var mouse);
            mouse -= rect.rect.center;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel!=0 && steps.Over && plan!=null) { firstStep -= (int)Mathf.Sign(wheel); Steps(); }
            else if (wheel!=0 && surface.Over) Zoom(wheel,mouse);
            if (Streets.Down(KeyCode.Equals) || Streets.Down(KeyCode.KeypadPlus)) Zoom(1,Vector2.zero);
            if (Streets.Down(KeyCode.Minus) || Streets.Down(KeyCode.KeypadMinus)) Zoom(-1,Vector2.zero);
            if (surface.Down && Input.GetMouseButtonDown(0)) { dragging = true; moved = false; dragStart = prior = mouse; }
            if (!dragging) return;
            if ((mouse-dragStart).sqrMagnitude>36) moved = true;
            if (moved) { road.focus -= new Vector3(mouse.x-prior.x,0,mouse.y-prior.y)/road.zoom; glide = 0; }
            prior = mouse;
            if (Input.GetMouseButton(0)) return;
            dragging = false;
            if (!moved) Click(mouse);
        }
        public void Click(Vector2 at)
        {
            var p = road.World(at);
            var lane = map.Nearest(p);
            lane.Pose(out var onRoad,out _);
            // a known building where the click was, else the area; never a name from somewhere else
            string near = Areas.Landmark(p,60), area = map.areas.Name(onRoad), street = Streets.Street(map.world,lane.edge);
            Try(lane,near.Length>0 ? near : area.Length>0 ? area : street.Length>0 ? street : "Chosen place");
        }

        Vector3 drawnFocus;
        float drawnZoom;
        void LateUpdate()
        {
            if (!Open) return;
            if (glide>0)
            {
                road.focus = Vector3.Lerp(road.focus,glideTo,1-Mathf.Exp(-Time.unscaledDeltaTime*9));
                if ((road.focus-glideTo).sqrMagnitude<4) glide = 0;
            }
            float limit = 7500;
            road.focus = new Vector3(Mathf.Clamp(road.focus.x,-limit,limit),0,Mathf.Clamp(road.focus.z,-limit,limit));
            bool other = drawnZoom!=road.zoom;
            road.Refresh();
            if (other || drawnFocus!=road.focus)
            {
                if (other || (drawnFocus-labelled).sqrMagnitude*road.zoom*road.zoom>90*90) Label_();
                drawnFocus = road.focus;
                drawnZoom = road.zoom;
                Bar();
            }
            for (int i=0; i<symbols.Count && i<badges.Count; i++) badges[i].rectTransform.anchoredPosition = road.Point(symbols[i].at);
            foreach (var l in pool) if (l.at.gameObject.activeSelf) l.at.anchoredPosition = road.Point(l.place)+new Vector2(0,l.up);
            player.rectTransform.anchoredPosition = road.Point(Me);
            player.rectTransform.localRotation = Quaternion.Euler(0,0,-(game.screen==ScreenMode.Start ? Hub.StartRotation.eulerAngles.y : Hub.Player.eulerAngles.y));
            if (plan!=null) pin.rectTransform.anchoredPosition = road.Point(plan.points[^1]);
        }

        void Bar()
        {
            float[] lengths = { 50,100,200,500,1000,2000,5000 };
            float best = lengths[0];
            foreach (float l in lengths) if (l*road.zoom<=250) best = l;
            scaleBar.sizeDelta = new Vector2(best*road.zoom,scaleBar.sizeDelta.y);
            scaleText.text = best>=1000 ? best/1000+" km" : best+" m";
        }

        List<(string name,string kind,Vector3 at,int weight)> known = new();
        readonly List<(string name,string kind,Vector3 at,int weight)> symbols = new();
        readonly List<Image> badges = new();
        void Symbols()
        {
            while (badges.Count<symbols.Count)
            {
                var b = Make.Picture(pool.Count>0 ? pool[0].at.parent : road.transform,"Navigation/north",0,0,27,27,Color.white);
                Make.Middle(b.rectTransform,0,0);
                b.transform.SetAsFirstSibling();
                badges.Add(b);
            }
            for (int i=0; i<badges.Count; i++)
            {
                badges[i].gameObject.SetActive(i<symbols.Count);
                if (i>=symbols.Count) continue;
                badges[i].sprite = Badges.Of(symbols[i].kind);
                badges[i].rectTransform.anchoredPosition = road.Point(symbols[i].at);
            }
        }

        Vector3 labelled;
        readonly List<Rect> taken = new();
        /// Names people know first and largest, then known buildings, then roads and colonies when there is room to read them.
        void Label_()
        {
            labelled = road.focus;
            if (known.Count==0) known.AddRange(Badges.Known(map.world));
            int used = 0;
            taken.Clear();
            var view = ((RectTransform)road.transform).rect;
            view.position = -view.size*.5f;
            void Block(Vector3 p,float w,float h) { var at = road.Point(p); taken.Add(new Rect(at.x-w*.5f,at.y-h*.5f,w,h)); }
            Block(Me,46,46);
            // no name runs under the buttons and hints that lie on the map
            taken.Add(new Rect(view.xMax-430,view.yMax-112,430,76));
            taken.Add(new Rect(view.xMax-116,view.yMax-262,116,262));
            taken.Add(new Rect(view.xMax-846,view.yMin,846,86));
            if (plan!=null) { var e = road.Point(plan.points[^1]); taken.Add(new Rect(e.x-26,e.y,60+tag.rectTransform.sizeDelta.x,84)); }
            bool Put(Vector3 p,string name,float size,Face face,Color tint,bool telugu,float up = 0)
            {
                var at = road.Point(p)+new Vector2(0,up);
                if (used>=120 || !view.Contains(at)) return false;
                if (used==pool.Count) pool.Add(New());
                var l = pool[used];
                l.text.font = Kit.Main.Font(face);
                l.text.fontSharedMaterial = Outline(face);
                l.text.fontSize = size;
                l.text.text = name;
                float w = l.text.GetPreferredValues().x, h = size*1.15f;
                l.telugu.size = size*.72f;
                bool two = l.telugu.Set(telugu ? name : "");
                var box = new Rect(at.x-Mathf.Max(w,l.telugu.Width)*.5f-6,at.y-h*.5f-(two ? size*.9f : 0),Mathf.Max(w,l.telugu.Width)+12,h+(two ? size*.9f : 0));
                if (box.xMin<view.xMin || box.xMax>view.xMax) return false;
                foreach (var t in taken) if (t.Overlaps(box)) return false;
                taken.Add(box);
                l.text.color = tint;
                l.telugu.picture.color = Make.Alpha(tint,.8f);
                l.telugu.picture.rectTransform.anchoredPosition = new Vector2(-l.telugu.Width*.5f,-size*.98f);
                l.place = p;
                l.up = up;
                l.at.gameObject.SetActive(true);
                used++;
                return true;
            }
            foreach (bool main in new[] { true,false })
                foreach (var a in map.areas.all)
                    {
                    if (a.main!=main || !main && road.zoom<=.12f || plan!=null && a.name==targetName) continue;
                    // the rider or the destination may stand on the name: then it goes above or below
                    foreach (float up in new[] { 0f,62f,-46f,-96f })
                        if (Put(a.at,a.name=="Suchitra" ? "Suchitra Junction" : a.name,main ? 30 : 25,Face.Headline,Palette.Ivory,main,up)) break;
                }
            // known places: a symbol where they stand and the name below it, the famous ones first
            symbols.Clear();
            if (road.zoom>.18f) for (int weight=0; weight<3; weight++) foreach (var k in known)
            {
                if (k.weight!=weight || road.zoom<(weight==0 ? .18f : weight==1 ? .22f : .28f)) continue;
                var at = road.Point(k.at);
                var box = new Rect(at.x-13,at.y-13,26,26);
                if (symbols.Count>=140 || !view.Contains(at) || taken.Exists(t => t.Overlaps(box))) continue;
                taken.Add(box);
                symbols.Add(k);
                if (road.zoom>(weight==2 ? .4f : .2f) && !Put(k.at,k.name,19,Face.Button,new Color32(236,214,168,255),false,-25)) Put(k.at,k.name,19,Face.Button,new Color32(236,214,168,255),false,25);
            }
            Symbols();
            if (road.zoom>.24f)
            {
                var names = new HashSet<string>();
                foreach (var e in road.named)
                {
                    if (!e.Major || names.Contains(e.name) || e.name.StartsWith("Towards ") || road.zoom<.45f && e.cls.StartsWith("tertiary")) continue;
                    RoadMath.Sample(e,e.length*.5f,out var mid,out _);
                    if (Put(mid,Areas.Road(e.name),20,Face.Body,Make.Label,false)) names.Add(e.name);
                }
            }
            if (road.zoom>.42f) foreach (var p in map.places) if (map.areas.all.Find(a => a.name==p.name)==null) Put(new Vector3(p.x,0,p.z),p.name,20,Face.Body,Palette.Granite,false);
            if (road.zoom>1.1f) foreach (var p in map.landmarks) if (p.kind!="tree" && p.kind!="landmark" && !known.Exists(k => (k.at.x-p.x)*(k.at.x-p.x)+(k.at.z-p.z)*(k.at.z-p.z)<40*40)) Put(new Vector3(p.x,0,p.z),p.name,20,Face.Body,Palette.Granite,false);
            for (int i=used; i<pool.Count; i++) pool[i].at.gameObject.SetActive(false);
        }
        /// Some roads are written without capitals on the map.
        readonly Dictionary<Face,Material> outlines = new();
        Material Outline(Face f)
        {
            if (outlines.TryGetValue(f,out var m)) return m;
            m = new Material(Kit.Main.Font(f).material);
            m.SetColor(ShaderUtilities.ID_OutlineColor,new Color32(22,21,20,255));
            m.SetFloat(ShaderUtilities.ID_OutlineWidth,.26f);
            m.SetFloat(ShaderUtilities.ID_FaceDilate,.22f);
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            return outlines[f] = m;
        }
        Label New()
        {
            var r = Make.Node(labels,"Label",0,0,0,0);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f);
            var t = Make.Text(r,"",0,0,22,Face.Body,Palette.Ivory,0,.5f);
            Make.Middle(t.rectTransform,0,-7);
            return new Label { at=r, text=t, telugu=Make.Telugu(r,0,0,20,Palette.Ivory) };
        }
    }
}
