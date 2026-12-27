using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Read-only lookups shared by the tile workers.
    sealed class CityIndex
    {
        const float Cell = 32;
        public readonly WorldData w; public readonly Dictionary<string, List<int>> edgesByTile = new Dictionary<string, List<int>>(), nodesByTile = new Dictionary<string, List<int>>(), areasByTile = new Dictionary<string, List<int>>();
        readonly Dictionary<long, List<(int e, int k)>> segs = new Dictionary<long, List<(int, int)>>();
        readonly Dictionary<string, string> paths = new Dictionary<string, string>();
        readonly ConcurrentDictionary<string, Building[]> cache = new ConcurrentDictionary<string, Building[]>();
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        static int C(float v) => Mathf.FloorToInt(v / Cell);
        public string TileAt(float x, float z) => WorldData.TileKey(Mathf.FloorToInt(x / w.tileSize), Mathf.FloorToInt(z / w.tileSize));

        public CityIndex(WorldData world)
        {
            w = world; boards = new System.Lazy<Dictionary<string, int>>(FindBoards); foreach (var t in w.tiles) paths[t] = WorldData.TilePath(t);
            foreach (var e in w.edges)
            {
                RoadMath.Sample(e, e.length * .5f, out var mid, out _); Put(edgesByTile, TileAt(mid.x, mid.z), e.index);
                for (int k = 1; k < e.line.Length; k++)
                {
                    var a = e.line[k - 1]; var b = e.line[k]; int n = Mathf.CeilToInt(Vector3.Distance(a, b) / (Cell * .5f)); long last = long.MinValue;
                    for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, n == 0 ? 0 : (float)i / n); long key = Key(C(p.x), C(p.z)); if (key == last) continue; last = key; if (!segs.TryGetValue(key, out var l)) segs[key] = l = new List<(int, int)>(); l.Add((e.index, k)); }
                }
            }
            for (int i = 0; i < w.nodes.Length; i++) Put(nodesByTile, TileAt(w.nodes[i].x, w.nodes[i].z), i);
            foreach (var a in w.areas) { var q = new Vector2[a.pts.Length / 2]; Vector2 lo = Vector2.one * 1e9f, hi = -lo; for (int k = 0; k < q.Length; k++) { q[k] = new Vector2(a.pts[k * 2], a.pts[k * 2 + 1]); lo = Vector2.Min(lo, q[k]); hi = Vector2.Max(hi, q[k]); } closed.Add((q, Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y))); }
            for (int i = 0; i < w.areas.Length; i++) { var p = w.areas[i].pts; float x = 0, z = 0; for (int k = 0; k < p.Length; k += 2) { x += p[k]; z += p[k + 1]; } Put(areasByTile, TileAt(x * 2 / p.Length, z * 2 / p.Length), i); }
        }
        static void Put(Dictionary<string, List<int>> d, string k, int v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<int>(); l.Add(v); }

        /// Clear distance from p to the nearest carriageway edge (negative inside), ignoring one edge.
        public float RoadGap(Vector2 p, int ignore = -1)
        {
            float best = 99; int cx = C(p.x), cz = C(p.y);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (segs.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var (e, k) in l)
                    {
                        if (e == ignore) continue; var r = w.edges[e]; var a = r.line[k - 1]; var b = r.line[k];
                        best = Mathf.Min(best, Geo.SegDist(p, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) - r.width * .5f);
                    }
            return best;
        }

        public Building[] Buildings(string key)
        {
            if (cache.TryGetValue(key, out var b)) return b;
            b = paths.TryGetValue(key, out var p) ? WorldData.ParseTile(File.ReadAllText(p)) : new Building[0]; cache[key] = b; return b;
        }
        // ---------------------------------------------------------------- estimated frontage

        readonly List<(Vector2[] p, Rect r)> closed = new List<(Vector2[], Rect)>(); readonly ConcurrentDictionary<int, Building[]> rows = new ConcurrentDictionary<int, Building[]>();

        /// Shop plots assumed along main roads where OpenStreetMap has no building yet. Marked estimated, never placed on
        /// restricted land, water or parks, and derived from map data alone so neighbouring tiles agree on them.
        public Building[] Frontage(int id)
        {
            if (rows.TryGetValue(id, out var known)) return known; var e = w.edges[id]; var list = new List<Building>();
            if (e.Major && !e.bridge && e.layer == 0 && !e.cls.EndsWith("_link") && e.length > 30) foreach (int side in new[] { -1, 1 })
                {
                    if (side > 0 && e.oneway) continue; var rng = new Rng(Geo.Hash("f" + id + side)); float s = e.trimA + 5, end = e.length - e.trimB - 5, depth = rng.Range(2.2f, 3.4f); Vector2[] last = null;
                    for (int n = 0; n < 400; n++)
                    {
                        float wd = rng.Range(6.5f, 13), dp = rng.Range(9, 14), gap = rng.Next() < .14f ? rng.Range(3, 9) : rng.Range(0, .4f), roll = rng.Next(), set = depth + rng.Range(0, .5f); int lv = roll < .18f ? 1 : roll < .48f ? 2 : roll < .76f ? 3 : roll < .92f ? 4 : 5; if (s + wd > end) break;
                        RoadMath.Sample(e, s + wd * .5f, out var p, out var d); s += wd + gap; var r3 = RoadMath.Right(d) * side; var r = new Vector2(r3.x, r3.z); var f = new Vector2(r.y, -r.x); var o = new Vector2(p.x, p.z) + r * (e.width * .5f + 2.2f + set);
                        var q = new[] { o - f * wd * .5f, o + f * wd * .5f, o + f * wd * .5f + r * dp, o - f * wd * .5f + r * dp }; var c = o + r * dp * .5f; if (last != null && (Geo.Inside(q[0], last) || Geo.Inside(q[1], last) || Geo.Inside(q[2], last) || Geo.Inside(q[3], last)) || !Vacant(e, q, c)) continue; last = q;
                        list.Add(new Building { id = "f" + id + "_" + side + "_" + n, kind = "commercial", levels = lv, height = lv * 3.25f, estimated = true, front = 0, frontDist = set, area = wd * dp, x = c.x, z = c.y, pts = new[] { q[0].x, q[0].y, q[1].x, q[1].y, q[2].x, q[2].y, q[3].x, q[3].y } });
                    }
                }
            return rows[id] = list.ToArray();
        }

        bool Vacant(RoadEdge e, Vector2[] q, Vector2 c)
        {
            int cx = C(c.x), cz = C(c.y);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (segs.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var (o, k) in l)
                    {   // at corners the road that comes first in the map owns the plot
                        var g = w.edges[o]; if (o >= e.index || !g.Major || Continues(e, g)) continue; var a = g.line[k - 1]; var b = g.line[k]; if (Geo.SegDist(c, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < g.width * .5f + 18) return false;
                    }
            for (int i = 0; i <= 3; i++) for (int j = 0; j <= 3; j++)
                {
                    var p = Vector2.Lerp(Vector2.Lerp(q[0], q[1], i / 3f), Vector2.Lerp(q[3], q[2], i / 3f), j / 3f); if (RoadGap(p) < 1.8f) return false;
                    foreach (var (poly, box) in closed) if (box.Contains(p) && Geo.Inside(p, poly)) return false;
                }
            var seen = new HashSet<string>();
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    string key = TileAt(c.x + i * 60, c.y + j * 60); if (!seen.Add(key)) continue;
                    foreach (var b in Buildings(key))
                    {
                        float reach = 14 + Mathf.Sqrt(b.area) * 2.5f; if ((b.x - c.x) * (b.x - c.x) + (b.z - c.y) * (b.z - c.y) > reach * reach) continue; int n = b.pts.Length / 2; var poly = new Vector2[n]; for (int k = 0; k < n; k++) poly[k] = new Vector2(b.pts[k * 2], b.pts[k * 2 + 1]);
                        if (Geo.Inside(c, poly)) return false; foreach (var v in poly) if (Geo.Inside(v, q)) return false;
                        for (int k = 0; k < n; k++) for (int m = 0; m < 4; m++) { var a0 = poly[k]; var a1 = poly[(k + 1) % n]; var b0 = q[m]; var b1 = q[(m + 1) % 4]; if (Geo.SegDist(b0, a0, a1) < .4f || Geo.Cross(a0, a1, b0) > 0 != Geo.Cross(a0, a1, b1) > 0 && Geo.Cross(b0, b1, a0) > 0 != Geo.Cross(b0, b1, a1) > 0) return false; }
                    }
                }
            return true;
        }
        static bool Continues(RoadEdge a, RoadEdge b)
        {
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) if ((i == 0 ? a.a : a.b) == (j == 0 ? b.a : b.b) && Vector3.Angle(RoadMath.DirectionFrom(a, i == 0), RoadMath.DirectionFrom(b, j == 0)) > 150) return true; return false;
        }

        // public places whose names are lettered on the nearest building; the number is the cell in places.jpg
        static readonly (string name, int cell)[] Known = { ("Cinepolis TNR", 2), ("Reliance Trends", 4), ("RUSSH", 5), ("Karachi Bakery", 6), ("Tirumala", 7), ("Irani Chai", 8), ("More", 9), ("Axis Bank", 10), ("HDFC", 11), ("Decathlon", 12), ("Pista House", 13) };
        System.Lazy<Dictionary<string, int>> boards;
        public int Board(string building) => boards.Value.TryGetValue(building, out int c) ? c : -1;
        Dictionary<string, int> FindBoards()
        {
            var r = new Dictionary<string, int>();
            int Cell(MapPoint p) { int cell = -1; if (!string.IsNullOrEmpty(p.name) && (p.kind == "shop" || p.kind == "amenity")) foreach (var (n, c) in Known) if (n == "More" ? p.name.StartsWith("More") && p.kind == "shop" : p.name.Contains(n)) cell = c; return cell; }
            var named = new List<(MapPoint p, int cell)>(); foreach (var q in w.points) { int c = Cell(q); if (c >= 0) named.Add((q, c)); } named.Sort((a, b) => a.cell != b.cell ? a.cell.CompareTo(b.cell) : string.CompareOrdinal(a.p.name, b.p.name)); // landmarks choose first
            foreach (var (p, cell) in named)
            {
                var at = new Vector2(p.x, p.z); float best = 32; string id = null; void Try(Building b) { if (r.ContainsKey(b.id)) return; int n = b.pts.Length / 2; var q = new Vector2[n]; for (int i = 0; i < n; i++) q[i] = new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]); float d = 99; if (Geo.Inside(at, q)) d = 0; else for (int i = 0; i < n; i++) d = Mathf.Min(d, Geo.SegDist(at, q[i], q[(i + 1) % n])); if (d < best) { best = d; id = b.id; } }
                var seen = new HashSet<string>(); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = TileAt(p.x + i * 45, p.z + j * 45); if (!seen.Add(k)) continue; foreach (var b in Buildings(k)) Try(b); if (edgesByTile.TryGetValue(k, out var es)) foreach (int e in es) foreach (var b in Frontage(e)) Try(b); }
                if (id != null) r[id] = cell;
            }
            return r;
        }

        public void Forget(string key) => cache.TryRemove(key, out _);
    }
}
