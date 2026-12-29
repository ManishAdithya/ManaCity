using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Last look over a finished tile: nothing that was parked, stacked or planted may stand inside a wall, a pole, a building or something else.
    /// Works on what is really drawn between knee and chest height, whoever placed it. What stands wrong moves up to two metres, or goes.
    sealed partial class TileBuilder
    {
        const float Knee = .36f, Chest = 1.25f, Cell4 = 4; static readonly Vector2[] low = new Vector2[(int)Prop.Count], high = new Vector2[(int)Prop.Count];
        /// Outlines of the objects seen from above. Call once on the main thread before the first tile.
        public static void Measure(Library lib)
        {
            for (int i = 0; i < (int)Prop.Count; i++)
            {
                var g = i < lib.props.Length ? lib.props[i] : null; Vector2 a = new Vector2(9, 9), b = -a; if (g) foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh) continue; var m = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var q = f.sharedMesh.bounds; for (int k = 0; k < 8; k++) { var p = m.MultiplyPoint3x4(q.center + Vector3.Scale(q.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k >> 1 & 2) - 1))); a = Vector2.Min(a, new Vector2(p.x, p.z)); b = Vector2.Max(b, new Vector2(p.x, p.z)); } }
                low[i] = a.x > b.x ? new Vector2(-.3f, -.3f) : a; high[i] = a.x > b.x ? new Vector2(.3f, .3f) : b;
            }
        }
        static bool Rooted(Prop p) => p <= Prop.Palm; static bool TwoWheels(Prop p) => p is Prop.Scooter or Prop.Bike or Prop.ScooterB or Prop.BikeB or Prop.BikeC;
        static bool Loose(Prop p) => p >= Prop.Scooter && p <= Prop.UtilityBox || p >= Prop.Bin && p <= Prop.Chair || p == Prop.Cow;

        /// A rectangle on the ground: middle, direction of its length, half width and half length.
        internal struct Spot
        {
            public Vector2 c, f, at; public float w, l; public Prop p;
            public Vector2 In(Vector2 q) { q -= c; return new Vector2(q.x * f.y - q.y * f.x, q.x * f.x + q.y * f.y); }
            public Vector2 Corner(int i) { var r = new Vector2(f.y, -f.x); return c + r * (i is 1 or 2 ? w : -w) + f * (i >= 2 ? l : -l); }
            public bool Hits(in Spot o)
            {
                var t = o.c - c; if (t.sqrMagnitude > (w + l + o.w + o.l) * (w + l + o.w + o.l)) return false; var r = new Vector2(f.y, -f.x); var g = new Vector2(o.f.y, -o.f.x);
                return !(Apart(t, r, r * w, f * l, g * o.w, o.f * o.l) || Apart(t, f, r * w, f * l, g * o.w, o.f * o.l) || Apart(t, g, r * w, f * l, g * o.w, o.f * o.l) || Apart(t, o.f, r * w, f * l, g * o.w, o.f * o.l));
            }
            static bool Apart(Vector2 t, Vector2 a, Vector2 r, Vector2 f, Vector2 g, Vector2 h) => Mathf.Abs(Vector2.Dot(t, a)) > Mathf.Abs(Vector2.Dot(r, a)) + Mathf.Abs(Vector2.Dot(f, a)) + Mathf.Abs(Vector2.Dot(g, a)) + Mathf.Abs(Vector2.Dot(h, a));
            public bool Hits(Vector2 q, float r) { q = In(q); float x = Mathf.Max(0, Mathf.Abs(q.x) - w), y = Mathf.Max(0, Mathf.Abs(q.y) - l); return x * x + y * y < r * r; }
            public bool Hits(in Piece q)
            {
                Vector2 a = In(q.a), b = In(q.b), e = In(q.c), g = In(q.d); if (Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(e.x, g.x)) > w || Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(e.x, g.x)) < -w || Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(e.y, g.y)) > l || Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(e.y, g.y)) < -l) return false;
                bool Side(Vector2 u, Vector2 v, Spot s) { var n = new Vector2(v.y - u.y, u.x - v.x); if (n.sqrMagnitude < 1e-6f) return false; float k = s.w * Mathf.Abs(n.x) + s.l * Mathf.Abs(n.y), z0 = Vector2.Dot(a, n), z1 = Vector2.Dot(b, n), z2 = Vector2.Dot(e, n), z3 = Vector2.Dot(g, n); return Mathf.Min(Mathf.Min(z0, z1), Mathf.Min(z2, z3)) > k || Mathf.Max(Mathf.Max(z0, z1), Mathf.Max(z2, z3)) < -k; }
                return !(Side(a, b, this) || Side(b, e, this) || Side(e, g, this) || Side(g, a, this));
            }
        }
        /// Part of a triangle between Knee and Chest, seen from above.
        internal struct Piece { public Vector2 a, b, c, d; }
        static bool Cut(Vector3 a, Vector3 b, Vector3 c, out Piece q)
        {
            q = default; Span<Vector2> o = stackalloc Vector2[8]; int n = 0; Span<Vector3> v = stackalloc Vector3[] { a, b, c };
            for (int i = 0; i < 3; i++) { Vector3 s = v[i], t = v[(i + 1) % 3]; if (s.y >= Knee && s.y <= Chest) o[n++] = new Vector2(s.x, s.z); float d = t.y - s.y; if (Mathf.Abs(d) < 1e-5f) continue; float u = (Knee - s.y) / d, w = (Chest - s.y) / d; if (u > w) (u, w) = (w, u); if (u > 0 && u < 1) { var p = Vector3.Lerp(s, t, u); o[n++] = new Vector2(p.x, p.z); } if (w > 0 && w < 1) { var p = Vector3.Lerp(s, t, w); o[n++] = new Vector2(p.x, p.z); } }
            if (n == 0) return false; if (n <= 4) { q.a = o[0]; q.b = o[Mathf.Min(1, n - 1)]; q.c = o[Mathf.Min(2, n - 1)]; q.d = o[n - 1]; return true; }
            q.a = o[0]; q.b = o[1]; q.c = o[2]; q.d = o[n - 1]; return true;
        }

        static Spot SpotOf(Prop p, in Matrix4x4 m)
        {
            var f = new Vector2(m.m02, m.m22); float s = f.magnitude; f /= s; var r = new Vector2(f.y, -f.x); int i = (int)p; var at = new Vector2(m.m03, m.m23); if (Rooted(p)) return new Spot { p = p, at = at, c = at, f = f, w = .24f * s, l = .24f * s };
            var c = (low[i] + high[i]) * .5f * s; var h = (high[i] - low[i]) * .5f * s; bool two = TwoWheels(p); return new Spot { p = p, at = at, c = at + r * c.x + f * c.y, f = f, w = Mathf.Max(.08f, h.x * (two ? .62f : .88f)), l = Mathf.Max(.08f, h.y * .93f) };
        }
        /// Filled by the audit: what is left standing, and what was moved or taken away.
        internal static ConcurrentBag<(string key, List<Spot> left, List<Piece> walls, List<Vector3> poles)> Checked; internal static int Moved, Gone; internal static readonly ConcurrentDictionary<string, int> Why = new ConcurrentDictionary<string, int>();
        /// Per tile: which kinds, and which places (decimetres), to leave out. Read from StreamingAssets/World/strays.txt.
        internal static readonly Dictionary<string, HashSet<long>> Strays = new Dictionary<string, HashSet<long>>();
        internal static long Mark4(int kind, float x, float z) => ((long)(kind + 1) << 48) + ((long)(Mathf.RoundToInt(x * 10) + (1 << 22)) << 24) + (Mathf.RoundToInt(z * 10) + (1 << 22));
        internal static void ReadStrays(string file)
        {
            Strays.Clear(); if (!System.IO.File.Exists(file)) return; var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var line in System.IO.File.ReadLines(file)) { var q = line.Split(' '); if (q.Length != 4 || !Enum.TryParse<Prop>(q[1], out var p)) continue; if (!Strays.TryGetValue(q[0], out var set)) Strays[q[0]] = set = new HashSet<long>(); set.Add((long)p); int x = int.Parse(q[2], inv), z = int.Parse(q[3], inv); set.Add(Mark4((int)p, x * .1f, z * .1f)); }
        }
        readonly Dictionary<Vector3, int> shades = new Dictionary<Vector3, int>(); // first vertex of the shadow below a parked thing, by its place

        void Untangle(float S)
        {
            if (high[(int)Prop.Hatch] == Vector2.zero) return; Vector2 o2 = new Vector2(O.x, O.z);
            // squares over everything that stands here: a long road reaches far beyond its tile, and its objects must not pile up in the squares at the rim
            float from = -40, to = S + 40; for (int k = 0; k < d.props.Length; k++) if (d.props[k] is List<Matrix4x4> l && (Rooted((Prop)k) || Loose((Prop)k))) foreach (var m in l) { float x = m.m03 - o2.x, z = m.m23 - o2.y; from = Mathf.Min(from, Mathf.Min(x, z) - 8); to = Mathf.Max(to, Mathf.Max(x, z) + 8); }
            float cell = Mathf.Max(Cell4, (to - from) / 700); int N = Mathf.CeilToInt((to - from) / cell); int At(float v) => Mathf.Clamp((int)((v - from) / cell), 0, N - 1);
            var all = new List<(Prop p, int i, Spot s)>(512); var want = new bool[N * N]; for (int k = 0; k < d.props.Length; k++) if (d.props[k] is List<Matrix4x4> l && (Rooted((Prop)k) || Loose((Prop)k))) for (int i = 0; i < l.Count; i++) { if (l[i].m13 > .34f) continue; var s = SpotOf((Prop)k, l[i]); all.Add(((Prop)k, i, s)); float reach = s.l + 2.4f; for (int x = At(s.c.x - o2.x - reach); x <= At(s.c.x - o2.x + reach); x++) for (int z = At(s.c.y - o2.y - reach); z <= At(s.c.y - o2.y + reach); z++) want[x + z * N] = true; }
            if (all.Count == 0) return;
            // everything drawn at that height near one of them
            var pieces = new List<Piece>(4096); var walls = new List<int>[N * N];
            void Take(MeshBuf b)
            {
                if (b == null) return; var v = b.v; var t = b.t; for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 p = v[t[i]], q = v[t[i + 1]], r = v[t[i + 2]]; if (p.y < Knee && q.y < Knee && r.y < Knee || p.y > Chest && q.y > Chest && r.y > Chest) continue; int x0 = At(Mathf.Min(p.x, Mathf.Min(q.x, r.x))), x1 = At(Mathf.Max(p.x, Mathf.Max(q.x, r.x))), z0 = At(Mathf.Min(p.z, Mathf.Min(q.z, r.z))), z1 = At(Mathf.Max(p.z, Mathf.Max(q.z, r.z)));
                    int id = -1; for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { int c = x + z * N; if (!want[c]) continue; if (id < 0) { if (!Cut(p, q, r, out var piece)) { x = x1; break; } piece.a += o2; piece.b += o2; piece.c += o2; piece.d += o2; id = pieces.Count; pieces.Add(piece); } (walls[c] ??= new List<int>(16)).Add(id); }
                }
            }
            for (int k = 0; k < (int)Mat.Count; k++) if ((Mat)k is not (Mat.Road or Mat.Ground or Mat.Paver or Mat.Grass or Mat.Water or Mat.Yard or Mat.Contact or Mat.Cable)) { Take(d.far[k]); Take(d.near[k]); }

            var poles = new List<Vector3>(); foreach (var k in new[] { Prop.Pole, Prop.Lamp }) if (d.props[(int)k] is List<Matrix4x4> l) foreach (var m in l) poles.Add(new Vector3(m.m03, .17f, m.m23)); foreach (var (p, r, h) in d.posts) if (h > 1.6f && h != 3) poles.Add(new Vector3(p.x, r, p.z)); var trunks = new List<Vector3>();
            var stood = new List<int>[N * N]; var kept = new List<Spot>(all.Count); var gone = new HashSet<(Prop, int)>(); var shifted = new HashSet<int>();
            string why = ""; var planted = new List<Spot>();
            bool Bad(in Spot s)
            {
                foreach (var q in poles) if ((q.x - s.c.x) * (q.x - s.c.x) + (q.z - s.c.y) * (q.z - s.c.y) < 16 && s.Hits(new Vector2(q.x, q.z), q.y)) { why = "pole"; return true; } foreach (var q in trunks) if ((q.x - s.c.x) * (q.x - s.c.x) + (q.z - s.c.y) * (q.z - s.c.y) < 16 && s.Hits(new Vector2(q.x, q.z), q.y)) { why = "tree"; return true; }
                float R = s.w + s.l; int x0 = At(s.c.x - o2.x - R), x1 = At(s.c.x - o2.x + R), z0 = At(s.c.y - o2.y - R), z1 = At(s.c.y - o2.y + R); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { int c = x + z * N; if (walls[c] is List<int> l) foreach (int i in l) if (s.Hits(pieces[i])) { why = "wall"; return true; } if (stood[c] is List<int> m) foreach (int i in m) if (s.Hits(kept[i])) { why = "object"; return true; } } why = "house";
                for (int i = 0; i < 2; i++) { float a = 9e9f, b = -9e9f; for (int k = 0; k < 4; k++) { var q = s.Corner(k) - o2; a = Mathf.Min(a, q[i]); b = Mathf.Max(b, q[i]); } if (a < 0 && b > 0 || a < S && b > S) { why = "edge"; return true; } } // the next tile knows nothing of what reaches into it
                why = "inside"; return Indoors(s.c) || !Rooted(s.p) && (Indoors(s.Corner(0)) || Indoors(s.Corner(1)) || Indoors(s.Corner(2)) || Indoors(s.Corner(3)));
            }
            float Room(in Spot s) { float g = ix.RoadGap(s.c); for (int i = 0; i < 4; i++) g = Mathf.Min(g, ix.RoadGap(s.Corner(i))); return g; }
            all.Sort((a, b) => { int k = Rooted(b.p).CompareTo(Rooted(a.p)); return k != 0 ? k : (k = (b.s.w * b.s.l).CompareTo(a.s.w * a.s.l)) != 0 ? k : (k = a.p.CompareTo(b.p)) != 0 ? k : a.i.CompareTo(b.i); });
            foreach (var (p, i, s0) in all)
            {
                var s = s0; var l = d.props[(int)p]; bool ok = !Bad(s); if (ok && !Rooted(p) && Room(s) < -.1f) { ok = false; why = "road"; } if (!ok)
                {
                    if (Checked != null) Why.AddOrUpdate(p + " " + why, 1, (_, n) => n + 1);
                    float road = Mathf.Clamp(Room(s), -.05f, .2f); for (int ring = 1; ring <= 5 && !ok; ring++) for (int a = 0; a < 8 && !ok; a++) { float u = a * Mathf.PI / 4; var t = s0; var go = (s0.f * Mathf.Cos(u) + new Vector2(s0.f.y, -s0.f.x) * Mathf.Sin(u)) * ring * .4f; t.c += go; t.at += go; if (Room(t) >= road && !Bad(t)) { s = t; ok = true; } }
                    var by = s.c - s0.c; var m = l[i]; var at = new Vector3(m.m03, m.m13, m.m23); if (shades.TryGetValue(at, out int v0)) { var c = d.Near(Mat.Contact); for (int k = 0; k < 4; k++) c.v[v0 + k] = ok ? c.v[v0 + k] + new Vector3(by.x, 0, by.y) : c.v[v0]; if (ok) shades[at + new Vector3(by.x, 0, by.y)] = v0; }
                    var wide = s0; wide.w += .12f; wide.l += .12f; for (int k = d.posts.Count - 1; k >= 0; k--) { var (q, r, h) = d.posts[k]; if (r < 0 || (Rooted(p) ? h != 3 : h > 1.6f)) continue; if (!wide.Hits(new Vector2(q.x, q.z), .01f)) continue; if (!shifted.Add(k)) continue; d.posts[k] = ok ? (q + new Vector3(by.x, 0, by.y), r, h) : (q, -1, h); }
                    if (ok) { m.m03 += by.x; m.m23 += by.y; l[i] = m; if (Checked != null) System.Threading.Interlocked.Increment(ref Moved); } else { gone.Add((p, i)); if (Checked != null) System.Threading.Interlocked.Increment(ref Gone); }
                    if (!Rooted(p)) for (int k = (int)Prop.Scooter; k < (int)Prop.Count; k++) if (Loose((Prop)k) && d.props[k] is List<Matrix4x4> up) for (int j = 0; j < up.Count; j++) if (up[j].m13 > .34f && up[j].m13 < 2 && wide.Hits(new Vector2(up[j].m03, up[j].m23), .01f)) gone.Add(((Prop)k, j)); // what lay on top of it
                }
                if (!ok) continue; if (Rooted(p)) { trunks.Add(new Vector3(s.c.x, s.w, s.c.y)); if (Checked != null) planted.Add(s); continue; }
                int id = kept.Count; kept.Add(s); float R = s.w + s.l; for (int x = At(s.c.x - o2.x - R); x <= At(s.c.x - o2.x + R); x++) for (int z = At(s.c.y - o2.y - R); z <= At(s.c.y - o2.y + R); z++) (stood[x + z * N] ??= new List<int>(8)).Add(id);
            }
            // the last few stand in something a neighbouring tile builds; the audit found and listed them
            if (Strays.TryGetValue(d.key, out var stray)) for (int k = 0; k < d.props.Length; k++) if (stray.Contains(k) && d.props[k] is List<Matrix4x4> l) for (int i = 0; i < l.Count; i++)
                    {
                        if (!stray.Contains(Mark4(k, l[i].m03, l[i].m23))) continue; gone.Add(((Prop)k, i)); if (shades.TryGetValue(new Vector3(l[i].m03, l[i].m13, l[i].m23), out int v0)) { var c = d.Near(Mat.Contact); for (int n = 1; n < 4; n++) c.v[v0 + n] = c.v[v0]; } var s = SpotOf((Prop)k, l[i]); var wide = s; wide.w += .12f; wide.l += .12f; kept.RemoveAll(q => q.p == s.p && (q.c - s.c).sqrMagnitude < 1e-4f); if (Rooted(s.p)) trunks.RemoveAll(q => (new Vector2(q.x, q.z) - s.c).sqrMagnitude < 1e-4f);
                        d.posts.RemoveAll(q => (Rooted(s.p) ? q.h == 3 : q.h <= 1.6f) && wide.Hits(new Vector2(q.Item1.x, q.Item1.z), .01f)); for (int j = (int)Prop.Scooter; j < (int)Prop.Count; j++) if (!Rooted(s.p) && Loose((Prop)j) && d.props[j] is List<Matrix4x4> up) for (int n = 0; n < up.Count; n++) if (up[n].m13 > .34f && up[n].m13 < 2 && wide.Hits(new Vector2(up[n].m03, up[n].m23), .01f)) gone.Add(((Prop)j, n));
                    }
            d.posts.RemoveAll(q => q.r < 0); if (gone.Count > 0) for (int k = 0; k < d.props.Length; k++) if (d.props[k] is List<Matrix4x4> l) { int n = 0; var now = new int[l.Count + 1]; for (int i = 0; i < l.Count; i++) { now[i] = n; if (!gone.Contains(((Prop)k, i))) l[n++] = l[i]; } now[^1] = n; for (int i = 0; i < d.stands.Count; i++) { var q = d.stands[i]; if (q.kind == 2 && q.mat == k) { q.from = now[q.from]; q.to = now[q.to]; d.stands[i] = q; } } l.RemoveRange(n, l.Count - n); if (n == 0) d.props[k] = null; }
            if (Checked != null) { poles.AddRange(trunks); foreach (var q in planted) if (trunks.Exists(t => t.x == q.c.x && t.z == q.c.y)) kept.Add(q); Checked.Add((d.key, kept, Rim(S), poles)); }
        }
        /// For the audit: what this tile draws at that height within ten metres of its edge or beyond it.
        List<Piece> Rim(float S)
        {
            var r = new List<Piece>(); for (int k = 0; k < (int)Mat.Count; k++) if ((Mat)k is not (Mat.Road or Mat.Ground or Mat.Paver or Mat.Grass or Mat.Water or Mat.Yard or Mat.Contact or Mat.Cable)) foreach (var b in new[] { d.far[k], d.near[k] }) if (b != null) for (int i = 0; i < b.t.Count; i += 3) { Vector3 p = b.v[b.t[i]], q = b.v[b.t[i + 1]], e = b.v[b.t[i + 2]]; bool Out(Vector3 z) => z.x < 10 || z.z < 10 || z.x > S - 10 || z.z > S - 10; if ((Out(p) || Out(q) || Out(e)) && Cut(p, q, e, out var c)) { var o = new Vector2(O.x, O.z); c.a += o; c.b += o; c.c += o; c.d += o; r.Add(c); } }
            return r;
        }
        readonly List<(Vector2[] p, Rect box)> houses = new List<(Vector2[], Rect)>();
        bool Indoors(Vector2 q) { foreach (var (p, box) in houses) if (box.Contains(q) && Geo.Inside(q, p)) return true; return false; }
        /// Roofs on columns, below which vehicles stand.
        static bool Shelters(Building b) => b.id == "731815889" || b.id.StartsWith(RoadId) && int.TryParse(b.id.Substring(RoadId.Length), out int i) && i >= Plots.Length && Plots2[i - Plots.Length].lv == 1 && Plots2[i - Plots.Length].H > 6;
    }
}
