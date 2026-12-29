using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// The overhead water tanks that stand above every colony. Places and widths come from OpenStreetMap; their build follows photographs of
    /// concrete tanks of this kind (columns with ring beams, a gallery and a spiral stair, or one round shaft under a bowl), the paint is a guess.
    sealed partial class TileBuilder
    {
        void Towers(float S) { if (ix.w.towers != null) foreach (var t in ix.w.towers) if (t.x >= O.x && t.x < O.x + S && t.z >= O.z && t.z < O.z + S && ix.RoadGap(new Vector2(t.x, t.z)) > t.r + .6f) { var m = d.Mark(); OverheadTank(new Vector3(t.x, 0, t.z), Mathf.Clamp(t.r, 3.4f, 9)); d.Stand(m, Relief.Ground(t.x, t.z)); } }
        /// A small building mapped at the foot of a tank is the tank itself.
        bool Tank(Building b) { if (ix.w.towers != null && b.area < 330) foreach (var t in ix.w.towers) if (Mathf.Abs(t.x - b.x) < 9 && Mathf.Abs(t.z - b.z) < 9 && Geo.Inside(new Vector2(t.x, t.z), Poly(b.pts))) return true; return false; }

        /// Ring wall between two radii: heights y0 to y1, facing out, or in when flip.
        void Ring(MeshBuf m, Vector3 c, float r0, float y0, float r1, float y1, int seg, Color32 col, bool flip = false)
        {
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2 / seg, b = (i + 1) * Mathf.PI * 2 / seg; Vector3 u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), v = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), p = c + u * r0 + Vector3.up * y0, q = c + u * r1 + Vector3.up * y1, s = c + v * r1 + Vector3.up * y1, t = c + v * r0 + Vector3.up * y0; float w = Mathf.Max(r0, r1) * Mathf.PI * 2 / seg; if (flip) m.Panel(t, s, q, p, col, -i * w); else m.Panel(p, q, s, t, col, i * w); }
        }
        void Hoop(Vector3 c, float r, float y, int seg, bool rail, float from = 0, float to = 1)
        {   // steel rail: posts and two bars
            var m = d.Near(Mat.Metal); int a0 = Mathf.RoundToInt(seg * from), a1 = Mathf.RoundToInt(seg * to); for (int i = a0; i < a1; i++) { float a = i * Mathf.PI * 2 / seg, b = (i + 1) * Mathf.PI * 2 / seg; Vector3 p = c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), q = c + new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r), f = (q - p).normalized, o = new Vector3(f.z, 0, -f.x); m.Box(p, f, o, .05f, 1, .05f, C(96, 110, 124)); foreach (float h in new[] { .5f, .96f }) m.Box((p + q) * .5f + Vector3.up * h, f, o, (q - p).magnitude, .045f, .045f, C(96, 110, 124)); }
        }

        void OverheadTank(Vector3 at, float r)
        {
            var g = new Rng(Geo.Hash("tank" + (int)at.x + "." + (int)at.z)); var c = L(at); var con = d.Far(Mat.Concrete); bool bowl = g.Next() < .24f; float H = g.Range(12.5f, 17.5f), tall = Mathf.Clamp(r * .82f, 3.2f, 5.5f); Color32 body = g.Pick(new[] { S(226, 216, 186), S(214, 210, 200), S(236, 226, 196), S(206, 214, 216), S(232, 208, 178) }), band = g.Pick(new[] { S(184, 84, 66), S(76, 122, 168), S(172, 92, 72), S(70, 132, 112) }), under = Shade(body, .82f); const int N = 28;
            if (bowl)
            {   // one hollow shaft and a cone
                float s = r * .30f; Ring(con, c, s * 1.12f, 0, s, 2, 18, body); Ring(con, c, s, 2, s, H, 18, body); Ring(con, c, s, H, r, H + tall * .72f, N, under); Ring(con, c, r, H + tall * .72f, r * 1.03f, H + tall, N, body); Ring(con, c, r * 1.05f, H + tall, r * 1.05f, H + tall + .22f, N, band); Ring(con, c, r * 1.05f, H + tall + .22f, 0, H + tall + r * .16f, N, body); Hoop(c, r * .98f, H + tall + .2f, 20, true);
                d.Near(Mat.Paint).Box(c + new Vector3(0, .1f, -s * 1.09f), Vector3.right, Vector3.back, 1, 2.05f, .12f, S(70, 90, 120)); for (int k = 0; k < 4; k++) d.Near(Mat.Paint).Box(c + new Vector3(0, 3.6f + k * 2.6f, -s), Vector3.right, Vector3.back, .4f, .7f, .05f, C(16, 16, 16)); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; d.posts.Add((at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * .6f, s * .5f, 6)); } return;
            }
            int cols = r > 6 ? 10 : 8; float foot = r * .92f, head = r * .78f; Vector3 P(float a, float y) { float k = Mathf.Lerp(foot, head, y / H); return c + new Vector3(Mathf.Cos(a) * k, y, Mathf.Sin(a) * k); }
            for (int i = 0; i < cols; i++)
            {
                float a = i * Mathf.PI * 2 / cols, b = (i + 1) * Mathf.PI * 2 / cols; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Vector3(-o.z, 0, o.x); Vector3 lo = P(a, 0), hi = P(a, H); const float w = .24f; foreach (var (u, v) in new[] { (o, t), (t, -o), (-o, -t), (-t, o) }) con.Panel(lo + u * w - v * w, hi + u * w - v * w, hi + u * w + v * w, lo + u * w + v * w, body);
                d.posts.Add((lo + O, .34f, 6)); int rings = H > 15 ? 3 : 2; for (int k = 0; k <= rings; k++) { float y = k == 0 ? .05f : H * k / (rings + .75f); Vector3 p = P(a, y), q = P(b, y), f = (q - p).normalized; con.Box((p + q) * .5f, f, new Vector3(f.z, 0, -f.x), (q - p).magnitude + .1f, k == 0 ? .5f : .42f, k == 0 ? .5f : .34f, k == 0 ? Grey : band, true); }
            }
            float walk = r * 1.16f; Ring(con, c, head * .7f, H - .1f, r * .96f, H + .75f, N, under); Ring(con, c, 0, H - .3f, head * .7f, H - .1f, N, Shade(under, .8f)); Ring(con, c, r * .96f, H + .75f, walk, H + .85f, N, under); Ring(con, c, walk, H + .85f, walk, H + 1.02f, N, band); Ring(con, c, walk, H + 1.02f, r, H + 1.02f, N, Grey); Ring(con, c, r, H + 1.02f, r, H + 1.02f + tall, N, body); Ring(con, c, r * 1.02f, H + 1.02f + tall * .45f, r * 1.02f, H + 1.3f + tall * .45f, N, band); Ring(con, c, r * 1.05f, H + 1.02f + tall, r * 1.05f, H + 1.2f + tall, N, band); Ring(con, c, r * 1.05f, H + 1.2f + tall, r * .55f, H + 1.2f + tall + r * .17f, N, body); Ring(con, c, r * .55f, H + 1.2f + tall + r * .17f, 0, H + 1.2f + tall + r * .23f, N, body); Hoop(c, walk - .08f, H + 1, 24, true); Hoop(c, r * .96f, H + 1.25f + tall, 20, true);
            // pipes down the middle, and the spiral stair round its own post
            foreach (int s in new[] { -1, 1 }) d.Far(Mat.Metal).Drum(c + new Vector3(s * .4f, 0, .2f), .14f, H, 8, C(60, 62, 66)); float sa = g.Next() * Mathf.PI * 2; var sp = new Vector3(Mathf.Cos(sa), 0, Mathf.Sin(sa)) * (walk + 1.05f); if (ix.RoadGap(new Vector2(at.x + sp.x, at.z + sp.z)) < 1.6f || Built(new Vector2(at.x + sp.x, at.z + sp.z), 1.2f)) return; var sc = c + sp; con.Box(sc, Vector3.right, Vector3.forward, .26f, H + 2, .26f, body); d.posts.Add((at + sp, .5f, 3));
            int steps = Mathf.RoundToInt((H + 1) / .21f); var nm = d.Near(Mat.Concrete); float turn = 22.5f * Mathf.Deg2Rad, end = Mathf.Atan2(-sp.z, -sp.x); for (int i = 0; i < steps; i++) { float a = end - (steps - i) * turn; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Vector3(-o.z, 0, o.x); float y = (i + 1) * .21f; nm.Box(sc + o * .55f + Vector3.up * (y - .07f), t, o, .34f, .07f, .86f, body, true); if (i % 2 == 0) d.Near(Mat.Metal).Box(sc + o * .95f + Vector3.up * y, t, o, .035f, .9f, .035f, C(150, 90, 70)); var b = new Vector3(Mathf.Cos(a + turn), 0, Mathf.Sin(a + turn)); Vector3 h0 = sc + o * .95f + Vector3.up * (y + .9f), h1 = sc + b * .95f + Vector3.up * (y + 1.11f); d.Near(Mat.Metal).Panel(h0, h0 + Vector3.up * .05f, h1 + Vector3.up * .05f, h1, C(150, 90, 70)); d.Near(Mat.Metal).Panel(h1, h1 + Vector3.up * .05f, h0 + Vector3.up * .05f, h0, C(150, 90, 70)); }
            con.Box(c + (sp + sp.normalized * -1) * .5f + sp.normalized * (walk * .5f - .1f) + Vector3.up * (H + .9f), new Vector3(-sp.normalized.z, 0, sp.normalized.x), sp.normalized, .9f, .12f, 1.3f, Grey, true);
        }

        /// Open ground is never empty here: dry grass, thorn bushes, lantana and self-sown trees, thicker in some places than in others.
        void Scrub(float S)
        {
            var r = new Rng(Geo.Hash("scrub" + d.key)); const float step = 8.5f; int n = Mathf.FloorToInt(S / step); float N2(float x, float z, float s) => Mathf.PerlinNoise(x * s + 1000, z * s + 1000);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                var p = new Vector3(O.x + (i + r.Next()) * step, 0, O.z + (j + r.Next()) * step); float wood = N2(p.x, p.z, 1 / 130f), thick = N2(p.x + 500, p.z, 1 / 34f), k = r.Next(), turn = r.Range(0, 360), s = r.Next(); if (wood * .6f + thick * .55f < .5f + k * .22f) continue; var q = new Vector2(p.x, p.z); if (ix.RoadGap(q) < 4.5f || Built(q, 3.2f)) continue;
                if (s < .55f) { int m = 1 + r.Int(4); for (int t = 0; t < m; t++) d.Put(r.Next() < .72f ? Prop.Weed : Prop.Shrub, p + new Vector3(r.Range(-2, 2), 0, r.Range(-2, 2)), r.Range(0, 360), r.Range(.8f, 1.9f)); }
                else if (s < .80f) d.Put(Prop.Shrub, p, turn, r.Range(1.6f, 3.2f)); else if (s < .90f) d.Put(Prop.Thorn, p, turn, r.Range(.6f, 1.25f)); else if (wood > .46f) { d.Put(k < .3f ? Prop.Neem : k < .6f ? Prop.Euca : k < .8f ? Prop.Thorn : Prop.Rain, p, turn, r.Range(.8f, 1.35f)); d.posts.Add((p, .25f, 3)); }
            }
        }
    }
}
