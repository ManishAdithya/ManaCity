using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Known places near the rider on the small map: a round symbol for every one of them, and the names of the nearest beside it, always upright.
    /// The places rebuilt from photographs and those of known.txt; nothing else. Where few are close by, the nearest beyond the map are pinned to its edge with an arrow pointing to them.
    public sealed class MapMarks : MonoBehaviour
    {
        public RoadMap map;
        public Rect[] keepClear; // the rider, north and the map credit
        sealed class Place { public string name, kind; public Vector3 at; public float behind; }
        sealed class Badge { public RectTransform at; public Image picture; public CanvasGroup group; public Place place; public bool wanted; }
        sealed class Mark { public RectTransform at; public Image dot; public TextMeshProUGUI text; public CanvasGroup group; public Place place; public float width; public int side; public bool wanted, far; public Image edge; }
        readonly List<Place> places = new(), near = new();
        readonly List<Mark> marks = new();
        readonly List<Rect> taken = new();
        readonly List<Badge> badges = new();
        readonly List<Place> shown = new();
        readonly Dictionary<Place,Rect> spots = new();
        const int Most = 7, Enough = 5, Pins = 3, Symbols = 22;
        const float Size = 17, Half = 144, Widest = 215;
        float next;

        void Awake()
        {
            foreach (var (name,kind,at,weight) in Badges.Known(Streets.Map.world)) places.Add(new Place { name=name.Replace("Police Station","Police"), kind=kind, at=at, behind=weight==0 ? 0 : weight==1 ? 60 : 130 });
            for (int i=0; i<Symbols; i++)
            {
                var r = Make.Node(transform,"Symbol",0,0,0,0);
                Make.Middle(r,0,0);
                var b = new Badge { at=r, group=r.gameObject.AddComponent<CanvasGroup>(), picture=Make.Picture(r,"Navigation/north",0,0,21,21,Color.white) };
                Make.Middle(b.picture.rectTransform,0,0);
                b.group.alpha = 0;
                badges.Add(b);
            }
            for (int i=0; i<Most; i++)
            {
                var r = Make.Node(transform,"Landmark",0,0,0,0);
                Make.Middle(r,0,0);
                var m = new Mark { at=r, group=r.gameObject.AddComponent<CanvasGroup>() };
                var edge = Make.Picture(r,"Navigation/north",0,0,20,20,Color.white);
                Make.Middle(edge.rectTransform,0,0);
                edge.sprite = Dot;
                edge.color = new Color32(22,21,20,255);
                m.edge = edge;
                m.dot = Make.Picture(r,"Navigation/north",0,0,13,13,Color.white);
                Make.Middle(m.dot.rectTransform,0,0);
                m.dot.sprite = Dot;
                m.dot.color = Palette.Amber;
                m.text = Make.Text(r,"",0,0,Size,Face.Button,Palette.Ivory,Widest);
                m.text.fontSharedMaterial = Outline();
                m.group.alpha = 0;
                marks.Add(m);
            }
        }

        /// The best known place near the rider, for when the road has no name.
        public string Nearest(float within)
        {
            Place best = null;
            float least = float.PositiveInfinity;
            foreach (var p in places)
            {
                if (p.kind=="base") continue;
                float d = Vector3.Distance(p.at,map.focus);
                if (d<within && d+p.behind<least) { least = d+p.behind; best = p; }
            }
            return best==null ? "" : best.name;
        }

        static Sprite dot;
        static Sprite Dot
        {
            get
            {
                if (dot) return dot;
                const int n = 48;
                var t = new Texture2D(n,n,TextureFormat.RGBA32,true) { name="Dot", wrapMode=TextureWrapMode.Clamp };
                for (int y=0; y<n; y++) for (int x=0; x<n; x++)
                    t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(n*.5f-1-new Vector2(x-n*.5f+.5f,y-n*.5f+.5f).magnitude)));
                t.Apply(true,true);
                return dot = Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);
            }
        }
        static Material outline;
        static Material Outline()
        {
            if (outline) return outline;
            outline = new Material(Kit.Main.Font(Face.Button).material);
            outline.SetColor(ShaderUtilities.ID_OutlineColor,new Color32(22,21,20,255));
            outline.SetFloat(ShaderUtilities.ID_OutlineWidth,.3f);
            outline.SetFloat(ShaderUtilities.ID_FaceDilate,.24f);
            outline.EnableKeyword(ShaderUtilities.Keyword_Outline);
            return outline;
        }

        /// The room a mark needs: the dot and the name to its right (1), left (-1) or below it (0).
        static Rect Box(Vector2 p,float width,int side) => side==0 ? new Rect(p.x-width*.5f-2,p.y-32,width+4,43) : side>0 ? new Rect(p.x-9,p.y-11,width+22,22) : new Rect(p.x-13-width,p.y-11,width+22,22);
        /// Where a place is shown: where it stands, or on the edge in its direction.
        Vector2 Spot(Vector3 world,out bool far)
        {
            Vector2 p = map.Point(world), way = p-map.offset;
            const float X = Half-17, Y = Half-20;
            float k = 1;
            if (Mathf.Abs(p.x)>X) k = Mathf.Min(k,(Mathf.Sign(p.x)*X-map.offset.x)/way.x);
            if (Mathf.Abs(p.y)>Y) k = Mathf.Min(k,(Mathf.Sign(p.y)*Y-map.offset.y)/way.y);
            far = k<1;
            return map.offset+way*k;
        }
        static bool Inside(Rect r) => r.xMin>=-Half+5 && r.xMax<=Half-5 && r.yMin>=-Half+6 && r.yMax<=Half-6;
        bool Free(Rect r)
        {
            foreach (var k in keepClear) if (k.Overlaps(r)) return false;
            foreach (var k in taken) if (k.Overlaps(r)) return false;
            return true;
        }

        /// Whether a name would lie on the symbol of another place.
        bool Hides(Rect r,Place own)
        {
            foreach (var s in spots) if (s.Key!=own && s.Value.Overlaps(r)) return true;
            return false;
        }

        void Choose()
        {
            var me = map.focus;
            near.Clear();
            foreach (var p in places) if ((p.at-me).sqrMagnitude<1300*1300) near.Add(p);
            // those already shown keep their turn, so names do not swap back and forth
            float Order(Place p) => Vector3.Distance(p.at,me)+p.behind-(marks.Exists(m => m.wanted && m.place==p) ? 45 : 0);
            near.Sort((a,b) => Order(a).CompareTo(Order(b)));
            taken.Clear();
            // a symbol for every place on the map; where two would cover each other the better known one stays
            shown.Clear();
            spots.Clear();
            foreach (var p in near)
            {
                if (shown.Count==Symbols) break;
                var at = Spot(p.at,out bool far);
                var box = new Rect(at.x-9,at.y-9,18,18);
                if (far || !Inside(box) || !Free(box)) continue;
                bool covered = false;
                foreach (var other in spots.Values) covered |= other.Overlaps(box);
                if (covered) continue;
                shown.Add(p);
                spots[p] = box;
            }
            foreach (var b in badges) b.wanted = b.place!=null && shown.Contains(b.place);
            foreach (var p in shown)
            {
                if (badges.Exists(b => b.wanted && b.place==p)) continue;
                var b = badges.Find(q => !q.wanted && q.group.alpha<=0);
                if (b==null) continue;
                b.place = p;
                b.wanted = true;
                b.picture.sprite = Badges.Of(p.kind);
            }
            var chosen = new List<(Place place,int side)>();
            int pins = 0;
            foreach (var p in near)
            {
                if (chosen.Count==Most) break;
                var at = Spot(p.at,out bool far);
                if (far ? pins==Pins || chosen.Count>=Enough : !spots.ContainsKey(p)) continue;
                float w = Width(p);
                var old = marks.Find(m => m.wanted && m.place==p);
                int first = old!=null ? old.side : at.x<0 ? 1 : -1;
                foreach (int side in new[] { first,first==0 ? 1 : -first,first==0 ? -1 : 0 })
                {
                    var box = Box(at,w,side);
                    if (!Inside(box) || !Free(box) || Hides(box,p)) continue;
                    taken.Add(box);
                    chosen.Add((p,side));
                    if (far) pins++;
                    break;
                }
            }
            foreach (var m in marks) m.wanted = chosen.RemoveAll(c => m.place==c.place && m.side==c.side)>0 && m.place!=null;
            foreach (var c in chosen)
            {
                var m = marks.Find(k => !k.wanted && k.group.alpha<=0);
                if (m==null) continue; // one is still fading; next time
                m.place = c.place;
                m.side = c.side;
                m.wanted = true;
                m.text.text = c.place.name;
                m.width = Width(c.place);
                m.text.rectTransform.sizeDelta = new Vector2(m.width+2,m.text.rectTransform.sizeDelta.y);
                m.text.rectTransform.anchorMin = m.text.rectTransform.anchorMax = new Vector2(.5f,.5f);
                m.text.rectTransform.pivot = new Vector2(c.side>0 ? 0 : c.side<0 ? 1 : .5f,.5f);
                m.text.alignment = c.side>0 ? TextAlignmentOptions.BaselineLeft : c.side<0 ? TextAlignmentOptions.BaselineRight : TextAlignmentOptions.Baseline;
                m.text.rectTransform.anchoredPosition = new Vector2(c.side*12,-Size*.33f-(c.side==0 ? 21 : 0));
            }
        }
        readonly Dictionary<Place,float> widths = new();
        float Width(Place p)
        {
            if (!widths.TryGetValue(p,out float w)) widths[p] = w = Mathf.Min(Widest,marks[0].text.GetPreferredValues(p.name).x);
            return w;
        }

        /// After the map has moved.
        public void Step()
        {
            if (Time.unscaledTime>=next) { next = Time.unscaledTime+.25f; Choose(); }
            foreach (var b in badges)
            {
                if (b.place==null) continue;
                var p = map.Point(b.place.at);
                bool on = b.wanted && Inside(new Rect(p.x-9,p.y-9,18,18));
                b.group.alpha = Mathf.MoveTowards(b.group.alpha,on ? 1 : 0,Time.unscaledDeltaTime*(on ? 4 : 7));
                b.at.anchoredPosition = p;
            }
            foreach (var m in marks)
            {
                if (m.place==null) continue;
                var p = Spot(m.place.at,out bool far);
                bool fits = m.wanted && Inside(Box(p,m.width,m.side));
                m.group.alpha = Mathf.MoveTowards(m.group.alpha,fits ? 1 : 0,Time.unscaledDeltaTime*(fits ? 4 : 7));
                m.at.anchoredPosition = p;
                m.dot.enabled = m.edge.enabled = far;
                if (far!=m.far)
                {
                    m.far = far;
                    m.dot.sprite = m.edge.sprite = far ? Kit.Main.Sprite("Navigation/north") : Dot;
                    m.dot.rectTransform.sizeDelta = Vector2.one*(far ? 15 : 13);
                    m.edge.rectTransform.sizeDelta = Vector2.one*(far ? 22 : 20);
                }
                m.dot.rectTransform.localRotation = m.edge.rectTransform.localRotation = far ? Quaternion.FromToRotation(Vector3.up,p-map.offset) : Quaternion.identity;
            }
        }
    }
}
