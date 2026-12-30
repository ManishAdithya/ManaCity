using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// The well-known places of known.txt, built as what they are: schools with open corridors, police stations with red and blue bands, hospitals, theatres, function halls, markets,
    /// stations with their platform, each with its real name and, where it lies back from the road, its gate. Position and name are real; the shape is the usual one of its kind, not a portrait.
    sealed partial class TileBuilder
    {
        /// A building that has its own hand-made front or belongs to a hand-made row.
        internal static bool ByHand(string id) => Landmarks.ContainsKey(id) || id.StartsWith("hand:") || id.StartsWith(RowId) || id.StartsWith(RoadId) || id.StartsWith(KomId) || id.StartsWith(BowId);
        /// Stretches of road whose verges were built from photographs: no new gate may stand there.
        internal static bool ByHand(RoadEdge e, Vector3 p, Vector2 r) => Bowen(e, p) || Kompally(e, p) || e.name == "Suchitra Road" && p.x > 114 || e.name == "Alwal Road" && (p.x < 1562 || HandMade(p.x, r.y > 0)) || p.x > 3700 && p.x < 4170 && p.z > -700 && p.z < 712 && (e.name == "Siddipet Road" || e.name.Contains("Karimnagar")) || p.x * p.x + p.z * p.z < 130 * 130;

        /// Board from civic.jpg (8 x 32 cells, 4:1) with its lower edge at y.
        void Plate(in Front f, float s, float y, float o, float w, int cell, bool frame = true)
        {
            float u = cell % 8 / 8f, v = 1 - (cell / 8 + 1) / 32f, h = w * .25f; const float e = .0006f; d.Far(Mat.Civic).Quad(f.P(s - w * .5f, y, o), f.P(s - w * .5f, y + h, o), f.P(s + w * .5f, y + h, o), f.P(s + w * .5f, y, o), new Vector4(u + e, v + e), new Vector4(u + e, v + 1 / 32f - e), new Vector4(u + .125f - e, v + 1 / 32f - e), new Vector4(u + .125f - e, v + e), default, White);
            if (frame) Bar(d.Far(Mat.Metal), f, s - w * .5f - .06f, s + w * .5f + .06f, y - .06f, y + h + .06f, o - .2f, o - .02f, Dark);
        }
        /// Dark glass without the goods that Shop shows behind its panes.
        const float Tint = 4.2f; const int Emergency = 248, Tickets = 249, Showing = 250, Way = 251;

        bool Settled(Place q) { foreach (var s in ix.w.sites) if ((s.gate || !string.IsNullOrEmpty(s.host)) && (s.x - q.x) * (s.x - q.x) + (s.z - q.z) * (s.z - q.z) < 26 * 26) return true; return false; }
        static float Along(Site s, Vector3 p, out float off) { float x = p.x - s.gx, z = p.z - s.gz; off = Mathf.Abs(x * s.gdx + z * s.gdz); return Mathf.Abs(x * s.gdz - z * s.gdx); }
        /// Right in front of an open gate, where no pole may stand.
        bool Mouth(Vector3 p) { foreach (var s in ix.w.sites) if (s.gate && Along(s, p, out float off) < s.gw * .5f + 1.6f && off < 14) return true; return false; }
        bool AtGate(Vector3 p) { foreach (var s in here) if (Along(s, p, out float off) < s.gw * .5f + 2 + Mathf.Max(s.left, s.right) && off < 7) return true; foreach (var s in fronts) { float x = p.x - s.fx, z = p.z - s.fz, away = x * s.fdx + z * s.fdz; if (away > -1 && away < 16 && Mathf.Abs(x * s.fdz - z * s.fdx) < s.fw + 1) return true; } return false; }
        readonly List<Site> here = new List<Site>(), fronts = new List<Site>();

        void Civic(Building b, List<Site> all)
        {
            var s = all[0]; int n = b.pts.Length / 2; var f = Edge(b, Mathf.Clamp(s.front, 0, n - 1)); uint h = Geo.Hash(s.name); float F = Court(f, 12, 1f); Apron(f, Mathf.Min(F, 9));
            switch (s.kind)
            {
                case "school": case "college": School(b, s, f, h, F); break;
                case "hospital": Hospital(b, s, f, h, F); break;
                case "police": case "office": Station(b, s, f, h, F); break;
                case "cinema": Cinema(b, s, f, F); break;
                case "hall": case "sport": Hall(b, s, f, h, F); break;
                case "market": case "depot": Sheds(b, s, f, F); break;
                case "church": Church(b, s, f); break;
                case "station": Halt(b, s, f); break;
                default: Store(b, s, f, h, F, all.Count); break;
            }
            // the others in the same building: other known places in a column, and mapped shops at street level
            float y = b.height * .5f; for (int i = 1; i < all.Count && i < 4; i++) { float w = Mathf.Min(f.W * .42f, 6); Plate(f, f.W - w * .5f - .4f, Mathf.Max(4.6f, y) - (i - 1) * (w * .25f + .3f), 1.05f, w, all[i].cell); }
            int k = 0; foreach (var q in ix.Named(b)) { if (q.cell < 0 || k > 2 || all.Exists(a => (a.x - q.x) * (a.x - q.x) + (a.z - q.z) * (a.z - q.z) < 26 * 26)) continue; float w = Mathf.Min(4.4f, f.W / 3 - .3f); if (w < 1.8f) break; Named(f.P(f.W * (k * 2 + 1) / 6, 2.75f, 1.02f), f.dir, w, q.cell); k++; }
        }

        static T Of<T>(T[] all, uint h) => all[h % (uint)all.Length];
        void Flag(in Front f, float s, float o)
        {
            Bar(d.Far(Mat.Concrete), f, s - .6f, s + .6f, 0, .35f, o - .6f, o + .6f, Grey); Bar(d.Far(Mat.Metal), f, s - .035f, s + .035f, .35f, 8, o - .035f, o + .035f, C(206, 208, 208)); var c = new[] { C(28, 120, 52), C(240, 240, 236), C(236, 130, 34) }; for (int i = 0; i < 3; i++) Bar(d.Near(Mat.Paint), f, s + .04f, s + 1.5f, 6.9f + i * .32f, 7.22f + i * .32f, o - .012f, o + .012f, c[i]); d.posts.Add((W3(f.P(s, 0, o)), .25f, 6));
        }
        /// Round-topped shade trees do not suit a forecourt; two tall palms do.
        void Palms(in Front f, float o) { if (o < 4.5f) return; foreach (float s in new[] { 1.4f, f.W - 1.4f }) if (ix.RoadGap(new Vector2(W3(f.P(s, 0, o)).x, W3(f.P(s, 0, o)).z)) > 1.2f) d.Put(Prop.Palm, W3(f.P(s, 0, o)), s * 50, .55f); }

        /// Rows of classrooms behind open corridors, a stair tower with the name on it, the flag in the yard.
        void School(Building b, Site s, in Front f, uint h, float F)
        {
            float W = f.W; int N = Mathf.Clamp(Mathf.Max(b.levels, s.kind == "college" ? 3 : 2), 2, 6); const float S = 3.4f; float H = N * S; b.height = H; var body = Of(new[] { C(240, 230, 204), C(240, 238, 230), C(236, 218, 180), C(230, 236, 232) }, h); var tone = Of(new[] { C(132, 40, 42), C(38, 74, 136), C(34, 104, 74), C(170, 84, 50), C(196, 130, 40) }, h / 7);
            Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint); int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.5f)); float dep = Mathf.Min(2, F - .9f), bay = W / bays; bool deep = dep > 1.1f; if (!deep) dep = .4f; Face(f, 0, W, 0, H, .005f, 1, bays, N, body, h % 97 / 97f);
            for (int j = 0; j <= N; j++) { float y = j * S; if (j > 0) Bar(pt, f, -.05f, W + .05f, y - .18f, y + .02f, 0, dep, j == N ? tone : White); if (j > 0 && j < N) { Bar(pt, f, 0, W, y, y + .95f, dep - .14f, dep, tone); for (int i = 0; i < bays; i++) Bar(d.Near(Mat.Paint), f, i * bay + .55f, (i + 1) * bay - .55f, y + .2f, y + .75f, dep, dep + .03f, body); } }
            Bar(pt, f, 0, W, 0, .3f, 0, deep ? dep : .1f, C(150, 144, 134)); if (deep) for (int i = 0; i <= bays; i++) { float x = Mathf.Clamp(i * bay, .16f, W - .16f); Bar(pt, f, x - .16f, x + .16f, 0, H, dep - .34f, dep - .02f, body); Bar(d.Near(Mat.Paint), f, x - .18f, x + .18f, 0, 1.1f, dep - .36f, dep, tone); d.posts.Add((W3(f.P(x, 0, dep - .18f)), .22f, 3)); }
            float tw = Mathf.Clamp(W * .2f, 2.6f, 6), a = W * .5f - tw * .5f, c = W * .5f + tw * .5f, bw = Mathf.Min(W * .62f, s.kind == "college" ? 15 : 12), top = H + bw * .25f + .9f; if (W > 9) { Bar(pt, f, a, c, 3, top, 0, dep + .4f, tone); foreach (float x in new[] { a, c - .4f }) Bar(pt, f, x, x + .4f, 0, 3, 0, dep + .4f, tone); Face(f, a + .8f, c - .8f, 3.6f, H - .5f, dep + .43f, Tint, 2, N - 1, C(64, 88, 104), .4f); Bar(pt, f, a + .5f, c - .5f, 0, 2.9f, .02f, .06f, C(40, 34, 32)); } Plate(f, W * .5f, H + .35f, dep + .66f, bw, s.cell);
            if (F > 6) { Flag(f, W * .5f + tw * .5f + 2.4f, Mathf.Min(F - 1.4f, 6.4f)); Palms(f, F - 1.5f); } for (float x = 1; x < W * .3f; x += 1.3f) if (deep && F > 5) d.Put(Prop.Hedge, W3(f.P(x, 0, dep + .8f)), Yaw(f.dir));
        }

        /// White floors with coloured bands, a glazed centre, a porch for ambulances and a green cross on the corner.
        void Hospital(Building b, Site s, in Front f, uint h, float F)
        {
            float W = f.W; int N = Mathf.Clamp(Mathf.Max(b.levels, 3), 3, 9); const float S = 3.35f; float H = N * S; b.height = H; var body = Of(new[] { C(242, 243, 242), C(236, 240, 242), C(244, 240, 232) }, h); var tone = Of(new[] { C(20, 122, 132), C(34, 92, 160), C(30, 128, 88), C(176, 48, 58) }, h / 5); Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint); int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.2f));
            Face(f, 0, W, S, H, .005f, 1, bays, N - 1, body, h % 89 / 89f); Face(f, .4f, W - .4f, .25f, S - .55f, .04f, Tint, Mathf.Max(3, Mathf.RoundToInt(W / 1.5f)), 1, C(84, 112, 120), .2f); Bar(pt, f, 0, W, 0, .25f, 0, .1f, C(120, 122, 122)); Bar(pt, f, 0, W, S - .55f, S + .1f, 0, .5f, tone);
            float g0 = W * .36f, g1 = W * .64f; Face(f, g0, g1, S + .1f, H + .3f, .34f, 4, 3, N, C(70, 120, 140), .55f); foreach (float x in new[] { g0, g1 }) Bar(pt, f, x - .22f, x + .22f, S + .1f, H + .9f, 0, .5f, tone); for (int j = 2; j <= N; j++) foreach (var (p, q) in new[] { (0f, g0 - .22f), (g1 + .22f, W) }) Bar(pt, f, p, q, j * S - .3f, j * S - .05f, 0, .32f, j == N ? tone : Shade(body, .93f));
            float bw = Mathf.Min(W * .92f, 14); Plate(f, W * .5f, H + .25f, .62f, bw, s.cell); if (N > 3) Plate(f, W * .5f, S + .15f, .82f, Mathf.Min(W * .5f, 7), s.cell);
            float r = Mathf.Min(4.2f, F - 1.2f); if (r > 1.6f && W > 9) { float a = W * .5f - 3.4f, c = W * .5f + 3.4f; Bar(pt, f, a, c, S - .1f, S + .3f, 0, r, tone); foreach (float x in new[] { a + .3f, c - .3f }) { Bar(pt, f, x - .16f, x + .16f, 0, S - .1f, r - .5f, r - .18f, White); d.posts.Add((W3(f.P(x, 0, r - .34f)), .22f, 3)); } Plate(f, W * .5f, S - .72f, r + .1f, 2.6f, Emergency); }
            // the cross stands out from the corner, seen from both ways along the road
            { var green = C(16, 150, 84); float y = Mathf.Min(H - 2.2f, 8.6f), x = W - .35f, o = Mathf.Min(1.5f, F - .3f); Bar(d.Far(Mat.Metal), f, x - .04f, x + .04f, y + .82f, y + .9f, 0, o, Dark); Bar(pt, f, x - .1f, x + .1f, y, y + 1.8f, o - .28f, o + .28f, green); Bar(pt, f, x - .1f, x + .1f, y + .62f, y + 1.18f, o - .9f, o + .9f, green); }
            if (F > 5) { d.Put(Prop.Van, W3(f.P(W * .16f + 1.4f, .02f, Mathf.Min(F - 1.4f, 4.4f))), Yaw(f.dir)); Parked(f, W * .72f, W - .4f, Mathf.Min(F - 1.2f, 4.6f), h, .2f); } else if (F > 3.2f) Parked(f, .5f, W * .3f, F - 1.1f, h, .25f);
        }

        /// Police station: two cream floors between blue and red bands, a porch with the name and barricades in front. Other offices have the same shape in one quiet colour.
        void Station(Building b, Site s, in Front f, uint h, float F)
        {
            bool law = s.kind == "police"; float W = f.W; int N = Mathf.Clamp(b.levels, 2, law ? 3 : 5); const float S = 3.5f; float H = N * S; b.height = H; var body = law ? C(240, 232, 208) : Of(new[] { C(232, 224, 200), C(226, 228, 222), C(236, 214, 178) }, h); var blue = law ? C(24, 48, 118) : Of(new[] { C(120, 58, 44), C(66, 84, 96), C(40, 92, 72) }, h / 3); var red = law ? C(186, 30, 36) : Shade(blue, 1.25f); Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint); int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.3f));
            Face(f, 0, W, 0, H, .005f, 1, bays, N, body, h % 83 / 83f); Bar(pt, f, 0, W, 0, .85f, 0, .06f, blue); Bar(pt, f, 0, W, .85f, 1.05f, 0, .07f, red); Bar(pt, f, -.05f, W + .05f, H - .15f, H + .55f, 0, .4f, blue); Bar(pt, f, -.05f, W + .05f, H + .55f, H + .82f, 0, .42f, red); for (int j = 1; j < N; j++) Bar(pt, f, 0, W, j * S - .12f, j * S + .12f, 0, .55f, Shade(body, .94f));
            float r = Mathf.Clamp(F - 1.4f, .8f, 4), half = Mathf.Min(W * .3f, 3.6f), m = W * .5f; Bar(pt, f, m - half, m + half, 3.05f, 3.45f, 0, r, blue); Bar(pt, f, m - half, m + half, 3.45f, 3.62f, 0, r + .04f, red); if (r > 1.5f) foreach (float x in new[] { m - half + .25f, m + half - .25f }) { Bar(pt, f, x - .2f, x + .2f, 0, 3.05f, r - .5f, r - .1f, body); Bar(pt, f, x - .22f, x + .22f, 0, .85f, r - .52f, r - .08f, blue); d.posts.Add((W3(f.P(x, 0, r - .3f)), .28f, 3)); } Bar(pt, f, m - 1, m + 1, 0, 2.5f, .02f, .07f, C(58, 40, 30)); Plate(f, m, 3.66f, r + .12f, Mathf.Min(half * 2, 6.6f), s.cell);
            if (F > 5) { Flag(f, m + half + 2, F - 1.6f); if (law) { foreach (float x in new[] { .4f, W - 2.4f }) Barricade(W3(f.P(x, 0, F - .5f)), W3(f.P(x + 1.85f, 0, F - .5f)), x < 1 ? 245 : 246); d.Put(Prop.Suv, W3(f.P(Mathf.Max(2.6f, m - half - 3.2f), .02f, F - 2.6f)), Yaw(f.dir)); } } if (F > 3) Parked(f, m + half + .6f, W - .5f, 2.2f, h, .2f);
        }

        /// Shop, supermarket or restaurant: glass at street level, a deep band in the colour of its board, glass and plain panels above.
        void Store(Building b, Site s, in Front f, uint h, float F, int count)
        {
            float W = f.W; int N = Mathf.Clamp(b.levels, 1, 6); const float S = 3.7f; float H = Mathf.Max(N * S, 5.4f); b.height = H; string n = s.name.ToLowerInvariant(); var tone = C(150, 28, 36); foreach (var (k, c) in Brands) if (n.StartsWith(k)) { tone = c; break; } var body = Of(new[] { C(232, 232, 228), C(214, 214, 210), C(236, 226, 206) }, h); Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint);
            Face(f, 0, W, 0, H, .005f, -1, 1, 1, body, .3f); Shop(f, .35f, W - .35f, .15f, S - .75f, s.kind == "food" ? 181 : 34, C(86, 98, 104)); Bar(pt, f, 0, W, 0, .15f, 0, .3f, C(130, 130, 128)); Bar(pt, f, -.1f, W + .1f, S - .75f, S + 1.05f, 0, .85f, tone); float bw = Mathf.Min(W * .8f, 6.8f); Plate(f, count > 1 ? Mathf.Min(W * .5f, bw * .5f + .4f) : W * .5f, S - .68f, .98f, bw, s.cell, false);
            if (N > 1) { int m = Mathf.Max(1, Mathf.RoundToInt(W / 5)); for (int i = 0; i < m; i++) { float a = W * i / m + .3f, c = W * (i + 1) / m - .3f; Face(f, a, c, S + 1.4f, H - .5f, .04f, Tint, 3, Mathf.Max(1, N - 1), C(76, 104, 118), i * .21f % 1); Bar(pt, f, c, c + .6f, S + 1.05f, H + .8f, 0, .4f, i % 2 == 0 ? body : tone); } Bar(pt, f, 0, W, H - .4f, H + .1f, 0, .45f, tone); if (W > 12 || N > 3) Plate(f, W * .5f, H + .2f, .5f, Mathf.Min(W * .7f, 12), s.cell); }
            if (F > 3) Parked(f, .6f, W * .42f, Mathf.Min(F - 1, 4), h, .15f); if (F > 6) { d.Put(Prop.Hatch, W3(f.P(W * .72f, .02f, F - 2)), Yaw(f.nrm)); Palms(f, F - 1.2f); }
        }
        static readonly (string, Color32)[] Brands = { ("decathlon", C(20, 88, 180)), ("dmart", C(14, 104, 62)), ("star", C(200, 40, 44)), ("ratnadeep", C(196, 32, 40)), ("r.s.", C(140, 24, 60)), ("zudio", C(26, 26, 28)), ("reliance", C(176, 28, 44)), ("heritage", C(16, 106, 58)), ("pista", C(28, 92, 46)), ("mcdonald", C(188, 26, 30)), ("pizza", C(186, 24, 34)), ("subway", C(14, 108, 60)), ("domino", C(16, 88, 158)), ("spencer", C(226, 104, 28)), ("more", C(230, 96, 24)), ("vijetha", C(18, 132, 78)), ("toyota", C(190, 26, 34)), ("maruti", C(30, 54, 128)), ("food", C(38, 110, 60)), ("titan", C(22, 40, 84)) };

        /// Single-screen theatre: a tall closed front with fins, the name across it, boards for what is on and a long canopy over the ticket windows.
        void Cinema(Building b, Site s, in Front f, float F)
        {
            float W = f.W, H = Mathf.Max(b.height, 12.5f); b.height = H; var body = C(222, 204, 170); var tone = C(140, 30, 42); Shell(b, H, 3, body, s.front); var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H + .8f, .005f, -1, 1, 1, body, .3f); for (float x = .5f; x < W; x += 1.9f) Bar(pt, f, x - .12f, x + .12f, 4.9f, H + 1, 0, .45f, Shade(body, 1.06f)); Bar(pt, f, 0, W, H + .7f, H + 1.15f, 0, .6f, tone);
            float bw = Mathf.Min(W * .8f, 15), by = H - bw * .25f - .2f; Bar(pt, f, W * .5f - bw * .5f - .5f, W * .5f + bw * .5f + .5f, by - .4f, by + bw * .25f + .4f, 0, .6f, tone); Plate(f, W * .5f, by, .72f, bw, s.cell); float pw = Mathf.Min(W * .4f, 6.4f); if (by - 5.2f > pw * .25f) foreach (float k in new[] { .27f, .73f }) Plate(f, W * k, 5.25f, .66f, pw, Showing);
            float r = Mathf.Clamp(F - 1, 1, 3.4f); Bar(pt, f, 0, W, 3.9f, 4.75f, 0, r, tone); for (float x = .3f; x < W; x += .5f) Bar(d.Near(Mat.Metal), f, x - .06f, x + .06f, 4.05f, 4.17f, r, r + .05f, C(255, 226, 150)); Bar(pt, f, 0, W, 0, 1, 0, .08f, C(112, 58, 46)); for (int i = 0; i < 3; i++) { float x = W * (.12f + i * .1f); Bar(pt, f, x - .5f, x + .5f, 1.1f, 2.1f, .02f, .1f, C(28, 26, 26)); } Plate(f, W * .22f, 2.35f, .14f, Mathf.Min(3.2f, W * .28f), Tickets); Bar(pt, f, W * .45f, W * .78f, .1f, 3, .02f, .09f, C(46, 40, 38)); for (float x = W * .45f; x < W * .78f; x += .5f) Bar(d.Near(Mat.Metal), f, x, x + .05f, .1f, 3, .09f, .14f, C(150, 150, 150));
            if (r > 2) for (float x = 1; x < W; x += Mathf.Max(4, W / 5)) { Bar(pt, f, x - .15f, x + .15f, 0, 3.9f, r - .4f, r - .1f, White); d.posts.Add((W3(f.P(x, 0, r - .25f)), .2f, 3.5f)); } if (F > 5) { Parked(f, 1, W * .45f, F - 1.2f, Geo.Hash(s.name), .05f); Parked(f, W * .55f, W - 1, F - 1.2f, Geo.Hash(s.name) + 1, .2f); }
        }

        /// Function hall: a pillared portico with the name on it, arched glass behind, strings of lights down the front.
        void Hall(Building b, Site s, in Front f, uint h, float F)
        {
            float W = f.W, H = Mathf.Max(b.height, 8.4f); int N = Mathf.Max(2, Mathf.RoundToInt(H / 3.6f)); b.height = H; bool sport = s.kind == "sport"; var body = sport ? C(214, 222, 226) : Of(new[] { C(240, 228, 196), C(238, 234, 224), C(232, 212, 172) }, h); var tone = sport ? C(28, 88, 142) : Of(new[] { C(176, 126, 46), C(128, 46, 40), C(90, 60, 110) }, h / 3); Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, body, .3f);
            int bays = Mathf.Max(3, Mathf.RoundToInt(W / 4.4f)) | 1; float bay = W / bays, r = Mathf.Clamp(F - 1.2f, .7f, 3.6f); for (int i = 0; i < bays; i++) { float a = i * bay + .8f, c = (i + 1) * bay - .8f; Face(f, a, c, .3f, 4.2f, .03f, Tint, 3, 1, C(92, 88, 78), i * .3f % 1); Bar(pt, f, a - .2f, c + .2f, 4.2f, 4.5f, 0, .16f, tone); if (H > 7.5f) Face(f, a, c, 5.9f, H - .8f, .03f, Tint, 3, 1, C(96, 108, 112), i * .17f % 1); }
            Bar(pt, f, -.1f, W + .1f, 4.7f, 5.35f, 0, r, body); Bar(pt, f, -.15f, W + .15f, 5.35f, 5.55f, 0, r + .1f, tone); Bar(pt, f, -.1f, W + .1f, H + .1f, H + .9f, 0, .4f, tone); if (r > 1.4f) for (int i = 0; i <= bays; i++) { float x = Mathf.Clamp(i * bay, .4f, W - .4f); var p = f.P(x, 0, r - .5f); d.Far(Mat.Paint).Drum(p, .3f, 4.7f, 12, White); Bar(pt, f, x - .42f, x + .42f, 0, .4f, r - .92f, r - .08f, tone); d.posts.Add((W3(p), .36f, 4)); } Bar(pt, f, 0, W, 0, .22f, 0, r, C(170, 160, 146));
            float bw = Mathf.Min(W * .7f, 12); Bar(pt, f, W * .5f - bw * .5f - .6f, W * .5f + bw * .5f + .6f, 5.55f, 5.9f + bw * .25f, r - .5f, r - .1f, tone); Plate(f, W * .5f, 5.7f, r + .05f, bw, s.cell); if (!sport) for (float x = .6f; x < W; x += 1.2f) for (float y = 6.2f; y < H; y += .55f) Bar(d.Near(Mat.Metal), f, x - .03f, x + .03f, y, y + .06f, .42f, .48f, C(255, 224, 150)); if (F > 5) { Palms(f, F - 1.4f); d.Put(Prop.Sedan, W3(f.P(W * .25f, .02f, F - 2.2f)), Yaw(f.dir)); }
        }

        /// Market or bus depot: open sheds of steel and tin along the front, produce below them or shutters behind them.
        void Sheds(Building b, Site s, in Front f, float F)
        {
            bool depot = s.kind == "depot"; float W = f.W, H = Mathf.Max(b.height, 5); b.height = H; int N = Mathf.Max(1, b.levels); var body = depot ? C(222, 214, 196) : C(228, 222, 196); var tone = depot ? C(172, 34, 38) : C(32, 112, 62); Shell(b, H, N, body, s.front); var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, N > 1 ? 1 : -1, Mathf.Max(2, Mathf.RoundToInt(W / 3.4f)), N, body, .4f); Bar(pt, f, 0, W, H - .1f, H + .75f, 0, .3f, tone); int n = Mathf.Max(2, Mathf.RoundToInt(W / 4.6f)); float w = W / n;
            for (int i = 0; i < n; i++) { float a = i * w + .35f, c = (i + 1) * w - .35f; d.Far(Mat.Shutter).Panel(f.P(a, .1f, .05f), f.P(a, 3, .05f), f.P(c, 3, .05f), f.P(c, .1f, .05f), depot ? C(120, 128, 132) : Of(Shutters, (uint)i * 7 + 1)); }
            float r = Mathf.Min(5, F - .8f); if (r > 1.5f) { var tin = d.Far(Mat.Iron); Vector3 A = f.P(-.2f, 4.3f, 0), B = f.P(W + .2f, 4.3f, 0), C2 = f.P(W + .2f, 3.35f, r), D = f.P(-.2f, 3.35f, r); tin.Panel(B, C2, D, A, C(176, 184, 188)); tin.Panel(A, D, C2, B, C(120, 124, 126)); for (int i = 0; i <= n; i++) { float x = Mathf.Clamp(i * w, .1f, W - .1f); Bar(d.Far(Mat.Metal), f, x - .06f, x + .06f, 0, 3.4f, r - .22f, r - .1f, tone); d.posts.Add((W3(f.P(x, 0, r - .16f)), .1f, 3)); }
                if (!depot) for (int i = 0; i < n; i++) { var p = W3(f.P((i + .5f) * w, .02f, r * .55f)); if (i % 3 == 0) d.Put(Prop.Fruit, p, Yaw(f.nrm)); else for (int k = 0; k < 4; k++) d.Put(k % 2 == 0 ? Prop.Crate : Prop.CrateB, p + f.dir * (k * .62f - 1), k * 7); d.posts.Add((p, .9f, 1.4f)); } }
            float bw = Mathf.Min(W * .75f, 11); Plate(f, W * .5f, H + .1f, .5f, bw, s.cell); if (depot && F > 5) Parked(f, 1, W * .4f, F - 1, 77, .3f);
        }

        /// Nave with a pitched tiled roof, pointed windows and a belfry over the door.
        void Church(Building b, Site s, in Front f)
        {
            float W = f.W; int n = b.pts.Length / 2; var wall = C(240, 238, 230); var trim = C(150, 62, 50); const float H = 6.4f; b.height = H; if (n != 4) { Shell(b, H, 2, wall); Plate(f, W * .5f, H - 1.6f, .3f, Mathf.Min(W * .8f, 6), s.cell); d.Put(Prop.Steeple, W3(f.P(W * .5f, H, -2)), Yaw(f.nrm), .8f); return; }
            var pt = d.Far(Mat.Paint); var tile = d.Far(Mat.Iron); int k0 = s.front; for (int i = 0; i < 4; i++) { var g = Edge(b, i); d.walls.Add(new Skyline.Wall { a = g.a, b = g.c, top = H }); d.solid.Panel(g.P(0, 0, 0), g.P(0, H, 0), g.P(g.W, H, 0), g.P(g.W, 0, 0), White); Face(g, 0, g.W, 0, H, 0, -1, 1, 1, wall, .3f); Bar(pt, g, 0, g.W, 0, .6f, 0, .12f, Shade(wall, .8f)); if (((i - k0) & 1) == 0) continue; for (float x = 2.2f; x < g.W - 1.4f; x += 3) { Bar(pt, g, x - .75f, x + .75f, 1.5f, 4.4f, 0, .1f, trim); Face(g, x - .55f, x + .55f, 1.7f, 4.2f, .12f, Tint, 2, 2, C(70, 92, 120), x * .1f % 1); Bar(pt, g, x + 1.35f, x + 1.65f, 0, 5, 0, .5f, Shade(wall, .94f)); } }
            float D = Vector2.Distance(Edge(b, (k0 + 1) % 4).a, Edge(b, (k0 + 1) % 4).c), R = H + W * .55f; Vector3 A = f.P(-.5f, H - .2f, .4f), M = f.P(W * .5f, R, .4f), B = f.P(W + .5f, H - .2f, .4f), A2 = f.P(-.5f, H - .2f, -D - .4f), M2 = f.P(W * .5f, R, -D - .4f), B2 = f.P(W + .5f, H - .2f, -D - .4f); var red = C(158, 78, 58); tile.Panel(A2, M2, M, A, red); tile.Panel(B, M, M2, B2, red); tile.Panel(A, M, M2, A2, Shade(red, .6f)); tile.Panel(B2, M2, M, B, Shade(red, .6f)); foreach (float o in new[] { 0f, -D }) { Vector3 a = f.P(0, H - .05f, o), t = f.P(W * .5f, R - .3f, o), c = f.P(W, H - .05f, o); pt.Quad(a, t, t, c, default, default, default, default, default, wall); pt.Quad(c, t, t, a, default, default, default, default, default, wall); }
            Bar(pt, f, W * .5f - 1.5f, W * .5f + 1.5f, 0, 3.7f, 0, .3f, trim); Bar(pt, f, W * .5f - 1.1f, W * .5f + 1.1f, 0, 3.3f, .3f, .36f, C(84, 52, 34)); Plate(f, W * .5f, 4.1f, .3f, Mathf.Min(W * .78f, 6), s.cell); d.Put(Prop.Steeple, W3(f.P(W * .5f, R - 1.5f, -2.2f)), Yaw(f.nrm), .85f);
        }

        // ---------------------------------------------------------------- railway stations

        /// Station house: one long floor under a tin veranda, cream over maroon as the railway paints them.
        void Halt(Building b, Site s, in Front f)
        {
            const float H = 4.3f; b.height = H; float W = f.W; var body = C(240, 224, 180); var tone = C(128, 44, 40); Shell(b, H, 1, body, 0, 2); var pt = d.Far(Mat.Paint); foreach (int i in new[] { 0, 2 })
            {
                var g = Edge(b, i); Face(g, 0, g.W, 0, H, .005f, -1, 1, 1, body, .3f); Bar(pt, g, 0, g.W, 0, 1, 0, .06f, tone); int n = Mathf.Max(3, Mathf.RoundToInt(g.W / 3)); float w = g.W / n; for (int k = 0; k < n; k++) { float x = (k + .5f) * w; bool door = k % 2 == 1; Bar(pt, g, x - .62f, x + .62f, door ? 0 : 1.1f, 2.5f, .02f, .09f, C(236, 236, 230)); Bar(pt, g, x - .5f, x + .5f, door ? 0 : 1.2f, 2.4f, .09f, .12f, door ? C(44, 74, 60) : C(52, 66, 74)); }
                var tin = d.Far(Mat.Iron); Vector3 A = g.P(-.4f, 3.5f, 0), B = g.P(g.W + .4f, 3.5f, 0), C2 = g.P(g.W + .4f, 2.9f, 2.1f), D = g.P(-.4f, 2.9f, 2.1f); tin.Panel(B, C2, D, A, C(150, 88, 74)); tin.Panel(A, D, C2, B, C(104, 66, 58)); for (int k = 0; k <= n; k += 2) { float x = Mathf.Clamp(k * w, .1f, g.W - .1f); Bar(d.Far(Mat.Metal), g, x - .05f, x + .05f, 0, 2.95f, 1.9f, 2, tone); d.posts.Add((W3(g.P(x, 0, 1.95f)), .1f, 3)); } Plate(g, g.W * .5f, H - .3f, .25f, Mathf.Min(6.4f, g.W * .5f), s.cell); Plate(g, g.W * .24f, 2.52f, .13f, 1.7f, Tickets, false);
            }
        }

        /// Platforms of the known stations, laid with the track so that they follow its height.
        void Platforms()
        {
            float S = ix.w.tileSize; foreach (var s in ix.w.sites)
            {
                if (!s.platform || Mathf.Abs(s.px - O.x - S * .5f) > S * .5f + 80 || Mathf.Abs(s.pz - O.z - S * .5f) > S * .5f + 80) continue; var way = new Vector2(s.pdx, s.pdz); var u = new Vector2(-way.y, way.x); var c = new Vector2(s.px, s.pz) + way * 2; var whole = new Front(c - u * s.pw * .5f, c + u * s.pw * .5f, O); if (Vector3.Dot(whole.nrm, new Vector3(way.x, 0, way.y)) < 0) whole = new Front(whole.c, whole.a, O); // o = 0 is the edge at the track, the platform lies behind it
                var f = whole; var con = d.Far(Mat.Concrete); var pt = d.Far(Mat.Paint); int n = Mathf.Max(3, Mathf.RoundToInt(f.W / 6)); float w = f.W / n; bool Mine(float x) { var p = W3(f.P(x, 0, -2)); return p.x >= O.x && p.x < O.x + S && p.z >= O.z && p.z < O.z + S; }
                for (int i = 0; i < n; i++)
                {
                    float a = i * w, e = a + w, m = a + w * .5f; if (!Mine(m)) continue; Bar(con, f, a, e, -3, .78f, -4, 0, C(172, 168, 160)); d.Far(Mat.Paver).Panel(f.P(e, .79f, -4), f.P(e, .79f, 0), f.P(a, .79f, 0), f.P(a, .79f, -4), C(196, 190, 180)); Bar(pt, f, a, e, .785f, .8f, -.75f, -.6f, C(236, 200, 40)); Bar(pt, f, a, e, .55f, .78f, 0, .02f, i % 2 == 0 ? White : C(150, 40, 38)); var g = new Front(f.c, f.a, O);
                    d.solid.Panel(f.P(a, 0, 0), f.P(a, .8f, 0), f.P(e, .8f, 0), f.P(e, 0, 0), White); d.solid.Panel(f.P(e, 0, -4), f.P(e, .8f, -4), f.P(a, .8f, -4), f.P(a, 0, -4), White); d.solid.Panel(f.P(e, .8f, -4), f.P(e, .8f, 0), f.P(a, .8f, 0), f.P(a, .8f, -4), White);
                    if (i % 3 == 1) { foreach (float x in new[] { m - 2.2f, m + 2.2f }) { Bar(d.Far(Mat.Metal), f, x - .07f, x + .07f, .78f, 4, -2.3f, -2.16f, C(52, 88, 130)); d.posts.Add((W3(f.P(x, 0, -2.2f)), .12f, 4)); } var tin = d.Far(Mat.Iron); Vector3 A = f.P(m - 3, 4.4f, -4), B = f.P(m + 3, 4.4f, -4), C2 = f.P(m + 3, 3.9f, -.5f), D = f.P(m - 3, 3.9f, -.5f); tin.Panel(B, C2, D, A, C(96, 134, 170)); tin.Panel(A, D, C2, B, C(80, 90, 100)); Bar(d.Near(Mat.Paint), f, m - 1.2f, m + 1.2f, 1.2f, 1.28f, -3.2f, -2.75f, C(150, 60, 46)); foreach (float x in new[] { m - 1, m + 1 }) Bar(d.Near(Mat.Paint), f, x - .06f, x + .06f, .78f, 1.2f, -3.1f, -2.85f, Grey); }
                    if (i == 0 || i == n - 1) { foreach (float x in new[] { m - 1.7f, m + 1.7f }) { Bar(con, f, x - .12f, x + .12f, .78f, 3.6f, -3.5f, -3.26f, C(214, 206, 186)); d.posts.Add((W3(f.P(x, 0, -3.4f)), .16f, 3)); } Plate(f, m, 2.35f, -3.22f, 4, s.cell); Plate(g, f.W - m, 2.35f, 3.56f, 4, s.cell); }
                }
            }
        }

        // ---------------------------------------------------------------- gates

        /// Gates of the known places near this tile: the neighbours only keep their trees and stalls away.
        void Gates()
        {
            float S = ix.w.tileSize; foreach (var s in ix.w.sites)
            {
                // nothing grows or parks by chance right before the front
                if (s.fw > 0 && s.fx > O.x - 50 && s.fx < O.x + S + 50 && s.fz > O.z - 50 && s.fz < O.z + S + 50) { fronts.Add(s); for (float x = -s.fw + 1; x < s.fw; x += 3.6f) foreach (float y in new[] { 3.4f, 8f }) taken.Add(new Vector3(s.fx + s.fdz * x + s.fdx * y, s.fz - s.fdx * x + s.fdz * y, 3)); }
                if (!s.gate || s.gx < O.x - 40 || s.gx > O.x + S + 40 || s.gz < O.z - 40 || s.gz > O.z + S + 40) continue; here.Add(s); var o = new Vector2(s.gdx, s.gdz); var u = new Vector2(-o.y, o.x); var c = new Vector2(s.gx, s.gz); var f = new Front(c - u * s.gw * .5f, c + u * s.gw * .5f, O); bool turned = Vector3.Dot(f.nrm, new Vector3(o.x, 0, o.y)) < 0; if (turned) f = new Front(f.c, f.a, O); float l = turned ? s.right : s.left, r = turned ? s.left : s.right;
                // the wall beside the gate ends before a side road
                bool Off(float x) { var p = W3(f.P(x, 0, 0)); return ix.RoadGap(new Vector2(p.x, p.z)) > .9f; } float Reach(float from, float way, float far) { float at = 0; while (at + .5f <= far && Off(from + way * (at + .5f))) at += .5f; return at < far - .5f ? Mathf.Max(0, at - .5f) : far; } l = Reach(-1, -1, l); r = Reach(s.gw + 1, 1, r);
                for (float x = -1.5f - l; x <= s.gw + 1.5f + r; x += 2.4f) { var p = W3(f.P(x, 0, 0)); taken.Add(new Vector3(p.x, p.z, 2)); } if (ix.TileAt(s.gx, s.gz) != d.key) continue;
                uint h = Geo.Hash(s.name); bool law = s.kind == "police", park = s.kind == "park"; float W = s.gw; var pt = d.Far(Mat.Paint); var body = law ? C(240, 232, 208) : park ? C(196, 176, 140) : Of(new[] { C(236, 222, 190), C(232, 230, 222), C(222, 196, 158) }, h); var tone = law ? C(24, 48, 118) : park ? C(48, 96, 52) : Of(new[] { C(132, 40, 42), C(38, 74, 136), C(34, 104, 74), C(150, 92, 40) }, h / 7);
                foreach (float x in new[] { -1f, W }) { Bar(pt, f, x, x + 1, 0, 4.7f, -.5f, .5f, body); Bar(pt, f, x - .06f, x + 1.06f, 0, .7f, -.56f, .56f, tone); d.posts.Add((W3(f.P(x + .5f, 0, 0)), .62f, 5)); d.solid.Panel(f.P(x, 0, .5f), f.P(x, 4, .5f), f.P(x + 1, 4, .5f), f.P(x + 1, 0, .5f), White); } float bw = Mathf.Min(W + .4f, 6.6f), bh = bw * .25f; Bar(pt, f, -1.25f, W + 1.25f, 4.7f, 5 + bh + .25f, -.38f, .38f, tone); Bar(pt, f, -1.4f, W + 1.4f, 5 + bh + .25f, 5 + bh + .45f, -.52f, .52f, law ? C(186, 30, 36) : body); Plate(f, W * .5f, 4.9f, .5f, bw, s.cell);
                // both leaves stand open
                foreach (float x in new[] { .06f, W - .12f }) { var m = d.Near(Mat.Metal); foreach (float y in new[] { .15f, 1.25f, 2.35f }) Bar(m, f, x, x + .06f, y, y + .07f, -W * .46f, -.5f, C(44, 46, 50)); for (float z = -W * .46f; z < -.5f; z += .28f) Bar(m, f, x + .01f, x + .05f, .15f, 2.4f, z, z + .035f, C(44, 46, 50)); }
                foreach (var (a, e) in new[] { (-1 - l, -1f), (W + 1, W + 1 + r) }) { if (e - a < 1) continue; Bar(d.Far(Mat.Concrete), f, a, e, 0, 1.9f, -.14f, .1f, body); Bar(pt, f, a, e, 1.9f, 2.02f, -.2f, .16f, tone); Bar(pt, f, a, e, 0, .5f, .1f, .13f, tone); d.solid.Panel(f.P(a, 0, .1f), f.P(a, 2, .1f), f.P(e, 2, .1f), f.P(e, 0, .1f), White); d.solid.Panel(f.P(e, 0, -.14f), f.P(e, 2, -.14f), f.P(a, 2, -.14f), f.P(a, 0, -.14f), White); }
                float road = Mathf.Max(.5f, ix.RoadGap(c)); d.Far(Mat.Yard).Panel(f.P(W, .021f, -7), f.P(W, .021f, road), f.P(0, .021f, road), f.P(0, .021f, -7), White); if (law) foreach (float x in new[] { .3f, W - 2.2f }) Barricade(W3(f.P(x, 0, .9f)), W3(f.P(x + 1.85f, 0, .9f)), x < 1 ? 245 : 246);
            }
        }
    }
}
