using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.World
{
    /// Growable mesh data that worker threads can fill. Unity meshes are only made in Upload.
    sealed class MeshBuf
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector4> uv = new List<Vector4>(), uv1 = new List<Vector4>();
        public readonly List<Color32> c = new List<Color32>();
        public readonly List<int> t = new List<int>();

        public int Add(Vector3 p, Vector3 nn, Vector4 a, Vector4 b, Color32 col) { v.Add(p); n.Add(nn); uv.Add(a); uv1.Add(b); c.Add(col); return v.Count - 1; }

        /// Corners as seen from the front: bottom-left, top-left, top-right, bottom-right.
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud, Vector4 x, Color32 col)
        {
            var nn = Vector3.Cross(b - a, d - a).normalized; int i = Add(a, nn, ua, x, col); Add(b, nn, ub, x, col); Add(cc, nn, uc, x, col); Add(d, nn, ud, x, col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// Quad with UVs in metres.
        public void Panel(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color32 col, float u0 = 0, float v0 = 0)
        {
            float w = Vector3.Distance(a, d), h = Vector3.Distance(a, b);
            Quad(a, b, cc, d, new Vector4(u0, v0), new Vector4(u0, v0 + h), new Vector4(u0 + w, v0 + h), new Vector4(u0 + w, v0), default, col);
        }

        /// Box standing on base centre, x along right, z along fwd.
        public void Box(Vector3 basePos, Vector3 right, Vector3 fwd, float sx, float sy, float sz, Color32 col, bool bottom = false)
        {
            Vector3 r = right * sx * .5f, f = fwd * sz * .5f, u = Vector3.up * sy;
            Vector3 a = basePos - r - f, b = basePos + r - f, cc = basePos + r + f, d = basePos - r + f;
            Panel(a, a + u, b + u, b, col); Panel(b, b + u, cc + u, cc, col); Panel(cc, cc + u, d + u, d, col); Panel(d, d + u, a + u, a, col);
            Panel(a + u, d + u, cc + u, b + u, col); if (bottom) Panel(d, a, b, cc, col);
        }

        /// Upright cylinder without a bottom.
        public void Drum(Vector3 p, float r, float h, int seg, Color32 col)
        {
            int start = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float u = a * r;
                Add(p + d * r, d, new Vector4(u, 0), default, col); Add(p + d * r + Vector3.up * h, d, new Vector4(u, h), default, col);
                if (i < seg) { int k = start + i * 2; t.Add(k); t.Add(k + 1); t.Add(k + 3); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
            }
            int top = Add(p + Vector3.up * (h + r * .22f), Vector3.up, default, default, col), ring = v.Count;
            for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2 / seg; Add(p + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), Vector3.up, new Vector4(Mathf.Cos(a) * r, Mathf.Sin(a) * r), default, col); if (i < seg) { t.Add(top); t.Add(ring + i + 1); t.Add(ring + i); } }
        }

        /// Flat polygon (counter-clockwise from above), ear clipped, facing up.
        public void Poly(IList<Vector2> p, float y, Color32 col, Vector4 x = default)
        {
            var idx = new List<int>(p.Count); for (int i = 0; i < p.Count; i++) idx.Add(i);
            int b = v.Count; foreach (var q in p) Add(new Vector3(q.x, y, q.y), Vector3.up, new Vector4(q.x, q.y), x, col);
            for (int guard = 0; idx.Count > 2 && guard < 4000; guard++)
            {
                bool cut = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i + idx.Count - 1) % idx.Count], i1 = idx[i], i2 = idx[(i + 1) % idx.Count];
                    if (Geo.Cross(p[i0], p[i1], p[i2]) <= 1e-6f && idx.Count > 3) continue;
                    bool ear = true; foreach (int k in idx) if (k != i0 && k != i1 && k != i2 && Geo.InTri(p[k], p[i0], p[i1], p[i2])) { ear = false; break; }
                    if (!ear) continue;
                    t.Add(b + i0); t.Add(b + i2); t.Add(b + i1); idx.RemoveAt(i); cut = true; break;
                }
                if (!cut) { t.Add(b + idx[0]); t.Add(b + idx[2]); t.Add(b + idx[1]); idx.RemoveAt(1); }
            }
        }

        /// Deals the triangles out to an n x n grid of cells over an S metre tile, so cameras and shadow maps can skip the rest.
        public MeshBuf[] Split(int n, float S)
        {
            var r = new MeshBuf[n * n]; var map = new int[v.Count]; var owner = new int[v.Count]; for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            for (int i = 0; i < t.Count; i += 3)
            {   // a quad's vertices are its own, so almost nothing is stored twice
                var c = v[t[i]]; int k = Mathf.Clamp((int)(c.x / S * n), 0, n - 1) + n * Mathf.Clamp((int)(c.z / S * n), 0, n - 1); if (owner[t[i]] >= 0) k = owner[t[i]]; else if (owner[t[i + 1]] >= 0) k = owner[t[i + 1]]; else if (owner[t[i + 2]] >= 0) k = owner[t[i + 2]]; var b = r[k] ??= new MeshBuf();
                for (int q = 0; q < 3; q++) { int o = t[i + q]; if (owner[o] != k) { bool first = owner[o] < 0; int at = b.Add(v[o], n_(o), uv[o], uv1[o], this.c[o]); if (first) { owner[o] = k; map[o] = at; } b.t.Add(at); } else b.t.Add(map[o]); }
            }
            return r;
        }
        Vector3 n_(int i) => this.n[i];

        public Mesh Upload(string name)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, uv1); m.SetColors(c); m.SetTriangles(t, 0, true); m.UploadMeshData(false); return m;
        }
    }

    static class Geo
    {
        public static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        public static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => Cross(a, b, p) >= 0 && Cross(b, c, p) >= 0 && Cross(c, a, p) >= 0;
        public static bool Inside(Vector2 p, IList<Vector2> poly)
        {
            bool r = false; for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++) if (poly[i].y > p.y != poly[j].y > p.y && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) r = !r; return r;
        }
        public static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); return Vector2.Distance(p, a + d * t); }
        public static List<Vector2> Hull(List<Vector2> p)
        {
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y)); var h = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++) { int s = h.Count; foreach (var q in p) { while (h.Count >= s + 2 && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); } h.RemoveAt(h.Count - 1); p.Reverse(); }
            return h;
        }
        public static Vector3 V3(Vector2 p, float y = 0) => new Vector3(p.x, y, p.y);
        public static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h; }
    }

    struct Rng
    {
        uint s; public Rng(uint seed) { s = seed * 2654435761u + 1013904223u; if (s == 0) s = 1; }
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
        public float Range(float a, float b) => a + (b - a) * Next();
        public int Int(int n) => Mathf.Min(n - 1, (int)(Next() * n));
        public T Pick<T>(T[] a) => a[Int(a.Length)];
    }
}
