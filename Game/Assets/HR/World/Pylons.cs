// High-tension lines as mapped in OpenStreetMap (ODbL): every point is a tower. Written by tools/pylons.mjs.
using HR.Core;
using UnityEngine;

namespace HR.World
{
    sealed partial class TileBuilder
    {
        static readonly (int kv, float[] at)[] Lines = {
            (132, new float[] { -3786, 2704, -3404, 2943, -3194, 3075, -2912, 3253, -2653, 3415, -2548, 3592, -2520, 3643, -2365, 3919, -2183, 4239, -2032, 4501, -1886, 4758, -1724, 5044, -1561, 5330, -1351, 5498, -1282, 5553, -1119, 5682, -952, 5814, -721, 5999, -495, 6180, -275, 6355, -61, 6527 }),
            (220, new float[] { -4929, 1605, -4609, 1827, -4350, 2005, -4006, 2238, -3667, 2470 }),
            (132, new float[] { -4939, 1924, -4653, 2047, -4485, 2186, -4267, 2363, -4186, 2419, -4089, 2449, -3897, 2574 }),
            (220, new float[] { -3189, 2918, -2966, 3059, -2735, 3205, -2490, 3362, -2195, 3542, -1937, 3712, -1676, 3869, -1447, 4014 }),
            (132, new float[] { -2054, 6685, -2284, 6459, -2523, 6225, -2730, 6018, -2932, 5817, -3182, 5573, -3399, 5359, -3625, 5138, -3836, 4925, -4031, 4728, -4217, 4545, -4425, 4340, -4624, 4049, -4832, 3737, -4854, 3672, -4905, 3366 }),
            (132, new float[] { -4847, 2746, -4680, 2734, -4506, 2718, -4282, 2695 }),
            (220, new float[] { 603, 6468, 409, 6238, 213, 5950, 17, 5674, -179, 5392, -408, 5068, -601, 4790, -786, 4526, -997, 4224, -1177, 3962, -1399, 3806, -1467, 3769, -1802, 3532, -2039, 3377, -2296, 3445, -2643, 3226, -3015, 2995, -3390, 2759, -3601, 2626 }),
            (132, new float[] { -4467, 2678, -4704, 2697 }),
            (132, new float[] { 5594, 927, 5329, 970, 5184, 992, 4863, 1043, 4664, 1074, 4546, 1113, 4362, 1120, 4147, 1119, 4014, 1107, 3692, 1122, 3460, 1169, 3077, 1250, 2797, 1310, 2591, 1352, 2258, 1423, 1951, 1488, 1662, 1547, 1386, 1608, 1153, 1657, 916, 1704, 603, 1773, 449, 1803, 164, 1870, -15, 2025, -127, 2125, -407, 2247, -647, 2352, -856, 2441, -1066, 2533, -1277, 2624, -1496, 2718, -1727, 2821, -1943, 2913, -2167, 3009, -2211, 3023, -2291, 3050, -2381, 3099, -2565, 3192, -2811, 3287, -3000, 3167, -3280, 2992, -3461, 2878, -3602, 2789, -3770, 2680 }),
            (220, new float[] { -1447, 4014, -1246, 4137, -1221, 4152, -1046, 4380, -811, 4688, -580, 4983, -358, 5280, -128, 5574, 113, 5886, 365, 6215, 564, 6475 }),
            (220, new float[] { -4851, 1396, -4618, 1554, -4230, 1818, -4086, 2025, -4063, 2059, -4059, 2065, -4026, 2113, -3924, 2264, -3623, 2455 }),
        };

        /// Where a tower really stands: the mapped point, or the middle of the divider next to it when the point falls on the carriageway.
        Vector3 Stand(float[] at, int i, out float room)
        {
            int n = at.Length / 2; var p = new Vector2(at[i * 2], at[i * 2 + 1]); int j = i + 1 < n ? i + 1 : i - 1; var u = new Vector2(at[j * 2] - p.x, at[j * 2 + 1] - p.y).normalized; var s = new Vector2(-u.y, u.x); room = ix.RoadGap(p); if (room > 2.4f) return new Vector3(p.x, 0, p.y);
            foreach (int side in new[] { -1, 1 }) { float a0 = -1; for (float t = 0; t <= 18; t += .25f) { float g = ix.RoadGap(p + s * (t * side)); if (g > .1f && a0 < 0) a0 = t; else if (g < 0 && a0 >= 0) { var q = p + s * ((a0 + t - .25f) * .5f * side); room = ix.RoadGap(q); return new Vector3(q.x, 0, q.y); } } }
            var best = p; float top = -99; for (float t = -14; t <= 14; t += .5f) { var q = p + s * t; float g = ix.RoadGap(q), k = Mathf.Min(g, 2.2f) - Mathf.Abs(t) * .06f; if (k > top) { top = k; best = q; room = g; } } return new Vector3(best.x, 0, best.y);
        }

