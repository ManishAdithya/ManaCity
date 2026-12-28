using System;
using System.Collections.Generic;
using UnityEngine;

namespace HR.World
{
    /// What the buildings around the rider hide. Every frame the nearby house walls are drawn into a ring of 1,024 directions, once per distance step,
    /// each keeping how high the walls reach up the sky. Anything farther away that stays below that line cannot be seen and is not sent to the graphics card.
    sealed class Skyline
    {
        public struct Wall { public Vector2 a, b; public float top; }
        const int N = 1024; static readonly float[] Far = { 10, 16, 24, 34, 48, 68, 96, 135, 190 }; static int Steps => Far.Length;
        readonly float[] ring = new float[N * 9]; readonly bool[] used = new bool[9]; float ex, ey, ez; public bool Ready; public int Walls;

        /// Angle around the rider as a number from 0 to 1,024, without trigonometry. Even along each side of a square, which is all that is needed.
        static float Turn(float x, float z) { float ax = Math.Abs(x), az = Math.Abs(z), s = ax + az; if (s < 1e-6f) return 0; float t = z / s; return (x < 0 ? 2 - t : z < 0 ? 4 + t : t) * (N / 4f); }

        public void Begin(Vector3 eye) { ex = eye.x; ey = eye.y; ez = eye.z; Array.Fill(ring, -1e9f); /* no wall that way: nothing is hidden, not even ground below the eye */ Array.Clear(used, 0, used.Length); Ready = true; Walls = 0; }

        public void Add(List<Wall> walls)
        {
            float reach = Far[Far.Length - 1];
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i]; float ax = w.a.x - ex, az = w.a.y - ez, bx = w.b.x - ex, bz = w.b.y - ez, up = w.top - ey; if (up < .5f || ax > reach && bx > reach || ax < -reach && bx < -reach || az > reach && bz > reach || az < -reach && bz < -reach) continue;
                if (ax * bz - az * bx >= 0) continue; // only the sides that face the rider, so a wall never hides what stands on its own house
                float t0 = Turn(ax, az), t1 = Turn(bx, bz), span = t1 - t0; if (span > N / 2) span -= N; else if (span < -N / 2) span += N; if (span < 0) { t0 = t1; span = -span; (ax, bx) = (bx, ax); (az, bz) = (bz, az); }
                int k0 = Mathf.CeilToInt(t0), k1 = Mathf.FloorToInt(t0 + span) - 1; if (k1 < k0) continue; Walls++;
                float dx = bx - ax, dz = bz - az, inv = 1 / span, da = Mathf.Sqrt(ax * ax + az * az), db = Mathf.Sqrt(bx * bx + bz * bz), cross = Math.Abs(ax * bz - az * bx), len = Mathf.Sqrt(dx * dx + dz * dz), near = cross / Mathf.Max(.01f, len); if (near > reach) continue;
                float most = Mathf.Max(da, db);
                for (int k = k0; k <= k1; k++)
                {   // distance to the wall in this direction: the ray through the middle of the bin meets the line a-b
                    float d; if (most < 24) d = most; else { Ray(k + .5f, out float rx, out float rz); float den = rx * dz - rz * dx; d = Math.Abs(den) < 1e-5f ? most : Mathf.Min(most, Math.Abs((ax * dz - az * dx) / den) * 1.03f); }
                    float slope = up / Mathf.Max(.3f, d); int b = k & (N - 1); for (int s = 0; s < Far.Length; s++) if (d <= Far[s]) { int o = s * N + b; if (slope > ring[o]) ring[o] = slope; used[s] = true; break; }
                }
            }
        }
        static void Ray(float k, out float x, out float z) { float t = k * (4f / N); if (t >= 4) t -= 4; if (t < 1) { z = t; x = 1 - t; } else if (t < 2) { z = 2 - t; x = 1 - t; } else if (t < 3) { z = 2 - t; x = t - 3; } else { z = t - 4; x = t - 3; } float l = 1 / Mathf.Sqrt(x * x + z * z); x *= l; z *= l; }

        /// Farther rings also know everything the nearer ones hide.
        public void Finish() { for (int s = 1; s < Far.Length; s++) { int o = s * N, p = o - N; for (int k = 0; k < N; k++) if (ring[p + k] > ring[o + k]) ring[o + k] = ring[p + k]; } }

        /// True when a round thing of this radius, reaching up to top, is completely behind buildings.
        public bool Hidden(float x, float z, float radius, float top)
        {
            float dx = x - ex, dz = z - ez, d = Mathf.Sqrt(dx * dx + dz * dz), near = d - radius; int s = -1; while (s + 1 < Far.Length && Far[s + 1] <= near) s++; if (s < 0) return false;
            float slope = (top - ey) / near, half = radius / d * (N / 4f) * 1.45f + 1.5f, c = Turn(dx, dz); int k0 = Mathf.FloorToInt(c - half), k1 = Mathf.CeilToInt(c + half), o = s * N; for (int k = k0; k <= k1; k++) if (ring[o + (k & (N - 1))] <= slope) return false; return true;
        }
        /// The same for an upright box.
        public bool Hidden(float x0, float z0, float x1, float z1, float top)
        {
            float nx = Mathf.Clamp(ex, x0, x1) - ex, nz = Mathf.Clamp(ez, z0, z1) - ez, near = Mathf.Sqrt(nx * nx + nz * nz); int s = -1; while (s + 1 < Far.Length && Far[s + 1] <= near) s++; if (s < 0) return false;
            float c = Turn((x0 + x1) * .5f - ex, (z0 + z1) * .5f - ez), lo = 0, hi = 0; for (int i = 0; i < 4; i++) { float t = Turn((i < 2 ? x0 : x1) - ex, ((i & 1) == 0 ? z0 : z1) - ez) - c; if (t > N / 2) t -= N; else if (t < -N / 2) t += N; if (t < lo) lo = t; if (t > hi) hi = t; }
            float slope = (top - ey) / near; int k0 = Mathf.FloorToInt(c + lo - 1), k1 = Mathf.CeilToInt(c + hi + 1), o = s * N; for (int k = k0; k <= k1; k++) if (ring[o + (k & (N - 1))] <= slope) return false; return true;
        }
    }
}
