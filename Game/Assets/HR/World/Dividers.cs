using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// What stands between the two halves of a main road. Finished roads have a planted wall with arrows; the highway north of Suchitra,
    /// where a flyover is being built, has loose concrete barriers with bare earth and piers between them. Positions of single piers are estimates.
    sealed partial class TileBuilder
    {
        static readonly Color32 Ochre = C(196, 146, 44), Tar = C(40, 43, 45);

        /// Flyover works: from Suchitra Circle to the cinema junction before Kompally.
        static bool Works(RoadEdge e, Vector3 p) => e.cls == "trunk" && e.oneway && p.x < 1250 && p.z > 100 && p.z < 3330;
        static bool Raised(Vector3 p) => p.z > 150 && p.z < 1350 || p.z > 2250 && p.z < 3290;

        /// Width of the strip between this road's edge and the next road, 14 when there is none near.
        float Strip(Vector3 p, Vector3 r, float hw, int id)
        {
            for (float t = .5f; t <= 14; t += .5f) { var q = p + r * (hw + t); float g = ix.RoadGap(new Vector2(q.x, q.z), id, false); if (g < t - .6f) return Mathf.Max(0, t + g); } return 14;
        }
        static float Half(float strip) => Mathf.Clamp(strip * .5f, .45f, 2.6f);

        /// Lamps, plants, piers, rubble and notices in the middle of the road.
        void Middle(RoadEdge e, int i, int n, float s, Vector3 p, Vector3 r, Vector3 dir, float run, float half, float strip, bool works, bool on, ref float nextLamp, ref float nextPlant, ref float nextNotice)
        {
            float hw = e.width * .5f; bool north = dir.z > 0;
            if (works)
            {   // both halves of the road see the same piers, so only one of them builds
                if (north && Raised(p) && i > 0) { Frame(e, s - run / Mathf.Max(1, i), out var was, out _); int k = Mathf.FloorToInt(p.z / 27); if (k != Mathf.FloorToInt(was.z / 27) && strip > 2.4f && strip < 13) Pier(p + r * (hw + strip * .5f), dir, r, strip, k - 4); }
                if (!on || strip < 1.6f) return; if (run > nextNotice) { nextNotice = run + 210; if (strip > 2.2f && !(north && Raised(p) && Mathf.Abs(Mathf.Repeat(p.z, 27) - 13.5f) > 9)) Notice(p + r * (hw + strip * .5f) + dir * .2f, dir); }
                if (run > nextPlant) { nextPlant = run + rng.Range(3, 11); var q = p + r * (hw + Mathf.Clamp(strip * rng.Range(.28f, .5f), .8f, 4)); float k = rng.Next(); d.Put(k < .5f ? Prop.Weed : k < .62f ? Prop.Cement : k < .8f ? Prop.Trash : k < .9f ? Prop.CrateB : Prop.Tyre, q, rng.Range(0, 360), k < .5f ? rng.Range(.5f, 1) : 1); } return;
            }
            if (!on) return; if (run > nextLamp) { nextLamp += 28; d.Put(Prop.Lamp, p + r * (hw + .34f) + Vector3.up * .8f, Yaw(-r), 1); }
            for (; run > nextPlant; nextPlant += rng.Range(1.35f, 1.75f)) { float gap = rng.Next(); if (gap < .06f) continue; d.Put(Prop.Hedge, p - dir * (run - nextPlant) + r * (hw + Mathf.Clamp(half * .5f + .1f, .3f, .85f) + rng.Range(-.06f, .06f)) + Vector3.up * .74f, Yaw(dir) + 90 + (rng.Next() < .5f ? 180 : 0) + rng.Range(-5, 5), rng.Range(.85f, 1.2f)); }
        }

        /// One stretch of planted wall. a and b are the feet of the wall, ra and rb point across it, ha and hb are the widths up to the middle.
        void Planter(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float ha, float hb, bool first, bool last)
        {
            const float H = .86f, Tip = .26f; var k = d.Far(Mat.Kerb); var up = Vector3.up * H; var run = b - a; if (run.sqrMagnitude < .01f) return; var f = run.normalized;
            Vector3 Mid(float t) => a + run * t + f * Tip + up * .5f; Vector3 Low(float t) => a + run * t;
            for (int j = 0; j < 4; j++) { float t0 = j / 4f, t1 = (j + 1) / 4f; var c = (j & 1) == 0 ? Ochre : Tar; k.Panel(Low(t1), Mid(t1), Mid(t0), Low(t0), c); k.Panel(Mid(t1), Low(t1) + up, Low(t0) + up, Mid(t0), c); }
            if (first) { k.Panel(b + rb * .03f, b + rb * .03f + up, a + ra * .03f + up, a + ra * .03f, Tar); Cap(a, ra, ha, H); } if (last) Cap(b, rb, hb, H);
            float lip = .2f; var con = d.Far(Mat.Concrete); con.Panel(b + up, b + up + rb * lip, a + up + ra * lip, a + up, C(172, 168, 158)); var soil = up - Vector3.up * .07f; d.Far(Mat.Ground).Panel(b + soil + rb * lip, b + soil + rb * hb, a + soil + ra * ha, a + soil + ra * lip, White);
            con.Panel(b + rb * lip + soil, b + rb * lip + up, a + ra * lip + up, a + ra * lip + soil, Grey); con.Panel(a + ra * ha, a + ra * ha + soil, b + rb * hb + soil, b + rb * hb, Grey);
        }
        void Cap(Vector3 a, Vector3 r, float w, float h) { var k = d.Far(Mat.Kerb); var up = Vector3.up * h; var b = a + r * w; k.Panel(a, a + up, b + up, b, Ochre); k.Panel(b, b + up, a + up, a, Ochre); }

        /// A loose concrete barrier, half yellow and half black, never quite in line with the next one.
        void Barrier(Vector3 a, Vector3 b, Vector3 r, uint seed)
        {
            var q = new Rng(seed); if (q.Next() < .03f) return; var f = (b - a).normalized; float len = Vector3.Distance(a, b) - q.Range(.05f, .16f); var c = (a + b) * .5f + r * (.32f + q.Range(-.05f, .07f)); f = Quaternion.Euler(0, q.Range(-1.6f, 1.6f), 0) * f; var x = new Vector3(f.z, 0, -f.x); if (Vector3.Dot(x, r) < 0) x = -x;
            var k = d.Far(Mat.Kerb); float tilt = q.Range(-.02f, .02f), age = q.Range(.8f, 1.05f); Vector3 P(float along, float across, float y) => c + f * along + x * (across + tilt * y) + Vector3.up * y;
            for (int j = 0; j < 2; j++)
            {
                float t0 = (j - 1) * len * .5f, t1 = j * len * .5f; var col = Shade(j == 0 ? Ochre : Tar, age);
                k.Panel(P(t1, -.27f, 0), P(t1, -.12f, .36f), P(t0, -.12f, .36f), P(t0, -.27f, 0), col); k.Panel(P(t1, -.12f, .36f), P(t1, -.08f, .82f), P(t0, -.08f, .82f), P(t0, -.12f, .36f), col); k.Panel(P(t1, -.08f, .82f), P(t1, .08f, .82f), P(t0, .08f, .82f), P(t0, -.08f, .82f), col);
                k.Panel(P(t0, .27f, 0), P(t0, .12f, .36f), P(t1, .12f, .36f), P(t1, .27f, 0), col); k.Panel(P(t0, .12f, .36f), P(t0, .08f, .82f), P(t1, .08f, .82f), P(t1, .12f, .36f), col);
                float e = j == 0 ? t0 : t1; float g = j == 0 ? 1 : -1; k.Panel(P(e, -.27f * -g, 0), P(e, -.12f * -g, .36f), P(e, .12f * -g, .36f), P(e, .27f * -g, 0), col); k.Panel(P(e, -.12f * -g, .36f), P(e, -.08f * -g, .82f), P(e, .08f * -g, .82f), P(e, .12f * -g, .36f), col);
            }
        }

        /// A bridge pier with its cross-head. Some are still waiting for theirs, with the bars sticking out.
        void Pier(Vector3 at, Vector3 dir, Vector3 r, float room, int number)
        {
            var q = new Rng(Geo.Hash("pier" + number)); float W = Mathf.Min(2.3f, room - 1.3f), D = 1.9f, H = 6.3f; if (W < 1.1f) return; var x = L(at); var con = d.Far(Mat.Kerb); var grey = C(176, 175, 168); bool headless = number % 6 == 4;
            con.Box(x, r, dir, W + .3f, .35f, D + .3f, Grey); con.Box(x, r, dir, W - .4f, H, D, grey); con.Box(x, r, dir, W, H - .01f, D - .4f, grey);
            Vector3 A = at - r * W * .5f - dir * D * .5f, B = at + r * W * .5f - dir * D * .5f, E = at + r * W * .5f + dir * D * .5f, F = at - r * W * .5f + dir * D * .5f; void Wall2(Vector3 u, Vector3 v) { u = L(u); v = L(v); var up = Vector3.up * 4; d.solid.Panel(u, u + up, v + up, v, White); d.solid.Panel(v, v + up, u + up, u, White); } Wall2(A, B); Wall2(B, E); Wall2(E, F); Wall2(F, A);
            if (!headless)
            {
                float w1 = W * .5f + .1f, w2 = 4.7f, y0 = H - .02f, y1 = H + 1.15f, y2 = H + 1.75f, z = 1.15f; Vector3 P(float a, float y, float b) => x + r * a + Vector3.up * y + dir * b;
                void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Vector3 n) { if (Vector3.Dot(Vector3.Cross(b - a, e - a), n) < 0) con.Panel(e, c, b, a, grey); else con.Panel(a, b, c, e, grey); }
                foreach (int s in new[] { -1, 1 }) { Face(P(-w1, y0, z * s), P(-w2, y1, z * s), P(w2, y1, z * s), P(w1, y0, z * s), dir * s); Face(P(-w2, y1, z * s), P(-w2, y2, z * s), P(w2, y2, z * s), P(w2, y1, z * s), dir * s); Face(P(w1 * s, y0, -z), P(w2 * s, y1, -z), P(w2 * s, y1, z), P(w1 * s, y0, z), r * s + Vector3.down); Face(P(w2 * s, y1, -z), P(w2 * s, y2, -z), P(w2 * s, y2, z), P(w2 * s, y1, z), r * s); }
                Face(P(-w2, y2, -z), P(-w2, y2, z), P(w2, y2, z), P(w2, y2, -z), Vector3.up); Face(P(-w1, y0, -z), P(-w1, y0, z), P(w1, y0, z), P(w1, y0, -z), Vector3.down);
            }
            else for (float i = -W * .5f + .2f; i < W * .5f - .1f; i += .22f) foreach (float j in new[] { -D * .5f + .15f, D * .5f - .15f }) d.Near(Mat.Metal).Box(x + r * i + dir * j + Vector3.up * H, r, dir, .03f, q.Range(1.1f, 1.7f), .03f, C(122, 70, 44));
            foreach (int s in new[] { -1, 1 })
            {
                var n = dir * s; var side = new Vector3(-n.z, 0, n.x); float w = Mathf.Min(W - .5f, 1.7f); if (q.Next() < .75f) Ad(Mat.Ads, x + n * (D * .5f + .02f) + Vector3.up * q.Range(1.1f, 1.5f), side, w, q.Int(24), false);
                var o = x + n * (D * .5f + .015f) + Vector3.up * 4.6f; var pt = d.Near(Mat.Paint); float h = .46f, pw = 1.16f; pt.Panel(o - side * pw * .5f, o - side * pw * .5f + Vector3.up * h, o + side * pw * .5f + Vector3.up * h, o + side * pw * .5f, C(232, 178, 30));
                var text = "P-" + number.ToString("00"); for (int i = 0; i < 4; i++) Digit(pt, o + n * .01f + side * (-.42f + i * .28f) + Vector3.up * .08f, side, text[i]);
            }
        }
        /// Stencilled numbers from seven bars.
        static void Digit(MeshBuf m, Vector3 o, Vector3 side, char c)
        {
            int bars = c switch { '0' => 0b1110111, '1' => 0b0100100, '2' => 0b1011101, '3' => 0b1101101, '4' => 0b0101110, '5' => 0b1101011, '6' => 0b1111011, '7' => 0b0100101, '8' => 0b1111111, '9' => 0b1101111, 'P' => 0b0011111, _ => 0b0001000 }; const float w = .16f, h = .30f, t = .04f; var up = Vector3.up;
            void Bar(float x, float y, float sx, float sy) { var a = o + side * x + up * y; m.Panel(a, a + up * sy, a + side * sx + up * sy, a + side * sx, C(20, 20, 20)); }
            if ((bars & 1) != 0) Bar(0, h - t, w, t); if ((bars & 2) != 0) Bar(0, h * .5f, t, h * .5f); if ((bars & 4) != 0) Bar(w - t, h * .5f, t, h * .5f); if ((bars & 8) != 0) Bar(0, h * .5f - t * .5f, w, t); if ((bars & 16) != 0) Bar(0, 0, t, h * .5f); if ((bars & 32) != 0) Bar(w - t, 0, t, h * .5f); if ((bars & 64) != 0) Bar(0, 0, w, t);
        }
        /// Yellow notice on two posts, facing the traffic.
        void Notice(Vector3 at, Vector3 dir)
        {
            var n = -dir; var side = new Vector3(-n.z, 0, n.x); var x = L(at); var met = d.Near(Mat.Metal); foreach (int s in new[] { -1, 1 }) met.Box(x + side * s * .8f, side, n, .06f, 2.0f, .06f, C(210, 208, 200)); met.Box(x + Vector3.up * 1.46f, side, n, 2.1f, .56f, .05f, C(228, 172, 26), true); Letter(x + n * .035f + Vector3.up * 1.49f, side, 2.0f, .5f, 3); d.posts.Add((at, .5f, 2));
        }
    }
}
