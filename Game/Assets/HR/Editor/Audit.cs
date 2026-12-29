using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HR.Core;
using HR.World;
using UnityEngine;

namespace HR.EditorTools
{
    /// Builds every tile of the city the way the game does and drives every lane and every turn through it on paper: bash tools/unity.sh audit
    /// Finds walls, dividers, poles, trees and parked vehicles standing in the way. Report in Builds/audit.txt.
    public static class Audit
    {
        const float Cell = 16; struct Wall { public Vector2 a, b; } struct Post { public Vector2 p; public float r, h; }
        static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        public static void Run()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); TileBuilder.Measure(Library.Get); string strays = Path.Combine(Application.streamingAssetsPath, "World", "strays.txt"), write = Environment.GetEnvironmentVariable("AUDIT_WRITE"); if (write == "new") File.WriteAllText(strays, ""); TileBuilder.ReadStrays(strays); var out1 = new List<string>(); /* AUDIT_WRITE: "new" lists again from nothing what stands in a neighbouring tile's things, "add" keeps the list and adds to it */ TileBuilder.Checked = new(); TileBuilder.Moved = TileBuilder.Gone = 0; var w = WorldData.Load(); var ix = new CityIndex(w); var keys = new HashSet<string>(w.tiles); keys.UnionWith(ix.edgesByTile.Keys); if (Environment.GetEnvironmentVariable("AUDIT_BOX") is string only && only != "") { var q = only.Split(',').Select(int.Parse).ToArray(); int S = (int)w.tileSize; keys.RemoveWhere(k => { var a = k.Split('_'); int x = int.Parse(a[0]) * S, z = int.Parse(a[1]) * S; return x + S < q[0] || x > q[1] || z + S < q[2] || z > q[3]; }); } /* x0,x1,z0,z1: a quick look at one part */
            Dictionary<long, List<Wall>> wallsLow = new(), wallsUp = new(); Dictionary<long, List<Post>> postsLow = new(), postsUp = new(); /* flyovers are a storey of their own, 60 m up in the flat world */ int failed = 0, done = 0; double slowest = 0, total = 0; var times = new List<(double ms, string key)>();
            Parallel.ForEach(keys, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Max(2, Environment.ProcessorCount / 2) }, key =>
            {
                var at = key.Split('_'); TileData d; var one = System.Diagnostics.Stopwatch.StartNew(); try { d = TileBuilder.Build(ix, int.Parse(at[0]), int.Parse(at[1])); } catch (Exception e) { Debug.LogException(e); Interlocked.Increment(ref failed); return; }
                double ms = one.Elapsed.TotalMilliseconds; lock (wallsLow)
                {
                    done++; total += ms; times.Add((ms, key)); if (ms > slowest) slowest = ms; var v = d.solid.v;
                    for (int i = 0; i + 3 < v.Count; i += 4)
                    {
                        bool up = v[i].y > 30; float y0 = up ? 60 : 0; if (v[i].y > y0 + 1.4f || v[i + 1].y < y0 + .2f) continue; var walls = up ? wallsUp : wallsLow; var a = new Vector2(v[i].x + d.origin.x, v[i].z + d.origin.z); var b = new Vector2(v[i + 3].x + d.origin.x, v[i + 3].z + d.origin.z); float len = Vector2.Distance(a, b); var seen = new HashSet<long>();
                        for (float s = 0; ; s += Cell * .4f) { var p = Vector2.Lerp(a, b, len < .01f ? 0 : Mathf.Min(1, s / len)); if (seen.Add(Key(p.x, p.y))) Put(walls, Key(p.x, p.y), new Wall { a = a, b = b }); if (s >= len) break; }
                    }
                    foreach (var (p, r, h) in d.posts) Put(p.y > 30 ? postsUp : postsLow, Key(p.x, p.z), new Post { p = new Vector2(p.x, p.z), r = r, h = h });
                }
            });
            /// Room around a point, and whether a wall or a post is the nearest thing.
            float Room(Vector2 q, out bool post, bool up) => Near(q, out post, out _, up);
            float Near(Vector2 q, out bool post, out Vector2 by, bool up)
            {
                var walls = up ? wallsUp : wallsLow; var posts = up ? postsUp : postsLow;
                float best = 9; post = false; by = default; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { long k = Key(q.x + i * 3, q.y + j * 3); if (i != 0 && j != 0) continue; if (walls.TryGetValue(k, out var l)) foreach (var s in l) { float g = Geo.SegDist(q, s.a, s.b); if (g < best) { best = g; post = false; by = (s.a + s.b) * .5f; } } if (posts.TryGetValue(k, out var m)) foreach (var s in m) { float g = Vector2.Distance(q, s.p) - s.r; if (g < best) { best = g; post = true; by = s.p; } } } return best;
            }
            string Said(Vector2 q, bool up) { var posts = up ? postsUp : postsLow; Near(q, out bool post, out var by, up); var t = $", in the way {by.x:F1},{by.y:F1}"; if (post) foreach (var l in posts.Values) foreach (var s in l) if (s.p == by) t += $" r{s.r:F2} h{s.h:F1}"; return t; }
            var said = new StringBuilder(); int badWall = 0, badPost = 0, metres = 0, turns = 0, badTurn = 0; var bad = new bool[w.edges.Length]; object gate = new object();
            Parallel.For(0, w.edges.Length, i =>
            {
                var e = w.edges[i]; if (e.length < .5f) return; float want = e.Major ? 1.05f : .8f; bool wall = false, pole = false; Vector2 where = default; float least = 9; int n = 0;
                foreach (bool forward in e.oneway ? new[] { true } : new[] { true, false }) for (int lane = 0; lane < e.lanes; lane++) for (float s = 0; s <= e.length; s += .8f) { RoadMath.LanePose(e, forward, lane, s, out var p, out _); var q = new Vector2(p.x, p.z); float room = Room(q, out bool post, e.level > 0); n++; if (room >= want) continue; if (post) pole = true; else wall = true; if (room < least) { least = room; where = q; } }
                lock (gate) { metres += n; if (!wall && !pole) return; bad[i] = true; if (wall) badWall++; if (pole) badPost++; said.AppendLine($"lane {e.cls} {i} {e.name} {(wall ? "wall" : "")} {(pole ? "post" : "")} room {least:F2} at {where.x:F0},{where.y:F0}{Said(where, e.level > 0)}"); }
            });
            Parallel.For(0, w.nodes.Length, i =>
            {
                var node = w.nodes[i]; foreach (int f in node.edges) foreach (int t in node.edges)
                    {
                        if (f == t) continue; var a = w.edges[f]; var b = w.edges[t]; bool fa = a.b == i, fb = b.a == i; if (!fa && a.oneway || !fb && b.oneway) continue; float end = fa ? a.length - a.trimB : a.length - a.trimA, start = fb ? b.trimA : b.trimB;
                        RoadMath.LanePose(a, fa, 0, end, out var p0, out var d0); RoadMath.LanePose(b, fb, 0, start, out var p1, out var d1); float arc = Mathf.Max(.2f, Vector3.Distance(p0, p1) * 1.1f); Vector3 c0 = p0 + d0 * arc * .36f, c1 = p1 - d1 * arc * .36f; float least = 9; Vector2 where = default; bool post = false;
                        for (int k = 0; k <= 10; k++) { float u = k / 10f; Vector3 x = Vector3.Lerp(p0, c0, u), y = Vector3.Lerp(c0, c1, u), z = Vector3.Lerp(c1, p1, u); var q3 = Vector3.Lerp(Vector3.Lerp(x, y, u), Vector3.Lerp(y, z, u), u); var q = new Vector2(q3.x, q3.z); float room = Room(q, out bool o, a.level > 0 || b.level > 0); if (room < least) { least = room; where = q; post = o; } }
                        lock (gate) { turns++; if (least < .7f && !bad[f] && !bad[t]) { badTurn++; said.AppendLine($"turn {a.cls}>{b.cls} {f}>{t} {(post ? "post" : "wall")} room {least:F2} at {where.x:F0},{where.y:F0}"); } }
                    }
            });
            // objects near the edge of a tile against what the neighbouring tiles draw there
            var rim = new Dictionary<long, List<(string key, TileBuilder.Piece q)>>(); var stand = new Dictionary<long, List<(string key, TileBuilder.Spot s)>>(); int objects = 0; foreach (var (key, left, rimmed, _) in TileBuilder.Checked) { objects += left.Count; foreach (var q in rimmed) { var seen = new HashSet<long>(); float len = Mathf.Max(Vector2.Distance(q.a, q.c), Vector2.Distance(q.a, q.b)); foreach (var end in new[] { q.b, q.c, q.d }) for (float s = 0; s <= len + 4; s += 4) { var p = Vector2.MoveTowards(q.a, end, s); if (seen.Add(Key(p.x, p.y))) Put(rim, Key(p.x, p.y), (key, q)); } } foreach (var s in left) Put(stand, Key(s.c.x, s.c.y), (key, s)); }
            int crossed = 0; foreach (var (key, left, _, _) in TileBuilder.Checked) foreach (var s in left) { bool hit = false; string what = ""; for (int i = -1; i <= 1 && !hit; i++) for (int j = -1; j <= 1 && !hit; j++) { long k = Key(s.c.x + i * 3, s.c.y + j * 3); if (rim.TryGetValue(k, out var l)) foreach (var (o, q) in l) if (o != key && s.Hits(q)) { hit = true; what = "wall of " + o; break; } if (!hit && stand.TryGetValue(k, out var m)) foreach (var (o, q) in m) if (o != key && s.Hits(q)) { hit = true; what = q.p + " of " + o; break; } } if (hit) { crossed++; if (what[0] == 'w' || string.CompareOrdinal(key, what.Substring(what.LastIndexOf(' ') + 1)) < 0) out1.Add($"{key} {s.p} {Mathf.RoundToInt(s.at.x * 10)} {Mathf.RoundToInt(s.at.y * 10)}"); said.AppendLine($"object {s.p} of {key} at {s.c.x:F0},{s.c.y:F0} in {what}"); } }
            if (!string.IsNullOrEmpty(write)) { out1.Sort(StringComparer.Ordinal); File.AppendAllText(strays, string.Join("\n", out1) + "\n"); }
            Debug.Log($"HR AUDIT objects {objects} standing, moved {TileBuilder.Moved}, taken away {TileBuilder.Gone}, in something of a neighbouring tile {crossed}"); Debug.Log("HR AUDIT why " + string.Join(", ", TileBuilder.Why.OrderByDescending(q => q.Value).Take(60).Select(q => q.Key + " " + q.Value))); TileBuilder.Checked = null;
            Debug.Log("HR AUDIT slow " + string.Join(", ", times.OrderByDescending(q => q.ms).Take(12).Select(q => $"{q.key} {q.ms:F0}")));
            string sum = $"HR AUDIT {(badWall + badPost + badTurn + failed == 0 ? "PASS" : "FAIL")} tiles {done} failed {failed}, roads {w.edges.Length} in {metres} samples, blocked by walls {badWall}, by posts {badPost}; turns {turns}, blocked {badTurn}; tile build average {total / Math.Max(1, done):F0} ms, slowest {slowest:F0} ms; {clock.Elapsed.TotalSeconds:F0} s";
            File.WriteAllText("../Builds/audit.txt", sum + "\n" + said + "\nPetrol bunks\n" + string.Join("\n", TileBuilder.Bunks)); Debug.Log(sum);
        }
        static void Put<T>(Dictionary<long, List<T>> d, long k, T v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<T>(); l.Add(v); }
    }
}