        /// Lattice towers and their wires. A tile builds the towers inside it and the span from each to the next.
        void Pylons()
        {
            foreach (var (kv, at) in Lines) for (int i = 0; i < at.Length / 2; i++)
                {
                    var p = Stand(at, i, out float room); var g = new Vector3(at[i * 2], 0, at[i * 2 + 1]); if (g.x < O.x || g.x >= O.x + 256 || g.z < O.z || g.z >= O.z + 256) continue; bool last = i + 1 == at.Length / 2; var q = last ? p : Stand(at, i + 1, out _); var b = i > 0 ? Stand(at, i - 1, out _) : p; var u = (q - b).normalized; float k = kv > 200 ? 1.3f : 1;
                    if (room > .75f) Lattice(p, u, k, Mathf.Clamp(room - .2f, .6f, 2.3f)); if (last) continue; var u2 = i + 2 < at.Length / 2 ? (Stand(at, i + 2, out _) - p).normalized : (q - p).normalized; Vector3 r0 = new Vector3(u.z, 0, -u.x), r1 = new Vector3(u2.z, 0, -u2.x); var m = d.Far(Mat.Cable); float span = Vector3.Distance(p, q), sag = span * .022f;
                    for (int w = 0; w < 7; w++)
                    {
                        float x = w == 6 ? 0 : (w % 2 == 0 ? -1 : 1) * Arm(w / 2) * k, y = w == 6 ? 28.6f * k : (17 + w / 2 * 3.9f) * k - 1.45f, t = w == 6 ? .014f : .022f; Vector3 was = default; for (int s = 0; s <= 14; s++) { float e = s / 14f; var c = L(Vector3.Lerp(p + r0 * x, q + r1 * x, e)) + Vector3.up * (y - sag * (w == 6 ? 2.6f : 4) * e * (1 - e)); if (s > 0) { var up = Vector3.up * t; var sd = r0 * t; m.Panel(was - up, was + up, c + up, c - up, Black); m.Panel(was - sd, was + sd, c + sd, c - sd, Black); } was = c; }
                    }
                }
        }
        static float Arm(int k) => k == 1 ? 4.3f : 3.7f;

        void Lattice(Vector3 at, Vector3 u, float k, float half)
        {
            var m = d.Far(Mat.Metal); var steel = C(128, 132, 134); var r = new Vector3(u.z, 0, -u.x); var x = L(at); float[] ys = { 0, 3.4f, 6.4f, 9.2f, 11.8f, 14.2f, 16.4f, 18.4f, 20.3f, 22.2f, 24.1f, 25.8f }; float Half(float y) => y < 16.4f ? Mathf.Lerp(half, .62f, y / 16.4f) : Mathf.Lerp(.62f, .42f, (y - 16.4f) / 9.4f); Vector3 P(int a, float y) { float h = Half(y) * (y < 1 ? 1 : k); return x + r * (a is 0 or 3 ? -h : h) + u * (a < 2 ? -h : h) + Vector3.up * y * k; }
            for (int i = 0; i + 1 < ys.Length; i++) for (int a = 0; a < 4; a++) { int c = (a + 1) % 4; Strut(m, P(a, ys[i]), P(a, ys[i + 1]), .13f, steel); Strut(m, P(a, ys[i]), P(c, ys[i + 1]), .065f, steel); Strut(m, P(c, ys[i]), P(a, ys[i + 1]), .065f, steel); if (i > 0) Strut(m, P(a, ys[i]), P(c, ys[i]), .06f, steel); }
            var top = x + Vector3.up * 28.6f * k; for (int a = 0; a < 4; a++) { Strut(m, P(a, 25.8f), top, .08f, steel); d.Far(Mat.Kerb).Box(P(a, 0) - Vector3.up * .05f, r, u, .42f, .4f, .42f, C(150, 146, 138)); }
            for (int j = 0; j < 3; j++) foreach (int s in new[] { -1, 1 }) { float y = (17 + j * 3.9f) * k; var tip = x + r * (Arm(j) * k * s) + Vector3.up * y; int a = s < 0 ? 0 : 1, c = s < 0 ? 3 : 2; float y0 = 17 + j * 3.9f; Strut(m, P(a, y0), tip, .08f, steel); Strut(m, P(c, y0), tip, .08f, steel); Strut(m, P(a, y0 + 1.5f), tip, .06f, steel); Strut(m, P(c, y0 + 1.5f), tip, .06f, steel); Strut(d.Far(Mat.Metal), tip, tip + Vector3.down * 1.4f, .16f, C(74, 60, 54)); }
            d.posts.Add((at, half * 1.15f, 8));
        }
    }
}
