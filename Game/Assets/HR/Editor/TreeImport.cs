using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HR.EditorTools
{
    /// Every leaf card of a tree gets its own centre in the second UV set (w = 1), so that the foliage shader can fold single cards away with distance instead of exchanging the whole crown.
    public sealed class TreeImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;
        void OnPostprocessModel(GameObject root)
        {
            var name = System.IO.Path.GetFileName(assetPath); if (!name.StartsWith("tree_")) return;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) if (mf.name.Contains("_leaves") || mf.sharedMesh.name.Contains("_leaves")) Centres(mf.sharedMesh, name);
        }
        static void Centres(Mesh mesh, string name)
        {
            var v = mesh.vertices; var up = new int[v.Length]; for (int i = 0; i < up.Length; i++) up[i] = i; int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            for (int s = 0; s < mesh.subMeshCount; s++) { var t = mesh.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { up[Top(t[i])] = Top(t[i + 1]); up[Top(t[i + 1])] = Top(t[i + 2]); } }
            var sum = new Dictionary<int, Vector4>(); for (int i = 0; i < v.Length; i++) { int k = Top(i); sum.TryGetValue(k, out var a); sum[k] = a + new Vector4(v[i].x, v[i].y, v[i].z, 1); }
            var uv = new List<Vector4>(v.Length); for (int i = 0; i < v.Length; i++) { var a = sum[Top(i)]; uv.Add(new Vector4(a.x / a.w, a.y / a.w, a.z / a.w, 1)); }
            mesh.SetUVs(1, uv); if (sum.Count * 6 != v.Length) Debug.LogWarning($"{name}: {sum.Count} leaf cards from {v.Length} vertices");
        }
    }
}
