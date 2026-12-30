using System;
using System.Collections.Generic;
using System.Linq;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    enum Mat { Road, Ground, Paver, Kerb, Concrete, Facade, Roof, Shutter, Metal, Paint, Sign, Water, Grass, Cable, Tank, Yard, Block, Iron, Place, Contact, Name0, Name1, Name2, Name3, Ads, Mark, Mark2, Mark3, Stone, Civic, Count }
    enum Prop { Rain, Neem, Ficus, Gulmohar, Young, Thorn, Euca, Open, Palm, Shrub, Weed, Pole, Lamp, Scooter, Bike, CoveredCar, Cart, Crate, CrateB, Trash, Cement, Box, Bench, Tyre, Lpg, Bottle, UtilityBox, PowerBox, Bin, ScooterB, BikeB, BikeC, Auto, Hatch, HatchB, Sedan, Suv, HatchC, SedanB, SuvC, Van, Fruit, Snacks, Chair, Tanks, Aircon, Cow, Shelter, Vimana, Shrine, Dome, Minaret, Steeple, Pump, Mast, Hedge, Ball, Lady, Leader, Speaker, Gandhi, Thalli, Herb, Count }

    sealed class TileData
    {
        public string key; public bool upper; public Vector3 origin; public readonly MeshBuf[] near = new MeshBuf[(int)Mat.Count], far = new MeshBuf[(int)Mat.Count];
        public readonly MeshBuf solid = new MeshBuf(); public readonly List<Matrix4x4>[] props = new List<Matrix4x4>[(int)Prop.Count]; public readonly List<(Vector3 p, float r, float h)> posts = new List<(Vector3, float, float)>();
        public const int FarCells = 2, NearCells = 4; public readonly MeshBuf[][] farCut = new MeshBuf[(int)Mat.Count][], nearCut = new MeshBuf[(int)Mat.Count][];
        public void Cut(float S) { for (int i = 0; i < (int)Mat.Count; i++) { farCut[i] = far[i]?.Split(FarCells, S); nearCut[i] = near[i]?.Split(NearCells, S); far[i]?.Free(); near[i]?.Free(); far[i] = near[i] = null; } Batch(S); }
        public readonly List<Skyline.Wall> walls = new List<Skyline.Wall>(256);
        /// Open shop fronts: where their light falls out, which way, and how wide they are.
        /// Lit heads of the lamp posts that are modelled here instead of placed as props.
        public readonly List<Vector3> heads = new List<Vector3>(); public void Head(Vector3 at, float h) { at.y = Relief.Ground(at.x, at.z) + h; heads.Add(at); }
        public readonly List<(Vector3 p, Vector3 n, float w)> shops = new List<(Vector3, Vector3, float)>();
        public readonly List<(Prop p, Matrix4x4[] m, Bounds b)> batches = new List<(Prop, Matrix4x4[], Bounds)>();
        /// Small spatial groups of objects cull well and stay under the instancing limit.
        void Batch(float S)
        {
            for (int i = 0; i < props.Length; i++)
            {
                var l = props[i]; if (l == null) continue; int grid = i <= (int)Prop.Palm ? 5 : 7;
                var cells = new Dictionary<int, List<Matrix4x4>>(); foreach (var m in l) { int k = Mathf.Clamp((int)((m.m03 - origin.x) / S * grid), 0, grid - 1) + grid * Mathf.Clamp((int)((m.m23 - origin.z) / S * grid), 0, grid - 1); if (!cells.TryGetValue(k, out var q)) cells[k] = q = new List<Matrix4x4>(); q.Add(m); }
                foreach (var q in cells.Values) for (int a = 0; a < q.Count; a += 400) { var arr = q.GetRange(a, Mathf.Min(400, q.Count - a)).ToArray(); var b = new Bounds(arr[0].GetColumn(3), Vector3.zero); float tallest = 1; foreach (var m in arr) { b.Encapsulate(m.GetColumn(3)); tallest = Mathf.Max(tallest, m.m11); } b.Expand(i <= (int)Prop.Palm ? new Vector3(12, 24, 12) * tallest : new Vector3(8, 20, 8)); batches.Add(((Prop)i, arr, b)); }
                props[i] = null;
            }
        }
        /// Pieces that do not simply lie on the ground. Mark before drawing them, Stand after it.
        public readonly List<Lifting.Part> stands = new List<Lifting.Part>();
        public int[] Mark() { const int M = (int)Mat.Count; var r = new int[2 * M + props.Length + 1]; for (int i = 0; i < M; i++) { r[i] = far[i]?.v.Count ?? 0; r[M + i] = near[i]?.v.Count ?? 0; } for (int i = 0; i < props.Length; i++) r[2 * M + i] = props[i]?.Count ?? 0; r[^1] = solid.v.Count; return r; }
        public void Stand(int[] was, float at) { var now = Mark(); const int M = (int)Mat.Count; for (int i = 0; i < now.Length; i++) if (now[i] > was[i]) stands.Add(new Lifting.Part { kind = i < M ? 0 : i < 2 * M ? 1 : i < now.Length - 1 ? 2 : 3, mat = i < 2 * M ? i % M : i - 2 * M, from = was[i], to = now[i], at = at }); }
        public MeshBuf Far(Mat m) => far[(int)m] ??= MeshBuf.New();
        public MeshBuf Near(Mat m) => near[(int)m] ??= MeshBuf.New();
        /// Hatchbacks, sedans and SUVs come in two shapes each; the place decides which one stands there.
        static Prop Shape(Prop p, Vector3 at) => p is Prop.Hatch or Prop.Sedan or Prop.Suv && (Mathf.FloorToInt(at.x * 1.7f + at.z * 2.3f) & 3) != 0 ? p == Prop.Hatch ? Prop.HatchC : p == Prop.Sedan ? Prop.SedanB : Prop.SuvC : p;
        public Func<float, float, bool> wet; // nothing but poles stands in a lake
        public void Put(Prop p, Vector3 at, float yaw, float scale = 1) { if (p is not (Prop.Pole or Prop.Lamp) && at.y < 30 && wet != null && wet(at.x, at.z)) return; (props[(int)(p = Shape(p, at))] ??= new List<Matrix4x4>()).Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * scale)); }
    }

    /// Turns one 256 m tile of map data into geometry. Runs on worker threads.
    sealed partial class TileBuilder
    {
        readonly CityIndex ix; readonly TileData d; readonly List<(Vector2[] poly, Rect box)> solids = new List<(Vector2[], Rect)>(); Rng rng; Vector3 O;
        static readonly Color32 White = new Color32(255, 255, 255, 255), Grey = new Color32(170, 168, 164, 255), Dark = new Color32(70, 70, 72, 255), Black = new Color32(24, 24, 26, 255);
        // sun-faded exterior paints common in the area
        // mostly white, cream and grey, as the streets are, with a bright house here and there
        static readonly Color32[] Paints = { C(236, 234, 228), C(228, 214, 182), C(232, 226, 214), C(206, 206, 204), C(226, 178, 118), C(204, 214, 212), C(148, 186, 182), C(238, 238, 236), C(214, 150, 118), C(232, 206, 112), C(214, 218, 224), C(146, 174, 206), C(238, 228, 206), C(176, 194, 142), C(188, 186, 182), C(236, 230, 220), C(198, 124, 108), C(224, 222, 216), C(214, 172, 186), C(238, 218, 164), C(128, 170, 166), C(182, 160, 196), C(222, 226, 226), C(196, 184, 168) };
        static readonly Color32[] Shutters = { C(60, 92, 128), C(120, 122, 124), C(70, 110, 84), C(140, 60, 48), C(150, 148, 140), C(52, 62, 84) };
        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), c.a);

        TileBuilder(CityIndex i, string key) { ix = i; d = new TileData { key = key, wet = i.Wet }; rng = new Rng(Geo.Hash(key)); }

        public static TileData Build(CityIndex ix, int tx, int tz)
        {
            string key = WorldData.TileKey(tx, tz); var b = new TileBuilder(ix, key); float S = ix.w.tileSize; b.O = b.d.origin = new Vector3(tx * S, 0, tz * S);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = WorldData.TileKey(tx + i, tz + j); foreach (var q in ix.Buildings(k)) b.Block(q); if (ix.edgesByTile.TryGetValue(k, out var near)) foreach (int e in near) foreach (var q in ix.Frontage(e)) b.Block(q); }
            if (tx is -1 or 0 && tz is -1 or 0) { b.Garden(tx == 0 && tz == 0); b.VivaGarden(tx == -1 && tz == -1); if (tx == -1 && tz == 0) b.Dishes(new Vector3(-37, 14.6f, 6.4f)); if (tx == 0 && tz == 0) { b.PublicToilet(new Vector3(43, 0, 67.4f), new Vector3(.42f, 0, .907f)); b.AcademyGate(new Vector3(29.2f, 0, 92.2f), new Vector3(.42f, 0, .907f)); } } if (tx == 0 && tz == -1) b.Corner(); b.South(); b.Pylons(); b.Meadows(); b.Kvr(); b.Alwal(); b.Loyola(); b.OldAlwal(); b.KompallyScene(); b.BowenScene(); b.Gates();
            b.Ground(S); foreach (var q in ix.w.points) if (q.kind == "bus_stop" && q.x > b.O.x - 60 && q.x < b.O.x + S + 60 && q.z > b.O.z - 60 && q.z < b.O.z + S + 60) b.Stop(q, ix.TileAt(q.x, q.z) == key);
            foreach (int q in ix.PlacesIn(b.O.x - 60, b.O.z - 60, b.O.x + S + 60, b.O.z + S + 60)) if (ix.w.places[q].sort == "fuel") b.Bunk(ix.w.places[q], ix.TileAt(ix.w.places[q].x, ix.w.places[q].z) == key);
            foreach (int q in ix.PlacesIn(b.O.x, b.O.z, b.O.x + S, b.O.z + S)) if (ix.w.places[q].sort != "fuel" && ix.Owner(q) == "" && !b.Settled(ix.w.places[q])) b.Loose(ix.w.places[q]);
            if (ix.railsByTile.TryGetValue(key, out var rl)) { var m = b.d.Mark(); foreach (int q in rl) b.Track(ix.w.rails[q]); b.Platforms(); b.d.Stand(m, Lifting.Rail); } b.Overpasses(S);
            if (ix.areasByTile.TryGetValue(key, out var al)) foreach (int a in al) b.Zone(ix.w.areas[a]);
            if (ix.edgesByTile.TryGetValue(key, out var el)) foreach (int e in el) { var g = ix.w.edges[e]; if (g.level > 0) continue; bool dive = Dives(g); var m = dive ? b.d.Mark() : null; b.Road(g); if (dive) b.d.Stand(m, Lifting.Keep); }
            if (ix.nodesByTile.TryGetValue(key, out var nl)) foreach (int n in nl) { int dives = 0; foreach (int e in ix.w.nodes[n].edges) if (Dives(ix.w.edges[e])) dives++; var m = dives > 1 ? b.d.Mark() : null; b.Junction(ix.w.nodes[n]); if (m != null) b.d.Stand(m, Lifting.Keep); }
            b.Towers(S); foreach (var q in ix.Buildings(key)) if (!b.Tank(q)) b.Stands(q); if (el != null) foreach (int e in el) foreach (var q in ix.Frontage(e)) { b.Stands(q); b.Forecourt(q); }
            b.Scrub(S); b.d.posts.RemoveAll(q => q.Item3 == 3 && q.Item1.y < 30 && ix.Wet(q.Item1.x, q.Item1.z)); b.Untangle(S); Lifting.Apply(b.d, S); b.d.Cut(S); return b.d;
        }

        void Block(Building q) { if (Landmarks.ContainsKey(q.id)) Reserve(q); var p = Poly(q.pts); Vector2 lo = p[0], hi = p[0]; foreach (var v in p) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } if (!Shelters(q) && hi.x > O.x - 50 && lo.x < O.x + ix.w.tileSize + 50 && hi.y > O.z - 50 && lo.y < O.z + ix.w.tileSize + 50) houses.Add((p, Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y))); Solid(p, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2)); }
        // buildings filed by 16 m squares, because Built is asked thousands of times for every tile
        readonly Dictionary<long, List<int>> solidCells = new Dictionary<long, List<int>>();
        void Solid(Vector2[] p, Rect box) { int k = solids.Count; solids.Add((p, box)); for (int i = Mathf.FloorToInt(box.xMin / 16); i <= Mathf.FloorToInt(box.xMax / 16); i++) for (int j = Mathf.FloorToInt(box.yMin / 16); j <= Mathf.FloorToInt(box.yMax / 16); j++) { long c = ((long)i << 32) ^ (uint)j; if (!solidCells.TryGetValue(c, out var l)) solidCells[c] = l = new List<int>(4); l.Add(k); } }
        /// Paved strip between a shop row and the footpath.
        void Forecourt(Building b)
        {
            var p = Poly(b.pts); var f = (p[1] - p[0]).normalized; var o = new Vector2(f.y, -f.x) * b.frontDist; d.Far(Mat.Paver).Panel(L(p[0] + o, .03f), L(p[0], .03f), L(p[1], .03f), L(p[1] + o, .03f), White);
        }
        static Vector2[] Poly(float[] p) { var r = new Vector2[p.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(p[i * 2], p[i * 2 + 1]); return r; }
        Vector3 L(Vector3 p) => p - O;
        Vector3 L(Vector2 p, float y = 0) => new Vector3(p.x - O.x, y, p.y - O.z);
        bool Built(Vector2 p, float margin)
        {
            if (solidCells.TryGetValue(((long)Mathf.FloorToInt(p.x / 16) << 32) ^ (uint)Mathf.FloorToInt(p.y / 16), out var here)) foreach (int k in here) { var (poly, box) = solids[k]; if (!box.Contains(p)) continue; if (Geo.Inside(p, poly)) return true; for (int i = 0; i < poly.Length; i++) if (Geo.SegDist(p, poly[i], poly[(i + 1) % poly.Length]) < margin) return true; }
            return false;
        }
        readonly List<Vector3> taken = new List<Vector3>(); // x, z, radius already used by something large
        /// Room for something of this size: clear of buildings, of other roads, and (own) of the road it belongs to, which can come back at a bend.
        bool Free(Vector3 p, float building, float road, int ignore = -1, float own = .3f) { var q = new Vector2(p.x, p.z); foreach (var t in taken) if ((t.x - q.x) * (t.x - q.x) + (t.y - q.y) * (t.y - q.y) < t.z * t.z) return false; if (building > .35f && Lifting.Slope(p.x, p.z)) return false; return ix.RoadGap(q, ignore) > road && (ignore < 0 || ix.RoadGap(q) > own) && !Built(q, building); }
        bool Clear(Vector3 a, Vector3 b, float room) {  if (ix.Corner((a.x + b.x) * .5f, (a.z + b.z) * .5f)) room = Mathf.Max(room, 1.25f); int n = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.5f)); for (int i = 0; i <= n; i++) { var q = Vector3.Lerp(a, b, (float)i / n); if (ix.RoadGap(new Vector2(q.x, q.z)) < room) return false; } return true; }
        static float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        void Ground(float S)
        {
            var g = d.Far(Mat.Ground); const int n = 4; float s = S / n;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { Vector3 a = new Vector3(i * s, -.03f, j * s); g.Panel(a, a + Vector3.forward * s, a + new Vector3(s, 0, s), a + Vector3.right * s, White); }
        }

        void Zone(Area a)
        {
            if (a.kind == "restricted") return; // military land stays plain ground on purpose
            var p = Poly(a.pts); var q = new List<Vector2>(); foreach (var v in p) q.Add(new Vector2(v.x - O.x, v.y - O.z));
            d.Far(a.kind == "water" ? Mat.Water : Mat.Grass).Poly(q, a.kind == "water" ? .0f : -.005f, White);
            if (a.kind != "park" && a.kind != "wood") return;
            Vector2 lo = p[0], hi = p[0]; foreach (var v in p) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            int count = Mathf.Min(160, (int)((hi.x - lo.x) * (hi.y - lo.y) / 110));
            for (int i = 0; i < count; i++) { var t = new Vector3(rng.Range(lo.x, hi.x), 0, rng.Range(lo.y, hi.y)); if (Geo.Inside(new Vector2(t.x, t.z), p) && Free(t, 2, 2)) Tree(t, rng.Range(.8f, 1.2f)); }
        }

        /// A roadside tree. None grows within a few metres of a statue, where it would hide it.
        void Tree(Vector3 p, float s) { float k = rng.Next(), yaw = rng.Range(0, 360); foreach (var v in Statues) if ((v.x - p.x) * (v.x - p.x) + (v.y - p.z) * (v.y - p.z) < 121) return; d.Put(k < .015f ? Prop.Palm : k < .045f ? Prop.Gulmohar : k < .13f ? Prop.Young : k < .47f ? Prop.Rain : k < .80f ? Prop.Neem : Prop.Ficus, p, yaw, s); d.posts.Add((p, .22f * s, 3)); }
        static readonly Vector2[] Statues = { new(272, 1007), new(2887, 1009), new(2967, 749), new(3975, 328) };
        void Park(Prop v, Vector3 p, float yaw, float w, float l, bool solid)
        {
            d.Put(v, p, yaw); shades[p] = d.Near(Mat.Contact).v.Count; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); var c = L(p) + Vector3.up * (p.y + .015f); Vector3 a = f * (l * .56f), b = r * (w * .62f); d.Near(Mat.Contact).Quad(c - a - b, c + a - b, c + a + b, c - a + b, Vector4.zero, new Vector4(0, 1), new Vector4(1, 1), new Vector4(1, 0), default, White);
            if (solid) for (int i = -1; i <= 1; i++) d.posts.Add((p + f * i * (l * .5f - w * .5f), w * .5f, 1.5f));
        }
        static readonly Prop[] Twos = { Prop.Scooter, Prop.Scooter, Prop.ScooterB, Prop.Bike, Prop.Bike, Prop.BikeB, Prop.BikeC }, Cars = { Prop.Hatch, Prop.HatchB, Prop.Sedan, Prop.Suv, Prop.Hatch, Prop.CoveredCar };

        /// Bus shelter on the kerb nearest to a mapped stop.
        void Stop(MapPoint q, bool own)
        {
            RoadEdge e = null; float bd = 35, at = 0; var q2 = new Vector2(q.x, q.z);
            foreach (var g in ix.Majors) { if (g.layer != 0 || g.length < 30) continue; var g0 = g.line[0]; if (Mathf.Abs(g0.x - q.x) + Mathf.Abs(g0.z - q.z) > g.length * 1.5f + 60) continue; for (int k = 1; k < g.line.Length; k++) { var a = new Vector2(g.line[k - 1].x, g.line[k - 1].z); var b = new Vector2(g.line[k].x, g.line[k].z); float dd = Geo.SegDist(q2, a, b); if (dd < bd) { bd = dd; e = g; var ab = b - a; at = g.dist[k - 1] + Mathf.Clamp01(Vector2.Dot(q2 - a, ab) / Mathf.Max(.01f, ab.sqrMagnitude)) * ab.magnitude; } } } if (e == null) return;
            for (int t = 0; t < 14; t++)
            {
                float s = at + (t % 2 == 0 ? 1 : -1) * (t + 1) / 2 * 6; if (s < e.trimA + 9 || s > e.length - e.trimB - 9) continue; RoadMath.Sample(e, s, out var p, out var dir); var r = -RoadMath.Right(dir); if (!e.oneway && Vector3.Dot(new Vector3(q.x, 0, q.z) - p, r) < 0) r = -r; var c = p + r * (e.width * .5f + 1.75f); if (!Free(c + dir * 2.6f, .9f, .75f, e.index) || !Free(c - dir * 2.6f, .9f, .75f, e.index) || !Free(c + dir * 3.1f + r * .6f, .3f, .9f, e.index) || !Free(c - dir * 3.1f + r * .6f, .3f, .9f, e.index) || !Free(c + r * .6f, .3f, .9f, e.index)) continue;
                taken.Add(new Vector3(c.x, c.z, 4.6f)); taken.Add(new Vector3(c.x - r.x * 2, c.z - r.z * 2, 3.4f)); if (!own) return; // a neighbouring tile builds it, this one only keeps clear
                c.y = .1f; d.Put(Prop.Shelter, c, Yaw(r)); var side = Vector3.Cross(Vector3.up, r); for (int k = -1; k <= 1; k++) d.posts.Add((new Vector3(c.x, 0, c.z) + side * k * 2.8f + r * .62f, .1f, 2.5f));
                var o = L(c) + Vector3.up * (2.68f) - r * 1.052f; if (Hub.Off("count")) Debug.Log($"HR STOP {q.name} at {c} facing {-r}"); Letter(o, side, 3.0f, .4f, (q.name ?? "").Contains("Suchitra") ? 0 : 1); return;
            }
        }
        /// Board from places.jpg (2 x 8 cells), base centre at o, facing away from Cross(side, up).
        void Letter(Vector3 o, Vector3 side, float w, float h, int cell)
        {
            float u = cell % 2 * .5f, v = 1 - (cell / 2 + 1) / 8f, cut = Mathf.Clamp01(1 - w / h / 4) * .125f * .5f; const float e = .002f; Vector3 a = side * w * .5f, up = Vector3.up * h; float m = Mathf.Max(0, 1 - 4 * h / w) * 0; d.Far(Mat.Place).Quad(o - a, o - a + up, o + a + up, o + a, new Vector4(u + e, v + e + cut * m), new Vector4(u + e, v + .125f - e), new Vector4(u + .5f - e, v + .125f - e), new Vector4(u + .5f - e, v + e), default, C(214, 210, 202));
        }

        /// Board from names_0..3.jpg (8 x 32 cells, 4:1), base centre at o, facing away from Cross(side, up).
        void Named(Vector3 o, Vector3 side, float w, int cell, bool frame = true)
        {
            int i = cell & 255; float u = i % 8 / 8f, v = 1 - (i / 8 + 1) / 32f; const float e = .0008f; float h = w * .25f; Vector3 a = side * w * .5f, up = Vector3.up * h; d.Far(Mat.Name0 + (cell >> 8)).Quad(o - a, o - a + up, o + a + up, o + a, new Vector4(u + e, v + e), new Vector4(u + e, v + 1 / 32f - e), new Vector4(u + .125f - e, v + 1 / 32f - e), new Vector4(u + .125f - e, v + e), default, White);
            if (frame) { var n = Vector3.Cross(side, Vector3.up); d.Near(Mat.Metal).Box(o + n * .10f - Vector3.up * .04f, side, n, w + .1f, h + .08f, .16f, Dark, true); }
        }
        /// Advertisement from ads.jpg: 0 to 23 are landscape hoardings (2:1), 24 to 39 upright projecting boards (1:4).
        void Ad(Mat _, Vector3 o, Vector3 side, float w, int i, bool near)
        {
            const float e = .001f; float u, v, du, dv, h; if (i < 24) { u = i % 4 * .25f; du = .25f; dv = .125f; v = 1 - (i / 4 + 1) * dv; h = w * .5f; } else { i -= 24; u = i / 16f; du = 1 / 16f; dv = .25f; v = 0; h = w * 4; }
            Vector3 a = side * w * .5f, up = Vector3.up * h; (near ? d.Near(Mat.Ads) : d.Far(Mat.Ads)).Quad(o - a, o - a + up, o + a + up, o + a, new Vector4(u + e, v + e), new Vector4(u + e, v + dv - e), new Vector4(u + du - e, v + dv - e), new Vector4(u + du - e, v + e), default, White);
        }

        /// A mapped place with no building beside it: a small temple, or a name board on two posts at the roadside.
        void Loose(Place q)
        {
            var at = new Vector2(q.x, q.z); var e = ix.Street(at, 0, 60, out var on, out var side); if (e == null) return; var r = Geo.V3(side); var dir = new Vector3(r.z, 0, -r.x); // seen from the road, dir runs to the right
            if (q.faith == "hindu") for (int t = 0; t < 9; t++)
                {
                    var c = Geo.V3(on) + r * (e.width * .5f + 5.2f) + dir * ((t % 2 == 0 ? 1 : -1) * (t + 1) / 2 * 4); bool ok = true; foreach (var (x, z) in new[] { (0f, 0f), (-2.2f, -2.8f), (2.2f, -2.8f), (-2.2f, 3f), (2.2f, 3f) }) ok &= Free(c + dir * x + r * z, .8f, .7f); if (!ok) continue;
                    d.Put(Prop.Shrine, c, Yaw(r)); taken.Add(new Vector3(c.x, c.z, 4.4f)); Vector3 A = L(c - dir * 2.3f - r * 3.2f), B = L(c + dir * 2.3f - r * 3.2f), C2 = L(c + dir * 2.3f + r * 3.2f), D2 = L(c - dir * 2.3f + r * 3.2f), up = Vector3.up * 3; d.solid.Panel(A, A + up, B + up, B, White); d.solid.Panel(B, B + up, C2 + up, C2, White); d.solid.Panel(C2, C2 + up, D2 + up, D2, White); d.solid.Panel(D2, D2 + up, A + up, A, White);
                    if (q.cell >= 0) Named(L(c) - r * 3.12f + Vector3.up * 3.18f, dir, 3.4f, q.cell); return;
                }
            if (q.cell < 0) return;
            for (int t = 0; t < 9; t++)
            {
                var c = Geo.V3(on) + r * (e.width * .5f + (e.Major ? 2.6f : 1.1f)) + dir * ((t % 2 == 0 ? 1 : -1) * (t + 1) / 2 * 3); if (!Free(c, 1.7f, .8f, e.index) || !Free(c + dir * 1.5f, .3f, .5f, e.index) || !Free(c - dir * 1.5f, .3f, .5f, e.index)) continue; taken.Add(new Vector3(c.x, c.z, 1.8f)); var o = L(c) + Vector3.up * 2.05f;
                foreach (int k in new[] { -1, 1 }) { d.Near(Mat.Metal).Box(L(c) + dir * k * 1.35f, dir, r, .07f, 2.9f, .07f, Dark); d.posts.Add((c + dir * k * 1.35f, .06f, 2.8f)); } Named(o - r * .06f, dir, 3.1f, q.cell, false); d.Near(Mat.Metal).Box(o - Vector3.up * .03f, dir, r, 3.2f, .84f, .08f, Dark, true); return;
            }
        }

        static readonly (string key, Color32 a, Color32 b)[] Fuels = { ("indian", C(238, 112, 28), C(18, 44, 116)), ("iocl", C(238, 112, 28), C(18, 44, 116)), ("bharat", C(250, 208, 8), C(12, 74, 150)), ("hp", C(16, 60, 140), C(206, 32, 40)), ("hindustan", C(16, 60, 140), C(206, 32, 40)), ("reliance", C(24, 60, 130), C(206, 40, 40)) };
        /// Where each bunk ended up, for the map check.
        public static readonly System.Collections.Concurrent.ConcurrentQueue<string> Bunks = new();
        /// Petrol bunk: canopy on columns in the company's colours (no logos), pumps on islands, forecourt, price post and kiosk.
        void Bunk(Place q, bool own)
        {
            if (q.name.StartsWith("Star Quality")) { if (own) Bunks.Enqueue("by hand: " + q.name); return; } /* TileBuilder.IndianOil */
            var at = new Vector2(q.x, q.z); var e = ix.Street(at, 25, 70, out var on, out var side); if (e == null) { if (own) Bunks.Enqueue($"MISSING no street: {q.name} {q.x:F0},{q.z:F0}"); return; } var r = Geo.V3(side); var dir = new Vector3(r.z, 0, -r.x); float W = 13, D = 7.5f; string who = (q.brand + " " + q.name).ToLowerInvariant(); var ca = C(196, 40, 36); var cb = C(240, 240, 236); foreach (var (k, a, b) in Fuels) if (who.Contains(k)) { ca = a; cb = b; break; }
            for (int t = 0; t < 104; t++)
            {
                // the usual canopy first, then smaller ones
                if (t >= 52) (W, D) = t < 78 ? (10, 6) : (8, 5); else if (t >= 26) D = 6;
                float back = e.width * .5f + 4.2f + D * .5f + (t % 2) * 4, along = (t % 26 / 2 % 2 == 0 ? 1 : -1) * ((t % 26 / 2 + 1) / 2) * 5; var c = Geo.V3(on) + r * back + dir * along; bool ok = true;
                for (int i = -2; i <= 2 && ok; i++) for (int j = -2; j <= 2 && ok; j++) { var p = c + dir * (i * W * .26f) + r * (j * D * .27f); var p2 = new Vector2(p.x, p.z); ok = ix.RoadGap(p2) > 1.4f && !Built(p2, .6f); } if (!ok) continue;
                var poly = new[] { (c - dir * W * .5f - r * D * .5f), (c + dir * W * .5f - r * D * .5f), (c + dir * W * .5f + r * D * .5f), (c - dir * W * .5f + r * D * .5f) }; var f2 = new Vector2[4]; Vector2 lo = Vector2.one * 1e9f, hi = -lo; for (int i = 0; i < 4; i++) { f2[i] = new Vector2(poly[i].x, poly[i].z); lo = Vector2.Min(lo, f2[i]); hi = Vector2.Max(hi, f2[i]); }
                Solid(f2, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2)); if (!own) return; /* the neighbour only keeps clear */ Bunks.Enqueue($"at {c.x:F0},{c.z:F0} faces {Mathf.Atan2(-r.x, -r.z) * Mathf.Rad2Deg:F0}: {q.name}");
                var x = L(c); var con = d.Far(Mat.Concrete); var pt = d.Far(Mat.Paint); Vector3 g0 = x - dir * (W * .5f + 1.5f) - r * (back - e.width * .5f - .1f), g1 = x + dir * (W * .5f + 1.5f) - r * (back - e.width * .5f - .1f), g2 = x + dir * (W * .5f + 1.5f) + r * (D * .5f + .6f), g3 = x - dir * (W * .5f + 1.5f) + r * (D * .5f + .6f), y = Vector3.up * .026f; bool drive = ix.RoadGap(new Vector2(c.x, c.z) - side * (back - e.width * .5f - .6f), e.index) > 1; if (!drive) { Vector3 q0 = r * (D * .5f + 1.2f); g0 = x - dir * (W * .5f + 1) - q0; g1 = x + dir * (W * .5f + 1) - q0; } d.Far(Mat.Yard).Panel(g1 + y, g2 + y, g3 + y, g0 + y, White);
                con.Box(x + Vector3.up * 4.75f, dir, r, W, .16f, D, C(236, 236, 232), true); pt.Box(x + Vector3.up * 4.62f, dir, r, W + .06f, .52f, D + .06f, ca); pt.Box(x + Vector3.up * 5.14f, dir, r, W + .06f, .26f, D + .06f, cb); con.Box(x + Vector3.up * 5.40f, dir, r, W + .1f, .05f, D + .1f, Grey);
                foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { var p = c + dir * i * W * .34f + r * j * D * .27f; con.Box(L(p), dir, r, .42f, 4.7f, .42f, C(232, 232, 228)); pt.Box(L(p), dir, r, .45f, 1.0f, .45f, ca); d.posts.Add((p, .3f, 4)); }
                for (int i = -1; i <= 1; i++) { if (i == 0 && W < 13) continue; var p = c + dir * i * (W * .34f); d.Put(Prop.Pump, p, Yaw(r)); foreach (float j in new[] { -1.2f, 0, 1.2f }) d.posts.Add((p + r * j, .62f, 1.8f)); for (int j = -1; j <= 1; j++) d.Near(Mat.Paint).Box(x + dir * i * (W * .34f) + r * j * (D * .3f) + Vector3.up * 4.60f, dir, r, 1.2f, .03f, .3f, White, true); }
                if (q.cell >= 0) Named(x - r * (D * .5f + .16f) + Vector3.up * 4.55f, dir, 5.2f, q.cell); var post = c - r * (D * .5f + 1.4f) + dir * (W * .5f + .2f); if (ix.RoadGap(new Vector2(post.x, post.z)) > 1) { pt.Box(L(post), dir, r, 1.15f, 4.4f, .28f, ca); pt.Box(L(post) + Vector3.up * 2.9f, dir, r, 1.2f, .9f, .32f, cb); for (int k = 0; k < 3; k++) d.Near(Mat.Paint).Box(L(post) + Vector3.up * (1.0f + k * .55f), dir, r, .9f, .4f, .33f, C(20, 22, 24)); d.posts.Add((post, .6f, 4)); }
                return;
            }
            if (own) Bunks.Enqueue($"MISSING no room: {q.name} {q.x:F0},{q.z:F0}");
        }

        /// Electrified railway: ballast, sleepers, rails, masts and wires. Where a road crosses, the ballast stops and the rails lie flush.
        void Track(Rail t)
        {
            var q = t.pts; float run = 0, nextMast = 12, S = ix.w.tileSize; Vector3? wire = null; var stone = C(128, 116, 104); var rust = C(116, 84, 66);
            for (int k = 2; k < q.Length; k += 2)
            {
                var a = new Vector3(q[k - 2], 0, q[k - 1]); var b = new Vector3(q[k], 0, q[k + 1]); float len = Vector3.Distance(a, b); if (len < .05f) continue; var f = (b - a) / len; var s = RoadMath.Right(f); int n = Mathf.Max(1, Mathf.RoundToInt(len / 6));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p0 = Vector3.Lerp(a, b, (float)i / n), p1 = Vector3.Lerp(a, b, (i + 1f) / n), m = (p0 + p1) * .5f; run += len / n; if (m.x < O.x || m.x >= O.x + S || m.z < O.z || m.z >= O.z + S) { wire = null; continue; }
                    bool road = false; for (int j = 0; j <= 4; j++) { var p = Vector3.Lerp(p0, p1, j / 4f); if (ix.RoadGap(new Vector2(p.x, p.z), -1, false) < 2.2f) road = true; } Vector3 A = L(p0), B = L(p1), y = Vector3.up * .26f; if (road && m.z > NalaFrom && m.z < NalaTo && Trunk(m)) { wire = null; continue; } float bank = Relief.RailBank(m.x, m.z); var sunk = road ? Relief.Cut(m.x, m.z, out _) : null; bool over = sunk != null && sunk.height == 0, bridge = road && !over && bank + (sunk != null ? -sunk.height : 0) > 2.2f; if (over) road = false; float top = road && !bridge ? .05f : .46f;
                    if (bridge) RailSpan(A, B, f, s, bank); else if (!road && bank > .3f) RailBank(p0, p1, f, s, bank, ref run);
                    if (!road) { var g = d.Far(Mat.Ground); g.Panel(A - s * 1.7f + y, B - s * 1.7f + y, B + s * 1.7f + y, A + s * 1.7f + y, stone); g.Panel(A - s * 2.6f - y * .1f, B - s * 2.6f - y * .1f, B - s * 1.7f + y, A - s * 1.7f + y, stone); g.Panel(A + s * 1.7f + y, B + s * 1.7f + y, B + s * 2.6f - y * .1f, A + s * 2.6f - y * .1f, stone); int c = Mathf.RoundToInt(len / n / .65f); for (int j = 0; j < c; j++) d.Near(Mat.Concrete).Box(Vector3.Lerp(A, B, (j + .5f) / c) + Vector3.up * .22f, s, f, 2.5f, .12f, .24f, Grey); }
                    foreach (int j in new[] { -1, 1 }) d.Far(Mat.Metal).Box((A + B) * .5f + s * j * .84f + Vector3.up * (top - .14f), s, f, .075f, .14f, len / n + .02f, rust);
                    if (t.wired && run > nextMast && !road) { var at = p0 + s * 3; if (ix.RoadGap(new Vector2(at.x, at.z), -1, false) > .5f && !Built(new Vector2(at.x, at.z), .4f)) { nextMast = run + 48; d.Put(Prop.Mast, at, Yaw(-s)); d.posts.Add((at, .2f, 6)); var tip = p0 + Vector3.up * 5.5f; if (wire is Vector3 w0) Catenary(w0, tip, s); wire = tip; } }
                }
            }
        }
        /// The highway crosses the railway on the nala bridge, so no rails show on its surface.
        bool Trunk(Vector3 p) { foreach (var e in ix.w.edges) if (e.cls == "trunk") for (int k = 1; k < e.line.Length; k++) if (Flat(p, e.line[k - 1], e.line[k]) < e.width * .5f + 3.2f) return true; return false; }
        static float Flat(Vector3 p, Vector3 a, Vector3 b) { p.y = a.y = b.y = 0; var f = b - a; return Vector3.Distance(p, a + f * Mathf.Clamp01(Vector3.Dot(p - a, f) / Mathf.Max(.001f, f.sqrMagnitude))); }
        void Catenary(Vector3 a, Vector3 b, Vector3 side)
        {
            var m = d.Near(Mat.Cable); Vector3 u = Vector3.up * .010f, z = side * .010f; void Line(Vector3 p, Vector3 q) { p = L(p); q = L(q); m.Panel(p - u, p + u, q + u, q - u, Black); m.Panel(p - z, p + z, q + z, q - z, Black); } Line(a, b);
            for (int i = 0; i < 8; i++) { float t0 = i / 8f, t1 = (i + 1) / 8f; Vector3 h(float t) => Vector3.Lerp(a, b, t) + Vector3.up * (1.3f - 3.2f * t * (1 - t)); Line(h(t0), h(t1)); if (i > 0) Line(Vector3.Lerp(a, b, t0), h(t0)); }
        }

        // ---------------------------------------------------------------- roads

        /// Roads laid not long ago: dark even asphalt, few cracks, white lines along both edges.
        /// 0 newly laid asphalt, 58 some years old and dusty, 255 old and patched.
        static byte Age(RoadEdge e, Vector3 at) => (byte)(Dusty(e, at) ? 58 : Fresh(e) ? 0 : 255);
        static bool Dusty(RoadEdge e, Vector3 at) => Kompally(e, at) || Bowen(e, at) || (e.cls == "trunk_link" || e.cls == "unclassified") && at.x < -296 && at.x > -440 && at.z > -2425 && at.z < -560 || e.name == "towards alwal" || e.name == "Alwal Road" && at.x > 1609;
        static bool Fresh(RoadEdge e) => e.name is "Suchitra Road" or "Alwal Road" or "Siddipet Road" or "towards alwal" || e.name.Contains("Karimnagar");
        static float Lift(RoadEdge e) => e.speed >= 60 ? .035f : e.speed >= 45 ? .03f : e.speed >= 40 ? .025f : e.speed >= 25 ? .018f : .012f;
        bool Crossing(RoadEdge e, bool atA) { if (!e.Major || e.length < 24) return false; int id = atA ? e.a : e.b; if (Hub.Signalled(id, e.index)) return true; var n = ix.w.nodes[id]; int m = 0; foreach (int i in n.edges) if (ix.w.edges[i].speed >= 25) m++; return m >= 3 && Bend(n); }
        /// Roads whose edges the photographs show without kerb or paving: asphalt running out into dust, with each shop's own patch of concrete or tiles in front of it. The cantonment and the roads built by hand keep theirs.
        static bool Rustic(RoadEdge e)
        {
            if (!e.Major || e.cls is not ("secondary" or "tertiary" or "secondary_link" or "tertiary_link")) return false; var m = e.line[e.line.Length / 2]; if (m.x > 1500 && m.z < -900 || m.x > 2900 && m.z > 1500 && m.z < 5200 || e.name is "Suchitra Road" or "Alwal Road" or "towards alwal" or "Nizamabad Road" or "Siddipet Road" || Mathf.Abs(m.x) < 700 && Mathf.Abs(m.z) < 700) return false;
            return Geo.Hash("edge" + (e.name.Length > 0 ? e.name + Mathf.FloorToInt(m.x / 900) + "." + Mathf.FloorToInt(m.z / 900) : Mathf.FloorToInt(m.x / 450) + "." + Mathf.FloorToInt(m.z / 450))) % 100 < 74;
        }
        bool Bend(RoadNode n) { int major = 0; foreach (int i in n.edges) if (ix.w.edges[i].Major) major++; return major >= 3; }

        void Road(RoadEdge e)
        {
            if (e.length - e.trimA - e.trimB < .3f) return;
            var m = d.Far(Mat.Road); float y = Lift(e), hw = e.width * .5f, s0 = e.trimA, s1 = e.length - e.trimB, len = s1 - s0;
            var x = new Vector4(e.oneway ? e.lanes : e.lanes * 2, e.oneway ? 1 : 0, Crossing(e, true) ? 1 : 0, Crossing(e, false) ? 1 : 0); RoadMath.Sample(e, e.length * .5f, out var mid0, out _); if (Lane(e, mid0)) x.z = .25f; bool lines = e.oneway && e.Major && Divide(e, mid0) == Divider.Lines; if (lines) x.y = .99f; var col = new Color32((byte)(e.Major ? 255 : 0), 255, (byte)(e.cls == "trunk" && e.oneway && Divide(e, mid0) == Divider.Works ? 255 : Rustic(e) ? 150 : 0), Age(e, mid0));
            var st = new List<float> { s0 }; for (int k = 1; k < e.line.Length - 1; k++) if (e.dist[k] > s0 + .2f && e.dist[k] < s1 - .2f) st.Add(e.dist[k]); st.Add(s1);
            int prev = -1;
            foreach (float s in st) { Frame(e, s, out var p, out var r); int i = m.Add(L(p - r * hw) + Vector3.up * y, Vector3.up, new Vector4(0, s - s0, e.width, len), x, col); m.Add(L(p + r * hw) + Vector3.up * y, Vector3.up, new Vector4(e.width, s - s0, e.width, len), x, col); if (prev >= 0) { m.t.Add(prev); m.t.Add(i); m.t.Add(i + 1); m.t.Add(prev); m.t.Add(i + 1); m.t.Add(prev + 1); } prev = i; }
            if (e.hump >= 0) Hump(e, y);
            if (e.speed >= 25) { Edge(e, -1); Edge(e, 1); } if (e.cls == "trunk" && e.oneway) Deck(e); if (lines) DoubleLine(e);
        }
        /// Speed breaker: a ridge of asphalt over the whole width, three in four with worn white bars, which are the zebra bars of the road shader.
        void Hump(RoadEdge e, float y)
        {
            RoadMath.Sample(e, e.hump, out var p, out var f); var r = RoadMath.Right(f); var m = d.Far(Mat.Road); float w = e.width * .5f - .12f; bool bars = Geo.Hash("bars" + e.index) % 4 != 0; var col = new Color32(0, 255, 0, (byte)(40 + Geo.Hash("tar" + e.index) % 90)); const int N = 8; int first = -1;
            for (int i = 0; i <= N; i++)
            {
                float t = 2f * i / N - 1, s = t * Relief.HumpHalf, h = Relief.Swell(s), g = (Relief.Swell(s + .02f) - Relief.Swell(s - .02f)) / .04f, along = bars ? 2.7f + t * 1.4f : 4.75f + t * .4f; var n = (Vector3.up - f * g).normalized;
                for (int k = 0; k < 4; k++) { float o = k == 0 ? -w : k == 1 ? -w + .3f : k == 2 ? w - .3f : w; int v = m.Add(L(p + f * s + r * o) + Vector3.up * (y + .006f + (k is 1 or 2 ? h : 0)), n, new Vector4(o + e.width * .5f, along, e.width, 60), new Vector4(1, 1, 1, 0), col); if (first < 0) first = v; }
                if (i > 0) for (int k = 0; k < 3; k++) { int a = first + (i - 1) * 4 + k, b = a + 4; m.t.Add(a); m.t.Add(b); m.t.Add(b + 1); m.t.Add(a); m.t.Add(b + 1); m.t.Add(a + 1); }
            }
        }

        /// Mitred centreline frame, so ribbons do not pinch at bends.
        static void Frame(RoadEdge e, float s, out Vector3 p, out Vector3 r)
        {
            RoadMath.Sample(e, Mathf.Max(0, s - .05f), out _, out var d0); RoadMath.Sample(e, Mathf.Min(e.length, s + .05f), out _, out var d1); RoadMath.Sample(e, s, out p, out _);
            var dir = (d0 + d1).normalized; r = RoadMath.Right(dir) / Mathf.Max(.6f, Vector3.Dot(dir, d0));
        }

        /// Kerb, footpath, median and everything that stands along one side. side -1 is the left of the a-to-b direction.
        void Edge(RoadEdge e, int side)
        {
            float hw = e.width * .5f; bool major = e.Major, median = major && e.oneway && side > 0, kom = Kompally(e, e.line[e.line.Length / 2]), bow = Bowen(e, e.line[e.line.Length / 2]); if (kom && median && e.cls != "trunk") return; bool trunk = e.cls == "trunk" && e.line[0].x < 2600; float step = 2; int n = Mathf.Max(1, Mathf.RoundToInt((e.length - e.trimA - e.trimB) / step)); step = (e.length - e.trimA - e.trimB) / n;
            Vector3 lp = default, lr = default; bool had = false, starts = true; float lastHalf = .5f, lastWide = 2, lastStrip = 1; float walk = median ? .55f : major ? e.speed >= 60 ? 2.2f : 1.7f : .15f, h = median ? .55f : .17f; float nextPole = 8 + rng.Next() * 10, nextTree = 4 + rng.Next() * 10, nextJunk = rng.Next() * 9, nextLamp = 14, nextBack = rng.Next() * 6; Vector3? wire = null; bool wallWas = false; int styleWas = -1; Vector3 wp = default, wr = default;
            var plot = new Rng(Geo.Hash("p" + e.index + side)); float phase = plot.Next() * 20; uint tone = (uint)(plot.Next() * 1000); bool rough = !median && major && (Lothkunta(e, e.line[e.line.Length / 2]) || DirtSides(e, e.line[e.line.Length / 2]) || kom || bow), over = major && Overbridge(e, e.line[e.line.Length / 2]), college = major && !median && College(e, e.line[e.line.Length / 2]), rustic = !median && !rough && !over && !college && Rustic(e); float wallOff = walk; bool earthen = rough && Earthen(e, e.line[e.line.Length / 2]); if (rustic) rough = true; if (rough) walk = .35f; if (!rustic) wallOff = walk; wallOff += (major ? plot.Range(3.0f, 4.6f) : plot.Range(.7f, 1.2f));
            var free = new float[n + 1]; if (!median) { for (int i = 0; i <= n; i++) { Frame(e, e.trimA + i * step, out var p, out var r); r *= side; for (float t = 1; t <= 9; t++) { var q = new Vector2(p.x + r.x * (hw + walk + t), p.z + r.z * (hw + walk + t)); if (ix.RoadGap(q, e.index) < .8f || Built(q, .1f)) break; free[i] = t; } } }
            var ease = (float[])free.Clone(); for (int i = 1; i <= n; i++) ease[i] = Mathf.Min(ease[i], ease[i - 1] + .7f); for (int i = n - 1; i >= 0; i--) ease[i] = Mathf.Min(ease[i], ease[i + 1] + .7f);
            for (int i = 0; i <= n; i++)
            {
                float s = e.trimA + i * step; Frame(e, s, out var p, out var r); r *= side; var kerb = p + r * (hw + .02f); RoadMath.Sample(e, s, out _, out var dir);
                float strip = major ? Strip(p, r, hw, e.index) : 14, half = Half(strip); var kind = median ? Divide(e, p) : default; bool works = median && kind == Divider.Works, quiet = Quiet(p), between = !median && strip > 1.6f && strip < (Peepals(p) ? 13.5f : 7.5f); float wide = between ? strip - .22f : kom && !median && strip < 1.7f ? Mathf.Max(.05f, strip - .12f) : walk; bool alley = !kom || p.z > 5440 || p.z > 925 && p.z < 2090; if (kom && !median && strip < 7.5f) wide = Mathf.Max(.05f, strip - .15f); bool island = p.x > 2868 && p.x < 2902 && p.z > 987 && p.z < 1019; if (island) { between = false; wide = .05f; } /* the island of the Indira Gandhi statue is built by hand */
                bool open = ix.RoadGap(new Vector2(kerb.x + r.x * .4f, kerb.z + r.z * .4f), e.index) > .15f || kom && trunk && !median && e.cls == "trunk" && r.x < 0 && PaleKerb(p.z) && ix.RoadGap(new Vector2(kerb.x, kerb.z), e.index) > -.35f;
                if (major)
                {
                    var o = p + r * (hw + walk); bool ok = open && !(island && median) && !Built(new Vector2(p.x + r.x * (hw + .5f), p.z + r.z * (hw + .5f)), 0);
                    if (ok && had)
                    {
                        bool stripe = ((int)(s / 1.0f) & 1) == 0; var c = median ? (((int)(s / 2) & 1) == 0 ? C(204, 158, 40) : C(38, 38, 40)) : trunk ? C(158, 152, 142) : stripe ? C(196, 192, 182) : C(62, 62, 63); var up = Vector3.up * h; float top = .16f;
                        Vector3 a = L(lp), b = L(kerb), ra = lr * top, rb = r * top; var k = d.Far(Mat.Kerb);
                        if (median && kind == Divider.Lines) { had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (median && kind == Divider.Bridge) { Parapet(a, b, false); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (rough || over) { Dust(a, b, lr, r, over ? .6f : lastWide + .1f, over ? .6f : wide + .1f, side, i, e.index, Lift(e)); if (rough && (kom || bow)) KomEdge(e, a, b, lr, r, p, dir, i, lastWide, wide); if (over) CrashRail(lp + lr * .5f, kerb + r * .5f, r, i); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (college) { Dust(a, b, lr, r, 3.2f, 3.2f, side, i, e.index, Lift(e)); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (median && Painted(e, p) && strip < 3.2f) { if (dir.x > 0) { if (p.x < 113) Bollard(p + r * (hw + strip * .5f), (uint)i * 77 + 5); else BlockRow(a, b, lr, r, lastStrip, strip, i, e.index, Lift(e), p.x > 462 && p.x < 502, true); } Vector3 ka = lr * Mathf.Max(0, lastStrip * .5f - .22f), kb = r * Mathf.Max(0, strip * .5f - .22f); d.solid.Panel(a + ka, a + ka + Vector3.up, b + kb + Vector3.up, b + kb, White); d.solid.Panel(b + kb, b + kb + Vector3.up, a + ka + Vector3.up, a + ka, White); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (median && kind == Divider.Stone && strip < 3.2f) { if (dir.z > .02f) BlockRow(a, b, lr, r, lastStrip, strip, i, e.index, Lift(e), p.z < -532, p.x < 0); Vector3 ka = lr * Mathf.Max(0, lastStrip * .5f - .22f), kb = r * Mathf.Max(0, strip * .5f - .22f); d.solid.Panel(a + ka, a + ka + Vector3.up, b + kb + Vector3.up, b + kb, White); d.solid.Panel(b + kb, b + kb + Vector3.up, a + ka + Vector3.up, a + ka, White); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (works && strip > 1) { var sand = kom ? new Color32(226, 196, 158, 0) : new Color32(255, 255, 255, 0); Vector3 y = Vector3.up * .028f, oa = lr * Mathf.Min(lastStrip * .5f, 5), ob = r * Mathf.Min(strip * .5f, 5); d.Far(Mat.Ground).Panel(b + y, b + ob + y, a + oa + y, a + y, sand); }
                        if (works) { uint hs = Geo.Hash("guard" + e.index + "." + i); if (!Guarded(p, dir.z > 0, i, hs)) { had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; } }
                        if (median && kind is (Divider.Works or Divider.Yellow or Divider.Old)) { // one row in the middle of a narrow gap, one along each side of a wide one
                            bool single = kind != Divider.Works && strip < 3.2f; if (!single || dir.z > .02f || Mathf.Abs(dir.z) <= .02f && dir.x > 0) Barrier(a, b, r, Geo.Hash("jersey" + e.index + "." + i), kind == Divider.Old || works && dir.z < 0 && p.z < 285 && p.z > -1600, single ? strip * .5f : 0, works && dir.z > 0 && p.z < 285 && !(p.z > -126 && p.z < 105) ? 26 : 1.6f); d.solid.Panel(a, a + Vector3.up, b + Vector3.up, b, White); d.solid.Panel(b, b + Vector3.up, a + Vector3.up, a, White); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (median) { if (kind == Divider.Ramp) Ramp(a, b, lr, r, lastStrip * .5f, strip * .5f, lp.z, p.z, Geo.Hash("ramp" + e.index + "." + i)); else if (kind is Divider.Blocks or Divider.Stone or Divider.Kerb or Divider.Garden or Divider.Hedge) Low(a, b, lr, r, lastHalf, half, starts, i == n, kind, i); else Planter(a, b, lr, r, lastHalf, half, starts, i == n, kind == Divider.White); starts = false; d.solid.Panel(a, a + Vector3.up, b + Vector3.up, b, White); d.solid.Panel(b, b + Vector3.up, a + Vector3.up, a, White); had = ok; lp = kerb; lr = r; lastHalf = half; lastWide = wide; lastStrip = strip; goto placed; }
                        if (side > 0) { k.Panel(b, b + up, a + up, a, c); k.Panel(b + up, b + up + rb, a + up + ra, a + up, c); } else { k.Panel(a, a + up, b + up, b, c); k.Panel(a + up, a + up + ra, b + up + rb, b + up, c); }
                        { var f = d.Far(between && Peepals(p) ? Mat.Ground : trunk ? Mat.Yard : Mat.Paver); Vector3 ow = lr * (lastWide - top), oz = r * (wide - top), y = up - Vector3.up * .005f; if (side > 0) f.Panel(b + rb + y, b + rb + oz + y, a + ra + ow + y, a + ra + y, White); else f.Panel(a + ra + y, a + ra + ow + y, b + rb + oz + y, b + rb + y, White); }
                    }
                    if (median && (kind == Divider.Stone || Painted(e, p)) && strip < 3.2f) { } else if (median && had && !ok) { if (kind is Divider.Planted or Divider.White) Cap(L(lp), lr, lastHalf, .86f, kind == Divider.White); else if (kind is Divider.Blocks or Divider.Stone or Divider.Kerb or Divider.Garden or Divider.Hedge) Cap(L(lp), lr, lastHalf, Rise(kind), false, kind != Divider.Blocks); } if (!had) starts = true; had = ok; lastStrip = strip; lp = kerb; lr = r; lastHalf = half; lastWide = wide;
                }
                placed:
                float run = i * step; int id = e.index;
                if (median) { Middle(e, i, n, s, p, r, dir, run, half, strip, kind, open && had, ref nextLamp, ref nextJunk, ref nextPole); continue; }

                if (college) { wallWas = false; continue; }
                if (over) { if (run > nextTree) { nextTree = run + rng.Range(4, 8); var q = p + r * (hw + rng.Range(4.5f, 9)); if (Free(q, 1.6f, 2, id, 3)) Tree(q, rng.Range(.8f, 1.4f)); } if (rng.Next() < .6f) d.Put(rng.Next() < .6f ? Prop.Weed : Prop.Shrub, p + r * (hw + rng.Range(1.2f, 4)), rng.Range(0, 360), rng.Range(.7f, 1.7f)); wallWas = false; continue; }
                // how far the ground is free behind the footpath, and what covers it
                float deep = free[i];
                int block = (int)((s + phase) / 21); uint hb = Geo.Hash(tone + "." + block); int cover = (int)(hb % 7); if (rough && !rustic) cover = (hb >> 9) % 3 == 0 ? 2 : 9; float most = major ? 7 : 1.2f, sa = Mathf.Min(most, i > 0 ? ease[i - 1] : 0), sb = Mathf.Min(most, ease[i]);
                if (i > 0 && Mathf.Max(sa, sb) > .9f && (major ? cover < 5 : cover < 2)) { Vector3 q0 = L(wp), q1 = L(p) + r * (hw + walk), oa = wr * sa, ob = r * sb, y = Vector3.up * .022f; var f = d.Far(cover == 1 || cover == 3 ? Mat.Paver : Mat.Yard); if (side > 0) f.Panel(q1 + y, q1 + ob + y, q0 + oa + y, q0 + y, White); else f.Panel(q0 + y, q0 + oa + y, q1 + ob + y, q1 + y, White); }
                if (!major && !quiet && cover >= 2 && i > 0) LaneSide(e, wp, p + r * (hw + walk), wr, r, ease[i - 1], ease[i], tone + (uint)block, i);
                if (trunk && e.oneway && p.z > NalaFrom && p.z < NalaTo && open && had && i > 0) { Vector3 w0 = L(wp) + wr * .1f, w1 = L(p) + r * (hw + walk + .1f); if (!(dir.z > 0 && r.x < 0)) Parapet(w0, w1, true); else PosterWall(w0, w1, p.z < -140 && Geo.Hash("poster" + i) % 6 != 0); }
                if (trunk && e.oneway && Wild(dir.z > 0, p.z)) { Thicket(p + r * (hw + walk), r, dir, id, run, ref nextBack); wallWas = false; wp = p + r * (hw + walk); wr = r; continue; }
                // boundary wall where nothing is built
                if (rough && Cantonment(e, p, r))
                {   // the army's side: wall and trees, now and then a tree or a parked goods vehicle on the verge
                    bool tight = p.z < -3000; float verge = tight ? 1.5f : 3.2f; var q0 = p + r * (hw + verge); bool can = ix.RoadGap(new Vector2(q0.x, q0.z), id) > .9f; if (can && wallWas && i > 0) CantonmentWall(e, wp + wr * (verge - walk), q0, p, r, dir, i, s, ref nextBack); if (i > 0) { Vector3 g0 = L(wp), g1 = L(p) + r * (hw + walk), y = Vector3.up * .021f; var sand = new Color32(255, 255, 255, 0); if (side > 0) d.Far(Mat.Ground).Panel(g1 + y, g1 + r * (verge - .2f) + y, g0 + wr * (verge - .2f) + y, g0 + y, sand); else d.Far(Mat.Ground).Panel(g0 + y, g0 + wr * (verge - .2f) + y, g1 + r * (verge - .2f) + y, g1 + y, sand); } if (tight) nextTree = nextJunk = run + 9;
                    wallWas = can; wp = p + r * (hw + walk); wr = r; if (run > nextPole && i < n) { var q = p + r * (hw + (tight ? .8f : 1.1f)); if (!Mouth(q) && Free(q, .3f, .42f, id, .42f)) { nextPole = run + rng.Range(28, 36); d.Put(Prop.Pole, q, Yaw(dir), 1); d.posts.Add((q, .16f, 6)); var tip = q + Vector3.up * 7.6f; if (wire is Vector3 w0) Wires(w0, tip, dir); wire = tip; } }
                    if (run > nextTree) { nextTree = run + rng.Range(26, 52); var q = p + r * (hw + 1.9f); if (Free(q, 1, 1, id, .5f)) { float k = rng.Range(1, 1.5f); d.Put(rng.Next() < .6f ? Prop.Rain : Prop.Neem, q, rng.Range(0, 360), k); d.posts.Add((q, .25f * k, 3)); d.Near(Mat.Paint).Drum(L(q) + Vector3.up * .5f, .3f * k, .7f, 10, C(214, 206, 192)); } }
                    if (run > nextJunk) { nextJunk = run + rng.Range(18, 60); if (p.z > 196 && p.z < 280) nextJunk = run + 6.4f; var z = p + r * (hw + 1.5f); if (Free(z, 1, .9f, id, .5f) && Free(z + dir * 2, .9f, .8f, id, .5f) && Free(z - dir * 2, .9f, .8f, id, .5f)) { Park(rng.Next() < .6f ? Prop.Van : rng.Next() < .5f ? Prop.Suv : Prop.Auto, z, Yaw(dir) + rng.Range(-3, 3), 1.7f, 4, true); taken.Add(new Vector3(z.x, z.z, 2.4f)); } } continue;
                }
                bool sight = Sight(p); if (sight || island) nextTree = run + 3; bool bare = Bare(p + r * hw) || BowSide(e, p) || sight && trunk; if (bare) { nextTree = Mathf.Max(nextTree, run + 3); nextJunk = Mathf.Max(nextJunk, run + 3); }
                bool wall = !bare && !(bow && p.z < -1540) && !Thorns(p, r) && !(trunk && dir.z > 0 && r.x < 0 && p.z > -395 && p.z < -205) && deep >= 9 && ix.RoadGap(new Vector2(p.x + r.x * (hw + wallOff), p.z + r.z * (hw + wallOff)), id) > 1.6f && ix.RoadGap(new Vector2(p.x + r.x * (hw + wallOff), p.z + r.z * (hw + wallOff))) > .45f; int style = quiet ? (hb / 7 % 4) switch { 0 => 1, 1 => 6, 2 => 4, _ => 8 } : (int)(hb / 7 % 9); if (!major && !quiet && hb / 63 % 10 < 3) style = 0;
                if (!major && !quiet && !bare && deep >= 7 && (!wall || style == 0) && plot.Next() < .16f) { var q = p + r * (hw + plot.Range(1.3f, 3.2f)); if (Free(q, 1, .9f, id, .6f)) { Rubble(q, dir, ref plot); taken.Add(new Vector3(q.x, q.z, 1.2f)); } }
                if (wall && wallWas && i > 0 && Clear(wp + wr * (wallOff - walk), p + r * (hw + wallOff), run < 6 || run > (n - 3) * step ? 1.25f : .4f)) Wall(e, s, step, r, wp + wr * (wallOff - walk), p + r * (hw + wallOff), style, style != styleWas, tone + (uint)block, side);
                if (wall && run > nextBack) { nextBack = run + rng.Range(3.5f, 9); var q = p + r * (hw + wallOff + rng.Range(1.6f, 6)); if (Free(q, 1.2f, 1.2f, id, .8f)) { if (!sight && rng.Next() < .62f) Tree(q, rng.Range(.8f, 1.35f)); else d.Put(Prop.Shrub, q, rng.Range(0, 360), rng.Range(1.2f, 2.2f)); } }
                if (wall && rng.Next() < .6f) d.Put(rng.Next() < .7f ? Prop.Herb : Prop.Shrub, p + r * (hw + wallOff - .28f) + dir * rng.Range(-1, 1), rng.Range(0, 360), rng.Range(.5f, 1.1f));
                if (major && deep >= 4 && cover >= 5 && rng.Next() < .7f) d.Put(rng.Next() < .6f ? Prop.Weed : Prop.Shrub, p + r * (hw + walk + rng.Range(.6f, deep - .6f)) + dir * rng.Range(-1, 1), rng.Range(0, 360), rng.Range(.4f, 1.1f));
                // weeds and wild bushes along the foot of the walls, in patches, as the lanes have them in the photographs
                if (!major && !quiet && (hb >> 13) % 10 < 7) { var g = new Rng(Geo.Hash("weeds" + e.index + "." + side + "." + i)); int m = g.Next() < .45f ? 0 : 1 + g.Int(3); float reach = Mathf.Min(walk + Mathf.Max(0, deep), 2.4f); for (int j = 0; j < m; j++) { var q = p + r * (hw + g.Range(.12f, Mathf.Max(.3f, reach))) + dir * g.Range(-1, 1); bool bush = g.Next() < .78f; float k = bush ? g.Range(.55f, 1.35f) : g.Range(.5f, 1.2f); if (Free(q, .12f + k * .18f, bush ? k * .3f : .06f, id, .05f)) d.Put(bush ? Prop.Herb : Prop.Weed, q, g.Range(0, 360), k); } }
                wallWas = wall; styleWas = style; wp = p + r * (hw + walk); wr = r;

                if (side < 0 && e.speed >= 25 && run > nextPole && i < n && !OwnPoles(e, p))
                {
                    var q = p + r * (hw + (major ? .55f : .45f)); if (!Mouth(q) && Free(q, .3f, major ? .42f : .25f, id, major ? .42f : .3f)) { nextPole = run + rng.Range(26, 34); d.Put(Prop.Pole, q, Yaw(dir), major ? 1 : .85f); d.posts.Add((q, .16f, 6)); var tip = q + Vector3.up * (major ? 7.6f : 6.5f); if (wire is Vector3 w0) Wires(w0, tip, dir); wire = tip; Drops(tip, dir); if (rng.Next() < .22f) d.Put(Prop.PowerBox, q + r * .32f + Vector3.up * 1.3f, Yaw(-r), 1); }
                    else if (run > nextPole + 24) { nextPole = run + 10; wire = null; }
                }
                if (between || trunk && dir.z > 0 && p.z > NalaFrom - 2 && p.z < NalaTo + 34) nextJunk = run + 2; if (kom && strip < 7.5f) nextJunk = Mathf.Max(nextJunk, run + 2); if (between && open) { if (alley && run > nextTree) { var q = p + r * (hw + strip * .55f); if (strip > 2 && Peepals(p) && Free(q, 1, .5f, id, .5f)) { nextTree = run + rng.Range(6.5f, 10); d.Put(Prop.Neem, q, rng.Range(0, 360), rng.Range(1.15f, 1.5f)); d.posts.Add((q, .3f, 3)); if (rng.Next() < .6f) Heap(q + dir * rng.Range(1.6f, 3), rng.Range(.7f, 1.2f), rng.Range(.25f, .5f), 40); } else if (strip > 2 && Free(q, 1.3f, .55f, id, .5f)) { nextTree = run + (kom ? rng.Range(5.5f, 15) : rng.Range(5.5f, 9)); Tree(q, kom ? rng.Range(.85f, 1.35f) : rng.Range(.7f, 1.05f)); } else nextTree = run + 2; } }
                else if (run > nextTree) { var q = p + r * (hw + (major ? walk + .3f : 1.1f) + rng.Next() * .8f); if (Free(q, 1.3f, .8f, id, .5f)) { nextTree = run + (major && BowStreet(e, p) ? rng.Range(46, 110) : earthen ? rng.Range(14, 44) : rng.Range(major ? 8 : 12, major ? 19 : 34)); Tree(q, rng.Range(major ? .95f : .65f, major ? 1.4f : 1.1f)); } else nextTree = run + 3; }
                if (rough && !rustic && !earthen && r.x < 0) nextTree = run + 3; if (quiet && nextTree > run + 12) nextTree = run + 12; if (run > nextJunk && !quiet && !island)
                {
                    nextJunk = run + rng.Range(major ? 1.6f : 3, major ? 5 : 8.5f); float off = hw + walk + rng.Range(.35f, 1.1f); var q = p + r * off; if (!Free(q, .55f, .3f, id)) continue; float roll = rng.Next(), yaw = Yaw(dir);
                    if (roll < (major ? .30f : .48f))
                    {   // scooters and motorcycles, nose to the shop, or before nearly every other house of a lane
                        q += r * (major ? .5f : .3f); int row = major ? 2 + rng.Int(6) : 1 + rng.Int(2); for (int k = 0; k < row; k++) { var z = q + dir * k * .80f; if (Free(z, .75f, .6f, id, .45f)) { Park(rng.Pick(Twos), z, Yaw(rng.Next() < .8f ? r : -r) + rng.Range(-14, 14), .5f, 1.9f, false); d.posts.Add((z, .35f, 1)); } } nextJunk += row * .8f;
                    }
                    else if (roll < (major ? .42f : .60f))
                    {   // a car or a goods van, across the forecourt or along the lane
                        bool across = major && deep >= 6 && rng.Next() < .6f; var z = p + r * (hw + walk + (across ? 2.7f : 1.15f)); var v = rng.Next() < .12f ? Prop.Van : rng.Pick(Cars); if (Free(z, 1.1f, major ? 1.2f : 1.0f, id, .9f) && Free(z + (across ? r : dir) * 1.9f, .9f, .95f, id, .9f) && Free(z - (across ? r : dir) * 1.9f, .9f, .95f, id, across ? .3f : .9f)) { Park(v, z, (across ? Yaw(rng.Next() < .6f ? r : -r) : side < 0 ? yaw : yaw + 180) + rng.Range(-4, 4), 1.7f, 4, true); taken.Add(new Vector3(z.x, z.z, across ? 1.6f : 2.4f)); nextJunk = run + (across ? 2.6f : 5); }
                    }
                    else if (roll < .50f && major)
                    {   // auto stand
                        int row = 1 + rng.Int(4); for (int k = 0; k < row; k++) { var z = p + r * (hw + walk + 1.0f) + dir * k * 3.1f; if (Free(z, 1, .9f, id, .7f) && Free(z + dir * 1.3f, .9f, .75f, id, .7f) && Free(z - dir * 1.3f, .9f, .75f, id, .7f)) { Park(Prop.Auto, z, (side < 0 ? yaw : yaw + 180) + rng.Range(-6, 6), 1.3f, 2.65f, true); taken.Add(new Vector3(z.x, z.z, 1.5f)); } } nextJunk += row * 3;
                    }
                    else if (roll < (major ? .63f : .64f))
                    {   // push cart selling fruit or snacks, with a stool or two
                        var z = p + r * (hw + walk + .75f); if (Free(z, 1.1f, .65f, id, .6f) && Free(z + dir * .9f, .8f, .65f, id, .6f) && Free(z - dir * .9f, .8f, .65f, id, .6f)) { bool snack = rng.Next() < .5f; Park(snack ? Prop.Snacks : Prop.Fruit, z, Yaw(r) + rng.Range(-8, 8), 1.1f, 1.2f, false); d.posts.Add((z + dir * .5f, .55f, 1.5f)); d.posts.Add((z - dir * .5f, .55f, 1.5f)); taken.Add(new Vector3(z.x, z.z, 1.4f)); if (snack) for (int k = 0; k < 2; k++) { var c = z + dir * (1.7f + k * .8f) + r * .2f; if (Free(c, .4f, .3f, id)) d.Put(Prop.Chair, c, rng.Range(0, 360)); } nextJunk += 3; }
                    }
                    else if (roll < .68f && major) Stall(q + r * .5f, r, dir);
                    else if (roll < .695f) { var z = p + r * (hw + walk + .9f); if (rng.Next() < .15f && Free(z, 1.2f, .8f, id, .6f)) { Park(Prop.Cow, z, yaw + (rng.Next() < .5f ? 0 : 180) + rng.Range(-16, 16), .7f, 2.2f, false); d.posts.Add((z, .5f, 1.4f)); } }
                    else if (roll < .76f) { d.Put(Prop.Trash, q, rng.Range(0, 360)); if (rng.Next() < .6f) d.Put(Prop.Trash, q + dir * .5f, rng.Range(0, 360), .8f); }
                    else if (roll < .82f) { d.Put(rng.Next() < .5f ? Prop.Crate : Prop.CrateB, q, yaw + rng.Range(-20, 20)); d.Put(Prop.Box, q + dir * .6f, rng.Range(0, 360)); } else if (roll < .85f) d.Put(Prop.Weed, q, rng.Range(0, 360)); else if (roll < .87f) d.Put(Prop.Bin, q, yaw); else if (roll < .90f) d.Put(Prop.UtilityBox, q, Yaw(-r)); else if (roll < .92f) d.Put(Prop.Cement, q, yaw); else if (roll < .94f) d.Put(Prop.Bench, q, Yaw(-r)); else if (roll < .96f) d.Put(Prop.Chair, q, rng.Range(0, 360)); else d.Put(rng.Next() < .5f ? Prop.Shrub : Prop.Weed, q, rng.Range(0, 360), rng.Range(.6f, 1.3f));
                }
            }
        }

        /// Around Suchitra Junction the photographs show open sky: no street trees except in the two gardens.
        static bool Sight(Vector3 p) => p.x > -120 && p.x < 112 && p.z > (p.x < 0 ? -206 : -84) && p.z < 106 && !(p.x > 30 && p.z > 78 && p.x < 72);
        /// Old peepal trees on the earth strip between the highway and its service road, beside and north of the TNR mall.
        static bool Peepals(Vector3 p) => p.z > 292 && p.z < 452 && p.x > 120 && p.x < 215;
        /// Two metres of roadside scrub: big trees in several rows, bushes and weeds under them.
        void Thicket(Vector3 at, Vector3 r, Vector3 dir, int id, float run, ref float next)
        {
            if (rng.Next() < .8f) d.Put(rng.Next() < .6f ? Prop.Weed : Prop.Shrub, at + r * rng.Range(.5f, 4) + dir * rng.Range(-1, 1), rng.Range(0, 360), rng.Range(.6f, 1.5f)); if (rng.Next() < .35f) d.Put(Prop.Shrub, at + r * rng.Range(3, 9) + dir * rng.Range(-1, 1), rng.Range(0, 360), rng.Range(1.6f, 2.8f)); if (rng.Next() < .02f) d.Put(Prop.Trash, at + r * rng.Range(.6f, 2), rng.Range(0, 360));
            if (run < next) return; next = run + rng.Range(3.4f, 6.4f); foreach (var (near, far, most) in new[] { (1.4f, 4.5f, 1.35f), (7f, 12f, 1.7f), (15f, 24f, 1.8f) }) { if (rng.Next() < .22f) continue; var q = at + r * rng.Range(near, far) + dir * rng.Range(-2, 2); if (Free(q, 1.6f, 1.1f, id, .9f)) Tree(q, rng.Range(.9f, most)); }
        }

        /// One step of plot boundary: painted plaster, bare block or iron sheet, with piers, coping, gates and the odd painted notice.
        void Wall(RoadEdge e, float s, float step, Vector3 r, Vector3 a, Vector3 b, int style, bool joint, uint seed, int side)
        {
            if (style == 0) return; var q = new Rng(seed); float h = q.Range(1.55f, 2.15f); var c = q.Pick(new[] { C(226, 220, 206), C(204, 196, 180), S(238, 214, 164), S(196, 210, 218), S(230, 190, 166), S(202, 216, 180), S(240, 238, 230), S(226, 208, 178), S(174, 206, 204) }); if (side < 0) (a, b) = (b, a); var A = L(a); var B = L(b); var run = B - A; float len = run.magnitude; if (len < .2f) return; var x = run / len; var z = new Vector3(-x.z, 0, x.x); if (Vector3.Dot(z, r) < 0) z = -z; var up = Vector3.up * h; var t = z * .2f; bool gate = joint && style != 3 && len > 1;
            // the street side always runs left to right as seen from the road
            if (Vector3.Dot(Vector3.Cross(Vector3.up, x), r) < 0) { (A, B) = (B, A); x = -x; } d.solid.Panel(B, B + up, A + up, A, White); d.solid.Panel(A, A + up, B + up, B, White); float u0 = s;
            if (gate)
            {   // steel gate between two capped piers
                var g = q.Pick(new[] { C(40, 44, 52), C(96, 40, 30), C(40, 74, 98), C(52, 84, 58) }); var con = d.Far(Mat.Concrete); foreach (var o in new[] { A, B }) { con.Box(o + t * .5f, x, z, .36f, h + .45f, .36f, Shade(c, .9f)); con.Box(o + t * .5f + Vector3.up * (h + .45f), x, z, .46f, .08f, .46f, Grey); } var met = d.Near(Mat.Metal); d.Far(Mat.Metal).Panel(A + Vector3.up * .12f + t * .5f, A + Vector3.up * (h * .62f) + t * .5f, B + Vector3.up * (h * .62f) + t * .5f, B + Vector3.up * .12f + t * .5f, g); for (float k = .25f; k < len - .2f; k += .14f) met.Box(A + x * k + t * .5f + Vector3.up * (h * .6f), x, z, .022f, h * .42f, .022f, g); met.Box((A + B) * .5f + t * .5f + Vector3.up * h, x, z, len, .05f, .05f, g); return;
            }
            var m = d.Far(style == 3 ? Mat.Iron : style == 2 || style == 6 ? Mat.Block : Mat.Paint); var col = style == 3 ? q.Pick(new[] { C(224, 230, 236), C(120, 170, 214), C(214, 206, 190), C(150, 196, 168) }) : style == 2 || style == 6 ? White : c; if (style == 3) up = Vector3.up * 2.3f;
            m.Panel(A, A + up, B + up, B, col, u0); if (style == 3) { m.Panel(B + t * .1f, B + up + t * .1f, A + up + t * .1f, A + t * .1f, col, u0); return; } m.Panel(B + t, B + up + t, A + up + t, A + t, col, u0); var cap = d.Far(Mat.Concrete); cap.Panel(A + up - t * .2f, A + up + t * 1.2f, B + up + t * 1.2f, B + up - t * .2f, Grey);
            var near = d.Near(Mat.Concrete); near.Box((A + B) * .5f + up + t * .5f - Vector3.up * .02f, x, z, len, .07f, .30f, Grey, true); if ((int)(s / step) % 2 == 0) near.Box(A + t * .5f, x, z, .26f, h + .04f, .30f, style == 2 || style == 6 ? Grey : Shade(c, .9f));
            if (style == 1 || style == 4) { m.Panel(A - z * .012f, A - z * .012f + Vector3.up * .38f, B - z * .012f + Vector3.up * .38f, B - z * .012f, Shade(c, .5f), u0); }
            if ((style == 4 || style == 5) && (int)(s / step) % 5 == 2 && len > 1.6f) { int id = q.Int(64) + (int)s; id %= 64; float u = id % 4 * .25f, v = 1 - (id / 4 + 1) / 16f; var o = (A + B) * .5f - z * .02f + Vector3.up * .72f; var w = x * 1.3f; var hh = Vector3.up * .66f; if ((id & 3) == 0) { Letter(o, x, 2.4f, .6f, 14); return; } d.Far(Mat.Sign).Quad(o - w, o - w + hh, o + w + hh, o + w, new Vector4(u + .002f, v + .002f), new Vector4(u + .002f, v + .0605f), new Vector4(u + .248f, v + .0605f), new Vector4(u + .248f, v + .002f), default, C(205, 200, 190)); }
            if (style == 7) for (int k = 0; k < 3; k++) { var o = Vector3.up * (h + .18f + k * .14f) + t * .5f; near.Box((A + B) * .5f + o, x, z, len, .008f, .008f, Dark); }
        }

        /// Service lines from a pole to the houses on both sides, where there is one within reach.
        void Drops(Vector3 tip, Vector3 dir)
        {
            var side = RoadMath.Right(dir); var g = new Vector3(tip.x, 0, tip.z); uint h = Geo.Hash("drop" + (int)tip.x + "." + (int)tip.z);
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { var to = (side * s + dir * (((h >> (k * 4 + s + 1)) % 9) * .16f - .6f)).normalized; for (float t = 2; t < 24; t += 1) { var p = g + to * t; if (!Built(new Vector2(p.x, p.z), .05f)) continue; Slack(tip - Vector3.up * (1.1f + .2f * k), p + Vector3.up * (3.4f + ((h >> (8 + k * 3)) % 4) * .5f), .02f + .012f * ((h >> 14) % 3)); break; } }
        }
        /// One thick black cable that hangs a little.
        void Slack(Vector3 a, Vector3 b, float sag)
        {
            var m = d.Near(Mat.Cable); float len = Vector3.Distance(a, b); var f = b - a; f.y = 0; var sd = RoadMath.Right(f.normalized) * .013f; var up = Vector3.up * .013f; Vector3 last = L(a); for (int i = 1; i <= 6; i++) { float k = i / 6f; var p = L(Vector3.Lerp(a, b, k) - Vector3.up * (sag * len * 4 * k * (1 - k))); m.Panel(last - up, last + up, p + up, p - up, Black); m.Panel(last - sd, last + sd, p + sd, p - sd, Black); last = p; }
        }
        void Wires(Vector3 a, Vector3 b, Vector3 dir)
        {
            var side = RoadMath.Right(dir); var m = d.Near(Mat.Cable); float len = Vector3.Distance(a, b);
            for (int w = 0; w < 9; w++)
            {
                float x = w < 4 ? (w - 1.5f) * .3f : (w - 5) * .05f, y = w < 4 ? 0 : -.9f - .13f * (w - 4), sag = len * (w < 4 ? .012f : w < 7 ? .022f + .008f * w : .026f + .012f * (((int)(Mathf.Abs(a.x) * 3) + w) % 3)), t = w < 4 ? .009f : w == 8 ? .030f : .017f; Vector3 last = default;
                for (int i = 0; i <= 6; i++) { float k = i / 6f; var p = L(Vector3.Lerp(a, b, k) + side * x + Vector3.up * (y - sag * 4 * k * (1 - k))); if (i > 0) { var up = Vector3.up * t; var sd = side * t; m.Panel(last - up, last + up, p + up, p - up, Black); m.Panel(last - sd, last + sd, p + sd, p - sd, Black); } last = p; }
            }
        }

        /// Fruit, tea or tiffin stall under a tarpaulin.
        void Stall(Vector3 p, Vector3 r, Vector3 dir)
        {
            if (!Free(p, 1.4f, .8f) || !Free(p + dir * 1.6f, .6f, .8f) || !Free(p - dir * 1.6f, .6f, .8f)) return; var q = L(p); var f = -r; var tarp = rng.Pick(new[] { C(36, 84, 160), C(200, 120, 30), C(40, 110, 70), C(170, 40, 36) }); var m = d.Near(Mat.Paint); d.Put(Prop.Cart, p, Yaw(f)); d.Put(Prop.Lpg, p + dir * 1.3f + r * .3f, 0); d.Put(Prop.Bottle, p + dir * 1.05f, 0); d.Put(Prop.Crate, p - dir * 1.4f, Yaw(dir));
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { d.Near(Mat.Metal).Box(q + dir * i * 1.5f + f * j * 1f, dir, f, .05f, j > 0 ? 2.15f : 2.5f, .05f, Grey); d.posts.Add((p + dir * i * 1.1f + f * j * .55f, .5f, 2)); }
            Vector3 a = q + dir * -1.7f + f * 1.25f + Vector3.up * 2.1f, b = q + dir * 1.7f + f * 1.25f + Vector3.up * 2.1f, up = -f * 2.5f + Vector3.up * .42f; m.Panel(a, a + up, b + up, b, tarp); m.Panel(b, b + up, a + up, a, tarp); m.Panel(a - Vector3.up * .3f, a, b, b - Vector3.up * .3f, tarp); m.Panel(b - Vector3.up * .3f, b, a, a - Vector3.up * .3f, tarp);
        }

        void Junction(RoadNode n)
        {
            if (n.edges.Count < 2) return; var pts = new List<Vector2>(); float y = .012f; bool major = false, fresh = true, dusty = false; int cement = 0;
            foreach (int i in n.edges)
            {
                var e = ix.w.edges[i]; bool atA = ix.w.nodes[e.a] == n; float t = atA ? e.trimA : e.length - e.trimB; Frame(e, t, out var p, out var r); var l = L(p); y = Mathf.Max(y, Lift(e)); major |= e.Major; RoadMath.Sample(e, e.length * .5f, out var mid0, out _); if (Lane(e, mid0)) cement++; if (e.Major) { bool dust = Dusty(e, p); fresh &= dust || Fresh(e); dusty |= dust; }
                pts.Add(new Vector2(l.x + r.x * e.width * .5f, l.z + r.z * e.width * .5f)); pts.Add(new Vector2(l.x - r.x * e.width * .5f, l.z - r.z * e.width * .5f));
            }
            var h = Geo.Hull(pts); if (h.Count > 2) d.Far(Mat.Road).Poly(h, y - .004f, new Color32((byte)(major ? 255 : 0), 0, 0, (byte)(major && fresh ? dusty ? 58 : 0 : 255)), new Vector4(1, 0, !major && cement * 2 >= n.edges.Count ? .25f : 0, 0));
        }

        // ---------------------------------------------------------------- buildings

        void House(Building b)
        {
            if (b.id.StartsWith(RowId)) { RowHouse(b); return; } if (b.id.StartsWith(RoadId)) { RoadHouse(b); return; } if (b.id.StartsWith(KomId)) { KomHouse(b); return; } if (b.id.StartsWith(BowId)) { BowHouse(b); return; } if (Quarters(b)) { QuarterBlock(b); return; } if (Landmarks.TryGetValue(b.id, out var own)) { own.draw(this, b); return; } if (ix.hosted.TryGetValue(b.id, out var known)) { Civic(b, known); return; }
            var p = Poly(b.pts); var r = new Rng(Geo.Hash(b.id)); float seed = r.Next(), H = b.height; int floors = Mathf.Max(1, b.levels), n = p.Length; bool ind = b.kind == "industrial"; var names = ix.Named(b); bool shop = b.kind == "commercial" || !ind && Seen.TryGetValue(b.id, out var kept) && kept.shop; string faith = ""; Place grand = null; foreach (var q in names) { if (q.sort == "worship") { if (faith == "") faith = q.faith; if (q.cell >= 0) grand ??= q; } else if (q.sort != "school" && q.sort != "public") { shop = true; if (q.sort == "big" && q.cell >= 0 && b.area > 260 || q.sort == "health" && q.cell >= 0 && b.area > 420) grand ??= q; } else if (q.cell >= 0) grand ??= q; } if (faith != "") shop = false; bool bare = !ind && r.Next() < .38f; var paint = ind ? C(176, 180, 182) : r.Pick(Paints); var trim = Shade(paint, r.Next() < .5f ? .76f : 1.1f); if (r.Next() < .4f) trim = r.Pick(Paints); if (faith != "") { bare = false; (paint, trim) = faith == "hindu" ? (C(244, 214, 150), C(190, 62, 40)) : faith == "muslim" ? (C(238, 238, 228), C(56, 128, 84)) : (C(240, 236, 224), C(120, 150, 190)); }
            // what the walls are finished with: 255 paint, 0 bare brick between concrete frames, 60 glazed tiles, 120 stone strips, 180 raw cement
            float skin = r.Next(); byte clad = faith != "" || ind ? (byte)255 : shop ? skin < .16f ? (byte)60 : skin < .30f ? (byte)120 : (byte)255 : skin < .07f && floors > 1 ? (byte)0 : skin < .13f ? (byte)180 : skin < .24f ? (byte)120 : (byte)255; paint.a = clad; bool glass = shop && b.area > 180 && floors > 1 && r.Next() < .22f;
            float style = ind ? -1 : shop && b.area > 3000 ? 3 : shop && floors > 3 && r.Next() < .4f ? 3 : r.Int(3); var sight = faith == "" && !ind && Seen.TryGetValue(b.id, out var sawn) ? sawn : null; if (sight != null) { glass = sight.face == 'g'; clad = 255; if (!glass && style > 2.5f) style = r.Int(3); paint = sight.wall; trim = sight.trim; } if (glass) style = 4; var fac = d.Far(Mat.Facade); float fh = H / floors; uint own2 = Geo.Hash("f" + b.id);
            // the lanes are colourful: a scheme of two or three paints, and a way the front is put together (Fronts.cs)
            var look = faith == "" && !ind && style < 2.5f ? Plan(b, shop, floors, Vector2.Distance(p[b.front], p[(b.front + 1) % n])) : null; if (look != null && clad == 0) look.bright = false; if (look is { bright: true }) { paint = look.wall; trim = look.trim; clad = 255; if (look.face == Build4.Frame) bare = false; } else if (look != null) { look.wall = paint; look.trim = trim; look.other = r.Next() < .5f ? White : Shade(trim, 1.2f); look.wall.a = 255; } float hall = 0; if (look is { stilts: true }) { Vector2 fa = p[b.front], fb = p[(b.front + 1) % n], ff = (fb - fa).normalized, fi = new Vector2(-ff.y, ff.x); foreach (float t in new[] { 5.4f, 4.2f, 3f }) if (Geo.Inside(fa + ff * .4f + fi * (t + .5f), p) && Geo.Inside(fb - ff * .4f + fi * (t + .5f), p) && Geo.Inside((fa + fb) * .5f + fi * (t + .5f), p)) { hall = t; break; } if (hall == 0) look.stilts = false; }
            if (look != null && look.stairs > 0) { Vector2 u = p[b.front], v = p[(b.front + 1) % n], o = (v - u).normalized; o = new Vector2(o.y, -o.x); if (Vector2.Dot(o, (u + v) * .5f - new Vector2(p.Average(q => q.x), p.Average(q => q.y))) < 0) o = -o; for (int k = 0; k <= 8 && look.stairs > 0; k++) if (ix.RoadGap(Vector2.Lerp(u, v, k / 8f) + o * Mathf.Max(look.dep, 1.15f)) < .9f) look.stairs = 0; } float base0 = shop ? .25f : .45f;
            // side walls are often left in grey cement
            var runs = new List<(Vector2 a, Vector2 c, bool front, Color32 paint)>(); int main = b.front; float wide = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i], c = p[(i + 1) % n]; float W = Vector2.Distance(a, c); if (W < .05f) continue; if (W > 2 && H > 2.6f) d.walls.Add(new Skyline.Wall { a = a, b = c, top = H }); var o = new Vector2(a.y - c.y, c.x - a.x) / -W; var mid = (a + c) * .5f; bool street = i == b.front || !ind && W > 4 && ix.RoadGap(mid + o) < 11 && !Built(mid + o * 2.5f, 0); if (street && W > wide + (i == b.front ? -6 : 6)) { wide = W; main = i; }
                int cut = !ind && grand?.sort != "big" && W > 21 ? Mathf.RoundToInt(W / 13) : 1; for (int k = 0; k < cut; k++) runs.Add((Vector2.Lerp(a, c, (float)k / cut), Vector2.Lerp(a, c, (k + 1f) / cut), street, cut == 1 || look is { bright: true } && b.kind == "apartment" ? paint : k % 2 == 0 ? Shade(paint, r.Range(.92f, 1.04f)) : r.Pick(Paints)));
            }
            // each named shop goes to the street wall, and there to the bay, nearest to where it is mapped
            List<(Vector2 at, Place q)>[] signs = null; foreach (var q in names) { if (q.cell < 0 || q == grand && b.area > 420) continue; int best = -1; float bd = 1e9f; var at = new Vector2(q.x, q.z); for (int i = 0; i < runs.Count; i++) { if (!runs[i].front || Vector2.Distance(runs[i].a, runs[i].c) < 2) continue; float g = Geo.SegDist(at, runs[i].a, runs[i].c); if (g < bd) { bd = g; best = i; } } if (best >= 0) ((signs ??= new List<(Vector2, Place)>[runs.Count])[best] ??= new List<(Vector2, Place)>()).Add((at, q)); }
            for (int i = 0; i < runs.Count; i++)
            {
                var (a, c, front, tint) = runs[i]; float W = Vector2.Distance(a, c); var dir = new Vector3(c.x - a.x, 0, c.y - a.y) / W; var nrm = new Vector3(dir.z, 0, -dir.x); Vector3 A = L(a), B = L(c), up = Vector3.up * H; var wall = bare && !front ? C(166, 160, 150) : tint; if (clad is 60 or 120 && !front) wall.a = 255; if (W > 9 && runs.Count > n) d.Far(Mat.Concrete).Box(A + nrm * .04f, dir, nrm, .26f, H + .95f, .2f, trim); int bays = W < 1.9f ? 0 : Mathf.Max(1, Mathf.RoundToInt(W / Mathf.Lerp(2.7f, 3.7f, seed)));
                bool dressed = look is { bright: true } && wall.a == 255 && !(bare && !front) && bays > 0, open = hall > 0 && i == b.front && runs.Count == n; var x = new Vector4(seed + i * .13f + (dressed ? 64 * look.pattern : 0), bays == 0 ? -1 : dressed ? style + 16 * (1 + Pack(look.trim)) : style, W, H); float g = front && shop || open ? fh : 0;
                fac.Quad(A + Vector3.up * g, A + up, B + up, B + Vector3.up * g, new Vector4(0, g, bays, floors), new Vector4(0, H, bays, floors), new Vector4(W, H, bays, floors), new Vector4(W, g, bays, floors), x, wall);
                d.solid.Panel(A, A + up, B + up, B, White); if (open) Stilts(look, A, dir, nrm, W, fh, hall, own2); bool veranda = front && bays > 0 && !glass && Veranda(look, A, dir, nrm, W, H, fh, floors, shop, own2 + (uint)i); if (i == b.front && look != null && look.stairs > 0 && runs.Count == n) Stairs(look, A, dir, nrm, W, fh);
                // parapet, both faces and coping
                float ph = ind ? .3f : .95f; Vector3 P = Vector3.up * ph, inn = -nrm * .15f; var xp = new Vector4(seed, -1, W, H + ph); fac.Quad(A + up, A + up + P, B + up + P, B + up, new Vector4(0, H), new Vector4(0, H + ph), new Vector4(W, H + ph), new Vector4(W, H), xp, trim); fac.Quad(B + up + inn, B + up + P + inn, A + up + P + inn, A + up + inn, new Vector4(0, H), new Vector4(0, H + ph), new Vector4(W, H + ph), new Vector4(W, H), xp, trim); d.Far(Mat.Concrete).Panel(A + up + P, A + up + P + inn, B + up + P + inn, B + up + P, Grey);
                if (front && shop) Shops(A, dir, nrm, W, fh, ref r, tint, signs?[i], a, floors);
                if (front && shop && W > 7.5f && floors is 2 or 3 && front && r.Next() < .3f) Hoarding(A + dir * W * .5f + up - nrm * .5f, dir, nrm, Mathf.Min(W - .6f, 9), r.Int(24));
                if (bays > 0 && !ind && style < 2.5f && !glass) Trim(A, dir, nrm, W, H, fh, bays, floors, front, floors > 6, shop || open, seed + i * .13f, trim, ref r, veranda, look is { stairs: > 0 } && i == b.front ? look.stairs : 0);
            }
            if (grand != null)
            {   // the name of a mall, hospital, school or temple, large, on the main front
                Vector2 a = p[main], c = p[(main + 1) % n]; float W = Vector2.Distance(a, c); if (W > 2.5f)
                {
                    var dir = new Vector3(c.x - a.x, 0, c.y - a.y) / W; var nrm = new Vector3(dir.z, 0, -dir.x); float bw = Mathf.Min(W * .86f, grand.sort == "big" && b.area > 1200 ? 18 : b.area > 500 ? 11 : 7), bh = bw / 4, by = floors > 1 ? Mathf.Clamp(H - bh - .3f, fh + .2f, H * .8f) : H + .2f; var o = L(a) + dir * W * .5f + Vector3.up * by; bool relief = !shop && floors > 1;
                    d.Near(Mat.Metal).Box(o + nrm * (relief ? 1.42f : 1.32f) - Vector3.up * .05f, dir, nrm, bw + .12f, bh + .1f, .16f, Dark, true); Named(o + nrm * (relief ? 1.51f : 1.41f), dir, bw, grand.cell, false); if (Hub.Off("count")) Debug.Log($"HR BOARD {grand.name} at {o + O} facing {nrm} width {bw}");
                }
            }
            var roof = new List<Vector2>(n); foreach (var q in p) roof.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Roof).Poly(roof, H + .02f, ind ? C(150, 156, 160) : Grey);
            if (faith == "" || !Tower(p, b, H, faith)) { if (!ind) RoofTop(p, b, H, paint, ref r); }
            Plot(p, b.area > 900 ? 4.5f : 2.6f); if (b.kind == "house" && b.area > 45 && !shop && b.frontDist > 1.8f && hall == 0) Compound(p, b, ref r, look is { bright: true } ? look.pale ? look.other : look.wall : trim, look);
        }

        /// Tower, dome or belfry on the roof of a mapped place of worship.
        bool Tower(Vector2[] p, Building b, float H, string faith)
        {
            var c = new Vector2(b.x, b.z); if (!Geo.Inside(c, p)) return false; var f = (p[(b.front + 1) % p.Length] - p[b.front]).normalized; var o = new Vector2(f.y, -f.x); float room = 99; for (int i = 0; i < p.Length; i++) room = Mathf.Min(room, Geo.SegDist(c, p[i], p[(i + 1) % p.Length])); if (room < 1.2f) return false; float yaw = Yaw(Geo.V3(-o));
            if (faith == "hindu" || faith == "sikh") { float k = Mathf.Clamp(room / 1.9f, .7f, 1.9f); d.Put(faith == "sikh" ? Prop.Dome : Prop.Vimana, new Vector3(c.x, H, c.y), yaw, k); return true; }
            if (faith == "christian") { var q = c; for (float t = 0; t < 30 && Geo.Inside(q + o * 1.9f, p); t += .5f) q += o * .5f; d.Put(Prop.Steeple, new Vector3(q.x, H, q.y), yaw, Mathf.Clamp(room / 2.4f, .7f, 1.2f)); return true; }
            if (faith != "muslim") return false; d.Put(Prop.Dome, new Vector3(c.x, H, c.y), yaw, Mathf.Clamp(room / 2.6f, .6f, 1.7f)); Vector2 a = p[b.front], z = p[(b.front + 1) % p.Length]; float W = Vector2.Distance(a, z), s = Mathf.Clamp(W / 9, .7f, 1.25f); if (W > 4) foreach (var q in new[] { a + f * .8f * s - o * .8f * s, z - f * .8f * s - o * .8f * s }) if (Geo.Inside(q, p)) d.Put(Prop.Minaret, new Vector3(q.x, H, q.y), yaw, s); return true;
        }

        /// Roof hoarding on an angle-iron frame.
        void Hoarding(Vector3 o, Vector3 dir, Vector3 nrm, float w, int id)
        {
            var met = d.Far(Mat.Metal); w = Mathf.Min(w, 7.6f); float h = w * .5f; o += Vector3.up * 1.0f; var rust = C(120, 96, 82); for (int k = 0; k <= 4; k++) { var q = o + dir * (k * .25f - .5f) * (w - .2f); met.Box(q - nrm * .12f - Vector3.up, dir, nrm, .07f, h + 1.05f, .07f, rust); met.Box(q - nrm * 1.3f - Vector3.up, dir, nrm, .05f, .5f, .05f, rust); var a = q - nrm * 1.3f - Vector3.up * .6f; var b = q - nrm * .14f + Vector3.up * h * .7f; met.Panel(a, a + Vector3.up * .07f, b + Vector3.up * .07f, b, rust); met.Panel(b, b + Vector3.up * .07f, a + Vector3.up * .07f, a, rust); }
            foreach (float y in new[] { .1f, .5f, .9f }) met.Box(o - nrm * .07f + Vector3.up * h * y, dir, nrm, w, .05f, .05f, rust); met.Panel(o + dir * w * .5f - nrm * .03f, o + dir * w * .5f + Vector3.up * h - nrm * .03f, o - dir * w * .5f + Vector3.up * h - nrm * .03f, o - dir * w * .5f - nrm * .03f, C(150, 150, 148));
            Ad(Mat.Ads, o, dir, w, id, false);
        }

        /// Sunshades, balconies, air conditioners and pipes: the relief that makes a wall read as Hyderabad.
        void Trim(Vector3 A, Vector3 dir, Vector3 nrm, float W, float H, float fh, int bays, int floors, bool front, bool tower, bool shop, float seed, Color32 trim, ref Rng r, bool veranda = false, int stairs = 0)
        {
            float bw = W / bays; var con = d.Near(Mat.Paint); var met = d.Near(Mat.Metal); bool balc = front && floors > 1 && W > 4.2f && r.Next() < .9f; int b0 = balc ? r.Int(Mathf.Max(1, bays - 1)) : -1, b1 = balc ? Mathf.Min(bays - 1, b0 + 1 + r.Int(3)) : -2; float dep = r.Range(.9f, 1.3f); bool solidRail = r.Next() < .35f; if (tower || veranda) balc = false;
            for (int f = 0; f < floors; f++)
            {
                float y = f * fh; if (front && shop && f == 0) continue;
                if (balc && f > 0)
                {
                    float x0 = b0 * bw + .1f, x1 = (b1 + 1) * bw - .1f, w = x1 - x0; var c = A + dir * (x0 + w * .5f) + nrm * dep * .5f + Vector3.up * (y - .12f); con.Box(c, dir, nrm, w, .14f, dep, trim, true); var rail = A + dir * x0 + nrm * (dep - .05f) + Vector3.up * y;
                    if (solidRail) { con.Box(c + nrm * (dep * .5f - .05f) + Vector3.up * .14f, dir, nrm, w, .9f, .09f, trim); foreach (int s in new[] { -1, 1 }) con.Box(c + dir * s * (w * .5f - .05f) + Vector3.up * .14f, dir, nrm, .09f, .9f, dep - .1f, trim); }
                    else { for (float q = 0; q <= w + .01f; q += .16f) met.Box(rail + dir * Mathf.Min(q, w), dir, nrm, .018f, .95f, .018f, Dark); met.Box(rail + dir * w * .5f + Vector3.up * .95f, dir, nrm, w, .05f, .05f, Dark); foreach (float q in new[] { 0f, w }) for (float z = 0; z < dep; z += .2f) met.Box(rail + dir * q - nrm * z, dir, nrm, .018f, .95f, .018f, Dark); }
                    if (r.Next() < .4f) { var cl = d.Near(Mat.Paint); for (int k = 0; k < 4; k++) { var q = rail + dir * r.Range(.3f, w - .5f) + Vector3.up * .97f + nrm * .035f; cl.Panel(q - Vector3.up * r.Range(.5f, .8f), q, q + dir * .42f, q + dir * .42f - Vector3.up * .6f, r.Pick(Paints)); } }
                }
                for (int k = 0; k < bays; k++)
                {
                    if (balc && f > 0 && k >= b0 && k <= b1) continue; var c = A + dir * ((k + .5f) * bw) + Vector3.up * y;
                    if (tower && f > 0 && k % 3 == 1) { var s = c + nrm * .7f - Vector3.up * .12f; con.Box(s, dir, nrm, bw * .94f, .14f, 1.4f, White, true); con.Box(s + nrm * .66f, dir, nrm, bw * .94f, .75f, .07f, trim); met.Box(s + nrm * .66f + Vector3.up * 1.12f, dir, nrm, bw * .94f, .05f, .05f, Dark); foreach (int q in new[] { -1, 1 }) con.Box(s + dir * q * bw * .45f, dir, nrm, .1f, fh, 1.34f, White); continue; } float ww = Mathf.Min(bw * .56f, Mathf.Lerp(1.1f, 1.75f, Mathf.Repeat(seed * 7.7f, 1))), top = Mathf.Min(fh - .55f, 2.22f);
                    con.Box(c + nrm * .24f + Vector3.up * (top + .1f), dir, nrm, ww + .35f, .07f, .48f, trim, true); if (r.Next() < (front ? .2f : .1f)) { var ac = c + O + dir * (bw * .36f) + nrm * .2f + Vector3.up * .3f; d.Put(Prop.Aircon, ac, Yaw(-nrm)); }
                }
            }
            if (front && !shop && !tower)
            {   // dado band, front door with step, canopy and frame
                if (Mathf.Repeat(seed * 3.3f, 1) > .5f) { float dh = Mathf.Repeat(seed * 5.7f, 1) < .5f ? .45f : .8f; d.Far(Mat.Paint).Panel(A + nrm * .015f, A + nrm * .015f + Vector3.up * dh, A + dir * W + nrm * .015f + Vector3.up * dh, A + dir * W + nrm * .015f, Color32.Lerp(trim, C(130, 122, 112), .3f)); } float dx = bw * (.5f + r.Int(bays)) + (bays > 1 ? bw * .5f : bw * .32f); dx = Mathf.Clamp(dx, .8f, W - .8f); if (stairs > 0) dx = stairs == 1 ? W - 1 : 1; var o = A + dir * dx; var wood = r.Pick(new[] { C(92, 54, 32), C(66, 40, 26), C(44, 70, 92), C(60, 84, 60) }); d.Near(Mat.Paint).Box(o + nrm * .03f + Vector3.up * .3f, dir, nrm, .98f, 2.08f, .05f, wood); con.Box(o + nrm * .05f + Vector3.up * .3f, dir, nrm, 1.18f, 2.2f, .06f, Shade(trim, 1.05f)); d.Near(Mat.Paint).Box(o + nrm * .09f + Vector3.up * .3f, dir, nrm, .92f, 2.02f, .05f, wood); for (int k = 0; k < 2; k++) d.Near(Mat.Paint).Box(o + nrm * .118f + Vector3.up * (.45f + k * .95f), dir, nrm, .66f, .75f, .02f, Shade(wood, 1.25f)); con.Box(o + nrm * .35f, dir, nrm, 1.5f, .15f, .7f, Grey); con.Box(o + nrm * .22f + Vector3.up * .15f, dir, nrm, 1.3f, .15f, .44f, Grey); con.Box(o + nrm * .45f + Vector3.up * 2.62f, dir, nrm, 1.9f, .09f, .9f, trim, true);
            }
            if (W > 4 && r.Next() < .6f) { var q = A + dir * .25f + nrm * .07f; met.Box(q, dir, nrm, .1f, H, .1f, r.Next() < .5f ? Grey : C(150, 90, 60)); }
        }

        int lastSign = -1;
        void Shops(Vector3 A, Vector3 dir, Vector3 nrm, float W, float fh, ref Rng r, Color32 paint, List<(Vector2 at, Place q)> names, Vector2 corner, int floors)
        {
            var up = r; int upper = -9; int n = Mathf.Max(1, Mathf.RoundToInt(W / 3.6f)); float w = W / n, sh = Mathf.Min(2.55f, fh - .75f); var con = d.Far(Mat.Concrete); var sign = d.Far(Mat.Sign); paint.a = 255; Place[] mine = null; var flat = new Vector2(dir.x, dir.z); if (names != null) { mine = new Place[n]; foreach (var (at, q) in names) { int k = Mathf.Clamp((int)(Vector2.Dot(at - corner, flat) / w), 0, n - 1); for (int t = 0; t < n; t++) { int j = (k + t) % n; if (mine[j] == null) { mine[j] = q; break; } } } }
            con.Panel(A, A + Vector3.up * .18f, A + dir * W + Vector3.up * .18f, A + dir * W, Grey); con.Panel(A + Vector3.up * sh, A + Vector3.up * fh, A + dir * W + Vector3.up * fh, A + dir * W + Vector3.up * sh, paint);
            d.Near(Mat.Concrete).Box(A + dir * W * .5f + nrm * .55f + Vector3.up * (fh - .12f), dir, nrm, W, .1f, 1.1f, Grey, true);
            for (int i = 0; i < n; i++)
            {
                var a = A + dir * i * w; con.Box(a + dir * .12f - nrm * .1f, dir, nrm, .24f, sh, .3f, paint); con.Box(a + dir * (w - .12f) - nrm * .1f, dir, nrm, .24f, sh, .3f, paint); float x0 = .24f, x1 = w - .24f; bool open = r.Next() < .62f || mine?[i] != null; Vector3 y0 = Vector3.up * .18f, y1 = Vector3.up * sh, back = -nrm * (open ? 1.6f : .16f); Vector3 l = a + dir * x0, q = a + dir * x1;
                if (!open) d.Far(Mat.Shutter).Panel(l + y0 + back, l + y1 + back, q + y1 + back, q + y0 + back, r.Pick(Shutters));
                else
                {   // open front with stocked shelves, lit from inside
                    { var at = a + O + dir * w * .5f; at.y = Relief.Ground(at.x, at.z) + 2.35f; d.shops.Add((at + nrm * .25f, nrm, w)); }
                    var pt = d.Far(Mat.Paint); var wall = Shade(r.Pick(Paints), .55f); pt.Panel(l + y0 + back, l + y1 + back, q + y1 + back, q + y0 + back, wall); pt.Panel(l + y0, l + y1, l + y1 + back, l + y0 + back, Shade(wall, .7f)); pt.Panel(q + y0 + back, q + y1 + back, q + y1, q + y0, Shade(wall, .7f)); con.Panel(l + y0, l + y0 + back, q + y0 + back, q + y0, Grey); pt.Panel(l + y1 + back, l + y1, q + y1, q + y1 + back, Shade(wall, .8f));
                    var nr = d.Near(Mat.Paint); for (int s = 0; s < 4; s++) { float y = .45f + s * .5f; for (float x = .1f; x < x1 - x0 - .3f; x += r.Range(.16f, .34f)) nr.Box(l + dir * (x + .1f) + back + nrm * .2f + Vector3.up * y, dir, nrm, r.Range(.1f, .24f), r.Range(.16f, .38f), .2f, Shade(r.Pick(Paints), r.Range(.4f, 1.05f))); nr.Box(l + dir * (x1 - x0) * .5f + back + nrm * .2f + Vector3.up * (y - .04f), dir, nrm, x1 - x0, .03f, .32f, Dark); }
                    if (r.Next() < .6f) nr.Box(l + dir * (x1 - x0) * .5f - nrm * .35f + y0, dir, nrm, (x1 - x0) * .8f, .95f, .45f, r.Pick(Shutters));
                }
                if (mine?[i] != null)
                {   // the real name of what is mapped here
                    bool room = (i == 0 || mine[i - 1] == null) && (i == n - 1 || mine[i + 1] == null) && n > 1; float hS = Mathf.Min(floors > 1 ? 1.15f : .95f, fh - sh + (floors > 1 ? .25f : 0)), wS = Mathf.Min(room ? w * 1.35f : w - .08f, hS * 4), at = Mathf.Clamp((i + .5f) * w, wS * .5f, W - wS * .5f); Named(A + dir * at + nrm * 1.16f + Vector3.up * (sh + .1f), dir, wS, mine[i].cell); r.Next(); r.Next(); }
                else if (r.Next() < (names != null ? .4f : .9f)) // next to real names, fewer invented ones
                {   // sign atlas: 4 columns x 16 rows
                    int id = r.Int(64); if (id == lastSign) id = (id + 7) % 64; lastSign = id; float u = (id % 4) * .25f, v = 1 - (id / 4 + 1) / 16f, hS = Mathf.Min(.95f, fh - sh - .02f), wS = Mathf.Min(w - .1f, hS * 4.2f); var c = a + dir * w * .5f + nrm * .16f + Vector3.up * (sh + .02f); Vector3 hl = dir * wS * .5f, hy = Vector3.up * hS; const float e = .002f;
                    sign.Quad(c - hl, c - hl + hy, c + hl + hy, c + hl, new Vector4(u + e, v + e), new Vector4(u + e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + e), default, White); d.Near(Mat.Metal).Box(c - nrm * .09f, dir, nrm, wS + .06f, hS, .14f, Dark, true);
                }
                if (r.Next() < (names != null ? .06f : .22f)) { var b = a + dir * .12f + nrm * .62f + Vector3.up * (floors > 1 ? fh + .25f : 2.35f); int k = 24 + r.Int(16); float bw = floors > 1 ? .62f : .24f; if (floors > 1) { d.Near(Mat.Metal).Box(b - Vector3.up * .02f, nrm, dir, bw + .05f, bw * 4 + .04f, .05f, Dark, true); Ad(Mat.Ads, b + dir * .03f, -nrm, bw, k, true); Ad(Mat.Ads, b - dir * .03f, nrm, bw, k, true); d.Near(Mat.Metal).Box(b - nrm * .3f + Vector3.up * bw * 3.4f, nrm, dir, .6f, .04f, .04f, Dark); d.Near(Mat.Metal).Box(b - nrm * .3f + Vector3.up * bw * .5f, nrm, dir, .6f, .04f, .04f, Dark); } }
                if (floors > 1 && names == null && i > upper && up.Next() < .36f)
                {   // boards standing on the ledge over the shops and tied to the first-floor rail, as on every shopping street here
                    bool wide = i < n - 1 && up.Next() < .4f, tall = up.Next() < .35f; float wB = Mathf.Min((wide ? 2 : 1) * w - .5f, tall ? 2.5f : 4.6f), hB = tall ? wB * .5f : wB * .25f; upper = i + (wide ? 1 : 0); var c = a + dir * (wide ? w : w * .5f) + nrm * 1.13f + Vector3.up * (fh + up.Range(-.04f, .22f)); int id = up.Int(64);
                    if (tall) Ad(Mat.Ads, c, dir, wB, up.Int(24), false); else { float u = id % 4 * .25f, v = 1 - (id / 4 + 1) / 16f; const float e = .002f; Vector3 hl = dir * wB * .5f, hy = Vector3.up * hB; sign.Quad(c - hl, c - hl + hy, c + hl + hy, c + hl, new Vector4(u + e, v + e), new Vector4(u + e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + e), default, White); }
                    d.Far(Mat.Metal).Box(c - nrm * .07f - Vector3.up * .03f, dir, nrm, wB + .07f, hB + .06f, .1f, Dark, true); for (int k = -1; k < 2; k += 2) d.Near(Mat.Metal).Box(c + dir * k * wB * .36f - nrm * .5f + Vector3.up * hB * .8f, dir, nrm, .035f, .035f, .85f, Dark);
                }
                if (floors > 2 && r.Next() < (names != null ? .04f : .16f)) Ad(Mat.Ads, a + dir * w * .5f + nrm * .03f + Vector3.up * (fh * 1.9f), dir, Mathf.Min(w - .3f, 3), r.Int(24), false);
                if (open && r.Next() < .35f) for (int k = 0; k < 1 + r.Int(3); k++) d.Put(Prop.Chair, a + O + dir * (w * .3f + k * .75f) + nrm * r.Range(.6f, 1.0f), Yaw(nrm) + r.Range(-40, 40)); if (open && r.Next() < .4f) d.Put(r.Next() < .5f ? Prop.Crate : Prop.CrateB, a + O + dir * w * .85f + nrm * .5f, r.Range(0, 360));
            }
        }

        void RoofTop(Vector2[] p, Building b, float H, Color32 paint, ref Rng r)
        {
            var c = new Vector2(b.x, b.z); if (b.area < 30 || !Geo.Inside(c, p)) return; var f = (p[(b.front + 1) % p.Length] - p[b.front]).normalized; Vector3 dir = Geo.V3(f), nrm = new Vector3(dir.z, 0, -dir.x); bool Fits(Vector2 q, float m) { if (!Geo.Inside(q, p)) return false; for (int i = 0; i < p.Length; i++) if (Geo.SegDist(q, p[i], p[(i + 1) % p.Length]) < m) return false; return true; }
            float s = Mathf.Sqrt(b.area) * .22f; var hut = c - new Vector2(nrm.x, nrm.z) * s; if (b.levels > 1 && Fits(hut, 1.7f)) { d.Far(Mat.Concrete).Box(L(hut, H), dir, nrm, 2.6f, 2.4f, 3, paint); d.Far(Mat.Concrete).Box(L(hut, H + 2.4f), dir, nrm, 3, .12f, 3.4f, Grey, true); d.Near(Mat.Paint).Box(L(hut, H) + nrm * 1.5f, dir, nrm, .85f, 2, .04f, C(92, 60, 40)); }
            int tanks = b.area > 300 ? 3 : 1 + r.Int(2); for (int i = 0; i < tanks; i++) { var q = c + f * (s * 1.1f + i * 1.5f) + new Vector2(nrm.x, nrm.z) * r.Range(-s, s) * .6f; if (!Fits(q, 1)) continue; float tall = r.Range(.5f, 1.8f); if (b.area > 110 && i == 0 && Fits(q, 2)) { d.Far(Mat.Concrete).Box(L(q, H), dir, nrm, 3.9f, tall * .5f, 1.4f, Grey); d.Put(Prop.Tanks, new Vector3(q.x, H + tall * .5f, q.y), Yaw(nrm)); break; } d.Far(Mat.Concrete).Box(L(q, H), dir, nrm, 1.3f, tall, 1.3f, Grey); d.Far(Mat.Tank).Drum(L(q, H + tall), .56f, 1.15f, 14, r.Next() < .8f ? C(26, 26, 28) : C(214, 206, 180)); }
            { uint z = Geo.Hash("shed" + b.id) % 100; if (z < 26 && b.area > 70 && b.levels > 1) { var at = c + f * s * (z % 2 == 0 ? -1.1f : 1.0f) - new Vector2(nrm.x, nrm.z) * s * .5f; float sw = Mathf.Min(6, s * 1.5f), sl = Mathf.Min(5, s * 1.3f); if (Fits(at, sw * .5f + .2f)) Shed(L(at, 0), dir, nrm, H, sw, sl, z < 7); } }
            if (r.Next() < .4f) for (int i = 0; i < 4; i++) { var q = c + f * (i % 2 == 0 ? -s : s) + new Vector2(nrm.x, nrm.z) * (i < 2 ? -s : s); if (Fits(q, .4f)) for (int k = 0; k < 4; k++) d.Near(Mat.Metal).Box(L(q, H) + dir * (k % 2 * .16f) + nrm * (k / 2 * .16f), dir, nrm, .018f, 1.1f + .1f * k, .018f, C(120, 70, 46)); }
            if (r.Next() < .3f && Fits(c, 1)) { var q = L(c, H); d.Near(Mat.Metal).Box(q, dir, nrm, .04f, 2.4f, .04f, Grey); for (int k = 0; k < 5; k++) d.Near(Mat.Metal).Box(q + Vector3.up * (1.6f + k * .17f), dir, nrm, .7f - k * .08f, .015f, .015f, Grey); }
        }

        /// Front compound wall with a gate, set between the house and its lane.
        void Compound(Vector2[] p, Building b, ref Rng r, Color32 paint, Look look = null)
        {
            Vector2 a = p[b.front], c = p[(b.front + 1) % p.Length]; float W = Vector2.Distance(a, c); if (W < 4) return; var f = (c - a) / W; var o = new Vector2(f.y, -f.x); float gap = Mathf.Min(ix.RoadGap((a + c) * .5f), ix.RoadGap(a), ix.RoadGap(c)) - (ix.Corner(a.x, a.y) || ix.Corner(c.x, c.y) ? 1.3f : .55f); if (gap > 3.6f && Geo.Hash("verge" + b.id) % 100 < 55) gap -= 1.25f; gap = Mathf.Min(gap, r.Next() < .55f ? 5.4f : 3.4f); if (gap < 1) return; Vector2 A = a + o * gap, B = c + o * gap; if (Built(Vector2.Lerp(A, B, .15f), .2f) || Built(Vector2.Lerp(A, B, .85f), .2f) || !Clear(Geo.V3(A), Geo.V3(B), .5f) || !Clear(Geo.V3(a), Geo.V3(A), .3f) || !Clear(Geo.V3(c), Geo.V3(B), .3f)) return;
            Vector3 dir = Geo.V3(f), nrm = Geo.V3(o); float gw = Mathf.Min(W * .45f, 3), g0 = r.Next() < .5f ? .5f : W - gw - .5f, h = r.Range(1.3f, 1.8f); var con = d.Far(Mat.Paint); if (look != null && look.stairs > 0) g0 = look.stairs == 1 ? W - gw - .5f : .5f; var z2 = new Rng(Geo.Hash("yard" + b.id)); int make = z2.Int(5); var other = look?.trim ?? Shade(paint, .7f); if (make == 1 || make == 2) h = make == 1 ? 1.45f : .85f; void Wall(float s0, float s1) { if (s1 - s0 < .15f) return; con.Box(L(A + f * (s0 + s1) * .5f), dir, nrm, s1 - s0, h, .16f, paint); var q = L(A + f * s0); d.solid.Panel(q, q + Vector3.up * h, q + dir * (s1 - s0) + Vector3.up * h, q + dir * (s1 - s0), White); WallDress(L(A + f * s0), dir, nrm, s1 - s0, h, make, paint, other, look?.other ?? White); }
            Wall(0, g0); Wall(g0 + gw, W); foreach (var e in new[] { (a, A), (c, B) }) { var m = (e.Item1 + e.Item2) * .5f; con.Box(L(m), dir, nrm, .14f, Mathf.Max(h, 1.3f), gap, paint); } foreach (float s in new[] { g0, g0 + gw }) { float ph = Mathf.Max(h, 1.35f) + .35f; con.Box(L(A + f * s), dir, nrm, .34f, ph, .34f, make is 1 or 3 ? other : Shade(paint, .85f)); con.Box(L(A + f * s, ph), dir, nrm, .42f, .07f, .42f, other, true); } h = Mathf.Max(h, 1.35f);
            var met = d.Near(Mat.Metal); var gc = r.Pick(new[] { C(38, 40, 44), C(110, 46, 34), C(44, 78, 104), C(150, 150, 148) }); for (float s = .2f; s < gw - .1f; s += .13f) met.Box(L(A + f * (g0 + s), .1f), dir, nrm, .022f, h - .05f, .022f, gc); foreach (float y in new[] { .14f, h * .5f, h }) met.Box(L(A + f * (g0 + gw * .5f), y), dir, nrm, gw - .3f, .05f, .04f, gc); met.Box(L(A + f * (g0 + gw * .5f), .1f), dir, nrm, gw - .34f, h * .42f, .02f, gc);
            // what stands inside: a car or a scooter behind the gate, pots along the house, the sump lid, a tree looking over the wall
            float gm = g0 + gw * .5f, far = g0 > W * .4f ? 1.1f : W - 1.1f; Vector3 At(float s, float t) => Geo.V3(a + f * s + o * t); d.Far(Mat.Yard).Panel(L(At(0, 0), .02f), L(At(0, gap), .02f), L(At(W, gap), .02f), L(At(W, 0), .02f), White); GateRamp(At(g0 - .1f, gap), At(g0 + gw + .1f, gap), nrm, Mathf.Clamp(ix.RoadGap(a + f * gm + o * gap) - .02f, .45f, 2.6f), z2.Next());
            if (gap > 4.7f && gw > 2.3f && r.Next() < .6f) d.Put(r.Pick(new[] { Prop.Hatch, Prop.Sedan, Prop.Suv, Prop.Hatch, Prop.CoveredCar }), At(gm, 2.45f), Yaw(r.Next() < .7f ? nrm : -nrm)); else if (gap > 2.2f) { int bikes = 1 + r.Int(3); for (int i = 0; i < bikes; i++) d.Put(r.Pick(Twos), At(gm + (i - (bikes - 1) * .5f) * .8f, Mathf.Min(gap - 1.2f, 1.5f)), Yaw(nrm) + r.Range(-12, 12)); }
            int pots = 2 + r.Int(5); for (int i = 0; i < pots; i++) { float s = r.Range(.4f, W - .4f); if (Mathf.Abs(s - gm) < gw * .5f) continue; float ph = r.Range(.2f, .36f); d.Near(Mat.Tank).Drum(L(At(s, gap - .42f), .02f), ph * .55f, ph, 8, r.Pick(new[] { C(158, 82, 52), C(150, 76, 48), C(200, 196, 186), C(52, 96, 76) })); d.Put(r.Next() < .5f ? Prop.Shrub : Prop.Weed, At(s, gap - .42f) + Vector3.up * ph, r.Range(0, 360), r.Range(.4f, .8f)); }
            Greenery(At, W, gap, g0, gw, h, ref z2); con.Box(L(At(far, Mathf.Min(gap * .5f, 1.6f)), .02f), dir, nrm, .7f, .1f, .7f, Grey, true); if (gap > 2.4f && r.Next() < .45f) d.Put(r.Pick(new[] { Prop.Young, Prop.Palm, Prop.Young, Prop.Neem, Prop.Gulmohar }), At(far, gap - 1.1f), r.Range(0, 360), r.Range(.5f, .78f));
        }
        /// Cement round the foot of a building: town plots are paved, not left as gravel. It lies under the roads.
        void Plot(Vector2[] p, float d0)
        {
            int n = p.Length; var q = new List<Vector2>(n); for (int i = 0; i < n; i++) { Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized, m = new Vector2(a.y + b.y, -a.x - b.x); float k = m.sqrMagnitude; if (k < .3f) return; m *= Mathf.Min(1.4f, 2 / k) * d0; q.Add(new Vector2(p[i].x + m.x - O.x, p[i].y + m.y - O.z)); }
            for (int i = 0; i < n; i++) if (Vector2.Dot(q[(i + 1) % n] - q[i], p[(i + 1) % n] - p[i]) < 0) return; d.Far(Mat.Yard).Poly(q, -.012f, White);
        }
    }
}
