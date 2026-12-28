using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// The left side of the highway between the bend at Loyola and Suchitra Junction, after street photographs (KartaView contributors, CC BY-SA 4.0, reference only):
    /// eatery, used-car yard, gift shop under yellow tarpaulin, blue tin sheds, dhaba, plant nursery, poster wall on the nala bridge and green netting.
    /// Order, colours and places along the road follow the photographs; the goods and the depth of the sheds are guessed.
    sealed partial class TileBuilder
    {
        static readonly Vector2 S0 = new(-159.4f, -378), S1 = new(-104.6f, -278.1f), S2 = new(-74.6f, -217.9f), S3 = new(-57.2f, -177.9f), S4 = new(-22.1f, -97.8f);
        bool Here(in Front f, float s) { var p = f.P(s, 0, -4); return p.x >= 0 && p.x < ix.w.tileSize && p.z >= 0 && p.z < ix.w.tileSize; }

        void South()
        {
            if (O.x > 0 || O.x < -300 || O.z > 0 || O.z < -520) return;
            Front a = new(S0, S1, O), b = new(S1, S2, O), c = new(S3, S4, O); Color32 yellow = C(214, 168, 22), blue = C(30, 92, 176), maroon = C(122, 34, 38), dark = C(44, 44, 48), tin = C(168, 172, 174), steel = C(120, 122, 124);
            // nothing else grows or trades where the row stands
            foreach (var (f, s0, s1) in new[] { (a, -20f, a.W), (b, 0f, 64f) }) for (float s = s0; s < s1; s += 5) { var q = W3(f.P(s, 0, -7)); taken.Add(new Vector3(q.x, q.z, 6.2f)); }
            var r = new Rng(907);

            if (Here(a, -9)) { Shed(a, -17, -1, -3.4f, -10, 2.7f, maroon, maroon, 1, 11); Post(a, -13.4f, 3.2f, -3); Post(a, -11.4f, 3.2f, -3); Mark(a, -12.4f, .5f, -2.9f, 1.9f, 240, .78f); for (float s = -8; s < -2; s += 1.3f) d.Put(Prop.Chair, W3(a.P(s, .02f, -4.6f)), s * 77); d.Put(Prop.Snacks, W3(a.P(-15.6f, .02f, -4.4f)), Yaw(a.nrm)); }
            if (Here(a, 25))
            {
                Shed(a, 13, 37, -4.6f, -12, 2.9f, yellow, dark, 0, 0); foreach (var (s, p, o) in new[] { (15.4f, Prop.Suv, -7.4f), (18.6f, Prop.Hatch, -7.2f), (21.9f, Prop.Sedan, -7.6f), (25.2f, Prop.Suv, -7.3f), (28.4f, Prop.Hatch, -7.5f), (31.6f, Prop.Hatch, -7.2f), (34.8f, Prop.Sedan, -7.4f) }) d.Put(p, W3(a.P(s, .02f, o)), Yaw(a.nrm) + r.Range(-5, 5)); d.Put(Prop.Hatch, W3(a.P(40.6f, .02f, -5)), Yaw(a.dir) + 14);
                Post(a, 11.6f, 6, -3.6f); Post(a, 17.4f, 6, -3.6f); Board(a, 14.5f, 3.5f, -3.4f, 5.8f, 215, 2.4f);
            }
            if (Here(a, 50))
            {
                Shed(a, 44, 56, -4, -10, 3, yellow, yellow, 2, 21); Bar(d.Far(Mat.Metal), a, 43.8f, 56.2f, 3, 4.5f, -4.1f, -3.9f, dark); Mark(a, 50, 3.05f, -3.86f, 12, 237, 8.6f); for (int i = 0; i < 9; i++) d.Near(Mat.Paint).Box(a.P(50.4f + i * .62f, 0, -2.9f + r.Range(-.2f, .2f)), a.dir, a.nrm, .58f, r.Range(.3f, .62f), .7f, C(196, 58, 46), true);
                Shed(a, 57, 63, -4.4f, -10, 3.9f, blue, blue, 3, 0); Shed(a, 63.4f, 73, -4, -11, 3.7f, tin, dark, 1, 33); Post(a, 65, 6.4f, -4.2f); Post(a, 71, 6.4f, -4.2f); Board(a, 68, 4.1f, -4, 6.6f, 206, 2.8f);
            }
            if (Here(a, 88)) { Shed(a, 78, 94, -4.6f, -11, 2.8f, blue, dark, 1, 41); Shed(a, 95.4f, 103, -4.4f, -10, 3, yellow, yellow, 2, 52); }
            if (Here(b, 8)) { Shed(b, 1, 12, -4.6f, -11, 3.3f, blue, blue, 3, 0); foreach (float s in new[] { 3f, 9.6f }) { Bar(d.Far(Mat.Metal), b, s - .9f, s + .9f, 2.3f, 4.6f, -4.5f, -4.4f, C(24, 74, 62)); } Board(b, 6.2f, 2.35f, -4.2f, 4.6f, 238, 2.1f); d.Put(Prop.Bike, W3(b.P(11, .02f, -3.4f)), Yaw(-b.nrm)); d.Put(Prop.BikeC, W3(b.P(12, .02f, -3.4f)), Yaw(-b.nrm) + 8); }
            if (Here(b, 26)) { Shed(b, 19, 34, -5, -12, 2.7f, dark, dark, 1, 63); d.Put(Prop.Fruit, W3(b.P(16.6f, .02f, -3.8f)), Yaw(b.nrm)); }
            if (Here(b, 46))
            {
                // nursery: rows of pots, drums and young plants behind a red frame that carries the board
                var red = C(168, 52, 34); foreach (float s in new[] { 37f, 41f }) { Bar(d.Far(Mat.Metal), b, s - .06f, s + .06f, 0, 4.9f, -3.5f, -3.4f, red); Bar(d.Far(Mat.Metal), b, s - .06f, s + .06f, 0, 4.9f, -5.2f, -5.1f, red); for (float y = .2f; y < 4; y += 1.2f) Strut(d.Near(Mat.Metal), b.P(s, y, -3.45f), b.P(s, y + 1.2f, -5.15f), .04f, red); } Board(b, 39, 3.2f, -3.2f, 5, 242, 3);
                var pots = new[] { C(158, 82, 52), C(158, 82, 52), C(44, 118, 172), C(206, 202, 192), C(48, 128, 90) }; for (int j = 0; j < 4; j++) for (float s = 37 + j * .3f; s < 55; s += r.Range(.7f, 1.05f)) { var at = b.P(s, 0, -4 - j * 1.15f); float h = r.Range(.24f, .52f); d.Near(Mat.Tank).Drum(at, h * .52f, h, 9, r.Pick(pots)); if (r.Next() < .62f) d.Put(r.Next() < .5f ? Prop.Shrub : Prop.Weed, W3(at) + Vector3.up * h * .8f, r.Range(0, 360), r.Range(.4f, .8f)); }
                for (int i = 0; i < 5; i++) d.Far(Mat.Tank).Drum(b.P(56 + i * 1.1f, 0, -4.4f - i % 2 * .5f), .42f, .95f, 14, i % 2 == 0 ? blue : C(196, 198, 200)); Shed(b, 55, 62, -8, -12, 2.6f, blue, tin, 3, 0);
            }
            // trees standing behind the whole row
            foreach (var (f, s0, s1) in new[] { (a, -16f, a.W), (b, 0f, 66f) }) { var g = new Rng((uint)(f.W * 10)); for (float s = s0; s < s1; s += 0) { s += g.Range(4.5f, 8.5f); float o = g.Range(-20, -14), k = g.Range(.85f, 1.35f), yaw = g.Range(0, 360); var kind = g.Pick(new[] { Prop.Neem, Prop.Rain, Prop.Ficus, Prop.Neem, Prop.Rain }); if (Here(f, s)) d.Put(kind, W3(f.P(s, 0, o)), yaw, k); } }

            if (Here(c, 40)) Netting(c, 41, 76, -3.4f, 2.7f, C(24, 142, 122));
            { var q = W3(c.P(58, 0, -3.4f)); for (float s = 40; s < 78; s += 3) { q = W3(c.P(s, 0, -2.6f)); taken.Add(new Vector3(q.x, q.z, 2)); } }
            var e = new Front(S2, S3, O); if (Here(e, 14)) { for (float s = 4; s < 26; s += 2.15f) Barrier(e.P(s, 0, -.7f), e.P(s + 1.9f, 0, -.7f), e.nrm, (uint)(s * 31), true); Post(e, 2.2f, 1, -1.6f); Post(e, 3.6f, 1, -1.6f); Board(e, 2.9f, .95f, -1.4f, 1.9f, 241, 1.2f); }
        }

        void Post(in Front f, float s, float h, float o) => Bar(d.Far(Mat.Metal), f, s - .04f, s + .04f, 0, h, o - .04f, o + .04f, C(122, 118, 112));

        /// Lean-to of poles, tin and tarpaulin. kind: 0 open yard, 1 open front with goods, 2 front covered by a sagging tarpaulin, 3 closed tin walls.
        void Shed(in Front f, float s0, float s1, float o1, float o0, float h, Color32 roof, Color32 wall, int kind, uint seed)
        {
            if (OnRoad(f.P(s0, 0, o1)) || OnRoad(f.P((s0 + s1) * .5f, 0, o1)) || OnRoad(f.P(s1, 0, o1)) || OnRoad(f.P(s0, 0, o0)) || OnRoad(f.P((s0 + s1) * .5f, 0, (o0 + o1) * .5f)) || OnRoad(f.P(s1, 0, o0))) return; var r = new Rng(seed + 77); var tin = d.Far(kind == 3 ? Mat.Iron : Mat.Paint); var cloth = d.Far(kind == 3 ? Mat.Iron : Mat.Paint); float back = h - .5f, W = s1 - s0;
            void Both(MeshBuf m, Vector3 a, Vector3 b, Vector3 c, Vector3 e, Color32 q) { m.Panel(a, b, c, e, q); m.Panel(e, c, b, a, Shade(q, .8f)); }
            Vector3 A(float s, float y, float o, Front g) => g.P(s, y, o); int n = Mathf.Max(2, Mathf.RoundToInt(W / 3)); float sag = kind == 3 ? 0 : .16f;
            for (int i = 0; i < n; i++)
            {
                float a = s0 + W * i / n, b = s0 + W * (i + 1) / n, m = (a + b) * .5f, mid = (o0 + o1) * .5f; var tone = Shade(roof, r.Range(.88f, 1.08f));
                foreach (var (x0, x1, y0, y1) in new[] { (a, m, 0f, sag), (m, b, sag, 0f) }) { Both(cloth, A(x0, h - y0, o1 + .5f, f), A(x0, (h + back) * .5f - y0 - sag, mid, f), A(x1, (h + back) * .5f - y1 - sag, mid, f), A(x1, h - y1, o1 + .5f, f), tone); Both(cloth, A(x0, (h + back) * .5f - y0 - sag, mid, f), A(x0, back - y0, o0, f), A(x1, back - y1, o0, f), A(x1, (h + back) * .5f - y1 - sag, mid, f), tone); Both(cloth, A(x0, h - .32f - y0 * .6f, o1 + .52f, f), A(x0, h - y0, o1 + .5f, f), A(x1, h - y1, o1 + .5f, f), A(x1, h - .32f - y1 * .6f, o1 + .52f, f), Shade(tone, .9f)); }
                Bar(d.Far(Mat.Metal), f, a - .03f, a + .03f, 0, h, o1 - .03f, o1 + .03f, C(130, 116, 96)); if (kind == 2 && i < n - 1) { var t = Shade(wall, r.Range(.86f, 1.05f)); float g0 = r.Range(.0f, .5f); Both(cloth, A(a, g0, o1 + .16f, f), A(a, h - .1f, o1, f), A(m, h - .2f, o1 + .02f, f), A(m, r.Range(.1f, .4f), o1 + .3f, f), t); Both(cloth, A(m, g0 * .5f, o1 + .3f, f), A(m, h - .2f, o1 + .02f, f), A(b, h - .1f, o1, f), A(b, g0, o1 + .16f, f), Shade(t, .92f)); }
            }
            Bar(d.Far(Mat.Metal), f, s1 - .03f, s1 + .03f, 0, h, o1 - .03f, o1 + .03f, C(130, 116, 96));
            Both(tin, f.P(s0, 0, o0), f.P(s0, back, o0), f.P(s1, back, o0), f.P(s1, 0, o0), Shade(wall, .7f)); if (kind != 0) { Both(tin, f.P(s0, 0, o1), f.P(s0, h, o1), f.P(s0, back, o0), f.P(s0, 0, o0), Shade(wall, .85f)); Both(tin, f.P(s1, 0, o0), f.P(s1, back, o0), f.P(s1, h, o1), f.P(s1, 0, o1), Shade(wall, .85f)); }
            if (kind == 3) { Both(tin, f.P(s0, 0, o1), f.P(s0, h, o1), f.P(s1, h, o1), f.P(s1, 0, o1), wall); Bar(d.Far(Mat.Shutter), f, s0 + W * .3f, s0 + W * .7f, .05f, 2.3f, o1, o1 + .06f, Shade(wall, .8f)); }
            if (kind == 1)
            {
                var goods = new[] { C(196, 60, 48), C(224, 180, 60), C(60, 132, 172), C(226, 222, 210), C(92, 146, 82), C(180, 110, 170) }; Bar(d.Far(Mat.Paint), f, s0 + .4f, s1 - .4f, 0, .8f, o1 - 1.1f, o1 - .3f, C(120, 84, 56)); for (float s = s0 + .5f; s < s1 - .7f; s += r.Range(.36f, .66f)) { d.Near(Mat.Paint).Box(f.P(s, .8f, o1 - .7f), f.dir, f.nrm, .3f, r.Range(.12f, .42f), .4f, r.Pick(goods), true); if (r.Next() < .6f) d.Near(Mat.Paint).Box(f.P(s, h - r.Range(.9f, 1.3f), o1 - .2f), f.dir, f.nrm, r.Range(.16f, .34f), .45f, .1f, r.Pick(goods), true); }
                d.Far(Mat.Sign).Box(f.P((s0 + s1) * .5f, h - .5f, (o0 + o1) * .5f), f.dir, f.nrm, 1.2f, .05f, .05f, White, true);
            }
            if (kind == 0) return; foreach (var (x0, x1, a, b) in new[] { (s0, s1, o1, o1), (s0, s0, o0, o1), (s1, s1, o1, o0) }) { Both(d.solid, f.P(x0, 0, a), f.P(x0, 2.4f, a), f.P(x1, 2.4f, b), f.P(x1, 0, b), White); }
        }

        /// Green shade net tied to poles.
        /// Whether a point of a front lies on a road or right at its edge.
        bool OnRoad(Vector3 local) { var p = W3(local); return ix.RoadGap(new Vector2(p.x, p.z)) < .35f; }
        bool Crosses(in Front f) { int n = Mathf.Max(2, Mathf.CeilToInt(f.W / 2)); for (int i = 0; i <= n; i++) if (OnRoad(f.P(f.W * i / n, 0, 0))) return true; return false; }
        void Netting(in Front f, float s0, float s1, float o, float h, Color32 c)
        {
            var r = new Rng(5); var m = d.Far(Mat.Paint); float ly = h, lo = 0; for (float s = s0; s < s1; s += 1.1f) { float y = h - r.Range(0, .32f), z = r.Range(-.16f, .16f), k = r.Range(.8f, 1.1f); Vector3 a = f.P(s, .05f, o + lo * .4f), b = f.P(s, ly, o + lo), e = f.P(s + 1.1f, y, o + z), g = f.P(s + 1.1f, .05f, o + z * .4f); var t = Shade(c, k); m.Panel(a, b, e, g, t); m.Panel(g, e, b, a, Shade(t, .75f)); d.solid.Panel(a, b, e, g, White); ly = y; lo = z; }
            for (float s = s0; s < s1; s += 4.4f) Post(f, s, h + .3f, o - .1f);
        }

        /// Wall of the nala bridge on the side towards the city, pasted over with film posters.
        void PosterWall(Vector3 a, Vector3 b, bool pasted)
        {
            var f = new Front(new Vector2(a.x, a.z), new Vector2(b.x, b.z), Vector3.zero); if (f.W < .1f) return; d.solid.Panel(f.P(0, 0, .1f), f.P(0, 1.7f, .1f), f.P(f.W, 1.7f, .1f), f.P(f.W, 0, .1f), White); Bar(d.Far(Mat.Paint), f, 0, f.W, 1.05f, 1.72f, -.13f, .1f, C(158, 152, 140)); Bar(d.Far(Mat.Paint), f, 0, f.W, .2f, 1.05f, -.02f, .1f, C(158, 152, 140)); if (pasted) Mark(f, f.W * .5f, .28f, .125f, f.W * .98f, Geo.Hash("film" + (int)(a.z * 7)) % 2 == 0 ? 239 : 247, 1.45f);
        }
    }
}
