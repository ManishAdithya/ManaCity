using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Suchitra Junction and the highway row north of it, modelled by hand from street photographs (KartaView contributors, CC BY-SA 4.0, reference only) on footprints
    /// from OpenStreetMap and Microsoft and heights from Google Open Buildings 2.5D. Sizes of windows, boards and bays are judged by eye.
    sealed partial class TileBuilder
    {
        // ---------------------------------------------------------------- the twin towers and the glass block in front of them

        /// Fourteen storeys of flats: beige walls, stacks of white balconies, brown strips between them.
        void FlatTower(Building b, int[] fronts, bool named)
        {
            const float H = 43.4f, S = 3.1f; var beige = C(204, 196, 180); var white = C(232, 230, 222); var brown = C(96, 66, 54); var p = Poly(b.pts); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint);
            Shell(b, H, 14, beige, fronts); foreach (int e in fronts)
            {
                var f = Edge(b, e); float W = f.W; int n = Mathf.Max(2, Mathf.RoundToInt(W / 11.5f)); float w = W / n; bool pale = W < 45; Face(f, 0, W, 0, H + .8f, 0, 1, Mathf.RoundToInt(W / 2.6f), 14, pale ? white : beige, .21f + e * .13f);
                for (int k = 0; k < n; k++)
                {
                    float s = k * w, a = s + w * .34f, c = s + w * .80f, deep = k % 2 == 0 ? 1.9f : 1.3f; Bar(pt, f, s, s + 1, 0, H + 2.4f, -.3f, .7f, brown); Bar(con, f, c + .1f, c + .45f, 0, H + 1.6f, -.2f, deep, k % 2 == 0 ? white : beige); Face(f, a, c, 3, H, .03f, 3, 2, 13, white, .4f + k * .11f);
                    for (int i = 4; i < 14; i++)
                    {
                        float y = i * S; Bar(con, f, a, c, y - .2f, y + .28f, 0, deep, white); Bar(con, f, a, c, y + .92f, y + 1.02f, deep - .1f, deep, white); Bar(con, f, a, c, y + .58f, y + .63f, deep - .07f, deep - .03f, white);
                        var rail = d.Near(Mat.Paint); for (float q = a; q < c; q += .24f) Bar(rail, f, q, q + .035f, y + .28f, y + .92f, deep - .07f, deep - .03f, white);
                    }
                    Bar(con, f, a - .1f, c + .4f, H - .3f, H, 0, deep, white); if (k % 2 == 0) Bar(con, f, s + w * .1f, s + w * .8f, H + .8f, H + 3.2f, -5, -.4f, beige);
                }
                if (!named || e != fronts[0]) continue;
                // name board and the two hoarding frames on the roof
                Board(f, W * .42f, H - 7.2f, 2.3f, 7.2f, 213, 1.7f); var met = d.Far(Mat.Metal); foreach (var (s0, s1) in new[] { (W * .52f, W * .80f), (W * .84f, W * .97f) }) { for (float s = s0; s <= s1 + .1f; s += (s1 - s0) / 5) Bar(met, f, s - .06f, s + .06f, H, H + 6, -.6f, -.48f, C(150, 128, 122)); for (int j = 0; j < 4; j++) Bar(met, f, s0, s1, H + 1.2f + j * 1.55f, H + 1.3f + j * 1.55f, -.6f, -.48f, C(150, 128, 122)); }
            }
        }

        /// The glass block along the highway at the foot of the towers: white louvres over teal glass, grey parapet full of boards.
        void AshokaBlock(Building b)
        {
            const float G = 7.4f, L = 16.6f, H = 19.8f; var glass = C(96, 138, 146); var louvre = C(226, 228, 228); var panel = C(176, 180, 182); var dark = C(62, 62, 66); Shell(b, H, 5, panel, 0, 5); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint);
            foreach (int e in new[] { 0, 5 })
            {
                var f = Edge(b, e); float W = f.W; Face(f, 0, W, 0, G, -.6f, 4, Mathf.RoundToInt(W / 3), 2, C(84, 92, 98), .3f); Bar(pt, f, 0, W, G - 1, G, -.7f, .35f, dark); for (float s = 0; s < W; s += W / Mathf.Round(W / 7.1f)) Bar(pt, f, s, s + .9f, 0, G - 1, -.7f, .15f, dark); Bar(pt, f, W - .9f, W, 0, G - 1, -.7f, .15f, dark);
                Face(f, 0, W, G, L, 0, 4, Mathf.RoundToInt(W / 1.5f), 6, glass, .5f); foreach (float y in new[] { G + 3.05f, G + 6.1f }) Bar(con, f, 0, W, y, y + .5f, 0, .1f, C(120, 126, 130));
                for (float y = G + .2f; y < L; y += .46f) Bar(con, f, -.8f, W + .8f, y, y + .11f, .72f, .86f, louvre); for (float s = 0; s <= W + .1f; s += W / Mathf.Round(W / 4.4f)) Bar(con, f, s - .05f, s + .05f, G, L, 0, .74f, C(196, 200, 202));
                Bar(con, f, -.8f, W + .8f, L, H, -.4f, .9f, panel); for (float s = 2.4f; s < W; s += 2.4f) Bar(d.Near(Mat.Paint), f, s, s + .03f, L, H, .9f, .906f, C(140, 144, 148)); Bar(con, f, -.8f, W + .8f, L + 1.55f, L + 1.59f, .9f, .906f, C(140, 144, 148));
            }
            var r = Edge(b, 0); float w = r.W; const float o = 1.02f; Board(r, 5, L - 3.3f, o, 6.8f, 202, 3); Board(r, 12.8f, L - 4.4f, o, 6.6f, 201, 2.9f); Board(r, 5.6f, L + .3f, o + .1f, 6.2f, 214, 2.4f); Mark(r, 19.6f, G + .7f, o, 7, 203); Board(r, 24, G + 2.6f, o, 3.6f, 207, 2); foreach (var (s, c) in new[] { (17.5f, 11), (27.5f, 4), (31.2f, 9), (37f, 13), (41f, 22) }) Ad(Mat.Ads, r.P(s, L + .5f, o + .1f), r.dir, 3.4f, c, false); foreach (var (s, y, c) in new[] { (30.4f, G + 4.8f, 20), (45f, G + 1.1f, 7), (51f, G + 4, 16) }) Ad(Mat.Ads, r.P(s, y, o), r.dir, 3.2f, c, false);
            var q = Edge(b, 5); float v = q.W; Board(q, v - 5.4f, L - 3.6f, o, 9.6f, 201, 2.9f); Board(q, v - 3.6f, L + .5f, o + .1f, 5.6f, 202, 3); Ad(Mat.Ads, q.P(v - 10, L + .4f, o + .1f), q.dir, 4.6f, 23, false); Ad(Mat.Ads, q.P(v * .4f, G + 2, o), q.dir, 5, 12, false);
            // entrance canopy, forecourt, planting and parked cars
            Bar(con, r, w * .52f, w * .64f, 4.4f, 4.8f, 0, 3.4f, C(206, 208, 208)); foreach (float s in new[] { w * .525f, w * .635f }) Bar(con, r, s - .12f, s + .12f, 0, 4.4f, 3, 3.24f, dark); float F = Court(r, 8, .9f); Apron(r, F); Apron(q, 5); var g = new Rng(31); for (float s = 2; s < w - 3; s += g.Range(3, 6.5f)) d.Put(g.Next() < .5f ? Prop.Hatch : g.Next() < .6f ? Prop.Suv : Prop.Sedan, W3(r.P(s, .02f, F - 2.8f)), Yaw(g.Next() < .5f ? r.nrm : -r.nrm) + g.Range(-6, 6)); foreach (float s in new[] { 3f, 15f, 47f, 60f }) d.Put(Prop.Young, W3(r.P(s, 0, F - .6f)), s * 31, .9f);
        }

        /// Gate of Suchitra Academy beside the glass block.
        void AcademyGate(Vector3 at, Vector3 dir)
        {
            var f = new Front(new Vector2(at.x, at.z), new Vector2(at.x, at.z) + new Vector2(dir.x, dir.z) * 13, O); var con = d.Far(Mat.Paint); var white = C(230, 230, 226); Bar(con, f, 0, 4.6f, 0, 4.7f, -.5f, 0, white); Mark(f, 2.3f, .9f, .02f, 4.3f, 204, 1.3f); foreach (float s in new[] { 7.2f, 12.4f }) Bar(con, f, s, s + .6f, 0, 4.4f, -.5f, 0, white); Bar(con, f, 7.2f, 13, 3.8f, 4.5f, -.5f, 0, white); Bar(con, f, 4.6f, 7.2f, 0, 1.6f, -.3f, 0, white);
            var met = d.Near(Mat.Metal); for (float s = 7.9f; s < 12.3f; s += .22f) Bar(met, f, s, s + .04f, .1f, 2.3f, -.26f, -.22f, C(40, 40, 44)); foreach (float y in new[] { .2f, 1.2f, 2.2f }) Bar(met, f, 7.8f, 12.4f, y, y + .05f, -.27f, -.21f, C(40, 40, 44)); d.solid.Panel(f.P(0, 0, 0), f.P(0, 3, 0), f.P(13, 3, 0), f.P(13, 0, 0), White); d.solid.Panel(f.P(13, 0, -.5f), f.P(13, 3, -.5f), f.P(0, 3, -.5f), f.P(0, 0, -.5f), White);
        }

        // ---------------------------------------------------------------- south-west corner

        /// Hotel Viva: slate front with a low gable, one tall blue window towards the highway, three towards Suchitra Road.
        void VivaHotel(Building b)
        {
            const float H = 14.6f; var slate = C(88, 91, 100); slate.a = 60; var dark = C(62, 65, 74); var pale = C(196, 194, 186); var frame = C(226, 228, 228); Shell(b, H, 4, pale, 3, 4); var pt = d.Far(Mat.Paint); var con = d.Far(Mat.Paint); var pane = C(96, 150, 186);
            var f = Edge(b, 3); float W = f.W, m = W * .46f; // ---- highway side: older shops on the left, the hotel on the right
            Face(f, 0, m, 0, H + .8f, 0, 3, Mathf.RoundToInt(m / 3), 5, C(208, 202, 190), .45f); Bar(con, f, 0, m, H - 2.6f, H - 2, -.2f, .3f, pale); Ad(Mat.Ads, f.P(m * .32f, 6.6f, .3f), f.dir, 5, 2, false); Ad(Mat.Ads, f.P(m * .78f, 4.4f, .32f), f.dir, 4.4f, 13, false); Bar(pt, f, 0, m, 3.1f, 4.2f, 0, .4f, C(196, 44, 50));
            Face(f, m, W, 3.1f, H + .8f, .03f, -1, 1, 4, slate, .3f); for (float y = 5.2f; y < H; y += 1.7f) Bar(con, f, m, W, y, y + .05f, 0, .05f, C(52, 54, 62)); float mid = (m + W) * .5f, h = (W - m) * .5f; Vector3 A = f.P(m - .3f, H + .7f, .5f), B2 = f.P(mid, H + 3.2f, .5f), D = f.P(W + .3f, H + .7f, .5f), bk = f.nrm * -7; pt.Panel(A, Vector3.Lerp(A, B2, .999f), B2, D, dark); pt.Panel(A + bk, B2 + bk, B2, A, dark); pt.Panel(D, B2, B2 + bk, D + bk, dark); Bar(pt, f, m - .3f, W + .3f, H - .1f, H + .72f, -.2f, .5f, dark);
            Mark(f, mid, H + .55f, .56f, 5.4f, 209); Bar(con, f, mid - 2.9f, mid + 2.9f, 5.6f, H - 1.2f, 0, .14f, frame); Face(f, mid - 2.6f, mid + 2.6f, 5.9f, H - 1.5f, .16f, 4, 4, 5, pane, .4f); Mark(f, mid, 3.9f, .3f, h * 1.5f, 19); Mark(f, mid + 1, 2.4f, .5f, h * 1.2f, 20); Bar(pt, f, m, W, 2.9f, 3.9f, 0, .28f, dark); Face(f, m, W, .2f, 2.9f, .04f, 4, 5, 1, C(74, 76, 84), .8f);
            var g = Edge(b, 4); float V = g.W; Face(g, 0, V, 3.1f, H + .8f, .03f, -1, 1, 4, slate, .5f); for (float y = 5.2f; y < H; y += 1.7f) Bar(con, g, 0, V, y, y + .05f, 0, .05f, C(52, 54, 62)); for (int k = 0; k < 3; k++) { float s = V * (k + .5f) / 3; Bar(con, g, s - 1.4f, s + 1.4f, 7.3f, 12.6f, 0, .12f, frame); Face(g, s - 1.2f, s + 1.2f, 7.5f, 12.4f, .14f, 4, 2, 3, pane, .2f + k * .2f); }
            Bar(pt, g, V * .1f, V * .97f, 4.0f, 5.5f, 0, .16f, C(176, 30, 40)); Face(g, V * .12f, V * .95f, 4.2f, 5.3f, .18f, 4, 9, 1, C(50, 52, 58), .4f); Bar(pt, g, 0, V, 2.9f, 3.8f, 0, .3f, dark); Mark(g, V * .3f, 2.65f, .36f, 5.6f, 20); Mark(g, V * .3f, 5.3f, .2f, 6.4f, 19); int c = Mathf.RoundToInt(V / 3.2f); for (int k = 0; k < c; k++) { float s0 = V * k / c + .16f, s1 = V * (k + 1) / c - .16f; d.Far(Mat.Shutter).Panel(g.P(s0, 0, .02f), g.P(s0, 2.9f, .02f), g.P(s1, 2.9f, .02f), g.P(s1, 0, .02f), C(150, 146, 138)); Bar(con, g, s1, s1 + .32f, 0, 2.9f, -.1f, .16f, C(196, 160, 60)); }
            Apron(f, 3.4f); var r = new Rng(8); for (float s = 1; s < W - 1; s += r.Range(.9f, 1.4f)) if (r.Next() < .8f) d.Put(r.Next() < .5f ? Prop.Bike : Prop.ScooterB, W3(f.P(s, .02f, 2.2f)), Yaw(-f.nrm) + r.Range(-12, 12)); d.Put(Prop.Tanks, W3(f.P(5, H, -6)), 40);
        }

        /// The block with 10 Downing Street, Gismat and Mystery Rooms: cream panels, a blue glass strip on the south, one long dark hoarding frame towards the highway.
        void DowningBlock(Building b)
        {
            const float H = 22.4f; var cream = C(212, 206, 184); var dark = C(48, 50, 56); Shell(b, H, 6, cream, 3, 2); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var f = Edge(b, 3); float W = f.W; const float o = .52f;
            Face(f, 0, W, 0, H + .8f, 0, -1, 1, 6, cream, .15f); for (float s = 2.4f; s < W; s += 2.4f) Bar(d.Near(Mat.Paint), f, s, s + .03f, 4, H + .8f, 0, .01f, C(166, 160, 140)); Bar(pt, f, 3.6f, W - .8f, H - 2, H - 1.2f, 0, .9f, dark); Bar(pt, f, 3.6f, W - .8f, 5, H - 2, 0, .3f, C(70, 74, 80)); Mark(f, 1.9f, H - 5.6f, .06f, 2.9f, 210, .6f);
            Board(f, 9, H - 6.1f, o, 10.4f, 205, 3); Board(f, 20, H - 6.1f, o, 10.4f, 205, 3); Mark(f, 31.5f, H - 6, o, 9.6f, 228, 2.4f); Board(f, 2, H - 10.6f, o, 3.6f, 230, .85f); Board(f, 7.2f, H - 10.2f, o, 6.6f, 206, 2.2f); Board(f, 15.4f, H - 11, o, 8.4f, 207, 2); Board(f, 3, H - 14.8f, o, 5.8f, 208, 2.4f); Board(f, 11, H - 14.8f, o, 9.2f, 208, 4 / 1.6667f); Face(f, 22, W - 1.4f, H - 14.4f, H - 6.8f, .34f, 4, 10, 4, C(110, 134, 146), .6f); Ad(Mat.Ads, f.P(26, H - 12.4f, o), f.dir, 5.6f, 5, false);
            Face(f, 0, W, 0, 4.4f, .03f, 4, Mathf.RoundToInt(W / 2.6f), 1, C(80, 84, 88), .8f); Bar(pt, f, 0, W, 4.4f, 5.4f, 0, .7f, dark); for (int k = 0; k < 4; k++) Ad(Mat.Ads, f.P(5.4f + k * 9.4f, 4.3f, .76f), f.dir, 3, 6 + k * 5, false);
            var g = Edge(b, 2); float V = g.W; Face(g, 0, V, 0, H + .8f, 0, -1, 1, 6, cream, .35f); for (float s = 2.4f; s < V; s += 2.4f) Bar(d.Near(Mat.Paint), g, s, s + .03f, 0, H + .8f, 0, .01f, C(166, 160, 140)); foreach (float s in new[] { V - 10, V * .3f }) { Bar(con, g, s - .3f, s + 5.1f, 3, H - 3, 0, .16f, C(228, 226, 214)); Face(g, s, s + 4.8f, 3.4f, H - 3.4f, .18f, 4, 3, 8, C(92, 156, 206), .3f); } Bar(d.Far(Mat.Metal), g, V - 3, V - 2, 7, H + 1.2f, .1f, .9f, C(176, 180, 182)); Bar(d.Far(Mat.Metal), g, V - 5, V - 2, H + 1.2f, H + 2.1f, .1f, .9f, C(176, 180, 182)); Bar(d.Far(Mat.Metal), g, V - 2.9f, V - 2.1f, H + 2, H + 5, -1.6f, -.8f, C(196, 200, 202)); Bar(pt, g, V - 12, V - 6, H + .8f, H + 3.4f, -7, -2, C(38, 84, 160));
            Apron(f, 3.4f); d.Put(Prop.Tanks, W3(f.P(30, H, -9)), 10);
        }

        /// Railed corner garden with a painted kerb, a site cabin with its blue tank and a mast, in front of Hotel Viva.
        static readonly Vector2[] VivaPlot = { new Vector2(-11.5f, -42), new Vector2(-15.8f, -40.5f), new Vector2(-36.5f, -86), new Vector2(-31, -88.5f) };
        void VivaGarden(bool own)
        {
            var g = VivaPlot; Vector2 lo = g[0], hi = g[0]; foreach (var v in g) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } Solid(g, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2)); if (!own) return; Railing(g, .32f, true); var soil = new List<Vector2>(); foreach (var q in g) soil.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Ground).Poly(soil, .3f, C(214, 200, 176)); var u = new Vector3(-.414f, 0, -.910f); var e = new Vector3(.910f, 0, -.414f); var con = d.Far(Mat.Paint);
            var at = L(new Vector3(-30.3f, .3f, -79.5f)); con.Box(at, u, e, 7.4f, 2.7f, 2.6f, C(190, 172, 188)); for (float s = -3.5f; s < 3.6f; s += .3f) con.Box(at + u * s + e * 1.31f, u, e, .12f, 2.6f, .04f, C(168, 150, 168)); foreach (var (s, k) in new[] { (-2f, C(48, 92, 44)), (.6f, C(48, 92, 44)), (2.6f, C(38, 88, 150)) }) con.Box(at + u * s + e * 1.33f, u, e, 1.1f, 2, .05f, k); d.Far(Mat.Tank).Drum(at + Vector3.up * 2.7f + u * 1.4f, .95f, 1.7f, 18, C(30, 82, 190));
            var r = new Rng(19); foreach (float t in new[] { .1f, .24f, .4f, .56f, .97f }) { var q = Vector2.Lerp((g[0] + g[1]) * .5f, (g[2] + g[3]) * .5f, t); d.Put(t > .9f ? Prop.Neem : Prop.Rain, new Vector3(q.x, .3f, q.y), r.Range(0, 360), t > .9f ? .8f : r.Range(.46f, .6f)); } for (int i = 0; i < 24; i++) { var q = Vector2.Lerp((g[0] + g[1]) * .5f, (g[2] + g[3]) * .5f, r.Range(.03f, .7f)); d.Put(r.Next() < .55f ? Prop.Shrub : Prop.Weed, new Vector3(q.x + r.Range(-1.2f, 1.2f), .3f, q.y), r.Range(0, 360), r.Range(.6f, 1.2f)); }
        }
        /// Black iron railing with crossed bars on a low wall; the kerb below it is painted in blue and white blocks or left as stone.
        void Railing(Vector2[] g, float wall, bool painted)
        {
            var con = d.Far(Mat.Paint); var met = d.Near(Mat.Metal); var iron = C(30, 28, 30); for (int i = 0; i < g.Length; i++)
            {
                var f = new Front(g[i], g[(i + 1) % g.Length], O); float W = f.W; if (painted) { int n = Mathf.Max(1, Mathf.RoundToInt(W / 1.2f)); for (int k = 0; k < n; k++) Bar(con, f, W * k / n, W * (k + 1) / n, 0, wall, -.3f, 0, k % 2 == 0 ? C(176, 182, 184) : C(98, 130, 152)); } else Bar(con, f, 0, W, 0, wall, -.3f, 0, C(150, 142, 130));
                d.solid.Panel(f.P(0, 0, 0), f.P(0, 1.9f, 0), f.P(W, 1.9f, 0), f.P(W, 0, 0), White); foreach (float y in new[] { .12f, .5f, 1.1f }) Bar(met, f, 0, W, wall + y, wall + y + .05f, -.18f, -.13f, iron); int m = Mathf.Max(1, Mathf.RoundToInt(W / 1.6f));
                for (int k = 0; k <= m; k++) { float s = W * k / m; Bar(met, f, s - .04f, s + .04f, wall, wall + 1.25f, -.2f, -.11f, iron); if (k == m) break; float e = W * (k + 1) / m; for (float q = s + .16f; q < e - .05f; q += .16f) Bar(met, f, q, q + .02f, wall + .5f, wall + 1.1f, -.165f, -.145f, iron); foreach (var (y0, y1) in new[] { (.14f, .5f), (.5f, .14f) }) { Vector3 a = f.P(s, wall + y0, -.14f), c = f.P(e, wall + y1, -.14f), t = Vector3.up * .035f, z = f.nrm * -.02f; met.Panel(a, a + t, c + t, c, iron); met.Panel(c + z, c + t + z, a + t + z, a + z, iron); } }
            }
        }

        // ---------------------------------------------------------------- the old highway arm

        /// R.S. Brothers: cream block with dark glass and the red roof hoarding that faces everyone coming from the city.
        void BrothersBlock(Building b)
        {
            const float H = 16.4f; var cream = C(222, 212, 182); Shell(b, H, 5, cream, 0, 3); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var f = Edge(b, 0); float W = f.W; Face(f, 0, W, 0, H + .8f, 0, -1, 1, 5, cream, .3f); Face(f, 1.2f, W - 1.2f, 5.2f, H - 1.2f, .05f, 4, 8, 6, C(104, 124, 136), .6f); foreach (float y in new[] { 8.2f, 11.6f }) Bar(con, f, 0, W, y, y + .6f, 0, .5f, cream); Bar(con, f, -.2f, W + .2f, H - 1.2f, H - .6f, 0, .8f, cream); Bar(pt, f, 0, W, 3.6f, 5.2f, 0, .8f, C(170, 26, 36)); Mark(f, W * .5f, 3.55f, .84f, 6.4f, 229); Face(f, .6f, W - .6f, .3f, 3.6f, .03f, 4, 7, 1, C(80, 84, 90), .2f); foreach (float s in new[] { 0f, W * .5f - .4f, W - .8f }) Bar(con, f, s, s + .8f, 0, 3.6f, 0, .5f, C(196, 184, 156));
            Face(Edge(b, 3), 0, Edge(b, 3).W, 0, H, .01f, 1, 5, 5, cream, .7f);
            // hoarding on a steel frame over the southern corner
            var s0 = new Vector2(f.a.x - 5.2f, f.a.y + 2.6f); var h = new Front(s0, s0 + new Vector2(.93f, .37f) * 11, O); var met = d.Far(Mat.Metal); Bar(met, h, -.1f, 11.1f, H + 1.9f, H + 6.3f, -.4f, -.05f, C(60, 58, 58)); Mark(h, 5.5f, H + 2, 0, 11, 200, 2.6f); for (int i = 0; i < 6; i++) { Bar(met, h, .4f + i * 2, .5f + i * 2, H, H + 6, -.8f, -.7f, C(96, 84, 80)); Bar(met, h, .4f + i * 2, .5f + i * 2, H, H + 3, -2.4f, -2.3f, C(96, 84, 80)); } Bar(met, h, 0, 11, H + 3, H + 3.1f, -2.4f, -.7f, C(96, 84, 80)); Bar(pt, h, -1.3f, -.1f, H + 1.9f, H + 6.3f, -.4f, 0, C(30, 96, 190));
            Apron(f, Court(f, 9, .9f)); var r = new Rng(12); for (float s = .8f; s < W; s += r.Range(.85f, 1.2f)) d.Put(r.Next() < .5f ? Prop.BikeB : Prop.Scooter, W3(f.P(s, .02f, 3)), Yaw(-f.nrm) + r.Range(-10, 10));
        }

        /// Satellite dishes and the dark shed on the roof of the corner shops.
        void Dishes(Vector3 at)
        {
            var r = new Rng(44); foreach (var (x, z, s) in new[] { (0f, 0f, 1.9f), (-4.6f, 2.2f, 1.7f), (-8.4f, 3.6f, 1.9f), (3.6f, -2f, 2.3f) })
            {
                var c = L(at + new Vector3(x, s * .85f, z)); var up = (Quaternion.Euler(r.Range(34, 46), 200 + r.Range(-14, 14), 0) * Vector3.up).normalized; var side = Vector3.Cross(up, Vector3.up).normalized; var white = C(226, 222, 208); Turn(d.Far(Mat.Paint), c, up, side, new[] { (0f, 0f), (s * .5f, s * .07f), (s * .8f, s * .19f), (s, s * .31f) }, 20, white); Turn(d.Far(Mat.Paint), c, up, side, new[] { (s, s * .29f), (s * .8f, s * .17f), (s * .5f, s * .05f), (0f, -.02f) }, 20, C(176, 172, 160));
                d.Far(Mat.Metal).Box(c - Vector3.up * s * .85f, Vector3.right, Vector3.forward, .14f, s * .85f, .14f, C(110, 108, 106)); d.Near(Mat.Metal).Box(c + up * s * .62f, side, Vector3.Cross(up, side), .16f, .16f, .16f, Dark, true); foreach (float a in new[] { 0f, 2.1f, 4.2f }) { var q = side * Mathf.Cos(a) + Vector3.Cross(up, side) * Mathf.Sin(a); Strut(d.Near(Mat.Metal), c + q * s * .9f + up * s * .27f, c + up * s * .64f, .03f, C(150, 150, 150)); }
            }
        }

        /// A tall figure still wrapped in brown sheets on its stone plinth, scaffolding poles beside it. The photographs do not show who it will be.
        void Wrapped(Vector3 at)
        {
            var c = L(at); var con = d.Far(Mat.Paint); var up = Vector3.up; var x = new Vector3(.909f, 0, -.417f); var z = new Vector3(.417f, 0, .909f); var stone = d.Far(Mat.Block); stone.Box(c, x, z, 4.4f, 1.1f, 4.4f, C(196, 170, 150)); con.Box(c + up * 1.1f, x, z, 4.7f, .16f, 4.7f, C(176, 164, 150)); con.Box(c + up * 1.26f, x, z, 2.9f, 1.5f, 2.7f, C(128, 84, 58)); d.posts.Add((at, 3, 3));
            (float w, float dp, float y)[] q = { (1.32f, .95f, 2.7f), (1.24f, .9f, 4.2f), (1.3f, .92f, 5.6f), (1.36f, .94f, 7f), (1.42f, .9f, 8.1f), (1.3f, .8f, 8.7f), (.62f, .5f, 9.15f), (.40f, .4f, 9.35f), (.46f, .46f, 9.75f), (.42f, .44f, 10.2f), (.18f, .2f, 10.42f) }; const int N = 14; var tints = new[] { C(142, 92, 58), C(126, 78, 52), C(156, 104, 64), C(118, 72, 50) };
            Vector3 P(int i, int k) { float a = k * Mathf.PI * 2 / N, ca = Mathf.Cos(a), sa = Mathf.Sin(a); float m = Mathf.Pow(Mathf.Pow(Mathf.Abs(ca), 3) + Mathf.Pow(Mathf.Abs(sa), 3), -1 / 3f), j = 1 + ((Geo.Hash("w" + i + "." + k % N) & 255) / 255f - .5f) * .07f; return c + (x * ca * q[i].w + z * sa * q[i].dp) * m * j + up * q[i].y; }
            for (int i = 0; i + 1 < q.Length; i++) for (int k = 0; k < N; k++) con.Panel(P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), P(i, k), tints[(i / 2 * 3 + k / 4) & 3]);
            var met = d.Far(Mat.Metal); foreach (var (sx, sz) in new[] { (-1.75f, -1.2f), (1.75f, -1.2f), (1.75f, 1.2f), (-1.75f, 1.2f) }) met.Box(c + x * sx + z * sz + up * 1.2f, x, z, .07f, 9.4f + sx * .4f, .07f, C(150, 118, 84)); foreach (float y in new[] { 4.4f, 7f, 9.6f }) foreach (int s in new[] { -1, 1 }) { met.Box(c + z * 1.2f * s + up * y, x, z, 4.4f, .06f, .06f, C(150, 118, 84), true); met.Box(c + x * 1.75f * s + up * (y + .1f), x, z, .06f, .06f, 3.2f, C(150, 118, 84), true); }
        }

        /// Teal public toilet with two water tanks on steel cabins, on the open ground beside the highway.
        void PublicToilet(Vector3 at, Vector3 dir)
        {
            var f = new Front(new Vector2(at.x, at.z), new Vector2(at.x, at.z) + new Vector2(dir.x, dir.z) * 8.4f, O); var teal = C(52, 156, 158); var roof = C(40, 128, 140); var con = d.Far(Mat.Paint); Bar(con, f, 0, 8.4f, 0, 2.7f, -4, 0, teal); Vector3 a = f.P(-.3f, 2.6f, .4f), c = f.P(8.7f, 2.6f, .4f), e = f.P(8.7f, 3.7f, -2), g = f.P(-.3f, 3.7f, -2), h = f.P(8.7f, 2.6f, -4.4f), k = f.P(-.3f, 2.6f, -4.4f); con.Panel(a, g, e, c, roof); con.Panel(h, e, g, k, roof); con.Panel(f.P(0, 2.7f, -4), f.P(0, 3.6f, -2), f.P(0, 3.6f, -2), f.P(0, 2.7f, 0), teal); con.Panel(f.P(8.4f, 2.7f, 0), f.P(8.4f, 3.6f, -2), f.P(8.4f, 3.6f, -2), f.P(8.4f, 2.7f, -4), teal);
            Mark(f, 4.2f, .7f, .02f, 6.2f, 211, 3.2f); Vector2[] ring = { new Vector2(f.P(0, 0, 0).x, f.P(0, 0, 0).z), default, default, default }; foreach (var (s0, o0, s1, o1) in new[] { (0f, 0f, 8.4f, 0f), (8.4f, 0f, 8.4f, -4f), (8.4f, -4f, 0f, -4f), (0f, -4f, 0f, 0f) }) d.solid.Panel(f.P(s0, 0, o0), f.P(s0, 3, o0), f.P(s1, 3, o1), f.P(s1, 0, o1), White);
            foreach (float s in new[] { -4.4f, -2.2f }) { Bar(con, f, s, s + 1.5f, 0, 2.2f, -1.8f, -.3f, C(178, 184, 186)); Bar(con, f, s + .1f, s + 1.4f, 2.2f, 2.9f, -1.7f, -.4f, C(150, 156, 160)); d.Far(Mat.Tank).Drum(f.P(s + .75f, 2.9f, -1.05f), .55f, .8f, 14, C(26, 26, 28)); d.posts.Add((W3(f.P(s + .75f, 0, -1)), .9f, 3)); }
        }

        // ---------------------------------------------------------------- south-east corner

        /// RUSSH hospital: dark glass between beige bands, the name in pale letters over the shops, a long hoarding above the pavement.
        void Russh(Building b)
        {
            const float H = 20.4f; var beige = C(196, 182, 158); var grey = C(108, 110, 116); Shell(b, H, 6, C(150, 150, 150), 0, 1); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); foreach (int e in new[] { 0, 1 })
            {
                var f = Edge(b, e); float W = f.W; Face(f, 0, W, 5.2f, H + .4f, .04f, 4, Mathf.RoundToInt(W / 1.6f), 9, C(66, 72, 82), .4f); for (int i = 1; i <= 4; i++) { float y = 5.2f + i * 3.4f; Bar(con, f, 0, W, y, y + .9f, 0, .5f, i % 2 == 0 ? beige : grey); } Bar(con, f, -.2f, W + .2f, H - .1f, H + 1.2f, -.3f, .7f, beige); if (e == 0) { Bar(con, f, W * .72f, W * .80f, 5.2f, H + 2.2f, 0, .8f, beige); Bar(pt, f, W * .8f, W, 5.2f, H + 1.2f, 0, .45f, C(126, 128, 134)); }
                Bar(pt, f, 0, W, 5.1f, 6.9f, 0, .72f, C(38, 74, 78)); Mark(f, W * .5f, 5.15f, .76f, Mathf.Min(W * .94f, 24), 212, 14); Face(f, 0, W, .2f, 3.1f, .02f, 4, Mathf.RoundToInt(W / 2.4f), 1, C(84, 82, 80), .7f); int n = Mathf.RoundToInt(W / 6.4f); for (int k = 0; k < n; k++) { float s = W * (k + .5f) / n; Bar(con, f, W * k / n, W * k / n + .5f, 0, 3.1f, 0, .5f, beige); if (k == 1 || k == 2 && e == 0) Board(f, s, 3.05f, .9f, 5.8f, 233, 3); else Ad(Mat.Ads, f.P(s, 3.0f, .86f), f.dir, 3.8f, 3 + k * 7 % 20, false); }
            }
            var g = Edge(b, 0); float F = Court(g, 12, .9f); Apron(g, F); var r = new Rng(3); for (float s = .8f; s < g.W - 1; s += r.Range(.85f, 1.2f)) if (r.Next() < .85f) d.Put(r.Next() < .5f ? Prop.BikeC : Prop.Scooter, W3(g.P(s, .02f, 3.2f)), Yaw(-g.nrm) + r.Range(-12, 12)); d.Put(Prop.Van, W3(g.P(8, .02f, F - 2)), Yaw(g.dir)); d.Put(Prop.Suv, W3(g.P(19, .02f, F - 2)), Yaw(g.dir) + 3); d.Put(Prop.Tanks, W3(g.P(9, H, -8)), 40);
        }

        /// The narrow dark block next to My Friends: arched entrance, blank grey wall towards the hospital.
        void ArchBlock(Building b)
        {
            const float H = 15.2f; var dark = C(54, 52, 58); Shell(b, H, 5, C(150, 152, 154), 3, 2); var f = Edge(b, 3); float W = f.W; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); Face(f, 0, W, 5, H + .8f, .02f, 4, 5, 6, C(70, 68, 78), .5f); foreach (float y in new[] { 8.4f, 11.8f }) Bar(pt, f, 0, W, y, y + .7f, 0, .4f, dark); Ad(Mat.Ads, f.P(W * .5f, 12.6f, .5f), f.dir, 5, 5, false); Ad(Mat.Ads, f.P(W * .5f, 9.2f, .5f), f.dir, 4.6f, 16, false);
            Bar(con, f, 0, W, 0, 5.4f, -.2f, .02f, C(206, 178, 124)); const int N = 12; float r = 2.1f, m = W * .5f; pt.Panel(f.P(m - r, 0, .04f), f.P(m - r, 2.6f, .04f), f.P(m + r, 2.6f, .04f), f.P(m + r, 0, .04f), C(48, 40, 36)); for (int i = 0; i < N; i++) { float a = i * Mathf.PI / N, c = (i + 1) * Mathf.PI / N; pt.Panel(f.P(m, 2.6f, .04f), f.P(m - Mathf.Cos(a) * r, 2.6f + Mathf.Sin(a) * r, .04f), f.P(m - Mathf.Cos(c) * r, 2.6f + Mathf.Sin(c) * r, .04f), f.P(m, 2.6f, .04f), C(48, 40, 36)); con.Panel(f.P(m - Mathf.Cos(a) * r, 2.6f + Mathf.Sin(a) * r, .3f), f.P(m - Mathf.Cos(a) * (r + .45f), 2.6f + Mathf.Sin(a) * (r + .45f), .3f), f.P(m - Mathf.Cos(c) * (r + .45f), 2.6f + Mathf.Sin(c) * (r + .45f), .3f), f.P(m - Mathf.Cos(c) * r, 2.6f + Mathf.Sin(c) * r, .3f), C(226, 206, 160)); }
            Face(Edge(b, 2), 0, Edge(b, 2).W, 0, H + .8f, .01f, -1, 1, 5, C(172, 172, 172), .3f); Apron(f, 3);
        }

        // ---------------------------------------------------------------- the row north of TNR Northcity

        /// Kisan Fashion Mall and Malabar: a box of grey patterned screens with tall pictures over cream and maroon shops; blank cream side with air conditioners on a rack.
        void KisanBlock(Building b)
        {
            const float H = 20.6f, Y = 9.4f; var cream = C(212, 204, 188); var mesh = C(98, 102, 108); Shell(b, H, 5, cream, 0, 3); var f = Edge(b, 0); float W = f.W, m = W * .5f; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var line = d.Near(Mat.Paint); const float o = 1.5f;
            void Screen(in Front g, float s0, float s1, float out0) { Bar(pt, g, s0, s1, Y, H + 1.4f, 0, out0, mesh); int nx = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 2.4f)); float w = (s1 - s0) / nx; for (int i = 0; i <= nx; i++) Bar(con, g, s0 + i * w - .05f, s0 + i * w + .05f, Y, H + 1.4f, out0, out0 + .05f, C(140, 144, 150)); for (int j = 0; j <= 5; j++) Bar(con, g, s0, s1, Y + j * 2.5f, Y + j * 2.5f + .1f, out0, out0 + .05f, C(140, 144, 150)); for (float s = s0 + .3f; s < s1 - .2f; s += .6f) for (float y = Y + .35f; y < H + 1.1f; y += .6f) { var c = g.P(s, y, out0 + .012f); var u = g.dir * .21f; var v = Vector3.up * .21f; line.Panel(c - u, c + v, c + u, c - v, C(62, 65, 71)); } }
            Screen(f, 0, W, o); foreach (var (s, w, c, a) in new[] { (7f, 5.2f, 231, .75f), (19.4f, 5.2f, 234, .8f), (31.6f, 5.2f, 232, .75f) }) Board(f, s, Y + 1.8f, o + .28f, w, c, a); var side = Edge(b, 3); float V = side.W; Screen(side, V - 6.4f, V + o, .6f);
            Face(side, 0, V - 6.4f, 0, H + .8f, .01f, -1, 1, 5, cream, .3f); for (int i = 0; i < 4; i++) { Bar(con, side, V - 11, V - 10, 3.4f + i * 4, 5 + i * 4, 0, .06f, White); Bar(pt, side, V - 10.8f, V - 10.2f, 3.6f + i * 4, 4.8f + i * 4, .05f, .08f, C(28, 30, 34)); } Bar(d.Far(Mat.Metal), side, 6, V - 8, H - 2.2f, H - 2.1f, 0, 1.1f, C(110, 70, 54)); for (float s = 6.6f; s < V - 8.4f; s += 1.5f) d.Put(Prop.Aircon, W3(side.P(s, H - 2.05f, .5f)), Yaw(side.nrm)); Bar(con, side, 5, V - 8, H + .8f, H + 7, -16, -2, cream);
            // shops
            Bar(con, f, m, W, 4.6f, Y, 0, .9f, C(230, 224, 210)); Mark(f, (m + W) * .5f, 5.3f, .94f, 15, 216); Face(f, m + .8f, W - .8f, .3f, 4.6f, .05f, 4, 7, 2, C(120, 104, 82), .3f); Bar(con, f, m, m + .8f, 0, Y, 0, .8f, C(230, 224, 210)); Bar(con, f, W - .8f, W, 0, Y, 0, .8f, C(230, 224, 210));
            Bar(pt, f, 0, m - .3f, 0, 5.6f, 0, .5f, C(112, 26, 58)); for (float s = .3f; s < m - .5f; s += .5f) Bar(line, f, s, s + .06f, .2f, 5.4f, .5f, .54f, C(142, 44, 80)); Mark(f, m * .5f, 1.6f, .56f, 9.6f, 217); Bar(pt, f, 0, m - .3f, 5.6f, 7, 0, .7f, C(86, 48, 138)); Mark(f, m * .5f, 5.65f, .74f, 8, 218, 6.4f); Face(f, 0, m - .3f, 7, Y, .1f, 4, 8, 1, C(64, 140, 108), .4f);
            float F = Court(f, 9, .9f); Apron(f, F); ParkedRow(f, F, 77);
        }
        /// A loose row of parked two-wheelers and cars before a front.
        void ParkedRow(in Front f, float F, uint seed) { var r = new Rng(seed); for (float s = 1; s < f.W - 1; s += r.Range(.85f, 1.5f)) if (r.Next() < .72f) d.Put(r.Int(3) switch { 0 => Prop.Bike, 1 => Prop.ScooterB, _ => Prop.BikeC }, W3(f.P(s, .02f, 2.4f)), Yaw(-f.nrm) + r.Range(-12, 12)); if (F > 6.4f) for (float s = 3; s < f.W - 3; s += r.Range(5.4f, 9)) d.Put(r.Int(4) switch { 0 => Prop.Hatch, 1 => Prop.Suv, 2 => Prop.HatchB, _ => Prop.Sedan }, W3(f.P(s, .02f, F - 2)), Yaw(f.dir) + r.Range(-7, 7)); }

        /// Low shop row beside the mall: paint shop, black balustrade on the roof.
        void PaintRow(Building b)
        {
            const float H = 4.6f; var cream = C(204, 196, 182); Shell(b, H, 1, cream, 1); var f = Edge(b, 1); float W = f.W; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); d.Far(Mat.Shutter).Panel(f.P(.4f, 0, .02f), f.P(.4f, 3, .02f), f.P(W * .5f, 3, .02f), f.P(W * .5f, 0, .02f), C(96, 90, 88)); Face(f, W * .5f, W, .2f, 3, .02f, 4, 3, 1, C(90, 74, 66), .4f); Board(f, W * .42f, 3.05f, .5f, W * .7f, 235, 4.5f); Bar(pt, f, W * .8f, W, 3, 4.6f, 0, .5f, C(46, 46, 52)); for (float s = .2f; s < W; s += .34f) Bar(pt, f, s, s + .14f, H + .8f, H + 1.7f, -.2f, -.08f, C(34, 34, 38)); Bar(pt, f, 0, W, H + 1.7f, H + 1.85f, -.24f, 0, C(34, 34, 38)); Apron(f, 4); ParkedRow(f, 4, 5);
        }

        /// White four-storey block with a teal glass front, the restaurant's red board at the top.
        void KfcBlock(Building b)
        {
            const float H = 18.8f; var white = C(222, 222, 218); Shell(b, H, 5, white, 1, 2); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var met = d.Far(Mat.Metal); var teal = C(92, 144, 150); var red = C(178, 24, 40); var f = Edge(b, 2); float W = f.W; Face(f, 0, W, 0, H + .8f, 0, 1, 10, 5, white, .5f); Face(f, 1, W * .62f, 5.6f, H - 3, .06f, 4, 12, 6, teal, .4f); foreach (float y in new[] { 9.2f, 12.6f }) Bar(con, f, .6f, W * .64f, y, y + .5f, 0, .6f, white); Bar(con, f, 0, W, H - 3, H - 2.6f, 0, 1.2f, white); Bar(con, f, 0, W, H + .6f, H + 1, -.2f, 1.2f, white); for (float y = H - 2.4f; y < H + .4f; y += .3f) Bar(pt, f, .6f, W - .6f, y, y + .1f, 0, .5f, C(140, 144, 146)); Board(f, W * .24f, H - 2.6f, .9f, 7.4f, 219, 2.6f); Board(f, W * .6f, 4.2f, .9f, 8.6f, 220, 3.6f); Bar(con, f, 0, W, 3.9f, 4.3f, 0, 1.4f, white); Face(f, .4f, W - .4f, .2f, 3.8f, .05f, 4, 12, 1, C(88, 84, 82), .6f); Ad(Mat.Ads, f.P(W * .84f, 5, .6f), f.dir, 5.4f, 5, false);
            var g = Edge(b, 1); float V = g.W; Face(g, 0, V, 0, H + .8f, 0, 1, 10, 5, white, .7f); Face(g, V - 6.4f, V - .6f, 5.6f, H - 3, .06f, 4, 4, 6, teal, .5f); Board(g, V - 3.6f, H - 2.6f, .3f, 6, 219, 2.6f); for (int i = 0; i < 7; i++) Bar(met, g, V - 1 - i * 3.6f, V - .9f - i * 3.6f, H, H + 4.4f, -.5f, -.4f, C(92, 84, 80)); Bar(pt, g, 4, V - 6, H + .8f, H + 2.8f, -12, -1, C(70, 72, 76)); float F = Court(f, 9, .9f); Apron(f, F); ParkedRow(f, F, 9);
        }

        /// Silver shop: two low storeys under one long board.
        void SilverShop(Building b) { const float H = 7.2f; Shell(b, H, 2, C(206, 204, 196), 1, 0); foreach (int e in new[] { 0, 1 }) { var f = Edge(b, e); float W = f.W; Face(f, 0, W, 0, H, .01f, 3, Mathf.RoundToInt(W / 3), 2, C(206, 204, 196), .4f); Board(f, W * .5f, 3.5f, .5f, Mathf.Min(W - .4f, 13), 221, 4.5f); } Apron(Edge(b, 1), 4); ParkedRow(Edge(b, 1), 4, 14); }

        /// Chennai Shopping Mall: cream front with mouldings, framed pictures, a fringe of beads and wide shop windows.
        void ChennaiMall(Building b)
        {
            const float H = 16.8f; var cream = C(226, 214, 178); var white = C(236, 232, 220); var gold = C(210, 190, 140); Shell(b, H, 4, cream, 0, 1); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var near = d.Near(Mat.Paint); foreach (int e in new[] { 1, 0 })
            {
                var f = Edge(b, e); float W = f.W; Face(f, 0, W, 0, H, .01f, -1, 1, 4, cream, .3f); Bar(con, f, 0, W, 7.6f, 13, 0, .25f, white); for (float s = .3f; s < W; s += .55f) Bar(near, f, s, s + .3f, 7.7f, 12.9f, .25f, .29f, white); foreach (var (y, q, o) in new[] { (7.1f, .5f, .7f), (13f, .35f, .9f), (13.4f, .3f, .6f), (H + .3f, .6f, 1.1f), (H + .9f, .25f, .8f) }) Bar(con, f, -.4f, W + .4f, y, y + q, -.2f, o, white); Bar(con, f, 0, W, 13.7f, H + .3f, 0, .4f, gold); for (float s = .6f; s < W; s += .8f) for (int j = 0; j < 4; j++) Bar(near, f, s + j % 2 * .4f, s + j % 2 * .4f + .14f, 14 + j * .75f, 14.14f + j * .75f, .4f, .42f, white);
                for (float s = .3f; s < W; s += .62f) { int k = Mathf.RoundToInt(s / .62f); Bar(near, f, s, s + .1f, 7.1f - (k % 3 == 0 ? 1.4f : .9f), 7.1f, .6f, .7f, k % 3 == 0 ? C(176, 40, 44) : C(232, 224, 190)); }
                Face(f, 1, W - 1, .4f, 5.2f, .05f, 4, Mathf.RoundToInt(W / 2.6f), 1, C(116, 100, 80), .5f); int n = Mathf.Max(2, Mathf.RoundToInt(W / 9)); for (int k = 0; k <= n; k++) Bar(con, f, W * k / n - .6f, W * k / n + .6f, 0, 7.1f, 0, .4f, cream); if (e == 0) continue; foreach (var (s, w, c, a) in new[] { (4.6f, 3.6f, 231, .75f), (11.6f, 7.4f, 236, 1.9f), (18.4f, 3.6f, 232, .75f), (28f, 7.4f, 236, 1.9f) }) Board(f, s, 8, .6f, w, c, a); Mark(f, 14, 13.9f, 1.15f, 6.4f, 222, 2.2f); Mark(f, W - 7, 5.3f, .9f, 4.6f, 222, 2.2f);
                Bar(d.Far(Mat.Metal), f, 1.2f, 9.6f, H + 1.6f, H + 5.6f, -1.4f, -1.1f, C(72, 60, 56)); Mark(f, 5.4f, H + 1.7f, -1.05f, 8.2f, 222, 2.2f); float F = Court(f, 10, .9f); Apron(f, F); ParkedRow(f, F, 21);
            }
        }

        /// White block with a temple-like pediment over the hall's name.
        void GreenPark(Building b)
        {
            const float H = 16; var white = C(224, 224, 222); Shell(b, H, 5, white, 2); var f = Edge(b, 2); float W = f.W, m = W * .5f; var con = d.Far(Mat.Paint); Face(f, 0, W, 5, H + .8f, .01f, 3, 6, 4, white, .3f); for (int i = 0; i < 4; i++) Bar(con, f, 0, W, 7.8f + i * 2.7f, 8.5f + i * 2.7f, 0, .7f, C(196, 198, 200)); Face(f, 0, W, 0, 5, .02f, 4, 7, 1, C(92, 92, 92), .5f); for (int i = 0; i < 6; i++) Bar(con, f, .5f + i * (W - 1.4f) / 5, .9f + i * (W - 1.4f) / 5, 0, 4.4f, 2.6f, 3, white); Bar(con, f, 0, W, 4.4f, 5.2f, 0, 3.2f, white); Vector3 A = f.P(0, 5.2f, 3.2f), B2 = f.P(m, 7.6f, 3.2f), D = f.P(W, 5.2f, 3.2f), k = f.nrm * -3.1f; con.Panel(A, B2, B2, D, white); con.Panel(A + k, B2 + k, B2, A, C(170, 180, 190)); con.Panel(D, B2, B2 + k, D + k, C(170, 180, 190)); Mark(f, m, 4.2f, 3.24f, 6.2f, 223); float F = Court(f, 9, .9f); Apron(f, F); ParkedRow(f, F, 25);
        }

        /// South India Shopping Mall: plain red box with a star.
        void SouthIndia(Building b)
        {
            const float H = 15.6f; var red = C(176, 40, 32); Shell(b, H, 4, C(196, 78, 60), 1, 2); foreach (int e in new[] { 2, 1 }) { var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Bar(pt, f, 0, W, 4.4f, H + 1.4f, -.2f, .5f, red); Bar(pt, f, 0, W, H + .8f, H + 1.4f, -.2f, .7f, C(206, 150, 96)); for (float y = 6; y < H; y += 1.6f) Bar(d.Near(Mat.Paint), f, 0, W, y, y + .04f, .5f, .51f, C(130, 26, 22)); Mark(f, W * .5f, 8.2f, .54f, Mathf.Min(W - .8f, 11), 224); var c = f.P(W * .26f, 13, .53f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var u = f.dir * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); var v = f.dir * -Mathf.Sin(a) + Vector3.up * Mathf.Cos(a); pt.Panel(c - v * .1f, c + u * 1.3f, c + v * .1f, c, C(222, 160, 60)); pt.Panel(c + u * 1.3f, c - v * .1f, c, c + v * .1f, C(222, 160, 60)); } Face(f, 0, W, .2f, 4.4f, .02f, 4, 5, 1, C(120, 96, 80), .5f); } Apron(Edge(b, 2), 5); ParkedRow(Edge(b, 2), 5, 31);
        }

        /// She Needs: black front with silver lattice, an arched picture and rounded corners.
        void SheNeeds(Building b)
        {
            const float H = 15; var black = C(34, 35, 40); var silver = C(186, 188, 192); Shell(b, H, 4, C(120, 122, 126), 2, 1); foreach (int e in new[] { 2, 1 }) { var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Bar(pt, f, 0, W, 3.8f, H + 2.4f, -.2f, .5f, black); foreach (var (s0, s1, y0, y1) in new[] { (.2f, .5f, 4f, H + 2.2f), (W - .5f, W - .2f, 4f, H + 2.2f), (.2f, W - .2f, H + 1.9f, H + 2.2f), (.2f, W - .2f, H - .6f, H - .4f) }) Bar(pt, f, s0, s1, y0, y1, .5f, .62f, silver); Mark(f, W * .5f, H - .55f, .56f, Mathf.Min(W - 1.4f, 9.6f), 225); for (float s = 1; s < W - 1.6f; s += 1.15f) for (float y = 7.2f; y < H - 1.6f; y += 1.5f) { Vector3 c = f.P(s + .57f, y + .75f, .53f), u = f.dir * .57f, v = Vector3.up * .75f, t = Vector3.up * .07f; foreach (var (p, q) in new[] { (c - u, c + v), (c + v, c + u), (c + u, c - v), (c - v, c - u) }) if (Vector3.Dot(q - p, f.dir) > 0) pt.Panel(p - t, p + t, q + t, q - t, silver); else pt.Panel(q - t, q + t, p + t, p - t, silver); } Board(f, W * .5f, 4.6f, .74f, 3.6f, 231, .75f); Face(f, 0, W, .2f, 3.8f, .02f, 4, 5, 1, C(100, 92, 96), .5f); } Apron(Edge(b, 2), 5); ParkedRow(Edge(b, 2), 5, 33);
        }

        /// Dark jewellers' building with white window pillars and a banquet hall on top.
        void Manepally(Building b)
        {
            const float H = 16.4f; var dark = C(52, 55, 62); var white = C(222, 224, 226); Shell(b, H, 4, C(170, 172, 174), 1, 2); foreach (int e in new[] { 2, 1 }) { var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); var con = d.Far(Mat.Paint); Face(f, 0, W, 4.6f, H, .02f, 4, Mathf.RoundToInt(W / 1.6f), 7, C(78, 88, 100), .4f); Bar(pt, f, -.3f, W + .3f, H - .4f, H + 1.6f, -.3f, 1.1f, dark); for (float s = .8f; s < W * .62f; s += 1.5f) Bar(con, f, s, s + .3f, 9.4f, H - .4f, 0, .55f, white); Bar(pt, f, 0, W, 8.4f, 9.4f, 0, .8f, dark); Bar(pt, f, W * .62f, W * .98f, 5, H - 5.4f, 0, 1.3f, dark); Face(f, W * .66f, W * .94f, 5.6f, H - 6.2f, 1.32f, 4, 5, 2, C(90, 100, 112), .7f); Board(f, W * .82f, H - 4.8f, 1.35f, Mathf.Min(W * .3f, 8.4f), 227, 2.2f); Bar(pt, f, 0, W, 3.6f, 5, 0, 1.2f, dark); Mark(f, W * .5f, 3.2f, 1.24f, Mathf.Min(W * .5f, 9), 226); Face(f, 0, W, .2f, 3.6f, .03f, 4, Mathf.RoundToInt(W / 2.4f), 1, C(96, 92, 88), .5f); } var g = Edge(b, 2); float F = Court(g, 8, .9f); Apron(g, F); ParkedRow(g, F, 41);
        }
    }
}
