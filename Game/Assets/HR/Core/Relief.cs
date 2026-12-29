using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HR.Core
{
    /// The shape of the ground, and of the roads that leave it.
    ///
    /// The game thinks on a flat plane: physics, traffic, people, routes and the map all use flat positions. Only what is drawn and heard is lifted.
    /// Flyovers and road bridges live one storey up in the flat world, at y = Storey, with their own surface and railings, so that nothing on them meets anything below.
    /// Lift turns a flat position (either storey) into the place where it is drawn. Safe on any thread once the world is loaded.
    public static class Relief
    {
        /// Height of the upper storey in the flat world. RoadEdge.level is 0 or this.
        public const float Storey = 60;
        /// Clear height of a flyover or road bridge over what it crosses, depth of an underpass, height of a railway bank at its bridges.
        const float Rise = 6.6f, Depth = 4.4f, Bank = 5.6f;

        // ---------------------------------------------------------------- the ground

        static float[] h = new float[16]; static int nx = 4, nz = 4; static float x0 = -1e6f, z0 = -1e6f, cell = 1e6f;

        internal static void Read(string root)
        {
            string f = Path.Combine(root, "relief.bytes"); if (!File.Exists(f)) return; using var r = new BinaryReader(File.OpenRead(f)); int w = r.ReadInt32(), d = r.ReadInt32(); float x = r.ReadSingle(), z = r.ReadSingle(), c = r.ReadSingle(); r.ReadSingle(); var a = new float[w * d];
            for (int i = 0; i < a.Length; i++) a[i] = r.ReadInt16() * .01f; h = a; nx = w; nz = d; x0 = x; z0 = z; cell = c;
        }
        /// Bare ground without banks and cuttings: a cubic B-spline over the 32 m grid, so slopes never change suddenly.
        public static float Natural(float x, float z)
        {
            float u = (x - x0) / cell, v = (z - z0) / cell; int i = Mathf.Clamp((int)u, 1, nx - 3), j = Mathf.Clamp((int)v, 1, nz - 3); u = Mathf.Clamp01(u - i); v = Mathf.Clamp01(v - j);
            Weights(u, out float a0, out float a1, out float a2, out float a3); Weights(v, out float b0, out float b1, out float b2, out float b3); int k = (j - 1) * nx + i - 1;
            return b0 * Row(k, a0, a1, a2, a3) + b1 * Row(k + nx, a0, a1, a2, a3) + b2 * Row(k + 2 * nx, a0, a1, a2, a3) + b3 * Row(k + 3 * nx, a0, a1, a2, a3);
        }
        static float Row(int k, float a, float b, float c, float d) => h[k] * a + h[k + 1] * b + h[k + 2] * c + h[k + 3] * d;
        static void Weights(float t, out float a, out float b, out float c, out float d) { float s = 1 - t, t2 = t * t, t3 = t2 * t; a = s * s * s / 6; b = (3 * t3 - 6 * t2 + 4) / 6; c = (-3 * t3 + 3 * t2 + 3 * t + 1) / 6; d = t3 / 6; }

        // ---------------------------------------------------------------- banks, cuttings and decks

        /// A line on the plan with a height along it.
        public sealed class Run
        {
            public Vector3[] line; public float[] dist; public float half; // half: how far to each side it counts
            public float from, to, ramp, ramp2, height; // full height between from and to, easing to nothing over ramp metres before and ramp2 metres after (0: the same)
            public float side; // banks only: metres over which the bank falls away beside the road
            public RoadEdge edge; // decks only
            public HashSet<RoadEdge> roads; // cuttings and banks: the roads that run along the line
            public float Length => dist[dist.Length - 1];
            public float Along(float s) => height * Ease(s < from ? 1 - (from - s) / ramp : s > to ? 1 - (s - to) / (ramp2 > 0 ? ramp2 : ramp) : 1);
            public bool Near(float x, float z, float reach, out float s, out float off)
            {
                s = 0; off = 0; float best = reach * reach; bool hit = false; for (int k = 1; k < line.Length; k++)
                {
                    float ax = line[k - 1].x, az = line[k - 1].z, dx = line[k].x - ax, dz = line[k].z - az, l2 = dx * dx + dz * dz; if (l2 < 1e-6f) continue; float t = ((x - ax) * dx + (z - az) * dz) / l2, c = Mathf.Clamp01(t), ex = ax + dx * c - x, ez = az + dz * c - z, q = ex * ex + ez * ez; if (q >= best) continue;
                    best = q; hit = true; s = dist[k - 1] + (dist[k] - dist[k - 1]) * c; off = Mathf.Sqrt(q) * (dx * (z - az) - dz * (x - ax) > 0 ? -1 : 1); if (t < 0 && k == 1 || t > 1 && k == line.Length - 1) past = true; else past = false;
                }
                return hit;
            }
            [ThreadStatic] public static bool past; // the nearest point was an end of the line
        }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        /// Raised roads, banks under road bridges, cuttings (underpasses, and the railway or lane under a road bridge).
        public static readonly List<Run> Decks = new List<Run>(), Banks = new List<Run>(), Cuts = new List<Run>();
        /// Railway bridges over a road: the place, metres over which the bank sinks back to the ground, and its height.
        public static readonly List<(float x, float z, float reach, float height)> RailBridges = new List<(float, float, float, float)>();
        const float C = 64; sealed class Cell { public readonly List<Run> decks = new List<Run>(), banks = new List<Run>(), cuts = new List<Run>(); } static Dictionary<long, Cell> cells = new Dictionary<long, Cell>();
        static long Id(float x, float z) => ((long)Mathf.FloorToInt(x / C) << 32) ^ (uint)Mathf.FloorToInt(z / C);
        static Cell At(float x, float z) => cells.TryGetValue(Id(x, z), out var c) ? c : null;

        /// The surface where nothing has been cut away: bare ground plus the banks that carry roads up to their bridges.
        public static float Ground(float x, float z) { float g = Natural(x, z); var c = At(x, z); if (c == null || c.banks.Count == 0) return g; float b = 0; foreach (var r in c.banks) if (r.Near(x, z, r.half + r.side, out float s, out float o)) b = Mathf.Max(b, r.Along(s) * Ease(1 - (Mathf.Abs(o) - r.half) / r.side)); return g + b; }
        /// The cutting at this place, if any, and its floor.
        public static Run Cut(float x, float z, out float floor, float margin = 0) { floor = 0; var c = At(x, z); if (c != null) foreach (var r in c.cuts) if (r.Near(x, z, r.half + margin, out float s, out _) && !Run.past) { floor = Natural(x, z) + r.Along(s); return r; } return null; }
        /// The deck over this place, if any, and how high its surface is.
        public static RoadEdge Deck(float x, float z, out float top, float margin = 25) { top = Ground(x, z); var c = At(x, z); if (c == null) return null; Run best = null; float bs = 0, bo = margin; foreach (var r in c.decks) if (r.Near(x, z, bo + r.half, out float s, out float o) && Mathf.Abs(o) - r.half < bo) { best = r; bs = s; bo = Mathf.Abs(o) - r.half; } if (best == null) return null; top += best.Along(bs); return best.edge; }
        /// How far the railway stands above the ground here because of a bridge close by.
        public static float RailBank(float x, float z) { float t = 0; foreach (var (bx, bz, reach, tall) in RailBridges) { float d = Mathf.Sqrt((x - bx) * (x - bx) + (z - bz) * (z - bz)); if (d < reach) t = Mathf.Max(t, tall * Ease(1 - (d - 24) / (reach - 24))); } return t; }

        /// Banks, cuttings or decks are near: slopes change quickly here.
        public static bool Rough(float x, float z) { var c = At(x, z); return c != null; }
        /// Where the railway lies: on its bank near a bridge, at the old ground level where a road has been carried over it, and across a road that dives under it.
        public static float Rails(float x, float z) { var c = Cut(x, z, out float floor); return c != null && c.height == 0 ? floor : Ground(x, z) + RailBank(x, z); }
        /// Where a flat position is drawn.
        public static Vector3 Lift(Vector3 p) { p.y = Height(p.x, p.y, p.z); return p; }
        static float Height(float x, float y, float z) { if (y > Storey * .5f) { Deck(x, z, out float top); return top + y - Storey; } return (Cut(x, z, out float floor) != null ? floor : Ground(x, z)) + y; }
        /// Metres gained per metre when going along dir (flat, unit length).
        public static float Grade(Vector3 p, Vector3 dir, float reach = 1.2f) { Vector3 a = p + dir * reach, b = p - dir * reach; return (Height(a.x, p.y, a.z) + Bump(a) - Height(b.x, p.y, b.z) - Bump(b)) / (2 * reach); }
        /// A flat rotation leaned onto the slope: put it on anything with wheels. length: distance between the axles.
        public static Quaternion Tilt(Vector3 p, Quaternion flat, float length = 2.4f)
        {
            Vector3 f = flat * Vector3.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) return flat; f.Normalize(); var r = RoadMath.Right(f); float a = Grade(p, f, length * .5f), b = Grade(p, r, .6f); if (a * a + b * b < 1e-8f) return flat;
            var up = new Vector3(-f.x * a - r.x * b, 1, -f.z * a - r.z * b).normalized; return Quaternion.FromToRotation(Vector3.up, up) * flat;
        }

        /// For something steered by hand. Rolling onto the foot of a flyover moves it up a storey, rolling off the end brings it back; where it is drawn does not change. True when p was moved.
        public static bool Change(ref Vector3 p)
        {
            var c = At(p.x, p.z); if (c == null || c.decks.Count == 0) return false; bool up = p.y > Storey * .5f;
            foreach (var r in c.decks) if (r.Near(p.x, p.z, r.half + (up ? 3 : 0), out float s, out _)) { float end = Mathf.Min(s, r.Length - s); if (!up && !Run.past && end > 1.5f && end < 9) { p.y += Storey; return true; } if (up && (!Run.past && end > .5f)) return false; }
            if (up) { p.y -= Storey; return true; } return false;
        }

        // ---------------------------------------------------------------- speed breakers

        /// Height of a speed breaker, and half its length along the road.
        public const float HumpHeight = .075f, HumpHalf = .6f;
        struct Hump { public float x, z, dx, dz, wide; } static Dictionary<long, List<Hump>> humps = new Dictionary<long, List<Hump>>();
        /// How far a wheel stands above the road because of a speed breaker. Lift leaves this out, Tilt and Grade have it in.
        public static float Bump(Vector3 p)
        {
            if (p.y > Storey * .5f || !humps.TryGetValue(Id(p.x, p.z), out var l)) return 0;
            foreach (var q in l) { float x = p.x - q.x, z = p.z - q.z, s = Mathf.Abs(x * q.dx + z * q.dz); if (s >= HumpHalf) continue; float o = Mathf.Abs(x * q.dz - z * q.dx); if (o < q.wide) return Swell(s) * Mathf.Clamp01((q.wide - o) / .3f); } return 0;
        }
        /// Height of a speed breaker at s metres from its middle.
        public static float Swell(float s) { float c = Mathf.Cos(Mathf.Clamp(s / HumpHalf, -1, 1) * Mathf.PI * .5f); return HumpHeight * c * c; }
        /// The map knows two speed breakers in the whole area. Every second colony road has one, so these are guesses: before the mouth of a bigger road, or half way along a block.
        static void Humps(WorldData w)
        {
            var found = new Dictionary<long, List<Hump>>(); foreach (var e in w.edges)
            {
                e.hump = -1; bool ter = e.cls == "tertiary" || e.cls == "unclassified"; if (!ter && e.cls != "residential" && e.cls != "living_street" || e.level > 0 || e.layer != 0 || e.bridge || e.length < 55 || e.width > 14) continue;
                uint n = (uint)e.index * 2654435761u; n ^= n >> 15; n *= 2246822519u; n ^= n >> 13; float chance = n % 1000 * .001f, more = (n >> 12) % 1000 * .001f; bool a = Bigger(w, e, e.a), b = Bigger(w, e, e.b);
                float s = a || b ? b ? e.length - e.trimB - 9 - more * 7 : e.trimA + 9 + more * 7 : e.length * (.4f + .2f * more); if (chance > (a || b ? .42f : ter ? .26f : .17f) || s < e.trimA + 7 || s > e.length - e.trimB - 7) continue;
                RoadMath.Sample(e, s - 1.5f, out _, out var d0); RoadMath.Sample(e, s + 1.5f, out _, out var d1); RoadMath.Sample(e, s, out var p, out var d); if (Vector3.Dot(d0, d1) < .999f || Rough(p.x, p.z)) continue;
                e.hump = s; var h = new Hump { x = p.x, z = p.z, dx = d.x, dz = d.z, wide = e.width * .5f - .12f }; var ids = new HashSet<long>(); for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) ids.Add(Id(p.x + i * 8, p.z + j * 8)); foreach (long id in ids) { if (!found.TryGetValue(id, out var l)) found[id] = l = new List<Hump>(); l.Add(h); }
            }
            humps = found;
        }
        static bool Bigger(WorldData w, RoadEdge e, int node) { foreach (int i in w.nodes[node].edges) if (w.edges[i].speed > e.speed) return true; return false; }

        // ---------------------------------------------------------------- finding them in the map

        enum Kind { Flyover, Bridge }
        // Seen on street photos or mapped as passing over roads or rails. All other mapped bridges are small culverts, level with the road.
        static readonly (Kind kind, float x, float z, string name)[] Raised =
        {
            (Kind.Flyover, -4684, -4449, "Moosapet Flyover"), (Kind.Flyover, -5005, -3683, "Moosapet Flyover"), (Kind.Flyover, 5299, -2543, "R K Puram Flyover"), (Kind.Flyover, -3614, -3435, "Balanagar Flyover"), (Kind.Flyover, -2554, -3954, "Balanagar Flyover"),
            (Kind.Bridge, 4069, 446, "Alwal railway bridge"), (Kind.Bridge, 4319, 0, "Rudra Road"), (Kind.Bridge, 4566, -692, "Hislop Road"), (Kind.Bridge, 5380, -1583, "Vivekanandapuram"), (Kind.Bridge, 1713, 6619, "NH 44"), (Kind.Bridge, 1688, 6569, "NH 44"), (Kind.Bridge, 1677, 6457, "NH 44"), (Kind.Bridge, 1692, 6489, "NH 44"),
        };

        internal static void Find(WorldData w)
        {
            Decks.Clear(); Banks.Clear(); Cuts.Clear(); RailBridges.Clear(); var found = new Dictionary<long, Cell>(); foreach (var e in w.edges) e.level = 0;
            foreach (var (kind, x, z, name) in Raised)
            {
                RoadEdge e = null; float bd = 12; foreach (var q in w.edges) if (q.layer > 0) { var a = w.nodes[q.a]; float d = Mathf.Abs(a.x - x) + Mathf.Abs(a.z - z); if (d < bd) { bd = d; e = q; } } if (e == null) continue;
                e.level = Storey; float l = e.length;
                if (kind == Kind.Flyover) { float ramp = Mathf.Min(170, l * .36f); Decks.Add(new Run { edge = e, line = e.line, dist = e.dist, half = e.width * .5f + 1.2f, from = ramp, to = l - ramp, ramp = ramp, height = Rise }); }
                else
                {
                    Decks.Add(new Run { edge = e, line = e.line, dist = e.dist, half = e.width * .5f + 1.2f, from = 0, to = l, ramp = 1, height = 0 });
                    var b = Way(w, e, 135, out float s0); Banks.Add(new Run { roads = b.roads, line = b.line, dist = b.dist, half = e.width * .5f + 2.5f, from = s0 + 2, to = s0 + l - 2, ramp = 128, height = Rise, side = name == "NH 44" ? 13 : 40 }); // beside the highway the bank is steep, so that the road passing below leaves on level ground
                    Under(w, e);
                }
            }
            // lanes that dive under the railway: the slope has to end before the first side road, and where that leaves little room the railway goes up instead
            var dives = new List<(Vector3, float)>(); foreach (var e in w.edges) if (e.layer < 0 && e.length < 30 && Crossed(w, e, out var hits))
                {
                    var b = Way(w, e, 62, out float s0); float s1 = s0 + e.length, before = s0, after = b.dist[b.dist.Length - 1] - s1; foreach (var n in w.nodes) if (n.edges.Count > 2) for (int k = 0; k < b.line.Length; k++) if (Mathf.Abs(b.line[k].x - n.x) + Mathf.Abs(b.line[k].z - n.z) < .1f) { if (b.dist[k] <= s0) before = Mathf.Min(before, s0 - b.dist[k]); else after = Mathf.Min(after, b.dist[k] - s1); }
                    before = Mathf.Clamp(before - 5, 4, 56); after = Mathf.Clamp(after - 5, 4, 56); float deep = Mathf.Min(e.speed >= 30 ? Depth : 3, Mathf.Min(before, after) * .085f);
                    if (deep > .4f) Cuts.Add(new Run { roads = b.roads, line = b.line, dist = b.dist, half = e.width * .5f + .9f, from = s0 - 1, to = s1 + 1, ramp = before, ramp2 = after, height = -deep }); foreach (var q in hits) dives.Add((q.at, (e.speed >= 30 ? 5.2f : 4.4f) - deep));
                }
            // railways on a bank where they cross a road on a bridge, down again before the next level crossing
            var over = new List<(Vector3, float)>(); var level = new List<Vector3>();
            foreach (var r in w.rails) for (int k = 2; k < r.pts.Length; k += 2) { Vector3 a = new Vector3(r.pts[k - 2], 0, r.pts[k - 1]), b = new Vector3(r.pts[k], 0, r.pts[k + 1]); foreach (var e in w.edges) { if (e.layer != 0 || e.level > 0) continue; var m = e.line[0]; if (Mathf.Abs(m.x - a.x) + Mathf.Abs(m.z - a.z) > e.length + Vector3.Distance(a, b) * 1.5f + 5) continue; for (int q = 1; q < e.line.Length; q++) if (Cross(a, b, e.line[q - 1], e.line[q], out var at)) { if (r.bridge || r.layer > 0) over.Add((at, Bank)); else level.Add(at); } } }
            over.AddRange(dives); foreach (var (p, tall) in over) { float reach = 330; foreach (var q in level) { float d = Vector3.Distance(p, q); if (d > 40) reach = Mathf.Min(reach, Mathf.Max(70, d - 10)); } bool near = false; foreach (var b in RailBridges) near |= Mathf.Abs(b.x - p.x) + Mathf.Abs(b.z - p.z) < 6; if (!near) RailBridges.Add((p.x, p.z, reach, tall)); }
            void File(Run r, float reach, Func<Cell, List<Run>> list) { var ids = new HashSet<long>(); for (int k = 1; k < r.line.Length; k++) { int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(r.line[k - 1], r.line[k]) / 24)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(r.line[k - 1], r.line[k], (float)i / n); for (float dx = -reach; dx <= reach + .1f; dx += Mathf.Max(8, reach / 2)) for (float dz = -reach; dz <= reach + .1f; dz += Mathf.Max(8, reach / 2)) ids.Add(Id(p.x + dx, p.z + dz)); } } foreach (long id in ids) { if (!found.TryGetValue(id, out var c)) found[id] = c = new Cell(); list(c).Add(r); } }
            foreach (var r in Decks) File(r, 40, c => c.decks); foreach (var r in Banks) File(r, r.half + r.side + 12, c => c.banks); foreach (var r in Cuts) File(r, r.half + 14, c => c.cuts); cells = found; Humps(w);
        }
        /// The road before and after an edge, following the straightest way on.
        static (Vector3[] line, float[] dist, HashSet<RoadEdge> roads) Way(WorldData w, RoadEdge e, float more, out float s0)
        {
            var l = new List<Vector3>(e.line); s0 = 0; var on = new HashSet<RoadEdge> { e }; foreach (bool front in new[] { true, false })
            {
                int node = front ? e.a : e.b; var last = e; float got = 0; while (got < more)
                {
                    var dir = -RoadMath.DirectionFrom(last, last.a == node); RoadEdge next = null; float best = 40; foreach (int i in w.nodes[node].edges) { var q = w.edges[i]; if (q == last || q.a == q.b) continue; float a = Vector3.Angle(dir, RoadMath.DirectionFrom(q, q.a == node)) + Mathf.Abs(q.width - e.width) * 2; if (a < best) { best = a; next = q; } } if (next == null) break;
                    on.Add(next); bool fwd = next.a == node; for (int k = 1; k < next.line.Length && got < more; k++) { var p = next.line[fwd ? k : next.line.Length - 1 - k]; var o = front ? l[0] : l[l.Count - 1]; float d = Vector3.Distance(o, p); if (got + d > more) p = Vector3.Lerp(o, p, (more - got) / d); d = Vector3.Distance(o, p); got += d; if (front) { l.Insert(0, p); s0 += d; } else l.Add(p); if (got >= more - .01f) got = more; }
                    node = fwd ? next.b : next.a; last = next;
                }
            }
            var dist = new float[l.Count]; for (int k = 1; k < dist.Length; k++) dist[k] = dist[k - 1] + Vector3.Distance(l[k - 1], l[k]); return (l.ToArray(), dist, on);
        }
        /// Keeps the railway, or the lane, that passes under a road bridge at its own height.
        static void Under(WorldData w, RoadEdge e)
        {
            if (Crossed(w, e, out var hits))
            {
                Vector3 lo = hits[0].at, hi = lo, dir = hits[0].dir; foreach (var (at, d) in hits) { var n = RoadMath.Right(dir); if (Vector3.Dot(at - lo, n) < 0) lo = at; if (Vector3.Dot(at - hi, n) > 0) hi = at; } var side = RoadMath.Right(dir); float wide = Mathf.Abs(Vector3.Dot(hi - lo, side)); var mid = (lo + hi) * .5f; float reach = e.width * .5f + 46;
                Cuts.Add(new Run { line = new[] { mid - dir * reach, mid + dir * reach }, dist = new[] { 0, reach * 2 }, half = wide * .5f + 4.4f, from = 0, to = reach * 2, ramp = 1, height = 0 }); return;
            }
            foreach (var q in w.edges) if (q.layer <= 0 && q.length < 400) for (int k = 1; k < q.line.Length; k++) for (int j = 1; j < e.line.Length; j++) if (q.a != e.a && q.b != e.b && q.a != e.b && q.b != e.a && Cross(q.line[k - 1], q.line[k], e.line[j - 1], e.line[j], out var at))
                        { var d = (q.line[k] - q.line[k - 1]).normalized; float reach = e.width * .5f + 58; Cuts.Add(new Run { roads = new HashSet<RoadEdge> { q }, line = new[] { at - d * reach, at + d * reach }, dist = new[] { 0, reach * 2 }, half = q.width * .5f + 1.4f, from = 0, to = reach * 2, ramp = 1, height = 0 }); return; }
        }
        static bool Crossed(WorldData w, RoadEdge e, out List<(Vector3 at, Vector3 dir)> hits)
        {
            hits = new List<(Vector3, Vector3)>(); foreach (var r in w.rails) for (int k = 2; k < r.pts.Length; k += 2) { Vector3 a = new Vector3(r.pts[k - 2], 0, r.pts[k - 1]), b = new Vector3(r.pts[k], 0, r.pts[k + 1]); if ((a - e.line[0]).sqrMagnitude > 640000) continue; for (int q = 1; q < e.line.Length; q++) if (Cross(a, b, e.line[q - 1], e.line[q], out var at)) { var d = (b - a).normalized; if (hits.Count > 0 && Vector3.Dot(d, hits[0].dir) < 0) d = -d; hits.Add((at, d)); } } return hits.Count > 0;
        }
        static bool Cross(Vector3 p, Vector3 q, Vector3 r, Vector3 s, out Vector3 at)
        {
            at = default; float ax = q.x - p.x, az = q.z - p.z, bx = s.x - r.x, bz = s.z - r.z, d = ax * bz - az * bx; if (Mathf.Abs(d) < 1e-9f) return false; float t = ((r.x - p.x) * bz - (r.z - p.z) * bx) / d, u = ((r.x - p.x) * az - (r.z - p.z) * ax) / d; if (t < 0 || t > 1 || u < 0 || u > 1) return false; at = p + (q - p) * t; return true;
        }
    }
}
