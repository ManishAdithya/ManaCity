using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Known buildings near the rider on the small map: a dot where they stand and the name beside it, always upright.
    /// The places rebuilt from photographs come first, then the larger public ones that OpenStreetMap names.
    /// Where few stand close by, the nearest beyond the map are pinned to its edge with an arrow pointing to them.
    public sealed class MapMarks : MonoBehaviour
    {
        public RoadMap map;
        public Rect[] keepClear; // the rider, north and the map credit
        sealed class Place { public string name; public Vector3 at; public float behind; }
        sealed class Mark { public RectTransform at; public Image dot; public TextMeshProUGUI text; public CanvasGroup group; public Place place; public float width; public int side; public bool wanted, far; public Image edge; }
        readonly List<Place> places = new(), near = new();
        readonly List<Mark> marks = new();
        readonly List<Rect> taken = new();
        const int Most = 4, Enough = 3, Pins = 2;
        const float Size = 18, Half = 144, Widest = 215;
        float next;

        void Awake()
        {
            foreach (var l in Landmark.All) places.Add(new Place { name=l.name, at=new Vector3(l.x,0,l.z) });
            places.Add(new Place { name="Loyola College", at=new Vector3(844,0,436) });
            foreach (var p in Streets.Map.landmarks)
            {
                float behind = p.kind!="amenity" && p.kind!="shop" ? -1 : p.sub switch
                {
                    "hospital" or "cinema" or "college" => 60, "police" or "marketplace" or "mall" => 90,
                    "supermarket" when Chain(p.name) => 130, "place_of_worship" or "conference_centre" or "school" => 170, _ => -1
                };
                if (behind<0 || p.name.Length<4 || p.name.Length>30) continue;
                var at = new Vector3(p.x,0,p.z);
                if (places.Exists(q => (q.at-at).sqrMagnitude<30*30 || q.name==p.name && (q.at-at).sqrMagnitude<300*300)) continue;
                places.Add(new Place { name=Tidy(p.name), at=at, behind=behind });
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

        /// The big shops everybody knows; a corner shop is no landmark.
        static bool Chain(string s) => System.Text.RegularExpressions.Regex.IsMatch(s,"reliance|d.?mart$|ratnadeep|heritage|vijetha|vishal|spencer|metro|more",System.Text.RegularExpressions.RegexOptions.IgnoreCase) && s.Length<28;

        /// Names typed all in small or all in capital letters are written like the others.
        static string Tidy(string s)
        {
            s = s.Replace("Hospiatal","Hospital").Replace("Police Station","PS");
            bool shout = s.Length>12 && s==s.ToUpperInvariant();
            if (!shout && !char.IsLower(s[0])) return s;
            var words = s.Split(' ');
            for (int i=0; i<words.Length; i++)
                if (words[i].Length>2 || !shout) words[i] = words[i].Length==0 ? "" : char.ToUpperInvariant(words[i][0])+words[i].Substring(1).ToLowerInvariant();
            return string.Join(" ",words);
        }

        /// The best known place near the rider, for when the road has no name.
        public string Nearest(float within)
        {
            Place best = null;
            float least = float.PositiveInfinity;
            foreach (var p in places)
            {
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

        void Choose()
        {
            var me = map.focus;
            near.Clear();
            foreach (var p in places) if ((p.at-me).sqrMagnitude<1300*1300) near.Add(p);
            // those already shown keep their turn, so names do not swap back and forth
            float Order(Place p) => Vector3.Distance(p.at,me)+p.behind-(marks.Exists(m => m.wanted && m.place==p) ? 45 : 0);
            near.Sort((a,b) => Order(a).CompareTo(Order(b)));
            taken.Clear();
            var chosen = new List<(Place place,int side)>();
            int pins = 0;
            foreach (var p in near)
            {
                if (chosen.Count==Most) break;
                var at = Spot(p.at,out bool far);
                if (far && (pins==Pins || chosen.Count>=Enough)) continue;
                float w = Width(p);
                var old = marks.Find(m => m.wanted && m.place==p);
                int first = old!=null ? old.side : at.x<0 ? 1 : -1;
                foreach (int side in new[] { first,first==0 ? 1 : -first,first==0 ? -1 : 0 })
                {
                    var box = Box(at,w,side);
                    if (!Inside(box) || !Free(box)) continue;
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
            foreach (var m in marks)
            {
                if (m.place==null) continue;
                var p = Spot(m.place.at,out bool far);
                bool fits = m.wanted && Inside(Box(p,m.width,m.side));
                m.group.alpha = Mathf.MoveTowards(m.group.alpha,fits ? 1 : 0,Time.unscaledDeltaTime*(fits ? 4 : 7));
                m.at.anchoredPosition = p;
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
