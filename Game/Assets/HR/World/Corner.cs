using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// South-east corner of Suchitra Junction and the start of the road to Alwal, after the user's street photographs (reference only): traffic police stand with its lit board,
    /// police barricades with blue and white panels, low blocks pasted with bills, a stained compound wall and the thorn trees behind it.
    /// The wording on the lit board and the barricades is our own; the depth of the trees is guessed.
    sealed partial class TileBuilder
    {
        /// Kerb of the left turn towards the city, from the corner to the first shops on the Alwal road.
        static readonly Vector2[] Turning = { new(18, -79.4f), new(30, -73.4f), new(45, -68.4f), new(60, -63.8f), new(80, -57.7f), new(100, -48.4f), new(120, -37.4f), new(140, -26.2f), new(152, -19.5f) };
        const float ThornFrom = 14, ThornTo = 150;
        /// The generated boundary wall leaves this stretch to the hand-built one.
        static bool Thorns(Vector3 p, Vector3 r) => r.z < 0 && p.x > ThornFrom && p.x < ThornTo && p.z > -96 && p.z < -16;

        void Corner()
        {
            var r = new Rng(4411); int n = Turning.Length; Vector3 K(int i, float o) { var a = Turning[Mathf.Max(0, i - 1)]; var b = Turning[Mathf.Min(n - 1, i + 1)]; var t = (b - a).normalized; return new Vector3(Turning[i].x + t.y * o, 0, Turning[i].y - t.x * o); }
            for (int i = 0; i + 1 < n; i++) for (float t = 0; t < 1; t += .25f) { var q = Vector3.Lerp(K(i, 5.6f), K(i + 1, 5.6f), t); taken.Add(new Vector3(q.x, q.z, 2.9f)); q = Vector3.Lerp(K(i, 10), K(i + 1, 10), t); taken.Add(new Vector3(q.x, q.z, 3)); }
            PoliceStand(new Vector3(15.2f, 0, -90.4f));

            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 a = K(i, 0), b = K(i + 1, 0), dir = (b - a).normalized, back = (K(i, 1) + K(i + 1, 1) - a - b).normalized; float len = Vector3.Distance(a, b);
                if (i < 2) for (float s = i == 0 ? 1 : .2f; s < len - 1.4f; s += 1.75f + r.Range(0, .5f)) if (r.Next() < .86f) { Vector3 p = a + dir * s, q = p + dir * 1.45f; Barrier(L(p) + back * .15f, L(q) + back * .15f, back, (uint)(i * 97 + s * 13), true); }
                if (i < 4) for (float s = .4f; s < len - 1.8f; s += 2.05f + r.Range(0, .25f)) if (r.Next() < .93f) Barricade(a + dir * s + back * (2.7f + r.Range(-.12f, .12f)), a + dir * (s + 1.85f) + back * (2.7f + r.Range(-.12f, .12f)), r.Next() < .55f ? 245 : 246);

                // stained wall in eight-metre bays, with piers; the stretch by the bus stop is pasted over
                Vector3 w0 = K(i, 8.4f), w1 = K(i + 1, 8.4f); var f = new Front(new Vector2(w1.x, w1.z), new Vector2(w0.x, w0.z), O); var wall = C(176, 166, 148); wall.a = 180; int bays = Mathf.Max(1, Mathf.RoundToInt(f.W / 4));
                for (int k = 0; k < bays; k++)
                {
                    float s0 = f.W * k / bays, s1 = f.W * (k + 1) / bays, h = 2.05f + r.Range(-.06f, .06f); var tone = Shade(wall, r.Range(.84f, 1.06f)); tone.a = 180; r.Next(); d.Far(Mat.Stone).Panel(f.P(s0, 0, 0), f.P(s0, h, 0), f.P(s1, h, 0), f.P(s1, 0, 0), Shade(C(218, 208, 194), .9f + .04f * (k & 3)), s0); Bar(d.Far(Mat.Concrete), f, s0, s1, h, h + .1f, -.24f, .05f, C(150, 142, 128)); Bar(d.Far(Mat.Concrete), f, s0 - .15f, s0 + .15f, 0, h + .16f, -.2f, .08f, C(158, 150, 136)); Bar(d.Far(Mat.Paint), f, s0, s1, 0, h, -.2f, -.19f, C(140, 132, 118));
                    float roll = r.Next(); if (i is 3 or 4 && roll < .75f) Mark(f, (s0 + s1) * .5f, .5f, .03f, 2.1f, roll < .4f ? 247 : 239, 1.45f); else if (roll < .2f) Ad(Mat.Ads, f.P((s0 + s1) * .5f, .9f, .03f), f.dir, 1.4f, r.Int(24), false);
                }
                d.solid.Panel(f.P(0, 0, .05f), f.P(0, 2.1f, .05f), f.P(f.W, 2.1f, .05f), f.P(f.W, 0, .05f), White); d.solid.Panel(f.P(f.W, 0, -.2f), f.P(f.W, 2.1f, -.2f), f.P(0, 2.1f, -.2f), f.P(0, 0, -.2f), White);
                foreach (var (o0, o1, gap, lo, hi) in new[] { (10f, 13f, 5.2f, .62f, .95f), (15f, 20f, 6.4f, .8f, 1.2f), (23f, 32f, 8.5f, .9f, 1.35f) })
                    for (float s = r.Range(0, gap); s < len; s += gap * r.Range(.7f, 1.3f)) { var p = a + dir * s + back * r.Range(o0, o1); d.Put(r.Pick(new[] { Prop.Rain, Prop.Neem, Prop.Rain, Prop.Young, Prop.Ficus }), p, r.Range(0, 360), r.Range(lo, hi)); }
                for (float s = 0; s < len; s += r.Range(1.6f, 3.4f)) { d.Put(r.Next() < .6f ? Prop.Shrub : Prop.Weed, a + dir * s + back * r.Range(9.2f, 12), r.Range(0, 360), r.Range(1.2f, 2.6f)); if (r.Next() < .5f) d.Put(Prop.Weed, a + dir * s + back * r.Range(7.2f, 8), r.Range(0, 360), r.Range(.5f, 1)); }
            }
        }

        /// Steel police barricade: a tube frame on two feet with a printed panel on both faces.
        void Barricade(Vector3 a, Vector3 b, int cell)
        {
            var f = new Front(new Vector2(b.x, b.z), new Vector2(a.x, a.z), O); if (f.W < .4f) return; var steel = d.Near(Mat.Metal); var c = C(196, 190, 60); float W = f.W;
            foreach (float s in new[] { .06f, W - .06f }) { Bar(steel, f, s - .025f, s + .025f, .06f, 1.22f, -.025f, .025f, c); Bar(steel, f, s - .03f, s + .03f, .02f, .07f, -.32f, .32f, c); } foreach (float y in new[] { .2f, 1.18f }) Bar(steel, f, .06f, W - .06f, y, y + .05f, -.02f, .02f, c);
            var col = cell == 245 ? C(26, 54, 122) : C(222, 224, 222); Bar(d.Far(Mat.Paint), f, .1f, W - .1f, .28f, 1.14f, -.015f, .015f, col); Mark(f, W * .5f, .28f, .025f, .86f * 1.9f, cell, 1.9f); var g = new Front(f.c, f.a, O); Mark(g, W * .5f, .28f, .025f, .86f * 1.9f, cell, 1.9f);
            d.solid.Panel(f.P(0, 0, 0), f.P(0, 1.2f, 0), f.P(W, 1.2f, 0), f.P(W, 0, 0), White); d.solid.Panel(f.P(W, 0, 0), f.P(W, 1.2f, 0), f.P(0, 1.2f, 0), f.P(0, 0, 0), White);
        }

        /// The stand on the corner: stone ring, black drum with red bands, two black posts, a name band and a framed board on top.
        void PoliceStand(Vector3 at)
        {
            var p = L(at); var con = d.Far(Mat.Concrete); var pt = d.Far(Mat.Paint); var black = C(22, 22, 24); var red = C(176, 28, 30); var u = new Vector3(-.90f, 0, .43f); // the board looks up the Alwal road and back along it
            con.Drum(p, 1.3f, .34f, 24, C(150, 146, 138)); pt.Drum(p + Vector3.up * .34f, .86f, 1.02f, 24, black); foreach (float y in new[] { .46f, .74f, 1.02f, 1.28f }) pt.Drum(p + Vector3.up * y, .872f, .05f, 24, red);
            var c = new Vector2(at.x, at.z); var e = new Vector2(u.x, u.z) * 1.1f; var f = new Front(c - e, c + e, O); var g = new Front(c + e, c - e, O); foreach (float s in new[] { .55f, 1.65f }) Bar(pt, f, s - .08f, s + .08f, 1.36f, 2.5f, -.08f, .08f, black);
            Bar(pt, f, .1f, 2.1f, 2.42f, 2.86f, -.17f, .17f, black); Bar(pt, f, .1f, 2.1f, 2.8f, 2.88f, -.18f, .18f, red); Bar(pt, f, 0, 2.2f, 2.95f, 4.5f, -.14f, .14f, C(20, 74, 48));
            foreach (var q in new[] { f, g }) { Mark(q, 1.1f, 2.44f, .185f, 1.75f, 243, 5); Mark(q, 1.1f, 3.05f, .155f, 2, 244, 1.5f); }
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI * .5f + .4f; Mark(new Front(c + new Vector2(Mathf.Cos(a) * .88f - Mathf.Sin(a) * -.5f, Mathf.Sin(a) * .88f + Mathf.Cos(a) * -.5f), c + new Vector2(Mathf.Cos(a) * .88f - Mathf.Sin(a) * .5f, Mathf.Sin(a) * .88f + Mathf.Cos(a) * .5f), O), .5f, .82f, .02f, .5f, 243, 5); }
            d.posts.Add((at, 1.35f, 4.5f)); taken.Add(new Vector3(at.x, at.z, 2.4f));
        }
    }
}
