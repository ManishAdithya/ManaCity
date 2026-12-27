using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    enum Mat { Road, Ground, Paver, Kerb, Concrete, Facade, Roof, Shutter, Metal, Paint, Sign, Water, Grass, Cable, Tank, Count }
    enum Prop { Tree0, Tree1, Tree2, Palm, Shrub, Weed, Pole, Lamp, Scooter, Bike, CoveredCar, Cart, Crate, CrateB, Trash, Cement, Box, Bench, Tyre, Lpg, Bottle, UtilityBox, PowerBox, Bin, Count }

    sealed class TileData
    {
        public string key; public Vector3 origin; public readonly MeshBuf[] near = new MeshBuf[(int)Mat.Count], far = new MeshBuf[(int)Mat.Count];
        public readonly MeshBuf solid = new MeshBuf(); public readonly List<Matrix4x4>[] props = new List<Matrix4x4>[(int)Prop.Count]; public readonly List<(Vector3 p, float r, float h)> posts = new List<(Vector3, float, float)>();
        public MeshBuf Far(Mat m) => far[(int)m] ??= new MeshBuf();
        public MeshBuf Near(Mat m) => near[(int)m] ??= new MeshBuf();
        public void Put(Prop p, Vector3 at, float yaw, float scale = 1) => (props[(int)p] ??= new List<Matrix4x4>()).Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * scale));
    }

    /// Turns one 256 m tile of map data into geometry. Runs on worker threads.
    sealed class TileBuilder
    {
        readonly CityIndex ix; readonly TileData d; readonly List<(Vector2[] poly, Rect box)> solids = new List<(Vector2[], Rect)>(); Rng rng; Vector3 O;
        static readonly Color32 White = new Color32(255, 255, 255, 255), Grey = new Color32(170, 168, 164, 255), Dark = new Color32(70, 70, 72, 255), Black = new Color32(24, 24, 26, 255);
        // sun-faded exterior paints common in the area
        static readonly Color32[] Paints = { C(226, 214, 190), C(214, 196, 160), C(232, 226, 214), C(196, 178, 158), C(222, 190, 150), C(205, 212, 208), C(178, 194, 190), C(214, 168, 140), C(228, 208, 120), C(170, 186, 204), C(188, 200, 160), C(204, 150, 130), C(236, 232, 226), C(160, 150, 142), C(210, 182, 190), C(150, 176, 170) };
        static readonly Color32[] Shutters = { C(60, 92, 128), C(120, 122, 124), C(70, 110, 84), C(140, 60, 48), C(150, 148, 140), C(52, 62, 84) };
        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);

        TileBuilder(CityIndex i, string key) { ix = i; d = new TileData { key = key }; rng = new Rng(Geo.Hash(key)); }

        public static TileData Build(CityIndex ix, int tx, int tz)
        {
            string key = WorldData.TileKey(tx, tz); var b = new TileBuilder(ix, key); float S = ix.w.tileSize; b.O = b.d.origin = new Vector3(tx * S, 0, tz * S);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = WorldData.TileKey(tx + i, tz + j); foreach (var q in ix.Buildings(k)) b.Block(q); if (ix.edgesByTile.TryGetValue(k, out var near)) foreach (int e in near) foreach (var q in ix.Frontage(e)) b.Block(q); }
            b.Ground(S);
            if (ix.areasByTile.TryGetValue(key, out var al)) foreach (int a in al) b.Zone(ix.w.areas[a]);
            if (ix.edgesByTile.TryGetValue(key, out var el)) foreach (int e in el) b.Road(ix.w.edges[e]);
            if (ix.nodesByTile.TryGetValue(key, out var nl)) foreach (int n in nl) b.Junction(ix.w.nodes[n]);
            foreach (var q in ix.Buildings(key)) b.House(q); if (el != null) foreach (int e in el) foreach (var q in ix.Frontage(e)) { b.House(q); b.Forecourt(q); }
            return b.d;
        }

        void Block(Building q) { var p = Poly(q.pts); Vector2 lo = p[0], hi = p[0]; foreach (var v in p) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } solids.Add((p, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2))); }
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
            foreach (var (poly, box) in solids) { if (!box.Contains(p)) continue; if (Geo.Inside(p, poly)) return true; for (int i = 0; i < poly.Length; i++) if (Geo.SegDist(p, poly[i], poly[(i + 1) % poly.Length]) < margin) return true; }
            return false;
        }
        bool Free(Vector3 p, float building, float road, int ignore = -1) { var q = new Vector2(p.x, p.z); return ix.RoadGap(q, ignore) > road && !Built(q, building); }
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

        void Tree(Vector3 p, float s) { float k = rng.Next(); d.Put(k < .06f ? Prop.Palm : k < .13f ? Prop.Tree2 : k < .56f ? Prop.Tree0 : Prop.Tree1, p, rng.Range(0, 360), s); d.posts.Add((p, .22f * s, 3)); }

        // ---------------------------------------------------------------- roads

        static float Lift(RoadEdge e) => e.speed >= 60 ? .035f : e.speed >= 45 ? .03f : e.speed >= 40 ? .025f : e.speed >= 25 ? .018f : .012f;
        bool Crossing(RoadEdge e, bool atA) { if (!e.Major || e.length < 24) return false; var n = ix.w.nodes[atA ? e.a : e.b]; int m = 0; foreach (int i in n.edges) if (ix.w.edges[i].speed >= 25) m++; return m >= 3 && (n.signal || Bend(n)); }
        bool Bend(RoadNode n) { int major = 0; foreach (int i in n.edges) if (ix.w.edges[i].Major) major++; return major >= 3; }

        void Road(RoadEdge e)
        {
            if (e.length - e.trimA - e.trimB < .3f) return;
            var m = d.Far(Mat.Road); float y = Lift(e), hw = e.width * .5f, s0 = e.trimA, s1 = e.length - e.trimB, len = s1 - s0;
            var x = new Vector4(e.oneway ? e.lanes : e.lanes * 2, e.oneway ? 1 : 0, Crossing(e, true) ? 1 : 0, Crossing(e, false) ? 1 : 0); var col = new Color32((byte)(e.Major ? 255 : 0), 255, 0, 255);
            var st = new List<float> { s0 }; for (int k = 1; k < e.line.Length - 1; k++) if (e.dist[k] > s0 + .2f && e.dist[k] < s1 - .2f) st.Add(e.dist[k]); st.Add(s1);
            int prev = -1;
            foreach (float s in st) { Frame(e, s, out var p, out var r); int i = m.Add(L(p - r * hw) + Vector3.up * y, Vector3.up, new Vector4(0, s - s0, e.width, len), x, col); m.Add(L(p + r * hw) + Vector3.up * y, Vector3.up, new Vector4(e.width, s - s0, e.width, len), x, col); if (prev >= 0) { m.t.Add(prev); m.t.Add(i); m.t.Add(i + 1); m.t.Add(prev); m.t.Add(i + 1); m.t.Add(prev + 1); } prev = i; }
            if (e.speed >= 25) { Edge(e, -1); Edge(e, 1); }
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
            float hw = e.width * .5f; bool major = e.Major, median = major && e.oneway && side > 0; float step = 2; int n = Mathf.Max(1, Mathf.RoundToInt((e.length - e.trimA - e.trimB) / step)); step = (e.length - e.trimA - e.trimB) / n;
            Vector3 lp = default, lr = default; bool had = false; float walk = median ? .55f : e.speed >= 60 ? 2.2f : 1.7f, h = median ? .55f : .17f; float nextPole = 8 + rng.Next() * 10, nextTree = 4 + rng.Next() * 10, nextJunk = rng.Next() * 9, nextLamp = 14; Vector3? wire = null;
            for (int i = 0; i <= n; i++)
            {
                float s = e.trimA + i * step; Frame(e, s, out var p, out var r); r *= side; var kerb = p + r * (hw + .02f); RoadMath.Sample(e, s, out _, out var dir);
                bool open = ix.RoadGap(new Vector2(kerb.x + r.x * .4f, kerb.z + r.z * .4f), e.index) > .15f;
                if (major)
                {
                    var o = p + r * (hw + walk); bool ok = open && !Built(new Vector2(p.x + r.x * (hw + .5f), p.z + r.z * (hw + .5f)), 0);
                    if (ok && had)
                    {
                        bool stripe = ((int)(s / 1.0f) & 1) == 0; var c = median ? (((int)(s / 2) & 1) == 0 ? C(214, 160, 26) : C(30, 30, 32)) : stripe ? C(206, 202, 190) : C(52, 52, 54); var up = Vector3.up * h; float top = .16f;
                        Vector3 a = L(lp), b = L(kerb), ra = lr * top, rb = r * top; var k = d.Far(Mat.Kerb);
                        if (side > 0) { k.Panel(b, b + up, a + up, a, c); k.Panel(b + up, b + up + rb, a + up + ra, a + up, c); } else { k.Panel(a, a + up, b + up, b, c); k.Panel(a + up, a + up + ra, b + up + rb, b + up, c); }
                        if (median) { k.Panel(a + ra, a + ra + up, b + rb + up, b + rb, c); d.solid.Panel(a, a + Vector3.up, b + Vector3.up, b, White); d.solid.Panel(b, b + Vector3.up, a + Vector3.up, a, White); }
                        else { var f = d.Far(Mat.Paver); Vector3 ow = lr * (walk - top), oz = r * (walk - top), y = up - Vector3.up * .005f; if (side > 0) f.Panel(b + rb + y, b + rb + oz + y, a + ra + ow + y, a + ra + y, White); else f.Panel(a + ra + y, a + ra + ow + y, b + rb + oz + y, b + rb + y, White); }
                    }
                    had = ok; lp = kerb; lr = r;
                }
                float run = i * step; int id = e.index;
                if (median) { if (run > nextLamp && open) { nextLamp += 28; var q = p + r * (hw + .12f); d.Put(Prop.Lamp, q + Vector3.up * h, Yaw(-r), 1); } if (run > nextJunk && open && had) { nextJunk += rng.Range(3, 9); d.Put(Prop.Shrub, p + r * (hw + .5f) + Vector3.up * .1f, rng.Range(0, 360), rng.Range(.45f, .8f)); } continue; }
                if (side < 0 && e.speed >= 25 && run > nextPole && i < n)
                {
                    var q = p + r * (hw + (major ? .55f : .45f)); if (Free(q, .3f, .25f, id)) { nextPole = run + rng.Range(26, 34); d.Put(Prop.Pole, q, Yaw(dir), major ? 1 : .85f); d.posts.Add((q, .16f, 6)); var tip = q + Vector3.up * (major ? 7.6f : 6.5f); if (wire is Vector3 w0) Wires(w0, tip, dir); wire = tip; if (rng.Next() < .22f) d.Put(Prop.PowerBox, q + r * .32f + Vector3.up * 1.3f, Yaw(-r), 1); }
                    else if (run > nextPole + 24) { nextPole = run + 10; wire = null; }
                }
                if (run > nextTree) { var q = p + r * (hw + (major ? walk + .3f : 1.1f) + rng.Next() * .8f); if (Free(q, 1.3f, .5f, id)) { nextTree = run + rng.Range(major ? 9 : 14, major ? 22 : 48); Tree(q, rng.Range(major ? .85f : .6f, major ? 1.25f : 1)); } else nextTree = run + 3; }
                if (run > nextJunk)
                {
                    nextJunk = run + rng.Range(major ? 2.2f : 5, major ? 7 : 16); float off = hw + (major ? walk : .5f) + rng.Range(.1f, 1.1f); var q = p + r * off; if (!Free(q, .55f, .2f, id)) continue; float roll = rng.Next(), yaw = Yaw(dir);
                    if (roll < .34f) { int row = major ? 1 + rng.Int(5) : 1; for (int k = 0; k < row; k++) { var z = q + dir * k * .78f; if (Free(z, .5f, .1f, id)) d.Put(rng.Next() < .55f ? Prop.Scooter : Prop.Bike, z, Yaw(r) + rng.Range(-14, 14)); } nextJunk += row * .8f; }
                    else if (roll < .40f && !major) d.Put(Prop.CoveredCar, q + r * .5f, yaw); else if (roll < .48f && major) Stall(q + r * .5f, r, dir); else if (roll < .56f) { d.Put(Prop.Trash, q, rng.Range(0, 360)); if (rng.Next() < .6f) d.Put(Prop.Trash, q + dir * .5f, rng.Range(0, 360), .8f); }
                    else if (roll < .64f) { d.Put(rng.Next() < .5f ? Prop.Crate : Prop.CrateB, q, yaw + rng.Range(-20, 20)); d.Put(Prop.Box, q + dir * .6f, rng.Range(0, 360)); } else if (roll < .69f) d.Put(Prop.Tyre, q, rng.Range(0, 360)); else if (roll < .73f) d.Put(Prop.Bin, q, yaw); else if (roll < .77f) d.Put(Prop.UtilityBox, q, Yaw(-r)); else if (roll < .80f) d.Put(Prop.Cement, q, yaw); else if (roll < .83f) d.Put(Prop.Bench, q, Yaw(-r)); else d.Put(rng.Next() < .5f ? Prop.Shrub : Prop.Weed, q, rng.Range(0, 360), rng.Range(.6f, 1.3f));
                }
            }
        }

        void Wires(Vector3 a, Vector3 b, Vector3 dir)
        {
            var side = RoadMath.Right(dir); var m = d.Near(Mat.Cable); float len = Vector3.Distance(a, b);
            for (int w = 0; w < 7; w++)
            {
                float x = w < 4 ? (w - 1.5f) * .3f : (w - 5) * .05f, y = w < 4 ? 0 : -.9f - .13f * (w - 4), sag = len * (w < 4 ? .012f : .022f + .008f * w), t = w < 4 ? .009f : .017f; Vector3 last = default;
                for (int i = 0; i <= 6; i++) { float k = i / 6f; var p = L(Vector3.Lerp(a, b, k) + side * x + Vector3.up * (y - sag * 4 * k * (1 - k))); if (i > 0) { var up = Vector3.up * t; var sd = side * t; m.Panel(last - up, last + up, p + up, p - up, Black); m.Panel(last - sd, last + sd, p + sd, p - sd, Black); } last = p; }
            }
        }

        /// Fruit, tea or tiffin stall under a tarpaulin.
        void Stall(Vector3 p, Vector3 r, Vector3 dir)
        {
            if (!Free(p, 1.4f, .4f)) return; var q = L(p); var f = -r; var tarp = rng.Pick(new[] { C(36, 84, 160), C(200, 120, 30), C(40, 110, 70), C(170, 40, 36) }); var m = d.Near(Mat.Paint); d.Put(Prop.Cart, p, Yaw(f)); d.Put(Prop.Lpg, p + dir * 1.3f + r * .3f, 0); d.Put(Prop.Bottle, p + dir * 1.05f, 0); d.Put(Prop.Crate, p - dir * 1.4f, Yaw(dir));
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { d.Near(Mat.Metal).Box(q + dir * i * 1.5f + f * j * 1f, dir, f, .05f, j > 0 ? 2.15f : 2.5f, .05f, Grey); d.posts.Add((p + dir * i * 1.1f + f * j * .55f, .5f, 2)); }
            Vector3 a = q + dir * -1.7f + f * 1.25f + Vector3.up * 2.1f, b = q + dir * 1.7f + f * 1.25f + Vector3.up * 2.1f, up = -f * 2.5f + Vector3.up * .42f; m.Panel(a, a + up, b + up, b, tarp); m.Panel(b, b + up, a + up, a, tarp); m.Panel(a - Vector3.up * .3f, a, b, b - Vector3.up * .3f, tarp); m.Panel(b - Vector3.up * .3f, b, a, a - Vector3.up * .3f, tarp);
        }

        void Junction(RoadNode n)
        {
            if (n.edges.Count < 2) return; var pts = new List<Vector2>(); float y = .012f; bool major = false;
            foreach (int i in n.edges)
            {
                var e = ix.w.edges[i]; bool atA = ix.w.nodes[e.a] == n; float t = atA ? e.trimA : e.length - e.trimB; Frame(e, t, out var p, out var r); var l = L(p); y = Mathf.Max(y, Lift(e)); major |= e.Major;
                pts.Add(new Vector2(l.x + r.x * e.width * .5f, l.z + r.z * e.width * .5f)); pts.Add(new Vector2(l.x - r.x * e.width * .5f, l.z - r.z * e.width * .5f));
            }
            var h = Geo.Hull(pts); if (h.Count > 2) d.Far(Mat.Road).Poly(h, y - .004f, new Color32((byte)(major ? 255 : 0), 0, 0, 255), new Vector4(1, 0, 0, 0));
        }

        // ---------------------------------------------------------------- buildings

        void House(Building b)
        {
            var p = Poly(b.pts); var r = new Rng(Geo.Hash(b.id)); float seed = r.Next(), H = b.height; int floors = Mathf.Max(1, b.levels), n = p.Length; bool shop = b.kind == "commercial", ind = b.kind == "industrial"; var paint = ind ? C(176, 180, 182) : r.Pick(Paints); var trim = Shade(paint, r.Next() < .5f ? .72f : 1.12f);
            float style = ind ? -1 : shop && floors > 3 && r.Next() < .4f ? 3 : r.Int(3); var fac = d.Far(Mat.Facade); float fh = H / floors; float base0 = shop ? .25f : .45f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i], c = p[(i + 1) % n]; float W = Vector2.Distance(a, c); if (W < .05f) continue; var dir = new Vector3(c.x - a.x, 0, c.y - a.y) / W; var nrm = new Vector3(dir.z, 0, -dir.x); Vector3 A = L(a), B = L(c), up = Vector3.up * H; bool front = i == b.front; int bays = W < 1.9f ? 0 : Mathf.Max(1, Mathf.RoundToInt(W / Mathf.Lerp(2.7f, 3.7f, seed)));
                var x = new Vector4(seed + i * .13f, bays == 0 ? -1 : style, W, H); float g = front && shop ? fh : 0;
                fac.Quad(A + Vector3.up * g, A + up, B + up, B + Vector3.up * g, new Vector4(0, g, bays, floors), new Vector4(0, H, bays, floors), new Vector4(W, H, bays, floors), new Vector4(W, g, bays, floors), x, paint);
                d.solid.Panel(A, A + up, B + up, B, White);
                // parapet, both faces and coping
                float ph = ind ? .3f : .95f; Vector3 P = Vector3.up * ph, inn = -nrm * .15f; var xp = new Vector4(seed, -1, W, H + ph); fac.Quad(A + up, A + up + P, B + up + P, B + up, new Vector4(0, H), new Vector4(0, H + ph), new Vector4(W, H + ph), new Vector4(W, H), xp, trim); fac.Quad(B + up + inn, B + up + P + inn, A + up + P + inn, A + up + inn, new Vector4(0, H), new Vector4(0, H + ph), new Vector4(W, H + ph), new Vector4(W, H), xp, trim); d.Far(Mat.Concrete).Panel(A + up + P, A + up + P + inn, B + up + P + inn, B + up + P, Grey);
                if (front && shop) Shops(A, dir, nrm, W, fh, ref r, paint);
                if (bays > 0 && !ind && style < 2.5f) Trim(A, dir, nrm, W, H, fh, bays, floors, front, floors > 6, shop, seed + i * .13f, trim, ref r);
            }
            var roof = new List<Vector2>(n); foreach (var q in p) roof.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Roof).Poly(roof, H + .02f, ind ? C(150, 156, 160) : Grey);
            if (!ind) RoofTop(p, b, H, paint, ref r);
            if (b.kind == "house" && b.area > 45 && b.frontDist > 4.5f) Compound(p, b, ref r, trim);
        }

        /// Sunshades, balconies, air conditioners and pipes: the relief that makes a wall read as Hyderabad.
        void Trim(Vector3 A, Vector3 dir, Vector3 nrm, float W, float H, float fh, int bays, int floors, bool front, bool tower, bool shop, float seed, Color32 trim, ref Rng r)
        {
            float bw = W / bays; var con = d.Near(Mat.Concrete); var met = d.Near(Mat.Metal); bool balc = front && floors > 1 && W > 5 && r.Next() < .8f; int b0 = balc ? r.Int(Mathf.Max(1, bays - 1)) : -1, b1 = balc ? Mathf.Min(bays - 1, b0 + 1 + r.Int(3)) : -2; float dep = r.Range(.9f, 1.3f); bool solidRail = r.Next() < .35f; if (tower) balc = false;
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
                    con.Box(c + nrm * .24f + Vector3.up * (top + .1f), dir, nrm, ww + .35f, .07f, .48f, trim, true); if (r.Next() < (front ? .16f : .08f)) { var ac = c + dir * (bw * .36f) + nrm * .2f + Vector3.up * .5f; met.Box(ac, dir, nrm, .8f, .55f, .3f, C(214, 212, 204), true); met.Box(ac + nrm * .151f + Vector3.up * .06f, dir, nrm, .44f, .44f, .01f, Dark); }
                }
            }
            if (W > 4 && r.Next() < .6f) { var q = A + dir * .25f + nrm * .07f; met.Box(q, dir, nrm, .1f, H, .1f, r.Next() < .5f ? Grey : C(150, 90, 60)); }
        }

        void Shops(Vector3 A, Vector3 dir, Vector3 nrm, float W, float fh, ref Rng r, Color32 paint)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(W / 3.6f)); float w = W / n, sh = Mathf.Min(2.55f, fh - .75f); var con = d.Far(Mat.Concrete); var sign = d.Far(Mat.Sign);
            con.Panel(A, A + Vector3.up * .18f, A + dir * W + Vector3.up * .18f, A + dir * W, Grey); con.Panel(A + Vector3.up * sh, A + Vector3.up * fh, A + dir * W + Vector3.up * fh, A + dir * W + Vector3.up * sh, paint);
            d.Near(Mat.Concrete).Box(A + dir * W * .5f + nrm * .55f + Vector3.up * (fh - .12f), dir, nrm, W, .1f, 1.1f, Grey, true);
            for (int i = 0; i < n; i++)
            {
                var a = A + dir * i * w; con.Box(a + dir * .12f - nrm * .1f, dir, nrm, .24f, sh, .3f, paint); con.Box(a + dir * (w - .12f) - nrm * .1f, dir, nrm, .24f, sh, .3f, paint); float x0 = .24f, x1 = w - .24f; bool open = r.Next() < .62f; Vector3 y0 = Vector3.up * .18f, y1 = Vector3.up * sh, back = -nrm * (open ? 1.6f : .16f); Vector3 l = a + dir * x0, q = a + dir * x1;
                if (!open) d.Far(Mat.Shutter).Panel(l + y0 + back, l + y1 + back, q + y1 + back, q + y0 + back, r.Pick(Shutters));
                else
                {   // open front with stocked shelves, lit from inside
                    var pt = d.Far(Mat.Paint); var wall = Shade(r.Pick(Paints), .55f); pt.Panel(l + y0 + back, l + y1 + back, q + y1 + back, q + y0 + back, wall); pt.Panel(l + y0, l + y1, l + y1 + back, l + y0 + back, Shade(wall, .7f)); pt.Panel(q + y0 + back, q + y1 + back, q + y1, q + y0, Shade(wall, .7f)); con.Panel(l + y0, l + y0 + back, q + y0 + back, q + y0, Grey); pt.Panel(l + y1 + back, l + y1, q + y1, q + y1 + back, Shade(wall, .8f));
                    var nr = d.Near(Mat.Paint); for (int s = 0; s < 4; s++) { float y = .45f + s * .5f; for (float x = .1f; x < x1 - x0 - .3f; x += r.Range(.16f, .34f)) nr.Box(l + dir * (x + .1f) + back + nrm * .2f + Vector3.up * y, dir, nrm, r.Range(.1f, .24f), r.Range(.16f, .38f), .2f, Shade(r.Pick(Paints), r.Range(.4f, 1.05f))); nr.Box(l + dir * (x1 - x0) * .5f + back + nrm * .2f + Vector3.up * (y - .04f), dir, nrm, x1 - x0, .03f, .32f, Dark); }
                    if (r.Next() < .6f) nr.Box(l + dir * (x1 - x0) * .5f - nrm * .35f + y0, dir, nrm, (x1 - x0) * .8f, .95f, .45f, r.Pick(Shutters));
                }
                if (r.Next() < .9f)
                {   // sign atlas: 4 columns x 16 rows
                    int id = r.Int(64); float u = (id % 4) * .25f, v = 1 - (id / 4 + 1) / 16f, hS = Mathf.Min(.95f, fh - sh - .02f), wS = Mathf.Min(w - .1f, hS * 4.2f); var c = a + dir * w * .5f + nrm * .16f + Vector3.up * (sh + .02f); Vector3 hl = dir * wS * .5f, hy = Vector3.up * hS; const float e = .002f;
                    sign.Quad(c - hl, c - hl + hy, c + hl + hy, c + hl, new Vector4(u + e, v + e), new Vector4(u + e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + 1 / 16f - e), new Vector4(u + .25f - e, v + e), default, White); d.Near(Mat.Metal).Box(c - nrm * .09f, dir, nrm, wS + .06f, hS, .14f, Dark, true);
                }
            }
        }

        void RoofTop(Vector2[] p, Building b, float H, Color32 paint, ref Rng r)
        {
            var c = new Vector2(b.x, b.z); if (b.area < 30 || !Geo.Inside(c, p)) return; var f = (p[(b.front + 1) % p.Length] - p[b.front]).normalized; Vector3 dir = Geo.V3(f), nrm = new Vector3(dir.z, 0, -dir.x); bool Fits(Vector2 q, float m) { if (!Geo.Inside(q, p)) return false; for (int i = 0; i < p.Length; i++) if (Geo.SegDist(q, p[i], p[(i + 1) % p.Length]) < m) return false; return true; }
            float s = Mathf.Sqrt(b.area) * .22f; var hut = c - new Vector2(nrm.x, nrm.z) * s; if (b.levels > 1 && Fits(hut, 1.7f)) { d.Far(Mat.Concrete).Box(L(hut, H), dir, nrm, 2.6f, 2.4f, 3, paint); d.Far(Mat.Concrete).Box(L(hut, H + 2.4f), dir, nrm, 3, .12f, 3.4f, Grey, true); d.Near(Mat.Paint).Box(L(hut, H) + nrm * 1.5f, dir, nrm, .85f, 2, .04f, C(92, 60, 40)); }
            int tanks = b.area > 300 ? 3 : 1 + r.Int(2); for (int i = 0; i < tanks; i++) { var q = c + f * (s * 1.1f + i * 1.5f) + new Vector2(nrm.x, nrm.z) * r.Range(-s, s) * .6f; if (!Fits(q, 1)) continue; float tall = r.Range(.5f, 1.8f); d.Far(Mat.Concrete).Box(L(q, H), dir, nrm, 1.3f, tall, 1.3f, Grey); d.Far(Mat.Tank).Drum(L(q, H + tall), .56f, 1.15f, 14, r.Next() < .8f ? C(26, 26, 28) : C(214, 206, 180)); }
            if (r.Next() < .4f) for (int i = 0; i < 4; i++) { var q = c + f * (i % 2 == 0 ? -s : s) + new Vector2(nrm.x, nrm.z) * (i < 2 ? -s : s); if (Fits(q, .4f)) for (int k = 0; k < 4; k++) d.Near(Mat.Metal).Box(L(q, H) + dir * (k % 2 * .16f) + nrm * (k / 2 * .16f), dir, nrm, .018f, 1.1f + .1f * k, .018f, C(120, 70, 46)); }
            if (r.Next() < .3f && Fits(c, 1)) { var q = L(c, H); d.Near(Mat.Metal).Box(q, dir, nrm, .04f, 2.4f, .04f, Grey); for (int k = 0; k < 5; k++) d.Near(Mat.Metal).Box(q + Vector3.up * (1.6f + k * .17f), dir, nrm, .7f - k * .08f, .015f, .015f, Grey); }
        }

        /// Front compound wall with a gate, set between the house and its lane.
        void Compound(Vector2[] p, Building b, ref Rng r, Color32 paint)
        {
            Vector2 a = p[b.front], c = p[(b.front + 1) % p.Length]; float W = Vector2.Distance(a, c); if (W < 4) return; var f = (c - a) / W; var o = new Vector2(f.y, -f.x); float gap = Mathf.Min(ix.RoadGap((a + c) * .5f), ix.RoadGap(a), ix.RoadGap(c)) - .55f; gap = Mathf.Min(gap, 3.2f); if (gap < 1) return; Vector2 A = a + o * gap, B = c + o * gap; if (Built(Vector2.Lerp(A, B, .15f), .2f) || Built(Vector2.Lerp(A, B, .85f), .2f)) return;
            Vector3 dir = Geo.V3(f), nrm = Geo.V3(o); float gw = Mathf.Min(W * .45f, 3), g0 = r.Next() < .5f ? .5f : W - gw - .5f, h = r.Range(1.3f, 1.8f); var con = d.Far(Mat.Concrete); void Wall(float s0, float s1) { if (s1 - s0 < .15f) return; con.Box(L(A + f * (s0 + s1) * .5f), dir, nrm, s1 - s0, h, .16f, paint); var q = L(A + f * s0); d.solid.Panel(q, q + Vector3.up * h, q + dir * (s1 - s0) + Vector3.up * h, q + dir * (s1 - s0), White); }
            Wall(0, g0); Wall(g0 + gw, W); foreach (var e in new[] { (a, A), (c, B) }) { var m = (e.Item1 + e.Item2) * .5f; con.Box(L(m), dir, nrm, .14f, h, gap, paint); } foreach (float s in new[] { g0, g0 + gw }) con.Box(L(A + f * s), dir, nrm, .34f, h + .35f, .34f, Shade(paint, .85f));
            var met = d.Near(Mat.Metal); var gc = r.Pick(new[] { C(38, 40, 44), C(110, 46, 34), C(44, 78, 104), C(150, 150, 148) }); for (float s = .2f; s < gw - .1f; s += .13f) met.Box(L(A + f * (g0 + s), .1f), dir, nrm, .022f, h - .05f, .022f, gc); foreach (float y in new[] { .14f, h * .5f, h }) met.Box(L(A + f * (g0 + gw * .5f), y), dir, nrm, gw - .3f, .05f, .04f, gc); met.Box(L(A + f * (g0 + gw * .5f), .1f), dir, nrm, gw - .34f, h * .42f, .02f, gc);
            if (r.Next() < .5f) d.Put(Prop.Shrub, Geo.V3(Vector2.Lerp(a, A, .5f) + f * (g0 > W * .4f ? 1 : W - 1)), r.Range(0, 360), r.Range(.7f, 1.2f));
        }
    }
}
