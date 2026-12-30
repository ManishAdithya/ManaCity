using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Finds, for every place in known.txt, the mapped building that houses it, or a free plot for one, and the spot of its gate on the road.
    /// Run from the editor (Editor/SitePlan.cs); the game only reads the result, sites.json.
    public static class Sites
    {
        /// Width and depth of a new block, and how far away a mapped building may stand, by kind. No size: nothing is built there, the place is only named on the maps.
        static readonly Dictionary<string, (float w, float d, float reach, float least, int floors)> Sizes = new()
        {
            ["police"] = (20, 11, 32, 120, 2), ["school"] = (34, 12, 48, 200, 3), ["college"] = (40, 14, 48, 260, 4), ["hospital"] = (24, 16, 34, 110, 4), ["shop"] = (24, 16, 26, 90, 2), ["food"] = (15, 11, 24, 60, 2),
            ["cinema"] = (28, 22, 34, 200, 3), ["hall"] = (30, 18, 40, 200, 2), ["market"] = (28, 14, 26, 150, 1), ["sport"] = (26, 18, 26, 150, 2), ["office"] = (20, 12, 34, 110, 2), ["depot"] = (34, 18, 30, 250, 1), ["church"] = (11, 22, 12, 60, 1), ["station"] = (18, 7, 0, 0, 1)
        };
        /// Kinds that stand behind a gate with their name when they lie back from the road.
        static bool Gated(string kind) => kind is "school" or "college" or "police" or "hall" or "market" or "sport" or "office" or "depot" or "church" or "hospital" or "park";

        public static string Write()
        {
            var w = WorldData.Load(); w.sites = new Site[0]; var ix = new CityIndex(w); var list = new List<Site>(); var inv = CultureInfo.InvariantCulture; var log = new System.Text.StringBuilder();
            foreach (var line in File.ReadAllLines(Path.Combine(WorldData.Root, "known.txt")))
            {
                if (line.Length == 0 || line[0] == '#') continue; var q = line.Split('|'); list.Add(new Site { name = q[0].Trim(), x = float.Parse(q[1], inv), z = float.Parse(q[2], inv), weight = int.Parse(q[3]), kind = q[4].Trim(), cell = list.Count });
            }
            var order = new List<Site>(list); order.Sort((a, b) => a.weight != b.weight ? a.weight - b.weight : a.cell - b.cell); var plots = new List<Vector2[]>();
            foreach (var s in order)
            {
                string what = "map only"; if (Sizes.TryGetValue(s.kind, out var z))
                {
                    var at = new Vector2(s.x, s.z); var near = Near(ix, at, 130); Building host = null; float best = z.reach; bool hand = false; if (s.kind != "station") foreach (var b in near)
                    {
                        float g = Gap(at, b); if (g > best) continue; bool own = TileBuilder.ByHand(b.id); if (!own && (b.area < z.least || b.area > 9000 || s.kind != "church" && b.kind == "worship")) continue; if (own && g > 6) continue; best = g; host = b; hand = own;
                    }
                    if (hand || s.kind == "church" && host != null && host.kind == "worship") { what = "stands already: " + host.id; s.host = ""; }
                    else if (host != null && (s.kind == "food" && s.weight > 0 && host.area > 700 || s.kind == "shop" && s.weight == 2 && host.area > 600)) what = "a shop in " + host.id; // one board among others, drawn with the shop fronts
                    else if (host != null) { s.host = host.id; s.front = Front(ix, host, at); s.floors = Mathf.Max(host.levels, 1); what = $"in {host.id} {host.area:F0} m2"; Gate(ix, s, host.pts, near, plots); }
                    else if (Plot(ix, s, z.w, z.d, near, plots)) { s.floors = z.floors; what = $"new plot {s.x:F0},{s.z:F0}"; if (s.kind == "station") Platform(ix, s, near); else Gate(ix, s, s.pts, near, plots); }
                    else what = "NO ROOM"; if (!string.IsNullOrEmpty(s.host)) { var p = Poly(s.pts.Length == 8 ? s.pts : host.pts); var a = p[s.front]; var c = p[(s.front + 1) % p.Length]; var u = (c - a).normalized; s.fx = (a.x + c.x) * .5f; s.fz = (a.y + c.y) * .5f; s.fdx = u.y; s.fdz = -u.x; s.fw = Vector2.Distance(a, c) * .5f; }
                }
                else if (s.kind == "park") { Gate(ix, s, null, Near(ix, new Vector2(s.x, s.z), 130), plots); what = "park"; }
                log.AppendLine($"HR SITE {s.kind,-9}{s.name,-34}{what}{(s.gate ? $", gate {s.gx:F0},{s.gz:F0}" : "")}{(s.platform ? $", platform {s.pw:F0} m" : "")}");
            }
            File.WriteAllText(Path.Combine(WorldData.Root, "sites.json"), JsonUtility.ToJson(new SiteFile { sites = list.ToArray() })); return log.ToString();
        }

        static List<Building> Near(CityIndex ix, Vector2 at, float r)
        {
            var seen = new HashSet<string>(); var l = new List<Building>(); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = ix.TileAt(at.x + i * r, at.y + j * r); if (seen.Add(k)) l.AddRange(ix.Buildings(k)); } return l;
        }
        static Vector2[] Poly(float[] p) { var r = new Vector2[p.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(p[i * 2], p[i * 2 + 1]); return r; }
        static float Gap(Vector2 at, Building b) { if (Mathf.Abs(b.x - at.x) + Mathf.Abs(b.z - at.y) > 260) return 999; return Gap(at, Poly(b.pts)); }
        static float Gap(Vector2 at, Vector2[] p) { if (Geo.Inside(at, p)) return 0; float d = 999; for (int i = 0; i < p.Length; i++) d = Mathf.Min(d, Geo.SegDist(at, p[i], p[(i + 1) % p.Length])); return d; }

        /// The longest wall that looks at the street and has some air in front of it.
        static int Front(CityIndex ix, Building b, Vector2 at)
        {
            var p = Poly(b.pts); var c = new Vector2(b.x, b.z); ix.Street(c, 0, 140, out var on, out _); int best = b.front; float top = -1; var near = Near(ix, c, 60);
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], e = p[(i + 1) % p.Length], d = e - a; float w = d.magnitude; if (w < 4) continue; var n = new Vector2(d.y, -d.x) / w; var m = (a + e) * .5f; float score = Mathf.Min(w, 30) * (.35f + .65f * Mathf.Clamp01(Vector2.Dot(n, (on - m).normalized))) + (i == b.front ? 5 : 0);
                if (ix.RoadGap(m + n * .6f) < .3f) continue; foreach (var q in near) if (q.id != b.id && Gap(m + n * 3, q) < .5f) { score *= .35f; break; } if (score > top) { top = score; best = i; }
            }
            return best;
        }

        static bool Open(CityIndex ix, Vector2 p, float road, float house, List<Building> near, List<Vector2[]> plots)
        {
            if (ix.RoadGap(p) < road) return false; foreach (var b in near) if (Mathf.Abs(b.x - p.x) + Mathf.Abs(b.z - p.y) < 160 && Gap(p, Poly(b.pts)) < house) return false; foreach (var q in plots) if (Gap(p, q) < house) return false;
            foreach (var a in ix.w.areas) if (a.kind is "water" or "restricted" && Mathf.Abs(a.pts[0] - p.x) + Mathf.Abs(a.pts[1] - p.y) < 2500 && Geo.Inside(p, Poly(a.pts))) return false; return true;
        }

        static bool Plot(CityIndex ix, Site s, float w0, float d0, List<Building> near, List<Vector2[]> plots)
        {
            var at = new Vector2(s.x, s.z); foreach (float k in new[] { 1f, .8f, .62f }) for (float r = 0; r <= 48; r += 4) for (int t = 0; t < (r == 0 ? 1 : 12); t++)
                {
                    var c = at + new Vector2(Mathf.Cos(t * .5236f), Mathf.Sin(t * .5236f)) * r; var e = ix.Street(c, 0, 130, out _, out var side); if (e == null) return false; Vector2 o = -side, f = new Vector2(-o.y, o.x); // o looks at the street, f runs along it
                    if (s.kind == "station") { var (u, v) = Rail(ix, at); if (v == default) return false; f = v; o = new Vector2(f.y, -f.x); if (Vector2.Dot(o, u - c) < 0) { o = -o; f = -f; } }
                    float w = w0 * k, d = d0 * k; bool ok = true; for (int i = -3; i <= 3 && ok; i++) for (int j = -2; j <= 2 && ok; j++) ok = Open(ix, c + f * (i * w / 6) + o * (j * d / 4), 2.2f, 1.6f, near, plots); if (!ok || !Open(ix, c + o * (d * .5f + 3), .8f, .6f, near, plots)) continue;
                    var q = new[] { c - f * w * .5f + o * d * .5f, c + f * w * .5f + o * d * .5f, c + f * w * .5f - o * d * .5f, c - f * w * .5f - o * d * .5f }; if (Vector2.Dot(new Vector2((q[1] - q[0]).y, -(q[1] - q[0]).x), o) < 0) q = new[] { q[1], q[0], q[3], q[2] };
                    s.pts = new float[8]; for (int i = 0; i < 4; i++) { s.pts[i * 2] = q[i].x; s.pts[i * 2 + 1] = q[i].y; } s.host = "site:" + s.cell; s.front = 0; plots.Add(q); s.bx = c.x; s.bz = c.y; return true;
                }
            return false;
        }

        /// Nearest point of the railway and the way it runs there.
        static (Vector2 on, Vector2 dir) Rail(CityIndex ix, Vector2 at) { float best = 70; Vector2 on = default, dir = default; foreach (var r in ix.w.rails) for (int k = 2; k < r.pts.Length; k += 2) { var a = new Vector2(r.pts[k - 2], r.pts[k - 1]); var b = new Vector2(r.pts[k], r.pts[k + 1]); float g = Geo.SegDist(at, a, b); if (g < best && (b - a).sqrMagnitude > .1f) { best = g; dir = (b - a).normalized; on = a + dir * Mathf.Clamp(Vector2.Dot(at - a, dir), 0, Vector2.Distance(a, b)); } } return (on, dir); }
        static float RailGap(CityIndex ix, Vector2 p) { float best = 99; foreach (var r in ix.w.rails) for (int k = 2; k < r.pts.Length; k += 2) best = Mathf.Min(best, Geo.SegDist(p, new Vector2(r.pts[k - 2], r.pts[k - 1]), new Vector2(r.pts[k], r.pts[k + 1]))); return best; }

        /// A platform along the outer track, on the side of the station building: straight, clear of the road and of every rail.
        static void Platform(CityIndex ix, Site s, List<Building> near)
        {
            var house = new Vector2(s.bx, s.bz); var (on, f) = Rail(ix, house); if (f == default) return; var o = new Vector2(f.y, -f.x); if (Vector2.Dot(o, house - on) < 0) o = -o; float best = 0;
            for (float off = 4.1f; off < 13; off += .5f)
            {
                float a = 0, b = 0; bool Ok(float t) { foreach (float k in new[] { -2f, 0, 2 }) { var p = on + f * t + o * (off + k); if (RailGap(ix, p) < 1.95f || ix.RoadGap(p, -1, false) < 1.5f) return false; foreach (var q in near) if (Gap(p, q) < .4f) return false; if (Gap(p, Poly(s.pts)) < .3f) return false; } return true; }
                float t0 = 0; bool any = false; for (float t = 0; t < 40 && !any; t += 2) foreach (float g in new[] { t, -t }) if (Ok(g)) { t0 = g; any = true; break; } if (!any) continue; a = b = t0; while (b < 75 && Ok(b + 2)) b += 2; while (a > -75 && Ok(a - 2)) a -= 2;
                if (b - a <= best + 6) continue; best = b - a; var c = on + f * (a + b) * .5f + o * off; s.px = c.x; s.pz = c.y; var way = -o; s.pdx = way.x; s.pdz = way.y; s.pw = b - a; s.platform = best > 16;
            }
        }

        static void Gate(CityIndex ix, Site s, float[] pts, List<Building> near, List<Vector2[]> plots)
        {
            if (!Gated(s.kind)) return; var mid = new Vector2(s.x, s.z); Vector2[] own = pts == null ? null : Poly(pts); if (own != null) { mid = (own[s.front] + own[(s.front + 1) % own.Length]) * .5f; if (ix.RoadGap(mid) < 7) return; }
            float W = s.kind is "police" or "office" or "church" ? 6 : 8; for (int t = 0; t < 41; t++)
            {
                var e = ix.Street(mid, 0, 140, out var on, out var side); if (e == null) return; if (e.level > 0 || e.cls == "trunk") return; var f = new Vector2(-side.y, side.x); float along = (t % 2 == 0 ? 1 : -1) * ((t + 1) / 2) * 3; var q = on + f * along; var g = ix.Street(q, 0, 9, out var real, out var out2); if (g != e || Vector2.Dot(out2, side) < .8f && (q - real).sqrMagnitude > .2f) continue;
                if (TileBuilder.ByHand(e, new Vector3(q.x, 0, q.y), side)) return; var c = q + side * (g.width * .5f + (g.Major ? 3.4f : 2f)); bool Fine(float x) => Open(ix, c + f * x, 1.0f, .7f, near, plots) && ix.RoadGap(c + f * x) < 6; bool ok = !ix.Corner(c.x, c.y); for (float x = -W * .5f - 1.2f; x <= W * .5f + 1.21f && ok; x += 1.2f) ok = Fine(x); for (float y = 1; y < 6 && ok; y += 1.5f) ok = Open(ix, c + side * y, 1, .6f, near, plots); if (!ok) continue;
                float L = 0, R = 0; while (L < 16 && Fine(-W * .5f - 1.2f - L - 2)) L += 2; while (R < 16 && Fine(W * .5f + 1.2f + R + 2)) R += 2; s.gate = true; s.gx = c.x; s.gz = c.y; s.gdx = -side.x; s.gdz = -side.y; s.gw = W; s.left = L; s.right = R; plots.Add(new[] { c - f * (W * .5f + 1) - side * .5f, c + f * (W * .5f + 1) - side * .5f, c + f * (W * .5f + 1) + side * .5f, c - f * (W * .5f + 1) + side * .5f }); return;
            }
        }
    }
}
