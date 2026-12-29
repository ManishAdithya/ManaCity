using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Flyovers, road bridges over the railway, underpasses and railway bridges. Shapes and colours of the flyovers at Moosapet and R K Puram, the railway bridge at Alwal
    /// and the railway bridges at Balanagar and Lothkunta are after open street photographs; the others are built the usual way and are estimates.
    sealed partial class TileBuilder
    {
        const float Under = 1.5f; // from the road surface to the underside of the beams
        void Overpasses(float S)
        {
            bool Mine(Vector3 p) => p.x >= O.x && p.x < O.x + S && p.z >= O.z && p.z < O.z + S; bool Close(Relief.Run r) { foreach (var p in r.line) if (p.x > O.x - 1300 && p.x < O.x + S + 1300 && p.z > O.z - 1300 && p.z < O.z + S + 1300) return true; return false; }
            foreach (var r in Relief.Decks) if (Close(r)) Flyover(r, Mine); foreach (var r in Relief.Cuts) if (Close(r)) Cutting(r, Mine); foreach (var r in Relief.Banks) if (Close(r)) Approach(r, Mine);
            foreach (var b in Relief.RailBridges) { var p = new Vector3(b.x, 0, b.z); if (Mine(p)) Gauges(p); }
        }

        static float Rise(Relief.Run r, float s) => r.Along(s);
        /// A flyover from ramp to ramp, or the bridge between two banks.
        void Flyover(Relief.Run run, System.Func<Vector3, bool> mine)
        {
            var e = run.edge; bool fly = run.height > 0, pink = e.name.StartsWith("R K Puram"), moosa = e.name.StartsWith("Moosapet"), high = e.cls == "trunk" && !moosa, alwal = e.name.Contains("Karimnagar"); float hw = e.width * .5f, l = e.length; int n = Mathf.Max(2, Mathf.RoundToInt(l / 2)); float step = l / n; float walk = fly ? .3f : alwal ? 1.1f : .25f, rim = hw + walk + .3f;
            Color32 post = moosa ? C(182, 96, 74) : pink ? C(224, 186, 176) : C(206, 204, 198), rail = moosa ? C(196, 192, 182) : pink ? C(226, 216, 200) : alwal ? C(226, 226, 222) : C(200, 200, 196), stripeA = moosa || high ? C(206, 168, 44) : C(214, 214, 208), stripeB = C(34, 34, 36), body = C(172, 168, 160);
            var road = d.Far(Mat.Road); var con = d.Far(Mat.Concrete); var paint = d.Far(Mat.Paint); var ux = new Vector4(e.oneway ? e.lanes : e.lanes * 2, e.oneway ? 1 : 0, 0, 0); var col = new Color32((byte)(e.Major ? 255 : 0), 255, 0, Age(e, e.line[0])); float lift = Lift(e), nextLamp = 0;
            for (int i = 0; i < n; i++)
            {
                float s0 = i * step, s1 = s0 + step; RoadMath.Sample(e, (s0 + s1) * .5f, out var m, out var f); if (!mine(m)) continue; d.upper = true; Frame(e, s0, out var p0, out var r0); Frame(e, s1, out var p1, out var r1); Vector3 a = L(p0), b = L(p1); var len = Vector3.Distance(a, b); var fwd = (b - a) / len; var side = RoadMath.Right(fwd); float h0 = Rise(run, s0), h1 = Rise(run, s1);
                // surface
                int k = road.Add(a - r0 * hw + Vector3.up * lift, Vector3.up, new Vector4(0, s0, e.width, l), ux, col); road.Add(a + r0 * hw + Vector3.up * lift, Vector3.up, new Vector4(e.width, s0, e.width, l), ux, col); road.Add(b - r1 * hw + Vector3.up * lift, Vector3.up, new Vector4(0, s1, e.width, l), ux, col); road.Add(b + r1 * hw + Vector3.up * lift, Vector3.up, new Vector4(e.width, s1, e.width, l), ux, col); road.t.Add(k); road.t.Add(k + 2); road.t.Add(k + 3); road.t.Add(k); road.t.Add(k + 3); road.t.Add(k + 1);
                if (fly && i > 0 && i % 14 == 0) d.Near(Mat.Paint).Panel(a - r0 * hw + Vector3.up * (lift + .004f), a - r0 * hw + fwd * .09f + Vector3.up * (lift + .004f), a + r0 * hw + fwd * .09f + Vector3.up * (lift + .004f), a + r0 * hw + Vector3.up * (lift + .004f), Black);
                foreach (int j in new[] { -1, 1 })
                {
                    Vector3 q0 = a + r0 * j * hw, q1 = b + r1 * j * hw, o0 = a + r0 * j * rim, o1 = b + r1 * j * rim, sd = side * j, c = (q0 + q1) * .5f; void Face(MeshBuf t, Vector3 x0, Vector3 y0, Vector3 y1, Vector3 x1, Color32 cc) { if (j < 0) t.Panel(x1, y1, y0, x0, cc); else t.Panel(x0, y0, y1, x1, cc); }
                    // kerb and footpath
                    float kh = .2f; var stripe = ((int)(s0 / 2) & 1) == 0 ? stripeA : stripeB; var u = Vector3.up; if (j < 0) d.Far(Mat.Kerb).Panel(q0, q0 + u * kh, q1 + u * kh, q1, stripe); else d.Far(Mat.Kerb).Panel(q1, q1 + u * kh, q0 + u * kh, q0, stripe);
                    { Vector3 w0 = q0 + u * kh, w1 = q1 + u * kh, w2 = o1 + u * kh, w3 = o0 + u * kh; var t = d.Far(pink ? Mat.Paver : Mat.Concrete); if (j > 0) t.Panel(w0, w1, w2, w3, pink ? C(206, 120, 104) : Grey); else t.Panel(w1, w0, w3, w2, pink ? C(206, 120, 104) : Grey); }
                    // railing, except at the foot of a ramp where a road joins from the side
                    bool joins = false; if (fly && Mathf.Max(h0, h1) < 1.2f) for (int q = 0; q <= 2 && !joins; q++) { var x = Vector3.Lerp(p0 + r0 * j * hw, p1 + r1 * j * hw, q * .5f); joins = ix.RoadGap(new Vector2(x.x, x.z), -1, false, false) < .9f; }
                    Vector3 g0 = o0 - sd * .16f, g1 = o1 - sd * .16f, gm = (g0 + g1) * .5f; float y = kh; bool mural = moosa && Mathf.Min(h0, h1) < 3.6f; if (joins) { } else if (!fly && high) { for (int q = 0; q < 2; q++) paint.Box(g0 + fwd * (q + .5f) * len * .5f, fwd, sd, len * .5f, 1.15f, .3f, q == 0 ? C(210, 210, 206) : C(30, 30, 32)); }
                    else if (mural) { paint.Box(gm + u * y, fwd, sd, len, 1.25f, .2f, C(142, 52, 48)); if (Geo.Hash("mural" + i + j) % 3 == 0) d.Near(Mat.Paint).Panel(gm - sd * .11f + fwd * .5f * j + u * (y + .3f), gm - sd * .11f + fwd * .5f * j + u * (y + 1), gm - sd * .11f - fwd * .5f * j + u * (y + 1), gm - sd * .11f - fwd * .5f * j + u * (y + .3f), C(214, 200, 190)); }
                    else { paint.Box(g0 + fwd * .15f + u * y, fwd, sd, .24f, 1.06f, .26f, post); foreach (float t in new[] { .22f, .52f, .82f }) paint.Box(gm + u * (y + t), fwd, sd, len, .16f, .1f, rail, true); if (alwal) { d.Near(Mat.Metal).Box(g0 + u * y + sd * .1f, fwd, sd, .06f, 2.3f, .06f, C(120, 122, 122)); for (int q = 0; q < 9; q++) d.Near(Mat.Metal).Box(g0 + fwd * (q + .5f) * len / 9 + u * (y + 1) + sd * .1f, fwd, sd, .02f, 1.3f, .02f, C(126, 128, 128)); foreach (float t in new[] { 1.05f, 1.7f, 2.28f }) d.Near(Mat.Metal).Box(gm + u * (y + t) + sd * .1f, fwd, sd, len, .03f, .03f, C(126, 128, 128)); } }
                    // edge beam, underside, or the wall of the ramp
                    bool wall = fly && Mathf.Max(h0, h1) < 4.8f; Face(con, o0 - u * .55f, o0 + u * kh, o1 + u * kh, o1 - u * .55f, body);
                    if (wall) { Vector3 z0 = o0 - sd * .06f, z1 = o1 - sd * .06f, f0 = new Vector3(z0.x, 0, z0.z), f1 = new Vector3(z1.x, 0, z1.z); var c2 = ((int)(s0 / 6) & 1) == 0 ? body : Shade(body, .94f); void Q(Vector3 A, Vector3 B, float ha, float hb) => d.Far(Mat.Block).Quad(A, A + u * Relief.Storey, B + u * Relief.Storey, B, new Vector4(s0, 0), new Vector4(s0, ha), new Vector4(s1, hb), new Vector4(s1, 0), default, c2); if (j < 0) Q(f1, f0, h1, h0); else Q(f0, f1, h0, h1); if (Mathf.Max(h0, h1) > .2f && !joins) { d.solid.Panel(f0, f0 + u * 3, f1 + u * 3, f1, White); d.solid.Panel(f1, f1 + u * 3, f0 + u * 3, f0, White); } }
                    else { Vector3 v0 = a + r0 * j * hw * .56f - u * .8f, v1 = b + r1 * j * hw * .56f - u * .8f, w0 = a + r0 * j * hw * .5f - u * Under, w1 = b + r1 * j * hw * .5f - u * Under; Face(con, v0, o0 - u * .55f, o1 - u * .55f, v1, Shade(body, .72f)); Face(con, w0, v0, v1, w1, Shade(body, .86f)); if (j > 0) con.Panel(w1, w1 - r1 * hw, w0 - r0 * hw, w0, Shade(body, .6f)); }
                    // colliders of the upper storey
                    float wide = s0 < e.trimA || s1 > l - e.trimB ? .6f : .1f; Vector3 k0 = q0 + sd * wide, k1 = q1 + sd * wide; // room to swing in from the road before it if (!joins) { d.solid.Panel(k0, k0 + u * 1.3f, k1 + u * 1.3f, k1, White); d.solid.Panel(k1, k1 + u * 1.3f, k0 + u * 1.3f, k0, White); }
                }
                // where the ramp's walls end the deck stands on piers
                if (fly && (h0 < 4.8f && h1 >= 4.8f || h0 >= 4.8f && h1 < 4.8f)) { Vector3 c0 = new Vector3(b.x, 0, b.z), x = r1 * rim; var u = Vector3.up; bool front = h1 >= 4.8f; Vector3 p = front ? c0 - x : c0 + x, q = front ? c0 + x : c0 - x; void W(Vector3 A, Vector3 B) => d.Far(Mat.Block).Quad(A, A + u * (Relief.Storey - .3f), B + u * (Relief.Storey - .3f), B, new Vector4(0, 0), new Vector4(0, 4.5f), new Vector4(rim * 2, 4.5f), new Vector4(rim * 2, 0), default, Shade(body, .9f)); W(q, p); d.solid.Panel(p, p + u * 3, q + u * 3, q, White); d.solid.Panel(q, q + u * 3, p + u * 3, p, White); }
                if (fly && i % 14 == 7 && Mathf.Min(h0, h1) > 5) Pier(e, m, f, hw, body); if (fly || alwal) { if (s0 >= nextLamp) nextLamp = s0; int gap = 14; if (i % gap == 5) { int j = (i / gap & 1) == 0 && !e.oneway ? 1 : -1; var q = m + RoadMath.Right(f) * j * (rim - .55f); q.y = Relief.Storey + .2f; d.Put(Prop.Lamp, q, Yaw(-RoadMath.Right(f) * j)); } }
            }
        }
        /// One round column with a cap across it, moved a little along the deck when a road is in the way.
        void Pier(RoadEdge e, Vector3 m, Vector3 f, float hw, Color32 body)
        {
            foreach (float off in new[] { 0f, 4, -4, 8, -8, 11, -11 })
            {
                var p = m + f * off; p.y = 0; if (ix.RoadGap(new Vector2(p.x, p.z), e.index, true, false) < 1.3f) continue; var r = RoadMath.Right(f); var q = L(p); var con = d.Far(Mat.Concrete); float top = Relief.Storey - Under; const int N = 14; for (int i = 0; i < N; i++) { float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N; Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)); int k = con.Add(q + d0 * .85f, d0, new Vector4(a0, 0), default, body); con.Add(q + d0 * .85f + Vector3.up * top, d0, new Vector4(a0, 5), default, body); con.Add(q + d1 * .85f + Vector3.up * top, d1, new Vector4(a1, 5), default, body); con.Add(q + d1 * .85f, d1, new Vector4(a1, 0), default, body); con.t.Add(k); con.t.Add(k + 1); con.t.Add(k + 2); con.t.Add(k); con.t.Add(k + 2); con.t.Add(k + 3); }
                con.Box(q + Vector3.up * (top - .95f), r, f, hw * 1.25f, 1, 1.7f, Shade(body, .92f), true); var foot = d.Far(Mat.Paint); for (int i = 0; i < 3; i++) foot.Drum(q + Vector3.up * i * .4f, .87f, .4f, 14, i % 2 == 0 ? C(206, 168, 44) : C(34, 34, 36)); d.posts.Add((p, .9f, 5)); taken.Add(new Vector3(p.x, p.z, 1.6f)); return;
            }
        }

        /// Railings along the bank that carries a road up to its bridge.
        void Approach(Relief.Run run, System.Func<Vector3, bool> mine)
        {
            float hw = run.half - 2.5f; for (int k = 1; k < run.line.Length; k++)
            {
                Vector3 a = run.line[k - 1], b = run.line[k]; float len = Vector3.Distance(a, b); if (len < .1f) continue; var f = (b - a) / len; var r = RoadMath.Right(f); int n = Mathf.Max(1, Mathf.RoundToInt(len / 2)); for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / n), q = Vector3.Lerp(a, b, (i + 1f) / n), m = (p + q) * .5f; float s = run.dist[k - 1] + len * (i + .5f) / n; if (!mine(m) || run.Along(s) < 1.4f || s > run.from - 1 && s < run.to + 1) continue;
                    foreach (int j in new[] { -1, 1 }) { var c = m + r * j * (hw + .75f); if (ix.RoadGap(new Vector2(c.x, c.z)) < .45f) continue; Vector3 A = L(p + r * j * (hw + .75f)), B = L(q + r * j * (hw + .75f)); var t = d.Far(Mat.Paint); var w = C(222, 222, 216); t.Box(A, f, r, .2f, .9f, .2f, w); foreach (float y in new[] { .36f, .72f }) t.Box((A + B) * .5f + Vector3.up * y, f, r, len / n, .14f, .08f, w, true); d.solid.Panel(A, A + Vector3.up, B + Vector3.up, B, White); d.solid.Panel(B, B + Vector3.up, A + Vector3.up, A, White); }
                    if (rng.Next() < .5f) { int j = rng.Next() < .5f ? -1 : 1; var t = m + r * j * (hw + rng.Range(3, 14)); if (Free(t, 1.6f, 1.6f)) { if (rng.Next() < .35f) Tree(t, rng.Range(.7f, 1.2f)); else d.Put(rng.Next() < .5f ? Prop.Shrub : Prop.Weed, t, rng.Range(0, 360), rng.Range(.8f, 2)); } }
                }
            }
        }

        /// Walls and floor of a cutting: the ramp of an underpass, or the old ground level under a road bridge. All heights are final here.
        void Cutting(Relief.Run run, System.Func<Vector3, bool> mine)
        {
            bool dive = run.height < 0; var mk = d.Mark(); var con = d.Far(Mat.Concrete); var stone = C(150, 142, 128); var grey = C(168, 164, 156); float half = run.half; RoadEdge lane = null; if (!dive && run.roads != null) foreach (var q in run.roads) lane = q;
            for (int k = 1; k < run.line.Length; k++)
            {
                Vector3 a = run.line[k - 1], b = run.line[k]; float len = Vector3.Distance(a, b); if (len < .1f) continue; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f)); Vector3 ra = Side(run, k - 1), rb = Side(run, k); var f = (b - a) / len;
                for (int i = 0; i < n; i++)
                {
                    float t0 = (float)i / n, t1 = (i + 1f) / n; Vector3 p = Vector3.Lerp(a, b, t0), q = Vector3.Lerp(a, b, t1); if (!mine((p + q) * .5f)) continue; Vector3 r0 = Vector3.Lerp(ra, rb, t0), r1 = Vector3.Lerp(ra, rb, t1); float s0 = run.dist[k - 1] + len * t0, s1 = run.dist[k - 1] + len * t1; float d0 = run.Along(s0), d1 = run.Along(s1);
                    float Floor(Vector3 v, float d) => Relief.Natural(v.x, v.z) + d; Vector3 At(Vector3 v, float y) => new Vector3(v.x - O.x, y, v.z - O.z);
                    if (!dive) { Vector3 x0 = p - r0 * half, x1 = p + r0 * half, y0 = q - r1 * half, y1 = q + r1 * half; float low = lane == null ? .015f : .07f; d.Far(Mat.Ground).Panel(At(x0, Floor(x0, d0) - low), At(y0, Floor(y0, d1) - low), At(y1, Floor(y1, d1) - low), At(x1, Floor(x1, d0) - low), C(150, 136, 122)); }
                    foreach (int j in new[] { -1, 1 })
                    {
                        Vector3 g0 = p + r0 * j * half, g1 = q + r1 * j * half, o0 = p + r0 * j * (half + .05f), o1 = q + r1 * j * (half + .05f); float f0 = Floor(g0, d0), f1 = Floor(g1, d1), t2 = Relief.Ground(o0.x, o0.z), t3 = Relief.Ground(o1.x, o1.z), deep = Mathf.Max(t2 - f0, t3 - f1); bool open = !dive && Mathf.Min(ix.RoadGap(new Vector2(g0.x, g0.z), -1, false), ix.RoadGap(new Vector2(g1.x, g1.z), -1, false)) < .3f; // another road meets the edge: the wall stays below it
                        if (dive || lane != null) { float w = dive ? half - .9f : lane.width * .5f; Vector3 i0 = p + r0 * j * w, i1 = q + r1 * j * w; float e0 = Floor(i0, d0) + .1f, e1 = Floor(i1, d1) + .1f; if (j > 0) { con.Panel(At(i0, e0), At(i1, e1), At(g1, f1 + .1f), At(g0, f0 + .1f), grey); con.Panel(At(i1, e1 - .12f), At(i1, e1), At(i0, e0), At(i0, e0 - .12f), grey); } else { con.Panel(At(i1, e1), At(i0, e0), At(g0, f0 + .1f), At(g1, f1 + .1f), grey); con.Panel(At(i0, e0 - .12f), At(i0, e0), At(i1, e1), At(i1, e1 - .12f), grey); } }
                        if (deep < .12f) { if (!open) { Vector3 e0 = p + r0 * j * (half + 1.05f), e1 = q + r1 * j * (half + 1.05f); if (j > 0) con.Panel(At(g0, f0 + .1f), At(g1, f1 + .1f), At(e1, Relief.Ground(e1.x, e1.z) + .02f), At(e0, Relief.Ground(e0.x, e0.z) + .02f), Grey); else con.Panel(At(g1, f1 + .1f), At(g0, f0 + .1f), At(e0, Relief.Ground(e0.x, e0.z) + .02f), At(e1, Relief.Ground(e1.x, e1.z) + .02f), Grey); } continue; } var m = d.Far(dive ? Mat.Concrete : Mat.Block); var c = dive ? grey : stone; float up = open ? -.04f : deep > .5f && dive ? .85f : .25f; Vector4 U(float u, float v) => new Vector4(u, v); if (j < 0) m.Quad(At(g0, f0 - .05f), At(g0, t2 + up), At(g1, t3 + up), At(g1, f1 - .05f), U(s0, 0), U(s0, t2 - f0 + up), U(s1, t3 - f1 + up), U(s1, 0), default, c); else m.Quad(At(g1, f1 - .05f), At(g1, t3 + up), At(g0, t2 + up), At(g0, f0 - .05f), U(s1, 0), U(s1, t3 - f1 + up), U(s0, t2 - f0 + up), U(s0, 0), default, c);
                        if (open) continue;
                        // coping wide enough to cover the edge of the ground, and the back of the parapet
                        Vector3 h0 = p + r0 * j * (half + 1.05f), h1 = q + r1 * j * (half + 1.05f), b0 = p + r0 * j * (half + .22f), b1 = q + r1 * j * (half + .22f); float z0 = Relief.Ground(h0.x, h0.z), z1 = Relief.Ground(h1.x, h1.z); var cap = dive && deep > .5f && ((int)(s0 / 1.5f) & 1) == 0 ? C(206, 168, 44) : dive && deep > .5f ? C(40, 40, 42) : c; var pt = dive ? d.Far(Mat.Paint) : m;
                        if (j > 0) { pt.Panel(At(g0, t2 + up), At(g1, t3 + up), At(b1, t3 + up), At(b0, t2 + up), cap); m.Panel(At(b0, t2), At(b0, t2 + up), At(b1, t3 + up), At(b1, t3), c); con.Panel(At(b0, t2 + .04f), At(b1, t3 + .04f), At(h1, z1 + .02f), At(h0, z0 + .02f), Grey); } else { pt.Panel(At(g1, t3 + up), At(g0, t2 + up), At(b0, t2 + up), At(b1, t3 + up), cap); m.Panel(At(b1, t3), At(b1, t3 + up), At(b0, t2 + up), At(b0, t2), c); con.Panel(At(b1, t3 + .04f), At(b0, t2 + .04f), At(h0, z0 + .02f), At(h1, z1 + .02f), Grey); }
                        if (deep > .35f) { Vector3 w0 = L(p + r0 * j * (half - .05f)), w1 = L(q + r1 * j * (half - .05f)), v = Vector3.up * 3; d.solid.Panel(w0, w0 + v, w1 + v, w1, White); d.solid.Panel(w1, w1 + v, w0 + v, w0, White); }
                    }
                }
            }
            d.Stand(mk, Lifting.Done);
        }
        /// Mitred side of a run's line at one of its corners.
        static Vector3 Side(Relief.Run r, int k) { var a = k > 0 ? (r.line[k] - r.line[k - 1]).normalized : (r.line[1] - r.line[0]).normalized; var b = k < r.line.Length - 1 ? (r.line[k + 1] - r.line[k]).normalized : a; var m = (a + b).normalized; return RoadMath.Right(m) / Mathf.Max(.6f, Vector3.Dot(m, a)); }

        /// Riveted plate girders carrying one track over a road. The railway lifts them, so y = 0 is the level of the track bed.
        void RailSpan(Vector3 a, Vector3 b, Vector3 f, Vector3 s, float bank)
        {
            var m = d.Far(Mat.Metal); var c = (a + b) * .5f; float len = Vector3.Distance(a, b) + .04f; var steel = C(92, 104, 112); foreach (int j in new[] { -1, 1 }) { m.Box(c + s * j * 1.75f - Vector3.up * .78f, f, s, len, 1.35f, .06f, steel, true); m.Box(c + s * j * 1.75f + Vector3.up * .55f, f, s, len, .05f, .42f, steel, true); m.Box(c + s * j * 1.75f - Vector3.up * .8f, f, s, len, .05f, .42f, steel, true); for (float t = -len * .5f + .3f; t < len * .5f; t += 1.1f) m.Box(c + f * t + s * j * 1.86f - Vector3.up * .76f, f, s, .08f, 1.3f, .14f, Shade(steel, .9f)); }
            m.Box(c - Vector3.up * .5f, f, s, len, .12f, 3.4f, Shade(steel, .7f), true); for (float t = -len * .5f + .3f; t < len * .5f; t += .65f) d.Near(Mat.Paint).Box(c + f * t + Vector3.up * .12f, s, f, 2.6f, .2f, .24f, C(74, 60, 50));
        }
        /// Stone walls along the bank, and across it where the bridge begins. Heights here are final.
        void RailBank(Vector3 a, Vector3 b, Vector3 f, Vector3 s, float bank, ref float run)
        {
            var mk = d.Mark(); var m = d.Far(Mat.Block); var stone = C(142, 132, 118); Vector3 At(Vector3 v, float y) => new Vector3(v.x - O.x, y, v.z - O.z); float Top(Vector3 v) => Relief.Rails(v.x, v.z) + .2f; float Foot(Vector3 v) => Relief.Ground(v.x, v.z) - .1f; const float W = 2.7f;
            foreach (int j in new[] { -1, 1 })
            {
                Vector3 p = a + s * j * W, q = b + s * j * W; float tp = Top(p), tq = Top(q), fp = Foot(p), fq = Foot(q); if (j > 0) (p, q, tp, tq, fp, fq) = (q, p, tq, tp, fq, fp); m.Quad(At(q, fq), At(q, tq), At(p, tp), At(p, fp), new Vector4(run, 0), new Vector4(run, tq - fq), new Vector4(run + 6, tp - fp), new Vector4(run + 6, 0), default, stone);
                var i0 = a + s * j * 1.6f; var i1 = b + s * j * 1.6f; Vector3 o0 = a + s * j * W, o1 = b + s * j * W; if (j > 0) d.Far(Mat.Ground).Panel(At(i0, Top(i0) - .02f), At(i1, Top(i1) - .02f), At(o1, Top(o1)), At(o0, Top(o0)), stone); else d.Far(Mat.Ground).Panel(At(i1, Top(i1) - .02f), At(i0, Top(i0) - .02f), At(o0, Top(o0)), At(o1, Top(o1)), stone);
                if (bank > .5f) { Vector3 u = L(o0), v = L(o1), up = Vector3.up * 3; d.solid.Panel(u, u + up, v + up, v, White); d.solid.Panel(v, v + up, u + up, u, White); }
            }
            foreach (bool first in new[] { true, false })
            {   // abutment
                var e = first ? a : b; var o = first ? -f : f; var x = e + o * 1.5f; if (ix.RoadGap(new Vector2(x.x, x.z), -1, false) > 2.2f || bank < 2) continue; Vector3 p = e - s * W, q = e + s * W; if (first) (p, q) = (q, p); m.Quad(At(q, Foot(q) - 3), At(q, Top(q) + .5f), At(p, Top(p) + .5f), At(p, Foot(p) - 3), new Vector4(0, 0), new Vector4(0, bank + 3), new Vector4(2 * W, bank + 3), new Vector4(2 * W, 0), default, C(168, 160, 146)); Vector3 u = L(p), v = L(q), up = Vector3.up * 3; d.solid.Panel(u, u + up, v + up, v, White); d.solid.Panel(v, v + up, u + up, u, White);
            }
            d.Stand(mk, Lifting.Done);
        }

        /// Striped height gauges across the road on both sides of a railway bridge.
        void Gauges(Vector3 at)
        {
            var near = ix.Nearest(at, 14); if (near == null || near.width < 6 || near.level > 0) return; RoadMath.Sample(near, Along(near, at), out var c, out var f); var r = RoadMath.Right(f); foreach (var b in Relief.RailBridges) if ((b.x - at.x) * (b.x - at.x) + (b.z - at.z) * (b.z - at.z) < 400 && (b.x < at.x || b.x == at.x && b.z < at.z)) return; // once for the tracks side by side
            foreach (int j in new[] { -1, 1 })
            {
                var p = c + f * j * 19; p.y = 0; float lo = -30, hi = 30; for (float t = near.width * .5f; t < 14; t += .5f) { var q = p + r * t; if (hi > 29 && ix.RoadGap(new Vector2(q.x, q.z), -1, false) > .7f) hi = t; q = p - r * t; if (lo < -29 && ix.RoadGap(new Vector2(q.x, q.z), -1, false) > .7f) lo = -t; } if (hi > 29 || lo < -29) continue;
                var m = d.Far(Mat.Metal); var steel = C(150, 152, 154); foreach (float t in new[] { lo, hi }) { var q = p + r * t; foreach (int u in new[] { -1, 1 }) foreach (int v in new[] { -1, 1 }) m.Box(L(q) + r * u * .22f + f * v * .22f, r, f, .08f, 5.5f, .08f, steel); for (int k = 0; k < 9; k++) m.Box(L(q) + Vector3.up * k * .6f, r, f, .5f, .05f, .5f, steel, true); d.posts.Add((q, .35f, 5)); taken.Add(new Vector3(q.x, q.z, 1)); }
                float w = (hi - lo) / 22; for (int k = 0; k < 22; k++) d.Far(Mat.Paint).Box(L(p) + r * (lo + w * (k + .5f)) + Vector3.up * 4.75f, r, f, w, .42f, .3f, k % 2 == 0 ? C(30, 30, 32) : C(222, 222, 218), true);
            }
        }
        static float Along(RoadEdge e, Vector3 p) { float best = 1e9f, s = 0; for (int k = 1; k < e.line.Length; k++) { Vector3 a = e.line[k - 1], b = e.line[k] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, b) / Mathf.Max(1e-4f, b.sqrMagnitude)), g = (a + b * t - p).sqrMagnitude; if (g < best) { best = g; s = Mathf.Lerp(e.dist[k - 1], e.dist[k], t); } } return s; }
    }
}
