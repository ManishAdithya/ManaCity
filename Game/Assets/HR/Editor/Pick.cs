using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HR.Core;
using HR.World;
using UnityEngine;

namespace HR.EditorTools
{
    /// Answers "what is that thing?": PICK="x,y,z,yaw,pitch;…" with y above the ground, and every surface along that line of sight is listed.
    public static class Pick
    {
        public static void Run()
        {
            TileBuilder.Measure(Library.Get); TileBuilder.ReadStrays(Path.Combine(Application.streamingAssetsPath, "World", "strays.txt")); var w = WorldData.Load(); var ix = new CityIndex(w); float S = w.tileSize;
            foreach (var one in Environment.GetEnvironmentVariable("PICK").Split(';'))
            {
                var n = Array.ConvertAll(one.Split(','), t => float.Parse(t, CultureInfo.InvariantCulture)); var from = new Vector3(n[0], Relief.Ground(n[0], n[2]) + n[1], n[2]); var dir = Quaternion.Euler(n[4], n[3], 0) * Vector3.forward; var keys = new HashSet<(int, int)>(); for (float s = 0; s < 260; s += 10) { var p = from + dir * s; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) keys.Add((Mathf.FloorToInt(p.x / S) + i, Mathf.FloorToInt(p.z / S) + j)); }
                var hits = new List<(float, string)>();
                foreach (var (i, j) in keys)
                {
                    TileData d; try { d = TileBuilder.Build(ix, i, j); } catch (System.Exception) { continue; } for (int m = 0; m < (int)Mat.Count; m++) for (int k = 0; k < 2; k++)
                    {
                        foreach (var b in (k == 0 ? d.farCut[m] : d.nearCut[m]) ?? new MeshBuf[] { k == 0 ? d.far[m] : d.near[m] }) if (b != null) for (int t = 0; t < b.t.Count; t += 3)
                        {
                            Vector3 A = b.v[b.t[t]] + d.origin, B = b.v[b.t[t + 1]] + d.origin, C = b.v[b.t[t + 2]] + d.origin, e1 = B - A, e2 = C - A, h = Vector3.Cross(dir, e2); float a = Vector3.Dot(e1, h); if (Mathf.Abs(a) < 1e-7f) continue; var q = from - A; float u = Vector3.Dot(q, h) / a; if (u < 0 || u > 1) continue; var r = Vector3.Cross(q, e1); float v = Vector3.Dot(dir, r) / a; if (v < 0 || u + v > 1) continue; float s = Vector3.Dot(e2, r) / a; if (s < .1f || s > 260) continue;
                            hits.Add((s, $"{s:F1} m {(Mat)m} {(k == 0 ? "far" : "near")} tile {i}_{j} colour {b.c[b.t[t]]} {A} {B} {C} ground {Relief.Ground(A.x, A.z):F1}"));
                        }
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1)); File.AppendAllText(Path.Combine(Application.dataPath, "../../Builds/pick.txt"), $"PICK {one}\n" + string.Join("\n", hits.ConvertAll(q => q.Item2)) + "\n");
            }
        }
    }
}
