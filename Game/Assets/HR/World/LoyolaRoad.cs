using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// The road from Suchitra to Alwal past Loyola Academy, from the My Friends corner to the turn to Mangapuram Colony, after the user's street photographs of January 2026 (reference only).
    /// Places along the road are taken from map lines laid over the photographs and are good to about ten metres; heights and depths are measured from the same pictures.
    /// What the photographs do not show, such as the backs of buildings, the college grounds and the wood behind its wall, is guessed.
    sealed partial class TileBuilder
    {
        /// Centres of the carriageway towards Alwal and of the one back: x, z.
        static readonly float[] Away = { 74.3f, -47, 96.1f, -37.1f, 212.6f, 31.3f, 317.9f, 93.4f, 480.4f, 187.4f, 499.9f, 198, 574.5f, 232.4f, 697.8f, 286.4f, 728.3f, 300.1f, 832.4f, 351.6f, 907.2f, 397.9f, 918.2f, 405, 952.4f, 430.9f, 1092.4f, 546.3f, 1111.2f, 563, 1127.5f, 574.9f, 1145, 584.8f, 1184.5f, 603.6f, 1311.1f, 659.2f, 1460.1f, 707.5f, 1480, 713.5f },
            Back = { 60.6f, -60, 76.3f, -55.2f, 100.5f, -43.9f, 151.2f, -15, 300, 73.4f, 474.5f, 174.4f, 510.5f, 193.5f, 568.1f, 220.7f, 691.2f, 273.8f, 737.9f, 293.1f, 835.5f, 343.8f, 905.8f, 386.2f, 942.7f, 412.1f, 1106.6f, 547.2f, 1124.3f, 561.2f, 1140.8f, 572.7f, 1160.3f, 582.6f, 1307.9f, 648.4f, 1318.1f, 652.8f, 1367.7f, 669, 1463.9f, 697.6f, 1484, 703.5f },
            Lane2 = { 1479.8f, 707.7f, 1483.9f, 709.3f, 1499.4f, 713.2f, 1605.6f, 739.4f, 1613.3f, 741.3f, 1693.1f, 765.1f, 1705.3f, 768.7f, 1709.5f, 769.3f, 1721.7f, 771.2f, 1733.9f, 773, 1743.8f, 774.1f, 1765.9f, 775.9f, 1782.2f, 776.4f, 1787.5f, 776.6f, 1833.3f, 776.6f, 1867.5f, 778.7f, 1927.3f, 778.3f, 1936.9f, 778.3f, 1959.3f, 778.1f, 2064, 774.5f, 2088.9f, 773.7f, 2131, 772, 2171, 770.6f, 2211.4f, 771.5f, 2220.9f, 774.4f, 2277.2f, 788.8f, 2287.5f, 790.5f, 2323.5f, 799.6f, 2342.4f, 806, 2375.4f, 817.1f, 2389.2f, 821.1f, 2417.4f, 832.1f, 2430.4f, 835.9f, 2496.6f, 861.1f, 2531.1f, 876.3f, 2538.8f, 879, 2547.3f, 881.9f, 2557.3f, 887.4f, 2577.4f, 901.5f, 2590.4f, 909.4f, 2612.2f, 924.1f, 2619.2f, 928.6f, 2686.7f, 972.5f, 2711.3f, 980.5f, 2720.6f, 983.6f, 2729.1f, 986.2f, 2822.5f, 1016.9f, 2831.4f, 1019.4f, 2870.5f, 1022.9f, 2898.6f, 1025.1f, 2921.1f, 1025.4f, 2941.3f, 1029.9f, 2957.8f, 1033.2f, 3004.9f, 1040.3f, 3019.2f, 1044.6f }; // the two-way road further on
        static Vector2 Beside(float[] q, float x, float o, float half)
        {
            int i = 2; while (i < q.Length - 2 && q[i] < x) i += 2; var a = new Vector2(q[i - 2], q[i - 1]); var b = new Vector2(q[i], q[i + 1]); var f = (b - a).normalized; return Vector2.LerpUnclamped(a, b, (x - a.x) / (b.x - a.x)) + new Vector2(-f.y, f.x) * (Mathf.Sign(o) * half + o);
        }
        /// The point o metres outside the northern or the southern edge of the road, level with x on its middle line.
        static Vector2 North(float x, float o) => x > 1482 ? Beside(Lane2, x, Mathf.Max(o, .001f), 5.5f) : Beside(Away, x, Mathf.Max(o, .001f), 3.75f);
        static Vector2 SouthOf(float x, float o) => x > 1484 ? Beside(Lane2, x, -Mathf.Max(o, .001f), 5.5f) : Beside(Back, x, -Mathf.Max(o, .001f), 3.75f);
        /// Fronts along the road at o metres from its edge, looking at the traffic.
        Front Nf(float x0, float x1, float o) => new Front(North(x0, o), North(x1, o), O);
        Front Sf(float x0, float x1, float o) => new Front(SouthOf(x1, o), SouthOf(x0, o), O);
        static bool College(RoadEdge e, Vector3 p) => e.name == "Suchitra Road" && p.x > 114 || e.name == "Alwal Road" && p.x < 1610;
        /// The divider from the first bollards on: low painted blocks, tall ones for a short stretch before the lane at the nursery.
        static bool Painted(RoadEdge e, Vector3 p) => e.name == "Suchitra Road" && p.x > 84;

        // ---------------------------------------------------------------- plots

        const string RoadId = "loyola:";
        static readonly (float x0, float x1, float set, float dep, float H, int lv, Action<TileBuilder, Building, Front> draw)[] Plots =
        {
            (153, 177, 4.4f, 5, 3.3f, 1, (t, b, f) => t.GangaRow(b, f)), (233, 274, 3.9f, 5.5f, 3.2f, 1, (t, b, f) => t.CarCare(b, f)),
            (392.5f, 417, 15, 20, 28.4f, 9, (t, b, f) => t.Futnani(b, f, false)), (424, 452, 15.5f, 20, 28.4f, 9, (t, b, f) => t.Futnani(b, f, true)),
            (1493.5f, 1520, 11.5f, 11, 7.4f, 2, (t, b, f) => t.AimsCorner(b, f)), (1526, 1553, 17, 17, 9.4f, 2, (t, b, f) => t.CubaMoon(b, f)),
        };
        internal static Building[] LoyolaRow()
        {
            var r = new Building[Plots.Length + Plots2.Length]; for (int i = 0; i < Plots.Length; i++)
            {
                var q = Plots[i]; Vector2 a = North(q.x0, q.set), c = North(q.x1, q.set), f = (c - a).normalized, back = new Vector2(-f.y, f.x) * q.dep; Vector2 e = c + back, g = a + back; float W = Vector2.Distance(a, c);
                r[i] = new Building { id = RoadId + i, kind = "commercial", name = "", levels = q.lv, height = q.H, estimated = true, front = 0, frontDist = q.set, main = true, area = W * q.dep, x = (a.x + e.x) * .5f, z = (a.y + e.y) * .5f, pts = new[] { a.x, a.y, c.x, c.y, e.x, e.y, g.x, g.y } };
            }
            for (int i = 0; i < Plots2.Length; i++)
            {
                var q = Plots2[i]; Vector2 f = (q.c - q.a).normalized, back = new Vector2(-f.y, f.x) * q.dep, e = q.c + back, g = q.a + back; float W = Vector2.Distance(q.a, q.c);
                r[Plots.Length + i] = new Building { id = RoadId + (Plots.Length + i), kind = "commercial", name = "", levels = q.lv, height = q.H, estimated = true, front = 0, frontDist = 8, main = true, area = W * q.dep, x = (q.a.x + e.x) * .5f, z = (q.a.y + e.y) * .5f, pts = new[] { q.a.x, q.a.y, q.c.x, q.c.y, e.x, e.y, g.x, g.y } };
            }
            return r;
        }
        void RoadHouse(Building b) { int i = int.Parse(b.id.Substring(RoadId.Length)); (i < Plots.Length ? Plots[i].draw : Plots2[i - Plots.Length].draw)(this, b, Edge(b, 0)); }

        void GangaRow(Building b, Front f)
        {
            var pt = Block(b, f, C(112, 138, 150)); float W = f.W; Stores(f, 0, W, 2.9f, 325, -34, 323, 326, 0, 325, 0); foreach (float s in new[] { W * .1f, W * .32f }) Strut(d.Far(Mat.Metal), f.P(s, 3.2f, -.4f), f.P(s, 5.4f, -.4f), .07f, Dark);
            Bar(pt, f, .4f, 8.6f, 3.1f, 5.4f, -.1f, .2f, C(202, 212, 180)); Mark(f, 4.5f, 3.3f, .22f, 8, 330, 4); Fascia(f, 8.8f, 12.6f, 2.7f, 1, 331, 4, C(30, 78, 166), .8f); Fascia(f, 12.8f, 16.4f, 2.8f, .9f, -19, 4, C(210, 206, 196), .7f); Fascia(f, 16.6f, 20.4f, 2.8f, .9f, -24, 4, C(176, 52, 44), .7f); Fascia(f, 20.6f, W, 2.8f, .9f, 331, 4, C(30, 78, 166), .7f);
            foreach (var (s, o, v, y) in new[] { (3.5f, 2.4f, Prop.Van, 92f), (12f, 2.2f, Prop.Auto, 84), (15.4f, 2.4f, Prop.Auto, 98) }) Park(v, W3(f.P(s, .02f, o)), Yaw(f.nrm) + y, 1.5f, 3, true); Parked(f, 18.5f, W - 1, 1.6f, 8, .3f); d.Put(Prop.Tyre, W3(f.P(7.4f, .02f, .9f)), 0); d.Put(Prop.Tyre, W3(f.P(7.4f, .2f, .9f)), 40);
        }
        /// Low row with faded boards on its roof: car care, keys and a property office.
        void CarCare(Building b, Front f)
        {
            var pt = Block(b, f, C(140, 126, 104), 180); float W = f.W; Stores(f, 0, W, 2.7f, -34, 326, 325, 0, 323, 325, 326, 0, 325, 326, 325, 0, 325); Bar(pt, f, 0, W * .42f, 2.5f, 3.5f, 0, .9f, C(188, 172, 138)); Mark(f, 4.4f, 2.62f, .92f, 4.2f, 334, 5); Fascia(f, W * .24f, W * .4f, 2.55f, .8f, -57, 4, C(196, 182, 150), 1);
            var tin = d.Far(Mat.Iron); foreach (var (s0, s1) in new[] { (0f, W * .42f), (W * .42f, W) }) { tin.Panel(f.P(s0, 2.62f, 2.6f), f.P(s0, 3.5f, -.4f), f.P(s1, 3.5f, -.4f), f.P(s1, 2.62f, 2.6f), C(164, 168, 164)); tin.Panel(f.P(s1, 2.58f, 2.6f), f.P(s1, 3.46f, -.4f), f.P(s0, 3.46f, -.4f), f.P(s0, 2.58f, 2.6f), C(84, 84, 84)); } for (float s = .1f; s < W; s += 3.6f) Post(f, s, 2.6f, 2.5f);
            Bar(d.Far(Mat.Metal), f, .3f, 8.4f, 3.6f, 5.9f, .5f, .56f, Dark); Mark(f, 4.35f, 3.65f, .58f, 8, 332, 3.6f); Bar(d.Far(Mat.Metal), f, 8.6f, 12.4f, 3.5f, 5.5f, .5f, .56f, Dark); Mark(f, 10.5f, 3.55f, .58f, 3.7f, 333, 2);
            for (int i = 0; i < 7; i++) { float s = 14 + i * 4.4f; Fascia(f, s, s + 3.4f, 2.7f + i % 2 * .3f, .85f, -1 - (i * 13 + 4) % 64, 4, new[] { C(206, 200, 186), C(214, 178, 60), C(70, 110, 160) }[i % 3], 2.8f); }
            Bar(d.Far(Mat.Concrete), f, 0, W, 0, .16f, 0, 3, C(156, 148, 134)); Parked(f, W * .35f, W - 1, 3, 17, .25f); foreach (float s in new[] { 6.2f, 7f, 7.9f }) d.Put(Prop.Chair, W3(f.P(s, .16f, 1.9f)), s * 70); foreach (float s in new[] { W * .52f, W * .56f, W * .74f }) Bar(d.Far(Mat.Paint), f, s, s + .7f, .1f, 1.2f, 3.4f, 3.46f, s < W * .6f ? C(206, 174, 50) : C(40, 44, 54));
        }

        /// Three-storey staff quarters: weathered cream walls with a rounded balcony at the corner of every floor.
        static bool Quarters(Building b) => b.x > 130 && b.x < 292 && b.z > 0 && b.z < 130 && b.area < 560 && b.area > 100 && b.height > 7 && b.id.StartsWith("35622");
        void QuarterBlock(Building b)
        {
            const int N = 3; float H = 10.2f, S = 3.2f; var r = new Rng(Geo.Hash(b.id)); var wall = Shade(C(228, 222, 204), r.Range(.94f, 1.04f)); wall.a = (byte)(r.Next() < .3f ? 180 : 255); if (wall.a == 180) wall = new Color32(212, 206, 192, 180); var white = C(224, 220, 208); var all = new int[b.pts.Length / 2]; for (int i = 0; i < all.Length; i++) all[i] = i; Shell(b, H, N, wall, all); var pt = d.Far(Mat.Paint);
            foreach (int e in all)
            {
                var f = Edge(b, e); float W = f.W; if (W < .3f) continue; Face(f, 0, W, 0, H, .005f, -1, 1, 1, wall, r.Next()); Bar(pt, f, 0, W, H - .1f, H + .1f, 0, .3f, white); if (W < 2.4f) continue; bool balc = W > 7.5f; float from = balc ? 3.9f : 0; int n = Mathf.Max(1, Mathf.RoundToInt((W - from) / 3.3f)); float w = (W - from) / n;
                for (int j = 0; j < N; j++)
                {
                    float y = .5f + j * S; for (int i = 0; i < n; i++) { float s = from + (i + .5f) * w; Pane(f, s, y + .9f, Mathf.Min(1.3f, w * .5f), 1.2f, white, C(48, 50, 54), (i * 5 + j * 3 + e) % 7 == 0); Bar(pt, f, s - .95f, s + .95f, y + 2.35f, y + 2.43f, 0, .5f, white); }
                    if (!balc) continue; Bar(pt, f, .25f, 3.6f, y, y + 2.75f, .006f, .03f, C(58, 54, 50)); if (j > 0 || r.Next() < .4f) { Balcony(f, .1f, 3.8f, y, 1.25f, .85f, white); Bar(pt, f, .1f, .4f, y, y + S, 1.05f, 1.25f, white); Bar(pt, f, 3.5f, 3.8f, y, y + S, 1.05f, 1.25f, white); Bar(pt, f, .1f, 3.8f, y + 2.35f, y + S - .16f, 1.05f, 1.25f, white); Haunch(f, .4f, 3.5f, y + 2.35f, 1.255f, white); }
                    if (r.Next() < .4f) for (float s = .6f; s < 3.2f; s += .55f) Bar(d.Near(Mat.Paint), f, s, s + .42f, y + 1.1f, y + 1.9f, 1.16f, 1.19f, r.Pick(Paints));
                }
                if (balc) Bar(d.Near(Mat.Paint), f, W - .35f, W - .22f, 0, H, .02f, .14f, C(132, 126, 116));
            }
            d.Put(Prop.Tanks, new Vector3(b.x, H, b.z), r.Range(0, 360));
        }
        /// Rounded shoulders under a beam, which make a square opening look like a flat arch.
        void Haunch(Front f, float s0, float s1, float top, float o, Color32 c)
        {
            var m = d.Far(Mat.Paint); float R = Mathf.Min(.85f, (s1 - s0) * .3f); for (int i = 0; i < 4; i++) { float a = Mathf.PI * .5f * i / 4, b = Mathf.PI * .5f * (i + 1) / 4; Vector2 u = new(R - Mathf.Cos(a) * R, R * .62f * (1 - Mathf.Sin(a))), v = new(R - Mathf.Cos(b) * R, R * .62f * (1 - Mathf.Sin(b))); m.Panel(f.P(s0 + u.x, top - u.y, o), f.P(s0 + u.x, top, o), f.P(s0 + v.x, top, o), f.P(s0 + v.x, top - v.y, o), c); m.Panel(f.P(s1 - v.x, top - v.y, o), f.P(s1 - v.x, top, o), f.P(s1 - u.x, top, o), f.P(s1 - u.x, top - u.y, o), c); }
        }

        /// Ninety metres of flats along the road: four floors of deep balconies behind flat arches over dark ground-floor shops.
        void LongFlats(Building b)
        {
            const float H = 15.6f, S = 3.35f; var white = C(222, 220, 212); int n = b.pts.Length / 2, e = b.front; Shell(b, H, 4, C(216, 212, 200), e); var pt = d.Far(Mat.Paint); var f = Edge(b, e); float W = f.W; var r = new Rng(930); int bays = Mathf.RoundToInt(W / 4.9f); float w = W / bays; Face(f, 0, W, 0, H, .005f, -1, 1, 1, C(204, 200, 188), .3f); Bar(pt, f, 0, W, 0, 2.5f, .01f, .03f, C(52, 48, 44)); int k0 = b.id.Length;
            for (int i = 0; i <= bays; i++) Bar(pt, f, Mathf.Max(0, i * w - .22f), Mathf.Min(W, i * w + .22f), 0, H, 0, i % 4 == 0 ? 1.75f : 1.5f, i % 4 == 0 ? Shade(white, .94f) : white);
            for (int j = 0; j < 4; j++)
            {
                float y = 2.6f + j * S; Bar(pt, f, 0, W, y - .22f, y, 0, 1.6f, Shade(white, .9f)); Bar(pt, f, 0, W, y + S - .75f, y + S - .22f, 1.3f, 1.5f, white); Bar(pt, f, 0, W, y, y + 2.6f, .01f, .03f, C(70, 66, 60));
                for (int i = 0; i < bays; i++)
                {
                    float a = i * w + .22f, c = (i + 1) * w - .22f; float roll = r.Next(); Haunch(f, a, c, y + S - .75f, 1.505f, white); Bar(pt, f, a, c, y, y + .92f, 1.42f, 1.56f, roll < .12f ? C(178, 150, 120) : Shade(white, r.Range(.93f, 1.02f))); Pane(f, (a + c) * .5f + .7f, y + .8f, 1.2f, 1.3f, C(150, 140, 124), C(50, 54, 58)); Bar(pt, f, a + .5f, a + 1.4f, y, y + 2.1f, .03f, .07f, C(92, 62, 42));
                    if (roll > .8f) Bar(d.Far(Mat.Paint), f, a, c, y + .92f, y + S - .75f, 1.4f, 1.45f, r.Next() < .5f ? C(40, 96, 66) : C(72, 84, 92)); else if (roll > .45f) for (float s = a + .4f; s < c - .6f; s += r.Range(.5f, .9f)) Bar(d.Near(Mat.Paint), f, s, s + .44f, y + 1.2f, y + 1.95f, 1.2f, 1.23f, r.Pick(Paints)); if (roll < .2f) d.Put(Prop.Aircon, W3(f.P(a + .5f, y + 1, 1.72f)), Yaw(-f.nrm));
                }
            }
            Bar(pt, f, 0, W, H - .3f, H + .9f, 1.1f, 1.6f, white); for (int i = 0; i < bays; i += 2) { d.Far(Mat.Shutter).Panel(f.P(i * w + .4f, 0, .05f), f.P(i * w + .4f, 2.3f, .05f), f.P(i * w + w - .4f, 2.3f, .05f), f.P(i * w + w - .4f, 0, .05f), r.Pick(Shutters)); }
            for (float s = 9; s < W; s += 21) d.Put(Prop.Tanks, W3(f.P(s, H, -5)), s * 40);
        }

        /// One of the two towers behind the gate: grey-beige with brown panels, white balcony bands and louvres. Ten levels with the parking floor.
        void Futnani(Building b, Front front, bool east)
        {
            float H = b.height; const float G = 3.4f; float S = (H - G) / 9; var body = C(178, 166, 148); var brown = C(150, 82, 46); var white = C(228, 224, 216); Shell(b, H, 10, body, 0, 1, 2, 3); var pt = d.Far(Mat.Paint); for (int e = 0; e < 4; e++)
            {
                var f = e == 0 ? front : Edge(b, e); float W = f.W; Face(f, 0, W, 0, H, .005f, -1, 1, 1, body, .2f + e * .2f); Bar(pt, f, 0, W, .1f, G - .5f, .01f, .03f, C(46, 44, 42)); for (float s = .3f; s < W; s += 3.4f) Bar(pt, f, s, s + .5f, 0, G, 0, .3f, C(196, 186, 168)); if (e == 2) { Face(f, 0, W, G, H, .02f, 1, Mathf.RoundToInt(W / 3.2f), 9, body, .4f); continue; }
                float at = .2f; int k = e + (east ? 1 : 0); while (at < W - 1.5f)
                {
                    float left = W - at; int kind = k++ % 4; float w = kind is 0 or 2 ? 4.3f : kind == 1 ? 2.3f : 1.7f; if (w > left) w = left; if (kind is 0 or 2 && w < 3) kind = 1; float a = at, c = at + w; at = c;
                    if (kind == 1) { Bar(pt, f, a, c, G, H + .3f, 0, .35f, brown); for (int j = 0; j < 9; j++) { float y = G + j * S; Pane(f, (a + c) * .5f, y + .9f, Mathf.Min(1.3f, w * .6f), 1.25f, white, C(56, 62, 66), j % 3 == k % 3, .34f); Bar(pt, f, a, c, y - .1f, y, .3f, .5f, Shade(body, 1.08f)); } continue; }
                    if (kind == 3) { Bar(pt, f, a, c, G, H + .6f, 0, .5f, Shade(body, .96f)); for (float y = G + .4f; y < H; y += .42f) Bar(d.Far(Mat.Paint), f, a + .1f, c - .1f, y, y + .16f, .5f, .56f, white); continue; }
                    bool round = e == 0 && a < 6 && !east || e == 1 && east; for (int j = 0; j < 9; j++)
                    {
                        float y = G + j * S, o = 1.55f; Bar(pt, f, a, c, y, y + S - .3f, .006f, .03f, C(92, 82, 70)); Bar(pt, f, a + .5f, a + w * .62f, y, y + 2.15f, .03f, .07f, white); Bar(pt, f, a + .62f, a + w * .62f - .12f, y + .1f, y + 2.05f, .07f, .09f, C(58, 66, 70)); Bar(pt, f, a, c, y - .3f, y + .16f, 0, o, white); Bar(pt, f, a, a + .16f, y, y + S, 0, o - .2f, Shade(body, 1.06f)); Bar(pt, f, c - .16f, c, y, y + S, 0, o - .2f, Shade(body, 1.06f));
                        if (round) { Bar(pt, f, a, c, y + .16f, y + .75f, o - .1f, o, white); Bar(pt, f, a, a + .1f, y + .16f, y + .75f, .3f, o, white); } Bar(d.Far(Mat.Metal), f, a, c, y + 1.02f, y + 1.09f, o - .1f, o - .03f, C(226, 224, 220)); for (float s = a + .1f; s < c; s += .3f) Bar(d.Near(Mat.Metal), f, s, s + .03f, y + .16f, y + 1.02f, o - .08f, o - .05f, C(226, 224, 220)); int q = (j * 7 + k * 3 + e) % 11; if (q == 2) Bar(pt, f, a + .2f, c - .2f, y + .2f, y + 1.9f, o - .3f, o - .26f, C(206, 200, 188)); else if (q == 5) for (float s = a + .5f; s < c - .7f; s += .7f) Bar(d.Near(Mat.Paint), f, s, s + .5f, y + 1, y + 1.8f, .9f, .93f, Paints[(int)(s * 7 + j) % 24]);
                    }
                    Bar(pt, f, a, c, H - .1f, H + .1f, 0, 1.55f, white);
                }
                Bar(pt, f, 0, W, H + .1f, H + 1, -.2f, .1f, e == 0 ? white : body);
            }
            var mid = new Vector3(b.x - O.x, H, b.z - O.z); d.Far(Mat.Paint).Box(mid, front.dir, front.nrm, 8, 3.4f, 5, body); d.Far(Mat.Paint).Box(mid + Vector3.up * 3.4f, front.dir, front.nrm, 8.6f, .3f, 5.6f, white); d.Put(Prop.Tanks, new Vector3(b.x + 7, H, b.z + 4), 30);
        }

        void AimsCorner(Building b, Front f)
        {
            var pt = Block(b, f, C(168, 158, 148), 180); float W = f.W; var lilac = C(150, 126, 178); Steps(f, 0, W, .8f, 3.4f, C(150, 88, 72)); Bar(pt, f, 0, W, 0, .8f, 0, 3.4f, C(162, 150, 138)); void Up(float s0, float s1, float y0, float y1, Color32 c) => Bar(d.Far(Mat.Paint), f, s0, s1, y0, y1, 0, .05f, c);
            foreach (float s in new[] { 0f, W * .2f, W * .45f, W * .7f, W - .4f }) Bar(pt, f, s, s + .4f, .8f, 7.4f, 0, .5f, C(186, 178, 168)); d.Far(Mat.Shutter).Panel(f.P(.5f, .8f, .06f), f.P(.5f, 3.4f, .06f), f.P(W * .2f, 3.4f, .06f), f.P(W * .2f, .8f, .06f), C(206, 176, 92)); Mark(f, W * .105f, 1.6f, .08f, 3.4f, 347, 2.4f);
            Up(W * .22f, W * .7f, .8f, 3.4f, C(40, 52, 58)); for (int i = 0; i < 4; i++) Mark(f, W * .27f + i * W * .115f, .95f, .07f, 1.85f, 357, .8f); Up(W * .72f, W - .4f, .8f, 3.4f, C(56, 40, 36)); Bar(pt, f, 0, W, 3.7f, 3.95f, 0, 2.2f, C(170, 160, 150));
            d.Far(Mat.Shutter).Panel(f.P(.5f, 4.2f, .06f), f.P(.5f, 6.6f, .06f), f.P(W * .2f, 6.6f, .06f), f.P(W * .2f, 4.2f, .06f), C(116, 98, 88)); Up(W * .21f, W * .45f, 4, 6.8f, lilac); Up(W * .46f, W * .7f, 4, 6.8f, C(108, 92, 84)); Up(W * .72f, W - .4f, 4, 6.8f, C(60, 56, 54)); Rail(f, 0, W, 3.95f, 2.1f);
            Fascia(f, .2f, W * .21f, 3.4f, 1.9f, 347, 2.4f, C(228, 232, 220), 2.5f); Fascia(f, W * .22f, W * .66f, 3.5f, 2.4f, 348, 4.5f, C(232, 122, 44), 2.6f); Fascia(f, W * .74f, W, 7.55f, 1.8f, 349, 2, C(31, 28, 26), 1); Fascia(f, W * .72f, W * .98f, 2.5f, 1, -45, 4, C(60, 44, 40), 2.4f); Bar(pt, f, -.3f, W + .3f, 7.2f, 7.5f, 0, 2, C(176, 168, 158));
            Fascia(f, W + .8f, W + 6, .3f, 2.4f, 349, 2, C(31, 28, 26), -.6f); Fascia(f, W + 6.4f, W + 11, 1.6f, 2.6f, 351, 1.7f, C(38, 88, 170), -.6f); Bar(pt, f, W, W + 12, 0, 4, -1.4f, -1, C(170, 154, 130)); Parked(f, 1, W - 2, 6.6f, 33, .3f); Parked(f, W + 1, W + 11, 1.8f, 35, .15f);
            var g = new Front(North(1521, 5.2f), North(1524, 6.4f), O); Post(g, .1f, 4.6f, 0); Post(g, 2.7f, 4.6f, 0); Bar(d.Far(Mat.Metal), g, 0, 2.8f, 1.9f, 4.6f, -.06f, .02f, Dark); Mark(g, 1.4f, 1.98f, .03f, 2.75f, 350, 1.1f);
        }
        /// Two white fronts with gables and pointed windows, a brown sign between them.
        void CubaMoon(Building b, Front f)
        {
            var white = C(236, 234, 228); var pt = Block(b, f, white); float W = f.W, w = W * .4f, gap = W - 2 * w; void Gable(float a, float c, float y, float h) { float m = (a + c) * .5f; pt.Panel(f.P(a - .4f, y, .3f), f.P(m, y + h, .3f), f.P(m, y + h, .3f), f.P(c + .4f, y, .3f), white); Bar(pt, f, a - .5f, c + .5f, y - .5f, y, 0, .8f, white); Strut(pt, f.P(a - .5f, y, .5f), f.P(m, y + h + .1f, .5f), .35f, white); Strut(pt, f.P(m, y + h + .1f, .5f), f.P(c + .5f, y, .5f), .35f, white); Strut(pt, f.P(a + 2, y + .5f, .32f), f.P(m, y + h * .55f, .32f), .3f, C(96, 100, 108)); Strut(pt, f.P(m, y + h * .55f, .32f), f.P(c - 2, y + .5f, .32f), .3f, C(96, 100, 108)); }
            foreach (int k in new[] { 0, 1 })
            {
                float a = k == 0 ? 0 : W - w, c = a + w; Bar(pt, f, a, c, 9, 9.4f, 0, .4f, white); Gable(a, c, 9.6f, 2.2f); for (int i = 0; i < 3; i++) { float s = a + w * (i + .5f) / 3, u = i == 1 ? 1 : .82f; Arch(f, s, 5.2f, 2.1f * u, 3.2f, .03f, C(52, 54, 58)); foreach (int q in new[] { -1, 1 }) Bar(pt, f, s + q * 1.25f - .16f, s + q * 1.25f + .16f, 5, 8.8f, 0, .3f, white); } Bar(pt, f, a, c, 4.6f, 4.9f, 0, .6f, white);
                if (k == 1) { Fascia(f, a - .3f, c + .3f, 3.4f, 1.9f, 353, 5, C(36, 72, 154), 1); Awning(f, a, c, 3.3f, 1.8f, .7f, C(206, 186, 150), C(190, 168, 130)); Bar(pt, f, a + 1, c - 1, .1f, 2.7f, 0, .04f, C(72, 44, 36)); } else Bar(pt, f, a + 1.4f, c - 1.4f, .1f, 3.2f, 0, .04f, C(66, 60, 56));
            }
            float g0 = w + .1f, g1 = W - w - .1f; Bar(pt, f, g0, g1, 6.4f, 9.6f, .1f, .5f, C(110, 70, 54)); Mark(f, (g0 + g1) * .5f, 7.2f, .52f, gap - .5f, 352, 3); for (float s = g0; s < g1; s += .3f) Bar(d.Near(Mat.Metal), f, s, s + .06f, 3.6f, 6.4f, .3f, .36f, C(190, 190, 190)); Bar(pt, f, g0, g1, 0, 3.5f, 0, .05f, C(40, 38, 36)); Apron(f, 15);
            foreach (float s in new[] { 1.5f, w + .8f, W - w - .8f, W - 1.4f }) d.Put(Prop.Palm, W3(f.P(s, 0, 2.8f)), s * 50, .62f); d.Put(Prop.Suv, W3(f.P(W * .52f, .02f, 7)), Yaw(-f.nrm)); d.Put(Prop.Hatch, W3(f.P(W * .8f, .02f, 6)), Yaw(-f.nrm) + 14);
            // food stalls under a tin roof in front of the bar
            Shed(f, -3, w * .7f, 8, 4.6f, 2.8f, C(120, 116, 110), C(120, 70, 54), 1, 60); Fascia(f, w * .7f, w * .7f + 3, 2.1f, 1.9f, 354, 1.6f, C(90, 58, 48), 8); Awning(f, w * .72f, w * .72f + 3.4f, 2.1f, 1.2f, .3f, C(190, 40, 44), C(232, 228, 220));
        }
        /// Low hall with green shutters facing the stop at the end of the divider.
        void GreenShutters(Building b)
        {
            const float H = 4.6f; Shell(b, H, 1, C(150, 142, 128), 0); var f = Edge(b, 0); float W = f.W; int n = Mathf.RoundToInt(W / 4); var c = C(150, 142, 128); c.a = 180; Face(f, 0, W, 0, H, .005f, -1, 1, 1, c, .4f); for (int i = 0; i < n; i++) { float a = i * W / n + .3f, e = (i + 1) * W / n - .3f; d.Far(Mat.Shutter).Panel(f.P(a, .1f, .05f), f.P(a, 3, .05f), f.P(e, 3, .05f), f.P(e, .1f, .05f), i % 4 == 3 ? C(120, 116, 104) : C(58, 104, 76)); } Bar(d.Far(Mat.Concrete), f, -.3f, W + .3f, 3.3f, 3.5f, 0, 2.2f, Grey); Apron(f, 5);
        }

        // ---------------------------------------------------------------- roadside

        /// Boundary wall from a to b as seen from the road: 0 rough stone, 1 grey blocks, 2 stained plaster, 3 painted in the given colour.
        void Bound(Front f, float h, int kind, Color32 c)
        {
            float W = f.W; if (W < .1f) return; if (Crosses(f)) { if (W > 5) { int n = Mathf.CeilToInt(W / 2.5f); for (int i = 0; i < n; i++) Bound(new Front(Vector2.Lerp(f.a, f.c, (float)i / n), Vector2.Lerp(f.a, f.c, (i + 1f) / n), O), h, kind, c); } return; } var cap = d.Far(Mat.Concrete); d.solid.Panel(f.P(0, 0, 0), f.P(0, 2.4f, 0), f.P(W, 2.4f, 0), f.P(W, 0, 0), White); d.solid.Panel(f.P(W, 0, -.3f), f.P(W, 2.4f, -.3f), f.P(0, 2.4f, -.3f), f.P(0, 0, -.3f), White); if (kind == 2) { var k = c; k.a = 180; Face(f, 0, W, 0, h, 0, -1, 1, 1, k, Mathf.Repeat(f.a.x * .37f, 1)); } else d.Far(kind == 0 ? Mat.Stone : kind == 1 ? Mat.Block : Mat.Paint).Panel(f.P(0, 0, 0), f.P(0, h, 0), f.P(W, h, 0), f.P(W, 0, 0), c, Mathf.Repeat(f.a.x, 300));
            d.Far(kind == 0 ? Mat.Stone : Mat.Paint).Panel(f.P(W, 0, -.3f), f.P(W, h, -.3f), f.P(0, h, -.3f), f.P(0, 0, -.3f), Shade(c, .9f)); cap.Panel(f.P(0, h, 0), f.P(0, h, -.3f), f.P(W, h, -.3f), f.P(W, h, 0), C(160, 154, 142)); if (kind is 1 or 2) for (float s = 0; s < W; s += 4) Bar(cap, f, s, s + .28f, 0, h + .08f, -.32f, .05f, C(156, 150, 140));
        }
        /// Fence of diamond mesh between concrete posts on a low kerb.
        void Mesh(Front f, float h) { float W = f.W; var con = d.Far(Mat.Concrete); Bar(con, f, 0, W, 0, .25f, -.12f, .12f, C(150, 142, 130)); for (float s = 0; s < W; s += 3) Bar(d.Far(Mat.Metal), f, s - .04f, s + .04f, 0, h + .1f, -.04f, .04f, C(108, 88, 74)); Bar(d.Far(Mat.Metal), f, 0, W, h - .03f, h + .02f, -.025f, .025f, C(112, 96, 84)); var g = new Front(f.c, f.a, O); float w = (h - .3f) * 4; int n = Mathf.Max(1, Mathf.RoundToInt(W / w)); for (int i = 0; i < n; i++) { Mark(f, (i + .5f) * W / n, .28f, 0, W / n, 355, W / n / (h - .3f)); Mark(g, (i + .5f) * W / n, .28f, 0, W / n, 355, W / n / (h - .3f)); } d.solid.Panel(f.P(0, 0, 0), f.P(0, 2, 0), f.P(W, 2, 0), f.P(W, 0, 0), White); d.solid.Panel(f.P(W, 0, 0), f.P(W, 2, 0), f.P(0, 2, 0), f.P(0, 0, 0), White); }
        /// Lamp post of the divider: a grey tube, two green arms curling up and outwards with a brace, a flat lamp at each end.
        void TwinLamp(Vector3 at, Vector3 r, Vector3 dir)
        {
            var p = L(at); r = r.normalized; var m = d.Far(Mat.Metal); var tube = C(150, 154, 154); var green = C(70, 140, 112); var up = Vector3.up; Turn(m, p, up, r, new[] { (.14f, 0f), (.12f, .1f), (.1f, 3f), (.06f, 8.6f), (0f, 8.62f) }, 8, tube); d.Far(Mat.Concrete).Box(p, r, dir, .55f, .5f, .55f, C(120, 114, 104)); d.posts.Add((at, .18f, 8));
            foreach (int s in new[] { -1, 1 }) { d.Head(at + r * s * 2.72f, 8.25f); Vector3 P(float x, float y) => p + r * s * x + up * y; var q = new[] { P(0, 7.1f), P(.35f, 7.5f), P(.8f, 7.95f), P(1.35f, 8.25f), P(1.95f, 8.4f), P(2.5f, 8.42f) }; for (int i = 0; i + 1 < q.Length; i++) Strut(m, q[i], q[i + 1], .06f, green); Strut(m, P(0, 8.35f), P(.8f, 7.95f), .04f, green); Strut(m, P(0, 7.8f), P(.55f, 7.72f), .035f, green); m.Box(P(2.72f, 8.36f), r, dir, .62f, .09f, .24f, C(84, 88, 90), true); d.Near(Mat.Paint).Box(P(2.72f, 8.34f), r, dir, .5f, .02f, .18f, C(250, 246, 232), true); }
        }
        /// Red and white plastic bollard.
        void Bollard(Vector3 at, uint seed) { var q = new Rng(seed); if (q.Next() < .12f) return; var p = L(at) + new Vector3(q.Range(-.1f, .1f), 0, q.Range(-.1f, .1f)); var lean = new Vector3(q.Range(-.09f, .09f), 1, q.Range(-.09f, .09f)).normalized; var m = d.Far(Mat.Paint); var red = C(206, 62, 40); var side = Vector3.Cross(lean, Vector3.forward).normalized; Turn(m, p, lean, side, new[] { (.2f, 0f), (.19f, .05f), (.06f, .07f), (.06f, .9f), (0f, .92f) }, 8, red); foreach (float y in new[] { .38f, .56f, .74f }) Turn(m, p + lean * y, lean, side, new[] { (.064f, 0f), (.064f, .09f) }, 8, C(232, 230, 226)); }
        /// Concrete fence posts without their wire, white once, most of them leaning.
        void Stub(Vector2 at, uint seed) { var q = new Rng(seed); if (q.Next() < .1f) return; var p = L(at); var tip = p + new Vector3(q.Range(-.16f, .16f), q.Range(1.15f, 1.45f), q.Range(-.16f, .16f)); if (q.Next() < .07f) tip = p + new Vector3(q.Range(-.9f, .9f), .7f, q.Range(-.9f, .9f)); Strut(d.Far(Mat.Concrete), p, tip, .16f, Shade(C(204, 198, 186), q.Range(.85f, 1.05f))); d.posts.Add((Geo.V3(at), .14f, 1.2f)); if (q.Next() < .1f) Strut(d.Far(Mat.Concrete), p + new Vector3(.9f, 0, .5f), tip, .12f, C(186, 180, 168)); }
        /// Pots standing in rows at the edge of a nursery, clay and white plastic, with plants behind.
        void PotRow(Front f, float s0, float s1, float o, uint seed)
        {
            var q = new Rng(seed); var cols = new[] { C(178, 74, 48), C(188, 84, 54), C(226, 222, 212), C(196, 92, 60), C(60, 110, 160), C(214, 176, 80) }; for (int row = 0; row < 3; row++) for (float s = s0; s < s1; s += q.Range(.42f, .62f)) { if (q.Next() < .12f) continue; var p = f.P(s, 0, o - row * .5f); float R = q.Range(.13f, .22f), h = q.Range(.26f, .5f); (row == 0 ? d.Far(Mat.Paint) : d.Near(Mat.Paint)).Drum(p, R, h, 8, cols[(int)(s * .35f + row + seed) % 6]); if (row > 0 && q.Next() < .7f) d.Put(q.Next() < .6f ? Prop.Shrub : Prop.Weed, W3(p) + Vector3.up * h * .8f, q.Range(0, 360), q.Range(.3f, .55f)); }
        }
        void Plants(Front f, float s0, float s1, float o0, float o1, float size, uint seed) { var q = new Rng(seed); for (float s = s0; s < s1; s += .9f) for (float o = o0; o > o1; o -= 1) if (q.Next() < .82f) d.Put(q.Next() < .7f ? Prop.Shrub : Prop.Weed, W3(f.P(s + q.Range(-.3f, .3f), 0, o + q.Range(-.3f, .3f))), q.Range(0, 360), size * q.Range(.6f, 1.2f)); }

        void Loyola()
        {
            float S = ix.w.tileSize; if (O.x + S < 60 || O.x > 1600 || O.z + S < -90 || O.z > 900) return; bool In(Vector2 p) => p.x >= O.x && p.x < O.x + S && p.y >= O.z && p.y < O.z + S; var red = C(176, 74, 48);
            void Keep(Vector2 p, float r) => taken.Add(new Vector3(p.x, p.y, r)); void Grow(Prop k, Vector2 p, float s, float yaw) { if (!In(p) || Built(p, 1) || ix.RoadGap(p) < .5f) return; d.Put(k, Geo.V3(p), yaw, s); d.posts.Add((Geo.V3(p), k == Prop.Euca ? .24f * s : .28f * s, 3)); }
            for (float x = 120; x < 1480; x += 5) { Keep(North(x, 3), 4); Keep(SouthOf(x, 3), 4); } // lanes leave the verges alone

            // ---- the wood on the south side: leaning posts along the verge, dry trees, the old stone wall in the shade
            float Set(float x) => x < 152 ? 8.4f : x < 200 ? Mathf.Lerp(8.4f, 6, (x - 152) / 40) : x < 262 ? 6 : x < 330 ? Mathf.Lerp(6, 11, (x - 262) / 60) : x < 1040 ? 11 : Mathf.Lerp(11, 8, (x - 1040) / 60);
            for (float x = 150; x < 1126; x += 6) { var f = new Front(SouthOf(x + 6, Set(x + 6)), SouthOf(x, Set(x)), O); if (!In((f.a + f.c) * .5f)) continue; uint h = Geo.Hash("sw" + (int)x); if (h % 41 == 3) continue; Bound(f, 1.95f + (h & 3) * .05f, 0, Shade(C(214, 204, 190), .86f + (h >> 3 & 3) * .06f)); }
            for (float x = 158; x < 1128; x += 4.3f) { var p = SouthOf(x, 2.9f + (Geo.Hash("sp" + (int)x) & 7) * .06f); if (In(p)) Stub(p, Geo.Hash("st" + (int)x)); }
            {
                var r = new Rng(1207); foreach (var (o0, o1, gap, lo, hi) in new (float, float, float, float, float)[] { (3.3f, 5.2f, 8, 1.05f, 1.6f), (7.2f, 10, 6.5f, 1.1f, 1.7f), (13f, 18, 7, 1.1f, 1.8f), (21f, 30, 8, 1.2f, 1.9f), (34f, 48, 10, 1.3f, 2f) })
                    for (float x = 152 + r.Range(0, gap); x < 1470; x += gap * r.Range(.6f, 1.3f)) { float k = r.Next(), s = r.Range(lo, hi), yaw = r.Range(0, 360), o = r.Range(o0, o1); if (x > 1120 && o > 5.5f) continue; if (x < 150 || Mathf.Abs(x - 1158) < 12) continue; bool first = o < 6; Grow(k < .34f ? Prop.Open : k < .66f ? Prop.Thorn : k < .84f ? Prop.Rain : k < .95f ? Prop.Neem : Prop.Ficus, SouthOf(x, o), first && k < .34f ? s * 1.1f : s, yaw); }
                for (float x = 150; x < 1476; x += r.Range(.8f, 1.7f)) { var p = SouthOf(x, r.Range(2, x < 1120 ? 13 : 3)); float k = r.Next(), y = r.Range(0, 360), s = r.Range(.45f, 1.05f); if (In(p) && !Built(p, .5f)) d.Put(k < .8f ? Prop.Weed : Prop.Shrub, Geo.V3(p), y, k < .8f ? s : s * 1.6f); }
                foreach (var (o0, o1, gap, lo, hi) in new (float, float, float, float, float)[] { (4.4f, 6.4f, 2.6f, .22f, .42f), (7, 10.5f, 2.2f, .28f, .5f), (12.5f, 16, 2.4f, .4f, .7f), (18, 24, 3, .5f, .8f) }) for (float x = 168; x < 1118; x += gap * r.Range(.6f, 1.4f)) { float o = r.Range(o0, o1), k = r.Next(), y = r.Range(0, 360), z = r.Range(lo, hi); var p = SouthOf(x, o); if (o0 < 5 && o > Set(x) - .8f || !In(p) || Built(p, .5f) || ix.RoadGap(p) < 1.5f) continue; if (k < .5f) d.Put(k < .3f ? Prop.Thorn : Prop.Open, Geo.V3(p), y, z); else d.Put(Prop.Shrub, Geo.V3(p), y, z * 5.5f); }
                for (float x = 160; x < 1100; x += r.Range(14, 34)) { var p = SouthOf(x, r.Range(2.2f, 4)); float y = r.Range(0, 360); if (In(p)) d.Put(r.Next() < .7f ? Prop.Trash : Prop.Cement, Geo.V3(p), y, .8f); }
            }
            // colony houses behind a mesh fence, the bus shelter in front of the college
            for (float x = 1128; x < 1476; x += 6) { var f = Sf(x, x + 6, 3.4f); if (In((f.a + f.c) * .5f) && Mathf.Abs(x - 1158) > 9) Mesh(f, 1.9f); }
            if (In(SouthOf(1158, 3))) { var f = Sf(1149, 1167, 4.2f); var pt = d.Far(Mat.Paint); var blue = C(34, 52, 108); float W = f.W; Bar(pt, f, 0, W * .66f, 2.7f, 3.05f, -1.2f, 1.6f, blue); for (float s = .3f; s < W * .66f; s += 3) { Bar(d.Far(Mat.Metal), f, s, s + .1f, 0, 2.7f, -1, -.9f, C(70, 80, 96)); d.posts.Add((W3(f.P(s, 0, -.95f)), .1f, 2.6f)); } Bar(pt, f, .4f, W * .62f, .45f, .52f, -.8f, -.35f, C(120, 124, 128)); Shed(f, W * .7f, W, .8f, -1.6f, 2.5f, C(222, 186, 40), C(214, 176, 36), 1, 91); Fascia(f, W * .7f, W, 2.2f, .8f, -13, 4, C(226, 190, 44), 1.5f); }
            if (In(SouthOf(1120, 3))) { var f = Sf(1118, 1124, 3.2f); d.Put(Prop.PowerBox, W3(f.P(1.5f, 0, 0)), Yaw(f.nrm), 1.6f); d.Put(Prop.UtilityBox, W3(f.P(4, 0, 0)), Yaw(f.nrm), 1.3f); }
            if (In(SouthOf(1470, 1.6f))) { var f = new Front(SouthOf(1469, 2), SouthOf(1469, .9f), O); Post(SouthOf(1469, 1.45f), 3.9f, .05f); for (int i = 0; i < 5; i++) Bar(d.Far(Mat.Paint), f, .46f, .64f, i * .5f, i * .5f + .5f, -.06f, .06f, i % 2 == 0 ? C(30, 30, 32) : C(224, 222, 216)); Bar(d.Far(Mat.Metal), f, 0, 1.1f, 2.4f, 4.2f, .07f, .1f, C(150, 152, 154)); Mark(f, .55f, 2.42f, .11f, 1.05f, 345, .6f); }
            foreach (float x in new[] { 1493f, 1501.5f }) { var p = SouthOf(x, 2.2f); if (!In(p)) continue; var f = Sf(x - .5f, x + .5f, 2); var pink = x < 1495 ? C(206, 130, 160) : C(214, 146, 172); Bar(d.Far(Mat.Paint), f, 0, 1.1f, 0, 2.7f, -.6f, 0, pink); Bar(d.Far(Mat.Paint), f, -.1f, 1.2f, 2.7f, 2.9f, -.7f, .1f, C(190, 74, 100)); d.posts.Add((Geo.V3(p), .6f, 2.6f)); }

            // ---- north side
            void Put(Prop v, float x, float o, float yaw, float w = 1.7f, float l = 4) { var p = North(x, o); if (In(p)) Park(v, Geo.V3(p, .02f), yaw, w, l, true); }
            void Line(float x0, float x1, float o0, float o1, float h, int kind, Color32 c) { for (float x = x0; x < x1 - .5f; x += 6) { float e = Mathf.Min(x + 6, x1), a = Mathf.Lerp(o0, o1, (x - x0) / (x1 - x0)), b = Mathf.Lerp(o0, o1, (e - x0) / (x1 - x0)); var f = new Front(North(x, a), North(e, b), O); if (In((f.a + f.c) * .5f)) Bound(f, h, kind, Shade(c, .95f + (Geo.Hash("nl" + (int)x) & 3) * .03f)); } }
            float along = 60; // bearing of the road, near enough for parked vehicles
            Line(179, 232, 6.6f, 6.6f, 1.5f, 2, C(150, 142, 128)); Line(276, 296, 6.2f, 6, 1.4f, 2, C(164, 158, 146)); Line(298, 334, 5.4f, 5, 1.35f, 2, C(206, 202, 192)); Line(338, 372, 4.6f, 5.2f, 1.1f, 2, C(146, 140, 130));
            for (float x = 196; x < 336; x += 5) { if (x > 231 && x < 275) continue; var f = Nf(x, x + 5, 2.4f); if (!In((f.a + f.c) * .5f)) continue; float W = f.W; Bar(d.Far(Mat.Concrete), f, 0, W, 0, .17f, -1.5f, 0, C(168, 160, 146)); for (int i = 0; i < 4 && x > 286; i++) Bar(d.Far(Mat.Kerb), f, i * W / 4 + .02f, (i + 1) * W / 4 - .02f, 0, .2f, 0, .14f, i % 2 == 0 ? Ochre : Tar); }
            foreach (float x in new[] { 118f, 131, 146, 186, 214, 279, 290, 306, 322, 341, 352, 366 }) Grow(x % 3 < 1 ? Prop.Thorn : x > 270 ? Prop.Young : Prop.Open, North(x, x > 335 ? 6.5f : x > 270 ? 4.4f : 5), x > 335 ? 1.3f : .85f, x * 31);
            { var r = new Rng(611); for (float x = 180; x < 372; x += r.Range(1.5f, 3.2f)) { float o = r.Range(3.6f, 9), k = r.Next(), y = r.Range(0, 360), s = r.Range(.8f, 1.9f); if (x > 230 && x < 276) continue; var p = North(x, o); if (In(p) && !Built(p, .5f)) d.Put(k < .5f ? Prop.Shrub : Prop.Weed, Geo.V3(p), y, k < .5f ? s : s * .6f); } }
            Put(Prop.Van, 184, 2.6f, along + 180); Put(Prop.Sedan, 128, 2.2f, along);

            FutnaniGate(In, Grow);
            Line(482, 495, 5.4f, 5.4f, 1.9f, 3, C(214, 210, 200)); Line(507, 640, 10, 10.5f, 2.1f, 1, C(214, 212, 206)); Line(655, 800, 10.5f, 9, 2.2f, 1, C(190, 186, 178)); Line(856, 1112, 9.4f, 8.4f, 2, 0, C(196, 180, 164)); Line(1112, 1163, 8.4f, 12, 2, 0, C(184, 166, 152)); Line(1200, 1326, 6.8f, 6.4f, 2.1f, 1, C(222, 222, 220)); Line(1326, 1398, 7, 7, 2, 1, C(206, 202, 194));

            // pots and plants under a green net beside the lane
            if (In(North(524, 6))) { var f = Nf(508, 546, 0); var net = C(40, 116, 78); Shed(f, 1, f.W * .52f, -3.4f, -9.4f, 2.7f, net, C(150, 146, 136), 0, 3); PotRow(f, .5f, f.W * .55f, -2.6f, 71); Plants(f, 1, f.W * .5f, -5, -9, .8f, 4); Bar(d.Far(Mat.Paint), f, 7, 8.4f, .1f, .16f, -2.4f, -1.2f, White); Netting(f, f.W * .55f, f.W - 1, -2.4f, 1, net); Plants(f, f.W * .56f, f.W - 1, -4, -9, 1, 6); }
            // curry point: a banner on the trunk, a tarpaulin over benches
            if (In(North(560, 5))) { var f = Nf(551, 580, 0); Shed(f, 5, 17, -3, -8, 2.8f, C(84, 78, 70), C(66, 84, 70), 0, 9); Shed(f, 17.4f, 23, -3.4f, -8, 2.7f, C(120, 112, 100), C(52, 104, 82), 1, 12); var g = new Front(North(551.4f, 5.2f), North(553.2f, 3.2f), O); Bar(d.Far(Mat.Metal), g, 0, 2.5f, .9f, 4, -.05f, .02f, Dark); Mark(g, 1.25f, .92f, .03f, 2.4f, 337, .8f); d.Far(Mat.Paint).Drum(f.P(.6f, 0, -2.2f), .34f, 1, 12, C(34, 92, 168)); d.Far(Mat.Paint).Drum(f.P(4.4f, 0, -3.8f), .34f, 1, 12, C(34, 92, 168)); foreach (var (s, o) in new[] { (7f, -4.4f), (9.6f, -5.4f), (12f, -4.3f), (14.6f, -5.2f) }) { Bar(d.Far(Mat.Paint), f, s, s + 1.3f, .7f, .76f, o - .4f, o + .4f, C(70, 58, 50)); foreach (var (a, b) in new[] { (.2f, .7f), (1, .75f), (.2f, -.7f), (1f, -.75f) }) d.Put(Prop.Chair, W3(f.P(s + a, 0, o + b)), a * 300 + b * 90); } Parked(f, 19, 23, -1.6f, 5, .1f); }
            Put(Prop.HatchB, 581, 3, along + 4); Grow(Prop.Ficus, North(552.4f, 4.4f), 1.4f, 40); Grow(Prop.Neem, North(566, 9), 1.5f, 80); Grow(Prop.Thorn, North(575, 7.5f), 1.4f, 10);
            // cyclists' station: blue tin, a painted wall and two boards
            if (In(North(606, 8))) { var f = Nf(588, 622, 11); float W = f.W; d.Far(Mat.Iron).Panel(f.P(4, 1.9f, -.2f), f.P(4, 5.4f, -.2f), f.P(W * .62f, 5.4f, -.2f), f.P(W * .62f, 1.9f, -.2f), C(92, 172, 255)); d.Far(Mat.Iron).Panel(f.P(W * .63f, 1.9f, -.6f), f.P(W * .63f, 4.4f, -.6f), f.P(W * .8f, 4.4f, -.6f), f.P(W * .8f, 1.9f, -.6f), C(96, 176, 255)); Bound(new Front(North(588, 10.4f), North(622, 10.4f), O), 2.1f, 3, C(214, 212, 204)); var g = Nf(588, 622, 10.3f); Mark(g, W * .42f, .3f, .03f, 9, 356, 4); Bar(d.Far(Mat.Metal), g, W * .3f, W * .3f + 3.8f, 2.1f, 3.6f, -.05f, .02f, Dark); Mark(g, W * .3f + 1.9f, 2.12f, .03f, 3.7f, 338, 2.6f); Bar(d.Far(Mat.Metal), g, W * .68f, W * .68f + 4.4f, 1.4f, 3.1f, .4f, .5f, Dark); Mark(g, W * .68f + 2.2f, 1.42f, .52f, 4.3f, 338, 2.6f);
                var q = new Front(North(590.5f, 4), North(590.5f, 1.6f), O); Post(q, 1.2f, 6.2f, 0); Bar(d.Far(Mat.Metal), q, 0, 2.4f, 2.5f, 4.1f, -.14f, .1f, C(28, 52, 120)); Ad(Mat.Ads, q.P(1.2f, 2.6f, .12f), q.dir, 2.2f, 5, false); Bar(d.Far(Mat.Metal), q, 0, 2.4f, 4.9f, 6.3f, -.14f, .1f, C(28, 52, 120)); Ad(Mat.Ads, q.P(1.2f, 5, .12f), q.dir, 2.2f, 14, false); d.Far(Mat.Paint).Box(q.P(1.2f, .3f, .1f), q.dir, q.nrm, 1.3f, 1.3f, .12f, C(30, 50, 120)); }
            Put(Prop.Hatch, 603, 4.2f, along + 8); Put(Prop.HatchC, 609, 5, along + 14); Grow(Prop.Rain, North(617, 3.4f), 1.75f, 120); Grow(Prop.Open, North(598, 8.5f), 1.3f, 20);
            // plant nursery between eucalyptus trunks, the yard of red earth, the camp board and more pots
            if (In(North(641, 6))) { var f = Nf(626, 656, 0); Plants(f, 0, f.W, -2.6f, -10, 1.15f, 8); Plants(f, 0, f.W, -1.8f, -2.7f, .7f, 9); for (float s = 0; s < f.W; s += 4.2f) { Post(f, s, 2.4f, -3); if (s + 4.2f < f.W) Bar(d.Near(Mat.Metal), f, s, s + 4.2f, 2.3f, 2.36f, -3.03f, -2.97f, C(120, 100, 70)); } Bar(d.Far(Mat.Paint), f, 0, f.W, 0, .12f, -1.7f, -1.5f, C(34, 96, 66)); }
            foreach (var (x, o, s) in new[] { (628f, 5f, 1.1f), (636, 7.5f, 1.25f), (647, 5.4f, 1f) }) Grow(Prop.Euca, North(x, o), s, x * 17); Grow(Prop.Neem, North(652, 4), 1.3f, 12); Grow(Prop.Open, North(668, 5), 1.05f, 50); Grow(Prop.Open, North(680, 6.4f), 1.35f, 95);
            if (In(North(670, 6))) { var f = Nf(657, 686, 0); var y = Vector3.up * .03f; d.Far(Mat.Ground).Panel(f.P(0, .03f, -1.6f), f.P(0, .03f, -10), f.P(f.W, .03f, -10), f.P(f.W, .03f, -1.6f), C(240, 196, 170)); Netting(f, 2, f.W * .8f, -2, .7f, C(36, 104, 72)); Heap(W3(f.P(12, 0, -7)), 2.6f, .7f, 0); Heap(W3(f.P(22, 0, -6)), 1.8f, .5f, 0); foreach (var (s, k) in new[] { (5f, Prop.Trash), (17f, Prop.Tyre), (26f, Prop.Crate) }) d.Put(k, W3(f.P(s, .03f, -4.4f)), s * 33); }
            if (In(North(691, 3))) { var f = new Front(North(689, 3.4f), North(690, 1.4f), O); Bar(d.Far(Mat.Metal), f, 0, 2.4f, .7f, 2.1f, -.05f, .02f, C(170, 176, 180)); Mark(f, 1.2f, .74f, .03f, 2.3f, 342, 1.9f); foreach (float s in new[] { .1f, 2.3f }) Bar(d.Far(Mat.Metal), f, s - .03f, s + .03f, 0, .7f, -.03f, .03f, C(120, 124, 128)); }
            if (In(North(712, 5))) { var f = Nf(698, 728, 0); Shed(f, 0, 13, -2.6f, -8, 2.6f, C(58, 54, 50), C(84, 76, 66), 0, 14); PotRow(f, .5f, 12.6f, -1.9f, 23); Plants(f, 0, f.W, -3.8f, -8.6f, .95f, 15); Netting(f, 13.6f, 24, -7.4f, 2.6f, C(40, 104, 78)); Plants(f, 13, f.W, -2.2f, -4, .6f, 16); foreach (var (s, c) in new[] { (14.4f, White), (15.1f, White), (15.9f, C(214, 180, 60)), (16.8f, red), (17.5f, red), (18.2f, red), (18.9f, red) }) d.Far(Mat.Paint).Drum(f.P(s, 0, -1.9f), .3f, .75f, 10, c); }
            Grow(Prop.Rain, North(704, 6), 1.5f, 200); Grow(Prop.Neem, North(716, 4.4f), 1.6f, 140); Grow(Prop.Euca, North(726, 5), 1.1f, 60);
            // tea stall and the men who wait for work with their goods vehicles
            if (In(North(746, 5))) { var f = Nf(732, 764, 0); Shed(f, 0, 8, -3, -7.4f, 2.6f, C(74, 66, 58), C(90, 70, 54), 1, 18); d.Put(Prop.Bench, W3(f.P(4, 0, -1.9f)), Yaw(f.nrm)); Parked(f, 10, 16, -3.6f, 19, .1f); Fin(f, 9, 1.4f, -3.4f, 1, -0 + 341, .75f); }
            Put(Prop.Van, 756, 4, along + 6); Grow(Prop.Open, North(748, 3), 1.2f, 70); Grow(Prop.Thorn, North(738, 8), 1.3f, 20); Grow(Prop.Open, North(766, 4), 1.2f, 33);
            // long green shade net with tents behind it
            if (In(North(784, 3))) { var f = Nf(767, 803, 0); Netting(f, 0, f.W - 1, -2.1f, 2.3f, C(34, 100, 74)); Shed(f, 6, 13, -5, -8.6f, 2.8f, C(44, 48, 50), C(60, 60, 60), 0, 27); Shed(f, 18, 25, -5, -8.6f, 2.9f, C(168, 130, 104), C(90, 80, 70), 0, 29); }
            Grow(Prop.Rain, North(778, 6), 1.35f, 10); Grow(Prop.Euca, North(790, 5), 1.2f, 90); Grow(Prop.Euca, North(797, 7), 1.05f, 190); Put(Prop.Hatch, 802, 2.6f, along);

            JuniorGate(In); Grow(Prop.Open, North(811, 4.6f), 1.35f, 20); Grow(Prop.Rain, North(851, 5), 1.35f, 75); Grow(Prop.Palm, North(806, 14), 1.1f, 0); foreach (var (x, o) in new[] { (800f, 18f), (812, 21), (838, 20), (848, 17), (858, 22), (824, 30), (836, 32), (816, 34) }) Grow(x % 5 < 2 ? Prop.Rain : Prop.Open, North(x, o), 1.4f, x * 7);
            if (In(North(859, 5))) { var f = Nf(856, 861, 4); Bar(d.Far(Mat.Paint), f, 0, 4.4f, 0, 2.6f, -2.6f, 0, C(212, 210, 204)); Fascia(f, 0, 4.4f, 2.5f, 1.2f, -30, 4, C(214, 214, 214), .4f); Bar(d.Far(Mat.Paint), f, .5f, 3.9f, .9f, 2.1f, 0, .03f, C(48, 48, 50)); d.solid.Panel(f.P(0, 0, 0), f.P(0, 2, 0), f.P(4.4f, 2, 0), f.P(4.4f, 0, 0), White); }
            for (int i = 0; i < 4; i++) Put(Prop.Auto, 863 + i * 3.4f, 1.9f, along + 2, 1.3f, 2.65f);
            if (In(North(882, 2))) { var f = new Front(North(882, 3.4f), North(882.6f, 1.2f), O); Post(f, .4f, 4.2f, 0); Post(f, 2, 4.2f, 0); Bar(d.Far(Mat.Metal), f, .2f, 2.2f, 2.8f, 4.2f, .05f, .08f, C(200, 202, 204)); Mark(f, 1.2f, 2.84f, .1f, 1.95f, 340, 1.5f); var g = new Front(North(884, 2.6f), North(884.4f, 1.2f), O); Bar(d.Far(Mat.Metal), g, 0, 1.4f, .1f, 1.95f, -.03f, .03f, Dark); Mark(g, .7f, .12f, .04f, 1.36f, 341, .75f); }
            if (In(North(899, 4))) { var f = Nf(891, 905, 0); Shed(f, 1, 8, -2.6f, -6, 2.4f, C(36, 112, 78), C(32, 104, 74), 0, 41); Umbrella(f.P(11, 0, -2.6f), C(74, 66, 150)); Bar(d.Far(Mat.Paint), f, 9.6f, 10.7f, .1f, 1.6f, -2, -1.95f, C(196, 60, 54)); d.Put(Prop.Snacks, W3(f.P(11.4f, 0, -3)), Yaw(-f.nrm)); }

            // under the trees between the two gates
            {
                var r = new Rng(2210); foreach (var (x0, x1, o0, o1, gap, euca) in new[] { (872f, 1160f, 3.4f, 6.5f, 8.5f, .3f), (872, 1150, 11, 17, 8, .15f), (872, 1140, 20, 32, 10, .1f), (1204, 1326, 3, 5.6f, 5.6f, .85f), (1206, 1330, 9.5f, 16, 7.5f, .5f), (1330, 1436, 3.6f, 6, 10, .55f), (1336, 1404, 10, 18, 9, .4f) })
                    for (float x = x0; x < x1; x += gap * r.Range(.6f, 1.35f)) { float k = r.Next(), o = r.Range(o0, o1), s = r.Range(.95f, 1.45f), yaw = r.Range(0, 360); Prop v = k < euca ? Prop.Euca : k < euca + (1 - euca) * .4f ? Prop.Open : k < euca + (1 - euca) * .75f ? Prop.Thorn : Prop.Rain; if (o < 4 && x < 906) continue; Grow(v, North(x, o), v == Prop.Euca ? s * .95f : s, yaw); }
                foreach (var (o0, o1, gap) in new (float, float, float)[] { (13f, 19f, 7f), (22, 31, 8), (35, 50, 11), (55, 75, 14) }) for (float x = 498; x < 1470; x += gap * r.Range(.6f, 1.35f)) { float k = r.Next(), o = r.Range(o0, o1), z = r.Range(1.1f, 1.8f), y = r.Range(0, 360); if (o < 20 && x > 1162 && x < 1202 || x > 1174 && x < 1188 || x > 815 && x < 836 && o < 24) continue; Grow(k < .1f ? Prop.Euca : k < .38f ? Prop.Open : k < .62f ? Prop.Thorn : k < .85f ? Prop.Rain : Prop.Neem, North(x, o), z, y); }
                for (float x = 500; x < 1470; x += r.Range(1.6f, 3.2f)) { float o = r.Range(11.5f, 20), y = r.Range(0, 360), z = r.Range(1.6f, 3); var p = North(x, o); if (x > 1160 && x < 1204 || x > 800 && x < 852 || !In(p) || Built(p, .5f) || ix.RoadGap(p) < 1.5f) continue; if (z < 2.1f) d.Put(Prop.Thorn, Geo.V3(p), y, z * .27f); else d.Put(Prop.Shrub, Geo.V3(p), y, z); }
                for (float x = 500; x < 1440; x += r.Range(1.6f, 3.6f)) { float o = r.Range(2.2f, 9), k = r.Next(), y = r.Range(0, 360), s = r.Range(.5f, 1.4f); if (x < 870 || x > 1160 && x < 1204) continue; var p = North(x, o); if (In(p)) d.Put(k < .7f ? Prop.Weed : Prop.Shrub, Geo.V3(p), y, s); }
            }
            Put(Prop.HatchB, 1034, 3, along + 5); Put(Prop.Hatch, 1052, 2.8f, along - 3); Put(Prop.HatchC, 1112, 2.6f, along); if (In(North(955, 4))) { var f = Nf(950, 960, 0); Parked(f, 4, 6, -2.6f, 3, 0); d.Put(Prop.Chair, W3(f.P(2.4f, 0, -2.4f)), 40); }
            if (In(North(1084, 4))) { var f = Nf(1070, 1096, 0); Shed(f, 0, 9, -3, -7, 2.8f, C(70, 64, 58), C(80, 74, 66), 0, 51); var c = C(204, 40, 44); Vector3 top = f.P(13, 3.6f, -4); var m = d.Far(Mat.Paint); Vector3[] q = { f.P(10.4f, 2.4f, -1.6f), f.P(15.6f, 2.4f, -1.6f), f.P(15.6f, 2.4f, -6.4f), f.P(10.4f, 2.4f, -6.4f) }; for (int i = 0; i < 4; i++) { Vector3 a = q[i], b = q[(i + 1) % 4]; m.Panel(a, top, top, b, Shade(c, .9f + i * .05f)); m.Panel(b, top, top, a, Shade(c, .7f)); m.Panel(a - Vector3.up * .3f, a, b, b - Vector3.up * .3f, c); m.Panel(b - Vector3.up * .3f, b, a, a - Vector3.up * .3f, c); Strut(d.Far(Mat.Metal), new Vector3(a.x, 0, a.z), a, .05f, C(190, 190, 192)); } Bar(m, f, 10.8f, 14.6f, .8f, .86f, -2.6f, -1.9f, C(170, 172, 176)); foreach (float s in new[] { 11.4f, 12.6f, 14f }) d.Put(Prop.Chair, W3(f.P(s, 0, -3.6f)), s * 60); Fin(f, 9.4f, 1.3f, -3.2f, 1.6f, 341, .75f); }

            MainGate(In, Grow);
            // bikes of the students, huts under black sheets, a tyre man and tin shops before the turn
            if (In(North(1236, 3))) Parked(Nf(1212, 1262, 0), 0, 52, -2.8f, 91, .22f); if (In(North(1284, 3))) Parked(Nf(1264, 1306, 0), 0, 44, -2.8f, 92, .35f);
            if (In(North(1338, 4))) { var f = Nf(1324, 1354, 0); Shed(f, 0, 11, -3.2f, -7, 2.5f, C(44, 42, 42), C(40, 38, 40), 2, 61); Shed(f, 12, 16, -3, -6.6f, 2.4f, C(40, 90, 170), C(120, 90, 60), 1, 62); Shed(f, 17, 23, -3.4f, -7, 2.6f, C(46, 100, 176), C(50, 96, 160), 2, 63); d.Put(Prop.Crate, W3(f.P(14, 0, -2)), 10); }
            if (In(North(1382, 4))) { var f = Nf(1366, 1396, 0); Shed(f, 2, 14, -4.4f, -7, 1.9f, C(56, 54, 52), C(52, 50, 50), 2, 64); Shed(f, 14.4f, 20, -4.4f, -7, 2.3f, C(34, 104, 78), C(30, 96, 74), 2, 65); Shed(f, 21, 27, -4, -7.4f, 2.6f, C(96, 60, 50), C(134, 50, 44), 3, 66); }
            if (In(North(1440, 4))) { var f = Nf(1420, 1462, 0); Shed(f, 2, 10, -4, -8, 2.5f, C(90, 78, 64), C(84, 74, 64), 1, 67); foreach (float s in new[] { 3f, 3.8f, 5 }) { d.Put(Prop.Tyre, W3(f.P(s, 0, -2.8f)), s * 40); d.Put(Prop.Tyre, W3(f.P(s, .2f, -2.8f)), s * 70); } Parked(f, 11, 17, -3.4f, 68, .2f); Shed(f, 18, 25, -3.6f, -7.6f, 2.7f, C(150, 148, 142), C(48, 110, 176), 1, 69); Shed(f, 26, 33, -3.8f, -7.6f, 2.7f, C(120, 116, 110), C(52, 116, 180), 3, 70); Shed(f, 34, 44, -4, -8, 2.8f, C(140, 136, 128), C(70, 120, 90), 1, 71); }
            foreach (float x in new[] { 1412f, 1420, 1429, 1436, 1446, 1455 }) Grow(x % 2 < 1 ? Prop.Neem : Prop.Rain, North(x, 2.8f), .95f, x * 13);

            // wires on their poles all the way along
            { Vector3? was = null; for (float x = 122; x < 1476; x += 27) { var p = North(x, x > 285 && x < 335 ? 1.9f : 1.6f); var a = North(x + 1, 1.6f) - North(x - 1, 1.6f); var dir = new Vector3(a.x, 0, a.y).normalized; if (x > 1172 && x < 1196 || x > 815 && x < 838) p = North(x, 9); if (Mouth(Geo.V3(p))) p = North(x + 7, 1.6f); var tip = Geo.V3(p) + Vector3.up * 7.6f; if (In(p)) { d.Put(Prop.Pole, Geo.V3(p), Yaw(dir), 1); d.posts.Add((Geo.V3(p), .16f, 6)); var q = L(p); d.Near(Mat.Paint).Drum(q + Vector3.up * .1f, .172f, .7f, 10, Ochre); d.Near(Mat.Paint).Drum(q + Vector3.up * .8f, .168f, .6f, 10, C(30, 30, 32)); if (was is Vector3 w) Wires(w, tip, dir); } was = tip; } }
        }
        void Umbrella(Vector3 p, Color32 c) { Strut(d.Far(Mat.Metal), p, p + Vector3.up * 2.5f, .05f, C(120, 120, 124)); var m = d.Far(Mat.Paint); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = (i + 1) * Mathf.PI / 4; Vector3 t = p + Vector3.up * 2.6f, u = p + new Vector3(Mathf.Cos(a) * 1.5f, 2, Mathf.Sin(a) * 1.5f), v = p + new Vector3(Mathf.Cos(b) * 1.5f, 2, Mathf.Sin(b) * 1.5f); m.Panel(v, t, t, u, Shade(c, i % 2 == 0 ? 1 : .85f)); m.Panel(u, t, t, v, Shade(c, .6f)); } }

        /// Portal, guard's cabin, compound wall, hedge and royal palms of Futnani Towers.
        void FutnaniGate(Func<Vector2, bool> In, Action<Prop, Vector2, float, float> Grow)
        {
            var white = C(226, 222, 212); var brown = C(156, 82, 44); var stone = C(172, 162, 146); for (float x = 382; x < 482; x += 4) { if (x > 401 && x < 419) continue; var f = Nf(x, x + 4, 7.6f); if (!In((f.a + f.c) * .5f)) continue; bool b = (int)(x / 4) % 4 is 0 or 3; Bound(f, b ? 2.7f : 2.3f, 3, b ? brown : C(208, 198, 178)); var r = new Rng((uint)x); for (float s = 0; s < f.W; s += .8f) { d.Put(Prop.Hedge, W3(f.P(s, 0, 2.6f)), Yaw(f.dir) + 90, 1.05f); d.Put(Prop.Shrub, W3(f.P(s, 0, r.Range(.7f, 1.7f))), r.Range(0, 360), r.Range(.7f, 1.2f)); } }
            foreach (float x in new[] { 385f, 390, 394.5f, 399, 421.5f, 426, 430, 436, 442, 448, 454.5f, 461, 468, 475 }) Grow(Prop.Palm, North(x, 6), x < 410 ? 1.05f : 1.15f, x * 40);
            if (!In(North(410, 7))) return; var g = Nf(402, 418.5f, 7); float W = g.W; var pt = d.Far(Mat.Paint); Apron(g, 6.9f); Bar(pt, g, 0, 1.9f, 0, 5.4f, -1.6f, 0, stone); Bar(pt, g, .6f, 1.4f, 3, 4.5f, .0f, .02f, C(60, 56, 52)); pt.Panel(g.P(-.8f, 0, .3f), g.P(-.8f, 1.7f, .3f), g.P(2.3f, 2.8f, .3f), g.P(2.3f, 0, .3f), brown); Bar(pt, g, -.8f, 2.3f, 0, 1.7f, .1f, .29f, brown);
            Bar(pt, g, -.3f, W - 1.6f, 5.4f, 6.5f, -1.7f, .15f, white); Bar(pt, g, 1.9f, W - 2, 4.7f, 5.4f, -1.5f, .08f, brown); void Bend(float R, float w, Color32 c, float o) { Vector2 m = new(W - 1.7f, 6.5f - 1.9f); for (int i = 0; i < 6; i++) { float a = Mathf.PI * .5f * (1 - i / 6f), b = Mathf.PI * .5f * (1 - (i + 1) / 6f); Vector3 P(float r, float t) => g.P(m.x + Mathf.Cos(t) * r, m.y + Mathf.Sin(t) * r, o); pt.Panel(P(R - w, a), P(R, a), P(R, b), P(R - w, b), c); } } Bend(1.9f, 1.1f, white, .15f); Bend(.85f, .7f, brown, .08f); Bar(pt, g, W - .9f, W + .2f, 0, 4.65f, -1.7f, .15f, white); Bar(pt, g, W - 1.6f, W - .9f, 0, 4.65f, -1.5f, .08f, brown);
            Mark(g, W * .5f, 5.45f, .17f, 5, 335, 5); Mark(g, W * .5f, 4.83f, .1f, 3.6f, 336, 8); float c0 = W * .47f; Bar(pt, g, c0, c0 + 2.6f, 0, 3, -2.6f, -.4f, C(208, 200, 184)); Bar(pt, g, c0 - .4f, c0 + 3, 3, 3.3f, -3, 0, white); Bar(pt, g, c0 + 1, c0 + 2.4f, 1.1f, 2.5f, -.39f, -.36f, C(44, 52, 58)); Bar(pt, g, c0 + .3f, c0 + .8f, 1.2f, 2.4f, -.39f, -.36f, C(44, 52, 58)); foreach (float s in new[] { c0 + .4f, c0 + 2.1f }) Bar(pt, g, s, s + .4f, 3.3f, 4.8f, -1.4f, -1, stone); Bar(pt, g, c0 + .1f, c0 + 2.5f, 0, .7f, -.2f, .7f, C(196, 170, 140)); for (float s = c0 + .3f; s < c0 + 2.4f; s += .35f) d.Put(Prop.Shrub, W3(g.P(s, .6f, .25f)), s * 90, .6f);
            foreach (var (a, b) in new[] { (2.6f, c0 - .4f), (c0 + 3, W - 1.8f) }) { for (float s = a; s < b; s += .5f) Bar(d.Far(Mat.Paint), g, s, Mathf.Min(b, s + .5f), 1, 1.12f, -1.2f, -1.1f, (int)((s - a) * 2) % 2 == 0 ? C(204, 44, 44) : White); Bar(pt, g, a - .2f, a + .2f, 0, 1.2f, -1.4f, -1, Ochre); } var iron = d.Near(Mat.Metal); foreach (float s0 in new[] { c0 - 1.6f, W - 4.4f }) for (float s = s0; s < s0 + 1.5f; s += .16f) Bar(iron, g, s, s + .05f, .1f, 2, .3f, .35f, C(22, 22, 24));
            d.solid.Panel(g.P(0, 0, 0), g.P(0, 3, 0), g.P(1.9f, 3, 0), g.P(1.9f, 0, 0), White); d.posts.Add((W3(g.P(W - .5f, 0, -.8f)), .8f, 4)); d.posts.Add((W3(g.P(c0 + 1.3f, 0, -1.4f)), 1.4f, 3)); d.Put(Prop.Bike, W3(g.P(-1.8f, .02f, 1.6f)), Yaw(g.dir)); d.Put(Prop.Suv, W3(g.P(W - 4, .02f, -7)), Yaw(g.nrm));
        }

        /// Light blue walls of the junior college with their beds of plants, set back in a wide forecourt.
        void JuniorGate(Func<Vector2, bool> In)
        {
            if (!In(North(826, 10))) return; var pt = d.Far(Mat.Paint); var blue = C(84, 170, 242); var deep = C(62, 142, 220); Vector2 a0 = North(803, 6.6f), a1 = North(818.6f, 12), b0 = North(832.4f, 12), b1 = North(850, 6.6f); var yard = Nf(803, 850, .1f); d.Far(Mat.Yard).Panel(L(North(803, .1f), .05f), L(a0, .05f), L(b1, .05f), L(North(850, .1f), .05f), White); d.Far(Mat.Yard).Panel(L(a0, .05f), L(a1, .05f), L(b0, .05f), L(b1, .05f), White);
            void Post4(Front f, float s, float w, float h) { Bar(pt, f, s, s + w, 0, h, -.5f, .3f, blue); Bar(pt, f, s - .1f, s + w + .1f, h, h + .15f, -.6f, .4f, deep); pt.Panel(f.P(s + w * .5f - .35f, h + .15f, 0), f.P(s + w * .5f, h + .9f, 0), f.P(s + w * .5f, h + .9f, 0), f.P(s + w * .5f + .35f, h + .15f, 0), deep); }
            foreach (var (f, left) in new[] { (new Front(a0, a1, O), true), (new Front(b0, b1, O), false) })
            {
                float W = f.W; Bound(f, 2.3f, 3, blue); Bar(pt, f, 0, W, 2.2f, 2.4f, -.4f, .12f, deep); for (float s = .4f; s < W; s += W / 5) Post4(f, s, .5f, 2.5f); Bar(pt, f, .9f, W - 1.4f, 1.15f, 2.15f, .02f, .07f, C(236, 236, 238)); Mark(f, W * .5f - .2f, 1.18f, .08f, Mathf.Min(W - 2.6f, 7.6f), 339, 8); Bar(pt, f, 0, W, 0, .55f, .1f, 1.4f, blue); d.Far(Mat.Ground).Panel(f.P(0, .56f, 1.3f), f.P(0, .56f, .1f), f.P(W, .56f, .1f), f.P(W, .56f, 1.3f), White); for (float s = .3f; s < W; s += .55f) d.Put(Prop.Shrub, W3(f.P(s, .45f, .6f)), s * 77, .75f); for (float s = 0; s < W - .3f; s += .6f) { Vector3 u = f.P(s, .56f, 1.36f), v = f.P(s + .3f, .86f, 1.36f), w = f.P(s + .6f, .56f, 1.36f); Strut(d.Near(Mat.Metal), u, v, .05f, C(206, 186, 70)); Strut(d.Near(Mat.Metal), v, w, .05f, C(206, 186, 70)); }
                float t = left ? W - 1.6f : 0; Bar(pt, f, t, t + 1.6f, 0, 3.2f, -.6f, .3f, blue); Bar(pt, f, t + .2f, t + 1.4f, 3.2f, 4.3f, -.45f, .15f, blue); Bar(pt, f, t + .45f, t + 1.15f, 4.3f, 4.75f, -.35f, .05f, blue); Ring(f, t + .8f, 3.8f, .17f, .42f, C(196, 184, 150)); Ring(f, t + .8f, 3.8f, .18f, .26f, C(110, 130, 150)); Bar(pt, f, t - .05f, t + 1.65f, 3.1f, 3.25f, -.65f, .36f, deep); if (left) { Bar(pt, f, t - 3.1f, t, 0, 3, -.4f, .16f, blue); for (int i = 0; i < 4; i++) Bar(pt, f, t - 3.1f + i * .75f, t, 3 + i * .28f, 3.28f + i * .28f, -.4f, .1f, blue); }
            }
            var g = new Front(a1, b0, O); var iron = C(24, 24, 26); float w1 = g.W, m = w1 * .74f; Post4(g, m, .7f, 2.9f); Post4(g, 0, .5f, 2.6f); for (float s = .7f; s < w1 - .3f; s += .17f) { if (s > m - .1f && s < m + .8f) continue; float u = Mathf.Repeat(s, m) / m, h = s < m ? 2 + .55f * Mathf.Sin(u * Mathf.PI) : 2; Bar(d.Near(Mat.Metal), g, s, s + .035f, .1f, h, -.03f, .01f, iron); } foreach (float y in new[] { .2f, 1, 1.8f }) Bar(d.Far(Mat.Metal), g, .6f, w1, y, y + .07f, -.04f, .02f, iron); d.solid.Panel(g.P(0, 0, 0), g.P(0, 2.4f, 0), g.P(w1, 2.4f, 0), g.P(w1, 0, 0), White);
            for (int i = 0; i < 14; i++) { float s = i * 1.3f; foreach (float x in new[] { .8f, m - .4f }) Bar(d.Near(Mat.Paint), g, x - .2f, x + .2f, 0, .3f, -3 - s - .6f, -3 - s, i % 2 == 0 ? White : C(60, 120, 180)); }
        }

        /// Main gate of Loyola Academy: two stone pylons leaning inwards under a dark blue beam, brick-coloured walls, the oval hoarding, the signal masts and the water tower behind.
        void MainGate(Func<Vector2, bool> In, Action<Prop, Vector2, float, float> Grow)
        {
            Water(In); foreach (var (x, o, s) in new[] { (1168f, 18f, 1.3f), (1196, 17, 1.4f), (1204, 12, 1.3f), (1210, 20, 1.5f), (1190, 30, 1.4f), (1172, 30, 1.4f), (1150, 14, 1.3f) }) Grow(x % 3 < 1 ? Prop.Rain : Prop.Open, North(x, o), s, x * 3); if (!In(North(1180, 10))) return;
            var pt = d.Far(Mat.Paint); var st = d.Far(Mat.Stone); var stone = C(244, 206, 190); var g = Nf(1174, 1188, 12.5f); float W = g.W, w = 2.6f; d.Far(Mat.Yard).Panel(L(North(1162, .1f), .05f), L(North(1166, 12.5f), .05f), L(North(1196, 12.5f), .05f), L(North(1200, .1f), .05f), White);
            foreach (int k in new[] { 0, 1 })
            {   // broad at the foot, the inner edge slanting out over the drive
                float sg = k == 0 ? 1 : -1, x0 = k == 0 ? 0 : W; Vector3 P(float s, float y, float o) => g.P(x0 + sg * s, y, o); void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 e) { if (k == 0) st.Panel(a, b, c, e, stone); else st.Panel(e, c, b, a, stone); } const float H = 7.8f;
                Side(P(0, 0, 0), P(-.4f, H, 0), P(w - .9f, H, 0), P(w, 0, 0)); Side(P(w, 0, -1.3f), P(w - .9f, H, -1.3f), P(-.4f, H, -1.3f), P(0, 0, -1.3f)); Side(P(w, 0, 0), P(w - .9f, H, 0), P(w - .9f, H, -1.3f), P(w, 0, -1.3f)); Side(P(0, 0, -1.3f), P(-.4f, H, -1.3f), P(-.4f, H, 0), P(0, 0, 0)); Side(P(-.4f, H, 0), P(-.4f, H, -1.3f), P(w - .9f, H, -1.3f), P(w - .9f, H, 0)); d.posts.Add((W3(g.P(x0 + sg * 1.2f, 0, -.6f)), 1.1f, 6)); foreach (float y in new[] { 2.2f, 4.2f, 6 }) Bar(d.Far(Mat.Concrete), g, x0 + (k == 0 ? -.1f : -w + .3f), x0 + (k == 0 ? w - .3f : .1f), y, y + .08f, 0, .04f, C(150, 128, 118));
            }
            Bar(pt, g, .4f, W - .4f, 7, 8.1f, -1, .25f, C(31, 49, 102)); Mark(g, W * .5f, 7.03f, .27f, 9.1f, 343, 9); foreach (float s in new[] { 1.2f, W - 1.2f }) { Ring(g, s, 7.55f, .27f, .36f, C(226, 222, 206)); Ring(g, s, 7.55f, .28f, .2f, C(150, 60, 56)); } for (float s = w + .1f; s < W - w; s += .2f) if (s < W * .32f || s > W * .68f) Bar(d.Near(Mat.Metal), g, s, s + .04f, .1f, 2.2f, -.6f, -.56f, C(28, 28, 32)); Bar(d.Far(Mat.Paint), g, w + .1f, W * .32f, 1.7f, 1.9f, -.5f, -.45f, C(60, 90, 150));
            foreach (var (a, b) in new[] { (1160f, 1174f), (1188f, 1203) }) { var f = new Front(North(a, a < 1170 ? 10.5f : 12.4f), North(b, a < 1170 ? 12.4f : 9), O); Bound(f, 2.5f, 3, C(178, 142, 126)); Bar(pt, f, 0, f.W, 2.1f, 2.65f, -.35f, .08f, C(216, 206, 188)); for (float y = .3f; y < 2; y += .3f) Bar(d.Near(Mat.Paint), f, 0, f.W, y, y + .03f, .0f, .012f, C(146, 112, 100)); for (float s = 1.5f; s < f.W; s += 4) Bar(pt, f, s, s + .3f, 0, 2.65f, 0, .1f, C(216, 206, 188)); }
            { var f = Nf(1162.5f, 1170, 8.6f); foreach (float s in new[] { 1.8f, 4.4f }) Post(f, s, 2, -.1f); Mark(f, 3.1f, 1.3f, .03f, 5.4f, 344, 1.45f); var q = new Front(f.c, f.a, O); Mark(q, q.W - 3.1f, 1.3f, .05f, 5.4f, 344, 1.45f); d.posts.Add((W3(f.P(3.1f, 0, 0)), 1.6f, 3)); }
            // masts of the signal; the lamps are not lit because the lights here do not work in the game
            foreach (var (at, dir) in new[] { (North(1191, 1), -1f), (SouthOf(1176, 1), 1f) }) { var p = L(at); var a = North(1186, 1) - North(1182, 1); var along = new Vector3(a.x, 0, a.y).normalized; var over = new Vector3(along.z, 0, -along.x) * -dir; var m = d.Far(Mat.Metal); var k = C(70, 90, 86); Strut(m, p, p + Vector3.up * 6.2f, .16f, k); Strut(m, p + Vector3.up * 5.9f, p + Vector3.up * 6.3f - over * 5, .1f, k); void Head(Vector3 o) { m.Box(o, over, along, .34f, 1, .3f, C(22, 24, 26), true); foreach (int i in new[] { 0, 1, 2 }) foreach (int s in new[] { -1, 1 }) m.Box(o + Vector3.up * (.1f + i * .3f) + along * s * .16f, over, along, .2f, .2f, .03f, new[] { C(20, 66, 44), C(110, 78, 20), C(100, 24, 22) }[i], true); } Head(p + Vector3.up * 2.9f + along * -dir * .25f); Head(p + Vector3.up * 5.3f - over * 4.7f); d.posts.Add((Geo.V3(at), .16f, 5)); }
            foreach (var (x, o, v, y) in new[] { (1156f, 3f, Prop.Auto, 62f), (1160, 3.4f, Prop.Auto, 58), (1165.5f, 3.6f, Prop.Suv, 50), (1197, 3, Prop.Snacks, 240), (1201, 3.2f, Prop.Fruit, 240) }) { var p = North(x, o); Park(v, Geo.V3(p, .02f), y, 1.4f, 2.8f, true); }
        }
        void Water(Func<Vector2, bool> In)
        {
            var at = new Vector2(1160.8f, 607.8f); if (!In(at)) return; var c = C(176, 168, 154); Turn(d.Far(Mat.Concrete), L(at), Vector3.up, Vector3.right, new[] { (1.9f, 0f), (1.6f, .6f), (1.5f, 10.4f), (1.9f, 11.6f), (5.2f, 15), (5.6f, 15.5f), (5.6f, 16.3f), (5.2f, 16.4f), (0f, 17.4f) }, 26, c); for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13; Strut(d.Near(Mat.Metal), L(at) + new Vector3(Mathf.Cos(a) * 5.4f, 16.3f, Mathf.Sin(a) * 5.4f), L(at) + new Vector3(Mathf.Cos(a) * 5.4f, 17.1f, Mathf.Sin(a) * 5.4f), .04f, Dark); } d.posts.Add((Geo.V3(at), 2, 10));
        }
    }
}
