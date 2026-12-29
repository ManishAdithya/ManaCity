using System.IO;
using System.Text;
using HR.Core;
using UnityEngine;

namespace HR.EditorTools
{
    /// Lists every raised road, bank, cutting and railway bridge with its steepest slope: bash tools/unity.sh relief. Report in Builds/relief.txt.
    public static class ReliefCheck
    {
        public static void Run()
        {
            var w = WorldData.Load(); var s = new StringBuilder(); float worst = 0; string where = "";
            void Walk(string what, Relief.Run r, float y) { float top = 0, was = float.NaN; int side = 0; for (float d = 0; d <= r.Length; d += 2) { int k = 1; while (k < r.dist.Length - 1 && r.dist[k] < d) k++; var p = Vector3.Lerp(r.line[k - 1], r.line[k], Mathf.InverseLerp(r.dist[k - 1], r.dist[k], d)); p.y = y; float h = Relief.Lift(p).y; if (d > 0) top = Mathf.Max(top, Mathf.Abs(h - was) / 2); was = h; side++; } var a = r.line[0]; var m = r.line[r.line.Length / 2]; s.AppendLine($"{what} {r.edge?.name} {r.Length:F0} m from {a.x:F0},{a.z:F0} by {m.x:F0},{m.z:F0} half {r.half:F1} height {r.height:F1} ramps {r.ramp:F0} {r.ramp2:F0} steepest {top * 100:F1}%"); }
            foreach (var r in Relief.Decks) Walk("deck", r, Relief.Storey); foreach (var r in Relief.Banks) Walk("bank", r, 0); foreach (var r in Relief.Cuts) Walk("cut", r, 0); foreach (var b in Relief.RailBridges) s.AppendLine($"rail bridge {b.x:F0},{b.z:F0} reach {b.reach:F0} height {b.height:F1} natural {Relief.Natural(b.x, b.z):F1}");
            foreach (var e in w.edges) for (float d = 2; d < e.length - 2; d += 6) { RoadMath.Sample(e, d, out var p, out var f); float g = Mathf.Abs(Relief.Grade(p, f)); if (g > .15f) s.AppendLine($"steep {g * 100:F0}% {e.cls} {e.index} {e.name} at {p.x:F0},{p.z:F0}"); if (g > worst) { worst = g; where = $"{e.cls} {e.name} {p}"; } }
            // both ends of every deck meet the ground
            foreach (var r in Relief.Decks) foreach (var n in new[] { r.line[0], r.line[r.line.Length - 1] }) { float a = Relief.Lift(n).y, b = Relief.Lift(n + Vector3.up * Relief.Storey).y; if (Mathf.Abs(a - b) > .02f) s.AppendLine($"STEP of {b - a:F2} m at {n.x:F0},{n.z:F0} {r.edge.name}"); }
            int humps = 0; foreach (var e in w.edges) if (e.hump >= 0) { humps++; RoadMath.Sample(e, e.hump - 9, out var p, out var f); s.AppendLine($"hump {e.cls} {e.index} {p.x:F1},1.5,{p.z:F1},{Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg:F0} wide {e.width:F1} {e.name}"); } s.AppendLine($"{humps} speed breakers");
            s.AppendLine($"steepest road {worst * 100:F1}% {where}; bans {w.bans.Length}, tanks {w.towers.Length}, gates {w.gates.Length}"); File.WriteAllText(Path.Combine(Application.dataPath, "../../Builds/relief.txt"), s.ToString()); Debug.Log(s);
        }
    }
}
