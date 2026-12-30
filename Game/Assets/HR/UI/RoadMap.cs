using System.Collections.Generic;
using System.Threading.Tasks;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Corners of one mesh of the map. Filled on any thread.
    public sealed class MapSheet
    {
        public readonly List<Vector3> v = new(); public readonly List<Color32> c = new();
        public readonly List<Vector2> at = new(), size = new(); public readonly List<int> t = new();
        public bool Full => v.Count>60000;
        public void Clear() { v.Clear(); c.Clear(); at.Clear(); size.Clear(); t.Clear(); }

        /// A piece of road with round ends, drawn by HR/MapLine.
        public void Line(Vector2 a,Vector2 b,float width,Color32 tint)
        {
            float length = Vector2.Distance(a,b), half = width*.5f, reach = half+1.5f;
            Vector2 along = length>1e-3f ? (b-a)/length : Vector2.right, side = new(-along.y,along.x);
            int n = v.Count;
            void Corner(float x,float y) { v.Add(a+along*x+side*y); at.Add(new Vector2(x,y)); size.Add(new Vector2(length,half)); c.Add(tint); }
            Corner(-reach,-reach); Corner(-reach,reach); Corner(length+reach,reach); Corner(length+reach,-reach);
            t.Add(n); t.Add(n+1); t.Add(n+2); t.Add(n); t.Add(n+2); t.Add(n+3);
        }
        public void Corner(Vector2 p,Color32 tint) { v.Add(p); at.Add(Vector2.zero); size.Add(new Vector2(0,1e5f)); c.Add(tint); }
    }

    /// Live map from the same road graph the traffic and the routes use. North is up on the big map; the small one can turn with the rider.
    public sealed class RoadMap : MonoBehaviour
    {
        public RectTransform content;
        public bool small;
        public float radius; // rounded corners of the small map
        [System.NonSerialized] public Vector3 focus;
        [System.NonSerialized] public float zoom = .32f, turn;
        /// Where the focus is shown, from the middle.
        [System.NonSerialized] public Vector2 offset;
        /// Roads with names in the part that is drawn.
        public readonly List<RoadEdge> named = new();
        Vector3 baked;
        float bakedZoom, bakedReach;
        readonly List<MapSheet> sheets = new(), spare = new();
        readonly List<MapLayer> layers = new();
        readonly MapSheet way = new();
        MapLayer route;
        Material paint;
        Task<List<MapSheet>> work;
        Vector3 workAt;
        static readonly int Frame = Shader.PropertyToID("_Frame"), Radius = Shader.PropertyToID("_Radius");

        static readonly Color32 Ground = new(27,26,24,255), Lane = new(75,71,64,255), LaneSmall = new(107,101,91,255),
            Middle = new(133,126,113,255), Main = new(167,159,144,255), Rail = new(122,115,104,255);
        static Color32 Of(string kind) => kind switch { "water" => new Color32(43,58,64,255), "wood" => new Color32(30,42,36,255), "restricted" => new Color32(35,34,32,255), _ => new Color32(29,58,48,255) };
        static readonly Dictionary<Area,int[]> cut = new();

        void Awake()
        {
            paint = new Material(Kit.Main.mapLine);
            route = Layer("Route");
        }
        MapLayer Layer(string name)
        {
            var r = Make.Fill(content,name);
            r.anchorMin = r.anchorMax = new Vector2(.5f,.5f);
            var l = r.gameObject.AddComponent<MapLayer>();
            l.material = paint;
            l.raycastTarget = false;
            return l;
        }

        /// In the map's own rectangle, from its middle.
        public Vector2 Point(Vector3 world)
        {
            Vector2 p = new((world.x-focus.x)*zoom,(world.z-focus.z)*zoom);
            return (Vector2)(Quaternion.Euler(0,0,turn)*p)+offset;
        }
        public Vector3 World(Vector2 point)
        {
            Vector2 p = Quaternion.Euler(0,0,-turn)*(point-offset);
            return new Vector3(focus.x+p.x/zoom,0,focus.z+p.y/zoom);
        }

        /// Puts the drawing in place and draws a new part of the city when the old one no longer covers the view.
        public void Refresh(bool now = false)
        {
            var rect = ((RectTransform)transform).rect;
            float need = new Vector2(rect.width,rect.height).magnitude*.5f/zoom+offset.magnitude/zoom;
            if (work!=null && work.IsCompleted)
            {
                if (work.IsFaulted) Debug.LogException(work.Exception);
                else Take(work.Result,workAt);
                work = null;
            }
            bool outside = bakedZoom<=0 || Vector3.Distance(focus,baked)+need>bakedReach || !small && !Mathf.Approximately(zoom,bakedZoom);
            if (small && !now)
            {
                if (work==null && (outside || Vector3.Distance(focus,baked)+need+120>bakedReach))
                {
                    // ahead of time and beside the game, so riding is never held up
                    Vector3 at = workAt = focus;
                    float z = SmallZoom;
                    var used = new List<MapSheet>(spare);
                    spare.Clear();
                    work = Task.Run(() => Bake(used,at,bakeReach,z,true,null));
                }
            }
            else if (outside || now)
            {
                float reach = small ? bakeReach : need*1.5f;
                bakedZoom = zoom;
                bakedReach = reach;
                var used = new List<MapSheet>(spare);
                spare.Clear();
                Take(Bake(used,focus,reach,small ? SmallZoom : zoom,small,named),focus);
            }
            float k = bakedZoom>0 ? zoom/bakedZoom : 1;
            content.localScale = new Vector3(k,k,1);
            content.localRotation = Quaternion.Euler(0,0,turn);
            content.anchoredPosition = Point(baked);
            Clip();
        }
        const float bakeReach = 760;
        /// The small map is drawn once at this size, in dots per metre, and scaled for speed.
        public const float SmallZoom = .66f;

        void Take(List<MapSheet> drawn,Vector3 at)
        {
            foreach (var s in sheets) spare.Add(s);
            sheets.Clear();
            sheets.AddRange(drawn);
            if (small) { bakedZoom = SmallZoom; bakedReach = bakeReach; }
            baked = at;
            while (layers.Count<sheets.Count) layers.Add(Layer("Roads"));
            for (int i=0; i<layers.Count; i++)
            {
                layers[i].gameObject.SetActive(i<sheets.Count);
                if (i<sheets.Count) layers[i].Put(sheets[i]);
            }
            route.transform.SetAsLastSibling();
            Route(shownRoute);
        }

        IReadOnlyList<Vector3> shownRoute;
        public void Route(IReadOnlyList<Vector3> points)
        {
            shownRoute = points;
            way.Clear();
            if (points!=null && points.Count>1 && bakedZoom>0)
            {
                Vector2 P(Vector3 p) => new((p.x-baked.x)*bakedZoom,(p.z-baked.z)*bakedZoom);
                float outer = small ? 18 : 16, inner = small ? 11 : 9;
                foreach (bool dark in new[] { true,false })
                {
                    Vector2 last = P(points[0]);
                    for (int i=1; i<points.Count; i++)
                    {
                        var p = P(points[i]);
                        if ((p-last).sqrMagnitude<9 && i<points.Count-1) continue;
                        if (small && Mathf.Min(last.magnitude,p.magnitude)>bakeReach*bakedZoom) { last = p; continue; }
                        way.Line(last,p,dark ? outer : inner,dark ? new Color32(22,21,20,255) : Palette.Amber);
                        last = p;
                    }
                }
            }
            route.Put(way);
        }

        Vector4 frame;
        readonly Vector3[] corners = new Vector3[4];
        void Clip()
        {
            var canvas = route.canvas;
            if (!canvas) return;
            ((RectTransform)transform).GetWorldCorners(corners);
            var root = canvas.rootCanvas.transform;
            Vector2 a = root.InverseTransformPoint(corners[0]), b = root.InverseTransformPoint(corners[2]);
            var now = new Vector4((a.x+b.x)*.5f,(a.y+b.y)*.5f,(b.x-a.x)*.5f,(b.y-a.y)*.5f);
            if (now==frame) return;
            frame = now;
            paint.SetVector(Frame,now);
            paint.SetFloat(Radius,radius);
        }
        void OnDestroy() { if (paint) Destroy(paint); }

        static List<MapSheet> Bake(List<MapSheet> pool,Vector3 middle,float reach,float zoom,bool small,List<RoadEdge> named)
        {
            var map = Streets.Map;
            var world = map.world;
            var done = new List<MapSheet>();
            MapSheet sheet = null;
            void Next() { sheet = pool.Count>0 ? pool[^1] : new MapSheet(); if (pool.Count>0) pool.RemoveAt(pool.Count-1); sheet.Clear(); done.Add(sheet); }
            void Room() { if (sheet==null || sheet.Full) Next(); }
            Vector2 P(Vector3 p) => new((p.x-middle.x)*zoom,(p.z-middle.z)*zoom);
            bool Out(Vector2 a,Vector2 b) { float r = reach*zoom; return Mathf.Min(a.x,b.x)>r || Mathf.Max(a.x,b.x)<-r || Mathf.Min(a.y,b.y)>r || Mathf.Max(a.y,b.y)<-r; }

            Next();
            foreach (var area in world.areas)
            {
                int n = sheet.v.Count, count = area.pts.Length/2;
                bool near = false;
                for (int i=0; i<count && !near; i++) near = Mathf.Abs(area.pts[i*2]-middle.x)<reach*1.6f && Mathf.Abs(area.pts[i*2+1]-middle.z)<reach*1.6f;
                if (!near || count<3) continue;
                int[] faces;
                lock (cut) if (!cut.TryGetValue(area,out faces)) cut[area] = faces = Ears(area.pts);
                for (int i=0; i<count; i++) sheet.Corner(P(new Vector3(area.pts[i*2],0,area.pts[i*2+1])),Of(area.kind));
                foreach (int f in faces) sheet.t.Add(n+f);
            }
            foreach (var rail in world.rails)
                for (int i=2; i<rail.pts.Length; i+=2)
                {
                    Vector2 a = P(new Vector3(rail.pts[i-2],0,rail.pts[i-1])), b = P(new Vector3(rail.pts[i],0,rail.pts[i+1]));
                    if (Out(a,b)) continue;
                    float length = Vector2.Distance(a,b);
                    for (float s=0; s<length; s+=10) sheet.Line(Vector2.Lerp(a,b,s/length),Vector2.Lerp(a,b,Mathf.Min(1,(s+3)/length)),2.6f,Rail);
                    Room();
                }

            var near2 = new HashSet<RoadEdge>();
            map.Nearby(middle,reach,near2);
            var order = new List<RoadEdge>(near2);
            order.Sort((a,b) => a.speed.CompareTo(b.speed));
            named?.Clear();
            foreach (var e in order)
            {
                bool big = e.speed>=50, major = e.Major, link = e.cls.EndsWith("_link");
                if (!major && !link && zoom<.17f) continue;
                if (!string.IsNullOrEmpty(e.name)) named?.Add(e);
                float width = small ? big ? 9 : major || link ? 6.5f : 3.6f : big ? 5.2f : major ? 3.8f : link ? 2.8f : 1.1f;
                width = Mathf.Max(width,e.width*zoom*(small ? .9f : .8f));
                Color32 tint = big ? Main : major || link ? Middle : small ? LaneSmall : Lane;
                Vector2 last = P(e.line[0]);
                for (int k=1; k<e.line.Length; k++)
                {
                    var p = P(e.line[k]);
                    if (!Out(last,p)) { Room(); sheet.Line(last,p,width,tint); }
                    last = p;
                }
            }
            return done;
        }

        /// Ear clipping. The areas are small and simple, and each one is cut only once.
        public static int[] Ears(float[] pts)
        {
            int count = pts.Length/2;
            if (count>2 && Mathf.Approximately(pts[0],pts[count*2-2]) && Mathf.Approximately(pts[1],pts[count*2-1])) count--;
            var left = new List<int>();
            var faces = new List<int>();
            float area = 0;
            for (int i=0,j=count-1; i<count; j=i++) area += pts[j*2]*pts[i*2+1]-pts[i*2]*pts[j*2+1];
            for (int i=0; i<count; i++) left.Add(area>0 ? i : count-1-i);
            float Cross(int a,int b,int c) => (pts[b*2]-pts[a*2])*(pts[c*2+1]-pts[a*2+1])-(pts[b*2+1]-pts[a*2+1])*(pts[c*2]-pts[a*2]);
            int guard = 0;
            while (left.Count>2 && guard<left.Count)
            {
                int n = left.Count, i = guard, a = left[(i+n-1)%n], b = left[i], c = left[(i+1)%n];
                bool ear = Cross(a,b,c)>0;
                for (int k=0; k<n && ear; k++)
                {
                    int p = left[k];
                    if (p!=a && p!=b && p!=c && Cross(a,b,p)>=0 && Cross(b,c,p)>=0 && Cross(c,a,p)>=0) ear = false;
                }
                if (!ear) { guard++; continue; }
                faces.Add(a); faces.Add(b); faces.Add(c);
                left.RemoveAt(i);
                guard = 0;
            }
            return faces.ToArray();
        }
    }
}
