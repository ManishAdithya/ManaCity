using System.IO;
using HR.Core;
using HR.World;
using UnityEngine;

namespace HR.EditorTools
{
    /// Writes the streets round Suchitra Junction for the website: every surface by material, on flat ground. bash tools/unity.sh web
    public static class WebExport
    {
        const float R = 150;
        public static void Run()
        {
            TileBuilder.Measure(Library.Get); TileBuilder.ReadStrays(Path.Combine(Application.streamingAssetsPath, "World", "strays.txt")); var w = WorldData.Load(); var ix = new CityIndex(w);
            const int M = (int)Mat.Count; var all = new MeshBuf[M]; for (int i = 0; i < M; i++) all[i] = new MeshBuf(); var props = new System.Text.StringBuilder();
            for (int x = -1; x <= 0; x++) for (int z = -1; z <= 0; z++)
            {
                var d = TileBuilder.Build(ix, x, z); for (int i = 0; i < M; i++) foreach (var cut in new[] { d.farCut[i], d.nearCut[i] }) if (cut != null) foreach (var b in cut) if (b != null) Take(b, all[i], d.origin);
                foreach (var (p, m, _) in d.batches) foreach (var q in m) { var at = q.GetColumn(3); if (at.x * at.x + at.z * at.z < R * R) props.Append(p).Append(' ').Append(at.x.ToString("F2")).Append(' ').Append((at.y - Relief.Ground(at.x, at.z)).ToString("F2")).Append(' ').Append(at.z.ToString("F2")).Append(' ').Append(q.rotation.eulerAngles.y.ToString("F0")).Append(' ').Append(q.lossyScale.y.ToString("F2")).Append('\n'); }
            }
            Directory.CreateDirectory("../Builds/web3/out"); using var o = new BinaryWriter(File.Create("../Builds/web3/out/suchitra.bin")); o.Write(M); int tris = 0;
            for (int i = 0; i < M; i++) { var b = all[i]; o.Write(((Mat)i).ToString()); o.Write(b.v.Count); o.Write(b.t.Count); tris += b.t.Count / 3; for (int k = 0; k < b.v.Count; k++) { V(o, b.v[k]); V(o, b.n[k]); V(o, b.uv[k]); V(o, b.uv1[k]); var c = b.c[k]; o.Write(c.r); o.Write(c.g); o.Write(c.b); o.Write(c.a); } foreach (int t in b.t) o.Write(t); }
            File.WriteAllText("../Builds/web3/out/suchitra-props.txt", props.ToString()); Debug.Log("HR WEB " + tris + " triangles");
        }
        static void V(BinaryWriter o, Vector3 v) { o.Write(v.x); o.Write(v.y); o.Write(v.z); }
        static void V(BinaryWriter o, Vector4 v) { o.Write(v.x); o.Write(v.y); o.Write(v.z); o.Write(v.w); }
        static void Take(MeshBuf a, MeshBuf to, Vector3 origin)
        {
            var map = new int[a.v.Count]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            for (int t = 0; t < a.t.Count; t += 3)
            {
                var c = (a.v[a.t[t]] + a.v[a.t[t + 1]] + a.v[a.t[t + 2]]) / 3 + origin; if (c.x * c.x + c.z * c.z > R * R) continue;
                for (int k = 0; k < 3; k++) { int i = a.t[t + k]; if (map[i] < 0) { var p = a.v[i] + origin; p.y -= Relief.Ground(p.x, p.z); map[i] = to.v.Count; to.v.Add(p); to.n.Add(a.n[i]); to.uv.Add(a.uv[i]); to.uv1.Add(i < a.uv1.Count ? a.uv1[i] : default); to.c.Add(a.c[i]); } to.t.Add(map[i]); }
            }
        }
    }
}
