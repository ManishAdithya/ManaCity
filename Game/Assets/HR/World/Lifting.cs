using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Tiles are built on a flat plane. The last step sets them on the real ground (Relief): long pieces are cut up so that they can follow it,
    /// every corner is raised, and what lies in a cutting is taken away. Houses take up the slope in their ground floor and stand level above it.
    static class Lifting
    {
        /// Keep: this belongs inside a cutting and follows its floor. Rail: follows the railway. Done: the heights are final already.
        public const float Keep = 1e9f, Rail = 2e9f, Done = 3e9f; const float Level = 3.2f, Grid = 4, Around = 40, High = 50; // above High, and no part of a house, lies on a flyover
        public struct Part { public int kind, mat, from, to; public float at; } // kind 0 far, 1 near, 2 props, 3 solid

        sealed class Field
        {   // the ground of one tile on a 4 m grid: reading it is much cheaper than working it out, and neighbouring tiles agree
            readonly float x0, z0; readonly int n; readonly float[] h; readonly bool rough;
            public Field(Vector3 o, float S) { x0 = o.x - Around; z0 = o.z - Around; n = Mathf.RoundToInt((S + 2 * Around) / Grid) + 1; h = new float[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) h[j * n + i] = Relief.Natural(x0 + i * Grid, z0 + j * Grid); for (int j = 0; j <= 6 && !rough; j++) for (int i = 0; i <= 6; i++) rough |= Relief.Rough(x0 + i * (n - 1) * Grid / 6, z0 + j * (n - 1) * Grid / 6); Uneven = rough; }
            public readonly bool Uneven;
            public float At(float x, float z) { float u = (x - x0) / Grid, v = (z - z0) / Grid; int i = (int)u, j = (int)v; if (rough || u < 0 || v < 0 || i >= n - 1 || j >= n - 1) return Relief.Ground(x, z); u -= i; v -= j; int k = j * n + i; return (h[k] * (1 - u) + h[k + 1] * u) * (1 - v) + (h[k + n] * (1 - u) + h[k + n + 1] * u) * v; }
        }

        public static void Apply(TileData d, float S)
        {
            var f = new Field(d.origin, S); var parts = d.stands; for (int m = 0; m < (int)Mat.Count; m++) { One(d.far[m], (Mat)m, d.origin, f, parts, 0); One(d.near[m], (Mat)m, d.origin, f, parts, 1); }
            if (f.Uneven) { One(d.solid, Mat.Count, d.origin, f, parts, 3, true); d.posts.RemoveAll(q => q.p.y < 30 && Relief.Cut(q.p.x, q.p.z, out _) != null); }
            for (int i = 0; i < d.props.Length; i++)
            {
                var l = d.props[i]; if (l == null) continue; bool wheels = WorldStreamer.Parked((Prop)i) || (Prop)i is Prop.Fruit or Prop.Snacks or Prop.Cart; var at = new float[l.Count]; Array.Fill(at, float.NaN); foreach (var q in parts) if (q.kind == 2 && q.mat == i) for (int k = q.from; k < q.to; k++) if (at[k] != Done) at[k] = q.at; int keep = 0;
                for (int k = 0; k < l.Count; k++)
                {
                    var m = l[k]; float x = m.m03, y = m.m13, z = m.m23, a = at[k]; if (float.IsNaN(a) && y < 30 && f.Uneven && (Relief.Cut(x, z, out _) != null || wheels && Slope(x, z))) continue; m.m13 = Height(f, x, y, z, a);
                    if (wheels && y < 30) { var p = new Vector3(x, 0, z); var r = Relief.Tilt(p, Quaternion.identity); if (r != Quaternion.identity) { var t = new Vector3(m.m03, m.m13, m.m23); m.m03 = m.m13 = m.m23 = 0; m = Matrix4x4.Rotate(r) * m; m.m03 = t.x; m.m13 = t.y; m.m23 = t.z; } }
                    l[keep++] = m;
                }
                l.RemoveRange(keep, l.Count - keep);
            }
            for (int i = 0; i < d.walls.Count; i++) { var w = d.walls[i]; w.top += f.At((w.a.x + w.b.x) * .5f, (w.a.y + w.b.y) * .5f) - .3f; d.walls[i] = w; }
        }

        /// Too steep or too close to a cutting for something on wheels to stand there.
        public static bool Slope(float x, float z) { if (!Relief.Rough(x, z)) return false; float lo = 1e9f, hi = -1e9f; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, u = x + Mathf.Cos(a) * 2.4f, v = z + Mathf.Sin(a) * 2.4f; if (Relief.Cut(u, v, out _) != null) return true; float g = Relief.Ground(u, v); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); } return hi - lo > .62f; }

        static float Height(Field f, float x, float y, float z, float at)
        {
            if (y > High && !(at < 1e8f)) return at == Done ? y : Relief.Lift(new Vector3(x, y, z)).y; if (float.IsNaN(at)) return f.At(x, z) + y;
            if (at == Done) return y; if (at == Keep) return Relief.Lift(new Vector3(x, y, z)).y; if (at == Rail) return Relief.Rails(x, z) + y;
            float t = Mathf.Clamp01(y / Level); t = t * t * (3 - 2 * t); return (t >= 1 ? at : Mathf.Lerp(f.At(x, z), at, t)) + y;
        }

        static void One(MeshBuf b, Mat mat, Vector3 o, Field f, List<Part> parts, int kind, bool flat = false)
        {
            if (b == null || b.t.Count == 0) return; int m = (int)mat; var at = new List<float>(b.v.Count); for (int i = 0; i < b.v.Count; i++) at.Add(float.NaN); foreach (var q in parts) if (q.kind == kind && (q.mat == m || kind == 3)) for (int i = q.from; i < q.to; i++) if (at[i] != Done) at[i] = q.at;
            // cut up
            var old = b.t.ToArray(); b.t.Clear(); var mid = new Dictionary<long, int>(); var todo = new Stack<(int a, int b, int c, int deep)>(); var v = b.v;
            for (int i = 0; i < old.Length; i += 3)
            {
                todo.Push((old[i], old[i + 1], old[i + 2], 0)); while (todo.Count > 0)
                {
                    var (p, q, r, deep) = todo.Pop(); Vector3 A = v[p], B = v[q], C = v[r]; float ab = Flat(A, B), bc = Flat(B, C), ca = Flat(C, A), most = Mathf.Max(ab, Mathf.Max(bc, ca)), kindAt = at[p]; float cx = (A.x + B.x + C.x) / 3 + o.x, cz = (A.z + B.z + C.z) / 3 + o.z; bool house = kindAt < 1e8f, up = Mathf.Abs(b.n[p].y) > .5f; float low = Mathf.Min(A.y, Mathf.Min(B.y, C.y)), limit = 1e9f; bool gone = false;
                    if (!flat && !house && low < 30 && Mathf.Max(A.y, Mathf.Max(B.y, C.y)) > High) { b.t.Add(p); b.t.Add(q); b.t.Add(r); continue; } // from the ground up to a deck: a corner in between would belong to neither
                    if (!flat && kindAt != Done) { bool rough = f.Uneven && Relief.Rough(cx, cz) || kindAt == Rail; if (low > High && !house) limit = 4; else if (low < 2.6f && !house) limit = up ? rough ? 3.2f : 8.5f : rough ? 3.2f : 24; else if (house && up && low < .3f) limit = 8.5f; }
                    if (f.Uneven && low < 30 && !(kindAt >= Keep)) { if (Relief.Cut(cx, cz, out _, most + .5f) != null) { limit = Mathf.Min(limit, 1.1f); if (most <= limit * 1.01f) gone = Relief.Cut(cx, cz, out _) != null; } }
                    if (gone) continue; if (most <= limit * 1.01f || deep > 16) { b.t.Add(p); b.t.Add(q); b.t.Add(r); continue; }
                    if (ab >= most) { int k = Half(b, at, mid, p, q); todo.Push((p, k, r, deep + 1)); todo.Push((k, q, r, deep + 1)); } else if (bc >= most) { int k = Half(b, at, mid, q, r); todo.Push((p, q, k, deep + 1)); todo.Push((p, k, r, deep + 1)); } else { int k = Half(b, at, mid, r, p); todo.Push((p, q, k, deep + 1)); todo.Push((k, q, r, deep + 1)); }
                }
            }
            if (flat) return; for (int i = 0; i < v.Count; i++) { var p = v[i]; p.y = Height(f, p.x + o.x, p.y, p.z + o.z, at[i]); v[i] = p; }
        }
        static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
        static int Half(MeshBuf b, List<float> at, Dictionary<long, int> mid, int p, int q)
        {
            long k = p < q ? ((long)p << 32) | (uint)q : ((long)q << 32) | (uint)p; if (mid.TryGetValue(k, out int i)) return i; i = b.Add((b.v[p] + b.v[q]) * .5f, (b.n[p] + b.n[q]) * .5f, (b.uv[p] + b.uv[q]) * .5f, (b.uv1[p] + b.uv1[q]) * .5f, Color32.Lerp(b.c[p], b.c[q], .5f)); at.Add(at[p]); mid[k] = i; return i;
        }
    }

    sealed partial class TileBuilder
    {
        /// Draws a building and notes the level its upper floors keep. Nothing is built in the way of a cutting.
        void Stands(Building q)
        {
            for (int i = 0; i < q.pts.Length; i += 2) if (Relief.Rough(q.pts[i], q.pts[i + 1]) && Relief.Cut(q.pts[i], q.pts[i + 1], out _, .4f) != null) return;
            var m = d.Mark(); House(q); d.Stand(m, Relief.Ground(q.x, q.z));
        }
        static bool Dives(RoadEdge e) { foreach (var c in Relief.Cuts) if (c.roads != null && c.roads.Contains(e)) return true; return false; }
    }
}
