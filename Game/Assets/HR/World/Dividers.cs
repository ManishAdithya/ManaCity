using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// What stands between the two halves of a main road. Finished roads have a planted wall with arrows; the highway north of Suchitra,
    /// where a flyover is being built, has loose concrete barriers with bare earth and piers between them. Positions of single piers are estimates.
    sealed partial class TileBuilder
    {
        static readonly Color32 Ochre = C(196, 146, 44), Tar = C(40, 43, 45);

        enum Divider { Planted, White, Works, Bridge, Ramp, Yellow, Old, Blocks, Stone, Kerb, Garden, Hedge, Lines }

        /// Which divider a road has. Taken from what stands there: the highway is a building site from Suchitra to Doolapally Road and again in Kompally, everything else is finished.
        static Divider Divide(RoadEdge e, Vector3 p)
        {
            float home = p.x * p.x + p.z * p.z; bool near = home < 330 * 330;
            if (e.cls == "trunk") { if (p.x > 2600) return Divider.Planted; if (p.z < -1795) return p.z < -2400 ? Divider.Kerb : Divider.Hedge; if (p.z > NalaFrom && p.z < NalaTo) return Divider.Bridge; if (p.z > 1360 && p.z < 2085) return Divider.Hedge; if (p.z < RampFrom) return Divider.Works; if (p.z < RampTo) return Divider.Ramp; return p.z < 4080 ? Divider.Hedge : p.z < 5480 ? Divider.Works : Divider.Hedge; }
            if (e.name == "HT Road") return Divider.Garden; if (BowStreet(e, p)) return Divider.Old; if (e.name == "Gajularamaram Road") return Divider.Stone; if (e.name.StartsWith("Quth") && p.x < -640 && p.x > -1860) return Divider.Lines; if (e.name.StartsWith("Quth")) return near ? Divider.Old : Divider.Planted; if (e.name == "Suchitra Road") return near && p.x < 84 ? Divider.Yellow : Divider.Blocks; if (near) return p.x > 0 ? Divider.Yellow : Divider.Old;
            if (e.name == "Siddipet Road" || e.name.Contains("Karimnagar")) return Divider.Stone; if (e.name == "Doolapally Road") return Divider.White; return Divider.Planted;
        }
        /// The Suchitra flyover comes down on a walled ramp between RampFrom and RampTo. Of the Kompally one the deck is up from just before Doolapally Road (street picture of 2026) to the furniture shops; further south its cross-heads still lie on the median as in June 2024, and the launching girder stands on the southern end.
        const float DeckFrom = 2150, DeckEnd = 2430, RampFrom = 2430, RampTo = 2627, SpanFrom = 4446, SpanTo = 5214, Beam = 8.05f;
        /// Where piers stand. The deck is on them only between DeckFrom and DeckEnd and between SpanFrom and SpanTo.
        static bool Raised(Vector3 p) => p.z > WorksFrom + 20 && p.z < NalaFrom - 4 || p.z > 18 && p.z < 335 || p.z > Peepal && p.z < 1350 || p.z > DeckFrom && p.z < DeckEnd || p.z > 4425 && p.z < 5222;
        static bool Headless(float z) => z > 0 && z < 90 || z > Peepal && z < 700;
        /// Suchitra, from street photos of 2024 and 2026: piers stand 37.5 m apart and count down to P-02 beside the TNR mall. The nala bridge is south of the junction, old peepal trees stand on the strip north of the mall.
        const float WorksFrom = -1560, NalaFrom = -205, NalaTo = -126, Peepal = 440, Bay = 37.5f, Last = 365;
        static int PierAt(float z) => z < 3000 ? Mathf.FloorToInt((Last - z) / Bay) : Mathf.FloorToInt(z / 33);
        static bool AtPier(float z, float room) { float t = z < 3000 ? Mathf.Repeat(Last - z, Bay) : Mathf.Repeat(z, 33), b = z < 3000 ? Bay : 33; return Mathf.Min(t, b - t) < room; }
        /// Stretches of the highway with trees and scrub instead of shops: left or right of it (northbound traffic keeps to the west half).
        public static bool Wild(bool west, float z) => west ? z > -1540 && z < -545 || z > -240 && z < -207 || z > 5655 && z < 6450 : z > -1540 && z < -62 || z > 215 && z < 300 || z > 470 && z < 900 || z > 5700 && z < 6440;
        static float Rise(Divider k) => k == Divider.Garden ? .46f : k == Divider.Stone ? .4f : k == Divider.Blocks ? .34f : .24f;
        bool Quiet(Vector3 p) { foreach (var q in ix.w.quiet) if (q.Has(p)) return true; return false; }

        /// Width of the strip between this road's edge and the next road, 14 when there is none near.
        float Strip(Vector3 p, Vector3 r, float hw, int id)
        {
            for (float t = .5f; t <= 14; t += .5f) { var q = p + r * (hw + t); float g = ix.RoadGap(new Vector2(q.x, q.z), id, false); if (g < t - .6f) return Mathf.Max(0, t + g); } return 14;
        }
        static float Half(float strip) => Mathf.Clamp(strip * .5f, .45f, 2.6f);

        /// The wide road through Quthbullapur (street photographs of 2022) has no divider: asphalt from edge to edge, and a double white line between its halves. Each half fills its side of the gap.
        void DoubleLine(RoadEdge e)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(e.length / 3)); float hw = e.width * .5f, y = Lift(e); Vector3 A = default, B = default; float was = 0; var m = d.Far(Mat.Road); var middle = new Vector4(1, .975f, 0, 0); Vector4 U(float off, float s) => new Vector4(off, s, 20, e.length); // the shader draws one of the two lines beside "across" 0
            for (int i = 0; i <= n; i++)
            {
                float s = e.length * i / n; Frame(e, s, out var p, out var r); float strip = 0; for (float t = 0; t <= 9; t += .25f) { var q = p + r * (hw + t); if (ix.RoadGap(new Vector2(q.x, q.z), e.index, false) < .02f && Across(q, r, e)) { strip = t; break; } }
                float half = Mathf.Min(strip * .5f, 4.5f); Vector3 a = L(p + r * (hw - .1f)), b = L(p + r * (hw + half + .03f)); a.y = b.y = y - .003f;
                if (i > 0 && (half > 0 || was > 0))
                {
                    bool line = s > e.trimA - (e.trimA < 4 ? 9 : 0) && s < e.length - (e.trimB < 4 ? 0 : e.trimB) + .1f; float q = e.length * (i - 1) / n; m.Quad(a, b, B, A, U(half + .1f, s), U(0, s), U(0, q), U(was + .1f, q), middle, new Color32((byte)(line ? 255 : 0), 255, 0, Age(e, p)));
                }
                A = a; B = b; was = half;
            }
        }
        /// Is there a road that runs the other way at this point?
        bool Across(Vector3 q, Vector3 r, RoadEdge own) => ix.Against(new Vector2(q.x, q.z), new Vector2(-r.z, r.x), own.index);

        /// Lamps, plants, piers, rubble and notices in the middle of the road.
        void Middle(RoadEdge e, int i, int n, float s, Vector3 p, Vector3 r, Vector3 dir, float run, float half, float strip, Divider kind, bool on, ref float nextLamp, ref float nextPlant, ref float nextNotice)
        {
            if (kind == Divider.Lines) return; float hw = e.width * .5f; bool north = dir.z > 0;
            if (kind == Divider.Works)
            {   // both halves of the road see the same piers, so only one of them builds
                if (north && Raised(p) && i > 0) { Frame(e, s - run / Mathf.Max(1, i), out var was, out _); int k = PierAt(p.z); if (k != PierAt(was.z) && strip > 2.4f && strip < 13.9f) Pier(p + r * (hw + strip * .5f), dir, r, strip, p.z > 3000 ? k - 97 : Mathf.Abs(Mathf.Max(k, PierAt(was.z))), Headless(p.z), p.z > 3000); }
                if (!on || strip < 1.6f) return; if (p.z > 440 && p.z < Peepal && p.x < 2600)
                {   // the old road's peepal trees, on a ridge of broken stone
                    if (north && run > nextPlant) { nextPlant = run + rng.Range(6, 9.5f); var q = p + r * (hw + strip * rng.Range(.42f, .58f)); d.Put(Prop.Ficus, q, rng.Range(0, 360), rng.Range(1, 1.45f)); d.posts.Add((q, .3f, 3)); for (int j = 0; j < 3; j++) d.Put(j == 0 ? Prop.Cement : Prop.Weed, q + dir * rng.Range(-3, 3) + r * rng.Range(-1.6f, 1.6f), rng.Range(0, 360), rng.Range(.6f, 1.1f)); if (rng.Next() < .7f) Heap(q + dir * rng.Range(2, 4), rng.Range(1.1f, 1.9f), rng.Range(.35f, .7f), 40); } return;
                }
                if (run > nextNotice) { nextNotice = run + 210; if (strip > 2.2f && !(Raised(p) && AtPier(p.z, 5))) Notice(p + r * (hw + strip * .5f) + dir * .2f, dir); }
                if (run > nextPlant) { nextPlant = run + rng.Range(3, 11); var q = p + r * (hw + Mathf.Clamp(strip * rng.Range(.28f, .5f), .8f, 4)); float k = rng.Next(); if (strip > 6 && !(Raised(p) && AtPier(p.z, 4.5f))) { if (k < .34f) { Heap(q, rng.Range(1, 2.1f), rng.Range(.4f, 1.15f), (byte)(rng.Next() < .7f ? 0 : 130)); return; } if (k < .42f) { Pipes(q, dir, r); return; } } d.Put(k < .5f ? Prop.Weed : k < .62f ? Prop.Cement : k < .8f ? Prop.Trash : k < .9f ? Prop.CrateB : Prop.Tyre, q, rng.Range(0, 360), k < .5f ? rng.Range(.5f, 1) : 1); } return;
            }
            if (kind == Divider.Bridge) return; if (on && kind == Divider.Garden)
            {   // two thick rows of hedge with clipped trees between them, as High Tension Road has
                nextPlant = Mathf.Max(nextPlant, run - 2.2f); for (; run > nextPlant; nextPlant += rng.Range(1.05f, 1.35f)) if (rng.Next() > .04f) d.Put(Prop.Hedge, p - dir * (run - nextPlant) + r * (hw + Mathf.Clamp(half * .55f, .4f, 1)) + Vector3.up * (Rise(kind) - .1f), Yaw(dir) + 90 + (rng.Next() < .5f ? 180 : 0) + rng.Range(-6, 6), rng.Range(1.05f, 1.35f));
                if ((dir.z > .02f || Mathf.Abs(dir.z) <= .02f && dir.x > 0) && strip > 1 && run > nextNotice) { nextNotice = run + rng.Range(5.5f, 7.5f); d.Put(Prop.Ball, p + r * (hw + strip * .5f) + Vector3.up * (Rise(kind) - .06f), rng.Range(0, 360), rng.Range(.85f, 1.2f)); } return;
            }
            if (!on || kind == Divider.Ramp) return; bool first = dir.z > .02f || Mathf.Abs(dir.z) <= .02f && dir.x > 0, slim = strip < 1.7f || kind == Divider.Stone && strip < 3.2f; if (kind == Divider.Hedge) { Hedgerow(e, s, p, r, dir, run, strip, run / Mathf.Max(1, i), ref nextLamp, ref nextPlant, ref nextNotice); return; } bool low = kind is Divider.Blocks or Divider.Stone or Divider.Kerb, loose = kind is Divider.Yellow or Divider.Old;
            // a narrow divider has one post in the middle with an arm to each side
            if (run > nextLamp) { while (nextLamp < run) nextLamp += 28; float foot = low ? Rise(kind) - .04f : loose ? 0 : .8f; if (!slim && !Painted(e, p)) d.Put(Prop.Lamp, p + r * (hw + (loose ? .75f : .34f)) + Vector3.up * foot, Yaw(-r), 1); else if (Painted(e, p)) { if (first) TwinLamp(p + r * (hw + strip * .5f), r, dir); } else if (first && strip > .3f && Bowen(e, p)) TeeLamp(p + r * (hw + strip * .5f) + Vector3.up * foot, r, dir, p.z); else if (first && strip > .3f) { var q = p + r * (hw + strip * .5f) + Vector3.up * foot; d.Put(Prop.Lamp, q, Yaw(-r), 1); d.Put(Prop.Lamp, q, Yaw(r), 1); if (low && kind != Divider.Stone) d.Far(Mat.Concrete).Box(L(q) - Vector3.up * .1f, r, dir, .5f, .45f, .5f, Grey); } }
            if (loose) return; if (low) { if (strip > 2 && run > nextPlant) { nextPlant = run + rng.Range(2.5f, 8); d.Put(rng.Next() < .7f ? Prop.Weed : Prop.Shrub, p + r * (hw + Mathf.Min(strip * .5f, 1.6f)) + Vector3.up * (Rise(kind) - .08f), rng.Range(0, 360), rng.Range(.5f, 1)); } return; }
            if (first && strip > 1.1f && run > nextNotice) { nextNotice = run + rng.Range(6, 12); d.Put(Prop.Young, p + r * (hw + strip * .5f) + Vector3.up * .7f, rng.Range(0, 360), rng.Range(.42f, .72f)); }
            nextPlant = Mathf.Max(nextPlant, run - 2.2f); for (; run > nextPlant; nextPlant += kind == Divider.White ? rng.Range(1.5f, 2.4f) : rng.Range(1.35f, 1.75f)) { float gap = rng.Next(); if (gap < .06f) continue; d.Put(Prop.Hedge, p - dir * (run - nextPlant) + r * (hw + Mathf.Clamp(half * .5f + .1f, .3f, .85f) + rng.Range(-.06f, .06f)) + Vector3.up * .74f, Yaw(dir) + 90 + (rng.Next() < .5f ? 180 : 0) + rng.Range(-5, 5), rng.Range(.85f, 1.2f)); }
        }

        /// A heap of sand, or of broken stone when sand is higher.
        void Heap(Vector3 at, float w, float h, byte sand)
        {
            var m = d.Far(Mat.Ground); var c = new Color32(255, 255, 255, sand); var x = L(at); const int N = 11; float yaw = rng.Range(0, 360); var s = Mathf.Round(rng.Next() * 999); Vector3 P(int i, int k) { i %= N; float a = i * Mathf.PI * 2 / N + yaw, u = k / 3f, n = .82f + .36f * ((Geo.Hash("hp" + s + "." + i) & 255) / 255f), y = (1 - u) * (1 - u * .35f) * h * (.85f + .3f * ((Geo.Hash("hq" + s + "." + (i * 7 + k)) & 255) / 255f)); return x + new Vector3(Mathf.Cos(a) * w * u * n * 1.25f, k == 3 ? .02f : y, Mathf.Sin(a) * w * u * n); }
            for (int i = 0; i < N; i++) for (int k = 0; k < 3; k++) { Vector3 a = P(i, k), b = P(i + 1, k), e = P(i + 1, k + 1), f = P(i, k + 1); if (k == 0) m.Panel(a, a, e, f, c); else m.Panel(f, a, b, e, c); if (k == 0) m.Panel(f, a, a, e, c); }
            if (h > .5f) d.posts.Add((at, w * .6f, h * .7f));
        }
        /// Concrete drain pipes waiting beside the works.
        void Pipes(Vector3 at, Vector3 dir, Vector3 r)
        {
            r = r.normalized; int n = 1 + rng.Int(3); for (int j = 0; j < n; j++) { float R = .34f, len = 2.3f; var c = L(at) + r * (j - (n - 1) * .5f) * .74f + Vector3.up * R; var f = Quaternion.Euler(0, rng.Range(-4, 4), 0) * dir; var s = new Vector3(f.z, 0, -f.x); var m = d.Far(Mat.Concrete); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * .2f, b = (i + 1) * Mathf.PI * .2f; Vector3 u = s * Mathf.Cos(a) * R + Vector3.up * Mathf.Sin(a) * R, v = s * Mathf.Cos(b) * R + Vector3.up * Mathf.Sin(b) * R; m.Panel(c + u - f * len * .5f, c + v - f * len * .5f, c + v + f * len * .5f, c + u + f * len * .5f, Grey); m.Panel(c + u + f * len * .5f, c + v + f * len * .5f, c + v - f * len * .5f, c + u - f * len * .5f, Grey); foreach (int e in new[] { -1, 1 }) { var o = c + f * len * .5f * e; m.Panel(o + u * .8f, o + u, o + v, o + v * .8f, Grey); m.Panel(o + v * .8f, o + v, o + u, o + u * .8f, Grey); m.Panel(c + u * .8f, c + v * .8f, c + v * .8f + f * len * .48f * e, c + u * .8f + f * len * .48f * e, C(60, 58, 54)); m.Panel(c + u * .8f + f * len * .48f * e, c + v * .8f + f * len * .48f * e, c + v * .8f, c + u * .8f, C(60, 58, 54)); } } }
            d.posts.Add((at, .6f, .8f));
        }
        /// Concrete parapet of the nala bridge: posts, a rail and a row of balusters.
        void Parapet(Vector3 a, Vector3 b, bool solid)
        {
            var f = b - a; float len = f.magnitude; if (len < .1f) return; f /= len; var s = new Vector3(f.z, 0, -f.x); var m = d.Far(Mat.Paint); var c = C(184, 178, 164); m.Box((a + b) * .5f, f, s, len, .22f, .3f, c); m.Box((a + b) * .5f + Vector3.up * .92f, f, s, len, .16f, .26f, c, true); m.Box(a + Vector3.up * .22f, f, s, .3f, .92f, .32f, c);
            if (solid) m.Box((a + b) * .5f + Vector3.up * .22f, f, s, len, .7f, .16f, Shade(c, .92f)); else for (float t = .32f; t < len - .1f; t += .28f) m.Box(a + f * t + Vector3.up * .22f, f, s, .11f, .7f, .13f, c); var up = Vector3.up * 1.1f; d.solid.Panel(a, a + up, b + up, b, White); d.solid.Panel(b, b + up, a + up, a, White);
        }
        /// Whether a loose barrier stands on this two-metre step: in closed rows where traffic is guided, one here and there along open sand.
        static bool Guarded(Vector3 p, bool north, int i, uint h) => p.z < -1600 ? h % 9 == 0 : p.z > 3000 ? p.z > 4845 && p.z < 5052 || h % 5 < 2 : p.z > Peepal || p.z > -126 && p.z < 105 || p.z > 285 || !north && h % 23 > 2 || north && h % 4 == 0;

        /// One stretch of planted wall. a and b are the feet of the wall, ra and rb point across it, ha and hb are the widths up to the middle.
        void Planter(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float ha, float hb, bool first, bool last, bool white = false)
        {
            const float H = .86f, Tip = .26f; var k = d.Far(Mat.Kerb); var up = Vector3.up * H; var run = b - a; if (run.sqrMagnitude < .01f) return; var f = run.normalized;
            Vector3 Mid(float t) => a + run * t + f * Tip + up * .5f; Vector3 Low(float t) => a + run * t;
            for (int j = 0; j < 4; j++) { float t0 = j / 4f, t1 = (j + 1) / 4f; var c = white ? Lime : (j & 1) == 0 ? Ochre : Tar; k.Panel(Low(t1), Mid(t1), Mid(t0), Low(t0), c); k.Panel(Mid(t1), Low(t1) + up, Low(t0) + up, Mid(t0), c); }
            if (first) { k.Panel(b + rb * .03f, b + rb * .03f + up, a + ra * .03f + up, a + ra * .03f, Tar); Cap(a, ra, ha, H, white); } if (last) Cap(b, rb, hb, H, white);
            float lip = .2f; var con = d.Far(Mat.Concrete); con.Panel(b + up, b + up + rb * lip, a + up + ra * lip, a + up, C(172, 168, 158)); var soil = up - Vector3.up * .07f; d.Far(Mat.Ground).Panel(b + soil + rb * lip, b + soil + rb * hb, a + soil + ra * ha, a + soil + ra * lip, White);
            con.Panel(b + rb * lip + soil, b + rb * lip + up, a + ra * lip + up, a + ra * lip + soil, Grey); con.Panel(a + ra * ha, a + ra * ha + soil, b + rb * hb + soil, b + rb * hb, Grey);
        }
        static readonly Color32 Lime = C(226, 224, 216);
        /// Low dividers: painted kerb blocks, cut stone, or a plain kerb filled with earth.
        void Low(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float ha, float hb, bool first, bool last, Divider kind, int i)
        {
            float H = Rise(kind), lip = Mathf.Min(kind is Divider.Kerb or Divider.Garden or Divider.Hedge ? .2f : .3f, Mathf.Min(ha, hb)); var k = d.Far(Mat.Kerb); var run = b - a; if (run.sqrMagnitude < .01f) return; bool plain = kind == Divider.Kerb && a.x + O.x < 0; if (plain) { H = .36f; lip = Mathf.Max(.2f, Mathf.Min(ha, hb)); }
            for (int j = 0; j < 2; j++)
            {
                float gap = kind is Divider.Kerb or Divider.Garden or Divider.Hedge ? 0 : .015f, t0 = j * .5f + gap, t1 = (j + 1) * .5f - gap; float age = Mathf.Lerp(.84f, 1.06f, (Geo.Hash("k" + i + "." + j + kind) & 255) / 255f), h = H * (kind == Divider.Stone ? Mathf.Lerp(.86f, 1.08f, (Geo.Hash("h" + i + "." + j) & 255) / 255f) : 1);
                var c = kind == Divider.Hedge ? Shade(j == 0 ? C(202, 199, 188) : C(56, 56, 55), age) : Shade(kind == Divider.Garden ? (j == 0 ? C(168, 156, 134) : C(152, 142, 124)) : plain ? C(188, 184, 172) : kind == Divider.Kerb ? C(150, 146, 138) : kind == Divider.Blocks ? (j == 0 ? Ochre : Tar) : j == 0 ? C(216, 213, 203) : C(62, 62, 62), age); Vector3 P(float t, float w, float y) => a + run * t + Vector3.Lerp(ra, rb, t) * w + Vector3.up * y;
                float bevel = kind is Divider.Kerb or Divider.Hedge ? .03f : .07f; k.Panel(P(t1, 0, 0), P(t1, bevel, h), P(t0, bevel, h), P(t0, 0, 0), c); k.Panel(P(t1, bevel, h), P(t1, lip, h), P(t0, lip, h), P(t0, bevel, h), c);
                k.Panel(P(t0, lip, 0), P(t0, lip, h), P(t1, lip, h), P(t1, lip, 0), c); if (gap > 0) { k.Panel(P(t0, lip, 0), P(t0, lip, h), P(t0, bevel, h), P(t0, 0, 0), Shade(c, .7f)); k.Panel(P(t1, 0, 0), P(t1, bevel, h), P(t1, lip, h), P(t1, lip, 0), Shade(c, .7f)); }
            }
            if (Mathf.Max(ha, hb) > lip + .02f) { var y = Vector3.up * (H - .05f); d.Far(kind is Divider.Kerb or Divider.Garden or Divider.Hedge || Mathf.Max(ha, hb) > 1 ? Mat.Ground : Mat.Concrete).Panel(b + rb * lip + y, b + rb * hb + y, a + ra * ha + y, a + ra * lip + y, White); }
            if (first) Cap(a, ra, ha, H, false, kind != Divider.Blocks); if (last) Cap(b, rb, hb, H, false, kind != Divider.Blocks);
        }
        void Cap(Vector3 a, Vector3 r, float w, float h, bool white = false, bool plain = false) { var k = d.Far(Mat.Kerb); var up = Vector3.up * h; var b = a + r * w; var c = white ? Lime : plain ? C(150, 146, 138) : Ochre; k.Panel(a, a + up, b + up, b, c); k.Panel(b, b + up, a + up, a, c); }

        /// A loose concrete barrier, half yellow and half black, never quite in line with the next one.
        void Barrier(Vector3 a, Vector3 b, Vector3 r, uint seed, bool old = false, float centre = 0, float twist = 1.6f)
        {
            var q = new Rng(seed); if (q.Next() < .03f) return; if (centre > 0) r = r.normalized; var f = (b - a).normalized; float len = Vector3.Distance(a, b) - q.Range(.05f, .16f); var c = (a + b) * .5f + r * ((centre > 0 ? centre : .32f) + q.Range(-.05f, .07f)); f = Quaternion.Euler(0, q.Range(-twist, twist), 0) * f; var x = new Vector3(f.z, 0, -f.x); if (Vector3.Dot(x, r) < 0) x = -x;
            var k = d.Far(Mat.Kerb); float tilt = q.Range(-.02f, .02f), age = q.Range(.8f, 1.05f);
            // old ones are plastered with torn bills
            if (old && q.Next() < .75f) { var n = -x; var sd = new Vector3(-n.z, 0, n.x); int m = 1 + q.Int(3); for (int j = 0; j < m; j++) Ad(Mat.Ads, c + n * .135f + sd * ((j - (m - 1) * .5f) * .56f + q.Range(-.05f, .05f)) + Vector3.up * q.Range(.36f, .44f), sd, q.Range(.34f, .52f), q.Int(24), false); } Vector3 P(float along, float across, float y) => c + f * along + x * (across + tilt * y) + Vector3.up * y;
            bool north = b.z + O.z > 1200 && !old; int parts = north ? 3 : 2; for (int j = 0; j < parts; j++)
            {
                float t0 = (j - 1) * len * .5f, t1 = j * len * .5f; if (north) { t0 = len * (j == 0 ? -.5f : j == 1 ? -.17f : .17f); t1 = len * (j == 0 ? -.17f : j == 1 ? .17f : .5f); } var col = Shade(old ? C(188, 181, 165) : north ? j == 1 ? C(52, 54, 56) : C(226, 168, 36) : j == 0 ? Ochre : Tar, age); var foot = old ? Shade(j == 0 ? C(158, 134, 82) : C(92, 90, 86), age) : col;
                k.Panel(P(t1, -.27f, 0), P(t1, -.12f, .36f), P(t0, -.12f, .36f), P(t0, -.27f, 0), foot); k.Panel(P(t1, -.12f, .36f), P(t1, -.08f, .82f), P(t0, -.08f, .82f), P(t0, -.12f, .36f), col); k.Panel(P(t1, -.08f, .82f), P(t1, .08f, .82f), P(t0, .08f, .82f), P(t0, -.08f, .82f), col);
                k.Panel(P(t0, .27f, 0), P(t0, .12f, .36f), P(t1, .12f, .36f), P(t1, .27f, 0), foot); k.Panel(P(t0, .12f, .36f), P(t0, .08f, .82f), P(t1, .08f, .82f), P(t1, .12f, .36f), col);
                if (north && j == 1) continue; float e = j == 0 ? t0 : t1; float g = j == 0 ? 1 : -1; k.Panel(P(e, -.27f * -g, 0), P(e, -.12f * -g, .36f), P(e, .12f * -g, .36f), P(e, .27f * -g, 0), col); k.Panel(P(e, -.12f * -g, .36f), P(e, -.08f * -g, .82f), P(e, .08f * -g, .82f), P(e, .12f * -g, .36f), col);
            }
        }

        static readonly Color32 Cement = C(196, 202, 210);

        /// The finished piece of the flyover: a box beam on the piers with ribbed wings over both carriageways. It ends in mid-air where work stopped.
        void Deck(RoadEdge e)
        {
            RoadMath.Sample(e, 0, out var z0, out var way); RoadMath.Sample(e, e.length, out var z1, out _); if (z1.z < z0.z || z0.x > 2600) return; bool On(float z) => z >= DeckFrom && z <= DeckEnd || z >= SpanFrom && z <= SpanTo; if (!(z1.z >= DeckFrom && z0.z <= DeckEnd || z1.z >= SpanFrom && z0.z <= SpanTo)) return;
            int n = Mathf.Max(2, Mathf.CeilToInt(e.length / 3)); var mid = new Vector3[n + 1]; var raw = new float[n + 1]; var ps = new Vector3[n + 1]; var rs = new Vector3[n + 1]; float hw = e.width * .5f;
            for (int i = 0; i <= n; i++) { Frame(e, e.length * i / n, out ps[i], out rs[i]); raw[i] = Strip(ps[i], rs[i], hw, e.index); }
            var win = new List<float>(); var calm = new float[n + 1]; for (int i = 0; i <= n; i++) { win.Clear(); for (int k = Mathf.Max(0, i - 7); k <= Mathf.Min(n, i + 7); k++) if (raw[k] > 1 && raw[k] < 13.5f) win.Add(raw[k]); win.Sort(); calm[i] = win.Count > 0 ? win[win.Count / 2] : 4; }
            for (int i = 0; i <= n; i++) { float sum = 0; int c = 0; for (int k = Mathf.Max(0, i - 6); k <= Mathf.Min(n, i + 6); k++) { sum += calm[k]; c++; } mid[i] = L(ps[i] + rs[i] * (hw + sum / c * .5f)); }
            var con = d.Far(Mat.Concrete); var under = Shade(Cement, .82f); Vector2[] cut = { new(0, Beam), new(2.5f, Beam), new(3.2f, Beam + 1.35f), new(7.9f, Beam + 1.85f), new(7.9f, Beam + 3.05f), new(7.6f, Beam + 3.05f), new(7.6f, Beam + 2.1f), new(0, Beam + 2.15f) };
            bool In(int i) => On(ps[i].z); Vector3 At(int i, int side, Vector2 q) => mid[i] + rs[i].normalized * (q.x * side) + Vector3.up * q.y;
            for (int i = 1; i <= n; i++)
            {
                if (!In(i) || !In(i - 1)) continue; var f = (mid[i] - mid[i - 1]).normalized; if (ps[i - 1].z >= SpanFrom && ps[i - 1].z < SpanFrom + 3.2f && (i < 2 || !In(i - 2))) Girder(mid[i - 1], f, rs[i - 1].normalized);
                foreach (int side in new[] { -1, 1 })
                {
                    for (int k = 0; k + 1 < cut.Length; k++) { Vector3 a = At(i - 1, side, cut[k]), b = At(i, side, cut[k]), c = At(i, side, cut[k + 1]), g = At(i - 1, side, cut[k + 1]); var col = k < 3 ? under : Cement; if (side < 0) con.Panel(g, a, b, c, col); else con.Panel(b, a, g, c, col); }
                    Vector3 u = At(i, side, new Vector2(2.75f, Beam + .5f)), v = At(i, side, new Vector2(3.25f, Beam + 1.4f)), w = At(i, side, new Vector2(7.7f, Beam + 1.86f)), x = At(i, side, new Vector2(7.7f, Beam + 1.62f)); foreach (float o in new[] { -.13f, .13f }) { var s = f * o; if (o < 0) con.Panel(u + s, v + s, w + s, x + s, Cement); else con.Panel(x + s, w + s, v + s, u + s, Cement); con.Panel(x + s, w + s, v + s, u + s, Cement); }
                    { var s = f * .13f; con.Panel(u - s, x - s, x + s, u + s, under); con.Panel(u + s, x + s, x - s, u - s, under); }
                    if (!In(Mathf.Max(0, i - 2)) && (ps[i].z < DeckFrom + 12 || ps[i].z > SpanFrom && ps[i].z < SpanFrom + 12) || i < n && !In(i + 1)) { int q = i < n && !In(i + 1) ? i : i - 1; for (int k = 0; k + 1 < cut.Length; k++) { var o = cut[0] + Vector2.up * .9f; var o2 = o + Vector2.right * .3f; Vector3 A = At(q, side, o), B = At(q, side, cut[k]), C2 = At(q, side, cut[k + 1]), D = At(q, side, o2); con.Panel(B, C2, D, A, Cement); con.Panel(A, D, C2, B, Cement); } }
                }
            }
        }

        /// Launching girder on the open end of the Kompally deck: two blue lattice beams reaching out to the next pier, with a yellow trolley on top.
        void Girder(Vector3 end, Vector3 f, Vector3 r)
        {
            var m = d.Far(Mat.Paint); var blue = C(30, 78, 164); var deep = C(24, 60, 132); var gold = C(214, 150, 34); const float Lo = Beam + 3.3f, Hi = Lo + 4.1f; Vector3 P(float along, float across, float y) => end + f * along + r * across + Vector3.up * y;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 3.3f; for (int i = 0; i < 26; i++) { float a = -36 + i * 3, b = a + 3, ta = Hi - Mathf.Clamp01((-24 - a) / 12) * 1.5f, tb = Hi - Mathf.Clamp01((-24 - b) / 12) * 1.5f; Strut(m, P(a, x, Lo), P(b, x, Lo), .5f, blue); Strut(m, P(a, x, ta), P(b, x, tb), .45f, blue); Strut(m, P(a, x, Lo), P(a, x, ta), .24f, deep); if (a < 21) { Strut(m, P(a, x, Lo), P(a + 1.5f, x, (ta + tb) * .5f), .22f, blue); Strut(m, P(a + 1.5f, x, (ta + tb) * .5f), P(b, x, Lo), .22f, blue); } else { m.Panel(P(a, x, Lo), P(a, x, ta), P(b, x, tb), P(b, x, Lo), blue); m.Panel(P(b, x, Lo), P(b, x, tb), P(a, x, ta), P(a, x, Lo), blue); } var n = d.Near(Mat.Metal); Strut(n, P(a, x + s * .5f, ta + .2f), P(a, x + s * .5f, ta + 1.2f), .05f, C(150, 160, 176)); Strut(n, P(a, x + s * .5f, ta + 1.2f), P(b, x + s * .5f, tb + 1.2f), .05f, C(150, 160, 176)); }
                Strut(m, P(-36, x, Lo), P(-36, x, Hi + .6f), .6f, blue); // legs: on the pier ahead, on the end of the deck and further back
                foreach (var (a, foot) in new[] { (-26f, Beam), (3f, Beam + 2.1f), (30f, Beam + 2.1f) }) { Strut(m, P(a - .9f, x, foot), P(a - .9f, x, Lo), .5f, blue); Strut(m, P(a + .9f, x, foot), P(a + .9f, x, Lo), .5f, blue); Strut(m, P(a - 2.6f, x, Lo), P(a, x, foot + .3f), .26f, deep); Strut(m, P(a + 2.6f, x, Lo), P(a, x, foot + .3f), .26f, deep); }
            }
            foreach (float a in new[] { -36f, -26, -12, 3, 18, 30, 41 }) { m.Box(P(a, 0, Lo - .5f), r, f, 8.4f, .5f, .7f, deep); if (a > -30) m.Box(P(a, 0, Hi - .2f), r, f, 7, .3f, .4f, blue); } m.Box(P(-26, 0, Beam + .9f), r, f, 11, .16f, 3.4f, deep); foreach (int s in new[] { -1, 1 }) Strut(d.Near(Mat.Metal), P(-26 - 1.7f, s * 5.4f, Beam + 1.9f), P(-26 + 1.7f, s * 5.4f, Beam + 1.9f), .06f, C(150, 160, 176));
            m.Box(P(12, 0, Hi + .3f), r, f, 8.6f, .8f, 1.1f, gold); m.Box(P(16, 0, Hi + .3f), r, f, 8.6f, .8f, 1.1f, gold); foreach (int s in new[] { -1, 1 }) m.Box(P(14, s * 3.3f, Hi + .25f), r, f, 1.1f, .7f, 6, gold); m.Box(P(14, 0, Hi + 1.1f), r, f, 3.4f, 1.4f, 3, gold); m.Box(P(14.6f, 2.6f, Hi + 1.1f), r, f, 1.2f, 1.1f, 1.6f, C(196, 134, 26));
        }

        /// The way down from the Suchitra flyover: a wall of ribbed concrete panels with a crash barrier on top, on a strip of bare earth.
        void Ramp(Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float ha, float hb, float za, float zb, uint seed)
        {
            float Up(float z) => Mathf.Lerp(Beam + 1.9f, .5f, Mathf.InverseLerp(RampFrom, RampTo - 6, z)); float ya = Up(za), yb = Up(zb), back = Mathf.Clamp(Mathf.Min(ha, hb) - 1.3f, .1f, 1.5f); var q = new Rng(seed); var con = d.Far(Mat.Concrete); Vector3 A = a + ra * back, B = b + rb * back, up = Vector3.up;
            d.Far(Mat.Ground).Panel(b + up * .03f, B + up * .03f, A + up * .03f, a + up * .03f, White);
            // panels of two sizes, staggered
            float split = ((seed & 1) == 0 ? .42f : .66f); void Slab(float l0, float l1) { var c = Shade(C(232, 234, 238), q.Range(.86f, 1.06f)); Vector3 e = (B - A).normalized * .025f; d.Far(Mat.Iron).Panel(B - e + up * (yb * l0 + .025f), B - e + up * (yb * l1 - .025f), A + e + up * (ya * l1 - .025f), A + e + up * (ya * l0 + .025f), c, za); }
            con.Panel(B + rb * .03f, B + rb * .03f + up * yb, A + ra * .03f + up * ya, A + ra * .03f, C(84, 84, 84)); { int rows = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(ya, yb) / 1.9f)); float at = 0; for (int k = 0; k < rows; k++) { float to = k == rows - 1 ? 1 : (k + split + .5f) / (rows + .6f); Slab(at, to); at = to; } }
            var top = Shade(Cement, q.Range(.86f, 1.02f)); Vector3 Q(Vector3 p, Vector3 r, float y, float w, float h) => p + r * w + up * (y + h); void Strip3(float w0, float h0, float w1, float h1) => con.Panel(Q(B, rb, yb, w0, h0), Q(B, rb, yb, w1, h1), Q(A, ra, ya, w1, h1), Q(A, ra, ya, w0, h0), top);
            Strip3(0, -.08f, -.12f, -.08f); Strip3(-.12f, -.08f, -.12f, .38f); Strip3(-.12f, .38f, -.02f, 1.12f); Strip3(-.02f, 1.12f, .2f, 1.12f); con.Panel(Q(A, ra, ya, .2f, 0), Q(A, ra, ya, .2f, 1.12f), Q(B, rb, yb, .2f, 1.12f), Q(B, rb, yb, .2f, 0), top);
            con.Panel(Q(B, rb, yb, .2f, .02f), B + rb * (hb - back) + up * (yb + .02f), A + ra * (ha - back) + up * (ya + .02f), Q(A, ra, ya, .2f, .02f), Grey);
            foreach (var (o, r, y, h, edge) in new[] { (A, ra, ya, ha, za - RampFrom < 3), (B, rb, yb, hb, RampTo - zb < 3) }) if (edge) { con.Panel(o, o + up * (y + 1), o + r * (h - back) + up * (y + 1), o + r * (h - back), Cement); con.Panel(o + r * (h - back), o + r * (h - back) + up * (y + 1), o + up * (y + 1), o, Cement); }
            if (back > .7f && q.Next() < .3f) d.Put(q.Next() < .6f ? Prop.Weed : Prop.Cement, Vector3.Lerp(a, b, .5f) + O + ra * (back * q.Range(.35f, .8f)), q.Range(0, 360), q.Range(.5f, 1));
        }

        /// A bridge pier with its cross-head. Some are still waiting for theirs, with the bars sticking out.
        void Pier(Vector3 at, Vector3 dir, Vector3 r, float room, int number, bool headless, bool second)
        {
            var q = new Rng(Geo.Hash("pier" + number)); float W = Mathf.Min(2.9f, room - 1.3f), D = 2, H = headless ? 5.1f : 6.3f; if (W < 1.1f) return; var x = L(at); var con = d.Far(Mat.Paint); var grey = second ? C(216, 214, 206) : C(200, 197, 188);
            con.Box(x, r, dir, W + .3f, .35f, D + .3f, Grey); con.Box(x, r, dir, W - .4f, H, D, grey); con.Box(x, r, dir, W, H - .01f, D - .4f, grey);
            Vector3 A = at - r * W * .5f - dir * D * .5f, B = at + r * W * .5f - dir * D * .5f, E = at + r * W * .5f + dir * D * .5f, F = at - r * W * .5f + dir * D * .5f; void Wall2(Vector3 u, Vector3 v) { u = L(u); v = L(v); var up = Vector3.up * 4; d.solid.Panel(u, u + up, v + up, v, White); d.solid.Panel(v, v + up, u + up, u, White); } Wall2(A, B); Wall2(B, E); Wall2(E, F); Wall2(F, A);
            if (!headless)
            {
                float w1 = W * .5f + .1f, w2 = second ? 5.9f : 4.7f, y0 = H - .02f, y1 = H + 1.15f, y2 = H + 1.75f, z = 1.15f; Vector3 P(float a, float y, float b) => x + r * a + Vector3.up * y + dir * b;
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
            int bars = c switch { '0' => 0b1110111, '1' => 0b0100100, '2' => 0b1011101, '3' => 0b1101101, '4' => 0b0101110, '5' => 0b1101011, '6' => 0b1111011, '7' => 0b0100101, '8' => 0b1111111, '9' => 0b1101111, 'P' => 0b0011111, 'F' => 0b0011011, _ => 0b0001000 }; const float w = .16f, h = .30f, t = .04f; var up = Vector3.up;
            void Bar(float x, float y, float sx, float sy) { var a = o + side * x + up * y; m.Panel(a, a + up * sy, a + side * sx + up * sy, a + side * sx, C(20, 20, 20)); }
            if ((bars & 1) != 0) Bar(0, h - t, w, t); if ((bars & 2) != 0) Bar(0, h * .5f, t, h * .5f); if ((bars & 4) != 0) Bar(w - t, h * .5f, t, h * .5f); if ((bars & 8) != 0) Bar(0, h * .5f - t * .5f, w, t); if ((bars & 16) != 0) Bar(0, 0, t, h * .5f); if ((bars & 32) != 0) Bar(w - t, 0, t, h * .5f); if ((bars & 64) != 0) Bar(0, 0, w, t);
        }
        /// Yellow notice on two posts, facing the traffic.
        void Notice(Vector3 at, Vector3 dir)
        {
            var n = -dir; var side = new Vector3(-n.z, 0, n.x); var x = L(at); var met = d.Near(Mat.Metal); foreach (int s in new[] { -1, 1 }) met.Box(x + side * s * .8f, side, n, .06f, 2.0f, .06f, C(210, 208, 200)); met.Box(x + Vector3.up * 1.46f, side, n, 2.1f, .56f, .05f, C(228, 172, 26), true); met.Box(x - n * .036f + Vector3.up * 1.45f, side, n, 2.12f, .58f, .02f, C(138, 138, 132), true); foreach (float r in new[] { 1.56f, 1.88f }) met.Box(x - n * .06f + Vector3.up * r, side, n, 1.9f, .04f, .03f, C(170, 168, 160)); /* bare sheet and two rails behind */ Letter(x + n * .035f + Vector3.up * 1.49f, side, 2.0f, .5f, 3); d.posts.Add((at, .5f, 2));
        }
    }
}
