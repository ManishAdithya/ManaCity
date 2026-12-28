using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Siddipet Road in Alwal, from the signal at Lothkunta to the railway overbridge, after street photographs of 2017 to 2025 (Mapillary contributors, CC BY-SA 4.0, reference only).
    /// West side: shop by shop in the photographed order, on plots fitted between the mapped lanes. East side: the stone wall of the cantonment with its trees; nothing behind the wall is modelled.
    /// Widths of shops and heights are measured from the photographs and are good to about two metres. Boards that cannot be read carry general words or an invented name.
    sealed partial class TileBuilder
    {
        /// Centre of the northbound carriageway: z, x.
        static readonly float[] Mid = { -717.5f, 3805.8f, -705, 3807, -692.8f, 3808.2f, -668.5f, 3813.1f, -655.3f, 3815.7f, -642.1f, 3818.2f, -617, 3823.8f, -591.9f, 3829.4f, -573.4f, 3833.6f, -546.3f, 3839.7f, -532.7f, 3842.8f, -505.2f, 3846.9f, -463.9f, 3853.1f, -422.5f, 3859.3f, -381.2f, 3865.5f, -326.1f, 3874.4f, -259.6f, 3885.3f, -193.1f, 3896.1f, -144.2f, 3904, -95.4f, 3911.8f, -54.5f, 3918.5f, -27.6f, 3922.9f, 34.7f, 3933.1f, 72, 3939.3f, 110.6f, 3946, 147, 3951.6f, 268.4f, 3971.6f, 300.3f, 3977.1f, 318.3f, 3980.9f };
        /// The point o metres west of the road's edge at this z.
        static Vector2 West(float z, float o)
        {
            int i = 2; while (i < Mid.Length - 2 && Mid[i] < z) i += 2; var a = new Vector2(Mid[i - 1], Mid[i - 2]); var b = new Vector2(Mid[i + 1], Mid[i]); var f = (b - a).normalized; return Vector2.LerpUnclamped(a, b, (z - a.y) / (b.y - a.y)) + new Vector2(-f.y, f.x) * ((z < -573.4f ? 3.4f : 4.5f) + o);
        }
        static bool Lothkunta(RoadEdge e, Vector3 p) => p.z > -712 && p.z < 336 && e.name == "Siddipet Road";
        /// The road over the railway north of the shops, a ramp with steel rails. Drawn level, as all the ground is.
        static bool Overbridge(RoadEdge e, Vector3 p) => p.z > 334 && p.z < 712 && p.x > 3980 && p.x < 4170 && e.name.Contains("Karimnagar");
        static bool Cantonment(RoadEdge e, Vector3 p, Vector3 r) => p.z > -488 && p.z < 318 && r.x > 0 && Lothkunta(e, p);

        // ---------------------------------------------------------------- the row of shops

        const string RowId = "alwal:";
        /// From z to z, set back from the road's edge, depth, height, storeys.
        static readonly (float z0, float z1, float set, float dep, float H, int lv, Action<TileBuilder, Building, Front> draw)[] Row =
        {
            (-684, -670.5f, 1.8f, 12, 9.8f, 3, (t, b, f) => t.MobileCorner(b, f)), (-663.5f, -654, 2.4f, 12, 7, 2, (t, b, f) => t.OrangeShop(b, f)), (-654, -640, 2.4f, 11, 7, 2, (t, b, f) => t.PlainRow(b, f, C(214, 188, 122), 41, true)),
            (-640, -627, 2.6f, 11, 10, 3, (t, b, f) => t.FramedBlock(b, f)), (-627, -614, 2.6f, 11, 8.8f, 2, (t, b, f) => t.Agarwal(b, f)), (-614, -608, 2.6f, 11, 7.4f, 2, (t, b, f) => t.Gopal(b, f)), (-608, -594.5f, 2.6f, 11, 8.2f, 2, (t, b, f) => t.Fashion(b, f)),
            (-563.6f, -556, 3.2f, 6, 5, 1, (t, b, f) => t.ConcreteBox(b, f)), (-556, -545, 3.2f, 9, 6.8f, 2, (t, b, f) => t.BankRow(b, f)), (-545, -533.8f, 4.6f, 10, 10.6f, 3, (t, b, f) => t.PosterHouse(b, f)), (-526.4f, -509, 3.2f, 11, 7.2f, 2, (t, b, f) => t.TiledArcade(b, f)), (-509, -500, 3.2f, 11, 8.6f, 2, (t, b, f) => t.Srikanth(b, f)), (-500, -489, 3.4f, 7, 3.5f, 1, (t, b, f) => t.LowShops(b, f)),
            (-343, -327, 5, 8, 4.3f, 1, (t, b, f) => t.AutoSpa(b, f)), (-188.6f, -177, 3.6f, 9, 4.7f, 1, (t, b, f) => t.Plywood(b, f)), (-177, -139, 3.6f, 9, 4.6f, 1, (t, b, f) => t.Tyres(b, f)), (-139, -130, 3.6f, 9, 4.9f, 1, (t, b, f) => t.Opticals(b, f)), (-130, -116, 3.6f, 10, 8, 2, (t, b, f) => t.GlassWork(b, f)), (-116, -97.2f, 3.6f, 11, 8.4f, 2, (t, b, f) => t.Fittings(b, f)),
            (-90.8f, -66, 3.6f, 13, 11, 3, (t, b, f) => t.HealthBlock(b, f)), (-66, -55.5f, 3.6f, 12, 8.2f, 2, (t, b, f) => t.Swetha(b, f)), (38, 47, 3.2f, 12, 9, 2, (t, b, f) => t.YellowWall(b, f)), (47, 62, 3.2f, 12, 11, 3, (t, b, f) => t.Mahal(b, f)), (62, 69.6f, 3.2f, 8, 4.4f, 1, (t, b, f) => t.StripedFront(b, f)),
            (77.8f, 88, 3.6f, 12, 9.8f, 3, (t, b, f) => t.ArchedWhite(b, f)), (88, 92.6f, 3.2f, 11, 8.8f, 2, (t, b, f) => t.Max(b, f)), (92.6f, 100, 3.2f, 11, 8.6f, 2, (t, b, f) => t.PinkArches(b, f)), (100, 107.2f, 3.2f, 11, 7.6f, 2, (t, b, f) => t.Bangles(b, f)), (115.2f, 136, 3.2f, 12, 9.6f, 2, (t, b, f) => t.Navya(b, f)), (136, 144.8f, 3.4f, 11, 7.8f, 2, (t, b, f) => t.BrickTop(b, f)),
            (151.4f, 189, 3.6f, 8, 4.1f, 1, (t, b, f) => t.StallRow(b, f)), (189, 204, 3.6f, 12, 10.6f, 3, (t, b, f) => t.BarBlock(b, f)), (204, 223, 3.6f, 12, 9.6f, 2, (t, b, f) => t.Salmon(b, f)), (232, 247, 4.6f, 12, 14.6f, 4, (t, b, f) => t.GlassBlock(b, f)), (250.6f, 256, 3.2f, 10, 8, 2, (t, b, f) => t.BlueFrame(b, f)), (256, 261, 3.2f, 10, 7.4f, 2, (t, b, f) => t.PhoneShops(b, f, 0)), (261, 266.6f, 3.2f, 10, 7, 2, (t, b, f) => t.PhoneShops(b, f, 1)), (274.8f, 291, 3.2f, 10, 10, 2, (t, b, f) => t.Furniture(b, f)),
        };
        internal static Building[] AlwalRow()
        {
            var r = new Building[Row.Length]; for (int i = 0; i < r.Length; i++)
            {
                var q = Row[i]; Vector2 a = West(q.z0, q.set), c = West(q.z1, q.set), f = (c - a).normalized, back = new Vector2(-f.y, f.x) * q.dep; Vector2 e = c + back, g = a + back; float W = Vector2.Distance(a, c);
                r[i] = new Building { id = RowId + i, kind = "commercial", name = "", levels = q.lv, height = q.H, estimated = true, front = 0, frontDist = q.set, main = true, area = W * q.dep, x = (a.x + e.x) * .5f, z = (a.y + e.y) * .5f, pts = new[] { a.x, a.y, c.x, c.y, e.x, e.y, g.x, g.y } };
            }
            return r;
        }
        void RowHouse(Building b) { Row[int.Parse(b.id.Substring(RowId.Length))].draw(this, b, Edge(b, 0)); }

        /// Walls, roof and a blank front. finish: 255 paint, 180 raw cement, 0 brick between concrete.
        MeshBuf Block(Building b, in Front f, Color32 paint, byte finish = 255) { Shell(b, b.height, b.levels, paint, 0); var c = paint; c.a = finish; Face(f, 0, f.W, 0, b.height, .005f, -1, 1, 1, c, .3f + b.z * .013f % 1); if (b.levels > 1) d.Put(Prop.Tanks, W3(f.P(f.W * .6f, b.height, -5)), Mathf.Repeat(b.z * 31, 360)); return d.Far(Mat.Paint); }

        /// Ground floor of n bays on a low step: open shops with goods under a rolled-up shutter, closed shutters (0), or glass fronts (negative cells).
        void Stores(in Front f, float s0, float s1, float G, params int[] goods)
        {
            int n = goods.Length; float w = (s1 - s0) / n; var con = d.Far(Mat.Concrete); var pt = d.Far(Mat.Paint); Bar(con, f, s0, s1, 0, .22f, 0, .9f, C(150, 142, 130));
            for (int i = 0; i < n; i++)
            {
                float a = s0 + i * w + .14f, c = s0 + (i + 1) * w - .14f, h = G - .5f; int g = goods[i]; Bar(con, f, s0 + i * w - .14f, s0 + i * w + .14f, 0, G, 0, .22f, C(166, 160, 150));
                if (g < 0) { Shop(f, a, c, .24f, G - .1f, -g, C(98, 96, 92)); continue; }
                if (g == 0) { var tone = Shutters[(int)(Geo.Hash("sh" + f.a.y + i) % 6)]; d.Far(Mat.Shutter).Panel(f.P(a, .22f, .05f), f.P(a, h, .05f), f.P(c, h, .05f), f.P(c, .22f, .05f), tone); Bar(pt, f, a, c, h, G, 0, .16f, Shade(tone, .8f)); continue; }
                Bar(pt, f, a, c, .22f, G, 0, .02f, C(32, 28, 25)); float mw = Mathf.Min(c - a, (h - .3f) * 1.5f); int m = Mathf.Max(1, Mathf.RoundToInt((c - a) / mw)); mw = Mathf.Min((c - a) / m, (h - .3f) * 1.5f); for (int k = 0; k < m; k++) Mark(f, a + (c - a) * (k + .5f) / m, .3f, .05f, mw - .03f, g, 1.5f); Bar(d.Far(Mat.Metal), f, a, c, h, h + .34f, .02f, .3f, C(132, 134, 136));
                Bar(d.Near(Mat.Paint), f, a + .3f, c - .3f, h - .09f, h - .04f, .3f, .36f, C(250, 246, 226)); if (g == 322) for (float s = a + .1f; s < c - .2f; s += .42f) { var k = Paints[(int)(Geo.Hash("cl" + s) % 24)]; if ((int)(s * 7) % 3 != 0) k = Shade(new[] { C(172, 48, 58), C(44, 70, 128), C(206, 168, 70), C(60, 116, 84), C(120, 66, 118) }[(int)(Geo.Hash("ct" + s) % 5)], 1); Bar(d.Near(Mat.Paint), f, s, s + .34f, h - 1 - s * 7 % .3f, h - .1f, .5f, .53f, k); }
                else if (g == 325) for (float s = a + .2f; s < c - .3f; s += .5f) Bar(d.Near(Mat.Paint), f, s, s + .07f, h - .85f, h - .06f, .44f, .46f, new[] { C(216, 186, 40), C(186, 48, 40), C(52, 130, 80) }[(int)(s * 5) % 3]);
            }
            Bar(con, f, s1 - .14f, s1 + .14f, 0, G, 0, .22f, C(166, 160, 150));
        }
        /// Board over a shop: a box in the board's colour with the lettering fitted into it. A cell below zero takes one of the invented names.
        void Fascia(in Front f, float s0, float s1, float y, float h, int cell, float aspect, Color32 bg, float o = .55f)
        {
            Bar(d.Far(Mat.Paint), f, s0 + .04f, s1 - .04f, y, y + h, o - .34f, o, bg); float w = Mathf.Min(s1 - s0 - .16f, (h - .08f) * aspect), k = (s0 + s1) * .5f; if (cell >= 0) { Mark(f, k, y + (h - w / aspect) * .5f, o + .015f, w, cell, aspect); return; }
            w = Mathf.Min(s1 - s0 - .12f, (h - .06f) * 4); int id = -1 - cell; float u = id % 4 * .25f, v = 1 - (id / 4 + 1) / 16f, y0 = y + (h - w * .25f) * .5f; d.Far(Mat.Sign).Quad(f.P(k - w * .5f, y0, o + .015f), f.P(k - w * .5f, y0 + w * .25f, o + .015f), f.P(k + w * .5f, y0 + w * .25f, o + .015f), f.P(k + w * .5f, y0, o + .015f), new Vector4(u + .002f, v + .002f), new Vector4(u + .002f, v + .0605f), new Vector4(u + .248f, v + .0605f), new Vector4(u + .248f, v + .002f), default, C(226, 222, 214));
        }
        /// Board standing out from the wall, read from both directions of the road.
        void Fin(in Front f, float s, float y, float o, float w, int cell, float aspect)
        {
            var p = f.a + new Vector2(f.dir.x, f.dir.z) * s; var n = new Vector2(f.nrm.x, f.nrm.z); var g = new Front(p + n * o, p + n * (o + w), O); var k = new Front(g.c, g.a, O); Bar(d.Far(Mat.Metal), g, -.04f, w + .04f, y - .04f, y + w / aspect + .04f, -.08f, .08f, Dark); Mark(g, w * .5f, y, .095f, w, cell, aspect); Mark(k, w * .5f, y, .095f, w, cell, aspect); foreach (float q in new[] { y + .3f, y + w / aspect - .3f }) Bar(d.Near(Mat.Metal), f, s - .03f, s + .03f, q, q + .05f, 0, o, Dark);
        }
        /// Windows in frames, with a sun shade over each and an air conditioner under some.
        void Windows(in Front f, float s0, float s1, float y, float h, int n, Color32 frame, Color32 glass, float seed = .3f)
        {
            float w = (s1 - s0) / n; for (int i = 0; i < n; i++) { float s = s0 + w * (i + .5f), k = Mathf.Repeat(seed * 7.3f + i * .37f, 1); Pane(f, s, y, Mathf.Min(w * .56f, 1.7f), h, frame, glass, k < .35f); Bar(d.Far(Mat.Concrete), f, s - w * .36f, s + w * .36f, y + h + .2f, y + h + .28f, 0, .5f, C(176, 170, 160)); }
        }
        /// Dark opening with a round top.
        void Arch(in Front f, float s, float y, float w, float h, float o, Color32 c)
        {
            var m = d.Far(Mat.Paint); float r = w * .5f, e = y + h - r; m.Panel(f.P(s - r, y, o), f.P(s - r, e, o), f.P(s + r, e, o), f.P(s + r, y, o), c); for (int i = 0; i < 6; i++) { float a = Mathf.PI * (1 - i / 6f), b = Mathf.PI * (1 - (i + 1) / 6f); m.Panel(f.P(s + Mathf.Cos(a) * r, e - .01f, o), f.P(s + Mathf.Cos(a) * r, e + Mathf.Sin(a) * r + .01f, o), f.P(s + Mathf.Cos(b) * r, e + Mathf.Sin(b) * r, o), f.P(s + Mathf.Cos(b) * r, e - .01f, o), c); }
        }
        /// Balcony: slab, solid parapet and the shade behind it.
        void Balcony(in Front f, float s0, float s1, float y, float o, float rail, Color32 c) { var m = d.Far(Mat.Paint); Bar(m, f, s0, s1, y - .16f, y, 0, o, Shade(c, .9f)); Bar(m, f, s0, s1, y, y + rail, o - .1f, o, c); Bar(m, f, s0, s0 + .1f, y, y + rail, 0, o, c); Bar(m, f, s1 - .1f, s1, y, y + rail, 0, o, c); }
        /// Roof hoarding or bare steel lattice on the front f, y0 to y1, with struts behind it.
        void Lattice(Front f, float s0, float s1, float y0, float y1, float o, float drop, bool torn)
        {
            var m = d.Far(Mat.Metal); var k = C(62, 60, 60); int n = Mathf.Max(2, Mathf.RoundToInt((s1 - s0) / 1.7f)), q = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / 1.5f)); for (int i = 0; i <= n; i++) { float s = Mathf.Lerp(s0, s1, i / (float)n); Bar(m, f, s - .04f, s + .04f, y0 - drop, y1, o - .04f, o + .04f, k); if (i % 2 == 0) { Strut(m, f.P(s, y1 - .4f, o), f.P(s, y0 - drop, o - 2.4f), .07f, k); Strut(m, f.P(s, (y0 + y1) * .5f, o), f.P(s, y0 - drop, o - 1.5f), .05f, k); } }
            for (int j = 0; j <= q; j++) { float y = Mathf.Lerp(y0, y1, j / (float)q); Bar(m, f, s0, s1, y - .03f, y + .03f, o - .03f, o + .03f, k); } if (!torn) return;
            var pt = d.Far(Mat.Paint); var pale = C(206, 204, 200); void Rag(float a, float b, float c, float e, Color32 t) { pt.Panel(f.P(a, c, o + .05f), f.P(a, e, o + .05f), f.P(b, e, o + .05f), f.P(b, c + .3f, o + .05f), t); pt.Panel(f.P(b, c + .3f, o + .04f), f.P(b, e, o + .04f), f.P(a, e, o + .04f), f.P(a, c, o + .04f), t); }
            Rag(s0, s1, y1 - .7f, y1, pale); Rag(s1 - .8f, s1, y0 + 1.6f, y1, C(222, 222, 220)); Rag(s1 - .7f, s1 - .1f, y0 + 1, y0 + 2.2f, C(150, 46, 48)); Rag(s0 + (s1 - s0) * .4f, s0 + (s1 - s0) * .46f, y1 - 2.6f, y1 - .6f, C(150, 50, 60)); Rag(s0 + (s1 - s0) * .62f, s0 + (s1 - s0) * .66f, y1 - 3.4f, y1 - .6f, C(56, 54, 58));
        }
        /// A front across the verge at z that faces south, towards traffic going to Alwal; o0 is its left end, further from the road.
        Front Across(float z, float o0, float o1) => new Front(West(z, o0), West(z, o1), O);
        void Post(Vector2 at, float h, float r = .05f) { var p = new Vector3(at.x, 0, at.y); d.Far(Mat.Metal).Box(L(p), Vector3.right, Vector3.forward, r * 2, h, r * 2, C(112, 112, 110)); d.posts.Add((p, r + .03f, Mathf.Min(h, 4))); }

        void MobileCorner(Building b, Front f)
        {
            var pt = Block(b, f, C(192, 176, 146)); float W = f.W; Stores(f, 0, W, 3, 324, 0, 322, 325); Fascia(f, 0, W * .26f, 2.9f, 2.3f, 257, 1.3f, C(222, 74, 34)); Fascia(f, W * .27f, W * .5f, 2.9f, 1.1f, -14, 4, C(60, 60, 64)); Fascia(f, W * .5f, W, 2.9f, .9f, -31, 4, C(180, 90, 40)); Board(f, W * .4f, 4.2f, .5f, 2.5f, 258, .95f); Fascia(f, 0, W * .27f, 5.4f, 1.7f, 299, 1.7f, C(52, 112, 168)); Bar(pt, f, W * .62f, W * .8f, 4.3f, 6.2f, .02f, .3f, C(204, 150, 50));
            Windows(f, W * .3f, W, 4.6f, 1.5f, 3, C(120, 108, 90), C(44, 46, 50)); Windows(f, 0, W, 7.4f, 1.5f, 4, C(120, 108, 90), C(44, 46, 50), .7f); Bar(d.Far(Mat.Concrete), f, 0, W, 6.7f, 6.85f, 0, .6f, Grey);
        }
        void OrangeShop(Building b, Front f)
        {
            var pt = Block(b, f, C(206, 200, 188)); float W = f.W; Stores(f, 0, W, 3, -324, -324, 0); Bar(pt, f, 0, W, 3, 6.3f, 0, .5f, C(226, 88, 32)); Mark(f, W * .56f, 3.5f, .52f, 5, 260, 2); Bar(pt, f, 0, W, 6.3f, 6.6f, 0, .6f, C(178, 60, 22)); Fascia(f, .2f, W - .2f, 2.1f, 1, 329, 3, C(236, 224, 196), 1); Board(f, W * .5f, 7.2f, .3f, W - .6f, 259, 2);
            foreach (float s in new[] { .6f, W * .5f, W - .6f }) Strut(d.Far(Mat.Metal), f.P(s, 11, .1f), f.P(s, 7, -2.2f), .07f, Dark);
        }
        void PlainRow(Building b, Front f, Color32 paint, int seed, bool hoarding)
        {
            var pt = Block(b, f, paint); float W = f.W; Stores(f, 0, W, 2.9f, 325, 0, 322, 326); for (int i = 0; i < 4; i++) Fascia(f, i * W / 4, (i + 1) * W / 4, 2.9f, 1, -1 - (seed + i * 11) % 64, 4, C(70, 70, 74)); Windows(f, 0, W, 4.7f, 1.4f, 4, Shade(paint, .7f), C(46, 48, 52), .2f); Fascia(f, W * .5f, W * .8f, 4.2f, 1.1f, -1 - (seed + 7) % 64, 4, C(200, 196, 180), .9f);
            if (hoarding) { var g = Across(b.z + 1, 9, 3); Lattice(g, 0, g.W, b.height + .8f, b.height + 3, 0, .8f, false); Bar(pt, g, -.1f, g.W + .1f, b.height + .9f, b.height + 3, .02f, .1f, C(212, 210, 204)); }
        }
        void FramedBlock(Building b, Front f)
        {
            var pt = Block(b, f, C(212, 198, 170)); float W = f.W; var brown = C(74, 58, 48); Stores(f, 0, W, 3, 0, 326, 0, 0); foreach (float s in new[] { 0f, W * .5f - .4f, W - .8f }) Bar(pt, f, s, s + .8f, 0, 10.6f, 0, .5f, brown); Bar(pt, f, 0, W, 9.4f, 10.6f, 0, .5f, brown); Bar(pt, f, 0, W, 3, 3.5f, 0, .5f, brown);
            for (int i = 0; i < 2; i++) { float a = i * W * .5f + 1.1f, c = (i + 1) * W * .5f - .9f; Bar(pt, f, a, c, 3.9f, 9, 0, .2f, C(224, 214, 190)); Bar(pt, f, a + .3f, c - .3f, 4.2f, 6.4f, .2f, .24f, C(168, 196, 206)); Bar(pt, f, a + .3f, c - .3f, 6.7f, 8.8f, .2f, .24f, C(196, 146, 128)); }
            Bar(pt, f, W * .48f, W * .86f, 2.2f, 4.1f, .7f, .95f, C(232, 240, 230)); Fascia(f, .8f, W * .46f, 2.5f, .9f, -19, 4, C(90, 80, 70), .8f);
        }
        void Agarwal(Building b, Front f)
        {
            var pt = Block(b, f, C(150, 150, 142)); float W = f.W, m = W * .5f; Stores(f, 0, W, 3, 0, 326, 325, 325); Bar(pt, f, 0, W, 3.9f, 6.2f, 0, .03f, C(58, 72, 66)); Balcony(f, 0, W, 3.6f, 1.2f, .95f, C(176, 170, 156)); Bar(d.Far(Mat.Paint), f, m - 1.3f, m - .4f, 3.7f, 5.8f, .03f, .1f, C(104, 40, 40)); Bar(pt, f, 0, m + .4f, 6.1f, 8.9f, .5f, 1.2f, C(92, 158, 192)); Mark(f, m * .5f + .2f, 6.15f, 1.22f, m + .2f, 265, 2.6f); Bar(pt, f, m + .5f, W, 6.3f, 8.7f, .5f, 1.1f, C(214, 214, 208));
            Fascia(f, m - .4f, W, 2.7f, 2.4f, 262, 2.7f, C(150, 26, 34), 1.5f); Fascia(f, .2f, m - .8f, 3.7f, .7f, -47, 4, C(120, 170, 190), 1.32f);
        }
        void Gopal(Building b, Front f)
        {
            var pt = Block(b, f, C(122, 118, 112), 180); float W = f.W; Stores(f, 0, W, 2.9f, 322, 322); Fascia(f, .2f, W - 1, 2.9f, 2.4f, 263, 1.7f, C(184, 28, 38), .9f); Windows(f, 0, W, 5.6f, 1.2f, 2, C(96, 92, 86), C(34, 36, 40)); for (float s = .3f; s < W; s += .22f) Bar(d.Near(Mat.Metal), f, s, s + .03f, 5.5f, 6.9f, .3f, .33f, C(66, 62, 58));
        }
        void Fashion(Building b, Front f)
        {
            var pt = Block(b, f, C(208, 206, 198)); float W = f.W; Stores(f, 0, W, 3, 325, 322, 322, 322); Fascia(f, 0, 3.4f, 3, 1.5f, -6, 4, C(170, 178, 176)); Windows(f, 0, 4.4f, 5.2f, 1.6f, 1, C(80, 78, 74), C(36, 38, 42), .9f); Bar(d.Far(Mat.Metal), f, 3.7f, 7.7f, 3, 7, .3f, .6f, C(60, 58, 58)); Mark(f, 5.7f, 3.1f, .62f, 3.8f, 264, 1); Fascia(f, 7.8f, 11, 3.2f, 1.7f, 261, 2, C(32, 44, 94), .8f); Fascia(f, 11.1f, W, 3.1f, 1.3f, -23, 4, C(176, 46, 38), .7f);
            pt.Panel(f.P(8, 5, 1), f.P(8.2f, 8.1f, .2f), f.P(10.8f, 8.4f, .2f), f.P(10.4f, 4.6f, .9f), C(28, 104, 80)); Bar(d.Far(Mat.Paint), f, 0, W, 7.4f, 9, 0, .5f, C(222, 222, 216)); Bar(d.Far(Mat.Block), f, W - 2.6f, W, 8.2f, 9.6f, -1, 0, C(156, 92, 70));
            var g = Across(-597.4f, 11.6f, 3.2f); Lattice(g, 0, g.W, 10.4f, 15.3f, 0, 2.2f, false); Bar(d.Far(Mat.Metal), g, -.1f, g.W + .1f, 10.3f, 15.3f, .03f, .12f, C(196, 194, 188)); Mark(g, g.W * .5f, 10.45f, .14f, 8.3f, 256, 1.75f); var k = new Front(g.c, g.a, O); Mark(k, k.W * .5f, 10.45f, .06f, 8.3f, 256, 1.75f); for (int i = 0; i < 4; i++) Strut(d.Near(Mat.Metal), g.P(1 + i * 2.1f, 15.3f, .1f), g.P(1 + i * 2.1f, 15.8f, 1), .05f, Dark);
        }
        void ConcreteBox(Building b, Front f)
        {
            var pt = Block(b, f, C(146, 142, 134), 180); float W = f.W; Stores(f, 0, W, 2.8f, 325, 325, 0); Bar(d.Far(Mat.Concrete), f, -.3f, W + .3f, 3, 5.1f, -.2f, 1.5f, C(150, 146, 138)); Fascia(f, W * .6f, W, 2.5f, .9f, -37, 4, C(80, 82, 86), .8f); for (float s = .5f; s < 3.6f; s += .36f) for (int j = 0; j < 3; j++) Bar(d.Near(Mat.Paint), f, s, s + .24f, 1.6f + j * .34f, 1.9f + j * .34f, 1.2f, 1.24f, new[] { C(206, 60, 48), C(224, 186, 60), C(70, 140, 80), C(60, 100, 170) }[(int)(s * 9 + j) % 4]); Bar(pt, f, 3.9f, 5.3f, 5.2f, 6.8f, -.9f, -.8f, C(48, 50, 56));
        }
        void BankRow(Building b, Front f)
        {
            var pt = Block(b, f, C(188, 184, 172)); float W = f.W; Stores(f, 0, W, 2.9f, 0, 326, 0); Bar(pt, f, 0, .8f, 2.6f, 6.4f, .3f, .7f, C(214, 212, 206)); Fascia(f, .9f, 7.6f, 3.9f, 2.2f, 266, 3, C(196, 134, 44), .7f); Fascia(f, 7.8f, W, 3, 1.2f, -52, 4, C(180, 186, 188)); Windows(f, 7.8f, W, 4.6f, 1.3f, 1, C(130, 124, 114), C(48, 50, 54)); Bar(pt, f, 4.4f, 6.8f, 1, 2.4f, 1.1f, 1.14f, C(216, 210, 196));
        }
        void PosterHouse(Building b, Front f)
        {
            var pt = Block(b, f, C(212, 196, 162)); float W = f.W; Stores(f, 0, W, 2.9f, 0, 0, 325); for (int i = 0; i < 3; i++) Fascia(f, i * W / 3, (i + 1) * W / 3, 2.9f, .95f, -1 - (9 + i * 17) % 64, 4, C(96, 150, 178)); Windows(f, 0, W, 4.6f, 1.4f, 3, C(170, 154, 122), C(50, 52, 56)); Windows(f, 0, W, 7.7f, 1.4f, 3, C(170, 154, 122), C(50, 52, 56), .6f); Balcony(f, W * .5f, W, 6.9f, 1.1f, .8f, C(196, 180, 146));
            var g = Edge(b, 3); Bar(pt, g, .3f, g.W - .2f, 3.7f, 7, 0, .03f, C(214, 214, 206)); Mark(g, g.W * .5f, 4.2f, .04f, 7, 267, 4); Mark(g, g.W - 2.7f, .7f, .05f, 3.6f, 239, 1.45f); Mark(g, g.W - 6.4f, .6f, .05f, 3.4f, 247, 1.45f);
        }
        void TiledArcade(Building b, Front f)
        {
            var pt = Block(b, f, C(214, 206, 186)); float W = f.W; Stores(f, 0, W, 2.9f, -322, 0, 325, 0, 326); Fascia(f, 0, W * .16f, 3, 1.6f, -44, 4, C(70, 130, 180)); Fascia(f, W * .17f, W * .58f, 2.9f, 1.6f, 268, 4.5f, C(44, 44, 44), .8f); Fascia(f, W * .59f, W * .82f, 2.9f, 1.4f, 269, 2.6f, C(60, 140, 204), .7f); Fascia(f, W * .83f, W, 2.9f, 1.2f, -9, 4, C(190, 170, 60), .7f);
            for (int i = 0; i < 4; i++) { float s = W * .1f + i * 2; Arch(f, s, 4.7f, 1.55f, 2.1f, .03f, C(54, 48, 42)); Bar(pt, f, s - .9f, s - .78f, 4.6f, 6.1f, 0, .2f, C(230, 224, 206)); } Windows(f, W * .56f, W, 4.8f, 1.4f, 3, C(170, 160, 138), C(50, 52, 56));
            var tile = C(142, 74, 58); var m = d.Far(Mat.Iron); m.Panel(f.P(-.3f, 7, 1), f.P(-.3f, 9.4f, -4), f.P(W + .3f, 9.4f, -4), f.P(W + .3f, 7, 1), tile); m.Panel(f.P(W + .3f, 6.9f, 1), f.P(W + .3f, 9.3f, -4), f.P(-.3f, 9.3f, -4), f.P(-.3f, 6.9f, 1), Shade(tile, .6f)); var g = Edge(b, 3); pt.Panel(g.P(g.W - 4, 7.1f, .03f), g.P(g.W - 4, 9.3f, .03f), g.P(g.W, 7.1f, .03f), g.P(g.W, 7.1f, .03f), C(214, 206, 186)); Bar(pt, g, .3f, 6, 3.4f, 6.6f, 0, .03f, C(226, 224, 216)); Mark(g, 3.1f, 4, .04f, 5, 267, 4);
        }
        void Srikanth(Building b, Front f)
        {
            var pt = Block(b, f, C(206, 196, 184)); float W = f.W; var white = C(226, 224, 216); Stores(f, 0, W, 2.9f, 322, 322, -322); Fascia(f, 0, W * .55f, 2.9f, 1.9f, 270, 2, C(168, 34, 44), .8f); Fascia(f, W * .56f, W, 2.9f, 1.1f, -28, 4, C(214, 176, 60), .8f); Bar(pt, f, 0, W, 4.9f, 6.6f, 0, .03f, C(92, 78, 70)); foreach (float s in new[] { .1f, W * .33f, W * .66f, W - .4f }) Bar(pt, f, s, s + .3f, 4.8f, 6.8f, 0, .8f, C(196, 170, 156)); Rail(f, .1f, W - .1f, 4.6f, .9f);
            Bar(pt, f, -.2f, W + .3f, 6.7f, 8.9f, 0, 1.6f, white); for (float s = 1; s < W - 1; s += 2.6f) Bar(pt, f, s, s + 1.8f, 7.3f, 7.55f, 1.6f, 1.62f, C(70, 62, 58));
        }
        void LowShops(Building b, Front f)
        {
            Block(b, f, C(120, 60, 52)); float W = f.W; Stores(f, 0, W, 2.6f, 322, 325, 0); Fascia(f, 0, W * .38f, 2.5f, 1.6f, 271, 2.4f, C(204, 172, 40), .9f); Fascia(f, W * .39f, W * .72f, 2.5f, 1.4f, 272, 2.6f, C(176, 32, 42), .9f); Fascia(f, W * .73f, W, 2.3f, 1.4f, 273, 2.4f, C(166, 136, 58), 1.1f);
        }
        void AutoSpa(Building b, Front f)
        {
            var pt = Block(b, f, C(218, 216, 208)); float W = f.W; var red = C(178, 60, 46); Bar(pt, f, .6f, 5.4f, .1f, 2.8f, 0, .03f, C(52, 48, 46)); Bar(pt, f, 0, 6.4f, 3, 5, 0, .4f, red); Mark(f, 3.2f, 3.1f, .42f, 5.4f, 276, 3); foreach (float s in new[] { 7.2f, 11.4f }) { d.Far(Mat.Shutter).Panel(f.P(s, .1f, .05f), f.P(s, 2.8f, .05f), f.P(s + 3.6f, 2.8f, .05f), f.P(s + 3.6f, .1f, .05f), C(150, 152, 156)); Bar(pt, f, s - .4f, s, 0, 4.4f, 0, .4f, red); } Bar(pt, f, 6.8f, W, 2.9f, 4.7f, 0, .5f, C(186, 190, 194)); Bar(pt, f, W - .4f, W, 0, 4.7f, 0, .5f, red);
            { var p = Across(-337.5f, 3.6f, 2.1f); Bar(d.Far(Mat.Metal), p, -.04f, 1.6f, 1.4f, 3.1f, -.06f, .02f, Dark); Mark(p, .78f, 1.5f, .03f, 1.55f, 277, 1); Post(West(-337.5f, 3.6f), 5.6f); Post(West(-337.5f, 2.1f), 5.6f); Bar(d.Far(Mat.Metal), p, -.04f, 1.6f, 3.4f, 5.6f, -.06f, .02f, C(214, 218, 222)); Mark(p, .78f, 4, .03f, 1.5f, 278, 1.7f); }
            { var p = Across(-325.5f, 8, 3); Bar(pt, p, 0, p.W, 0, 2, -.2f, 0, C(206, 204, 196)); Bar(d.Far(Mat.Metal), p, 0, p.W, 2.3f, 5.2f, -.1f, .02f, C(206, 210, 212)); Mark(p, p.W * .5f, 2.4f, .03f, 4.6f, 278, 1.7f); d.solid.Panel(p.P(0, 0, 0), p.P(0, 2, 0), p.P(p.W, 2, 0), p.P(p.W, 0, 0), White); }
            d.Put(Prop.Hatch, W3(f.P(3, .02f, 2.6f)), Yaw(f.nrm) + 6); d.Put(Prop.Suv, W3(f.P(9, .02f, 2.4f)), Yaw(-f.nrm) - 4);
        }
        void Plywood(Building b, Front f)
        {
            Block(b, f, C(170, 164, 152)); float W = f.W; Stores(f, 0, W, 3, 326, 323, 326); Fascia(f, 0, W * .3f, 3, 1.7f, -58, 4, C(60, 128, 116), .9f); Fascia(f, W * .31f, W, 3, 1.9f, 279, 3.4f, C(200, 226, 224), .9f); for (int i = 0; i < 6; i++) Bar(d.Near(Mat.Paint), f, W * .72f + i * .24f, W * .72f + i * .24f + .2f, .2f, 2.2f - i * .1f, .6f, .66f, i % 2 == 0 ? C(176, 128, 78) : C(148, 98, 60));
        }
        void Tyres(Building b, Front f)
        {
            var pt = Block(b, f, C(150, 148, 142)); float W = f.W; Stores(f, 0, W, 3, 323, 323, 0, 323, 326, 0, 0, 326, 0); var grey = C(136, 140, 144); Bar(pt, f, 0, W * .62f, 3, 4.9f, 0, .9f, grey); Mark(f, 4.4f, 3.1f, .92f, 7, 280, 4); foreach (float s in new[] { 11.6f, 16.2f, 20.8f }) { Bar(pt, f, s - 2.1f, s + 2.1f, 3.1f, 4.8f, .9f, .92f, C(160, 164, 168)); Ring(f, s, 3.95f, .93f, .74f, C(74, 78, 84)); Ring(f, s, 3.95f, .94f, .5f, C(150, 154, 158)); } for (int i = 0; i < 3; i++) Fascia(f, W * .62f + i * W * .126f, W * .62f + (i + 1) * W * .126f, 2.9f, 1.2f, -1 - (15 + i * 13) % 64, 4, C(120, 122, 126), .7f);
            var r = new Rng(77); for (int i = 0; i < 7; i++) { var at = W3(f.P(1 + i * 1.9f, 0, 1.3f)); int n = 2 + r.Int(4); for (int k = 0; k < n; k++) d.Put(Prop.Tyre, at + Vector3.up * k * .2f, r.Range(0, 360)); }
        }
        void Ring(Front f, float s, float y, float o, float r, Color32 c) { var m = d.Far(Mat.Paint); for (int i = 0; i < 12; i += 2) { Vector3 P(int k) { float a = -k * Mathf.PI / 6; return f.P(s + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, o); } m.Panel(f.P(s, y, o), P(i), P(i + 1), P(i + 2), c); } }
        void Opticals(Building b, Front f)
        {
            var pt = Block(b, f, C(150, 140, 128)); float W = f.W; Stores(f, 0, W, 2.9f, -199, -199); foreach (float s in new[] { 0f, W * .5f - .3f, W - .5f }) Bar(pt, f, s, s + .5f, 0, 3, 0, .4f, C(150, 48, 42)); Fascia(f, 0, W, 2.9f, 2.6f, 281, 2.5f, C(196, 30, 40), 1.1f); d.Far(Mat.Iron).Panel(f.P(0, 2.5f, 1.7f), f.P(0, 2.9f, .4f), f.P(W, 2.9f, .4f), f.P(W, 2.5f, 1.7f), C(134, 62, 48));
        }
        void GlassWork(Building b, Front f)
        {
            var pt = Block(b, f, C(182, 166, 138), 180); float W = f.W; Stores(f, 0, W, 2.9f, 325, -34, 326, 0); Fascia(f, 0, 3, 2.9f, 1.8f, -11, 4, C(48, 104, 164), .8f); Fascia(f, 3.1f, W * .62f, 2.9f, 1.9f, 282, 2.8f, C(200, 220, 228), .9f); Fascia(f, W * .63f, W, 2.9f, 1.3f, -34, 4, C(150, 160, 160), .7f); Balcony(f, 0, W * .55f, 4.95f, 1.1f, .9f, C(168, 152, 126)); Bar(pt, f, .4f, W * .5f, 5, 7, 0, .03f, C(64, 56, 48)); Windows(f, W * .6f, W, 5.4f, 1.3f, 2, C(130, 116, 94), C(40, 42, 46)); Bar(d.Far(Mat.Concrete), f, -.2f, W + .2f, 7.4f, 7.6f, 0, 1.2f, C(160, 150, 132));
        }
        void Fittings(Building b, Front f)
        {
            var pt = Block(b, f, C(222, 222, 216)); float W = f.W, m = W * .3f; Stores(f, 0, W, 2.9f, 326, 0, -86, -86, 0); Fascia(f, 0, m, 3, 2.4f, -3, 4, C(44, 104, 160), .8f); d.Far(Mat.Iron).Panel(f.P(-.2f, 5.3f, 2.2f), f.P(-.2f, 6.1f, .1f), f.P(m, 6.1f, .1f), f.P(m, 5.3f, 2.2f), C(110, 112, 118));
            Bar(pt, f, m, W, 5.4f, 8.2f, 0, .3f, C(60, 140, 196)); for (int i = 0; i < 3; i++) Mark(f, m + (W - m) * (i + .5f) / 3, 5.6f, .32f, (W - m) / 3 - .2f, 283, 2.2f); Bar(pt, f, m, W, 4.3f, 5.4f, 0, .6f, C(190, 58, 48)); Bar(pt, f, m + (W - m) * .3f, W, 4.35f, 5.35f, .6f, .62f, C(206, 200, 194)); Fascia(f, m, W, 2.9f, 1.4f, 284, 4.5f, C(28, 108, 116), .9f);
            var k = C(46, 46, 52); var q = d.Far(Mat.Iron); q.Panel(f.P(m - .2f, 8.1f, 1.5f), f.P(m - .2f, 9.8f, -1), f.P(W + .2f, 9.8f, -1), f.P(W + .2f, 8.1f, 1.5f), k); q.Panel(f.P(W + .2f, 8, 1.5f), f.P(W + .2f, 9.7f, -1), f.P(m - .2f, 9.7f, -1), f.P(m - .2f, 8, 1.5f), k);
        }
        void HealthBlock(Building b, Front f)
        {
            var pt = Block(b, f, C(214, 214, 210)); float W = f.W; var dark = C(48, 50, 54); Stores(f, 0, W, 3, 326, 325, 0, 325, 322, 0, 325); Fascia(f, 0, 6, 3, 2.2f, 288, 1.8f, C(60, 132, 182), .8f); Fascia(f, 6.1f, 12, 3, 2, 287, 1.5f, C(206, 160, 144), .8f); Fascia(f, 12.1f, 16, 3, 1.9f, -20, 4, C(206, 206, 200), .8f); Fascia(f, 16.1f, W, 3, 2, 287, 1.5f, C(104, 60, 116), .8f);
            for (int j = 0; j < 2; j++) { float y = 5.5f + j * 2.7f; Bar(pt, f, 0, W, y, y + 1.7f, 0, .03f, dark); for (float s = 0; s < W; s += 2.06f) Bar(pt, f, s, s + .26f, y - .5f, y + 2.2f, 0, .6f, C(206, 204, 198)); Bar(pt, f, 0, W, y - .3f, y - .1f, 0, .8f, C(190, 186, 178)); for (float s = .5f; s < W; s += .3f) Bar(d.Near(Mat.Metal), f, s, s + .03f, y, y + 1, .5f, .53f, C(96, 96, 98)); }
            for (int i = 0; i < 6; i++) Bar(pt, f, i * W / 6 + .1f, (i + 1) * W / 6 - .1f, 10.4f, 12.2f, .2f, .6f, new[] { C(214, 196, 90), C(226, 206, 196), C(206, 176, 176), C(224, 222, 206), C(196, 200, 214), C(222, 208, 180) }[i]);
            var g = Edge(b, 3); Bar(pt, g, 0, g.W, 3, 10.8f, 0, .02f, C(222, 222, 218)); Bar(d.Far(Mat.Metal), g, g.W - 4.9f, g.W - .5f, 5.2f, 8.2f, .02f, .3f, Dark); Mark(g, g.W - 2.7f, 5.3f, .32f, 4.2f, 285, 1.5f); Mark(g, g.W - 2.6f, 3.2f, .1f, 2.6f, 287, 1.5f);
            var h = Across(-86.5f, 14.5f, 3.9f); Lattice(h, 0, h.W, 12, 19.6f, 0, 1, true); var h2 = new Front(West(-86.5f, 4), West(-72, 4), O); Lattice(h2, 0, h2.W, 12.4f, 19.4f, 0, 1.4f, false);
        }
        void Swetha(Building b, Front f)
        {
            var pt = Block(b, f, C(196, 192, 184), 180); float W = f.W; Stores(f, 0, W, 3, 325, 0, 325); Fascia(f, 0, W * .5f, 3, 2.3f, 286, 2.4f, C(228, 226, 220), .9f); Fascia(f, W * .51f, W, 2.9f, 3, 287, 1.5f, C(74, 42, 96), 1.1f); Bar(pt, f, 0, W, 5.9f, 7.4f, 0, .03f, C(50, 50, 54)); foreach (float s in new[] { 0f, W * .33f, W * .66f, W - .3f }) Bar(pt, f, s, s + .3f, 5.4f, 8.2f, 0, .5f, C(206, 202, 194)); Fin(f, W - .6f, 2.8f, .5f, 2.2f, 286, 2.4f); Fin(f, W - .6f, 3.8f, .5f, 2.2f, 287, 1.5f);
        }
        /// Seven storeys of flats over a bank and a row of shops, set back behind trees.
        void CreamFlats(Building b)
        {
            const float H = 24.6f, S = 3.35f; var cream = C(226, 212, 176); var tan = C(206, 180, 118); var white = C(234, 228, 212); Shell(b, H, 7, cream, 0, 1); var pt = d.Far(Mat.Paint); foreach (int e in new[] { 1, 0 })
            {
                var f = Edge(b, e); float W = f.W; int n = Mathf.RoundToInt(W / 3.6f); float w = W / n; Face(f, 0, W, 0, H, .005f, -1, 1, 1, cream, .3f); Bar(pt, f, 0, W, 4.2f, 10.6f, 0, .06f, tan); for (float y = 4.8f; y < 10.6f; y += .6f) Bar(d.Near(Mat.Paint), f, 0, W, y, y + .04f, .06f, .08f, Shade(tan, .8f));
                for (int j = 1; j < 7; j++) { float y = 1.3f + j * S; Bar(pt, f, 0, W, y - .75f, y - .6f, 0, .28f, white); for (int i = 0; i < n; i++) { float s = (i + .5f) * w; int k = (i * 7 + j * 5) % 9; if (j == 6) Arch(f, s, y, 1.7f, 1.9f, .1f, C(58, 56, 54)); else if (i % 4 == 1) { Bar(pt, f, s - 1.2f, s + 1.2f, y - .5f, y + 1.8f, .05f, .09f, C(70, 64, 56)); Balcony(f, s - 1.3f, s + 1.3f, y - .5f, .9f, .8f, white); if (k == 3) Bar(pt, f, s - 1.2f, s + 1.2f, y + .5f, y + 1.7f, .8f, .84f, C(40, 112, 78)); } else { Pane(f, s, y, 1.4f, 1.35f, white, C(56, 58, 62), k < 4); Bar(pt, f, s - 1, s + 1, y + 1.6f, y + 1.7f, 0, .5f, white); } } }
                Bar(pt, f, -.2f, W + .2f, H - .5f, H - .2f, 0, .7f, white); Bar(pt, f, 0, W, H, H + 1, -.2f, .02f, white); for (int i = 0; i < 3; i++) { float s = W * (.12f + i * .38f), y = H + .2f; if (s + 2.4f > W) continue; pt.Panel(f.P(s - 2.4f, y, .3f), f.P(s, y + 1.9f, .3f), f.P(s, y + 1.9f, .3f), f.P(s + 2.4f, y, .3f), white); pt.Panel(f.P(s + 2.4f, y, .1f), f.P(s, y + 1.9f, .1f), f.P(s, y + 1.9f, .1f), f.P(s - 2.4f, y, .1f), white); }
                if (e != 1) continue; Stores(f, 0, W, 3, -86, -86, -324, 325, 0, 322, 325, 0, -34, 0, 325, 0); Fascia(f, 0, 13, 3, 1.5f, 289, 6, C(28, 62, 126), .9f); for (int i = 0; i < 7; i++) Fascia(f, 13.2f + i * (W - 13.2f) / 7, 13.2f + (i + 1) * (W - 13.2f) / 7, 3, 1.2f, -1 - (i * 19 + 3) % 64, 4, C(90, 60, 56), .8f); Apron(f, 6);
            }
        }
        void YellowWall(Building b, Front f)
        {
            var pt = Block(b, f, C(196, 190, 176), 180); float W = f.W; Stores(f, 0, W, 2.9f, 322, 322); d.Far(Mat.Iron).Panel(f.P(0, 2.5f, 2.2f), f.P(0, 3.2f, .1f), f.P(W, 3.2f, .1f), f.P(W, 2.5f, 2.2f), C(186, 84, 62)); Fascia(f, .2f, W - .4f, 3.5f, 2.4f, -40, 4, C(214, 210, 198), .7f); Windows(f, 0, W, 6.4f, 1.3f, 2, C(150, 144, 130), C(44, 46, 50));
            var g = Edge(b, 3); Bar(pt, g, 0, g.W, 3, 7.7f, 0, .03f, C(204, 168, 62)); Bar(pt, g, g.W * .28f, g.W - .8f, 3.6f, 5.4f, .03f, .04f, C(44, 88, 128)); Bar(pt, g, g.W * .33f, g.W * .7f, 4.3f, 4.9f, .04f, .05f, C(196, 176, 90)); Bar(pt, g, 0, g.W, 0, 3, 0, .03f, C(196, 188, 172));
        }
        void Mahal(Building b, Front f)
        {
            var pt = Block(b, f, C(150, 142, 130), 180); float W = f.W; var cem = C(158, 150, 138); Stores(f, 0, W, 3, 326, 0, -86, 325); Fascia(f, 0, W * .22f, 3, 1.9f, 291, 1.8f, C(216, 212, 202), .8f); Fascia(f, W * .23f, W * .42f, 3, 2.3f, 292, 1.2f, C(120, 64, 38), 1); Fascia(f, W * .43f, W * .7f, 3, 1.6f, -16, 4, C(150, 172, 176), .8f); Fascia(f, W * .71f, W, 3, 1.6f, -49, 4, C(196, 170, 150), .8f);
            Bar(pt, f, 0, W, 5.4f, 7, 0, .03f, C(60, 54, 48)); for (float s = .4f; s < W; s += 2.5f) Bar(d.Far(Mat.Concrete), f, s, s + .3f, 5, 7.4f, 0, .5f, cem); d.Far(Mat.Concrete).Quad(f.P(-.1f, 7.2f, .4f), f.P(-.1f, 9.2f, 1.9f), f.P(W + .1f, 9.2f, 1.9f), f.P(W + .1f, 7.2f, .4f), default, new Vector4(0, 2), new Vector4(W, 2), new Vector4(W, 0), default, cem); Bar(d.Far(Mat.Concrete), f, -.1f, W + .1f, 9.1f, 9.3f, 0, 1.95f, cem); Bar(pt, f, .4f, W - .4f, 9.3f, 10.9f, 0, .03f, C(72, 66, 60));
            for (float s = .2f; s < W; s += .5f) Bar(d.Near(Mat.Metal), f, s, s + .06f, 9.3f, 11.6f, 1.7f, 1.76f, C(110, 104, 96)); Bar(pt, f, W * .52f, W * .98f, 9.8f, 12.4f, 1.78f, 1.86f, C(120, 160, 200)); Bar(pt, f, W * .54f, W * .96f, 10.7f, 11.3f, 1.86f, 1.88f, C(206, 120, 110));
        }
        void StripedFront(Building b, Front f)
        {
            var pt = Block(b, f, C(186, 182, 174)); float W = f.W; Stores(f, 0, W, 2.7f, 325, 0); Bar(pt, f, 0, W, 2.7f, 3.7f, 0, .8f, C(44, 128, 74)); Bar(pt, f, W * .28f, W * .4f, 2.7f, 3.7f, .8f, .82f, C(230, 230, 224)); Bar(pt, f, W * .72f, W * .84f, 2.7f, 3.7f, .8f, .82f, C(230, 230, 224)); Bar(pt, f, 0, W, 3.7f, 5.5f, 0, .85f, C(214, 84, 50)); Bar(pt, f, W * .7f, W - .2f, 3.8f, 5.4f, .85f, .87f, C(222, 208, 190)); Bar(pt, f, .4f, W * .6f, 4.2f, 5, .85f, .87f, C(226, 150, 110)); Awning(f, 0, W * .5f, 2.7f, 1.4f, .5f, C(196, 150, 108), C(210, 196, 172));
        }
        void ArchedWhite(Building b, Front f)
        {
            var pt = Block(b, f, C(230, 228, 222)); float W = f.W; Stores(f, 0, W, 2.9f, 0, -34, 322); Fascia(f, 0, 4.6f, 3.1f, 2.6f, 287, 1.5f, C(190, 34, 44), 1); Fascia(f, 4.8f, W, 3, 1.7f, 293, 3, C(32, 128, 204), 1); Arch(f, 2, 6.9f, 1.3f, 1.8f, .03f, C(64, 60, 58)); Arch(f, 5, 6.9f, 1.3f, 1.8f, .03f, C(64, 60, 58)); Windows(f, 6.4f, W, 6.7f, 1.4f, 1, C(200, 198, 190), C(60, 62, 66)); Balcony(f, 0, 6.2f, 6.4f, .9f, .7f, C(226, 224, 218)); d.Far(Mat.Iron).Panel(f.P(.2f, 10.2f, 1), f.P(.2f, 11.2f, -1.4f), f.P(3.4f, 11.2f, -1.4f), f.P(3.4f, 10.2f, 1), C(96, 98, 104));
        }
        void Max(Building b, Front f)
        {
            var pt = Block(b, f, C(204, 162, 48)); float W = f.W; Stores(f, 0, W, 2.9f, -322); Fascia(f, 0, W, 2.9f, 1.3f, -26, 4, C(44, 72, 128), .8f); Bar(pt, f, 0, W, 4.4f, 9.4f, 0, .5f, C(200, 156, 40)); for (int i = 0; i < 3; i++) Bar(pt, f, .3f + i * 1.45f, 1.5f + i * 1.45f, 7.1f, 8.6f, .5f, .53f, C(112, 88, 44)); Mark(f, W * .5f, 4.9f, .52f, 3.1f, 294, 1.6f);
        }
        void PinkArches(Building b, Front f)
        {
            var pink = C(226, 198, 178); var pt = Block(b, f, pink); float W = f.W; Stores(f, 0, W, 2.9f, 325, 322); Fascia(f, 0, W * .5f, 2.9f, 1.3f, -53, 4, C(206, 204, 196), .8f); Fascia(f, W * .5f, W, 2.9f, 1.4f, 299, 1.7f, C(52, 124, 190), .8f); for (int i = 0; i < 2; i++) { float s = W * (.27f + i * .46f); Bar(pt, f, s - 1.35f, s + 1.35f, 4.6f, 7.3f, 0, .5f, Shade(pink, .92f)); Arch(f, s, 5.2f, 2.1f, 2, .51f, C(92, 62, 52)); Balcony(f, s - 1.4f, s + 1.4f, 4.75f, 1, .7f, Shade(pink, .97f)); } for (float s = .1f; s < W; s += .5f) Bar(pt, f, s, s + .25f, 8.6f, 9.7f, -.2f, .1f, pink); Bar(pt, f, W * .1f, W * .7f, 7.7f, 8.4f, .3f, .4f, C(186, 60, 54));
        }
        void Bangles(Building b, Front f)
        {
            var pt = Block(b, f, C(122, 124, 122), 180); float W = f.W; Stores(f, 0, W, 2.9f, 322, 325, 322); Fascia(f, 0, W, 2.8f, 1.2f, 295, 7, C(238, 232, 220), 1.1f); Fascia(f, W * .35f, W, 4.1f, 1.7f, 296, 2, C(78, 128, 176), .8f); foreach (var (s0, s1, y, c) in new[] { (0f, W * .5f, 7.4f, C(92, 132, 122)), (W * .45f, W, 7.2f, C(40, 90, 160)) }) { pt.Panel(f.P(s0, y - 1.7f, 1.7f), f.P(s0, y, .1f), f.P(s1, y + .1f, .1f), f.P(s1, y - 1.5f, 1.6f), c); pt.Panel(f.P(s1, y - 1.5f, 1.6f), f.P(s1, y + .1f, .1f), f.P(s0, y, .1f), f.P(s0, y - 1.7f, 1.7f), Shade(c, .7f)); } Bar(d.Far(Mat.Block), f, W * .7f, W, 7.6f, 9, -1.2f, 0, C(160, 96, 74));
        }
        void Navya(Building b, Front f)
        {
            var pt = Block(b, f, C(150, 152, 154)); float W = f.W; var pan = C(162, 164, 166); Stores(f, 0, W, 3.1f, 0, 325, -34, -34, -86, 0); Bar(pt, f, 0, W, 3.1f, 9.9f, 0, .35f, pan); for (float s = 1.6f; s < W; s += 1.6f) Bar(d.Near(Mat.Paint), f, s, s + .04f, 3.1f, 9.9f, .35f, .36f, C(96, 98, 100)); for (float y = 4.4f; y < 9.8f; y += 1.3f) Bar(d.Near(Mat.Paint), f, 0, W, y, y + .04f, .35f, .36f, C(96, 98, 100)); Bar(pt, f, W * .3f, W * .82f, 6.2f, 8.1f, .35f, .38f, C(42, 48, 56)); Bar(pt, f, W * .3f, W * .82f, 7.1f, 7.16f, .38f, .42f, C(130, 134, 138)); for (int i = 0; i < 4; i++) Bar(pt, f, W * .88f, W * .94f, 5 + i * 1.1f, 5.6f + i * 1.1f, .35f, .38f, C(40, 44, 50)); Fascia(f, W * .32f, W * .82f, 3.8f, 1.9f, 298, 4, C(172, 176, 180), .8f); Fin(f, .5f, 4.3f, .4f, 2, 297, .62f); Mark(f, 2.6f, 3.2f, .4f, 2.6f, 287, 1.5f);
        }
        void BrickTop(Building b, Front f)
        {
            var pt = Block(b, f, C(168, 158, 146), 180); float W = f.W; Stores(f, 0, W, 2.9f, -324, 325, 0); Fascia(f, 0, W * .48f, 2.9f, 2.3f, 299, 1.7f, C(30, 100, 180), 1.2f); Fascia(f, W * .5f, W, 2.9f, 1.3f, -60, 4, C(140, 140, 136), .8f); Balcony(f, 0, W, 5.5f, 1.5f, .8f, C(150, 142, 132)); Bar(pt, f, .5f, W - .5f, 5.6f, 7.2f, 0, .03f, C(66, 58, 52)); Bar(d.Far(Mat.Block), f, 0, W, 7.7f, 9.2f, -.3f, .1f, C(166, 98, 74));
        }
        void StallRow(Building b, Front f)
        {
            var pt = Block(b, f, C(196, 190, 176)); float W = f.W, w = W / 11; Stores(f, 0, W, 2.8f, 0, 326, 325, 325, 322, 325, 0, 325, 322, 325, 325); for (int i = 0; i < 11; i++) { float h = 1.1f + (i * 5 % 4) * .22f; if (i is 0 or 4) Fascia(f, i * w, (i + 1) * w, 2.8f, 1.9f, 300, 1.4f, C(216, 178, 52), .9f); else Fascia(f, i * w, (i + 1) * w, 2.8f, h, -1 - (i * 23 + 7) % 64, 4, new[] { C(222, 220, 212), C(60, 100, 160), C(196, 170, 60), C(170, 60, 54), C(90, 150, 110) }[i % 5], .9f); }
            Fascia(f, .4f, 4.4f, 4.6f, 1.9f, -25, 4, C(226, 212, 130), .4f); Bar(d.Far(Mat.Concrete), f, 0, W, 4, 4.15f, 0, .7f, Grey); var r = new Rng(151); for (int i = 0; i < 8; i++) d.Put(i % 3 == 0 ? Prop.Crate : i % 3 == 1 ? Prop.Box : Prop.CrateB, W3(f.P(3 + i * 4.4f + r.Range(-1, 1), .22f, .5f)), r.Range(0, 360));
        }
        void BarBlock(Building b, Front f)
        {
            var pt = Block(b, f, C(158, 146, 128), 180); float W = f.W; Stores(f, 0, W, 3, 325, 0, 0, 325); Fascia(f, W * .1f, W, 3, 2.4f, 302, 4, C(112, 114, 124), 1); foreach (var (s, y) in new[] { (1.2f, 3.2f), (5.6f, 3.6f), (W - 1.4f, 3.2f) }) Fin(f, s, y, 1.05f, 1.75f, 301, .55f); Windows(f, 0, W, 6.4f, 1.2f, 4, C(130, 120, 104), C(40, 42, 46), .5f); Bar(d.Far(Mat.Paint), f, W * .74f, W, 5.6f, 7.4f, .1f, .9f, C(214, 84, 46)); foreach (float s in new[] { 3f, 6f, 8.4f }) { Strut(d.Far(Mat.Metal), f.P(s, 11, -4), f.P(s, 17, -4), .09f, C(140, 142, 144)); for (float y = 12; y < 16.6f; y += 1.4f) Bar(d.Near(Mat.Metal), f, s - .3f, s + .3f, y, y + .06f, -4.03f, -3.97f, C(140, 142, 144)); Bar(pt, f, s - .14f, s + .14f, 15, 16.8f, -3.9f, -3.7f, C(214, 214, 212)); }
        }
        void Salmon(Building b, Front f)
        {
            var s1 = C(218, 158, 124); var pt = Block(b, f, s1); float W = f.W, m = W * .45f; Stores(f, 0, W, 3, -324, -324, -324, -324, 0); Fascia(f, 0, m, 3, 2.7f, 303, 2.6f, C(92, 100, 128), 1.2f); Fascia(f, m + .1f, W - 1.6f, 3, 3, 304, 2.2f, C(192, 30, 40), 1.3f); Bar(pt, f, W - 1.5f, W, 2.8f, 4.6f, 0, 1, C(214, 186, 40)); for (int i = 0; i < 6; i++) { float s = W * (i + .5f) / 6; if (i % 3 == 1) Arch(f, s, 6.4f, 1, 1.7f, .03f, C(70, 52, 44)); else { Pane(f, s, 6.6f, .8f, 1.1f, Shade(s1, .82f), C(54, 52, 52), i == 3); } } Bar(pt, f, 0, W, 6, 6.12f, 0, .25f, Shade(s1, .85f));
            var q = d.Far(Mat.Iron); q.Panel(f.P(W * .3f, 9.4f, .9f), f.P(W * .3f, 10.6f, -1.4f), f.P(W, 10.6f, -1.4f), f.P(W, 9.4f, .9f), C(64, 58, 58)); q.Panel(f.P(W, 9.3f, .9f), f.P(W, 10.5f, -1.4f), f.P(W * .3f, 10.5f, -1.4f), f.P(W * .3f, 9.3f, .9f), C(50, 46, 46));
        }
        void GlassBlock(Building b, Front f)
        {
            var pt = Block(b, f, C(186, 190, 194)); float W = f.W; var white = C(206, 210, 214); var blue = C(40, 84, 150); Stores(f, 0, W, 3.2f, -324, 325, -86, 0); foreach (var (g, w) in new[] { (f, W), (Edge(b, 3), Edge(b, 3).W) }) { Face(g, 0, w, 5.8f, 14.4f, .04f, 4, Mathf.RoundToInt(w / 1.6f), 5, C(86, 122, 158), .4f); foreach (float s in new[] { 0f, w * .31f, w * .62f, w - .9f }) Bar(pt, g, s, s + .9f, 5.6f, 15.3f, 0, .5f, white); foreach (float s in new[] { w * .2f, w * .5f, w * .82f }) Bar(pt, g, s, s + .45f, 5.6f, 14.9f, 0, .4f, blue); }
            Bar(pt, f, 0, W, 5, 5.7f, 0, 1.3f, C(196, 200, 204)); Fascia(f, .4f, W * .62f, 5.7f, 1.5f, 306, 4, C(80, 70, 60), 1.2f); Fascia(f, 0, W * .55f, 9, 1.6f, -36, 4, C(214, 120, 60), .9f); Fascia(f, W * .5f, W, 3.3f, 1.7f, 305, 3, C(206, 210, 214), 1.2f); Fascia(f, 0, W * .48f, 3.2f, 1.6f, -62, 4, C(214, 176, 70), .9f); Bar(pt, f, W * .7f, W * .9f, 8.2f, 12, .5f, .56f, C(214, 206, 170)); { var p = Across(231, 4.4f, 1.2f); Post(p.a, 3.6f); Post(p.c, 3.6f); Bar(d.Far(Mat.Metal), p, 0, p.W, 2.3f, 3.6f, -.05f, .02f, Dark); Mark(p, p.W * .5f, 2.36f, .03f, 3, 311, 2.8f); } Fin(f, W + 1.5f, 1.8f, 1.6f, .7f, 319, .42f);
        }
        void BlueFrame(Building b, Front f)
        {
            var pt = Block(b, f, C(34, 74, 156)); float W = f.W; var blue = C(28, 74, 168); Stores(f, 0, W, 3, -324, -324); Bar(pt, f, 0, .6f, 0, 9.2f, 0, 1.4f, blue); Bar(pt, f, W - .6f, W, 0, 9.2f, 0, 1.4f, blue); Bar(pt, f, 0, W, 8.2f, 9.2f, 0, 1.4f, blue); Bar(pt, f, .6f, W - .6f, 5.4f, 8.2f, 0, .2f, C(72, 80, 96)); Fascia(f, .6f, W - .6f, 3, 2.2f, 310, 1.2f, C(40, 78, 170), 1); Fin(f, .2f, 2.4f, 1.4f, 2.4f, 308, .5f);
        }
        void PhoneShops(Building b, Front f, int which)
        {
            var pt = Block(b, f, C(120, 124, 130)); float W = f.W; Stores(f, 0, W, 2.9f, -324, -324); if (which == 0) { Bar(pt, f, 0, W, 4.8f, 7.8f, 0, .6f, C(112, 116, 122)); Mark(f, W * .5f, 5.2f, .62f, W - .6f, 309, 2.2f); Fascia(f, 0, W, 2.9f, 1.8f, 260, 2, C(136, 58, 40), .8f); return; }
            Fascia(f, 0, W * .55f, 2.9f, 3, 310, 1.2f, C(46, 90, 192), .8f); Fascia(f, W * .57f, W, 2.9f, 1.6f, 299, 1.7f, C(176, 40, 44), .8f); Bar(pt, f, W * .57f, W, 4.6f, 6.4f, 0, .5f, C(206, 188, 110)); Bar(pt, f, 0, W, 6.2f, 7.4f, 0, .4f, C(66, 68, 74));
        }
        void Furniture(Building b, Front f)
        {
            var cream = C(220, 206, 176); var pt = Block(b, f, cream); float W = f.W; Stores(f, 0, W, 3.1f, -34, -34, -86, -86); Bar(pt, f, 0, W * .5f, 3.1f, 6.3f, 0, 1.4f, C(196, 196, 192)); Bar(pt, f, W * .5f, W, 3.1f, 6.3f, 0, 1.2f, C(108, 34, 38)); Fascia(f, 0, W, 6.3f, 1.9f, 312, 5, C(186, 30, 38), 1.3f); Bar(pt, f, .3f, W - .3f, 8.2f, 9.6f, 0, .03f, C(48, 42, 38)); for (float s = .5f; s < W - .4f; s += .5f) Bar(d.Near(Mat.Paint), f, s, s + .05f, 8.4f + s * 3 % .8f, 8.46f + s * 3 % .8f, .3f, .34f, C(255, 226, 150)); Bar(pt, f, W * .1f, W * .44f, 4, 5.6f, 1.4f, 1.42f, C(226, 224, 216));
            var q = d.Far(Mat.Iron); var red = C(160, 58, 48); q.Panel(f.P(-.4f, 9.6f, 1.7f), f.P(-.4f, 11.8f, -3.5f), f.P(W + .4f, 11.8f, -3.5f), f.P(W + .4f, 9.6f, 1.7f), red); q.Panel(f.P(W + .4f, 9.5f, 1.7f), f.P(W + .4f, 11.7f, -3.5f), f.P(-.4f, 11.7f, -3.5f), f.P(-.4f, 9.5f, 1.7f), Shade(red, .6f)); var g = Edge(b, 3); pt.Panel(g.P(g.W - 3.6f, 9.9f, .02f), g.P(g.W - 3.6f, 11.7f, .02f), g.P(g.W, 9.9f, .02f), g.P(g.W, 9.9f, .02f), cream); Bar(pt, g, 0, g.W, 3.1f, 10.8f, 0, .02f, cream); Ring(g, g.W - 3.4f, 7.6f, .05f, .7f, C(150, 140, 120)); Ring(g, g.W - 3.4f, 7.6f, .06f, .5f, C(66, 60, 54));
        }
        /// White corner block with red boards where the road to old Alwal turns off.
        void ChoiceCorner(Building b)
        {
            const float H = 8.6f; var white = C(226, 224, 216); var red = C(194, 32, 40); Shell(b, H, 2, white, 0, 1); var pt = d.Far(Mat.Paint); foreach (int e in new[] { 0, 1 }) { var f = Edge(b, e); float W = f.W; Face(f, 0, W, 0, H, .005f, -1, 1, 1, white, .3f); Stores(f, 0, W, 2.9f, -322, -322, 322, 0); Fascia(f, 0, W * .52f, 2.9f, 1.5f, 313, 3.2f, red, .8f); Fascia(f, W * .53f, W, 2.9f, 1.3f, -8, 4, C(180, 60, 54), .7f); Bar(pt, f, .5f, W - .5f, 4.6f, 6.3f, 0, .04f, C(150, 162, 164)); for (float s = .5f; s < W; s += 1.1f) Bar(pt, f, s, s + .12f, 4.6f, 6.3f, .04f, .1f, white); Fascia(f, W * .02f, W * .4f, 6.4f, 1.7f, 313, 3.2f, red, .6f); Fascia(f, W * .42f, W * .98f, 6.4f, 1.9f, 314, 2.7f, C(236, 232, 222), .6f); Fascia(f, W * .3f, W * .96f, 9.6f, 1.6f, 315, 5, C(218, 186, 92), .2f); foreach (float s in new[] { W * .34f, W * .92f }) Bar(d.Far(Mat.Metal), f, s - .04f, s + .04f, H, 9.8f, -.1f, 0, Dark); } d.Put(Prop.Tanks, new Vector3(b.x, H, b.z), 40);
        }
        /// Coaching block opposite: dark blue glass in a red frame.
        void RedFrame(Building b)
        {
            const float H = 11; Shell(b, H, 3, C(206, 188, 152), 3); var f = Edge(b, 3); float W = f.W; var pt = d.Far(Mat.Paint); var red = C(196, 52, 62); Face(f, 0, W, 0, H, .005f, -1, 1, 1, C(206, 188, 152), .3f); Stores(f, 0, W, 3, 322, 325, 0); for (int i = 0; i < 3; i++) Fascia(f, i * W / 3, (i + 1) * W / 3, 3, 1.1f, -1 - (i * 9 + 40) % 64, 4, C(180, 60, 50), .8f); Face(f, .8f, W - .8f, 4.4f, H + 1.2f, .3f, 4, 5, 4, C(52, 70, 118), .4f); Bar(pt, f, 0, .8f, 4.2f, H + 1.8f, 0, .6f, red); Bar(pt, f, W - .8f, W, 4.2f, H + 1.8f, 0, .6f, red); Bar(pt, f, 0, W, H + 1.1f, H + 1.8f, 0, .6f, red); Bar(pt, f, .8f, W - .8f, 6.4f, 8.6f, .3f, .7f, C(30, 128, 112)); Bar(pt, f, 1.6f, W - 1.6f, 7.2f, 8, .7f, .72f, C(226, 200, 70));
        }

        // ---------------------------------------------------------------- what stands between the shops

        void Alwal()
        {
            float S = ix.w.tileSize; if (O.x + S < 3700 || O.x > 4120 || O.z + S < -760 || O.z > 760) return; bool In(Vector2 p) => p.x >= O.x && p.x < O.x + S && p.y >= O.z && p.y < O.z + S;
            void Keep(float z, float o, float r) { var p = West(z, o); taken.Add(new Vector3(p.x, p.y, r)); }
            void Grow(Prop k, float z, float o, float s) { Keep(z, o, 1.7f); var p = West(z, o); if (!In(p)) return; d.Put(k, Geo.V3(p), Mathf.Repeat(z * 57, 360), s); d.posts.Add((Geo.V3(p), .26f * s, 3)); if (o < 3) d.Near(Mat.Paint).Drum(L(p) + Vector3.up * .5f, .3f * s, .7f, 10, C(226, 222, 212)); }
            foreach (var (k, z, o, s) in new[] { (Prop.Ficus, -588.2f, 4.5f, 1.5f), (Prop.Ficus, -492, 1.6f, 1.6f), (Prop.Neem, -486, 7f, 1.4f), (Prop.Young, -113, 1.4f, 1.5f), (Prop.Ficus, -20.4f, 7f, 1.35f), (Prop.Rain, -14.4f, 10f, 1.5f), (Prop.Ficus, -10, 6.5f, 1.6f), (Prop.Ficus, 0, 8f, 1.7f), (Prop.Palm, 27, 4f, 1.1f), (Prop.Ficus, 74.6f, 2.4f, .9f), (Prop.Rain, 126, 1.2f, 1.45f), (Prop.Rain, 149.4f, 2f, 1.05f), (Prop.Young, 169, 1.6f, 1.3f), (Prop.Rain, 227.4f, 2.6f, 1.5f), (Prop.Rain, 267.6f, .9f, 1.75f), (Prop.Rain, 304, 9f, 1.2f), (Prop.Rain, 366, -3f, .01f) }) if (s > .1f) Grow(k, z, o, s);
            { var r = new Rng(404); for (float z = -412; z < -346; z += r.Range(4, 7)) Grow(r.Next() < .5f ? Prop.Neem : Prop.Young, z, r.Range(7, 13), r.Range(.8f, 1.3f)); for (float z = -315; z < -206; z += r.Range(7, 10)) { Grow(r.Next() < .5f ? Prop.Rain : Prop.Neem, z, r.Range(3, 5), r.Range(1.35f, 1.8f)); Grow(Prop.Neem, z + 3, r.Range(11, 17), r.Range(1.2f, 1.6f)); } }

            // green shrine of the dargah under the peepal tree
            Keep(-581.6f, 3, 5.4f); if (In(West(-581.6f, 3)))
            {
                var f = new Front(West(-586.6f, 1.3f), West(-577, 1.3f), O); float W = f.W; var pt = d.Far(Mat.Paint); var green = C(40, 150, 122); var deep = C(30, 96, 72); Bar(d.Far(Mat.Concrete), f, 0, W, 0, .3f, -4.4f, .3f, C(150, 146, 138)); foreach (float s in new[] { 0f, W * .5f - .25f, W - .5f }) foreach (float o in new[] { -.5f, -4.3f }) Bar(pt, f, s, s + .5f, .3f, 3, o, o + .5f, green);
                Bar(pt, f, 0, W, .3f, 1.1f, -.4f, -.2f, green); Bar(pt, f, 0, .2f, .3f, 1.1f, -4.3f, 0, green); Bar(pt, f, 0, W, .3f, 3, -4.4f, -4.25f, Shade(green, .8f)); for (float s = .5f; s < W; s += .2f) Bar(d.Near(Mat.Metal), f, s, s + .03f, 1.1f, 2.9f, -.32f, -.28f, C(60, 140, 110)); Bar(pt, f, -.3f, W + .3f, 3, 4.2f, -4.6f, .3f, deep); Mark(f, W * .5f, 3.05f, .32f, 5, 321, 4.5f); var g = new Front(West(-586.6f, 5.7f), West(-586.6f, 1.3f), O); Mark(g, g.W * .5f, 3.1f, .33f, 4.4f, 321, 4.5f);
                var m = d.Far(Mat.Iron); foreach (int k in new[] { 0, 1 }) { float o0 = k == 0 ? .7f : -2.2f, o1 = k == 0 ? -2.2f : -5; float y0 = k == 0 ? 4.2f : 5.3f, y1 = k == 0 ? 5.3f : 4.2f; m.Panel(f.P(-.5f, y0, o0), f.P(-.5f, y1, o1), f.P(W + .5f, y1, o1), f.P(W + .5f, y0, o0), C(70, 134, 96)); } d.solid.Panel(f.P(0, 0, 0), f.P(0, 3, 0), f.P(W, 3, 0), f.P(W, 0, 0), White); d.solid.Panel(g.P(0, 0, 0), g.P(0, 3, 0), g.P(g.W, 3, 0), g.P(g.W, 0, 0), White); pt.Panel(g.P(0, 4.2f, .5f), g.P(g.W * .5f, 5.2f, .5f), g.P(g.W * .5f, 5.2f, .5f), g.P(g.W, 4.2f, .5f), deep);
            }
            // tin sheds, the yard with parked cars, and the wine shop's red boards
            var e = new Front(West(-487, 0), West(-416, 0), O); for (float s = 3; s < e.W; s += 6) Keep(-487 + s, 6, 4.4f); if (In(West(-478, 5))) { Shed(e, 2, 9, -4, -10, 2.8f, C(52, 104, 164), C(60, 116, 176), 3, 0); Shed(e, 9.4f, 16, -4.4f, -10, 2.6f, C(150, 152, 150), C(120, 70, 54), 1, 71); }
            for (int i = 0; i < 9; i++) { float z = -466 + i * 5.6f; var a = West(z, 14.5f); if (!In(a)) continue; var g = new Front(a, West(z + 5.5f, 14.5f), O); var c = i % 3 == 1 ? C(214, 216, 216) : C(48, 104, 168); d.Far(Mat.Iron).Panel(g.P(0, 0, 0), g.P(0, 2.5f, 0), g.P(g.W, 2.5f, 0), g.P(g.W, 0, 0), c); d.solid.Panel(g.P(0, 0, 0), g.P(0, 2.5f, 0), g.P(g.W, 2.5f, 0), g.P(g.W, 0, 0), White); }
            foreach (var (z, o, v, y) in new[] { (-462f, 6.5f, Prop.Hatch, 70f), (-457, 6.8f, Prop.Sedan, 84), (-452.4f, 6.4f, Prop.Van, 78), (-447, 7f, Prop.Suv, 95), (-440, 9.6f, Prop.Hatch, 92), (-436.4f, 9.4f, Prop.Sedan, 80) }) { var p = West(z, o); if (In(p)) Park(v, Geo.V3(p, .02f), y, 1.7f, 4, true); }
            foreach (float z in new[] { -432f, -407 }) { var p = West(z, 5.4f); Keep(z, 5.4f, 1.6f); if (!In(p)) continue; var g = Across(z, 6.1f, 4.9f); Post(p, 5.6f, .06f); Bar(d.Far(Mat.Metal), g, 0, g.W, 2.1f, 5.7f, .07f, .12f, C(196, 28, 38)); Mark(g, g.W * .5f, 2.2f, .13f, 1.02f, 275, .3f); if (z < -420) continue; var h = Across(z - .3f, 11, 6.4f); Post(h.a, 4.3f); Post(h.c, 4.3f); Bar(d.Far(Mat.Metal), h, 0, h.W, 2, 4.3f, 0, .08f, C(194, 34, 44)); Mark(h, h.W * .5f, 2.06f, .1f, 4.3f, 274, 2); }
            if (In(West(-371, 6))) { var g = new Front(West(-375, 0), West(-365, 0), O); Shed(g, 1, 8, -5, -9, 2.7f, C(138, 138, 134), C(134, 136, 134), 3, 0); Fascia(g, 1.6f, 6, 1.7f, 1, -18, 4, C(216, 214, 206), -4.9f + .1f); Heap(Geo.V3(West(-381, 6)), 2.2f, .6f, 30); }
            // transformer frame
            if (In(West(-319, 6))) { var k = C(150, 140, 126); var m = d.Far(Mat.Concrete); var g = Across(-319, 10, 5); foreach (float s in new[] { 0f, g.W }) { Bar(m, g, s - .14f, s + .14f, 0, 7.4f, -.14f, .14f, k); d.posts.Add((W3(g.P(s, 0, 0)), .2f, 6)); } var st = d.Far(Mat.Metal); foreach (float y in new[] { 4.6f, 5.9f, 7.3f }) { Bar(st, g, -.4f, g.W + .4f, y, y + .12f, -.06f, .06f, C(130, 118, 104)); for (float s = .6f; s < g.W; s += .8f) { Bar(d.Near(Mat.Paint), g, s - .05f, s + .05f, y + .12f, y + .5f, -.05f, .05f, C(92, 48, 40)); } } Bar(d.Far(Mat.Paint), g, 1.4f, 3.4f, 2, 3.7f, -.6f, .6f, C(108, 116, 118)); Bar(st, g, 0, g.W, 1.9f, 2, -.5f, .5f, C(110, 100, 90)); }
            // tea stalls under blue tarpaulins, in the shade
            { var g = new Front(West(-314, 0), West(-205, 0), O); var r = new Rng(311); for (float s = 3; s < g.W - 8; s += 0) { float w = r.Range(4, 7.5f); Keep(-314 + s + w * .5f, 6.6f, 3); if (In(West(-314 + s + w * .5f, 5)) && r.Next() < .82f) Shed(g, s, s + w, -4.6f, -8.4f, r.Range(2.2f, 2.7f), r.Next() < .6f ? C(34, 88, 172) : r.Next() < .5f ? C(120, 116, 110) : C(186, 60, 48), r.Pick(new[] { C(44, 96, 168), C(96, 72, 54), C(150, 146, 138) }), r.Next() < .75f ? 1 : 2, (uint)(s * 7)); s += w + r.Range(.6f, 5); } }
            foreach (var (z, c0) in new[] { (-201f, C(206, 96, 40)), (-197.4f, C(196, 164, 40)) }) { var p = West(z, 4.4f); Keep(z, 5, 2); if (!In(p)) continue; var g = new Front(West(z - 1.6f, 0), West(z + 1.6f, 0), O); Shed(g, 0, g.W, -3.6f, -7, 3, c0, C(96, 72, 54), 1, 5); Fascia(g, 0, g.W, 2.9f, 1, z < -200 ? -21 : -46, 4, c0, -3); }
            // fence, banner and stalls in front of the flats
            { Keep(-24, 4, 3); Keep(-14, 4, 4); Keep(-4, 4, 4); if (In(West(-16, 4))) { var g = new Front(West(-27, 0), West(24, 0), O); Shed(g, 2, 7, -4.4f, -7.4f, 2.5f, C(30, 120, 92), C(30, 110, 84), 1, 21); Shed(g, 15, 20, -4, -7.4f, 2.6f, C(168, 44, 40), C(90, 70, 56), 1, 23); Fin(g, 9, 2, -4.6f, 1.5f, 290, .8f); Post(West(-18, 4.7f), 4.2f); Post(West(-18, 3.1f), 4.2f); foreach (var (s, v, y) in new[] { (11f, Prop.HatchB, 0f), (25f, Prop.Sedan, 4), (31.5f, Prop.Suv, -3), (37f, Prop.Hatch, 2) }) Park(v, W3(g.P(s, .02f, -4.6f)), Yaw(g.nrm) + y, 1.7f, 4, true); } }
            // boards and signs on posts
            void Sign(float z, float o, float y, float w, int cell, float aspect) { var p = West(z, o); Keep(z, o, .8f); if (!In(p)) return; var g = Across(z, o + w * .5f, o - w * .5f); Post(p, y + w / aspect); Bar(d.Far(Mat.Metal), g, -.03f, w + .03f, y - .03f, y + w / aspect + .03f, .05f, .08f, Dark); Mark(g, w * .5f, y, .09f, w, cell, aspect); }
            Sign(-98.9f, 1.2f, 2.3f, 1.1f, 318, .8f); Sign(230, .9f, 1.9f, .6f, 319, .42f); Sign(249, .8f, 2, 1.1f, 317, .8f);
            { var g = Across(248.9f, 9.4f, 3); Keep(249, 6, 3.6f); if (In(West(248.9f, 6))) { Post(g.a, 9.8f, .09f); Post(g.c, 9.8f, .09f); Bar(d.Far(Mat.Paint), g, -.1f, g.W + .1f, 3.7f, 9.9f, 0, .3f, C(228, 172, 28)); Mark(g, g.W * .5f, 3.8f, .32f, 6.3f, 307, 1.05f); Bar(d.Far(Mat.Paint), g, 0, g.W, 0, 3.4f, -.2f, 0, C(150, 142, 128)); Fascia(g, .2f, 3.2f, .4f, 1.2f, -7, 4, C(180, 60, 50), .3f); Fascia(g, .1f, g.W, 1.9f, 1.3f, -38, 4, C(214, 196, 80), .3f); Fascia(g, 3.3f, g.W, .4f, 1.3f, -55, 4, C(60, 90, 70), .3f); d.solid.Panel(g.P(0, 0, 0), g.P(0, 3, 0), g.P(g.W, 3, 0), g.P(g.W, 0, 0), White); } }

            // lamp masts in the divider, police stand and the statue at the turn to old Alwal
            foreach (var p in new[] { new Vector2(3928.2f, -25.2f), new Vector2(3971.6f, 237.5f) }) if (In(p)) Mast(Geo.V3(p), 12);
            if (In(StatueAt)) ThalliStatue(Geo.V3(StatueAt)); taken.Add(new Vector3(StatueAt.x, StatueAt.y, 4)); if (In(StandAt)) { PoliceStand(Geo.V3(StandAt)); } taken.Add(new Vector3(StandAt.x, StandAt.y, 3));
            // hoardings over the cantonment wall
            foreach (var (z, w, cell, aspect) in new[] { (206f, 6.6f, 328, 1.9f), (232, 5.4f, -1, 2f), (246, 5.4f, -1, 2f), (262, 6.4f, -1, 2f) }) { var c = West(z, -26.5f); if (!In(c)) continue; var g = new Front(West(z + 1, -26.5f), West(z - w + 1, -26.5f), O); Post(g.a, 5.6f, .07f); Post(g.c, 5.6f, .07f); Bar(d.Far(Mat.Metal), g, 0, g.W, 2.6f, 2.7f + w / aspect, -.1f, .02f, Dark); if (cell >= 0) Mark(g, g.W * .5f, 2.65f, .04f, w - .1f, cell, aspect); else Ad(Mat.Ads, g.P(g.W * .5f, 2.65f, .04f), g.dir, w - .1f, (int)z % 24, false); }
        }
        static readonly Vector2 StatueAt = new(3974.6f, 328f), StandAt = new(3988.9f, 351.2f);

        void Mast(Vector3 at, float h)
        {
            var k = C(120, 118, 114); var p = L(at); Strut(d.Far(Mat.Metal), p, p + Vector3.up * h, .18f, k); d.Far(Mat.Concrete).Box(p, Vector3.right, Vector3.forward, .5f, .7f, .5f, Grey); for (int i = 0; i < 4; i++) { var v = Quaternion.Euler(0, i * 90 + 30, 0) * Vector3.forward; Strut(d.Far(Mat.Metal), p + Vector3.up * (h - .1f), p + Vector3.up * h + v * .8f, .07f, k); d.Far(Mat.Metal).Box(p + Vector3.up * (h - .05f) + v * .95f, Vector3.right, Vector3.forward, .42f, .3f, .42f, C(60, 60, 62)); } d.posts.Add((at, .2f, 8));
        }
        /// Telangana Thalli: a painted figure in a saree with a crown, corn in one hand and a pot of flowers in the other, on a black plinth with a steel rail. The figure is simplified.
        void ThalliStatue(Vector3 at)
        {
            var p = L(at); var m = d.Far(Mat.Paint); var up = Vector3.up; var face = new Vector3(.34f, 0, -.94f).normalized; var side = Vector3.Cross(up, face); var black = C(34, 34, 36); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 u = new(Mathf.Cos(a), 0, Mathf.Sin(a)), v = new(Mathf.Cos(b), 0, Mathf.Sin(b)); m.Panel(p + v * 1.98f, p + v * 1.9f + up * .4f, p + u * 1.9f + up * .4f, p + u * 1.98f, i % 2 == 0 ? Ochre : Tar); } d.Far(Mat.Concrete).Drum(p, 1.9f, .3f, 20, C(140, 134, 124));
            m.Box(p + up * .3f, side, face, 2.4f, 1.9f, 2.4f, black, true); m.Box(p + up * 2.2f, side, face, 2.62f, .12f, 2.62f, C(66, 64, 62)); for (int i = 0; i < 4; i++) { var n = Quaternion.Euler(0, i * 90, 0) * face; var r = Vector3.Cross(up, n); var c = at + n * 1.21f; var q = new Front(new Vector2(c.x - r.x * 1.2f, c.z - r.z * 1.2f), new Vector2(c.x + r.x * 1.2f, c.z + r.z * 1.2f), O); if (Vector3.Dot(q.nrm, n) < 0) q = new Front(q.c, q.a, O); Mark(q, 1.2f, 1.4f, .02f, 2.1f, 316, 4); Rail(q, .05f, 2.35f, 2.3f, .08f); }
            var b0 = p + up * 2.32f; var red = C(190, 72, 40); var green = C(28, 104, 66); var skin = C(176, 116, 78); var gold = C(214, 168, 48); Turn(m, b0, up, side, new[] { (.62f, 0f), (.56f, .1f), (.5f, .7f), (.42f, 1.2f), (.34f, 1.55f) }, 16, red); Turn(m, b0, up, side * .95f, new[] { (.34f, 1.5f), (.36f, 1.75f), (.4f, 2.05f), (.3f, 2.25f), (.12f, 2.32f), (.11f, 2.45f) }, 14, green); Strut(m, b0 + up * 1.5f + side * .28f + face * .24f, b0 + up * 2.28f - side * .24f + face * .24f, .3f, red); Turn(m, b0 + up * 2.6f, up, side, new[] { (0f, -.2f), (.15f, -.14f), (.19f, 0f), (.17f, .13f), (0f, .22f) }, 12, skin); Turn(m, b0 + up * 2.72f, up, side, new[] { (.2f, 0f), (.21f, .1f), (.14f, .28f), (.05f, .44f), (0f, .5f) }, 12, gold); Turn(m, b0 + up * 2.55f - face * .1f, up, side, new[] { (0f, -.3f), (.2f, -.1f), (.2f, .12f), (0f, .2f) }, 10, C(26, 22, 22));
            foreach (int s in new[] { -1, 1 }) { var a = b0 + up * 2.12f + side * s * .38f; var c = b0 + up * 1.72f + side * s * .52f + face * .12f; var e = b0 + up * (s > 0 ? 2.02f : 1.92f) + side * s * .34f + face * .46f; Strut(m, a, c, .17f, green); Strut(m, c, e, .13f, skin); if (s > 0) { Turn(m, e - up * .1f, up, side, new[] { (.05f, 0f), (.07f, .2f), (.05f, .5f), (0f, .56f) }, 8, C(196, 178, 62)); } else { Turn(m, e, up, side, new[] { (.1f, 0f), (.2f, .12f), (.16f, .24f), (.24f, .26f), (.17f, .42f), (0f, .56f) }, 10, C(214, 96, 40)); } }
            d.posts.Add((at, 1.7f, 5));
        }

        // ---------------------------------------------------------------- road furniture

        /// The divider of Siddipet Road: one narrow row of black and white concrete blocks with dust along its foot, on plain asphalt. South of the arcade the blocks are tall barriers.
        void BlockRow(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float wa, float wb, int i, int id, float lift, bool tall, bool ochre = false)
        {
            var road = new Color32(0, 0, 0, 255); var one = new Vector4(1, 0, 0, 0); Vector3 y = Vector3.up * (lift - .002f), ia = -ra * .05f, ib = -rb * .05f, oa = ra * (wa + .05f), ob = rb * (wb + .05f); Vector4 U(Vector3 p) => new Vector4(p.x, p.z); d.Far(Mat.Road).Quad(b + ib + y, b + ob + y, a + oa + y, a + ia + y, U(b + ib), U(b + ob), U(a + oa), U(a + ia), one, road);
            var q = new Rng(Geo.Hash("row" + id + "." + i)); float H = tall ? .82f : .43f, foot = tall ? .3f : .25f, top = tall ? .1f : .17f; Vector3 ca = a + ra * wa * .5f, cb = b + rb * wb * .5f; var sand = new Color32(255, 255, 255, 0); var s = Vector3.up * (lift + .006f); float D(int k) => .42f + .34f * ((Geo.Hash("dust" + id + "." + k) & 255) / 255f); foreach (int e in new[] { -1, 1 }) { Vector3 p0 = ca + ra * e * D(i * 2 + e), p1 = cb + rb * e * D(i * 2 + 2 + e); if (e > 0) d.Far(Mat.Ground).Panel(cb + s, p1 + s, p0 + s, ca + s, sand); else d.Far(Mat.Ground).Panel(ca + s, p0 + s, p1 + s, cb + s, sand); }
            var k = d.Far(Mat.Kerb); for (int j = 0; j < 2; j++)
            {
                if (q.Next() < .012f) continue; float t0 = j * .5f + .025f, t1 = (j + 1) * .5f - .025f, off = q.Range(-.035f, .035f), age = q.Range(.8f, 1.05f), h = H * q.Range(.94f, 1.04f); var c = Shade((i * 2 + j) % 2 == 0 ? ochre ? C(206, 150, 58) : C(206, 208, 210) : ochre ? C(44, 45, 48) : C(42, 44, 48), age); Vector3 P(float t, float w, float yy) => Vector3.Lerp(ca, cb, t) + Vector3.Lerp(ra, rb, t) * (w + off) + Vector3.up * yy;
                k.Panel(P(t1, -foot, 0), P(t1, -top, h), P(t0, -top, h), P(t0, -foot, 0), c); k.Panel(P(t0, foot, 0), P(t0, top, h), P(t1, top, h), P(t1, foot, 0), c); k.Panel(P(t1, -top, h), P(t1, top, h), P(t0, top, h), P(t0, -top, h), Shade(c, 1.04f)); k.Panel(P(t0, -foot, 0), P(t0, -top, h), P(t0, top, h), P(t0, foot, 0), Shade(c, .8f)); k.Panel(P(t1, foot, 0), P(t1, top, h), P(t1, -top, h), P(t1, -foot, 0), Shade(c, .8f));
                if (tall && (i * 2 + j) % 6 == 0) d.Near(Mat.Paint).Box(P(.25f + j * .5f, 0, h), ra.normalized, Vector3.Cross(ra.normalized, Vector3.up), .12f, .12f, .1f, C(224, 176, 40));
            }
        }
        /// Dusty verge without a kerb, its edge eaten into the asphalt.
        void Dust(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float wa, float wb, int side, int i, int id, float lift)
        {
            float E(int k) => -.12f - .42f * ((Geo.Hash("ed" + id + "." + side + "." + k) & 255) / 255f); var y = Vector3.up * (lift + .004f); Vector3 a0 = a + ra * E(i - 1) + y, a1 = a + ra * wa + y, b0 = b + rb * E(i) + y, b1 = b + rb * wb + y; var c = new Color32(222, 188, 148, 0); if (side > 0) d.Far(Mat.Ground).Panel(b0, b1, a1, a0, c); else d.Far(Mat.Ground).Panel(a0, a1, b1, b0, c);
        }

        /// Two metres of the cantonment's boundary: rough stone wall, painted plaster in the middle stretch, and old trees leaning over it.
        void CantonmentWall(RoadEdge e, Vector3 a, Vector3 b, Vector3 p, Vector3 r, Vector3 dir, int i, float run, ref float next)
        {
            float z = p.z; bool plaster = z > -290 && z < -206, louvre = z > -346 && z <= -290; var hash = Geo.Hash("cw" + e.index + "." + i); float h = plaster ? 1.95f : louvre ? 1.35f : 1.92f + .05f * (hash & 3); Vector3 A = L(a), B = L(b); var x = B - A; float len = x.magnitude; if (len < .1f) return; x /= len; if (Vector3.Dot(Vector3.Cross(Vector3.up, x), r) < 0) { (A, B) = (B, A); x = -x; } var t = r.normalized * .32f; var up = Vector3.up * h; float u0 = Mathf.Repeat(run, 400);
            var m = d.Far(plaster || louvre ? Mat.Paint : Mat.Stone); var c = !plaster ? louvre ? C(176, 170, 158) : Shade(C(226, 222, 214), .92f + .03f * (hash >> 4 & 3)) : z < -262 ? (i / 3 % 6 == 5 ? C(206, 202, 190) : C(46, 134, 78)) : i / 4 % 5 == 4 ? C(52, 118, 130) : C(44, 96, 158); m.Panel(A, A + up, B + up, B, c, u0); m.Panel(B + t, B + up + t, A + up + t, A + t, c, u0); d.Far(Mat.Concrete).Panel(A + up, A + up + t, B + up + t, B + up, C(168, 160, 148)); d.solid.Panel(A, A + Vector3.up * 2.4f, B + Vector3.up * 2.4f, B, White); d.solid.Panel(B, B + Vector3.up * 2.4f, A + Vector3.up * 2.4f, A, White);
            if (!plaster) { var stain = d.Near(Mat.Paint); if (louvre) { for (float k = .1f; k < len; k += .22f) d.Near(Mat.Concrete).Box(A + x * k + t * .5f + up, x, r, .09f, .8f, .14f, C(168, 162, 150)); d.Far(Mat.Concrete).Box((A + B) * .5f + t * .5f + up + Vector3.up * .8f, x, r, len, .12f, .2f, C(168, 162, 150)); if (i % 4 == 1 && len > 1.5f) { var g = new Front(new Vector2(A.x + O.x, A.z + O.z), new Vector2(B.x + O.x, B.z + O.z), O); Mark(g, len * .5f, .1f, .03f, 1.7f, (hash & 1) == 0 ? 239 : 247, 1.45f); } } }
            else { d.Far(Mat.Paint).Panel(A - r * .01f, A + Vector3.up * .22f - r * .01f, B + Vector3.up * .22f - r * .01f, B - r * .01f, Shade(c, .45f)); d.Far(Mat.Paint).Box((A + B) * .5f + up + t * .5f, x, r, len, .1f, .42f, C(206, 202, 190)); if (z < -262 && i % 6 == 2 && len > 1.5f) { var g = new Front(new Vector2(A.x + O.x, A.z + O.z), new Vector2(B.x + O.x, B.z + O.z), O); Mark(g, len * .5f, .7f, .03f, 3.2f, 327, 4); } }
            var w = (a + b) * .5f; if (rng.Next() < .55f) d.Put(rng.Next() < .8f ? Prop.Weed : Prop.Shrub, w - r * rng.Range(.15f, .8f), rng.Range(0, 360), rng.Range(.5f, 1.1f)); bool creeper = z > -222 && z < -50; if (rng.Next() < (creeper ? .95f : .5f)) d.Put(Prop.Shrub, w + r * rng.Range(.9f, 1.8f) + Vector3.up * (creeper ? .5f : 0), rng.Range(0, 360), rng.Range(1.7f, creeper ? 3.1f : 2.6f)); if (rng.Next() < .04f) d.Put(Prop.Trash, w - r * rng.Range(.4f, 1.6f), rng.Range(0, 360));
            if (run < next) return; next = run + rng.Range(4.2f, 7.4f); foreach (var (n, f, most, odds) in new[] { (1.8f, 4.5f, 1.55f, .8f), (7.5f, 13f, 1.8f, .85f), (16f, 26f, 1.9f, .7f) }) { if (rng.Next() > odds) continue; var q = w + r * rng.Range(n, f) + dir * rng.Range(-1.6f, 1.6f); if (ix.RoadGap(new Vector2(q.x, q.z)) < 3 || Built(new Vector2(q.x, q.z), 1.5f)) continue; Tree(q, rng.Range(1, most)); }
        }

        /// Steel crash barrier on posts at the edge of the overbridge.
        void CrashRail(Vector3 a, Vector3 b, Vector3 r, int i)
        {
            Vector3 A = L(a), B = L(b); var m = d.Far(Mat.Metal); var c = C(150, 150, 146); foreach (var (y0, y1, o0, o1) in new[] { (.46f, .56f, 0f, .07f), (.56f, .64f, .07f, .02f), (.64f, .72f, .02f, .07f), (.72f, .82f, .07f, 0f) }) { Vector3 p0 = -r * o0 + Vector3.up * y0, p1 = -r * o1 + Vector3.up * y1; m.Panel(A + p0, A + p1, B + p1, B + p0, c); m.Panel(B + p0, B + p1, A + p1, A + p0, c); } if (i % 2 == 0) m.Box(A + r * .12f, Vector3.right, Vector3.forward, .12f, .84f, .12f, C(112, 110, 106)); d.Far(Mat.Concrete).Box((A + B) * .5f + r * .1f, (B - A).normalized, r, Vector3.Distance(A, B), .3f, .4f, C(158, 152, 142)); d.solid.Panel(A, A + Vector3.up * 1.1f, B + Vector3.up * 1.1f, B, White); d.solid.Panel(B, B + Vector3.up * 1.1f, A + Vector3.up * 1.1f, A, White);
        }
    }
}
