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
        const float Cell = 16; struct Wall { public Vector2 a, b; } struct Post { public Vector2 p; public float r; }
        static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        public static void Run()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var w = WorldData.Load(); var ix = new CityIndex(w); var keys = new HashSet<string>(w.tiles); keys.UnionWith(ix.edgesByTile.Keys);
            var walls = new Dictionary<long, List<Wall>>(); var posts = new Dictionary<long, List<Post>>(); int failed = 0, done = 0; double slowest = 0, total = 0;
            Parallel.ForEach(keys, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Max(2, Environment.ProcessorCount / 2) }, key =>
            {
                var at = key.Split('_'); TileData d; var one = System.Diagnostics.Stopwatch.StartNew(); try { d = TileBuilder.Build(ix, int.Parse(at[0]), int.Parse(at[1])); } catch (Exception e) { Debug.LogException(e); Interlocked.Increment(ref failed); return; }
                double ms = one.Elapsed.TotalMilliseconds; lock (walls)
                {
                    done++; total += ms; if (ms > slowest) slowest = ms; var v = d.solid.v;
                    for (int i = 0; i + 3 < v.Count; i += 4)
                    {
                        if (v[i].y > 1.4f || v[i + 1].y < .2f) continue; var a = new Vector2(v[i].x + d.origin.x, v[i].z + d.origin.z); var b = new Vector2(v[i + 3].x + d.origin.x, v[i + 3].z + d.origin.z); float len = Vector2.Distance(a, b); var seen = new HashSet<long>();
                        for (float s = 0; ; s += Cell * .4f) { var p = Vector2.Lerp(a, b, len < .01f ? 0 : Mathf.Min(1, s / len)); if (seen.Add(Key(p.x, p.y))) Put(walls, Key(p.x, p.y), new Wall { a = a, b = b }); if (s >= len) break; }
                    }
                    foreach (var (p, r, _) in d.posts) Put(posts, Key(p.x, p.z), new Post { p = new Vector2(p.x, p.z), r = r });
                }
            });
            /// Room around a point, and whether a wall or a post is the nearest thing.
            float Room(Vector2 q, out bool post)
            {
                float best = 9; post = false; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { long k = Key(q.x + i * 3, q.y + j * 3); if (i != 0 && j != 0) continue; if (walls.TryGetValue(k, out var l)) foreach (var s in l) { float g = Geo.SegDist(q, s.a, s.b); if (g < best) { best = g; post = false; } } if (posts.TryGetValue(k, out var m)) foreach (var s in m) { float g = Vector2.Distance(q, s.p) - s.r; if (g < best) { best = g; post = true; } } } return best;
            }
            var said = new StringBuilder(); int badWall = 0, badPost = 0, metres = 0, turns = 0, badTurn = 0; var bad = new bool[w.edges.Length]; object gate = new object();
            Parallel.For(0, w.edges.Length, i =>
            {
                var e = w.edges[i]; if (e.length < .5f) return; float want = e.Major ? 1.05f : .8f; bool wall = false, pole = false; Vector2 where = default; float least = 9; int n = 0;
                foreach (bool forward in e.oneway ? new[] { true } : new[] { true, false }) for (int lane = 0; lane < e.lanes; lane++) for (float s = 0; s <= e.length; s += .8f) { RoadMath.LanePose(e, forward, lane, s, out var p, out _); var q = new Vector2(p.x, p.z); float room = Room(q, out bool post); n++; if (room >= want) continue; if (post) pole = true; else wall = true; if (room < least) { least = room; where = q; } }
                lock (gate) { metres += n; if (!wall && !pole) return; bad[i] = true; if (wall) badWall++; if (pole) badPost++; said.AppendLine($"lane {e.cls} {i} {e.name} {(wall ? "wall" : "")} {(pole ? "post" : "")} room {least:F2} at {where.x:F0},{where.y:F0}"); }
            });
            Parallel.For(0, w.nodes.Length, i =>
            {
                var node = w.nodes[i]; foreach (int f in node.edges) foreach (int t in node.edges)
                    {
                        if (f == t) continue; var a = w.edges[f]; var b = w.edges[t]; bool fa = a.b == i, fb = b.a == i; if (!fa && a.oneway || !fb && b.oneway) continue; float end = fa ? a.length - a.trimB : a.length - a.trimA, start = fb ? b.trimA : b.trimB;
                        RoadMath.LanePose(a, fa, 0, end, out var p0, out var d0); RoadMath.LanePose(b, fb, 0, start, out var p1, out var d1); float arc = Mathf.Max(.2f, Vector3.Distance(p0, p1) * 1.1f); Vector3 c0 = p0 + d0 * arc * .36f, c1 = p1 - d1 * arc * .36f; float least = 9; Vector2 where = default; bool post = false;
                        for (int k = 0; k <= 10; k++) { float u = k / 10f; Vector3 x = Vector3.Lerp(p0, c0, u), y = Vector3.Lerp(c0, c1, u), z = Vector3.Lerp(c1, p1, u); var q3 = Vector3.Lerp(Vector3.Lerp(x, y, u), Vector3.Lerp(y, z, u), u); var q = new Vector2(q3.x, q3.z); float room = Room(q, out bool o); if (room < least) { least = room; where = q; post = o; } }
                        lock (gate) { turns++; if (least < .7f && !bad[f] && !bad[t]) { badTurn++; said.AppendLine($"turn {a.cls}>{b.cls} {f}>{t} {(post ? "post" : "wall")} room {least:F2} at {where.x:F0},{where.y:F0}"); } }
                    }
            });
            string sum = $"HR AUDIT {(badWall + badPost + badTurn + failed == 0 ? "PASS" : "FAIL")} tiles {done} failed {failed}, roads {w.edges.Length} in {metres} samples, blocked by walls {badWall}, by posts {badPost}; turns {turns}, blocked {badTurn}; tile build average {total / Math.Max(1, done):F0} ms, slowest {slowest:F0} ms; {clock.Elapsed.TotalSeconds:F0} s";
            File.WriteAllText("../Builds/audit.txt", sum + "\n" + said + "\nPetrol bunks\n" + string.Join("\n", TileBuilder.Bunks)); Debug.Log(sum);
        }
        static void Put<T>(Dictionary<long, List<T>> d, long k, T v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<T>(); l.Add(v); }
    }
}
