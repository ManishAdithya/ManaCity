using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public struct Lane
    {
        public RoadEdge edge;
        public bool forward, closed;
        public int lane;
        public float s;
        public int Exit => forward ? edge.b : edge.a;
        public float Start => forward ? edge.trimA : edge.trimB;
        public float Stop => edge.length - (forward ? edge.trimB : edge.trimA);
        // Humps are stored from node A. Start easing off before the front wheel
        // reaches the ridge and keep the low speed until the rear wheel is clear.
        public float BreakerSpeed(float travelled,float half)
        {
            if (edge.hump<0) return float.PositiveInfinity;
            float distance = (forward ? edge.hump : edge.length-edge.hump)-travelled;
            if (distance< -half-Relief.HumpHalf) return float.PositiveInfinity;
            return Mathf.Sqrt(3.8f*3.8f+4*Mathf.Max(0,distance-half-2.8f));
        }
        public void Pose(out Vector3 p, out Vector3 d) => RoadMath.LanePose(edge, forward, lane, s, out p, out d);
    }

    public sealed class Streets : MonoBehaviour, IGameSystem
    {
        public int Order => -1000;
        public static Streets Map;
        public WorldData world;
        public readonly string[] names = { "Suchitra Junction", "Kompally", "Pet Basheerabad", "Alwal",
            "Bolarum", "Bowenpally", "Jeedimetla Village", "Quthbullapur" };
        public readonly Lane[] starts = new Lane[8];
        public int selected;
        public Areas areas;
        public readonly List<MapPoint> places = new(), landmarks = new();

        public string Neighbourhood(Vector3 p)
        {
            float best = 1200*1200;
            string result = "";
            foreach (var point in places)
            {
                float d = (new Vector3(point.x,0,point.z)-p).sqrMagnitude;
                if (d>=best) continue;
                best = d;
                result = point.name;
            }
            return result;
        }

        // Only bridge a short gap between matching, unbranched continuations.
        public static string Street(WorldData w,RoadEdge e)
        {
            if (!string.IsNullOrWhiteSpace(e.name)) return Areas.Road(e.name);
            if (e.length>180) return "";
            string End(int node)
            {
                var links = w.nodes[node].edges;
                if (links.Count!=2) return "";
                var other = w.edges[links[0]==e.index ? links[1] : links[0]];
                if (other.cls!=e.cls || other.layer!=e.layer || other.oneway!=e.oneway ||
                    Vector3.Dot(RoadMath.DirectionFrom(e,e.a==node),RoadMath.DirectionFrom(other,other.a==node))>-.94f) return "";
                return Areas.Road(other.name);
            }
            string name = End(e.a);
            return name==End(e.b) ? name : "";
        }
        readonly List<Area> closed = new();
        readonly Dictionary<Vector2Int,List<RoadEdge>> cells = new();
        const float Cell = 100;
        static int Tile(float v) => Mathf.FloorToInt(v / Cell);

        public void Begin(WorldData w)
        {
            Map = this;
            Settings.Load();
            world = w;
            areas = Areas.Read(w);
            foreach (var area in w.areas)
                if (area.kind=="restricted" || area.kind=="water") closed.Add(area);
            foreach (var point in w.points)
            {
                if (string.IsNullOrWhiteSpace(point.name)) continue;
                if (point.kind=="place") places.Add(point);
                else landmarks.Add(point);
            }
            foreach (var (name,x,z,old) in Landmark.All)
            {
                landmarks.RemoveAll(p => (p.name==old || p.name==name) && (new Vector2(p.x-x,p.z-z)).sqrMagnitude<150*150);
                landmarks.Insert(0,new MapPoint { kind="landmark", sub="", name=name, x=x, z=z });
            }
            places.Sort((a,b)=>string.CompareOrdinal(a.name,b.name));
            foreach (var e in w.edges)
            {
                if (e.length < .01f) continue;
                var bounds = new Bounds(e.line[0], Vector3.zero);
                foreach (var p in e.line) bounds.Encapsulate(p);
                for (int x = Tile(bounds.min.x); x <= Tile(bounds.max.x); x++)
                for (int z = Tile(bounds.min.z); z <= Tile(bounds.max.z); z++)
                {
                    var key = new Vector2Int(x,z);
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = new();
                    list.Add(e);
                }
            }
            Vector2[] fallback = { new(0,0), new(1550,4700), new(426.2f,1499.5f), new(3425,302),
                new(4131,3355), new(-390,-3800), new(218.4f,1123.3f), new(-1877.4f,576.7f) };
            for (int i = 0; i < starts.Length; i++)
            {
                var p = new Vector3(fallback[i].x,0,fallback[i].y);
                foreach (var point in w.points)
                    if (string.Equals(point.name,names[i],StringComparison.OrdinalIgnoreCase))
                    {
                        p = new Vector3(point.x,0,point.z);
                        if (point.kind == "place") break;
                    }
                starts[i] = Nearest(p,true,i == 0);
                if (string.Equals(Arg("-start"),names[i],StringComparison.OrdinalIgnoreCase)) selected = i;
            }
            // tests can also begin anywhere: -start 1390,4070
            var free = (Arg("-start") ?? "").Split(',');
            if (free.Length==2 && float.TryParse(free[0],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float sx)
                && float.TryParse(free[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float sz))
                starts[selected] = Nearest(new Vector3(sx,0,sz),true,false);
            Select(selected);
        }

        /// Seconds on the clock of scripted keys, clicks and pictures: since launch, or since the city was there when a run takes pictures at set times (-at).
        public static float Clock => Time.unscaledTime-Zero;
        public static float Zero;

        /// A key press from the keyboard, or one scripted for tests: -press M@5,F9@20 (key @ seconds since launch).
        public static bool Down(KeyCode key)
        {
            if (Input.GetKeyDown(key)) return true;
            presses ??= (Arg("-press") ?? "").Split(',',StringSplitOptions.RemoveEmptyEntries);
            foreach (var press in presses)
            {
                int at = press.IndexOf('@');
                if (at<1 || !Enum.TryParse(press.Substring(0,at),out KeyCode wanted) || wanted!=key) continue;
                float when = Number(press.Substring(at+1).Split('+')[0]);
                if (when<=Clock && when>Clock-Time.unscaledDeltaTime) { Debug.Log($"HR PRESS {key}"); return true; }
            }
            return false;
        }
        /// A key held down, or a scripted one: -press H@5+2 holds H for two seconds.
        public static bool Held(KeyCode key)
        {
            if (Input.GetKey(key)) return true;
            presses ??= (Arg("-press") ?? "").Split(',',StringSplitOptions.RemoveEmptyEntries);
            foreach (var press in presses)
            {
                int at = press.IndexOf('@'), plus = press.IndexOf('+');
                if (at<1 || plus<at || !Enum.TryParse(press.Substring(0,at),out KeyCode wanted) || wanted!=key) continue;
                float from = Number(press.Substring(at+1,plus-at-1)), time = Clock;
                if (time>=from && time<from+Number(press.Substring(plus+1))) return true;
            }
            return false;
        }
        static float Number(string s) => float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
        static string[] presses;

        public static string Arg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args,key);
            return i < 0 ? null : i+1 < args.Length && (!args[i+1].StartsWith("-") || args[i+1].Length>1 && char.IsDigit(args[i+1][1])) ? args[i+1] : "";
        }

        public void Select(int index)
        {
            selected = index;
            starts[index].Pose(out Hub.StartPosition, out var dir);
            Hub.StartRotation = Quaternion.LookRotation(dir);
        }

        public void Nearby(Vector3 p, float radius, HashSet<RoadEdge> result)
        {
            result.Clear();
            for (int x = Tile(p.x-radius); x <= Tile(p.x+radius); x++)
            for (int z = Tile(p.z-radius); z <= Tile(p.z+radius); z++)
                if (cells.TryGetValue(new(x,z),out var list))
                    foreach (var e in list) result.Add(e);
        }

        readonly HashSet<RoadEdge> pool = new();
        /// The lane somebody at p is riding on. Judged from the edge of each carriageway, not its middle, and where two roads
        /// run into each other the one that agrees with the heading wins, so a side road joining a highway is not mistaken for it.
        public Lane Under(Vector3 p, Vector3 heading)
        {
            Lane best = default;
            float cost = float.PositiveInfinity;
            Nearby(p,60,pool);
            foreach (var e in pool)
                for (int k = 1; k < e.line.Length; k++)
                {
                    Vector3 a = e.line[k-1], dir = (e.line[k]-a).normalized;
                    a.y = e.level;
                    float t = Mathf.Clamp(Vector3.Dot(p-a,dir),0,e.dist[k]-e.dist[k-1]);
                    float middle = (p-a-dir*t).magnitude, outside = Mathf.Max(0,middle-e.width*.5f);
                    bool f = e.oneway || Vector3.Dot(p-a,RoadMath.Right(dir)) <= 0;
                    float score = outside*outside + middle*.01f + (Vector3.Dot(f ? dir : -dir,heading) < 0 ? 1 : 0);
                    if (score >= cost) continue;
                    cost = score;
                    float s = e.dist[k-1]+t;
                    best = new Lane { edge=e, forward=f, s=f?s:e.length-s, lane=e.lanes/2 };
                }
            return best.edge != null ? best : Nearest(p);
        }

        // Keep the snapped lane for labelling the pin, even when the original
        // click was in a lake or a closed compound and cannot be routed.
        bool Closed(Vector3 p)
        {
            foreach (var polygon in closed)
            {
                var v = polygon.pts;
                bool inside = false;
                for (int i=0,j=v.Length-2; i<v.Length; j=i,i+=2)
                    if ((v[i+1]>p.z)!=(v[j+1]>p.z) && p.x<v[i]+(v[j]-v[i])*(p.z-v[i+1])/(v[j+1]-v[i+1])) inside = !inside;
                if (inside) return true;
            }
            return false;
        }

        public Lane Facing(Vector3 p,Vector3 heading)
        {
            Lane l = Under(p,heading);
            l.Pose(out _,out var d);
            if (!l.edge.oneway && Vector3.Dot(d,heading)<-.45f)
            {
                l.forward = !l.forward;
                l.s = l.edge.length-l.s;
            }
            return l;
        }

        public Lane Nearest(Vector3 p, bool start = false, bool highway = false)
        {
            Lane best = default;
            float cost = float.PositiveInfinity;
            for (float r = start ? 400 : 100; r <= 12800; r *= 2)
            {
                Nearby(p,r,pool);
                foreach (var e in pool)
                {
                    if (start && (e.length < 18 || (highway && (e.cls != "trunk" || e.line[^1].z < e.line[0].z)))) continue;
                    for (int k = 1; k < e.line.Length; k++)
                    {
                        Vector3 a = e.line[k-1], dir = (e.line[k]-a).normalized;
                        a.y = e.level;
                        float t = Mathf.Clamp(Vector3.Dot(p-a,dir),0,e.dist[k]-e.dist[k-1]);
                        float score = (p-a-dir*t).sqrMagnitude + (start && !e.Major ? 10000 : 0);
                        if (score >= cost) continue;
                        cost = score;
                        bool f = e.oneway || Vector3.Dot(p-a,RoadMath.Right(dir)) <= 0;
                        float s = e.dist[k-1]+t;
                        best = new Lane { edge=e, forward=f, s=f?s:e.length-s, lane=e.lanes/2 };
                        if (start) best.s = (best.Stop-best.Start < 6) ? (best.Start+best.Stop)/2 :
                            Mathf.Clamp(best.s,best.Start+3,best.Stop-3);
                    }
                }
                if (best.edge != null) break;
                if (highway) return Nearest(p,true);
            }
            if (!start && best.edge!=null && cost>best.edge.width*best.edge.width*.25f) best.closed = Closed(p);
            return best;
        }
    }
}
