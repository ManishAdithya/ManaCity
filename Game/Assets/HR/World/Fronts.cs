using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// House fronts of the residential lanes, after open street photographs of Jeedimetla, Quthbullapur, Balanagar and Alwal: strong paints with a second
    /// colour on bands and window frames, balconies across the whole front, box frames, arches, outside stairs and parking under the first floor.
    /// 1,203 fronts were read by eye from open street photographs (World/fronts.txt: colours, storeys, kind of front). Every other house is an estimate drawn from its
    /// map id, with the colours of the photographed houses nearest to it; only its outline, place and (where mapped) its height are data.
    sealed partial class TileBuilder
    {
        enum Build4 { Old, Full, Frame, Arch }
        sealed class Look { public Build4 face; public Color32 wall, trim, other; public int pattern, stairs, motif; public bool bright, stilts, pale; public float dep; }

        /// Paint as it looks on a photograph, stored the way the shaders expect it.
        static Color32 S(int r, int g, int b) { static byte F(int v) => (byte)Mathf.RoundToInt(Mathf.Pow(v / 255f, 2.2f) * 255); return new Color32(F(r), F(g), F(b), 255); }
        static readonly (Color32 wall, Color32 trim, Color32 other)[] Schemes =
        {
            (S(164, 216, 196), S(62, 142, 132), S(240, 240, 232)), (S(146, 182, 216), S(54, 86, 142), S(238, 240, 242)), (S(238, 184, 156), S(156, 58, 62), S(246, 232, 214)), (S(208, 164, 208), S(122, 78, 142), S(244, 236, 244)),
            (S(242, 212, 122), S(222, 126, 48), S(246, 240, 222)), (S(236, 156, 92), S(250, 230, 188), S(168, 74, 40)), (S(240, 178, 182), S(190, 66, 86), S(248, 236, 232)), (S(196, 218, 138), S(70, 142, 74), S(244, 244, 224)),
            (S(246, 230, 194), S(130, 78, 54), S(250, 246, 232)), (S(172, 190, 206), S(58, 92, 150), S(240, 240, 238)), (S(242, 240, 234), S(116, 74, 52), S(196, 188, 174)), (S(202, 214, 192), S(66, 100, 158), S(242, 242, 234)),
            (S(248, 212, 172), S(182, 96, 58), S(250, 242, 226)), (S(160, 160, 164), S(238, 188, 62), S(244, 244, 242)), (S(226, 190, 114), S(248, 242, 224), S(140, 84, 44)), (S(132, 208, 208), S(244, 246, 242), S(44, 116, 130)),
            (S(236, 236, 230), S(196, 60, 48), S(120, 120, 122)), (S(222, 206, 186), S(96, 60, 48), S(238, 232, 220)), (S(178, 206, 232), S(206, 92, 84), S(246, 246, 244)), (S(244, 226, 150), S(74, 134, 88), S(250, 246, 226)),
            (S(228, 226, 220), S(70, 74, 82), S(214, 160, 70)), (S(216, 146, 122), S(244, 232, 210), S(120, 52, 44)), (S(188, 222, 172), S(200, 92, 58), S(246, 244, 230)), (S(240, 236, 224), S(66, 126, 158), S(208, 204, 194)),
        };

        /// A front as it was seen on a photograph.
        public sealed class Noted { public float x, z; public Color32 wall, trim; public int floors; public char face; public bool shop; /* a capital letter in the file: shops on the ground floor */ }
        static Dictionary<string, Noted> seen; static Noted[] sights;
        public static Dictionary<string, Noted> Seen { get { if (seen == null) lock (Schemes) Read(); return seen; } }
        static void Read()
        {
            if (seen != null) return; var all = new Dictionary<string, Noted>(); string path = System.IO.Path.Combine(Atlas, "fronts.txt"); var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (System.IO.File.Exists(path)) foreach (var l in System.IO.File.ReadAllLines(path)) { var w = l.Split(' '); if (w.Length < 7) continue; Color32 Hex(string h) { int v = System.Convert.ToInt32(h, 16); return S(v >> 16, v >> 8 & 255, v & 255); } all[w[0]] = new Noted { x = float.Parse(w[1], inv), z = float.Parse(w[2], inv), wall = Paint(Hex(w[3]), 1.34f, .13f), trim = Paint(Hex(w[4]), 1.15f, .1f), floors = int.Parse(w[5], inv), face = char.ToLowerInvariant(w[6][0]), shop = char.IsUpper(w[6][0]) }; }
            sights = new List<Noted>(all.Values).ToArray(); System.Threading.Volatile.Write(ref seen, all);
        }
        /// A colour read off a photograph is the paint seen in its own light and dust; the paint itself is lighter and a little greyer.
        static Color32 Paint(Color32 c, float lift, float grey) { float m = (c.r * .3f + c.g * .59f + c.b * .11f) * lift; byte F(byte v) => (byte)Mathf.Clamp(Mathf.Lerp(v * lift, m, grey), 0, 232); return new Color32(F(c.r), F(c.g), F(c.b), c.a); }
        /// The folder of the world's data; set on the main thread before the first tile is built.
        public static string Atlas = "";

        /// One of the photographed houses round about, so that a street keeps the colours of its neighbourhood.
        static Noted Neighbour(Building b, ref Rng r)
        {
            _ = Seen; const int K = 7; Noted pick = null; float far = 0; var near = new (float d, Noted s)[K]; int n = 0; foreach (var s in sights) { float dx = s.x - b.x, dz = s.z - b.z, q = dx * dx + dz * dz; if (q > 810000 || n == K && q >= far) continue; int i = n < K ? n++ : K - 1; while (i > 0 && near[i - 1].d > q) { near[i] = near[i - 1]; i--; } near[i] = (q, s); far = near[n - 1].d; }
            float roll = r.Next(); int any = r.Int(Mathf.Max(1, sights.Length)), one = r.Int(K); if (roll < .62f && n > 0) pick = near[one % n].s; else if (roll < .84f && sights.Length > 0) pick = sights[any]; return pick;
        }

        Look Plan(Building b, bool shop, int floors, float front)
        {
            var r = new Rng(Geo.Hash("front" + b.id)); var l = new Look(); uint street = Geo.Hash("hue" + Mathf.FloorToInt(b.x / 110) + "." + Mathf.FloorToInt(b.z / 110)); float gay = Mathf.Lerp(.42f, .86f, (street % 100) * .01f); if (shop) gay *= .62f;
            l.bright = r.Next() < gay; var s = Schemes[r.Next() < .22f ? (int)(street / 100 % (uint)Schemes.Length) : r.Int(Schemes.Length)]; var like = Neighbour(b, ref r); if (like != null) { s.other = Color32.Lerp(like.wall, S(246, 244, 236), .75f); s.wall = like.wall; s.trim = like.trim; } float fade = r.Range(.86f, 1.04f); l.wall = Shade(s.wall, fade); l.trim = Shade(Color32.Lerp(s.trim, C(158, 150, 138), .2f), fade); l.trim.a = 255; l.other = Shade(s.other, fade);
            float k = r.Next(); l.pattern = k < .24f ? 1 : k < .42f ? 2 : k < .56f ? 3 : k < .68f ? 4 : k < .82f ? 5 : 6; if (b.kind == "apartment" || floors > 3) l.pattern = k < .22f ? 1 : k < .42f ? 2 : k < .84f ? 3 : 4;
            float f = r.Next(); l.motif = r.Int(6); l.pale = r.Next() < .5f; l.dep = r.Range(.95f, 1.35f); if (shop) l.dep = Mathf.Min(l.dep, 1.08f);
            if (floors > 1 && floors < 7 && front > 4.2f) { l.face = f < .46f ? Build4.Full : f < .55f ? Build4.Frame : f < .66f ? Build4.Arch : Build4.Old; if (l.face == Build4.Arch) l.pattern = 6; }
            l.stilts = !shop && front > 6 && r.Next() < (b.kind == "apartment" || floors > 4 ? .72f : floors > 2 ? .30f : 0); float side = r.Next();
            if (!shop && !l.stilts && floors is 2 or 3 && !shop && front > 7.4f && r.Next() < .38f && l.face != Build4.Frame) l.stairs = side < .5f ? 1 : 2;
            if (Seen.TryGetValue(b.id, out var own)) { l.bright = true; l.wall = own.wall; l.trim = own.trim; l.other = Color32.Lerp(own.wall, S(246, 244, 236), .75f); l.face = own.face switch { 'f' => Build4.Full, 'x' => Build4.Frame, 'a' => Build4.Arch, _ => Build4.Old }; if (floors < 2 || front < 4.2f) l.face = Build4.Old; l.pale = false; l.pattern = l.face == Build4.Arch ? 6 : r.Next() < .5f ? 1 : 2; }
            return l;
        }

        /// The second colour, packed for the wall shader: 5 bits a channel.
        static int Pack(Color32 c) { static int F(byte v) => Mathf.RoundToInt(Mathf.Pow(v / 255f, 1 / 2.2f) * 31); return F(c.r) + 32 * F(c.g) + 1024 * F(c.b); }

        /// Balconies over the whole front, with what holds them up. Returns false where the old short balcony is to be drawn.
        bool Veranda(Look l, Vector3 A, Vector3 dir, Vector3 nrm, float W, float H, float fh, int floors, bool shop, uint id)
        {
            if (l == null || l.face == Build4.Old || floors < 2 || W < 4.2f) return false; var r = new Rng(id); var far = d.Far(Mat.Paint); var near = d.Near(Mat.Paint); var met = d.Near(Mat.Metal); float dep = l.dep; Color32 body = l.pale ? l.other : l.wall, slab = l.trim;
            if (l.face == Build4.Frame)
            {   // a white or dark box drawn round part of the front, a steel or glass rail inside it, fins or a band beside it
                float w = Mathf.Clamp(W * r.Range(.42f, .66f), 3, 8), x0 = r.Next() < .5f ? .15f : W - w - .15f; Color32 c = l.pale ? l.other : l.trim; const float t = .26f; float y0 = fh - .15f, y1 = H + .75f, de = dep + .2f; var o = A + dir * (x0 + w * .5f) + nrm * de * .5f;
                foreach (int s in new[] { -1, 1 }) far.Box(o + dir * s * (w * .5f - t * .5f) + Vector3.up * y0, dir, nrm, t, y1 - y0, de, c, true); far.Box(o + Vector3.up * (y1 - t), dir, nrm, w - t * 2, t, de, c, true);
                for (int f = 1; f < floors; f++)
                {
                    far.Box(o + Vector3.up * (f * fh - .15f), dir, nrm, w - t * 2, .17f, de - .06f, f == 1 ? c : l.wall, true); var q = A + dir * (x0 + t) + nrm * (de - .1f) + Vector3.up * (f * fh); float iw = w - t * 2;
                    if (l.motif < 3) { near.Panel(q + Vector3.up * .1f, q + Vector3.up * .88f, q + dir * iw + Vector3.up * .88f, q + dir * iw + Vector3.up * .1f, C(70, 96, 98)); near.Panel(q + dir * iw + Vector3.up * .1f - nrm * .02f, q + dir * iw + Vector3.up * .88f - nrm * .02f, q + Vector3.up * .88f - nrm * .02f, q + Vector3.up * .1f - nrm * .02f, C(70, 96, 98)); for (float x = 0; x < iw + .1f; x += iw / Mathf.Max(1, Mathf.Round(iw / 1.3f))) met.Box(q + dir * Mathf.Min(x, iw), dir, nrm, .04f, .95f, .04f, Grey); }
                    else { foreach (float y in new[] { .2f, .4f, .6f, .8f }) met.Box(q + dir * iw * .5f + Vector3.up * y, dir, nrm, iw, .025f, .025f, l.motif == 3 ? Grey : Dark); for (float x = 0; x < iw + .1f; x += iw / Mathf.Max(1, Mathf.Round(iw / 1.1f))) met.Box(q + dir * Mathf.Min(x, iw), dir, nrm, .035f, .95f, .035f, Dark); } met.Box(q + dir * iw * .5f + Vector3.up * .95f, dir, nrm, iw, .05f, .06f, Grey);
                }
                // the rest of the front: upright fins, or a thin frame round the windows
                float rest = W - w - .3f, m = x0 < W * .3f ? x0 + w + rest * .5f : rest * .5f; if (rest > 1.4f) { if (l.motif % 2 == 0) for (int i = 0; i < 4; i++) far.Box(A + dir * (m + (i - 1.5f) * .3f) + nrm * .12f + Vector3.up * (fh + .1f), dir, nrm, .09f, H - fh + .7f, .24f, l.trim); else for (int f = 1; f < floors; f++) { var q = A + dir * m + nrm * .16f + Vector3.up * (f * fh + .55f); float fw = Mathf.Min(rest - .2f, 2.3f), hh = fh - 1.0f; near.Box(q, dir, nrm, fw, .12f, .32f, c, true); near.Box(q + Vector3.up * hh, dir, nrm, fw, .12f, .32f, c, true); foreach (int s in new[] { -1, 1 }) near.Box(q + dir * s * (fw * .5f - .06f), dir, nrm, .12f, hh, .32f, c); } }
                return true;
            }
            int posts = Mathf.Max(1, Mathf.RoundToInt(W / 3.3f)); float bay = W / posts; bool arch = l.face == Build4.Arch, roof = r.Next() < .72f || arch, columns = arch || shop || r.Next() < .55f; float ph = r.Range(.82f, .95f); var mid = A + dir * W * .5f;
            for (int f = 1; f < floors; f++)
            {
                var y = Vector3.up * (f * fh); far.Box(mid + nrm * dep * .5f + y - Vector3.up * .16f, dir, nrm, W, .18f, dep, slab, true); var o = A + nrm * (dep - .1f) + y;
                Rail(l, o, dir, nrm, W, ph, body, Vector3.zero); foreach (int s in new[] { 0, 1 }) far.Box(A + dir * (s == 0 ? .05f : W - .05f) + nrm * dep * .5f + y, dir, nrm, .1f, ph, dep - .1f, body);
                if (columns) for (int i = 0; i <= posts; i++) far.Box(A + dir * Mathf.Clamp(i * bay, .13f, W - .13f) + nrm * (dep - .13f) + y, dir, nrm, .22f, fh - .14f, .22f, l.pale ? l.wall : l.other);
                if (arch) for (int i = 0; i < posts; i++) Arch(far, A + dir * i * bay + nrm * (dep - .03f) + y, dir, nrm, bay, 1.75f, fh - .16f, l.pale ? l.wall : l.other, l.trim);
                // what hangs and stands there: washing, a chair, pots on the rail
                if (r.Next() < .6f) { float x = r.Range(.4f, Mathf.Max(.5f, W - 2.4f)); int n = 2 + r.Int(4); for (int k = 0; k < n; k++) { var q = o + dir * (x + k * .46f) + Vector3.up * (ph + .02f) + nrm * .075f; float dn = r.Range(.45f, .8f); if (x + k * .46f + .42f < W) near.Panel(q - Vector3.up * dn, q, q + dir * .42f, q + dir * .42f - Vector3.up * dn, r.Pick(Cloth)); } }
                if (r.Next() < .45f) { int n = 1 + r.Int(4); float x = r.Range(.4f, W - .4f); for (int k = 0; k < n && x < W - .3f; k++, x += r.Range(.4f, .8f)) { var q = o + dir * x + Vector3.up * (ph + .03f); d.Near(Mat.Tank).Drum(q, .11f, .2f, 7, r.Pick(PotColours)); d.Put(r.Next() < .6f ? Prop.Shrub : Prop.Weed, q + O + Vector3.up * .18f, r.Range(0, 360), r.Range(.28f, .5f)); } }
            }
            if (columns && !shop) for (int i = 0; i <= posts; i++) far.Box(A + dir * Mathf.Clamp(i * bay, .15f, W - .15f) + nrm * (dep - .15f), dir, nrm, .28f, fh - .14f, .28f, l.pale ? l.wall : l.other);
            if (roof) { far.Box(mid + nrm * (dep + .1f) * .5f + Vector3.up * (H - .1f), dir, nrm, W + .1f, .16f, dep + .1f, slab, true); if (l.motif > 3) near.Box(mid + nrm * (dep + .06f) + Vector3.up * (H - .32f), dir, nrm, W + .1f, .24f, .07f, l.other); }
            return true;
        }
        static readonly Color32[] Cloth = { S(196, 60, 60), S(66, 96, 160), S(232, 226, 214), S(228, 168, 60), S(80, 140, 104), S(176, 96, 150), S(60, 60, 66), S(150, 190, 210), S(214, 120, 70) }, PotColours = { S(166, 88, 58), S(150, 76, 48), S(200, 196, 186), S(52, 110, 90), S(60, 60, 64) };

        /// Solid balcony or stair rail with a coping and a row of ornaments. rise lifts the far end.
        void Rail(Look l, Vector3 o, Vector3 dir, Vector3 nrm, float W, float h, Color32 body, Vector3 rise)
        {
            var far = d.Far(Mat.Paint); var near = d.Near(Mat.Paint); Vector3 e = dir * W + rise, u = Vector3.up * h, z = nrm * .06f; far.Panel(o + z, o + z + u, o + z + e + u, o + z + e, body); far.Panel(o - z + e, o - z + e + u, o - z + u, o - z, body); far.Panel(o + z + u, o - z + u, o - z + e + u, o + z + e + u, l.trim);
            var c = z + nrm * .035f; near.Panel(o + c + u - Vector3.up * .09f, o + c + u + Vector3.up * .015f, o + c + e + u + Vector3.up * .015f, o + c + e + u - Vector3.up * .09f, l.trim); near.Panel(o + c + u + Vector3.up * .015f, o + u + Vector3.up * .015f, o + e + u + Vector3.up * .015f, o + c + e + u + Vector3.up * .015f, l.trim);
            var f = z + nrm * .012f; float step = l.motif switch { 0 => .62f, 1 => .95f, 2 => .30f, 3 => 1.25f, 4 => .8f, _ => .5f }; int n = Mathf.Max(1, Mathf.FloorToInt((W - .2f) / step)); step = W / n; Vector3 At(float x, float y) => o + f + dir * x + rise * (x / W) + Vector3.up * y;
            void Tile(float x, float y, float w, float t, Color32 k) => near.Panel(At(x - w, y - t), At(x - w, y + t), At(x + w, y + t), At(x + w, y - t), k); void Gem(float x, float y, float w, float t, Color32 k) => near.Panel(At(x, y - t), At(x - w, y), At(x, y + t), At(x + w, y), k);
            for (int i = 0; i < n; i++)
            {
                float x = (i + .5f) * step, m = h * .47f; switch (l.motif)
                {
                    case 0: Gem(x, m, .24f, .24f, i % 2 == 0 ? l.trim : l.other); break;
                    case 1: Tile(x, m, .34f, .22f, l.trim); Gem(x, m, .17f, .17f, l.other); break;
                    case 2: Tile(x, m, .055f, .25f, C(22, 21, 20)); break; // slots cut through the wall
                    case 3: Tile(x, m, .48f, .24f, l.other); Tile(x, m, .40f, .17f, l.trim); break;
                    case 4: Gem(x, m, .28f, .16f, l.trim); Gem(x + step * .5f, m, .09f, .09f, l.other); break;
                    default: Tile(x, m + .17f, .17f, .035f, l.trim); Tile(x, m - .17f, .17f, .035f, l.trim); Tile(x, m, .05f, .14f, l.other); break;
                }
            }
        }

        /// Wall above an arched opening between two columns.
        void Arch(MeshBuf m, Vector3 o, Vector3 dir, Vector3 nrm, float w, float spring, float top, Color32 c, Color32 edge)
        {
            const int N = 8; float rise = top - spring - .16f, r = w * .5f - .1f; float Y(float x) { float t = Mathf.Clamp((x - w * .5f) / r, -1, 1); return spring + rise * Mathf.Sqrt(Mathf.Max(0, 1 - t * t)); }
            for (int i = 0; i < N; i++)
            {
                float t0 = -Mathf.Cos(Mathf.PI * i / N), t1 = -Mathf.Cos(Mathf.PI * (i + 1) / N), x0 = w * .5f + r * t0, x1 = w * .5f + r * t1; Vector3 a = o + dir * x0 + Vector3.up * Y(x0), b = o + dir * x1 + Vector3.up * Y(x1), ta = o + dir * x0 + Vector3.up * top, tb = o + dir * x1 + Vector3.up * top; m.Panel(a, ta, tb, b, c); var back = -nrm * .2f; m.Panel(a + back, a, b, b + back, edge);
                var e = nrm * .015f; d.Near(Mat.Paint).Panel(a + e, a + e + Vector3.up * .1f, b + e + Vector3.up * .1f, b + e, edge);
            }
        }

        /// Outside stairs along the front, from the yard to the first balcony. side 1: rising to the right, 2: to the left.
        void Stairs(Look l, Vector3 A, Vector3 dir, Vector3 nrm, float W, float fh)
        {
            bool right = l.stairs == 1; float run = Mathf.Min(fh / .74f, W - 2.2f), x0 = right ? .15f : W - .15f, s = right ? 1 : -1, off = Mathf.Max(l.dep, 1.15f), wide = .95f; if (run < 3) return; var far = d.Far(Mat.Paint); Vector3 e = dir * s * run, up = Vector3.up * fh, front = A + dir * x0 + nrm * off, back = A + dir * x0 + nrm * (off - wide);
            Color32 body = l.pale ? l.other : l.wall; Vector3 q = front - nrm * .06f; if (right) { far.Panel(front, front + Vector3.up * .02f, front + e + up, front + e, body); Rail(l, q, dir, nrm, run, .85f, body, up); } else { far.Panel(front + e, front + e + up, front + Vector3.up * .02f, front, body); Rail(l, q + e + up, dir, nrm, run, .85f, body, -up); }
            int n = Mathf.RoundToInt(fh / .175f); var con = d.Near(Mat.Concrete); for (int i = 0; i < n; i++) { float t = (i + .5f) / n; con.Box((back + front) * .5f + e * t, dir, nrm, run / n + .01f, fh * (i + 1) / n, wide - .02f, i % 2 == 0 ? Grey : C(150, 146, 140)); }
            var end = front + e + dir * s * .55f - nrm * off * .5f; far.Box(end + up - Vector3.up * .16f, dir, nrm, 1.1f, .16f, off, l.trim, true); d.solid.Panel(front, front + Vector3.up * 2, front + e + Vector3.up * 2, front + e, White); d.solid.Panel(front + e, front + e + Vector3.up * 2, front + Vector3.up * 2, front, White);
        }

        /// Open ground floor: columns, a dim hall behind them, the residents' bikes and cars.
        void Stilts(Look l, Vector3 A, Vector3 dir, Vector3 nrm, float W, float fh, float deep, uint id)
        {
            var r = new Rng(id); var con = d.Far(Mat.Concrete); var pt = d.Far(Mat.Paint); int n = Mathf.Max(2, Mathf.RoundToInt(W / 3.1f)); float w = W / n; Vector3 y0 = Vector3.up * .06f, y1 = Vector3.up * (fh - .42f), B = A + dir * W, k = -nrm * deep; Color32 wall = Shade(l.bright ? l.wall : C(200, 196, 186), .6f);
            con.Panel(A + y0, A + y0 + k, B + y0 + k, B + y0, C(120, 116, 110)); pt.Panel(A + k, A + k + y1, B + k + y1, B + k, wall); pt.Panel(A, A + y1, A + k + y1, A + k, Shade(wall, .8f)); pt.Panel(B + k, B + k + y1, B + y1, B, Shade(wall, .8f)); pt.Panel(A + k + y1, A + y1, B + y1, B + k + y1, Shade(wall, .7f)); pt.Panel(A + y1, A + Vector3.up * fh, B + Vector3.up * fh, B + y1, l.bright ? l.trim : C(190, 186, 176));
            for (int i = 0; i <= n; i++) { pt.Box(A + dir * Mathf.Clamp(i * w, .17f, W - .17f) - nrm * .19f, dir, nrm, .32f, fh - .42f, .38f, l.bright ? l.other : C(196, 192, 184)); if (deep > 3.5f && i > 0 && i < n) d.Near(Mat.Concrete).Box(A + dir * i * w + k * .94f, dir, nrm, .3f, fh - .42f, .3f, wall); }
            // the way in: a lift lobby or stair door in the back wall, meters beside it
            float door = (r.Int(n) + .5f) * w; d.Near(Mat.Paint).Box(A + dir * door + k + nrm * .03f + y0, dir, nrm, 1.3f, 2.15f, .06f, C(24, 22, 20)); d.Near(Mat.Paint).Box(A + dir * Mathf.Min(door + 1.3f, W - .6f) + k + nrm * .08f + Vector3.up * 1.1f, dir, nrm, .9f, .7f, .14f, C(96, 98, 100));
            for (int i = 0; i < n; i++)
            {
                float x = (i + .5f) * w, roll = r.Next(); var at = A + O + dir * x - nrm * deep * .52f + y0; if (roll < .34f && deep > 4 && w > 2.7f) d.Put(r.Pick(new[] { Prop.Hatch, Prop.Sedan, Prop.Suv, Prop.CoveredCar, Prop.Hatch }), at, Yaw(r.Next() < .6f ? nrm : -nrm) + r.Range(-3, 3)); else if (roll < .86f) for (int q = 0; q < 1 + r.Int(3); q++) d.Put(r.Pick(Twos), A + O + dir * (x - .8f + q * .78f) - nrm * r.Range(1.4f, 1.9f) + y0, Yaw(r.Next() < .5f ? nrm : -nrm) + r.Range(-9, 9));
            }
        }

        /// Corrugated roof on posts over part of a terrace, or a green net for the plants.
        void Shed(Vector3 c, Vector3 dir, Vector3 nrm, float H, float w, float l, bool net)
        {
            c.y = H; var met = d.Far(Mat.Metal); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) met.Box(c + dir * i * w * .47f + nrm * j * l * .47f, dir, nrm, .06f, j > 0 ? 2.15f : 2.5f, .06f, Dark); Vector3 a = c - dir * w * .5f + nrm * l * .5f + Vector3.up * 2.12f, b = a + dir * w, k = -nrm * l + Vector3.up * .36f; var m = d.Far(net ? Mat.Paint : Mat.Iron); var col = net ? S(56, 132, 86) : C(196, 200, 204); m.Panel(a, a + k, b + k, b, col); m.Panel(b, b + k, a + k, a, Shade(col, .6f));
        }

        /// Street face of a compound wall. 0 plain, 1 framed panels, 2 low wall with a steel rail, 3 a painted band and coping, 4 pierced blocks along the top.
        void WallDress(Vector3 o, Vector3 dir, Vector3 nrm, float w, float h, int make, Color32 paint, Color32 other, Color32 third)
        {
            if (make == 0 || w < .8f) return; var near = d.Near(Mat.Paint); var met = d.Near(Mat.Metal); var z = nrm * .092f; void Tile(float x, float y, float tw, float th, Color32 c, float lift = 0) { var q = o + z + nrm * lift + dir * x + Vector3.up * y; near.Panel(q, q + Vector3.up * th, q + dir * tw + Vector3.up * th, q + dir * tw, c); }
            near.Box(o + dir * w * .5f + Vector3.up * h, dir, nrm, w, .07f, .26f, other, true); int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.7f)); float s = w / n;
            if (make == 1) for (int i = 0; i < n; i++) { Tile(i * s + .14f, .30f, s - .28f, h - .52f, other); Tile(i * s + .22f, .38f, s - .44f, h - .68f, third, .006f); Tile(i * s, 0, .09f, h, other, .01f); }
            else if (make == 2) { for (float x = .1f; x < w; x += .14f) met.Box(o + dir * x + Vector3.up * (h + .07f), dir, nrm, .02f, .62f, .02f, Dark); foreach (float y in new[] { .12f, .62f }) met.Box(o + dir * w * .5f + Vector3.up * (h + y), dir, nrm, w, .035f, .035f, Dark); Tile(0, 0, w, .24f, other); }
            else if (make == 3) { Tile(0, 0, w, .38f, other); Tile(0, h - .34f, w, .10f, other); }
            else for (float x = .3f; x < w - .25f; x += .42f) { Tile(x, h - .40f, .26f, .26f, C(26, 24, 22)); Tile(x + .11f, h - .40f, .04f, .26f, paint, .004f); Tile(x, h - .29f, .26f, .04f, paint, .004f); }
        }

        /// Ramp from the gate down to the lane: red tiles, ribbed cement or stone.
        void GateRamp(Vector3 a, Vector3 b, Vector3 nrm, float len, float roll)
        {
            var side = (b - a).normalized * .16f; Vector3 up = Vector3.up * .085f, lo = Vector3.up * .028f, c = a - side + nrm * len, e = b + side + nrm * len; var m = d.Far(roll < .34f ? Mat.Paver : roll < .8f ? Mat.Concrete : Mat.Yard); var col = roll < .34f ? S(214, 92, 74) : roll < .8f ? C(176, 170, 160) : White;
            m.Panel(L(a) + up, L(c) + lo, L(e) + lo, L(b) + up, col); m.Panel(L(a) - up * .3f, L(a) + up, L(c) + lo, L(c) - lo, col); m.Panel(L(e) - lo, L(e) + lo, L(b) + up, L(b) - up * .3f, col); m.Panel(L(c) - lo, L(c) + lo, L(e) + lo, L(e) - lo, col);
        }

        /// Bougainvillea, hibiscus and money plants that grow over the front wall, and a narrow bed outside it.
        void Greenery(System.Func<float, float, Vector3> at, float W, float gap, float g0, float gw, float h, ref Rng r)
        {
            float lush = r.Next(); if (lush < .38f) return; for (float s = r.Range(.4f, 1.2f); s < W - .3f; s += lush > .8f ? r.Range(.7f, 1.2f) : r.Range(1.3f, 3.2f)) { if (s > g0 - .3f && s < g0 + gw + .3f) continue; float k = r.Range(.8f, 1.45f); d.Put(r.Next() < .82f ? Prop.Shrub : Prop.Hedge, at(s, gap - .3f) + Vector3.up * r.Range(.55f, h - .35f), r.Range(0, 360), k); }
        }

        // ---------------------------------------------------------------- lanes

        /// Colony lanes are mostly laid in cement concrete, a few are still asphalt; which ones is a guess by neighbourhood where no photograph shows it.
        static bool Lane(RoadEdge e, Vector3 at)
        {
            if (e.Major || e.cls.EndsWith("_link") || e.cls == "unclassified") return false; uint h = Geo.Hash("cc" + Mathf.FloorToInt(at.x / 260) + "." + Mathf.FloorToInt(at.z / 260)), own = Geo.Hash("lane" + (e.name.Length > 0 ? e.name : e.index.ToString())); return h % 100 < 58 ? own % 100 < 94 : own % 100 < 52;
        }

        /// What lies between a lane and the walls: covered drains, earth with stones, sand and bricks left over from building.
        void LaneSide(RoadEdge e, Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float sa, float sb, uint block, int i)
        {
            uint h = Geo.Hash("side" + block); int kind = (int)(h % 10); if (kind > 3 || sa < .7f || sb < .7f) return; var con = d.Near(Mat.Concrete); var dir = (b - a).normalized; float len = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.RoundToInt(len / .92f)); var r = new Rng(Geo.Hash("slab" + e.index + "." + block + "." + i)); // granite or concrete slabs over the drain, some of them broken or missing
            d.Far(Mat.Concrete).Panel(L(a) + Vector3.up * .006f, L(a) + ra * .40f + Vector3.up * .006f, L(b) + rb * .40f + Vector3.up * .006f, L(b) + Vector3.up * .006f, C(34, 31, 28)); d.Far(Mat.Concrete).Panel(L(b) + Vector3.up * .006f, L(b) + rb * .40f + Vector3.up * .006f, L(a) + ra * .40f + Vector3.up * .006f, L(a) + Vector3.up * .006f, C(34, 31, 28));
            for (int k = 0; k < n; k++) { if (r.Next() < .07f) continue; float t = (k + .5f) / n; var o = Vector3.Lerp(a, b, t) + Vector3.Lerp(ra, rb, t) * .20f; var turn = Quaternion.Euler(0, r.Range(-2.5f, 2.5f), 0); con.Box(L(o), turn * dir, turn * Vector3.Lerp(ra, rb, t).normalized, len / n - .035f, r.Range(.035f, .06f), .38f, Shade(Grey, r.Range(.72f, 1.02f))); }
        }

        /// Stones, broken bricks and building sand at the edge of a lane.
        void Rubble(Vector3 p, Vector3 dir, ref Rng r)
        {
            float k = r.Next(); var c = d.Near(Mat.Block); if (k < .36f) { int n = 5 + r.Int(9); for (int i = 0; i < n; i++) { var q = p + dir * r.Range(-1.1f, 1.1f) + RoadMath.Right(dir) * r.Range(-.35f, .35f); var t = Quaternion.Euler(0, r.Range(0, 180), 0); c.Box(L(q) - Vector3.up * .02f, t * Vector3.right, t * Vector3.forward, r.Range(.08f, .3f), r.Range(.05f, .16f), r.Range(.08f, .22f), r.Next() < .4f ? S(166, 92, 66) : Shade(Grey, r.Range(.7f, 1))); } }
            else if (k < .62f) { int rows = 2 + r.Int(4), wide = 3 + r.Int(4); var t = RoadMath.Right(dir); for (int y = 0; y < rows; y++) for (int x = 0; x < wide; x++) { if (y == rows - 1 && r.Next() < .4f) continue; d.Near(Mat.Paint).Box(L(p) + dir * ((x - wide * .5f) * .24f) + Vector3.up * y * .10f, dir, t, .225f, .095f, .46f, Shade(S(176, 88, 60), r.Range(.75f, 1.15f))); } }
            else if (k < .85f) Heap(p, r.Range(.7f, 1.15f), r.Range(.25f, .55f), (byte)(r.Next() < .5f ? 0 : 255)); else { var t = RoadMath.Right(dir); for (int i = 0; i < 4; i++) c.Box(L(p) + Vector3.up * i * .07f + dir * r.Range(-.05f, .05f), dir, t, 1.2f, .06f, .5f, Shade(Grey, r.Range(.8f, 1.05f))); }
        }
    }
}
