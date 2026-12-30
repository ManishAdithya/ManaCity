using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HR.Core
{
    // Written by tools/extract.mjs. Metres, X east, Z north, origin at Suchitra Junction.
    [Serializable] public class RoadNode { public float x, z; public bool signal; [NonSerialized] public List<int> edges = new List<int>(); public Vector3 Pos => new Vector3(x, 0, z); }

    [Serializable] public class RoadEdge
    {
        public int a, b, lanes, layer; public string cls, name; public bool oneway, bridge; public float width, speed, length; public float[] pts;
        [NonSerialized] public int index; [NonSerialized] public Vector3[] line; [NonSerialized] public float[] dist;
        /// Metres of the edge swallowed by the junction at each end. Stop lines and kerbs start here.
        [NonSerialized] public float trimA, trimB;
        /// 0 on the ground, Relief.Storey on a flyover or road bridge. RoadMath gives positions at this height.
        [NonSerialized] public float level;
        /// Metres along the edge to the middle of a speed breaker, or -1. Set by Relief.
        [NonSerialized] public float hump = -1;
        public bool Major => speed >= 40;
    }

    [Serializable] public class Area { public string kind, name; public float[] pts; }
    [Serializable] public class MapPoint { public string kind, sub, name; public float x, z; }

    /// A named public place. cell is its board in names_0..3.jpg, -1 when it has none.
    [Serializable] public class Place { public string name, te, sort, faith, brand; public float x, z; public int cell; }
    /// A stretch of road without shops, such as college grounds.
    [Serializable] public class Spot { public string name; public float x, z, r; public bool Has(Vector3 p) => (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < r * r; }
    /// A mapped rule at a junction: coming along edge from, the way on along edge to is not allowed at this node.
    [Serializable] public class Ban { public int from, node, to; }
    /// Overhead water tank on columns. r is half its width in metres.
    [Serializable] public class Tower { public float x, z, r; }
    /// Written by tools/extras.mjs next to world.json.
    [Serializable] class Extras { public Ban[] bans = new Ban[0]; public Tower[] towers = new Tower[0]; public MapPoint[] gates = new MapPoint[0]; }
    /// A well-known place (known.txt) as Sites.cs placed it: the building that houses it or an own plot (pts), the gate on the road and, at a station, the platform. cell is its board in civic.jpg.
    [Serializable] public class Site
    {
        public string name, kind, host = ""; public float x, z; public int weight, cell, front, floors; public float[] pts = new float[0]; public float bx, bz; /* middle of the front, the way it looks and half its width */ public float fx, fz, fdx, fdz, fw;
        public bool gate, platform; public float gx, gz, gdx, gdz, gw, left, right, px, pz, pdx, pdz, pw;
    }
    [Serializable] public class SiteFile { public Site[] sites = new Site[0]; }
    [Serializable] public class Rail { public int layer; public bool bridge, wired; public float[] pts; }

    [Serializable] public class Building
    {
        public string id, kind, name; public int levels, front; public float height, frontDist, area, x, z; public bool estimated, main; public float[] pts;
    }

    [Serializable] class TileFile { public Building[] buildings; }

    [Serializable] public class WorldData
    {
        public string attribution; public double originLat, originLon; public float tileSize; public string[] tiles;
        public RoadNode[] nodes; public RoadEdge[] edges; public Area[] areas; public MapPoint[] points; public Place[] places = new Place[0]; public Rail[] rails = new Rail[0]; public Spot[] quiet = new Spot[0];
        [NonSerialized] public Ban[] bans = new Ban[0]; [NonSerialized] public Tower[] towers = new Tower[0]; [NonSerialized] public MapPoint[] gates = new MapPoint[0]; [NonSerialized] public Site[] sites = new Site[0];

        public static string Root => Path.Combine(Application.streamingAssetsPath, "World");

        public static WorldData Load() => Load(Root);
        /// Safe on any thread.
        public static WorldData Load(string root)
        {
            var w = JsonUtility.FromJson<WorldData>(File.ReadAllText(Path.Combine(root, "world.json")));
            for (int i = 0; i < w.edges.Length; i++)
            {
                var e = w.edges[i]; e.index = i;
                e.line = new Vector3[e.pts.Length / 2]; e.dist = new float[e.line.Length];
                for (int k = 0; k < e.line.Length; k++)
                {
                    e.line[k] = new Vector3(e.pts[k * 2], 0, e.pts[k * 2 + 1]);
                    if (k > 0) e.dist[k] = e.dist[k - 1] + Vector3.Distance(e.line[k - 1], e.line[k]);
                }
                e.length = e.dist[e.dist.Length - 1];
                w.nodes[e.a].edges.Add(i); if (e.b != e.a) w.nodes[e.b].edges.Add(i);
            }
            foreach (var n in w.nodes)
            {
                if (n.edges.Count < 2) continue;
                foreach (int i in n.edges)
                {
                    var e = w.edges[i]; bool atA = w.nodes[e.a] == n; var d = RoadMath.DirectionFrom(e, atA); float trim = 0;
                    foreach (int j in n.edges)
                    {
                        if (i == j) continue;
                        var o = w.edges[j]; float ang = Vector3.Angle(d, RoadMath.DirectionFrom(o, w.nodes[o.a] == n));
                        if (ang > 150) continue; // continuation of the same road
                        float s = Mathf.Max(0.35f, Mathf.Sin(ang * Mathf.Deg2Rad));
                        trim = Mathf.Max(trim, o.width * 0.5f / s + (ang < 90 ? e.width * 0.5f * Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)) / s : 0));
                    }
                    trim = Mathf.Min(trim, e.length * 0.45f, 18f);
                    if (atA) e.trimA = trim; else e.trimB = trim;
                }
            }
            string more = Path.Combine(root, "extras.json"); if (File.Exists(more)) { var x = JsonUtility.FromJson<Extras>(File.ReadAllText(more)); w.bans = x.bans; w.towers = x.towers; w.gates = x.gates; }
            string known = Path.Combine(root, "sites.json"); if (File.Exists(known)) w.sites = JsonUtility.FromJson<SiteFile>(File.ReadAllText(known)).sites;
            Relief.Read(root); Relief.Find(w); return w;
        }

        public static string TileKey(int tx, int tz) => tx + "_" + tz;

        /// Thread-safe apart from streamingAssetsPath, so pass tilePath from the main thread when loading in the background.
        public static string TilePath(string key) => Path.Combine(Root, "tiles", key + ".json");
        public static Building[] ParseTile(string json) => JsonUtility.FromJson<TileFile>(json).buildings;
    }

    public static class RoadMath
    {
        public static Vector3 DirectionFrom(RoadEdge e, bool fromA)
        {
            var l = e.line; return (fromA ? l[1] - l[0] : l[l.Length - 2] - l[l.Length - 1]).normalized;
        }

        /// Point and forward direction on the centreline, d metres from node a.
        public static void Sample(RoadEdge e, float d, out Vector3 pos, out Vector3 dir)
        {
            d = Mathf.Clamp(d, 0, e.length); int k = Array.BinarySearch(e.dist, d); if (k < 0) k = ~k;
            k = Mathf.Clamp(k, 1, e.line.Length - 1);
            float seg = e.dist[k] - e.dist[k - 1];
            pos = Vector3.Lerp(e.line[k - 1], e.line[k], seg > 0 ? (d - e.dist[k - 1]) / seg : 0);
            pos.y = e.level; dir = (e.line[k] - e.line[k - 1]).normalized;
        }

        public static Vector3 Right(Vector3 dir) => new Vector3(dir.z, 0, -dir.x);

        /// Signed offset to the RIGHT of travel for a lane; lane 0 is the leftmost (kerb side). India drives on the left.
        public static float LaneOffset(RoadEdge e, int lane)
        {
            float usable = (e.oneway ? e.width : e.width * 0.5f), w = usable / e.lanes, left = e.oneway ? -e.width * 0.5f : -e.width * 0.5f;
            return left + w * (lane + 0.5f);
        }

        /// Lane-centre pose. s runs along travel: from a to b when forward, from b to a otherwise.
        public static void LanePose(RoadEdge e, bool forward, int lane, float s, out Vector3 pos, out Vector3 dir)
        {
            Sample(e, forward ? s : e.length - s, out pos, out dir); if (!forward) dir = -dir;
            pos += Right(dir) * LaneOffset(e, lane);
        }
    }
}
