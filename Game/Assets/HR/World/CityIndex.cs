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
            w = world; foreach (var t in w.tiles) paths[t] = WorldData.TilePath(t);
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
        public void Forget(string key) => cache.TryRemove(key, out _);
    }
}
