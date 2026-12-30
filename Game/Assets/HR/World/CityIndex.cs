using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Read-only lookups shared by the tile workers.
    sealed class CityIndex
    {
        const float Cell = 32;
        public readonly WorldData w; public readonly Dictionary<string, List<int>> edgesByTile = new Dictionary<string, List<int>>(), nodesByTile = new Dictionary<string, List<int>>(), areasByTile = new Dictionary<string, List<int>>(), railsByTile = new Dictionary<string, List<int>>();
        readonly Dictionary<long, List<(int e, int k)>> segs = new Dictionary<long, List<(int, int)>>();
        readonly Dictionary<string, string> paths = new Dictionary<string, string>();
        readonly ConcurrentDictionary<string, Building[]> cache = new ConcurrentDictionary<string, Building[]>();
        public readonly List<RoadEdge> Majors = new List<RoadEdge>();
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        static int C(float v) => Mathf.FloorToInt(v / Cell);
        public string TileAt(float x, float z) => WorldData.TileKey(Mathf.FloorToInt(x / w.tileSize), Mathf.FloorToInt(z / w.tileSize));

        public CityIndex(WorldData world)
        {
            w = world; Settle(); TileBuilder.Atlas = WorldData.Root; foreach (var t in w.tiles) paths[t] = WorldData.TilePath(t);
            foreach (var e in w.edges) if (e.Major) Majors.Add(e);
            foreach (var e in w.edges)
            {
                RoadMath.Sample(e, e.length * .5f, out var mid, out _); Put(edgesByTile, TileAt(mid.x, mid.z), e.index);
                for (int k = 1; k < e.line.Length; k++)
                {
                    var a = e.line[k - 1]; var b = e.line[k]; int n = Mathf.CeilToInt(Vector3.Distance(a, b) / (Cell * .5f)); long last = long.MinValue;
                    for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, n == 0 ? 0 : (float)i / n); long key = Key(C(p.x), C(p.z)); if (key == last) continue; last = key; if (!segs.TryGetValue(key, out var l)) segs[key] = l = new List<(int, int)>(); l.Add((e.index, k)); }
                }
            }
            // railways keep walls, trees and shops away just as roads do; they are filed under negative numbers
            for (int i = 0; i < w.rails.Length; i++) { var q = w.rails[i].pts; for (int k = 2; k < q.Length; k += 2) { var a = new Vector2(q[k - 2], q[k - 1]); var b = new Vector2(q[k], q[k + 1]); int n = Mathf.CeilToInt(Vector2.Distance(a, b) / (Cell * .5f)); long last = long.MinValue; for (int m = 0; m <= n; m++) { var p = Vector2.Lerp(a, b, n == 0 ? 0 : (float)m / n); long key = Key(C(p.x), C(p.y)); if (key == last) continue; last = key; if (!segs.TryGetValue(key, out var l)) segs[key] = l = new List<(int, int)>(); l.Add((-1 - i, k)); if (m < n) Put(railsByTile, TileAt(p.x, p.y), i); } } }
            foreach (var l in railsByTile.Values) { l.Sort(); for (int i = l.Count - 1; i > 0; i--) if (l[i] == l[i - 1]) l.RemoveAt(i); } Places();
            for (int i = 0; i < w.nodes.Length; i++) Put(nodesByTile, TileAt(w.nodes[i].x, w.nodes[i].z), i);
            foreach (var n in w.nodes) if (n.edges.Count > 1) { long key = Key(C(n.x), C(n.z)); if (!corners.TryGetValue(key, out var l)) corners[key] = l = new List<Vector2>(); l.Add(new Vector2(n.x, n.z)); }
            foreach (var a in w.areas) { var q = new Vector2[a.pts.Length / 2]; Vector2 lo = Vector2.one * 1e9f, hi = -lo; for (int k = 0; k < q.Length; k++) { q[k] = new Vector2(a.pts[k * 2], a.pts[k * 2 + 1]); lo = Vector2.Min(lo, q[k]); hi = Vector2.Max(hi, q[k]); } closed.Add((q, Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y))); if (a.kind == "water") waters.Add(closed[^1]); }
            for (int i = 0; i < w.areas.Length; i++) { var p = w.areas[i].pts; float x = 0, z = 0; for (int k = 0; k < p.Length; k += 2) { x += p[k]; z += p[k + 1]; } Put(areasByTile, TileAt(x * 2 / p.Length, z * 2 / p.Length), i); }
        }
        /// Known places by the building that houses them, the most famous first, and the blocks built for those that have none.
        public readonly Dictionary<string, List<Site>> hosted = new Dictionary<string, List<Site>>(); readonly List<Building> plots = new List<Building>();
        void Settle()
        {
            foreach (var s in w.sites)
            {
                if (string.IsNullOrEmpty(s.host)) continue; if (!hosted.TryGetValue(s.host, out var l)) hosted[s.host] = l = new List<Site>(); l.Add(s); if (s.pts.Length != 8) continue;
                float wd = Vector2.Distance(new Vector2(s.pts[0], s.pts[1]), new Vector2(s.pts[2], s.pts[3])), dp = Vector2.Distance(new Vector2(s.pts[2], s.pts[3]), new Vector2(s.pts[4], s.pts[5])); plots.Add(new Building { id = s.host, kind = "commercial", name = "", levels = s.floors, height = s.floors * 3.4f, estimated = true, front = 0, frontDist = 6, area = wd * dp, x = s.bx, z = s.bz, pts = s.pts });
            }
            foreach (var l in hosted.Values) l.Sort((a, b) => a.weight != b.weight ? a.weight - b.weight : a.cell - b.cell);
        }
        /// Within 9 m of a junction, where turning vehicles cut across the corner.
        public bool Corner(float x, float z) { for (int i = C(x - 9); i <= C(x + 9); i++) for (int j = C(z - 9); j <= C(z + 9); j++) if (corners.TryGetValue(Key(i, j), out var l)) foreach (var p in l) if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < 81) return true; return false; }
        readonly Dictionary<long, List<Vector2>> corners = new Dictionary<long, List<Vector2>>();
        static void Put(Dictionary<string, List<int>> d, string k, int v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<int>(); l.Add(v); }

        /// Clear distance from p to the nearest carriageway edge (negative inside), ignoring one edge.
        /// Whether p lies on a one-way road that runs against dir.
        public bool Against(Vector2 p, Vector2 dir, int own)
        {
            int x1 = C(p.x + 6), z1 = C(p.y + 6); for (int i = C(p.x - 6); i <= x1; i++) for (int j = C(p.y - 6); j <= z1; j++) if (segs.TryGetValue(Key(i, j), out var l)) foreach (var (e, k) in l) if (e >= 0 && e != own) { var r = w.edges[e]; if (!r.oneway || !r.Major || r.level > 0) continue; var a = r.line[k - 1]; var b = r.line[k]; if ((b.x - a.x) * dir.x + (b.z - a.z) * dir.y < 0 && Geo.SegDist(p, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < r.width * .5f + .03f) return true; }
            return false;
        }
        public float RoadGap(Vector2 p, int ignore = -1, bool rails = true, bool decks = true)
        {
            float best = 99; const float Look = 20; int x1 = C(p.x + Look), z1 = C(p.y + Look); // nobody asks about gaps wider than 11 m
            for (int i = C(p.x - Look); i <= x1; i++) for (int j = C(p.y - Look); j <= z1; j++) if (segs.TryGetValue(Key(i, j), out var l)) foreach (var (e, k) in l)
                    {
                        if (e == ignore && e >= 0) continue; if (e < 0) { if (!rails) continue; var q = w.rails[-1 - e].pts; best = Mathf.Min(best, Geo.SegDist(p, new Vector2(q[k - 2], q[k - 1]), new Vector2(q[k], q[k + 1])) - 2.4f); continue; } var r = w.edges[e]; if (!decks && r.level > 0) continue; var a = r.line[k - 1]; var b = r.line[k];
                        best = Mathf.Min(best, Geo.SegDist(p, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) - r.width * .5f);
                    }
            return best;
        }

        public Building[] Buildings(string key)
        {
            if (cache.TryGetValue(key, out var b)) return b;
            b = paths.TryGetValue(key, out var p) ? WorldData.ParseTile(File.ReadAllText(p)) : new Building[0]; b = System.Array.FindAll(b, q => !Canopy(q) && !Gone.Contains(q.id) && !Covered(q)); foreach (var q in Placed.Concat(plots)) if (key == TileAt(q.x, q.z)) { System.Array.Resize(ref b, b.Length + 1); b[^1] = q; }
            foreach (var q in b) if (TileBuilder.Seen.TryGetValue(q.id, out var s) && s.floors > q.levels) { q.levels = s.floors; q.height = Mathf.Max(q.height, s.floors * 3.1f + .6f); }
            foreach (var q in b) if (Storeys.TryGetValue(q.id, out int up)) { q.levels = up; q.height = up * 3.1f + .8f; }
            foreach (var q in b) if (q.id == Excellencia) { q.pts = new[] { 872.2f, 1736, 898.2f, 1731, 902.7f, 1754.6f, 876.7f, 1759.6f }; q.x = 887.4f; q.z = 1745.3f; q.area = 636; q.front = 0; q.frontDist = 8.5f; q.levels = 7; q.height = 21.6f; q.main = true; } /* the map draws the plot, the photograph shows a forecourt */
            foreach (var q in b) if (q.id == BayWindow) { q.pts[0] = 1464.8f; q.pts[1] = 4173.4f; q.pts[8] = 1470.5f; q.pts[9] = 4193.8f; q.front = 4; q.frontDist = 12; q.levels = 4; q.height = 16; q.main = true; } /* set back for the paved yard in the photograph */
            foreach (var q in b) if (q.id == Axis) { q.pts[0] += 1.89f; q.pts[1] += 2.83f; q.pts[2] += 1.89f; q.pts[3] += 2.83f; q.area = 109; } /* the photograph shows room for the bank's stairs before the wall */ cache[key] = b; return b;
        }
        /// Buildings the map does not have, placed from street photographs. Trends: Suchitra Circle, north of J.B. Plaza, facing the old highway arm.
        /// Alanati: corner of High Tension Road, with Pizza Hut and McDonald's on the highway side.
        public const string Trends = "hand:trends", Alanati = "hand:alanati", Anvika = "hand:anvika", Narayana = "hand:narayana", Resonance = "hand:resonance", Daredia = "hand:daredia", Shubham = "hand:shubham", Ratna = "hand:ratna", Serenity = "hand:serenity", UrbanCasa = "hand:urbancasa", Kims = "hand:kims", Jasper = "hand:jasper", Royaloak = "hand:royaloak", Solis = "hand:solis", Showrooms = "hand:showrooms", Lounge = "hand:lounge", Frame = "hand:frame", Vijetha = "hand:vijetha", Roma = "hand:roma", Tower = "hand:tower", Ashoka = "hand:ashoka", Brothers = "hand:brothers", Kisan = "hand:kisan", BayWindow = "357337778", Excellencia = "784502078", Axis = "355921518";
        static readonly Building[] Added = { new Building { id = Trends, kind = "commercial", name = "Trends", levels = 5, height = 19, estimated = true, front = 0, frontDist = 13, main = true, area = 448, x = -18.4f, z = 33.6f, pts = new[] { -16.93f, 17.55f, -5.25f, 43f, -19.79f, 49.67f, -31.47f, 24.22f } },
            new Building { id = Ashoka, kind = "commercial", name = "Shops at Sri Ram Garden", levels = 5, height = 19.8f, front = 0, frontDist = 8, main = true, area = 1240, x = 41.3f, z = 140, pts = new[] { 35, 107, 58.6f, 174, 47.3f, 178, 27.65f, 122.4f, -1.5f, 132.7f, -5.5f, 121.3f } },
            new Building { id = Brothers, kind = "commercial", name = "R.S. Brothers", levels = 5, height = 16.4f, front = 0, frontDist = 13, main = true, area = 330, x = -10.2f, z = 56, pts = new[] { -4.6f, 44.4f, 2.3f, 59.4f, -15.9f, 67.8f, -22.8f, 52.8f } },
            new Building { id = Kisan, kind = "commercial", name = "Kisan Fashion Mall", levels = 5, height = 20.6f, front = 0, frontDist = 7, main = true, area = 1360, x = 145, z = 475.4f, pts = new[] { 158.2f, 453, 166.3f, 491, 132.1f, 498.3f, 124, 460.3f } },
            new Building { id = Alanati, kind = "commercial", name = "Alanati", levels = 5, height = 21, estimated = true, front = 0, frontDist = 15, main = true, area = 1232, x = 467.5f, z = 1776.1f, pts = new[] { 449.5f, 1795, 442.8f, 1767.8f, 485.5f, 1757.2f, 492.2f, 1784.4f } },
            new Building { id = Anvika, kind = "commercial", name = "Cafe Anvika", levels = 4, height = 14, estimated = true, front = 0, frontDist = 6.5f, main = true, area = 480, x = -119.6f, z = 1465.2f, pts = new[] { -136.4f, 1462.6f, -108.05f, 1452.8f, -102.8f, 1467.9f, -131.2f, 1477.7f } },
            new Building { id = Narayana, kind = "commercial", name = "KSR SNR Heights", levels = 6, height = 20.4f, estimated = true, front = 0, frontDist = 8, main = true, area = 580, x = 985.8f, z = 1670.4f, pts = new[] { 1002, 1677.2f, 973.6f, 1683.2f, 969.5f, 1663.6f, 997.9f, 1657.6f } },
            new Building { id = Ratna, kind = "commercial", name = "Ratna Arcade", levels = 6, height = 20.5f, estimated = true, front = 0, frontDist = 8, main = true, area = 488, x = 1194.5f, z = 3625.1f, pts = new[] { 1197f, 3609f, 1208.4f, 3633.6f, 1192.07f, 3641.17f, 1180.67f, 3616.57f } },
            new Building { id = Serenity, kind = "commercial", name = "Serenity, Malnadu Kitchen", levels = 5, height = 17.5f, estimated = true, front = 0, frontDist = 8, main = true, area = 301, x = 1151.3f, z = 3511.5f, pts = new[] { 1151.6f, 3499f, 1163.2f, 3515.4f, 1150.95f, 3524.06f, 1139.35f, 3507.66f } },
            new Building { id = UrbanCasa, kind = "commercial", name = "Raichandani Mall", levels = 4, height = 16f, estimated = true, front = 0, frontDist = 8, main = true, area = 1008, x = 1257.6f, z = 3468.3f, pts = new[] { 1256.89f, 3492.52f, 1237.11f, 3455.48f, 1258.28f, 3444.17f, 1278.06f, 3481.22f } },
            new Building { id = Kims, kind = "commercial", name = "KIMS Hospitals", levels = 4, height = 14f, estimated = true, front = 0, frontDist = 8, main = true, area = 660, x = 1230.7f, z = 3420.8f, pts = new[] { 1228.07f, 3439.23f, 1213.93f, 3412.77f, 1233.34f, 3402.4f, 1247.47f, 3428.87f } },
            new Building { id = Jasper, kind = "commercial", name = "Tata Motors Jasper", levels = 1, height = 7f, estimated = true, front = 0, frontDist = 12, main = true, area = 519, x = 1486.1f, z = 4210.5f, pts = new[] { 1479f, 4225.3f, 1473.6f, 4199.9f, 1493.16f, 4195.74f, 1498.56f, 4221.14f } },
            new Building { id = Royaloak, kind = "commercial", name = "Royaloak", levels = 3, height = 12f, estimated = true, front = 0, frontDist = 12, main = true, area = 312, x = 1465.7f, z = 4147.1f, pts = new[] { 1462.4f, 4160.3f, 1456.4f, 4137.1f, 1468.99f, 4133.85f, 1474.99f, 4157.05f } },
            new Building { id = Solis, kind = "commercial", name = "Solis Eye Hospital", levels = 4, height = 14f, estimated = true, front = 0, frontDist = 13, main = true, area = 297, x = 1408.0f, z = 4262.9f, pts = new[] { 1413.5f, 4252f, 1418f, 4270f, 1402.48f, 4273.88f, 1397.98f, 4255.88f } },
            new Building { id = Showrooms, kind = "commercial", name = "Bajaj, Mahindra", levels = 2, height = 8f, estimated = true, front = 0, frontDist = 12, main = true, area = 257, x = 347.2f, z = 984.4f, pts = new[] { 340f, 993.2f, 338.4f, 977.2f, 354.32f, 975.61f, 355.92f, 991.61f } },
            new Building { id = Lounge, kind = "commercial", name = "Bus Stop Lounge", levels = 1, height = 3.6f, estimated = true, front = 0, frontDist = 13, main = true, area = 117, x = 346.6f, z = 1009.1f, pts = new[] { 342.2f, 1015.4f, 341.1f, 1003.8f, 351.06f, 1002.86f, 352.16f, 1014.46f } },
            new Building { id = Frame, kind = "commercial", name = "New block", levels = 5, height = 17f, estimated = true, front = 0, frontDist = 18, main = true, area = 543, x = 355.1f, z = 947.5f, pts = new[] { 346.5f, 962f, 343.8f, 935f, 363.7f, 933.01f, 366.4f, 960.01f } },
            new Building { id = Resonance, kind = "commercial", name = "Resonance Suchitra", levels = 7, height = 23f, estimated = true, front = 0, frontDist = 8, main = true, area = 544, x = 947.36f, z = 1678.77f, pts = new[] { 965.64f, 1683.11f, 932.36f, 1690.09f, 929.08f, 1674.43f, 962.36f, 1667.45f } },
            new Building { id = Daredia, kind = "commercial", name = "Daredia One", levels = 5, height = 18.6f, estimated = true, front = 0, frontDist = 8, main = true, area = 900, x = 584.58f, z = 3666.19f, pts = new[] { 584.15f, 3639.62f, 601.85f, 3686.38f, 585.02f, 3692.75f, 567.31f, 3645.99f } },
            new Building { id = Shubham, kind = "commercial", name = "Shwetha Shubham", levels = 6, height = 19.4f, estimated = true, front = 0, frontDist = 8, main = true, area = 510, x = 714.97f, z = 3683.25f, pts = new[] { 696.43f, 3684.47f, 726.57f, 3668.73f, 733.51f, 3682.02f, 703.38f, 3697.77f } },
            new Building { id = Vijetha, kind = "commercial", name = "Vijetha", levels = 5, height = 16.5f, estimated = true, front = 0, frontDist = 7, main = true, area = 203, x = 785.0f, z = 3620.6f, pts = new[] { 774.7f, 3620.3f, 788.8f, 3610.9f, 795.4f, 3620.9f, 781.3f, 3630.3f } },
            new Building { id = Roma, kind = "commercial", name = "Roma Hospital", levels = 5, height = 18f, estimated = true, front = 0, frontDist = 7, main = true, area = 167, x = 799.0f, z = 3612.3f, pts = new[] { 790.1f, 3610.1f, 801.5f, 3602.4f, 806.5f, 3614.8f, 797.8f, 3621.7f } },
            new Building { id = Tower, kind = "commercial", name = "Flats on Daredia Road", levels = 10, height = 33f, estimated = true, front = 0, frontDist = 9, main = true, area = 456, x = 623.8f, z = 3652.5f, pts = new[] { 619.15f, 3667.12f, 610.65f, 3644.68f, 628.42f, 3637.95f, 636.91f, 3660.39f } } };
        static readonly Building[] Shops = TileBuilder.AlwalRow().Concat(TileBuilder.LoyolaRow()).Concat(TileBuilder.KompallyRow()).Concat(TileBuilder.BowenRow()).ToArray(); static readonly Building[] Placed = System.Array.FindAll(Added, q => true).Concat(Shops).ToArray();
        /// An outline from another source on the spot of a hand-placed building.
        static bool Covered(Building q)
        {
            if (q.id.StartsWith("hand") || q.id.StartsWith("alwal") || q.id.StartsWith("loyola") || q.id.StartsWith("kompally") || q.id.StartsWith("bowen")) return false; bool guess = q.id[0] == 'm' || q.id[0] == 'h'; var p = Corners(q); foreach (var a in guess ? Placed : Shops) { if (Mathf.Abs(a.x - q.x) + Mathf.Abs(a.z - q.z) > 70) continue; var o = Corners(a); if (Geo.Inside(new Vector2(q.x, q.z), o) || Geo.Inside(new Vector2(a.x, a.z), p)) return true; foreach (var v in p) if (Geo.Inside(Vector2.Lerp(v, new Vector2(q.x, q.z), .25f), o)) return true; foreach (var v in o) if (Geo.Inside(Vector2.Lerp(v, new Vector2(a.x, a.z), .25f), p)) return true; } return false;
        }
        static Vector2[] Corners(Building b) { var r = new Vector2[b.pts.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]); return r; }
        /// Footprints replaced by a hand-placed one.
        static readonly HashSet<string> Gone = new HashSet<string> { "356225318", "356224909", "359277085", "359277169", "359277147", "359277033", "359277146", "359277096", "359277162", "355721553", "355721444", "265417966", "m-294_1317", /* Siddipet Road: outlines that lie on the verge or behind the cantonment wall */ "355890634", "h38653_-5070", "h38623_-4969", "h38699_-4971", "m38645_-3268", "m38440_-4334", "m38470_-4212", "m38356_-4205", "356178461", "356178295", "355890574", "355891061", /* Loyola road: replaced by what the photographs show */ "m1664_98", "h3906_1837", "h3979_1726", "h3982_1945", "h4163_1923", "h4319_1904", "h4400_1940", "m4205_2074", "356224434", "m14744_7323", /* Kompally: heights that no photograph shows, and what hand-placed fronts replace */ "m9914_32688", "h9815_32875", "h9520_32415", "m9953_32478", "h12912_38793", "355627525", "h6593_27170", "h15163_7561", "h15179_7447", "h15267_7562", "h15285_7461", "m11608_6078", /* Bowenpally: behind the trees in every photograph, or on the verge */ "356251088", "356251198", "356251336", "356251405", "356251274", "356251264", "m-2943_-25117", "356250860", "m-3428_-24416", /* old Alwal */ "m19358_7443", "m20612_7901", "356225311", "357659784", "357659395" };
        /// Storeys seen in photographs where the map gives none.
        static readonly Dictionary<string, int> Storeys = new Dictionary<string, int> { ["355936796"] = 10, ["356224919"] = 6, ["784502072"] = 6, ["357596820"] = 5, ["356457904"] = 4, ["356457626"] = 5, ["356457579"] = 5, ["356457908"] = 5, ["356457667"] = 2, ["h19495_7420"] = 6, ["355919818"] = 4, ["m20384_7444"] = 5, ["355920336"] = 3, ["m20972_7465"] = 3, ["h21120_7470"] = 4, ["355919851"] = 5, ["355919941"] = 4, ["355920242"] = 3, ["355920178"] = 3, ["355919958"] = 3, ["m22013_7414"] = 4, ["m22323_7343"] = 6, ["356457407"] = 5, ["m23266_7450"] = 7, ["m23770_7876"] = 3, ["946708773"] = 5, ["356224545"] = 5, ["356224539"] = 5, ["356224797"] = 2, ["h16586_7974"] = 2, ["m17164_7941"] = 2, ["m18900_7990"] = 2, ["355920077"] = 7, ["356164066"] = 3, ["356164160"] = 3, ["355991705"] = 5, ["355992169"] = 5, ["356433432"] = 5, ["355897237"] = 3, ["355897338"] = 3, ["355897326"] = 4, ["356164079"] = 2, ["355897253"] = 3, ["355897264"] = 3, ["355896808"] = 2, ["356164126"] = 2, ["355897496"] = 3, ["356225283"] = 2, ["356224552"] = 2 };
        /// Mapped places whose boards a hand-built front already carries.
        static readonly (float x, float z)[] Shown = { (15.3f, 9.3f), (4, -18), (63, -33), (-48, -49), (-43, .5f), (594.8f, 2105), (1157.3f, 3531.5f), (1158.9f, 3509.3f), (1169.8f, 3594.2f), (1184.5f, 3585.1f), (1468.2f, 4220.3f), (1413.6f, 4311.9f), (1461.5f, 4129.1f), (1358.7f, 4168), (1121, 4590.6f), (1118.5f, 4592.9f), (1659.4f, 4914.8f), (-121.1f, 1423.2f), (411.4f, 1941.5f), (455.7f, 1794.7f), (453.6f, 1786.3f), (479.3f, 1781.9f), (-20.2f, -13.7f) };
        /// A small footprint mapped right where a petrol bunk is: its canopy, which TileBuilder.Bunk draws, not a house.
        bool Canopy(Building b)
        {
            if (b.area > 600 || b.id == "731815889") return false; float reach = 4 + Mathf.Sqrt(b.area) * 1.5f;
            foreach (int i in PlacesIn(b.x - reach, b.z - reach, b.x + reach, b.z + reach))
            {
                var p = w.places[i]; if (p.sort != "fuel") continue; var q = new Vector2[b.pts.Length / 2]; for (int k = 0; k < q.Length; k++) q[k] = new Vector2(b.pts[k * 2], b.pts[k * 2 + 1]);
                if (Geo.Inside(new Vector2(p.x, p.z), q)) return true;
            }
            return false;
        }
        // ---------------------------------------------------------------- estimated frontage

        readonly List<(Vector2[] p, Rect r)> waters = new List<(Vector2[], Rect)>();
        /// Whether this spot lies in a lake or pond.
        public bool Wet(float x, float z) { var q = new Vector2(x, z); foreach (var (poly, box) in waters) if (box.Contains(q) && Geo.Inside(q, poly)) return true; return false; }
        readonly List<(Vector2[] p, Rect r)> closed = new List<(Vector2[], Rect)>(); readonly ConcurrentDictionary<int, Building[]> rows = new ConcurrentDictionary<int, Building[]>();

        /// Low stall rows assumed along main roads where no building is known. Everything taller comes from the map, open footprints or measured heights. Marked estimated, never placed on
        /// restricted land, water or parks, and derived from map data alone so neighbouring tiles agree on them.
        public Building[] Frontage(int id)
        {
            if (rows.TryGetValue(id, out var known)) return known; var e = w.edges[id]; var list = new List<Building>();
            if (e.Major && !e.bridge && e.layer == 0 && !e.cls.EndsWith("_link") && e.length > 30) foreach (int side in new[] { -1, 1 })
                {
                    if (side > 0 && e.oneway) continue; var rng = new Rng(Geo.Hash("f" + id + side)); float s = e.trimA + 5, end = e.length - e.trimB - 5, depth = rng.Range(2.2f, 3.4f); Vector2[] last = null;
                    for (int n = 0; n < 400; n++)
                    {
                        float wd = rng.Range(6.5f, 13), dp = rng.Range(9, 14), gap = rng.Next() < .14f ? rng.Range(3, 9) : rng.Range(0, .4f), roll = rng.Next(), set = depth + rng.Range(0, .5f); int lv = 1; bool skip = rng.Next() < .55f; if (s + wd > end) break;
                        RoadMath.Sample(e, s + wd * .5f, out var p, out var d); s += wd + gap; var r3 = RoadMath.Right(d) * side; var r = new Vector2(r3.x, r3.z); var f = new Vector2(r.y, -r.x); var o = new Vector2(p.x, p.z) + r * (e.width * .5f + 2.2f + set);
                        Vector2[] q = null; Vector2 c = default; bool fits = false;
                        if (skip || TileBuilder.Bowen(e, p) || TileBuilder.Kompally(e, p) && (r.x < 0 && p.z > 2627 && p.z < 7000 || p.z > 5640) || e.name == "Suchitra Road" && p.x > 114 || e.name == "Alwal Road" && (p.x < 1562 || TileBuilder.HandMade(p.x, r.y > 0)) || e.cls == "trunk" && e.oneway && TileBuilder.Wild(d.z > 0, p.z) || p.x > 3700 && p.x < 4170 && p.z > -700 && p.z < 712 && (e.name == "Siddipet Road" || e.name.Contains("Karimnagar"))) continue; for (int t = 2; t < 3 && !fits; t++)
                        {   // a full plot if there is room, else a shallow shop, else a one-storey stall row in front of what stands behind
                            if (t == 1) { if (dp <= 7) continue; dp = 6.4f; lv = Mathf.Min(lv, 2); } else if (t == 2) { dp = 3.8f; lv = 1; } q = new[] { o - f * wd * .5f, o + f * wd * .5f, o + f * wd * .5f + r * dp, o - f * wd * .5f + r * dp }; c = o + r * dp * .5f; fits = !(last != null && (Geo.Inside(q[0], last) || Geo.Inside(q[1], last) || Geo.Inside(q[2], last) || Geo.Inside(q[3], last))) && Vacant(e, q, c);
                        }
                        if (!fits) continue; last = q;
                        list.Add(new Building { id = "f" + id + "_" + side + "_" + n, kind = "commercial", levels = lv, height = lv * 3.25f, estimated = true, front = 0, frontDist = set, area = wd * dp, x = c.x, z = c.y, pts = new[] { q[0].x, q[0].y, q[1].x, q[1].y, q[2].x, q[2].y, q[3].x, q[3].y } });
                    }
                }
            return rows[id] = list.ToArray();
        }

        /// Fronts of hand-built landmarks, where no invented shops may stand: x, z, radius.
        static readonly (float, float, float)[] Kept = { (134, 380, 50), (-9, 34, 27), (-14, 12, 14), (62, -34, 14), (-670, 350, 14), (467, 1776, 34), (-120, 1462, 22), (-122, 1434, 16), (430, 1932, 20), (886, 1734, 24), (988, 1680, 25), (590, 2106, 20), (602, 2134, 15), (949, 1687, 21), (593, 3663, 31), (712, 3677, 21), (624, 3696, 18), (1192, 3582, 17), (1207, 3620, 18), (1162, 3506, 15), (1172, 3528, 14), (1244, 3476, 26), (1218, 3428, 20), (1470, 4212, 22), (1480, 4183, 24), (1460, 4147, 18), (1454, 4127, 12), (1414, 4309, 17), (1410, 4262, 18), (1416, 4285, 14), (342, 985, 19), (342, 1009, 14), (345, 948, 24), (232, 1030, 30), (251, 972, 17), (249, 1012, 13), (250, 1030, 15), (252, 1050, 15), (1121, 4606, 15), (1640, 4920, 15), (1654, 4957, 17), (782, 3614, 15), (796, 3606, 14), (788, 3586, 15), (614, 3656, 16), (586, 3645, 18), (600, 3678, 16), (-42, -46, 20), (-26, -66, 22), (-52, -76, 24), (0, 52, 16), (43, 70, 12), (30, 98, 9), (166, 472, 24), (178, 532, 22), (195, 574, 24), (201, 641, 14), (205, 668, 18), (216, 706, 23), (80, 30, 18) };
        bool Vacant(RoadEdge e, Vector2[] q, Vector2 c)
        {
            foreach (var (x, z, r) in Kept) if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) < r * r) return false;
            foreach (var z in w.quiet) if (z.Has(new Vector3(c.x, 0, c.y))) return false;
            foreach (int i in PlacesIn(c.x - 22, c.y - 22, c.x + 22, c.y + 22)) if (w.places[i].sort == "fuel") return false; // a petrol bunk stands here
            int cx = C(c.x), cz = C(c.y); if (Between(e, c, cx, cz)) return false;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (segs.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var (o, k) in l)
                    {   // at corners the road that comes first in the map owns the plot
                        if (o < 0) continue; var g = w.edges[o]; if (o >= e.index || !g.Major || Continues(e, g)) continue; var a = g.line[k - 1]; var b = g.line[k]; if (Geo.SegDist(c, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < g.width * .5f + 18) return false;
                    }
            for (int i = 0; i <= 3; i++) for (int j = 0; j <= 3; j++)
                {
                    var p = Vector2.Lerp(Vector2.Lerp(q[0], q[1], i / 3f), Vector2.Lerp(q[3], q[2], i / 3f), j / 3f); if (RoadGap(p) < 1.8f) return false;
                    foreach (var (poly, box) in closed) if (box.Contains(p) && Geo.Inside(p, poly)) return false;
                }
            var seen = new HashSet<string>();
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    string key = TileAt(c.x + i * 60, c.y + j * 60); if (!seen.Add(key)) continue;
                    foreach (var b in Buildings(key))
                    {
                        float reach = 14 + Mathf.Sqrt(b.area) * 2.5f; if ((b.x - c.x) * (b.x - c.x) + (b.z - c.y) * (b.z - c.y) > reach * reach) continue; int n = b.pts.Length / 2; var poly = new Vector2[n]; for (int k = 0; k < n; k++) poly[k] = new Vector2(b.pts[k * 2], b.pts[k * 2 + 1]);
                        if (Geo.Inside(c, poly)) return false; foreach (var v in poly) if (Geo.Inside(v, q)) return false;
                        for (int k = 0; k < n; k++) for (int m = 0; m < 4; m++) { var a0 = poly[k]; var a1 = poly[(k + 1) % n]; var b0 = q[m]; var b1 = q[(m + 1) % 4]; if (Geo.SegDist(b0, a0, a1) < .4f || Geo.Cross(a0, a1, b0) > 0 != Geo.Cross(a0, a1, b1) > 0 && Geo.Cross(b0, b1, a0) > 0 != Geo.Cross(b0, b1, a1) > 0) return false; }
                    }
                }
            return true;
        }
        /// The strip between the highway and its service road is open ground, no plot.
        bool Between(RoadEdge e, Vector2 c, int cx, int cz)
        {
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (segs.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var (o, k) in l)
                    {
                        if (o < 0 || o == e.index) continue; var g = w.edges[o]; if (g.cls != "trunk" && e.cls != "trunk" || g.name != e.name || !g.Major || Continues(e, g)) continue; var a = g.line[k - 1]; var b = g.line[k]; if (Geo.SegDist(c, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < g.width * .5f + 11.5f) return true;
                    }
            return false;
        }
        static bool Continues(RoadEdge a, RoadEdge b)
        {
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) if ((i == 0 ? a.a : a.b) == (j == 0 ? b.a : b.b) && Vector3.Angle(RoadMath.DirectionFrom(a, i == 0), RoadMath.DirectionFrom(b, j == 0)) > 150) return true; return false;
        }

        // ---------------------------------------------------------------- named places

        readonly Dictionary<long, List<int>> placeCells = new Dictionary<long, List<int>>(); readonly ConcurrentDictionary<int, string> owners = new ConcurrentDictionary<int, string>(); static readonly List<Place> None = new List<Place>();
        static int P(float v) => Mathf.FloorToInt(v / 64);
        void Places() { for (int i = 0; i < w.places.Length; i++) { var p = w.places[i]; long k = Key(P(p.x), P(p.z)); if (!placeCells.TryGetValue(k, out var l)) placeCells[k] = l = new List<int>(); l.Add(i); } }
        /// Mapped places inside a rectangle.
        public List<int> PlacesIn(float x0, float z0, float x1, float z1) { var r = new List<int>(); for (int i = P(x0); i <= P(x1); i++) for (int j = P(z0); j <= P(z1); j++) if (placeCells.TryGetValue(Key(i, j), out var l)) foreach (int k in l) { var p = w.places[k]; if (p.x >= x0 && p.x < x1 && p.z >= z0 && p.z < z1) r.Add(k); } return r; }

        /// The building a place is in or beside, or "" when none stands within 28 m. The same whichever tile asks.
        public string Owner(int place)
        {
            if (owners.TryGetValue(place, out var known)) return known; var p = w.places[place]; var at = new Vector2(p.x, p.z); foreach (var (x, z) in Shown) if (Mathf.Abs(p.x - x) < 1.5f && Mathf.Abs(p.z - z) < 1.5f) return owners[place] = Trends; float best = 28; string id = ""; var seen = new HashSet<string>();
            void Try(Building b, float bias) { float reach = best + Mathf.Sqrt(b.area) * 2 + 6; if ((b.x - p.x) * (b.x - p.x) + (b.z - p.z) * (b.z - p.z) > reach * reach) return; int n = b.pts.Length / 2; var q = new Vector2[n]; for (int i = 0; i < n; i++) q[i] = new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]); float d = 99; if (Geo.Inside(at, q)) d = 0; else for (int i = 0; i < n; i++) d = Mathf.Min(d, Geo.SegDist(at, q[i], q[(i + 1) % n])); d += bias; if (d < best) { best = d; id = b.id; } }
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = TileAt(p.x + i * 45, p.z + j * 45); if (!seen.Add(k)) continue; foreach (var b in Buildings(k)) Try(b, b.frontDist > 25 ? 8 : 0); if (edgesByTile.TryGetValue(k, out var es)) foreach (int e in es) foreach (var b in Frontage(e)) Try(b, 0); }
            return owners[place] = id;
        }
        /// Places whose names this building carries, largest kind first.
        public List<Place> Named(Building b)
        {
            float reach = 30 + Mathf.Sqrt(b.area) * 1.5f; List<Place> r = null; foreach (int i in PlacesIn(b.x - reach, b.z - reach, b.x + reach, b.z + reach)) if (Owner(i) == b.id) (r ??= new List<Place>()).Add(w.places[i]);
            if (r == null) return None; r.Sort((x, y) => Rank(x) != Rank(y) ? Rank(x) - Rank(y) : string.CompareOrdinal(x.name, y.name)); return r;
        }
        static int Rank(Place p) => p.sort == "worship" ? 0 : p.sort == "big" ? 1 : p.sort == "school" || p.sort == "public" ? 2 : p.sort == "health" ? 3 : 4;

        /// Nearest point on a road of at least this speed, and the direction towards the point asked about.
        /// The carriageway nearest to p, on the ground.
        public RoadEdge Nearest(Vector3 p, float within) { RoadEdge r = null; float best = within; for (int i = C(p.x - within); i <= C(p.x + within); i++) for (int j = C(p.z - within); j <= C(p.z + within); j++) if (segs.TryGetValue(Key(i, j), out var l)) foreach (var (e, k) in l) { if (e < 0 || w.edges[e].level > 0) continue; var a = w.edges[e].line[k - 1]; var b = w.edges[e].line[k]; float g = Geo.SegDist(new Vector2(p.x, p.z), new Vector2(a.x, a.z), new Vector2(b.x, b.z)); if (g < best) { best = g; r = w.edges[e]; } } return r; }
        public RoadEdge Street(Vector2 p, float speed, float within, out Vector2 on, out Vector2 side)
        {
            RoadEdge best = null; on = side = default; float bd = within; int cx = C(p.x), cz = C(p.y), n = Mathf.CeilToInt(within / Cell);
            for (int i = -n; i <= n; i++) for (int j = -n; j <= n; j++) if (segs.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var (e, k) in l)
                    {
                        if (e < 0) continue; var g = w.edges[e]; if (g.speed < speed || g.layer != 0 || g.bridge) continue; var a = new Vector2(g.line[k - 1].x, g.line[k - 1].z); var b = new Vector2(g.line[k].x, g.line[k].z); var d = b - a; if (d.sqrMagnitude < .01f) continue; var q = a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); float m = Vector2.Distance(p, q); if (m >= bd) continue;
                        bd = m; best = g; on = q; d.Normalize(); side = new Vector2(d.y, -d.x); if (Vector2.Dot(p - q, side) < 0) side = -side;
                    }
            return best;
        }

        public void Forget(string key) => cache.TryRemove(key, out _);
    }
}
