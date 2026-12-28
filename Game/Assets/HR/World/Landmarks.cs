using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.World
{
    /// Buildings modelled by hand after a photograph from the street: proportions, colours and names, in plain lettering without logos.
    /// Keyed by the OpenStreetMap id of the footprint. The lettering is drawn by art/signs/marks.json.
    sealed partial class TileBuilder
    {
        /// What draws it, how much of the verge along the road stays free (negative: no forecourt), and how deep the forecourt may be.
        static readonly Dictionary<string, (Action<TileBuilder, Building> draw, float verge, float most, int front)> Landmarks = new Dictionary<string, (Action<TileBuilder, Building>, float, float, int)>
        {
            ["784494349"] = ((t, b) => t.Northcity(b), 4.5f, 12, 1), [CityIndex.Trends] = ((t, b) => t.Trends(b), .9f, 12.6f, 0), ["355956786"] = ((t, b) => t.Karachi(b), .9f, 13.4f, 1), ["357596796"] = ((t, b) => t.Friends(b), .6f, 4.3f, 4), [CityIndex.Alanati] = ((t, b) => t.Alanati(b), .9f, 11, 0), ["355699494"] = ((t, b) => t.Konark(b), .9f, 12, 2), [CityIndex.Anvika] = ((t, b) => t.Anvika(b), .9f, 5.8f, 0), ["726797814"] = ((t, b) => t.Suraksha(b), .9f, 15, 3), [CityIndex.Excellencia] = ((t, b) => t.Excellencia(b), .9f, 9.5f, 0), [CityIndex.Narayana] = ((t, b) => t.Narayana(b), .9f, 6.5f, 0), ["355917759"] = ((t, b) => t.Renova(b), .9f, 10.4f, 3), ["358353686"] = ((t, b) => t.Fwd(b), .9f, 10.4f, 3), ["731815889"] = ((t, b) => t.IndianOil(b), -1, 0, 1), ["776404548"] = ((t, b) => t.Croma(b), .9f, 13, 3), ["355695911"] = ((t, b) => t.Srikara(b), .9f, 8.4f, 1), [CityIndex.Ratna] = ((t, b) => t.RatnaTower(b), .9f, 11, 0), [CityIndex.Serenity] = ((t, b) => t.SerenityInn(b), .9f, 9, 0), [CityIndex.UrbanCasa] = ((t, b) => t.CasaMall(b), .9f, 12, 0), [CityIndex.Kims] = ((t, b) => t.KimsBlock(b), .9f, 12, 0), [CityIndex.Jasper] = ((t, b) => t.TataJasper(b), .9f, 13, 0), [CityIndex.BayWindow] = ((t, b) => t.BayWindow(b), .9f, 13, 4), [CityIndex.Royaloak] = ((t, b) => t.RoyaloakBlock(b), .9f, 13, 0), ["355661723"] = ((t, b) => t.RaamHonda(b), .9f, 9, 1), [CityIndex.Solis] = ((t, b) => t.SolisBlock(b), .9f, 9, 0), ["1136688583"] = ((t, b) => t.GrPlaza(b), .9f, 8, 2), [CityIndex.Showrooms] = ((t, b) => t.Bajaj(b), .9f, 12, 0), [CityIndex.Lounge] = ((t, b) => t.BusStopLounge(b), .9f, 12, 0), [CityIndex.Frame] = ((t, b) => t.NewBlock(b), .9f, 6, 0), ["355609933"] = ((t, b) => t.RoyalSpace(b), .9f, 13, 2), ["355631303"] = ((t, b) => t.BankOfIndia(b), .9f, 9, 3), ["355631099"] = ((t, b) => t.TradersRow(b), .9f, 13, 3), [CityIndex.Resonance] = ((t, b) => t.ResonanceBlock(b), .9f, 9, 0), [CityIndex.Daredia] = ((t, b) => t.DarediaOne(b), .9f, 10, 0), [CityIndex.Shubham] = ((t, b) => t.ShubhamBlock(b), .9f, 14, 0), [CityIndex.Vijetha] = ((t, b) => t.VijethaBlock(b), .9f, 7, 0), [CityIndex.Roma] = ((t, b) => t.RomaHospital(b), .9f, 7, 0), [CityIndex.Tower] = ((t, b) => t.BalconyTower(b), .9f, 8, 0), [CityIndex.Axis] = ((t, b) => t.Axis(b), .8f, 3.4f, 0), ["355956753"] = ((t, b) => t.Parade(b), -1, 0, 0), 
            ["m-503_-349"] = ((t, b) => t.VivaHotel(b), -1, 0, 3), ["m-660_-689"] = ((t, b) => t.DowningBlock(b), -1, 0, 3), [CityIndex.Ashoka] = ((t, b) => t.AshokaBlock(b), .9f, 8, 0), ["1391842862"] = ((t, b) => t.FlatTower(b, new[] { 1, 2 }, true), -1, 0, 1), ["1391842863"] = ((t, b) => t.FlatTower(b, new[] { 1, 2 }, false), -1, 0, 1), [CityIndex.Brothers] = ((t, b) => t.BrothersBlock(b), .9f, 9, 0), ["356258728"] = ((t, b) => t.Russh(b), .9f, 12, 0), ["357596820"] = ((t, b) => t.ArchBlock(b), -1, 0, 3),
            ["356224589"] = ((t, b) => t.LongFlats(b), .9f, 9, 11), ["356224592"] = ((t, b) => t.GreenShutters(b), .9f, 5, 0),
            // the road from the Mangapuram turn to old Alwal: OldAlwal.cs
            ["356457904"] = ((t, b) => t.NarayanaHotel(b), .9f, 8, 3), ["356457626"] = ((t, b) => t.UdupiGlass(b), .9f, 8, 1), ["356457579"] = ((t, b) => t.KamadaFlats(b), .9f, 8, 2), ["356457908"] = ((t, b) => t.CreamRow(b), .9f, 7, 4), ["356457667"] = ((t, b) => t.Mandapam(b), .9f, 9, 2), ["h19495_7420"] = ((t, b) => t.MeenaHospital(b), .9f, 18, 3), ["355919818"] = ((t, b) => t.TrimXBlock(b), .9f, 18, 2), ["m20384_7444"] = ((t, b) => t.GlassPair(b), .9f, 8, 7), ["355920336"] = ((t, b) => t.Sowjanya(b), .9f, 9, 2), ["m20972_7465"] = ((t, b) => t.FishMart(b), .9f, 14, 3), ["h21120_7470"] = ((t, b) => t.StarMandi(b), .9f, 18, 0), ["355919851"] = ((t, b) => t.BiryaniBlock(b), .9f, 8, 2), ["355919941"] = ((t, b) => t.TiffinRow(b), .9f, 8, 2),
            ["355920242"] = ((t, b) => t.SmallShop(b, 2, C(226, 206, 110), C(120, 150, 80), 1, 422, 4, C(200, 32, 42), new[] { 325, -83, 0 }, 602), .9f, 7, 2), ["355920178"] = ((t, b) => t.SmallShop(b, 2, C(214, 206, 190), C(170, 90, 62), 0, 474, 4, C(232, 236, 242), new[] { 324, 0, 326 }, 605), .9f, 7, 2), ["355919958"] = ((t, b) => t.SmallShop(b, 2, C(236, 226, 204), C(150, 110, 90), 1, 421, 5, C(232, 184, 58), new[] { -83, 325, 0 }, 613), .9f, 7, 2),
            ["m22013_7414"] = ((t, b) => t.EntHospital(b), 1.4f, 16, 1), ["m22323_7343"] = ((t, b) => t.BataBlock(b), 1.4f, 16, 9), ["356457407"] = ((t, b) => t.BalajiDhaba(b), .9f, 15, 2), ["m23266_7450"] = ((t, b) => t.GreyHospital(b), .9f, 18, 0), ["m23770_7876"] = ((t, b) => t.VivoShop(b), .9f, 15, 2), ["946708773"] = ((t, b) => t.SteelYardBar(b), 3, 24, 3), ["356224545"] = ((t, b) => t.HdfcBlock(b), .9f, 9, 1), ["356224539"] = ((t, b) => t.RockwellGlass(b), .9f, 8, 2), ["356224797"] = ((t, b) => t.EmpireHall(b), .9f, 9, 2),
            ["h16586_7974"] = ((t, b) => t.Ushodaya(b), .9f, 24, 3), ["m17164_7941"] = ((t, b) => t.ApolloTyres(b), .9f, 6, 2), ["m18900_7990"] = ((t, b) => t.PvrGardens(b), 1.4f, 3, 2), ["355920077"] = ((t, b) => t.RatnadeepBlock(b), .9f, 16, 0), ["356164066"] = ((t, b) => t.PhoneRepair(b), .9f, 7, 0), ["356164160"] = ((t, b) => t.SmallShop(b, 3, C(214, 200, 176), C(150, 100, 70), 0, 439, 3, C(196, 60, 50), new[] { 326, 326, 0 }, 621), .9f, 7, 3), ["355991705"] = ((t, b) => t.LucidBlock(b), .9f, 13, 0), ["355992169"] = ((t, b) => t.AvGrand(b), .9f, 12, 3), ["356433432"] = ((t, b) => t.OrangeGlass(b), .9f, 9, 3),
            ["355897237"] = ((t, b) => t.OmSports(b), .9f, 7, 1), ["355897338"] = ((t, b) => t.RamutexBlock(b), .9f, 7, 1), ["355897326"] = ((t, b) => t.JeansHouse(b), .9f, 8, 1), ["356164079"] = ((t, b) => t.BrownBear(b), .9f, 6, 0), ["355896808"] = ((t, b) => t.DentalYellow(b, 1), .9f, 6, 1), ["356164126"] = ((t, b) => t.SmallShop(b, 0, C(214, 190, 150), C(160, 90, 60), 0, 464, 4, C(110, 44, 110), new[] { 322, -84 }, 623), .9f, 6, 0), ["355897496"] = ((t, b) => t.SmallShop(b, 1, C(224, 214, 196), C(120, 110, 100), 1, 422, 4, C(200, 32, 42), new[] { 325, 0, -83 }, 627), .9f, 6, 1),
            ["356225283"] = ((t, b) => t.ChipsRow(b, 2, true), .9f, 5, 2), ["356224552"] = ((t, b) => t.ChipsRow(b, 2, false), .9f, 5, 2), ["355897253"] = ((t, b) => t.Naivedyam(b), .9f, 7, 3), ["355897264"] = ((t, b) => t.HardwareBays(b), .9f, 7, 3),
            [CityIndex.Kisan] = ((t, b) => t.KisanBlock(b), .9f, 9, 0), ["355921535"] = ((t, b) => t.PaintRow(b), .9f, 4, 1), ["355921565"] = ((t, b) => t.SilverShop(b), .9f, 4, 1), ["1136688585"] = ((t, b) => t.KfcBlock(b), .9f, 9, 2), ["722762247"] = ((t, b) => t.ChennaiMall(b), .9f, 10, 1), ["1136688586"] = ((t, b) => t.GreenPark(b), .9f, 9, 2), ["h1949_6613"] = ((t, b) => t.SouthIndia(b), .9f, 5, 2), ["h1918_6746"] = ((t, b) => t.SheNeeds(b), .9f, 5, 2), ["h1920_7106"] = ((t, b) => t.Manepally(b), .9f, 8, 2), ["355890539"] = ((t, b) => t.CreamFlats(b), -1, 0, 1), ["355913501"] = ((t, b) => t.ChoiceCorner(b), -1, 0, 0), ["356178472"] = ((t, b) => t.RedFrame(b), -1, 0, 3),
        };

        /// The main front of a building: s runs along it as seen from the street, y is up, o is out towards the street.
        readonly struct Front
        {
            public readonly Vector2 a, c; public readonly Vector3 A, dir, nrm; public readonly float W;
            public Front(Vector2 a, Vector2 c, Vector3 origin) { this.a = a; this.c = c; W = Vector2.Distance(a, c); dir = new Vector3(c.x - a.x, 0, c.y - a.y) / W; nrm = new Vector3(dir.z, 0, -dir.x); A = new Vector3(a.x, 0, a.y) - origin; }
            public Vector3 P(float s, float y, float o) => A + dir * s + Vector3.up * y + nrm * o;
        }
        Front FrontOf(Building b) { var p = Poly(b.pts); return new Front(p[b.front], p[(b.front + 1) % p.Length], O); }

        /// Block between two points of the front's s, y and o.
        void Bar(MeshBuf m, in Front f, float s0, float s1, float y0, float y1, float o0, float o1, Color32 c) => m.Box(f.P((s0 + s1) * .5f, y0, (o0 + o1) * .5f), f.dir, f.nrm, s1 - s0, y1 - y0, o1 - o0, c, true);
        /// Wall in the facade shader; style -1 is blank, 3 large windows, 4 plain panes in the given colour. The alpha of the colour picks the finish.
        void Face(in Front f, float s0, float s1, float y0, float y1, float o, float style, int bays, int floors, Color32 c, float seed = .3f)
        {
            if (style == 4) style = 5; float w = s1 - s0, h = y1 - y0; d.Far(Mat.Facade).Quad(f.P(s0, y0, o), f.P(s0, y1, o), f.P(s1, y1, o), f.P(s1, y0, o), new Vector4(0, 0, bays, floors), new Vector4(0, h, bays, floors), new Vector4(w, h, bays, floors), new Vector4(w, 0, bays, floors), new Vector4(seed, style, w, h), c);
        }
        /// Lettering from marks.png with its lower edge at y. The aspect must be the one in marks.json; clear cells use 4.
        void Mark(in Front f, float s, float y, float o, float w, int cell, float aspect = 4)
        {
            var (u0, u1, v0, v1) = Cell(cell, aspect); float h = w / aspect;
            d.Far(cell < 256 ? Mat.Mark : cell < 384 ? Mat.Mark2 : Mat.Mark3).Quad(f.P(s - w * .5f, y, o), f.P(s - w * .5f, y + h, o), f.P(s + w * .5f, y + h, o), f.P(s + w * .5f, y, o), new Vector4(u0, v0), new Vector4(u0, v1), new Vector4(u1, v1), new Vector4(u1, v0), default, White);
        }
        static (float, float, float, float) Cell(int cell, float aspect)
        {
            if (cell >= 256) { cell = (cell - 256) % 128; float du = .0625f * Mathf.Min(1, aspect / 4) - .0003f, dv = .03125f * Mathf.Min(1, 4 / aspect) - .0004f, x = cell % 8 * .125f + .0625f, y = 1 - (cell / 8 + .5f) / 16f; return (x - du, x + du, y - dv, y + dv); } // the second sheet is half as tall
            float hu = .0625f * Mathf.Min(1, aspect / 4) - .0003f, hv = .015625f * Mathf.Min(1, 4 / aspect) - .0002f, u = cell % 8 * .125f + .0625f, v = 1 - (cell / 8 + .5f) / 32f; return (u - hu, u + hu, v - hv, v + hv);
        }
        /// Name on a box with a dark edge.
        void Board(in Front f, float s, float y, float o, float w, int cell, float aspect) { Bar(d.Far(Mat.Metal), f, s - w * .5f - .06f, s + w * .5f + .06f, y - .06f, y + w / aspect + .06f, o - .22f, o - .03f, Dark); Mark(f, s, y, o, w, cell, aspect); }

        /// Fronts that stand clear of street trees, stalls and boundary walls in the photographs: x, z, radius.
        static readonly (float, float, float)[] Clearings = { (134, 380, 48), (-1, 26, 24), (4, -9, 13), (-36, -36, 17), (55, -31, 11), (-672, 342, 10), (442, 1784, 22), (474, 1794, 24), (-38, -6, 18), (-122, 1437, 14), (-121, 1456, 18), (430, 1931, 18), (884, 1728, 17), (987, 1684, 18), (584, 2108, 17), (596, 2134, 12), (342, 1735, 15), (1198, 3580, 18), (1212, 3618, 16), (1165, 3503, 14), (1175, 3526, 14), (1468, 4213, 17), (1460, 4186, 15), (1450, 4150, 16), (1449, 4130, 10), (1430, 4306, 15), (1427, 4284, 13), (1427, 4262, 13), (256, 972, 15), (252, 1012, 12), (254, 1030, 13), (256, 1048, 12), (272, 1009, 9), (271, 988, 5), (332, 986, 13), (333, 1010, 10), (331, 950, 15), (1124, 4608, 13), (1115, 4611, 10), (1639, 4920, 14), (1651, 4957, 17), (780, 3611, 14), (794, 3602, 12), (790, 3589, 13), (607, 3658, 13), (950, 1691, 18), (598, 3661, 26), (709, 3672, 18), (624, 3696, 15), (166, 472, 20), (178, 532, 17), (195, 574, 18), (201, 641, 10), (205, 668, 15), (216, 706, 19), (3, 52, 10), (74, 32, 14), (-26, -60, 13), (43, 68, 10), (30, 98, 8) };
        static bool Bare(Vector3 p) { foreach (var (x, z, r) in Clearings) if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < r * r) return true; return false; }

        /// How far a landmark's forecourt reaches towards the road.
        float Court(in Front f, float most, float verge) { float g = 99; for (int i = 0; i <= 8; i++) g = Mathf.Min(g, ix.RoadGap(Vector2.Lerp(f.a, f.c, i / 8f))); return Mathf.Clamp(g - verge, 2, most); }
        /// Keeps trees, stalls and walls of the street off the forecourt.
        void Reserve(Building b)
        {
            var (_, verge, most, front) = Landmarks[b.id]; if (verge < 0) return; var f = Edge(b, front); float r = Court(f, most, verge) + .4f; var o = new Vector2(f.nrm.x, f.nrm.z) * r; var q = new[] { f.a, f.a + o, f.c + o, f.c }; if (Geo.Cross(q[0], q[1], q[2]) < 0) Array.Reverse(q);
            Vector2 lo = q[0], hi = q[0]; foreach (var v in q) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } Solid(q, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2));
        }

        /// TNR Northcity mall and cinema, Suchitra: sandstone front, glass centre, bowed entrance canopy, railed wall with palms.
        void Northcity(Building b)
        {
            const float H = 21, Base = 8; var p = Poly(b.pts); var f = FrontOf(b); float W = f.W; var stone = C(226, 190, 150); stone.a = 60; var plain = C(228, 200, 164); var white = C(232, 232, 228); var blue = C(92, 106, 134); var slate = C(88, 92, 100); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint);
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], c = p[(i + 1) % p.Length]; d.walls.Add(new Skyline.Wall { a = a, b = c, top = H }); var s = new Front(a, c, O); d.solid.Panel(s.P(0, 0, 0), s.P(0, H, 0), s.P(s.W, H, 0), s.P(s.W, 0, 0), White); if (i == b.front) continue;
                Face(s, 0, s.W, 0, H, 0, -1, 1, 5, plain, .2f + i * .1f); Bar(con, s, 0, s.W, Base - .4f, Base, 0, .18f, white); Face(s, s.W * .12f, s.W * .88f, Base + 2, Base + 5, .05f, 3, Mathf.RoundToInt(s.W / 7), 1, plain, .6f);
            }
            float S(float k) => W * k; float l1 = S(.27f), t1 = S(.37f), g1 = S(.55f), c1 = S(.67f);
            // upper storeys, left to right: cinema wing, tower, glass, sign column, shop wing
            Face(f, 0, l1, Base, H - .8f, 0, -1, 1, 4, stone, .1f); Bar(con, f, 0, l1, H - .8f, H - .45f, -.4f, .1f, white); Bar(pt, f, S(.03f), S(.245f), 10.4f, 17.6f, 0, .06f, C(150, 152, 150));
            Bar(con, f, l1, t1, Base, 24.2f, -3, 1.1f, plain); Face(f, l1, t1, Base, 24.2f, 1.12f, -1, 1, 4, stone, .4f);
            Face(f, t1, g1, Base, 19, -.9f, 4, 10, 6, C(120, 140, 160), .5f); Bar(con, f, t1, g1, 19, H + .4f, -1, .02f, plain); Face(f, t1, g1, 19, H + .4f, .04f, -1, 1, 1, stone, .7f);
            Bar(con, f, g1 - .02f, g1 + .3f, Base, H, -1, 0, plain); Face(f, g1, c1, Base, H + .4f, 0, -1, 1, 4, stone, .2f); Face(f, c1, W, Base, H + .4f, 0, -1, 1, 4, stone, .9f); Bar(con, f, g1, W, H + .4f, H + .7f, -.4f, .1f, white);
            Bar(pt, f, S(.685f), S(.965f), 11.2f, 19.6f, 0, .07f, slate);
            // pergola screens on the cinema wing
            var met = d.Far(Mat.Metal); for (int k = 0; k < 3; k++) { float s0 = S(.045f) + k * S(.066f), s1 = s0 + S(.054f); for (int i = 0; i < 5; i++) Bar(met, f, Mathf.Lerp(s0, s1, i / 4f) - .07f, Mathf.Lerp(s0, s1, i / 4f) + .07f, 11.2f, 16.6f, .1f, .34f, C(108, 92, 82)); for (int j = 0; j < 4; j++) Bar(met, f, s0 - .3f, s1 + .3f, 11.7f + j * 1.45f, 11.84f + j * 1.45f, .32f, .5f, C(108, 92, 82)); }
            Mark(f, S(.10f), 17.3f, .16f, 11, 2); Mark(f, (l1 + t1) * .5f, 21.2f, 1.2f, 8.4f, 1); Board(f, (g1 + c1) * .5f, 17.3f, .3f, 6.6f, 3, 2.6f); Board(f, (g1 + c1) * .5f, 14.2f, .3f, 8.2f, 4, 3.4f); Board(f, (g1 + c1) * .5f, 11.2f, .3f, 8.2f, 5, 3.4f);
            for (int k = 0; k < 3; k++) Board(f, S(.735f + k * .09f), 12, .32f, 6.2f, 6 + k, .95f);
            // two open storeys behind pillars
            Face(f, 0, W, 0, Base - .7f, -3, 3, Mathf.RoundToInt(W / 6), 2, white, .8f); foreach (float s in new[] { 0f, W - .3f }) Bar(con, f, s, s + .3f, 0, Base - .7f, -3, 0, plain);
            Bar(con, f, 0, W, Base - .7f, Base, -3, 1.7f, white); Bar(con, f, 0, W, 3.7f, 4.1f, -3, .9f, white); for (float s = 1; s < W; s += (W - 2) / 11) { if (s > S(.33f) && s < S(.6f)) continue; Bar(pt, f, s - .55f, s + .55f, 0, Base - .7f, -.2f, .9f, blue); }
            var rail = d.Near(Mat.Metal); Bar(rail, f, 0, W, 5.1f, 5.16f, .8f, .86f, C(180, 184, 186)); for (float s = .5f; s < W; s += 2.2f) Bar(rail, f, s - .02f, s + .02f, 4.1f, 5.1f, .81f, .85f, C(180, 184, 186));
            // bowed canopy with the name standing on its edge
            float mid = S(.46f), half = 13.5f, deep = 6.2f; const int N = 18; Vector3 Rim(float t, float y, float k = 1) { float a = Mathf.Lerp(-1, 1, t) * Mathf.PI * .5f; return f.P(mid + Mathf.Sin(a) * half * k, y, Mathf.Cos(a) * deep * k); }
            for (int i = 0; i < N; i++)
            {
                float t0 = i / (float)N, t2 = (i + 1f) / N; Vector3 r0 = Rim(t0, 7.6f), r1 = Rim(t2, 7.6f), up = Vector3.up * .95f; pt.Panel(r0, r0 + up, r1 + up, r1, C(70, 76, 84));
                Vector3 l0 = f.P(mid + Mathf.Lerp(-half, half, t0), 7.6f, -.5f), l2 = f.P(mid + Mathf.Lerp(-half, half, t2), 7.6f, -.5f); pt.Panel(l0, r0, r1, l2, C(58, 62, 70)); pt.Panel(l2 + up, r1 + up, r0 + up, l0 + up, C(120, 124, 128));
            }
            var (u0, u1, v0, v1) = Cell(0, 4); const int L = 12; for (int i = 0; i < L; i++)
            {
                float k0 = i / (float)L, k1 = (i + 1f) / L; Vector3 q0 = Rim(Mathf.Lerp(.2f, .8f, k0), 6.8f, .985f), q1 = Rim(Mathf.Lerp(.2f, .8f, k1), 6.8f, .985f), up = Vector3.up * 5; d.Far(Mat.Mark).Quad(q0, q0 + up, q1 + up, q1, new Vector4(Mathf.Lerp(u0, u1, k0), v0), new Vector4(Mathf.Lerp(u0, u1, k0), v1), new Vector4(Mathf.Lerp(u0, u1, k1), v1), new Vector4(Mathf.Lerp(u0, u1, k1), v0), default, White);
            }
            foreach (float s in new[] { mid - 8, mid + 8 }) Bar(con, f, s - .4f, s + .4f, 0, 7.6f, 3, 3.8f, white); Bar(con, f, mid - 11, mid + 11, 3.4f, 4.3f, .9f, 4.6f, white);
            // ramps down from the first floor on either side
            foreach (var (s0, s1) in new[] { (S(.31f), S(.05f)), (S(.61f), S(.95f)) }) { Vector3 a = f.P(s0, 3.5f, 3), c = f.P(s1, .1f, 3), h = Vector3.up * .95f, w = f.nrm * -1.9f; if (s0 < s1) con.Panel(a, a + h, c + h, c, white); else con.Panel(c, c + h, a + h, a, white); if (s0 > s1) con.Panel(a + w, a, c, c + w, white); else con.Panel(c + w, c, a, a + w, white); }
            // roof
            var roof = new List<Vector2>(p.Length); foreach (var q in p) roof.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Roof).Poly(roof, H - .4f, Grey); Bar(con, f, S(.2f), S(.34f), H - .4f, H + 3.4f, -26, -14, plain); Bar(met, f, S(.6f), S(.66f), H - .4f, H + 1.8f, -20, -14, C(170, 174, 176)); Bar(met, f, S(.7f), S(.76f), H - .4f, H + 1.8f, -20, -14, C(170, 174, 176));
            // forecourt, palms and the railed wall along the road
            float F = Court(f, 12, 4.5f); d.Far(Mat.Yard).Panel(f.P(W, .02f, 0), f.P(W, .02f, F), f.P(0, .02f, F), f.P(0, .02f, 0), White); if (F < 5) return;
            d.solid.Panel(f.P(0, 0, F), f.P(0, 2, F), f.P(W, 2, F), f.P(W, 0, F), White); int parts = 9; float part = W / parts; for (int k = 0; k < parts; k++)
            {
                float s0 = k * part, s1 = s0 + part; if (k % 3 == 1) { Bar(con, f, s0, s1, 0, 2.05f, F - .3f, F, plain); Bar(con, f, s0 + .5f, s1 - .5f, .5f, 1.6f, F - .02f, F + .05f, C(216, 184, 146)); Bar(con, f, s0 - .05f, s1 + .05f, 2.05f, 2.15f, F - .36f, F + .06f, white); continue; }
                Bar(con, f, s0, s1, 0, 1.05f, F - .26f, F, white); for (float s = s0 + .15f; s < s1; s += .3f) Bar(rail, f, s - .03f, s + .03f, 1.05f, 2.0f, F - .15f, F - .1f, C(216, 218, 216)); Bar(rail, f, s0, s1, 1.75f, 1.8f, F - .16f, F - .09f, C(216, 218, 216));
                for (float s = s0 + .7f; s < s1; s += 1.4f) d.Put(Prop.Hedge, W3(f.P(s, 0, F - .95f)), Yaw(f.dir)); d.Put(Prop.Palm, W3(f.P(s0 + part * .5f, 0, F - 2.4f)), s0 * 37, .62f);
            }
        }
        // ---------------------------------------------------------------- around Suchitra Circle, from the user's street photographs

        /// Sides, back, roof and collision of a hand-built block; the listed edges are left for their own fronts.
        void Shell(Building b, float H, int floors, Color32 paint, params int[] own)
        {
            var p = Poly(b.pts); for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], c = p[(i + 1) % p.Length]; d.walls.Add(new Skyline.Wall { a = a, b = c, top = H }); var s = new Front(a, c, O); d.solid.Panel(s.P(0, 0, 0), s.P(0, H, 0), s.P(s.W, H, 0), s.P(s.W, 0, 0), White);
                Bar(d.Far(Mat.Paint), s, 0, s.W, H, H + .8f, -.18f, 0, paint); if (Array.IndexOf(own, i) < 0) Face(s, 0, s.W, 0, H, 0, 1, Mathf.Max(1, Mathf.RoundToInt(s.W / 3.6f)), floors, paint, .2f + i * .17f);
            }
            var roof = new List<Vector2>(p.Length); foreach (var q in p) roof.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Roof).Poly(roof, H + .02f, Grey);
        }
        Front Edge(Building b, int i) { var p = Poly(b.pts); return new Front(p[i], p[(i + 1) % p.Length], O); }
        /// Paved ground from the wall out to o.
        void Apron(in Front f, float o) => d.Far(Mat.Yard).Panel(f.P(f.W, .022f, 0), f.P(f.W, .022f, o), f.P(0, .022f, o), f.P(0, .022f, 0), White);
        /// Slim black post with two flood lamps.
        void Flood(in Front f, float s, float o) { var m = d.Near(Mat.Metal); var k = C(22, 23, 25); Bar(m, f, s - .05f, s + .05f, 0, 4.6f, o - .05f, o + .05f, k); Bar(m, f, s - .5f, s + .5f, 4.5f, 4.56f, o - .03f, o + .03f, k); foreach (float x in new[] { -.42f, .42f }) Bar(m, f, s + x - .17f, s + x + .17f, 4.5f, 4.85f, o - .12f, o + .02f, k); d.posts.Add((W3(f.P(s, 0, o)), .12f, 4.6f)); }

        /// Trends, with the clinics upstairs.
        void Trends(Building b)
        {
            const float H = 19; Shell(b, H, 5, C(126, 128, 132), 0); var f = Edge(b, 0); float W = f.W, m = 19.5f; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var dark = C(74, 79, 88); var deep = C(40, 43, 50); var pale = C(178, 182, 186);
            Bar(pt, f, 0, W, 4, 6.3f, -.4f, .35f, dark); foreach (var (s0, s1) in new[] { (0f, 1.6f), (7.9f, 9.7f), (15.3f, 16f), (19f, 21f), (27.2f, W) }) Bar(pt, f, s0, s1, 0, 4, -.4f, .3f, dark); Bar(con, f, 0, W, 0, .55f, -.4f, .45f, C(120, 116, 110));
            Mark(f, 4.75f, .5f, -.05f, 5.3f, 13, 1.5f); Mark(f, 17.5f, .5f, -.05f, 5.3f, 14, 1.5f); Mark(f, 24.1f, .5f, -.05f, 5.3f, 13, 1.5f); Face(f, 9.7f, 15.3f, .5f, 4, -.35f, 4, 3, 1, C(190, 170, 140), .2f); for (int i = 0; i < 3; i++) Bar(con, f, 9.2f, 15.8f, 0, .5f - i * .16f, .4f, .8f + i * .34f, C(108, 108, 110));
            Mark(f, 13.4f, 3.95f, .38f, 9.4f, 9); Mark(f, W - 3.5f, 4.2f, .38f, 6.2f, 9);
            // red billboard with a slanted end, a shop window beside it
            Bar(pt, f, 0, W, 6.3f, 12.2f, -.4f, .1f, dark); Mark(f, 9.6f, 6.6f, .34f, 15.4f, 12, 3); Mark(f, 17.1f, 6.9f, .16f, 5.4f, 14, 1.5f); Mark(f, 25, 6.8f, .2f, 3.6f, 15, .75f); for (int i = 0; i < 5; i++) Bar(d.Near(Mat.Metal), f, 2.4f + i * 3.4f, 2.8f + i * 3.4f, 12f, 12.2f, .1f, 1.1f, C(24, 25, 27));
            // the clinics' floors: white frames round dark glass on the left, louvres on the right
            Face(f, 0, m, 12.2f, H, 0, 4, 8, 3, C(70, 76, 88), .4f); Bar(pt, f, 2.2f, m - .6f, 12.7f, 15, 0, .16f, deep); Mark(f, 10.6f, 11.9f, .22f, 15, 10);
            foreach (var (s0, s1, y0, y1) in new[] { (1.4f, m, 12.2f, 12.7f), (1.4f, 2f, 12.2f, H), (4.6f, m, 15, 15.5f), (4.6f, 5.2f, 15, H) }) Bar(con, f, s0, s1, y0, y1, 0, .55f, pale);
            Bar(con, f, m, W, 12.2f, 14.4f, -.2f, .4f, pale); Mark(f, (m + W) * .5f, 12.3f, .46f, 8, 11); for (float y = 14.5f; y < H; y += .34f) Bar(con, f, m, W, y, y + .2f, 0, .3f, C(206, 208, 208)); Bar(con, f, m, W, 14.4f, H, -.2f, .02f, C(120, 122, 124));
            Bar(d.Far(Mat.Metal), f, 5, 9, H, H + 2.4f, -9, -5, C(168, 170, 172));
            // forecourt: rows of two-wheelers and the lamp posts
            Apron(f, 12.6f); var r = new Rng(Geo.Hash(b.id)); var kinds = new[] { Prop.BikeB, Prop.Bike, Prop.BikeC, Prop.Scooter, Prop.ScooterB }; for (float s = .8f; s < W - .6f; s += r.Range(.85f, 1.15f)) { if (s > 9.4f && s < 15.8f) continue; if (r.Next() < .16f) continue; d.Put(kinds[r.Int(5)], W3(f.P(s, .02f, 3.4f + r.Range(-.25f, .25f))), Yaw(-f.nrm) + r.Range(-14, 14)); }
            foreach (float s in new[] { 5.2f, 9.3f, 18.6f }) Flood(f, s, 5.6f); d.Put(Prop.Hatch, W3(f.P(22.6f, .02f, 9)), Yaw(f.nrm) + 24); d.Put(Prop.Sedan, W3(f.P(4, .02f, 9.4f)), Yaw(f.nrm) - 62);
        }

        /// J.B. Plaza with Karachi Bakery up a flight of steps.
        void Karachi(Building b)
        {
            const float H = 15.4f; Shell(b, H, 4, C(214, 198, 160), 1); var f = Edge(b, 1); float W = f.W, m = W - 1.9f; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var met = d.Near(Mat.Metal); var red = C(196, 44, 58); var white = C(226, 226, 222); var steel = C(186, 188, 190); var blue = C(96, 142, 190);
            // raised terrace, basement opening and stairs
            Bar(con, f, 0, m, 1.85f, 2.05f, -.4f, 2.4f, C(168, 164, 158)); Bar(pt, f, 0, m, 0, 1.85f, -.4f, .05f, C(46, 44, 44)); for (float s = .2f; s < m; s += 2.9f) Bar(con, f, s, s + .3f, 0, 1.85f, 2, 2.3f, C(170, 168, 162)); float st0 = m * .5f, st1 = m - .5f;
            for (int i = 0; i < 11; i++) Bar(con, f, st0, st1, 0, 2.05f - (i + 1) * .17f, 2.4f + i * .3f, 2.7f + i * .3f, C(126, 126, 128)); d.solid.Panel(f.P(0, 0, 2.4f), f.P(0, 2, 2.4f), f.P(m, 2, 2.4f), f.P(m, 0, 2.4f), White);
            foreach (var (s0, s1) in new[] { (.05f, st0), (st1, m) }) for (int j = 0; j < 4; j++) Bar(met, f, s0, s1, 2.3f + j * .24f, 2.335f + j * .24f, 2.3f, 2.34f, steel); foreach (float s in new[] { st0, st1 }) { for (int i = 0; i < 4; i++) Bar(met, f, s - .025f, s + .025f, 2.05f - i * .62f, 3.05f - i * .62f, 2.36f + i * 1.08f, 2.41f + i * 1.08f, steel); Vector3 a = f.P(s - .03f, 3.0f, 2.38f), c = f.P(s - .03f, 1.14f, 5.62f), w = f.dir * .06f, h = Vector3.up * .05f; met.Panel(a + w, a, c, c + w, steel); met.Panel(a + h, a + w + h, c + w + h, c + h, steel); }
            Face(f, .9f, m - .2f, 2.05f, 5.3f, -.1f, 4, 5, 1, C(110, 86, 70), .6f); Bar(pt, f, 0, .9f, 2.05f, 6.2f, -.3f, .1f, C(58, 56, 58));
            // pink and white awning
            for (int i = 0; i < 9; i++) { float s0 = m * i / 9f, s1 = m * (i + 1) / 9f; var k = i % 3 == 1 ? C(222, 150, 164) : C(222, 218, 208); pt.Panel(f.P(s1, 6.2f, .1f), f.P(s1, 5.3f, 2.3f), f.P(s0, 5.3f, 2.3f), f.P(s0, 6.2f, .1f), k); pt.Panel(f.P(s0, 5.0f, 2.3f), f.P(s0, 5.3f, 2.3f), f.P(s1, 5.3f, 2.3f), f.P(s1, 5.0f, 2.3f), k); }
            Board(f, m * .5f, 6.3f, .42f, m - .2f, 21, 4.8f);
            // striped piers, two bands of blue glass and the name of the building
            Face(f, 1.7f, m - .7f, 8.4f, 10.5f, .02f, 4, 8, 1, blue, .3f); Face(f, 1.7f, m - .7f, 11.5f, 14.2f, .02f, 4, 8, 1, blue, .8f); Bar(con, f, 0, m, 10.5f, 11.5f, -.3f, .16f, white); Mark(f, m * .52f, 10.35f, .2f, 4.6f, 22);
            foreach (var (s0, s1) in new[] { (0f, 1.7f), (m - .7f, m) }) for (int i = 0; i < 6; i++) Bar(pt, f, s0, s1, 8.3f + i, 9.3f + i, -.3f, .14f, i % 2 == 0 ? red : white); Bar(pt, f, -.5f, m + .3f, 14.2f, 14.75f, -.3f, 1.3f, red);
            Bar(con, f, m, W, 0, H, -.3f, .1f, white); foreach (float y in new[] { 8.2f, 11.6f }) Bar(pt, f, m + .5f, W - .35f, y, y + 1.6f, .1f, .13f, C(32, 74, 178)); Face(f, 0, W, 14.7f, H, 0, -1, 1, 1, white, .5f);
            Apron(f, 13.4f); d.Put(Prop.Suv, W3(f.P(2.2f, .02f, 9.6f)), Yaw(-f.nrm) + 12); d.Put(Prop.HatchB, W3(f.P(8.2f, .02f, 10)), Yaw(-f.nrm) - 6); d.Put(Prop.Shrub, W3(f.P(W - .8f, 0, 3)), 40, 1.3f);
        }

        /// My Friends Circle Restaurant: three storeys of red bands and glass, planter wall in front, mast on the roof.
        void Friends(Building b)
        {
            const float H = 11.2f; Shell(b, H, 3, C(206, 204, 198), 0, 4); var pt = d.Far(Mat.Paint); var con = d.Far(Mat.Paint); var met = d.Far(Mat.Metal); var red = C(196, 24, 36); var deep = C(168, 20, 32); foreach (int i in new[] { 4, 0 })
            {
                var f = Edge(b, i); float W = f.W; Face(f, 0, W, 0, 3.7f, 0, 4, Mathf.RoundToInt(W / 2), 1, C(96, 78, 66), .3f + i); foreach (var (y0, y1) in new[] { (3.7f, 4.8f), (6.9f, 7.7f), (9.4f, H + .9f) }) { Bar(pt, f, 0, W, y0, y1, -.2f, .5f, red); for (float s = 1.3f; s < W; s += 1.3f) Bar(d.Near(Mat.Paint), f, s, s + .025f, y0 + .02f, y1 - .02f, .5f, .507f, deep); }
                Face(f, 0, W, 4.8f, 6.9f, .1f, 4, Mathf.RoundToInt(W), 1, C(176, 180, 178), .5f); Face(f, 0, W, 7.7f, 9.4f, .1f, 4, Mathf.RoundToInt(W), 1, C(128, 130, 128), .7f); Bar(pt, f, 0, 1.1f, 0, H + .9f, -.2f, .6f, red); float e = i == 4 ? 1.5f : .4f, w = W - 1.3f - e;
                Mark(f, 1.2f + w * .5f, 10.1f, .62f, w, 16, 10); Mark(f, 1.2f + w * .5f, 3.85f, .56f, w, 17, 14); if (i == 4) { Bar(pt, f, W - 1.35f, W + .15f, 0, H + 1.9f, -.2f, .8f, red); Mark(f, W - .6f, 5.4f, .84f, 1.75f, 18, .25f); }
            }
            var g = Edge(b, 4); float G = g.W; var brown = C(134, 92, 72); foreach (var (s0, s1) in new[] { (.4f, G * .52f), (G * .66f, G - .2f) }) { Bar(con, g, s0, s1, .25f, 1.75f, 3.0f, 3.25f, brown); Bar(con, g, s0, s1, 0, .25f, 2.9f, 3.35f, C(36, 34, 34)); d.solid.Panel(g.P(s0, 0, 3.3f), g.P(s0, 2, 3.3f), g.P(s1, 2, 3.3f), g.P(s1, 0, 3.3f), White); foreach (float s in new[] { s0, s1 }) Bar(con, g, s - .24f, s + .24f, 0, 2.5f, 2.9f, 3.38f, C(120, 74, 56)); for (float s = s0 + .8f; s < s1 - .5f; s += 1.5f) for (int k = 0; k < 9; k++) { float q = (k % 3 - 1) * .2f, y = 1 + (k / 3 - 1) * .24f; Bar(d.Near(Mat.Paint), g, s + q - .035f, s + q + .035f, y - .035f, y + .035f, 3.25f, 3.262f, C(220, 210, 200)); } }
            for (int k = 0; k < 4; k++) { float s = G * (k < 2 ? .50f : .68f) + (k % 2) * (k < 2 ? -.9f : .9f); var at = W3(g.P(s, 0, 3.9f)); d.Near(Mat.Tank).Drum(L(at), .2f, .4f, 10, C(186, 74, 42)); d.Put(Prop.Weed, at + Vector3.up * .4f, k * 70, 1.1f); }
            // lattice mast
            foreach (var (x, z) in new[] { (-.8f, -.8f), (.8f, -.8f), (.8f, .8f), (-.8f, .8f) }) Bar(met, g, 8 + x - .05f, 8 + x + .05f, H, H + 10, -5 + z - .05f, -5 + z + .05f, C(150, 92, 84)); for (int k = 0; k < 9; k++) { float y = H + .6f + k * 1.1f; foreach (float z in new[] { -.8f, .8f }) { Bar(met, g, 7.2f, 8.8f, y, y + .05f, -5 + z - .025f, -5 + z + .025f, C(160, 156, 152)); Bar(met, g, 8 + z - .025f, 8 + z + .025f, y, y + .05f, -5.8f, -4.2f, C(160, 156, 152)); } } Bar(met, g, 8.7f, 9.1f, H + 8, H + 9.6f, -5.2f, -4.8f, C(214, 216, 216)); Bar(met, g, 6.9f, 7.3f, H + 7.6f, H + 9.2f, -5.2f, -4.8f, C(214, 216, 216));
        }

        /// Corner of High Tension Road: Pizza Hut and McDonald's towards the highway, Alanati and its hotel along the side road.
        void Alanati(Building b)
        {
            const float H = 20.6f, Y = 9; Shell(b, H, 5, C(168, 160, 150), 0, 3); var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var sand = C(214, 188, 156); var pane = C(206, 206, 184); var black = C(34, 32, 34); var brown = C(104, 74, 58); var frame = C(226, 224, 218); var step = C(92, 90, 90);
            var f = Edge(b, 0); float W = f.W; // ---- highway side
            Bar(con, f, 0, W, H, H + 1.1f, -.3f, .7f, sand); Bar(con, f, 0, 2.4f, Y, H, -.2f, .6f, sand); Bar(con, f, 25, W, Y, H, -.2f, .7f, sand); Face(f, 2.4f, 22.3f, Y, H, .1f, 4, 14, 6, pane, .3f); Bar(pt, f, 22.3f, 25, 0, H, -.2f, .3f, brown); for (float y = Y + 1; y < H; y += .5f) Bar(d.Near(Mat.Paint), f, 22.3f, 25, y, y + .03f, .3f, .31f, C(78, 54, 42));
            Bar(con, f, -2.6f, 24.4f, Y - .9f, Y + .1f, -.2f, 2.7f, sand); Face(f, 0, 22.3f, 5, Y - .9f, 0, 4, 9, 1, C(150, 156, 152), .6f); foreach (var (s0, s1) in new[] { (0f, 2.1f), (11.9f, 13.1f), (24.6f, 25.6f) }) Bar(con, f, s0, s1, 0, Y - .9f, -.2f, .5f, C(84, 82, 82)); Bar(con, f, 0, W, 0, .55f, -.2f, 1.1f, step); Bar(con, f, 0, W, 0, .37f, 1.1f, 1.5f, step); Bar(con, f, 0, W, 0, .19f, 1.5f, 1.9f, step); Bar(con, f, W - 2.4f, W, 0, Y, -.2f, .5f, sand);
            Face(f, 2.1f, 11.9f, .55f, 3.7f, .02f, 4, 5, 1, C(96, 70, 58), .2f); Bar(pt, f, 2.1f, 11.9f, 3.7f, 5.1f, 0, .55f, black); Mark(f, 7, 3.72f, .57f, 9.6f, 36, 7); Bar(pt, f, 2.1f, 11.9f, 3.6f, 3.7f, 0, .6f, C(214, 34, 38));
            Bar(con, f, 13.1f, 25.4f, 4.75f, 5.15f, 0, .95f, frame); Bar(con, f, 13.1f, 13.5f, 0, 4.75f, 0, .95f, frame); Bar(pt, f, 13.5f, 25.4f, 3.3f, 4.75f, 0, .7f, black); Mark(f, 19.4f, 3.3f, .72f, 11.4f, 37, 8); Face(f, 13.5f, 25, .55f, 3.3f, .32f, 4, 6, 1, C(74, 66, 58), .8f); Mark(f, 21, .6f, .5f, 1.5f, 39, .6f); Mark(f, 23.65f, 11.4f, .55f, 2.9f, 38, 1); Mark(f, 1.05f, .8f, .55f, 1.7f, 39, .6f);
            float F = Court(f, 11, .9f); Apron(f, F); var r = new Rng(Geo.Hash(b.id)); var kinds = new[] { Prop.ScooterB, Prop.Scooter, Prop.Bike, Prop.BikeB, Prop.BikeC }; void Rows(in Front g, float s0, float s1, float o) { for (float s = s0; s < s1; s += r.Range(.82f, 1.05f)) if (r.Next() > .12f) d.Put(kinds[r.Int(5)], W3(g.P(s, .02f, o + r.Range(-.2f, .2f))), Yaw(-g.nrm) + r.Range(-12, 12)); }
            Rows(f, 9, 17.5f, 3.5f); Rows(f, 0, 5, 3.6f); d.Put(Prop.Sedan, W3(f.P(21, .02f, 6.6f)), Yaw(f.dir) + 24); foreach (float s in new[] { 5f, 24f }) { var at = f.P(s, 0, F - 1.6f); con.Box(at, f.dir, f.nrm, 1.9f, .45f, 1.9f, step); d.Put(Prop.Palm, W3(at + Vector3.up * .4f), s * 40, .62f); d.posts.Add((W3(at), 1, 1)); }
            var e = Edge(b, 3); float V = e.W, m = V * .5f; // ---- High Tension Road side, left to right
            Bar(con, e, 0, V + .7f, H, H + 1.1f, -.3f, .7f, sand); Bar(pt, e, 0, m, Y, H, -.2f, .05f, brown); for (float y = Y + .5f; y < H; y += .5f) Bar(d.Near(Mat.Paint), e, 0, m, y, y + .03f, .05f, .06f, C(78, 54, 42)); for (int k = 0; k < 3; k++) { float y = 10.7f + k * 3.2f; Bar(con, e, 0, m - 1.2f, y, y + 2.1f, 0, .45f, frame); Face(e, .4f, m - 1.7f, y + .3f, y + 1.8f, .47f, 4, 10, 1, pane, .3f * k); }
            Face(e, m, V - 3, Y, H, .1f, 4, 13, 6, pane, .5f); Bar(con, e, V - 3, V, Y, H, -.2f, .6f, sand); Bar(con, e, 0, V + .6f, Y - .9f, Y + .1f, -.2f, 2.1f, sand); Board(e, V - 5.2f, 17.3f, .95f, 6.6f, 41, 2.2f);
            Bar(con, e, 0, V, 0, .8f, -.2f, 1.2f, step); Bar(con, e, 0, V, 0, .53f, 1.2f, 1.6f, step); Bar(con, e, 0, V, 0, .27f, 1.6f, 2f, step); Face(e, 2, V, .8f, 5, 0, 4, 20, 1, C(64, 70, 68), .4f); Face(e, m + 2, V, 5, Y - .9f, 0, 4, 9, 1, C(150, 156, 152), .6f); Bar(pt, e, 0, m + 2, 5, Y - .9f, -.2f, .02f, C(126, 88, 62)); foreach (float s in new[] { 0f, 13f, m + 2, V * .74f, V - 2.2f }) Bar(con, e, s, s + 1.6f, 0, Y - .9f, -.2f, .5f, C(58, 58, 60));
            for (int k = 0; k < 4; k++) { Mark(e, 3.2f + k * 2.9f, 5.2f, .1f, 2.75f, 43, 1); Bar(pt, e, 4.55f + k * 2.9f, 4.72f + k * 2.9f, 5, Y - .9f, 0, .5f, brown); }
            Bar(con, e, 14.6f, m + 3, 5.1f, 6, 0, 4.4f, C(92, 64, 50)); Mark(e, (14.6f + m + 3) * .5f, 5.75f, 4.2f, 8.2f, 40); foreach (float s in new[] { 14.9f, m + 2.6f }) Bar(con, e, s, s + .22f, 0, 5.1f, 4, 4.22f, C(60, 58, 58));
            Bar(pt, e, m + 4, V - 3, 3.9f, 5.2f, 0, 2.4f, C(75, 38, 34)); Mark(e, (m + 4 + V - 3) * .5f, 3.85f, 2.43f, V - m - 7.6f, 42, 9);
            float R = Court(e, 6, 1); Apron(e, R); d.solid.Panel(e.P(0, 0, 2), e.P(0, 2, 2), e.P(V, 2, 2), e.P(V, 0, 2), White); Rows(e, m + 4, V - 2, 3.7f); foreach (float s in new[] { 5.6f, m + 3.8f }) d.Put(Prop.Palm, W3(e.P(s, 0, 2.7f)), s * 50, .7f);
            d.Put(Prop.Tanks, W3(f.P(9, H, -12)), 15); d.Put(Prop.Tanks, W3(f.P(18, H, -30)), 70);
        }

        /// Konark Hospitals, Pipe Line Road: white slab front with a tall blue window, brown cladding below, sun sails over the parking.
        void Konark(Building b)
        {
            const float H = 18; int e0 = Landmarks[b.id].front; var white = C(226, 224, 216); Shell(b, H, 5, white, e0); var f = Edge(b, e0); float W = f.W; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var blue = C(104, 164, 216); var brown = C(98, 62, 50); var steel = C(182, 184, 186);
            Face(f, 0, W, 0, H + .8f, .02f, -1, 1, 1, white, .1f); Bar(con, f, W * .43f, W * .47f, 6.6f, H + .8f, 0, .35f, white); Bar(con, f, W * .66f, W * .90f, 6.6f, H + 1.6f, 0, .4f, white); Bar(con, f, -.3f, W * .42f, 14.2f, H + .3f, 0, .9f, C(196, 184, 156)); Bar(con, f, -.4f, W * .43f, 13.9f, 14.2f, 0, 1.1f, white); Bar(con, f, -.4f, W * .43f, H + .3f, H + .6f, 0, 1.1f, white);
            Face(f, W * .19f, W * .29f, .9f, 13.9f, .12f, 4, 1, 4, blue, .2f); Face(f, W * .47f, W * .66f, 7.6f, H + .6f, .1f, 4, 4, 3, blue, .5f); Face(f, W * .905f, W * .945f, .9f, H + .8f, .08f, 4, 1, 5, blue, .7f);
            foreach (var (s0, s1) in new[] { (.36f, .47f), (.66f, .905f), (.945f, 1f) }) { Bar(pt, f, W * s0, W * s1, .9f, 7.4f, 0, .16f, brown); for (float y = 1.8f; y < 7.4f; y += .92f) Bar(d.Near(Mat.Paint), f, W * s0, W * s1, y, y + .03f, .16f, .17f, C(62, 40, 34)); } Bar(con, f, W * .68f, W * .79f, .9f, 7.4f, .1f, .3f, C(198, 190, 172));
            // entrance: steps, dark doors, sloping canopy
            Bar(con, f, 0, W, 0, .95f, 0, .5f, C(128, 122, 114)); for (int i = 0; i < 6; i++) Bar(con, f, W * .44f, W * .68f, 0, .95f - i * .16f, .5f + i * .32f, .82f + i * .32f, C(140, 136, 128)); Face(f, W * .47f, W * .66f, .95f, 6.4f, .06f, 4, 3, 2, C(66, 56, 50), .4f); { Vector3 a = f.P(W * .40f, 7.5f, 0), c = f.P(W * .40f, 6.7f, 2.6f), e = f.P(W * .73f, 6.7f, 2.6f), g = f.P(W * .73f, 7.5f, 0), y = Vector3.up * .22f; con.Panel(g + y, e + y, c + y, a + y, C(176, 168, 152)); con.Panel(a, c, e, g, C(150, 142, 128)); con.Panel(c, c + y, e + y, e, C(188, 180, 164)); }
            foreach (float s in new[] { W * .43f, W * .69f }) for (int j = 0; j < 3; j++) Bar(d.Near(Mat.Metal), f, s - .02f, s + .02f, 1.2f + j * .3f, 1.23f + j * .3f, 0, 1.6f, steel);
            // gate posts with the name board, sails on both sides, bench, cars
            float F = Court(f, 12, .9f), o1 = F - 3.2f; foreach (float s in new[] { W * .28f, W * .66f, -1.6f, W + 1.4f }) { Bar(con, f, s - .28f, s + .28f, 0, 1.5f, o1 - .28f, o1 + .28f, C(178, 168, 148)); Bar(pt, f, s - .1f, s + .1f, 1.5f, s < 0 || s > W ? 4.2f : 7.1f, o1 - .1f, o1 + .1f, C(212, 210, 204)); d.posts.Add((W3(f.P(s, 0, o1)), .32f, 4)); }
            Board(f, W * .47f, 4.7f, o1 + .3f, W * .40f, 44, 2.7f); foreach (var (s0, s1) in new[] { (-3.4f, W * .27f), (W * .67f, W + 3.2f) }) { Vector3 a = f.P(s0, 4.3f, 1), c = f.P(s0, 3.5f, o1 + .5f), e = f.P(s1, 3.5f, o1 + .5f), g = f.P(s1, 4.3f, 1), y = Vector3.up * .05f; var k = C(206, 194, 166); var sail = d.Far(Mat.Paint); sail.Panel(g + y, e + y, c + y, a + y, k); sail.Panel(a, c, e, g, C(168, 158, 136)); sail.Panel(c - y * 6, c + y, e + y, e - y * 6, k); }
            Apron(f, F); d.Put(Prop.Suv, W3(f.P(W * .47f, .02f, o1 - 1)), Yaw(f.nrm) + 8); d.Put(Prop.HatchB, W3(f.P(W * .83f, .02f, o1 - 2)), Yaw(f.nrm) - 4); d.Put(Prop.Hatch, W3(f.P(W * .06f, .02f, o1 - 2.2f)), Yaw(-f.nrm) - 14); d.Put(Prop.Bench, W3(f.P(W * .86f, .02f, 1.4f)), Yaw(f.nrm)); foreach (float s in new[] { W + 1.8f, W + 2.7f, W + 3.5f }) d.Put(Prop.Scooter, W3(f.P(s, .02f, 4)), Yaw(f.nrm) + 20);
            { Vector3 a = f.P(0, H + .8f, -.4f), c = f.P(W * .5f, H + 3.4f, -.4f), e = f.P(W * .5f, H + .8f, -.4f); d.Far(Mat.Iron).Quad(a, Vector3.Lerp(a, c, .5f), c, e, default, new Vector4(3, 1), new Vector4(6, 3), new Vector4(6, 0), default, C(60, 140, 136)); }
        }

        /// Cafe Anvika's block, opposite Konark: cafe on a raised terrace, dentist and gym behind glass, clinics on the left half.
        void Anvika(Building b)
        {
            const float H = 14; var sand = C(214, 188, 150); Shell(b, H, 4, sand, 0); var f = Edge(b, 0); float W = f.W, m = W * .48f; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var met = d.Near(Mat.Metal); var steel = C(184, 186, 188); var brown = C(84, 52, 46);
            // left half: small windows with brown lattices, boards of the clinics
            Face(f, 0, m, 0, H, .01f, 1, 5, 4, C(206, 190, 162), .4f); foreach (float s in new[] { 2.2f, 8.8f }) { Bar(con, f, s - .7f, s + .7f, 5.2f, H - .6f, 0, .22f, C(126, 84, 62)); for (float y = 5.5f; y < H - 1; y += .5f) Bar(d.Near(Mat.Paint), f, s - .55f, s + .55f, y, y + .25f, .22f, .25f, C(92, 58, 42)); } Bar(con, f, 0, m, 4.4f, 4.7f, 0, 1.1f, C(190, 170, 140));
            Face(f, .4f, m - .4f, .5f, 3, .06f, 4, 6, 1, C(76, 72, 70), .7f); Board(f, 2.6f, 3.1f, .4f, 4.4f, 50, 7); Board(f, 11.6f, 4.9f, 1.3f, 3.2f, 48, 1.4f); Bar(met, f, 5.96f, 6.04f, 0, 5, 1.2f, 1.28f, C(60, 62, 64)); Board(f, 6, 5, 1.4f, 1.6f, 49, .8f); Bar(pt, f, 5.4f, 9.4f, 3, 4.2f, .1f, .34f, C(206, 44, 42)); Bar(pt, f, 9.7f, m - .2f, 3.2f, 4.1f, .1f, .34f, C(46, 86, 158));
            // right half: glass floors behind a sand-coloured frame
            Bar(con, f, m, m + .7f, 0, H + .8f, -.2f, .5f, sand); Bar(con, f, W - .7f, W, 0, H + .8f, -.2f, .5f, sand); Bar(con, f, m, W, H - .9f, H + .8f, -.2f, .5f, sand); Face(f, m + .7f, W - .7f, 5.6f, H - .9f, .1f, 4, 7, 2, C(110, 142, 150), .3f); Bar(con, f, m + .7f, W - .7f, 9, 9.35f, 0, .3f, C(204, 206, 206)); Mark(f, W - 4.2f, 5.9f, .14f, 4.4f, 47, 1.5f); Board(f, (m + W) * .5f + 1.4f, 9.7f, .8f, 10, 46, 5);
            Bar(pt, f, m + .2f, W + .1f, 3.95f, 5.6f, 0, .9f, brown); Mark(f, (m + W) * .5f, 3.9f, .93f, W - m - 1.4f, 45, 7); Face(f, m + .7f, W - .7f, 1.2f, 3.95f, .04f, 4, 7, 1, C(70, 82, 74), .6f); foreach (float s in new[] { m + 3.4f, W - 4 }) Bar(con, f, s, s + .5f, 1.2f, 3.95f, 1.6f, 2.1f, C(120, 150, 128));
            Bar(con, f, m, W, 0, 1.2f, 0, 2.3f, C(150, 144, 134)); d.solid.Panel(f.P(m, 0, 2.3f), f.P(m, 2, 2.3f), f.P(W, 2, 2.3f), f.P(W, 0, 2.3f), White); float q = (m + W) * .5f; for (int i = 0; i < 6; i++) Bar(con, f, q - 1.6f, q + 1.6f, 0, 1.2f - (i + 1) * .17f, 2.3f + i * .3f, 2.6f + i * .3f, C(134, 130, 122)); foreach (var (s0, s1) in new[] { (m + .2f, q - 1.6f), (q + 1.6f, W) }) { for (int j = 0; j < 3; j++) Bar(met, f, s0, s1, 1.5f + j * .3f, 1.53f + j * .3f, 2.22f, 2.26f, steel); for (float s = s0; s <= s1; s += 1.3f) Bar(met, f, s, s + .04f, 1.2f, 2.14f, 2.21f, 2.26f, steel); }
            Bar(con, f, 0, m, 0, .4f, 0, 1.3f, C(150, 144, 134)); float F = Court(f, 5.8f, .9f); Apron(f, F); foreach (var (s, p) in new[] { (m - 1.4f, Prop.ScooterB), (m - .4f, Prop.Bike), (m + .8f, Prop.Scooter), (W - 1.2f, Prop.BikeB), (3.4f, Prop.BikeC) }) d.Put(p, W3(f.P(s, .02f, 3.7f)), Yaw(-f.nrm) + s * 3 % 17); d.Put(Prop.Tanks, W3(f.P(9, H, -7)), 30); d.Put(Prop.Tanks, W3(f.P(22, H, -8)), 70);
        }

        /// Suraksha Women and Children Hospital above a motorcycle showroom: blue glass with white floor bands.
        void Suraksha(Building b)
        {
            const float H = 22.6f, G = 5; int e = Landmarks[b.id].front; Shell(b, H, 6, C(178, 182, 186), e); var f = Edge(b, e); float W = f.W, m = W * .47f, q = W * .86f; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var band = C(222, 224, 224); var grey = C(168, 172, 178); var glass = C(92, 156, 200);
            Face(f, 0, q, G, H + .4f, .05f, 4, 22, 5, glass, .3f); for (int i = 0; i <= 5; i++) { float y = G + .3f + i * 3.48f; Bar(con, f, 0, q, y, y + .42f, 0, .24f, band); if (i < 5) foreach (var (s0, s1) in new[] { (0f, 1.9f), (q - 4.2f, q) }) foreach (float k in new[] { 1.3f, 2.2f }) Bar(con, f, s0, s1, y + k, y + k + .16f, 0, .34f, band); }
            var r = new Rng(91); for (int i = 0; i < 12; i++) { float s = 2 + r.Int(17) * 1.07f + .1f, y = G + 1.1f + r.Int(5) * 3.48f; Bar(d.Near(Mat.Paint), f, s, s + .86f, y, y + 1.1f, .06f, .5f, i % 4 == 0 ? C(40, 74, 190) : C(48, 60, 68)); }
            Bar(con, f, q, W, 0, H + .8f, -.2f, .45f, grey); for (float y = 1.2f; y < H; y += 1.2f) Bar(d.Near(Mat.Paint), f, q, W, y, y + .03f, .45f, .46f, C(126, 130, 136)); for (float s = q + 1.2f; s < W; s += 1.2f) Bar(d.Near(Mat.Paint), f, s, s + .03f, G, H + .8f, .45f, .46f, C(126, 130, 136));
            // showroom on the left, hospital entrance on the right
            Face(f, 0, m, .2f, 3.7f, .02f, 4, 7, 1, C(52, 50, 50), .6f); Bar(pt, f, -.2f, m, 3.7f, G, 0, 1.2f, C(34, 34, 36)); Bar(pt, f, -.2f, m, 4.7f, 4.85f, 0, 1.24f, C(214, 116, 38)); Mark(f, 3.4f, 3.62f, 1.23f, 5, 51); foreach (float s in new[] { .3f, m * .5f, m - .4f }) Bar(con, f, s - .3f, s + .3f, 0, 3.7f, 0, .7f, C(88, 88, 90));
            Face(f, m, q, .2f, 3.6f, .02f, 4, 6, 1, C(70, 82, 96), .9f); Board(f, (m + W + .8f) * .5f, 3.7f, 1.35f, W - m + .4f, 52, 8); Bar(con, f, m, W + .4f, 3.45f, 3.7f, 0, 1.4f, band); Bar(pt, f, m, m + 3.4f, .2f, 3.45f, 0, .3f, C(34, 74, 158));
            foreach (float s in new[] { m + 4, m + 7.4f, W - .3f }) Bar(con, f, s - .12f, s + .12f, 0, 3.5f, 1.1f, 1.34f, band); Bar(pt, f, m + 7.6f, W, 0, .9f, 2.2f, 2.5f, C(52, 110, 168));
            float F = Court(f, 15, .9f); Apron(f, F); var kinds = new[] { Prop.BikeC, Prop.Bike, Prop.BikeB }; for (float s = .6f; s < m - 1; s += r.Range(.85f, 1.1f)) d.Put(kinds[r.Int(3)], W3(f.P(s, .02f, 3.2f)), Yaw(f.nrm) + r.Range(-10, 10)); d.Put(Prop.Suv, W3(f.P(m + 5, .02f, 6.2f)), Yaw(f.dir)); d.Put(Prop.Hatch, W3(f.P(m + 3.6f, .02f, F - 3)), Yaw(-f.nrm) + 6); d.Put(Prop.Sedan, W3(f.P(W - .6f, .02f, 7.4f)), Yaw(f.nrm) + 34); d.Put(Prop.Van, W3(f.P(m - 4.6f, .02f, 7.4f)), Yaw(-f.dir) + 8);
            { float s = m + .4f, o = F * .55f; Bar(con, f, s - 2.6f, s + 2.4f, 0, .7f, o - 1.4f, o + 1.4f, C(146, 138, 126)); d.solid.Panel(f.P(s - 2.6f, 0, o + 1.4f), f.P(s - 2.6f, 2, o + 1.4f), f.P(s + 2.4f, 2, o + 1.4f), f.P(s + 2.4f, 0, o + 1.4f), White); d.Put(Prop.PowerBox, W3(f.P(s - 1.6f, .7f, o)), Yaw(f.nrm)); d.Put(Prop.UtilityBox, W3(f.P(s + 1.3f, .7f, o)), Yaw(f.nrm)); d.Put(Prop.Pole, W3(f.P(s, 0, o)), Yaw(f.dir)); d.Put(Prop.Shrub, W3(f.P(s + .4f, .7f, o + .6f)), 30, .8f); }
        }

        // ---------------------------------------------------------------- small parts the fronts share

        /// Square bar between any two points.
        static void Strut(MeshBuf m, Vector3 a, Vector3 b, float t, Color32 c)
        {
            var u = b - a; float l = u.magnitude; if (l < .01f) return; u /= l; var s = Vector3.Cross(u, Mathf.Abs(u.y) > .9f ? Vector3.right : Vector3.up).normalized; var z = Vector3.Cross(u, s); t *= .5f;
            for (int k = 0; k < 4; k++) { var n = k == 0 ? s : k == 1 ? -s : k == 2 ? z : -z; var q = Vector3.Cross(n, u) * t; var o = n * t; m.Panel(a + o - q, b + o - q, b + o + q, a + o + q, c); }
        }
        /// Window in a raised frame, sometimes with the outdoor unit of an air conditioner below it.
        void Pane(in Front f, float s, float y, float w, float h, Color32 frame, Color32 glass, bool cool = false, float o = 0)
        {
            var pt = d.Far(Mat.Paint); float a = s - w * .5f, c = s + w * .5f; Bar(pt, f, a - .17f, c + .17f, y - .17f, y, o, o + .17f, frame); Bar(pt, f, a - .17f, c + .17f, y + h, y + h + .17f, o, o + .17f, frame); Bar(pt, f, a - .17f, a, y, y + h, o, o + .17f, frame); Bar(pt, f, c, c + .17f, y, y + h, o, o + .17f, frame);
            Face(f, a, c, y, y + h, o + .05f, 4, w > 1 ? 2 : 1, 1, glass, s * .137f % 1); if (w > 1) for (float x = a + .14f; x < s; x += .14f) Bar(d.Near(Mat.Metal), f, x, x + .014f, y, y + h, o + .1f, o + .115f, C(214, 212, 206)); if (cool) d.Put(Prop.Aircon, W3(f.P(s + w * .3f, y - .86f, o + .24f)), Yaw(-f.nrm));
        }
        /// Steel railing: three bars and posts.
        void Rail(in Front f, float s0, float s1, float y, float o) { var m = d.Near(Mat.Metal); var k = C(188, 190, 192); if (s1 - s0 < .3f) return; for (int j = 0; j < 3; j++) Bar(m, f, s0, s1, y + .3f + j * .3f, y + .335f + j * .3f, o - .02f, o + .02f, k); for (float s = s0; s <= s1; s += 1.3f) Bar(m, f, s, s + .04f, y, y + .94f, o - .025f, o + .025f, k); }
        /// Flight of steps going out from o, with a handrail on both sides.
        void Steps(in Front f, float s0, float s1, float top, float o, Color32 c)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(top / .17f)); var m = d.Far(Mat.Paint); for (int i = 0; i < n - 1; i++) Bar(m, f, s0, s1, 0, top * (n - 1 - i) / n, o + i * .29f, o + (i + 1) * .29f, i % 2 == 0 ? c : Shade(c, .93f));
            float e = o + (n - 1) * .29f; var k = C(188, 190, 192); foreach (float s in new[] { s0 + .04f, s1 - .04f }) { var r = d.Near(Mat.Metal); Strut(r, f.P(s, top + .92f, o), f.P(s, .95f, e), .045f, k); Strut(r, f.P(s, top + .5f, o), f.P(s, .5f, e), .03f, k); Bar(r, f, s - .02f, s + .02f, 0, .95f, e - .02f, e + .02f, k); }
        }
        /// Cloth awning sloping down from the wall, striped when two colours are given.
        void Awning(in Front f, float s0, float s1, float y, float reach, float drop, Color32 c, Color32 c2)
        {
            var m = d.Far(Mat.Paint); int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / .42f)); for (int i = 0; i < n; i++) { float a0 = Mathf.Lerp(s0, s1, i / (float)n), a1 = Mathf.Lerp(s0, s1, (i + 1f) / n); var k = i % 2 == 0 ? c : c2; Vector3 a = f.P(a0, y, .02f), b = f.P(a0, y - drop, reach), e = f.P(a1, y - drop, reach), g = f.P(a1, y, .02f), v = Vector3.down * .26f, u = Vector3.up * .02f; m.Panel(g + u, e + u, b + u, a + u, k); m.Panel(a, b, e, g, Shade(k, .7f)); m.Panel(b + v, b + u, e + u, e + v, k); m.Panel(e + v, e, b, b + v, Shade(k, .7f)); }
        }
        /// Shop front: dark glass with the goods lit behind it.
        void Shop(in Front f, float s0, float s1, float y0, float y1, int goods, Color32 glass)
        {
            Face(f, s0, s1, y0, y1, .03f, 4, Mathf.Max(2, Mathf.RoundToInt((s1 - s0) / 1.3f)), 1, glass, s0 * .21f % 1); float h = (y1 - y0) * .86f, w = h * 1.5f; int n = Mathf.Max(1, Mathf.FloorToInt((s1 - s0) / (w + .1f))); float g = (s1 - s0) / n; w = Mathf.Min(w, g - .12f); for (int i = 0; i < n; i++) Mark(f, s0 + g * (i + .5f), y0 + .06f, .05f, w, goods, 1.5f);
            var m = d.Near(Mat.Metal); for (float s = s0; s <= s1 + .01f; s += (s1 - s0) / 3) Bar(m, f, s - .03f, s + .03f, y0, y1, .02f, .09f, C(60, 60, 62));
        }
        void Parked(in Front f, float s0, float s1, float o, uint seed, float skip) { var r = new Rng(seed); var kinds = new[] { Prop.BikeB, Prop.Bike, Prop.BikeC, Prop.Scooter, Prop.ScooterB }; for (float s = s0; s < s1; s += r.Range(.95f, 1.6f)) { if (r.Next() < skip) continue; d.Put(kinds[r.Int(5)], W3(f.P(s, .02f, o + r.Range(-.25f, .25f))), Yaw(-f.nrm) + r.Range(-16, 16)); } }

        /// Excellencia Junior College, High Tension Road: textured cream block over a raised row of shops.
        void Excellencia(Building b)
        {
            const float H = 21.6f, T = 1.35f; var cream = C(228, 200, 142); var white = C(236, 233, 224); Shell(b, H, 7, cream, 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); var glass = C(118, 140, 132); Face(f, 0, W, 0, H + .1f, .005f, -1, 1, 1, cream, .3f); Bar(pt, f, 20.4f, W, 0, 8.6f, 0, .04f, white);
            foreach (float y in new[] { 9.9f, 12.4f, 15.4f, 18.4f }) Bar(pt, f, 0, W, y - .08f, y + .08f, 0, .08f, white); var cols = new[] { 2.2f, 7.4f, 12.8f, 17.6f, 23.6f };
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) if (!(j == 1 && i is 1 or 2 && j == 1 || j == 1 && i == 3)) Pane(f, cols[i], 10.35f + j * 3, 1.9f, 1.35f, white, C(104, 118, 112), i > 0 && (i + j) % 4 != 1);
            Board(f, 12.9f, 12.75f, .55f, 11.4f, 53, 5); Board(f, 10.1f, 15.35f, .3f, 3.5f, 70, 1.7f); Board(f, 9.8f, 8.45f, .5f, 10.6f, 54, 8);
            Face(f, 3.4f, 8.8f, 6.3f, 8.5f, .03f, 4, 4, 1, C(58, 72, 78), .4f); Face(f, 9.8f, 14, 6.3f, 8.5f, .03f, 4, 3, 1, glass, .2f); Face(f, 14.8f, 20, 6.3f, 8.9f, .03f, 4, 2, 1, C(150, 172, 158), .7f); Board(f, 1.8f, 6.25f, .55f, 1, 60, .4f);
            // shops up on the terrace
            Shop(f, .2f, 3.5f, T, 4.7f, 87, C(96, 88, 78)); Shop(f, 3.9f, 8.2f, T, 4.7f, 83, C(70, 58, 46)); Shop(f, 8.7f, 13.5f, T, 4.7f, 84, C(48, 48, 50)); Shop(f, 14.1f, 19.9f, T, 4.7f, 85, C(92, 78, 76)); foreach (float s in new[] { 0f, 3.6f, 8.35f, 13.7f, 20.1f }) Bar(pt, f, s, s + .3f, 0, 5, 0, .3f, s is > 8 and < 9 ? C(52, 40, 36) : white);
            Board(f, 1.8f, 5, .5f, 3.5f, 55, 4); Board(f, 6.05f, 5, .5f, 4.4f, 56, 5); Board(f, 11.1f, 4.9f, .7f, 4.9f, 57, 3.6f); Board(f, 17, 5, .5f, 6.2f, 58, 6); var tan = C(206, 182, 148); Awning(f, 0, 3.6f, 4.9f, 1.7f, .55f, tan, tan); Awning(f, 3.8f, 8.3f, 4.9f, 1.7f, .55f, C(120, 104, 90), C(120, 104, 90)); Awning(f, 8.6f, 13.6f, 4.8f, 1.7f, .55f, C(70, 72, 76), C(70, 72, 76)); Awning(f, 13.9f, 20.2f, 4.9f, 1.8f, .6f, C(196, 60, 58), C(232, 224, 214));
            Bar(pt, f, 0, 20.3f, 0, T, 0, 2.3f, C(206, 192, 158)); Bar(pt, f, 0, 20.3f, T, T + .03f, 0, 2.36f, C(120, 116, 110)); d.solid.Panel(f.P(0, 0, 2.3f), f.P(0, 2, 2.3f), f.P(20.3f, 2, 2.3f), f.P(20.3f, 0, 2.3f), White); var step = C(122, 122, 122); Steps(f, 2.2f, 4.5f, T, 2.3f, step); Steps(f, 9.4f, 11.2f, T, 2.3f, step); Steps(f, 18.1f, 20.3f, T, 2.3f, step); Rail(f, 0, 2.2f, T, 2.24f); Rail(f, 4.5f, 9.4f, T, 2.24f); Rail(f, 11.2f, 18.1f, T, 2.24f);
            // dentist above the way down to the basement
            Board(f, 23.4f, 5.05f, .5f, 5.7f, 59, 6); Pane(f, 23.4f, 6.8f, 2.7f, 1.35f, white, C(140, 144, 138)); Face(f, 21.2f, 25.2f, 2.8f, 4.7f, .06f, 4, 3, 1, C(88, 96, 90), .5f); Bar(pt, f, 20.9f, 25.4f, 0, 2.3f, .02f, .06f, C(38, 36, 34)); Bar(pt, f, 24.9f, 25.4f, 0, 4.9f, 0, .7f, white); Bar(pt, f, 20.6f, 26.2f, 2.3f, 2.7f, 0, .5f, white); Board(f, 21.7f, 2.3f, .75f, 1.25f, 69, 2.6f);
            float F = Court(f, 9.5f, .9f); Apron(f, F); Parked(f, 4.8f, 9.2f, 4.2f, 71, .3f); Parked(f, 11.6f, 17.8f, 4.3f, 72, .3f); Parked(f, 21.4f, W, 5.4f, 73, .5f); d.Put(Prop.Tanks, W3(f.P(8, H, -7)), 20); d.Put(Prop.Tanks, W3(f.P(19, H, -12)), 60); Bar(d.Far(Mat.Iron), f, .3f, 9, H + 2.4f, H + 2.5f, -9, 0, C(70, 118, 140)); foreach (float s in new[] { .5f, 8.6f }) foreach (float o in new[] { -.4f, -8.6f }) Bar(d.Far(Mat.Metal), f, s, s + .1f, H, H + 2.4f, o - .1f, o, C(120, 124, 126));
        }

        /// KSR SNR Heights, High Tension Road, with Narayana Junior College: yellow and slate strips between white bands, three shops below.
        void Narayana(Building b)
        {
            const float H = 20.4f; var slate = C(82, 88, 100); var yellow = C(240, 214, 142); var white = C(238, 237, 232); var pane = C(96, 104, 108); Shell(b, H, 6, C(232, 214, 160), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H + .1f, .005f, -1, 1, 1, slate, .3f);
            void Strip(float s0, float s1, float y0, float y1) { Face(f, s0, s1, y0, y1, .05f, -1, 1, 1, yellow, s0 * .07f); Bar(pt, f, s0 - .28f, s0, y0, y1, 0, .16f, white); Bar(pt, f, s1, s1 + .28f, y0, y1, 0, .16f, white); } float Y(int i) => 5.65f + i * 3.05f;
            Strip(.7f, 5, 7.7f, 17.2f); Bar(pt, f, .4f, 5.3f, 7.45f, 7.72f, 0, .2f, white); Bar(pt, f, .4f, 5.3f, 17.2f, 17.46f, 0, .2f, white); Strip(8.3f, 11.6f, 4.9f, H); Strip(14.1f, 18, 4.9f, H); Strip(21.7f, W - .3f, 7.9f, H); Bar(pt, f, 21.4f, W, 7.62f, 7.9f, 0, .26f, white); Bar(pt, f, 0, W, H - .1f, H + .25f, 0, .3f, white);
            for (int i = 0; i < 5; i++) { Pane(f, 2.85f, Y(i), 1.7f, 1.3f, white, pane, false, .05f); if (i != 0) Pane(f, 9.95f, Y(i) + (i == 1 ? .25f : 0), 1.7f, 1.3f, white, pane, false, .05f); if (i != 0) Pane(f, 16.05f, Y(i) + (i == 1 ? .25f : 0), 1.9f, 1.35f, white, pane, i == 3, .05f); Pane(f, 12.85f, Y(i), .7f, 1.5f, white, C(60, 66, 74), false, .02f); if (i > 0) Pane(f, 25.3f, Y(i), 3.1f, 1.6f, white, pane, i == 2, .05f); } Pane(f, 24.6f, 5.4f, 4.2f, 1.55f, white, C(150, 146, 138), false, .02f);
            Bar(pt, f, 0, 6.6f, H, H + 1.8f, -3, .05f, slate); Mark(f, 3.3f, H + .2f, .07f, 6, 65); Mark(f, 6.7f, 5.4f, .07f, 2.6f, 65); Board(f, 12.6f, 7, .6f, 7.4f, 61, 4.4f);
            Bar(pt, f, 0, 1.5f, 0, 3.4f, .02f, .06f, C(36, 34, 33)); Shop(f, 1.8f, 7.3f, .35f, 3.1f, 14, C(150, 140, 126)); Shop(f, 8, 14, .35f, 2.9f, 86, C(110, 82, 48)); Shop(f, 14.9f, W - .7f, .35f, 3.05f, 83, C(92, 100, 90)); foreach (float s in new[] { 1.45f, 7.4f, 14.2f, W - .6f }) Bar(pt, f, s, s + .45f, 0, 3.2f, 0, .3f, s > 20 ? C(66, 44, 38) : white);
            Bar(pt, f, 1.4f, 7.6f, 3.1f, 4.8f, 0, .5f, C(243, 241, 236)); Mark(f, 4.5f, 3.15f, .53f, 5.8f, 62, 3.6f); Board(f, 10.9f, 3.15f, .6f, 5.7f, 63, 3.2f); Bar(pt, f, 14.3f, W + .1f, 3.05f, 4.95f, 0, .7f, C(58, 33, 29)); Mark(f, 21.7f, 3.2f, .73f, 10.6f, 64, 6.5f); Awning(f, 7.9f, 14.1f, 3.15f, 1.3f, .4f, C(84, 82, 80), C(84, 82, 80));
            Bar(pt, f, 1.5f, W, 0, .33f, 0, 1.1f, C(130, 126, 120)); Bar(pt, f, 14.6f, W - .4f, 0, .17f, 1.1f, 1.45f, C(120, 116, 110)); float F = Court(f, 6.5f, .9f); Apron(f, F); Parked(f, 2, 8, 3.2f, 81, .4f); Parked(f, 11.6f, 15, 3.2f, 82, .3f); d.Put(Prop.Shrub, W3(f.P(18.4f, .33f, .7f)), 40, .7f); d.Put(Prop.Shrub, W3(f.P(24.4f, .33f, .7f)), 200, .8f); d.Put(Prop.Tanks, W3(f.P(12, H, -8)), 20); d.Put(Prop.Tanks, W3(f.P(22, H, -9)), 60);
        }

        /// Renova (once Sree Balaji) Hospital on the highway: folded beige shades over dark glass, a slate stair tower and a maroon canopy.
        void Renova(Building b)
        {
            const float T = 1.3f, G = 5.4f, Q = 3.35f, H = G + 4 * Q; int e = Landmarks[b.id].front; var beige = C(204, 194, 172); var stone = C(224, 214, 194); var frame = C(240, 238, 230); Shell(b, H, 5, C(216, 208, 190), e); var f = Edge(b, e); float W = f.W; const float a = 7, c = 9.6f; var pt = d.Far(Mat.Paint);
            Face(f, 0, W, 0, G, .01f, -1, 1, 1, stone, .2f); Face(f, 0, W, G, H, .02f, 4, 22, 4, C(50, 56, 64), .4f);
            for (int j = 0; j < 4; j++)
            {
                float y0 = G + j * Q, y1 = y0 + Q; Bar(pt, f, 0, W, y1 - .07f, y1 + .07f, 0, .52f, frame); foreach (var (s0, s1, n) in new[] { (0f, a, 9), (c, W, 13) }) for (int i = 0; i < n; i++)
                    {
                        float g = (s1 - s0) / n, s = s0 + g * i; bool open = (i * 7 + j * 5) % 11 < 4; float low = open ? .5f : .82f, high = .98f; Vector3 p = f.P(s, y0, .5f), q = f.P(s, y1, .5f), r = f.P(s + g * high, y1, .1f), t = f.P(s + g * low, y0, .1f), x = f.P(s, y0, 0), z = f.P(s, y1, 0); var k = Shade(beige, .93f + (i * 5 + j * 3) % 7 * .02f);
                        pt.Panel(p, q, r, t, k); pt.Panel(x, z, q, p, Shade(k, .82f)); pt.Panel(p, q, z, x, Shade(k, .82f)); Strut(pt, f.P(s, y0, .5f), f.P(s, y1, .5f), .06f, frame);
                    }
            }
            Bar(pt, f, a, c, G, H + 1.7f, -.4f, .42f, C(232, 226, 210)); Face(f, a + .22f, c - .22f, T + 1.4f, H + .9f, .45f, 4, 2, 9, C(42, 48, 62), .6f); Bar(pt, f, a, W, H, H + 1.9f, -.5f, .3f, C(232, 226, 210)); Bar(pt, f, 0, a, H, H + .5f, -.5f, .3f, C(222, 214, 196)); Mark(f, 16, H - .02f, .33f, 9, 66, 5);
            // canopy with the name on its edge
            var maroon = C(126, 58, 54); Bar(pt, f, -1.2f, W + 1.8f, G - .55f, G - .1f, 0, 2.9f, maroon); Bar(pt, f, -1.2f, W + 1.8f, G - .1f, G - .04f, 0, 2.96f, C(150, 74, 68)); Mark(f, 3.2f, G - .3f, 2.94f, 6.4f, 66, 5);
            Face(f, 1.6f, 3.8f, T, 4, .05f, 4, 2, 1, C(46, 46, 48), .5f); Pane(f, 5.4f, 2.6f, .9f, 1.2f, C(180, 176, 166), C(70, 76, 80)); Pane(f, 12.2f, 2.9f, 1.9f, 1.3f, C(150, 142, 126), C(150, 146, 134)); Face(f, 15, 18.8f, 2.4f, 4.7f, .05f, 4, 3, 1, C(40, 42, 46), .3f); for (float y = 1.6f; y < 4.7f; y += .22f) Bar(d.Near(Mat.Metal), f, 19.2f, 21.4f, y, y + .13f, .02f, .12f, C(164, 156, 138)); Bar(pt, f, 6.7f, 6.95f, 0, G, .9f, 1.15f, C(150, 60, 50)); Mark(f, .85f, 2.7f, .06f, 1.3f, 66, 5);
            // steps, planter and the board on the retaining wall
            float F = Court(f, 10.4f, .9f); var grey = C(178, 172, 160); Bar(pt, f, -.4f, 6.4f, 0, T, 0, 2.2f, C(164, 158, 148)); Steps(f, -.2f, 3.9f, T, 2.2f, C(120, 118, 116)); Bar(pt, f, 4.1f, 6.6f, 0, .75f, 2.2f, 3.9f, grey); for (int i = 0; i < 4; i++) d.Put(i % 2 == 0 ? Prop.Shrub : Prop.Hedge, W3(f.P(4.5f + i * .55f, .7f, 2.9f + i % 2 * .4f)), i * 70, .8f); Rail(f, 6.8f, 11, T, 2.4f); Bar(pt, f, 6.6f, W + 2, 0, T, 2.3f, 2.6f, grey); Board(f, 12.4f, T + .05f, 2.9f, 11, 67, 5.5f); for (float s = 7.4f; s < 18; s += 2.6f) Bar(d.Near(Mat.Metal), f, s, s + .06f, 0, T + 1.9f, 2.62f, 2.68f, C(110, 74, 50));
            d.solid.Panel(f.P(-.4f, 0, 2.6f), f.P(-.4f, 2, 2.6f), f.P(W + 2, 2, 2.6f), f.P(W + 2, 0, 2.6f), White); Apron(f, F); Parked(f, 7.4f, 12.6f, 4.2f, 91, .55f); d.Put(Prop.Neem, W3(f.P(W + 3.4f, 0, 1.2f)), 30, .9f); d.Put(Prop.Tanks, W3(f.P(5, H, -6)), 20);
        }

        /// Showroom north of Renova: dark mesh cladding over a red shop floor.
        void Fwd(Building b)
        {
            const float H = 16.5f; int e = Landmarks[b.id].front; var mesh = C(76, 82, 92); Shell(b, H, 5, C(206, 206, 202), e); var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Bar(pt, f, -.1f, W + .1f, 6.2f, 14.6f, 0, .5f, mesh); for (float y = 7.2f; y < 14.4f; y += 1.05f) Bar(d.Near(Mat.Metal), f, 0, W, y, y + .04f, .5f, .53f, C(112, 118, 128));
            Bar(pt, f, -.1f, W + .1f, 3.4f, 6.2f, 0, .6f, C(196, 34, 36)); Shop(f, .5f, W - .5f, .5f, 3.4f, 13, C(120, 104, 92)); foreach (float s in new[] { 0f, W * .33f, W * .66f, W - .5f }) Bar(pt, f, s, s + .5f, 0, 3.4f, 0, .5f, C(178, 34, 36)); Mark(f, W * .5f, 9, .56f, 5.4f, 68, 1.6f); Bar(pt, f, 0, W, 0, .5f, 0, 1.2f, C(150, 146, 140)); float F = Court(f, 10.4f, .9f); Apron(f, F); Parked(f, 1, W - 1, 4, 95, .35f); d.Put(Prop.Hatch, W3(f.P(W * .5f, .02f, F - 2.6f)), Yaw(f.dir));
        }

        /// Indian Oil bunk on the highway (mapped as Star Quality): one big square canopy, price post, red paving and a white kiosk behind.
        void IndianOil(Building b) => IndianOil(b, Edge(b, 1));
        void IndianOil(Building b, Front f)
        {
            float W = f.W; const float D = 18, Y = 5.5f; var pt = d.Far(Mat.Paint); var white = C(236, 237, 236); var orange = C(228, 98, 28); var navy = C(30, 40, 96); d.Far(Mat.Paver).Panel(f.P(W + 1, .03f, -D), f.P(W + 1, .03f, 3.4f), f.P(-1, .03f, 3.4f), f.P(-1, .03f, -D), C(206, 142, 128));
            Bar(pt, f, 0, W, Y, Y + .1f, -D, 0, white); Bar(pt, f, -.05f, W + .05f, Y - .02f, Y + .9f, -.3f, .05f, orange); Bar(pt, f, -.05f, W + .05f, Y - .02f, Y + .9f, -D - .05f, -D + .3f, orange); Bar(pt, f, -.05f, .3f, Y - .02f, Y + .9f, -D, 0, orange); Bar(pt, f, W - .3f, W + .05f, Y - .02f, Y + .9f, -D, 0, orange); Bar(pt, f, -.1f, W + .1f, Y + .9f, Y + 1.12f, -D - .1f, .1f, navy); Mark(f, 3.2f, Y - .12f, .08f, 4, 81); { var g = new Front(f.c, f.c - new Vector2(f.nrm.x, f.nrm.z) * D, O); Mark(g, 4, Y - .12f, .08f, 4, 81); }
            foreach (float s in new[] { 3.6f, W - 3.6f }) foreach (float o in new[] { -4.2f, -13.8f }) { Bar(pt, f, s - .33f, s + .33f, 0, Y, o - .33f, o + .33f, white); Bar(pt, f, s - .36f, s + .36f, .2f, 1.1f, o - .36f, o + .36f, orange); Bar(pt, f, s - .6f, s + .6f, 0, .2f, o - 2.6f, o + 2.6f, C(186, 182, 172)); d.posts.Add((W3(f.P(s, 0, o)), .5f, 5)); foreach (float q in new[] { -1.7f, 1.7f }) { d.Put(Prop.Pump, W3(f.P(s, .2f, o + q)), Yaw(f.nrm)); d.posts.Add((W3(f.P(s, 0, o + q)), .62f, 1.8f)); } for (int k = -1; k <= 1; k++) Bar(d.Near(Mat.Paint), f, s - .2f, s + .2f, Y - .04f, Y, o + k * 2 - .6f, o + k * 2 + .6f, White); }
            Bar(pt, f, -2.3f, -.1f, 0, 6.1f, 2.1f, 2.5f, C(222, 225, 228)); Mark(f, -1.2f, .05f, 2.52f, 2.16f, 82, .36f); d.posts.Add((W3(f.P(-1.2f, 0, 2.3f)), 1.1f, 5));
            { bool room = true; for (int i = 0; i <= 4 && room; i++) foreach (float o in new[] { -24.6f, -28.6f }) { var p = W3(f.P(3.5f + i * 2.5f, 0, o)); if (ix.RoadGap(new Vector2(p.x, p.z)) < .5f) room = false; } if (room) { Bar(pt, f, 3.5f, 13.5f, 0, 3.7f, -28.6f, -24.6f, white); Face(f, 5.2f, 11.8f, .2f, 2.6f, -24.57f, 4, 5, 1, C(56, 62, 68), .4f); Bar(pt, f, 4.8f, 12.2f, 2.7f, 3, -24.6f, -23.6f, C(38, 40, 46)); d.solid.Panel(f.P(3.5f, 0, -24.6f), f.P(3.5f, 3, -24.6f), f.P(13.5f, 3, -24.6f), f.P(13.5f, 0, -24.6f), White); d.Put(Prop.Tanks, W3(f.P(10, 3.7f, -26.8f)), 20); } }
            d.Put(Prop.Auto, W3(f.P(W - 5.6f, .03f, -5)), Yaw(f.nrm) + 4); d.Put(Prop.Auto, W3(f.P(W - 5.7f, .03f, -8.6f)), Yaw(f.nrm) - 3); d.Put(Prop.Sedan, W3(f.P(W * .5f, .03f, -13)), Yaw(-f.nrm)); d.Put(Prop.Scooter, W3(f.P(5.4f, .03f, -4)), Yaw(-f.nrm)); d.Put(Prop.Bin, W3(f.P(W - 2.4f, .2f, -4.2f)), 0);
        }

        // ---------------------------------------------------------------- Kompally

        /// Croma in Ratna Arcade: glass wings beside a brown frame packed with boards, a net court on the roof.
        void Croma(Building b)
        {
            const float T = 1.5f, H = 16; var brown = C(78, 54, 48); var glass = C(118, 142, 160); var black = C(30, 31, 34); Shell(b, H, 4, C(196, 194, 188), 3); var f = Edge(b, 3); float W = f.W, m0 = W * .20f, m1 = W * .73f; var pt = d.Far(Mat.Paint); var met = d.Far(Mat.Metal);
            Face(f, 0, W, T, H, .02f, 4, 12, 4, glass, .3f); for (float s = 1; s < W; s += W / 12) Bar(d.Near(Mat.Metal), f, s, s + .05f, T, H - .5f, .03f, .12f, C(52, 54, 58)); Bar(pt, f, -.5f, W + .6f, H - .7f, H + .3f, -.4f, 2.2f, brown); Bar(pt, f, W - 1, W + .6f, 0, H, 0, 2, brown); Bar(pt, f, -1.6f, W + 1.8f, H + .3f, H + .5f, -1, 3, C(92, 66, 58));
            Bar(pt, f, m0, m1, 5.4f, 12.8f, .05f, .7f, brown); Bar(pt, f, m0, m1, 12.8f, 14.1f, .05f, .75f, C(214, 218, 220)); var r = new Rng(12); for (int i = 0; i < 46; i++) { float s = r.Range(m0 + .3f, m1 - .5f), y = r.Range(12.95f, 13.8f), k = r.Range(.08f, .2f); Bar(d.Near(Mat.Paint), f, s - k, s + k, y - k * .5f, y + k * .5f, .75f, .765f, C(96, 112, 126)); }
            foreach (float s in new[] { m0, m1 - .5f }) Bar(pt, f, s, s + .5f, 0, 12.8f, .05f, .75f, brown); Board(f, (m0 + m1) * .5f - .2f, 14.15f, .9f, 5.4f, 98, 4); float w = (m1 - m0) / 2 - .3f, c0 = m0 + w * .5f + .2f, c1 = m1 - w * .5f - .2f; Board(f, c0, 11.45f, .85f, w * .97f, 104, 5); Board(f, c0, 9.75f, .85f, w * .97f, 103, 4); Board(f, c1, 11.2f, .85f, w * .97f, 99, 4); Board(f, c1, 9.5f, .85f, w * .97f, 100, 4); Mark(f, (m0 + m1) * .5f, 7.2f, .73f, (m1 - m0) * .72f, 97);
            // the shop itself
            Bar(pt, f, m0 + .1f, m1 - .1f, 5, 6.9f, .1f, 1, black); Mark(f, (m0 + m1) * .5f, 5.1f, 1.02f, m1 - m0 - 1, 96, 8); foreach (var (s0, s1) in new[] { (0f, m0 - .1f), (m1 + .1f, W - 1) }) { Bar(pt, f, s0, s1, 5, 6.7f, .1f, .9f, black); Mark(f, (s0 + s1) * .5f, 5.15f, .92f, (s1 - s0) * .82f, 95); }
            Face(f, .3f, W - 1.2f, T, 4.9f, .06f, 4, 10, 1, C(74, 82, 88), .5f); Mark(f, m0 + 3.2f, T + .1f, .1f, 3, 117, 1.1f); Mark(f, m0 + 6.9f, T + .1f, .1f, 3, 117, 1.1f); Bar(pt, f, m1 - 3.2f, m1 - .7f, T, 4.4f, .06f, .1f, C(34, 34, 36)); Bar(pt, f, m1 + 1.2f, m1 + 3, 2.2f, 4.4f, .07f, .1f, C(58, 92, 160));
            // raised floor over a sunken level, stairs at both ends
            Bar(pt, f, 0, W, 0, T, 0, 2.7f, C(140, 142, 142)); Bar(pt, f, .5f, W - 4, .1f, 1, 2.7f, 2.72f, C(36, 36, 38)); d.solid.Panel(f.P(0, 0, 2.7f), f.P(0, 2.4f, 2.7f), f.P(W, 2.4f, 2.7f), f.P(W, 0, 2.7f), White); Rail(f, 2.4f, W - 3.4f, T, 2.65f); Steps(f, -.1f, 2.2f, T, 2.7f, C(120, 120, 122)); Steps(f, W - 3.4f, W, T, 2.7f, C(120, 120, 122));
            // roof court: posts, net rails and the lattice beam
            for (int i = 0; i <= 6; i++) { float s = 1.4f + i * (W - 2.8f) / 6; Bar(met, f, s, s + .12f, H + .5f, H + 5.4f, -1.1f, -.98f, C(60, 78, 92)); } foreach (float y in new[] { H + 2.6f, H + 5.3f }) Bar(met, f, 1.4f, W - 1.3f, y, y + .08f, -1.08f, -1, C(60, 78, 92)); for (int i = 0; i < 16; i++) { float s0 = 2 + i * (W - 4) / 16, s1 = 2 + (i + 1) * (W - 4) / 16; Strut(met, f.P(s0, H + 1.1f, .6f), f.P(s1, H + 1.9f, .6f), .12f, C(44, 40, 42)); Strut(met, f.P(s0, H + 1.9f, .6f), f.P(s1, H + 1.1f, .6f), .12f, C(44, 40, 42)); } foreach (float y in new[] { H + 1, H + 1.9f }) Bar(met, f, 2, W - 2, y, y + .14f, .53f, .67f, C(44, 40, 42)); Board(f, W * .42f, H + 3.4f, -.8f, 5.4f, 102, 4);
            float F = Court(f, 13, .9f); d.Far(Mat.Paver).Panel(f.P(W, .024f, 0), f.P(W, .024f, F), f.P(0, .024f, F), f.P(0, .024f, 0), C(196, 192, 184)); Parked(f, 2.6f, W - 4, 5.6f, 121, .15f); Parked(f, .5f, W, 8.6f, 122, .35f); d.Put(Prop.Suv, W3(f.P(5.4f, .02f, F - 1.6f)), Yaw(f.dir) + 20); foreach (float s in new[] { 9.6f, 13 }) d.Put(Prop.Palm, W3(f.P(s, 0, F - 1.2f)), s * 50, .22f); foreach (float s in new[] { 1.4f, 16f }) { for (int i = 0; i < 4; i++) Bar(pt, f, s, s + .16f, i * .25f, i * .25f + .25f, F - .4f, F - .24f, i % 2 == 0 ? C(214, 176, 40) : C(28, 28, 28)); d.posts.Add((W3(f.P(s + .08f, 0, F - .32f)), .1f, 1)); }
        }

        /// Office block next to Croma: ribbed concrete, blue glass and slanted orange frames under a wide roof.
        void RatnaTower(Building b)
        {
            const float H = 20.5f; var grey = C(196, 190, 176); var orange = C(222, 146, 44); var blue = C(66, 132, 176); Shell(b, H, 6, grey, 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .01f, -1, 1, 1, grey, .4f); Bar(pt, f, -2.4f, W + 2.4f, H + .5f, H + 1.1f, -5, 3.6f, C(214, 206, 188));
            for (int i = 0; i < 4; i++) { float s0 = 1.2f + i * W / 4, s1 = s0 + W / 4 - 2.4f; for (int j = 0; j < 4; j++) Face(f, s0, s1, 7.6f + j * 3.1f, 9.7f + j * 3.1f, .04f, 4, 3, 1, blue, (i * 3 + j) * .17f % 1); } for (int i = 0; i <= 4; i++) { float s = Mathf.Clamp(i * W / 4, .3f, W - .3f); Bar(pt, f, s - .3f, s + .3f, 0, H + .5f, 0, 1.6f, C(182, 178, 166)); } for (int j = 0; j < 5; j++) Bar(pt, f, 0, W, 6.6f + j * 3.1f, 7.1f + j * 3.1f, 0, .5f, C(206, 200, 186));
            foreach (float s in new[] { .6f, W * .5f - 2.2f, W - 5 }) { Vector3 P(float a, float y, float o) => f.P(s + a, y, o); void Beam(Vector3 a, Vector3 c) => Strut(pt, a, c, .95f, orange); Beam(P(.2f, H + .4f, 3), P(1, 12.4f, 1.2f)); Beam(P(4.2f, H + .4f, 3), P(3.4f, 12.4f, 1.2f)); Beam(P(.6f, 12.5f, 1.2f), P(3.8f, 12.5f, 1.2f)); Beam(P(0, H + .2f, 3), P(4.4f, H + .2f, 3)); }
            Bar(pt, f, 8, W + .4f, 3.7f, 6.6f, 0, 2.6f, C(218, 190, 34)); Shop(f, .8f, 7.6f, .3f, 3.2f, 34, C(70, 64, 58)); Shop(f, 9, W - .6f, .3f, 3.4f, 84, C(72, 74, 76)); Board(f, 4, 3.6f, .5f, 6, 101, 4.5f);
            // oval name sign on a white arch
            float F = Court(f, 11, .9f); Apron(f, F); for (int i = 0; i < 7; i++) { float a0 = i / 7f * 1.4f, a1 = (i + 1) / 7f * 1.4f; Strut(pt, f.P(W - 9 + Mathf.Sin(a0) * 2.4f, Mathf.Sin(a0) * 5.4f, F - 1.6f), f.P(W - 9 + Mathf.Sin(a1) * 2.4f * (1 + i * .08f), Mathf.Sin(a1) * 5.4f, F - 1.6f), .55f, C(232, 232, 228)); } Bar(pt, f, W - 8.4f, W - 3.2f, 5, 6.5f, F - 1.9f, F - 1.4f, C(92, 70, 58)); Mark(f, W - 5.8f, 5.15f, F - 1.38f, 4.8f, 97); Bar(pt, f, W - 6, W - 5.7f, 0, 5, F - 1.8f, F - 1.5f, C(210, 210, 206)); d.posts.Add((W3(f.P(W - 5.85f, 0, F - 1.6f)), .3f, 5)); d.posts.Add((W3(f.P(W - 9, 0, F - 1.6f)), .5f, 5));
            Parked(f, 1, W - 10, 4.4f, 131, .3f); d.Put(Prop.Suv, W3(f.P(5, .02f, F - 2.4f)), Yaw(f.dir) + 8); d.Put(Prop.Sedan, W3(f.P(12, .02f, F - 2.6f)), Yaw(f.dir) - 5);
        }

        /// Srikara Hospitals: white upper floors with orange-framed window bands over yellow panels.
        void Srikara(Building b)
        {
            const float H = 16; int e = Landmarks[b.id].front; var white = C(226, 226, 224); var yellow = C(226, 152, 34); var peach = C(224, 146, 92); var glass = C(72, 82, 94); Shell(b, H, 4, white, e); var f = Edge(b, e); float W = f.W, m = W * .36f, q = W * .43f; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, white, .3f);
            Bar(pt, f, 0, m, 3.6f, 6.9f, 0, .12f, yellow); Bar(pt, f, m, W, 3.6f, 9.6f, 0, .12f, yellow); Bar(pt, f, 0, W, 0, 3.6f, 0, .1f, C(214, 140, 30)); for (float s = 1.4f; s < W; s += 1.45f) Bar(d.Near(Mat.Paint), f, s, s + .025f, 3.6f, s < m ? 6.9f : 9.6f, .12f, .128f, C(176, 112, 22)); foreach (float y in new[] { 5.1f, 6.6f, 8.1f }) Bar(d.Near(Mat.Paint), f, y > 6.9f ? m : 0, W, y, y + .025f, .12f, .128f, C(176, 112, 22));
            void Band(float s0, float s1, float y0, float y1, Color32 k, int n) { Bar(pt, f, s0 - .35f, s1 + .35f, y0 - .35f, y0, 0, .32f, k); Bar(pt, f, s0 - .35f, s1 + .35f, y1, y1 + .35f, 0, .32f, k); Bar(pt, f, s0 - .35f, s0, y0, y1, 0, .32f, k); Bar(pt, f, s1, s1 + .35f, y0, y1, 0, .32f, k); Face(f, s0, s1, y0, y1, .14f, 4, n, 1, glass, s0 * .1f); for (int i = 1; i < n; i++) { float s = Mathf.Lerp(s0, s1, i / (float)n); Bar(d.Near(Mat.Metal), f, s - .03f, s + .03f, y0, y1, .14f, .2f, C(214, 214, 210)); } }
            Band(.8f, m - .7f, 4.9f, 6.1f, white, 9); Band(1, m - .7f, 8, 9.4f, peach, 8); Band(1, m - .7f, 11.3f, 12.7f, peach, 8); Band(q + 1.6f, W - .8f, 11.1f, 12.6f, peach, 8); Band(q + 1.6f, W - .8f, 14, 15.3f, peach, 8); Band(q + 2.8f, q + 4.8f, 6.3f, 8.5f, white, 2); Bar(pt, f, m + .2f, q - .1f, 7, H + .8f, 0, .3f, C(196, 208, 206)); for (int i = 0; i < 6; i++) Bar(d.Near(Mat.Paint), f, m + .5f, q - .4f, 8 + i * 1.4f, 8.7f + i * 1.4f, .3f, .33f, C(112, 156, 156));
            Board(f, m * .5f, 13.6f, .6f, m * 1.02f, 105, 7); Board(f, q + (W - q) * .5f - .2f, 3.5f, .75f, W - q + .2f, 105, 7); Board(f, 2.4f, 3.55f, .6f, 4.4f, 107, 5); Board(f, 6.6f, 3.6f, .6f, 3.6f, 108, 3); { var r0 = new Front(f.a - new Vector2(f.nrm.x, f.nrm.z) * 3, f.c - new Vector2(f.nrm.x, f.nrm.z) * 3, O); Bar(d.Far(Mat.Metal), r0, 2, 2.15f, H, H + 4.6f, -.3f, -.15f, C(90, 92, 96)); Bar(d.Far(Mat.Metal), r0, 7.6f, 7.75f, H, H + 4.6f, -.3f, -.15f, C(90, 92, 96)); Board(r0, 4.9f, H + 1.6f, 0, 7.6f, 106, 2.6f); }
            // chemist's windows, doors, ramp with its rail
            Shop(f, .6f, 2.6f, .7f, 3.3f, 87, C(120, 134, 128)); Bar(pt, f, 3, 4.9f, .7f, 3.3f, .1f, .14f, C(160, 170, 180)); Shop(f, 5.3f, 7.6f, .7f, 3.3f, 87, C(66, 66, 66)); Bar(pt, f, 8.2f, 9.2f, .7f, 3.3f, .1f, .14f, C(40, 34, 30)); Shop(f, q + .6f, q + 3.6f, 1.2f, 3.1f, 87, C(70, 76, 72)); Shop(f, q + 4.2f, q + 7.8f, 1.2f, 3.1f, 87, C(66, 70, 70)); Bar(pt, f, W - 3.6f, W - .9f, .7f, 3.2f, .1f, .14f, C(28, 28, 30)); Bar(pt, f, 0, W, 0, .7f, 0, 2.2f, C(196, 192, 184)); d.solid.Panel(f.P(0, 0, 2.2f), f.P(0, 1.6f, 2.2f), f.P(W, 1.6f, 2.2f), f.P(W, 0, 2.2f), White); Rail(f, 0, 7.6f, .7f, 2.15f); Rail(f, 10.4f, W, .7f, 2.15f); Steps(f, 7.8f, 10.2f, .7f, 2.2f, C(150, 148, 142));
            float F = Court(f, 8.4f, .9f); Apron(f, F); d.Put(Prop.Suv, W3(f.P(6, .02f, F - 1.8f)), Yaw(f.dir)); d.Put(Prop.Hatch, W3(f.P(12.4f, .02f, F - 1.8f)), Yaw(f.dir) + 3); Parked(f, 16, W, 4.6f, 141, .3f); Bar(d.Far(Mat.Metal), f, m, m + .1f, H, H + 9, -4, -3.9f, C(150, 60, 50));
            // painted wall and boards on the side towards the restaurant
            var g = Edge(b, e - 1); Bar(pt, g, g.W - 8.4f, g.W - .2f, 1, 7.3f, .02f, .06f, C(216, 192, 148)); Mark(g, g.W - 4.3f, 1.1f, .08f, 7.8f, 118, 1.3f); Board(g, g.W - 4.4f, 7.8f, .4f, 7.6f, 110, 4.6f); Board(g, g.W - 2, 9.8f, .4f, 2.4f, 119, 2);
        }

        /// Serenity and Malnadu Kitchen: a grid of deep blue glass in a black frame, glazed dining floor below.
        void SerenityInn(Building b)
        {
            const float H = 17.5f; var black = C(38, 40, 48); Shell(b, H, 5, C(64, 66, 74), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H + .1f, .005f, -1, 1, 1, black, .2f); Face(f, 2.4f, W - 4, 6.6f, 15, .14f, 4, 8, 5, C(52, 98, 190), .3f); for (int i = 0; i <= 8; i++) { float s = Mathf.Lerp(2.4f, W - 4, i / 8f); Bar(d.Far(Mat.Metal), f, s - .04f, s + .04f, 6.6f, 15, .14f, .24f, C(206, 212, 220)); } for (int i = 0; i <= 5; i++) Bar(d.Far(Mat.Metal), f, 2.4f, W - 4, 6.56f + i * 1.68f, 6.64f + i * 1.68f, .14f, .24f, C(206, 212, 220));
            Bar(pt, f, 0, W, 15.2f, H + .5f, 0, .6f, black); Mark(f, W * .5f, 15.3f, .63f, 7, 109); Mark(f, W - 2, 8.6f, .04f, 3, 113, 1.6f); Bar(pt, f, W - 9, W - 1, H + .5f, H + 1.6f, -3, .3f, C(206, 164, 62)); for (int i = 0; i < 7; i++) { float s = W - 9 + i * 1.25f; Bar(d.Near(Mat.Metal), f, s, s + .03f, H + .5f, H + 2.8f, .2f, .23f, C(180, 180, 180)); Bar(d.Near(Mat.Paint), f, s, s + .6f, H + 2.3f, H + 2.75f, .21f, .22f, i % 2 == 0 ? C(202, 42, 48) : C(222, 180, 50)); }
            Bar(pt, f, 0, W, 5.2f, 6.5f, 0, .9f, C(28, 29, 34)); Mark(f, 4.2f, 5.25f, .93f, 6, 111, 5); Board(f, 10.6f, 5.2f, 1.2f, 5.8f, 110, 4.6f); Face(f, .6f, W - .6f, 3.2f, 5.1f, .1f, 4, 9, 1, C(156, 162, 160), .5f); Bar(pt, f, 0, W + .6f, 2.95f, 3.2f, 0, 3.4f, C(226, 222, 212)); Face(f, .6f, W - .6f, .3f, 2.9f, .05f, 4, 8, 1, C(52, 58, 46), .8f); foreach (float s in new[] { .4f, W * .33f, W * .66f, W - .5f }) { Bar(pt, f, s, s + .14f, 0, 2.95f, 3.1f, 3.24f, C(60, 58, 54)); d.posts.Add((W3(f.P(s + .07f, 0, 3.17f)), .1f, 3)); }
            float F = Court(f, 9, .9f); Apron(f, F); for (float s = .8f; s < W; s += 1.5f) if (s < 7 || s > 13) d.Put(s * 7 % 3 < 1.4f ? Prop.Shrub : Prop.Weed, W3(f.P(s, 0, 3.6f)), s * 90, .9f); d.Put(Prop.Palm, W3(f.P(W + 2.2f, 0, 3)), 20, .28f); d.Put(Prop.Palm, W3(f.P(W + 2.6f, 0, 5.6f)), 120, .26f); d.Put(Prop.Palm, W3(f.P(-1.6f, 0, 5)), 220, .32f); d.Put(Prop.Suv, W3(f.P(4, .02f, F - 1.8f)), Yaw(f.dir) + 12); d.Put(Prop.Hatch, W3(f.P(14.6f, .02f, F - 2.4f)), Yaw(f.dir) - 6);
            { float s = -1.2f, o = F - 2; Bar(d.Far(Mat.Metal), f, s - .1f, s + .1f, 0, 4.4f, o - .1f, o + .1f, C(50, 52, 56)); Board(f, s, 4.4f, o + .2f, 5.2f, 112, 2); d.posts.Add((W3(f.P(s, 0, o)), .15f, 4)); }
        }

        /// Raichandani Mall with Urban Casa: a dark cap over two floors of lit boards.
        void CasaMall(Building b)
        {
            const float H = 16; var dark = C(58, 66, 72); Shell(b, H, 4, C(150, 152, 150), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, 12.4f, .01f, 4, 16, 3, C(104, 112, 116), .4f); Bar(pt, f, -.4f, W + .4f, 12.4f, H + 1.6f, 0, 1.2f, dark); for (float s = 1; s < W; s += 1.1f) Bar(d.Near(Mat.Paint), f, s, s + .04f, 12.5f, H + 1.5f, 1.2f, 1.22f, C(44, 50, 56)); Mark(f, 11, 13.2f, 1.24f, 17, 114, 6); Mark(f, W - 14.5f, 13.4f, 1.24f, 10, 115, 7); Mark(f, W - 4.8f, 13.4f, 1.24f, 7.6f, 120);
            for (int i = 0; i < 4; i++) Board(f, 5.4f + i * W / 4, 9.2f, .7f, 9.4f, 121, 5); Bar(pt, f, 0, W, 11.5f, 12.4f, 0, .6f, C(168, 170, 166)); Bar(pt, f, 0, W, 8, 8.8f, 0, .6f, C(168, 170, 166)); Bar(pt, f, W * .5f, W * .82f, 4.4f, 7.8f, 0, .5f, C(198, 44, 40)); for (int i = 0; i <= 8; i++) Bar(pt, f, Mathf.Min(W - .5f, i * W / 8), Mathf.Min(W, i * W / 8 + .5f), 0, 12.4f, 0, .5f, C(178, 180, 176));
            for (int i = 0; i < 8; i++) Shop(f, i * W / 8 + .7f, (i + 1) * W / 8 - .2f, .3f, 3.8f, i % 3 == 0 ? 13 : i % 3 == 1 ? 84 : 14, C(92, 90, 84)); Bar(pt, f, 0, W, 3.8f, 4.4f, 0, 1.6f, C(66, 70, 74)); float F = Court(f, 12, .9f); Apron(f, F); Parked(f, 2, W - 2, 4, 151, .4f); foreach (float s in new[] { 6f, 15, 27, 36 }) d.Put(s > 20 ? Prop.Sedan : Prop.Suv, W3(f.P(s, .02f, F - 2.6f)), Yaw(f.dir) + s % 7);
        }

        /// KIMS Hospitals in Kompally: a plain rust-coloured block with white letters.
        void KimsBlock(Building b)
        {
            const float H = 14; var rust = C(166, 96, 70); Shell(b, H, 4, C(176, 112, 86), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .01f, 4, 14, 4, C(88, 104, 112), .4f); Bar(pt, f, -.3f, W + .3f, 9.4f, H + .8f, 0, .8f, rust); Bar(pt, f, W * .62f, W + .3f, 0, 9.4f, 0, .5f, rust); Mark(f, W * .42f, 10.1f, .83f, 13, 116); for (int j = 0; j < 3; j++) Bar(pt, f, 0, W * .62f, 2.9f + j * 3.2f, 3.4f + j * 3.2f, 0, .4f, C(206, 200, 190)); Pane(f, W * .8f, 4.4f, 4, 2, C(196, 180, 168), C(90, 102, 110)); Bar(pt, f, 4, 13, 3.5f, 3.9f, 0, 4, C(214, 210, 202)); foreach (float s in new[] { 4.3f, 12.5f }) { Bar(pt, f, s, s + .3f, 0, 3.5f, 3.5f, 3.8f, C(214, 210, 202)); d.posts.Add((W3(f.P(s + .15f, 0, 3.65f)), .2f, 3)); }
            float F = Court(f, 12, .9f); Apron(f, F); d.Put(Prop.Van, W3(f.P(9, .02f, F - 5)), Yaw(f.dir)); d.Put(Prop.Suv, W3(f.P(18, .02f, F - 3)), Yaw(f.dir)); Parked(f, 15, W - 1, 3, 161, .4f); foreach (float s in new[] { 2f, 24, 28 }) d.Put(Prop.Young, W3(f.P(s, 0, F - .8f)), s * 40, .9f);
        }

        /// Tata Motors Jasper, Kompally: one tall glazed storey under a dotted blue fascia, a black and gold doorway, cars all over the yard.
        void TataJasper(Building b)
        {
            const float H = 7; var grey = C(176, 178, 180); var blue = C(34, 52, 143); Shell(b, H, 1, grey, 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, grey, .3f); Face(f, .7f, W - .7f, .25f, 4.5f, .05f, 4, 5, 1, C(76, 92, 96), .4f); for (int i = 0; i <= 5; i++) { float s = Mathf.Lerp(.7f, W - .7f, i / 5f); Bar(d.Near(Mat.Metal), f, s - .04f, s + .04f, .25f, 4.5f, .05f, .16f, C(190, 194, 196)); }
            Bar(pt, f, 0, W, 4.5f, 5.6f, 0, .35f, C(166, 168, 172)); for (float s = 1.6f; s < W; s += 1.6f) Bar(d.Near(Mat.Paint), f, s, s + .03f, 4.5f, 5.6f, .35f, .36f, C(104, 106, 110)); Bar(pt, f, -.1f, W + .1f, 5.55f, 7.25f, 0, .7f, blue); Mark(f, W * .25f, 5.6f, .72f, W * .5f, 122, 8); Mark(f, W * .75f, 5.6f, .72f, W * .5f, 123, 8); foreach (float s in new[] { 0f, W - .5f }) Bar(pt, f, s, s + .5f, 0, 4.5f, 0, .35f, C(166, 168, 172));
            { float s = W * .66f; var k = C(24, 23, 22); var gold = C(206, 160, 66); Bar(pt, f, s - 2, s - 1.6f, 0, 3.2f, .1f, 1.5f, k); Bar(pt, f, s + 1.6f, s + 2, 0, 3.2f, .1f, 1.5f, k); Bar(pt, f, s - 2, s + 2, 3.2f, 3.9f, .1f, 1.5f, k); foreach (float x in new[] { s - 2.06f, s + 2 }) Bar(pt, f, x, x + .06f, 0, 3.95f, 1.4f, 1.56f, gold); Bar(pt, f, s - 2.06f, s + 2.06f, 3.9f, 3.96f, 1.4f, 1.56f, gold); Mark(f, s, 3.22f, 1.52f, 2.6f, 126); d.posts.Add((W3(f.P(s - 1.8f, 0, .8f)), .3f, 3)); d.posts.Add((W3(f.P(s + 1.8f, 0, .8f)), .3f, 3)); }
            float F = Court(f, 13, .9f); d.Far(Mat.Paver).Panel(f.P(W, .024f, 0), f.P(W, .024f, F), f.P(0, .024f, F), f.P(0, .024f, 0), C(200, 190, 176));
            // the display cars and the visitors'
            var kinds = new[] { Prop.Suv, Prop.HatchB, Prop.Suv, Prop.Sedan, Prop.Hatch }; int n = 0; for (float s = 1.8f; s < W - 1.5f; s += 2.7f, n++) if (Mathf.Abs(s - W * .66f) > 2.4f) d.Put(kinds[n % 5], W3(f.P(s, .02f, 4.4f)), Yaw(f.nrm) + (n * 37 % 9 - 4)); n = 2; for (float s = 2.4f; s < W - 6; s += 5.1f, n++) if (F > 10.5f) d.Put(kinds[n * 2 % 5], W3(f.P(s, .02f, F - 1.7f)), Yaw(f.dir) + (n * 53 % 13 - 6));
            // blue and white post with the name, at the Bay Window side
            { float s = W - 1.8f, o = F - 1; Bar(pt, f, s - 1.3f, s + 1.3f, 0, 2.5f, o - .2f, o + .2f, blue); Bar(pt, f, s - 1.15f, s + 1.15f, 2.5f, 4, o - .18f, o + .18f, C(226, 228, 230)); Bar(pt, f, s - 1.6f, s + 1.6f, 4, 5.4f, o - .24f, o + .24f, blue); Mark(f, s, 4.3f, o + .26f, 3, 124); Mark(f, s, 3, o + .2f, 1.9f, 125); d.posts.Add((W3(f.P(s, 0, o)), 1.1f, 5)); }
            d.Put(Prop.Palm, W3(f.P(-2.4f, 0, 4)), 70, .3f); d.Put(Prop.Palm, W3(f.P(-4, 0, 1.5f)), 160, .24f);
        }

        /// Bay Window, Kompally: stone box with a half-round window, over the Yamaha, Pothgaal Sweets and Triumph shops.
        void BayWindow(Building b)
        {
            const float H = 16; int e = Landmarks[b.id].front; var stone = C(190, 174, 152); var slate = C(72, 78, 84); var dark = C(34, 36, 40); Shell(b, H, 4, C(150, 152, 154), e); var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, stone, .3f);
            for (float y = 5.6f; y < 12.6f; y += 1.15f) Bar(d.Near(Mat.Paint), f, 0, W, y, y + .025f, .01f, .02f, C(150, 136, 118)); for (int i = 0; i < 9; i++) for (int j = 0; j < 6; j++) { float s = (i + (j % 2) * .5f + .5f) * W / 9.5f; Bar(d.Near(Mat.Paint), f, s, s + .025f, 5.6f + j * 1.15f, 6.75f + j * 1.15f, .01f, .02f, C(150, 136, 118)); }
            Bar(pt, f, -.15f, W + .15f, 12.6f, H + .9f, -.4f, .6f, slate); Mark(f, W * .5f, 12.75f, .63f, W * .8f, 127); Mark(f, 2.7f, 9.3f, .05f, 4.2f, 128, 2); Mark(f, W - 2.3f, 10.2f, .05f, 3.6f, 129);
            // the half-round window: slices of dark glass, a slate band with the slogan, sofas behind the panes, a raised rim
            const int N = 28; float c = W * .52f, rx = W * .365f, ry = 7, y0 = 4.7f; float Arc(float s) => y0 + ry * Mathf.Sqrt(Mathf.Max(0, 1 - (s - c) * (s - c) / (rx * rx))); float Half(float y) => rx * Mathf.Sqrt(Mathf.Max(0, 1 - (y - y0) * (y - y0) / (ry * ry)));
            for (int i = 0; i < N; i++) { float s0 = c - rx * Mathf.Cos(Mathf.PI * i / N), s1 = c - rx * Mathf.Cos(Mathf.PI * (i + 1) / N); pt.Panel(f.P(s0, y0, .04f), f.P(s0, Arc(s0), .04f), f.P(s1, Arc(s1), .04f), f.P(s1, y0, .04f), C(46, 56, 60)); Strut(pt, f.P(s0, Arc(s0), .1f), f.P(s1, Arc(s1), .1f), .34f, slate); }
            { float h = Half(7.9f) - .25f, q = Half(9) - .1f; Bar(pt, f, c - q, c + q, 7.9f, 9, .05f, .18f, C(60, 66, 71)); Mark(f, c, 7.95f, .2f, Mathf.Min(h, q) * 1.72f, 130, 8); Mark(f, c, 9.15f, .07f, 6, 132); Face(f, c - 4, c + 4, y0 + .1f, 7.85f, .06f, 4, 5, 2, C(92, 108, 110), .4f); Mark(f, c - 1.9f, 5.3f, .08f, 3.7f, 132); Mark(f, c + 1.9f, 5.7f, .08f, 3.6f, 132); foreach (int s in new[] { -1, 1 }) Mark(f, c + s * (rx - 2.45f), 4.85f, .07f, 2.7f, 131, 1.6f); }
            // shops
            Bar(pt, f, 0, 3.6f, 0, 4.7f, 0, .5f, slate); Bar(pt, f, .7f, 2.9f, 0, 2.2f, .5f, .52f, C(18, 18, 20)); for (int i = 0; i < 8; i++) { float s0 = 1.8f - 1.1f * Mathf.Cos(Mathf.PI * i / 8), s1 = 1.8f - 1.1f * Mathf.Cos(Mathf.PI * (i + 1) / 8); float T(float s) => 2.2f + Mathf.Sqrt(Mathf.Max(0, 1.21f - (s - 1.8f) * (s - 1.8f))); pt.Panel(f.P(s0, 2.2f, .52f), f.P(s0, T(s0), .52f), f.P(s1, T(s1), .52f), f.P(s1, 2.2f, .52f), C(18, 18, 20)); } Mark(f, 1.8f, 3.5f, .53f, 3, 127);
            float a0 = 3.9f, a1 = W * .5f, a2 = W * .5f + 4.4f; Bar(pt, f, 3.6f, W + .1f, 3.5f, 4.7f, 0, .55f, dark); Mark(f, (a0 + a1) * .5f, 3.62f, .57f, a1 - a0 - .2f, 133, 8); Mark(f, (a2 + W) * .5f, 3.55f, .57f, W - a2 - .2f, 135, 6); Shop(f, a0, a1 - .2f, .2f, 3.4f, 180, C(58, 62, 66)); Shop(f, a1 + .1f, a2 - .1f, .2f, 3.4f, 83, C(120, 108, 88)); Shop(f, a2 + .2f, W - .4f, .2f, 3.4f, 180, C(44, 46, 50)); Board(f, (a1 + a2) * .5f, 3.3f, .85f, 4.6f, 134, 3); foreach (float s in new[] { a0 - .25f, a1 - .12f, a2 - .05f, W - .35f }) Bar(pt, f, s, s + .3f, 0, 3.5f, 0, .5f, dark);
            float F = Court(f, 13, .9f); d.Far(Mat.Paver).Panel(f.P(W, .024f, 0), f.P(W, .024f, F), f.P(0, .024f, F), f.P(0, .024f, 0), C(204, 198, 188)); Parked(f, a0, a1, 2.2f, 171, .1f); Parked(f, a2, W, 2.2f, 172, .1f); d.Put(Prop.Suv, W3(f.P(a1 + 1.8f, .02f, 5)), Yaw(f.nrm)); if (F > 9) { d.Put(Prop.Sedan, W3(f.P(4, .02f, F - 1.8f)), Yaw(f.dir) + 4); d.Put(Prop.Suv, W3(f.P(W - 3, .02f, F - 1.8f)), Yaw(f.dir) - 3); }
            // the small arched name board by the road
            { float s = W - 7.4f, o = F - .9f; Bar(pt, f, s - .9f, s + .9f, 0, 3, o - .16f, o + .16f, slate); Mark(f, s, 2.4f, o + .18f, 1.6f, 127); Mark(f, s, 1.4f, o + .18f, 1.3f, 131, 1.6f); d.posts.Add((W3(f.P(s, 0, o)), .8f, 3)); }
        }

        /// Royaloak, Kompally: a ribbed black box over a glazed floor, Hafele and Jockey below; the black and red frames of Smoke Shack beyond it.
        void RoyaloakBlock(Building b)
        {
            const float H = 12; var black = C(34, 37, 38); Shell(b, H, 3, C(120, 122, 122), 0); var f = Edge(b, 0); float W = f.W, m = W * .48f, q = W * .74f; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, black, .3f); Bar(pt, f, -.2f, W + .2f, 6.5f, H + .5f, -.3f, .7f, black); for (float s = 0; s < W; s += .36f) Bar(d.Near(Mat.Paint), f, s, s + .12f, 6.5f, H + .5f, .7f, .78f, C(24, 27, 28)); Mark(f, W * .6f, 7.4f, .82f, W * .62f, 136); Mark(f, 4, 10.2f, .82f, 4.6f, 137);
            Face(f, .3f, W - .3f, 4.5f, 6.45f, .05f, 4, 8, 1, C(120, 122, 118), .6f); for (int i = 0; i < 4; i++) { float s = W * (i + .5f) / 4; Mark(f, s, 4.7f, .08f, W / 4 - .5f, 132); Bar(pt, f, s - W / 8 - .1f, s - W / 8 + .1f, 4.5f, 6.5f, 0, .3f, black); }
            Bar(pt, f, 0, m, 3.1f, 4.5f, 0, .75f, C(197, 37, 45)); Mark(f, m * .5f, 3.12f, .77f, 8.1f, 138, 6); Bar(pt, f, m, W, 3.1f, 4.4f, 0, .7f, C(24, 25, 27)); Mark(f, (m + W) * .5f, 3.15f, .72f, 6, 139, 5); Shop(f, .4f, m - .2f, .35f, 3, 85, C(70, 66, 62)); Shop(f, m + .1f, q - .1f, .35f, 3, 13, C(92, 90, 88)); Shop(f, q + .1f, W - .3f, .35f, 3, 86, C(84, 80, 74)); foreach (float s in new[] { 0f, m - .15f, q - .1f, W - .3f }) Bar(pt, f, s, s + .3f, 0, 3.1f, 0, .5f, black); Bar(pt, f, -.2f, W + .2f, 0, .3f, 0, 1.3f, C(92, 92, 92));
            float F = Court(f, 13, .9f); Apron(f, F); Parked(f, m * .4f, m, 2.6f, 181, .45f); d.Put(Prop.Suv, W3(f.P(W * .8f, .02f, 4)), Yaw(f.dir) + 8);
            // Smoke Shack's yard: open black frames, red strips, a board with the dishes, palm and pot plants
            for (int i = 0; i < 3; i++) { float s0 = W + 2.4f + i * 3.4f, s1 = s0 + 2.9f; foreach (float s in new[] { s0, s1 }) foreach (float o in new[] { .8f, 4.6f }) { Bar(d.Far(Mat.Metal), f, s - .06f, s + .06f, 0, 3.2f, o - .06f, o + .06f, black); d.posts.Add((W3(f.P(s, 0, o)), .1f, 3)); } Bar(pt, f, s0 - .1f, s1 + .1f, 3.1f, 3.3f, .7f, 4.7f, black); Bar(pt, f, s0, s1, 2.7f, 3.1f, 4.6f, 4.68f, i % 2 == 0 ? C(188, 44, 38) : C(40, 40, 42)); for (int j = 0; j < 2; j++) d.Put(Prop.Chair, W3(f.P(s0 + .8f + j * 1.3f, 0, 2.6f)), i * 90 + j * 180); } Board(f, W + 7.4f, 3.4f, 4.9f, 6, 145, 4); d.Put(Prop.Palm, W3(f.P(W + 13.4f, 0, 5.4f)), 40, .34f); for (int i = 0; i < 6; i++) d.Put(i % 2 == 0 ? Prop.Shrub : Prop.Weed, W3(f.P(W + 2.6f + i * 1.9f, 0, 5.8f)), i * 70, .8f);
        }

        /// Raam Honda, Kompally: raised showroom behind a long red fascia, cream rooms above between grey panels; the plant nursery next to it.
        void RaamHonda(Building b)
        {
            const float H = 8.6f, T = .95f; int e = Landmarks[b.id].front; var cream = C(214, 196, 158); var red = C(176, 44, 50); var grey = C(82, 86, 90); var white = C(214, 216, 216); Shell(b, H, 2, cream, e); var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, cream, .3f); Bar(pt, f, 0, W, 0, T, 0, 2.6f, C(158, 152, 142));
            Bar(pt, f, -.2f, W + .2f, 4.25f, 5.5f, 0, 1.9f, red); Bar(d.Near(Mat.Paint), f, 0, W, 4.85f, 4.88f, 1.9f, 1.91f, C(140, 30, 36)); Mark(f, 2.2f, 4.45f, 1.93f, 3, 140); Mark(f, W - 2.6f, 4.35f, 1.93f, 4.2f, 141); Bar(pt, f, 0, W, 5.5f, 6.4f, 1.3f, 1.5f, white); for (float s = 1.4f; s < W; s += 1.4f) Bar(d.Near(Mat.Paint), f, s, s + .025f, 5.5f, 6.4f, 1.5f, 1.51f, C(150, 152, 152)); Bar(pt, f, 0, W, H - .7f, H + .8f, 0, 1.6f, white); for (float s = 1.4f; s < W; s += 1.4f) Bar(d.Near(Mat.Paint), f, s, s + .025f, H - .7f, H + .8f, 1.6f, 1.61f, C(150, 152, 152)); foreach (float s in new[] { 0f, W * .76f, W - .9f }) Bar(pt, f, s, s + .9f, 5.5f, H + .9f, 0, 1.75f, grey); foreach (float s in new[] { W * .33f, W * .47f }) Bar(pt, f, s, s + .5f, 5.5f, H + .9f, 0, 1.7f, white);
            foreach (float s in new[] { 2.6f, 5, W * .62f, W * .7f, W * .87f }) Pane(f, s, 6.2f, 1.4f, 1.3f, C(92, 58, 42), C(64, 70, 74)); Bar(pt, f, 2.8f, 5.2f, 5.7f, 6.9f, 1.55f, 1.7f, C(222, 96, 40));
            // glass, posters, steps with a ramp between them
            Face(f, .5f, W - .5f, T, 4.2f, .04f, 4, 8, 1, C(72, 78, 80), .5f); Shop(f, .8f, W * .42f, T, 4, 180, C(82, 84, 86)); Shop(f, W * .58f, W - .8f, T, 4, 180, C(82, 84, 86)); Bar(pt, f, W * .44f, W * .56f, T, 4.2f, .06f, .1f, C(34, 30, 28)); foreach (float s in new[] { W * .43f, W * .565f, W * .8f }) Bar(pt, f, s - .16f, s + .16f, T, 4.25f, .05f, .5f, red); foreach (float s in new[] { .1f, W * .82f, W - .75f }) Bar(pt, f, s, s + .6f, 0, 4.25f, 1.5f, 2.1f, grey); foreach (var (s, w) in new[] { (3.1f, 2f), (5.7f, 1.8f), (W * .7f, 2.6f) }) { Bar(pt, f, s - w * .5f, s + w * .5f, T, T + w * .5f, 2.4f, 2.45f, white); Mark(f, s, T, 2.47f, w, 146, 2); }
            d.solid.Panel(f.P(0, 0, 2.6f), f.P(0, 2, 2.6f), f.P(W, 2, 2.6f), f.P(W, 0, 2.6f), White); Rail(f, .2f, W * .4f, T, 2.55f); Rail(f, W * .6f, W, T, 2.55f); Steps(f, W * .4f, W * .46f, T, 2.6f, C(150, 142, 130)); Steps(f, W * .54f, W * .6f, T, 2.6f, C(150, 142, 130)); pt.Panel(f.P(W * .54f, T, 2.6f), f.P(W * .54f, .03f, 5), f.P(W * .46f, .03f, 5), f.P(W * .46f, T, 2.6f), C(120, 112, 102));
            float F = Court(f, 9, .9f); for (float s = 1; s < W; s += 1.3f) if (s < W * .38f || s > W * .62f) d.Put(s * 9 % 3 < 1.6f ? Prop.Shrub : Prop.Weed, W3(f.P(s, 0, 3)), s * 80, .75f); foreach (float s in new[] { W * .34f, W * .64f }) d.Put(Prop.Young, W3(f.P(s, 0, 3.4f)), s * 60, .55f); Parked(f, -.4f, W * .34f, 5, 191, .3f); Parked(f, W * .66f, W, 5, 192, .4f);
            // printer's board over the compound wall on the north side
            foreach (float s in new[] { W + 1, W + 7 }) { Bar(d.Far(Mat.Metal), f, s - .05f, s + .05f, 0, 4, .4f, .5f, C(110, 112, 114)); d.posts.Add((W3(f.P(s, 0, .45f)), .1f, 4)); } Board(f, W + 4, 4, .7f, 6.4f, 144, 5);
            // nursery: rows of pot plants under green shade nets
            for (int i = 0; i < 5; i++) { float s0 = -23 + i * 4, s1 = s0 + 3.7f, y = 2.6f + i % 2 * .16f; foreach (float o in new[] { .4f, 5.6f }) { Bar(d.Near(Mat.Metal), f, s0, s0 + .06f, 0, y, o, o + .06f, C(96, 82, 62)); d.posts.Add((W3(f.P(s0, 0, o)), .08f, 3)); } Vector3 A = f.P(s0, y, .3f), B = f.P(s0, y - .1f, 5.8f), C1 = f.P(s1, y - .02f, 5.8f), D = f.P(s1, y, .3f); pt.Panel(D, C1, B, A, C(34, 122, 78)); pt.Panel(A, B, C1, D, C(26, 96, 62)); }
            var r = new Rng(77); for (int j = 0; j < 4; j++) for (float s = -22.6f; s < -3.4f; s += r.Range(.9f, 1.5f)) d.Put(r.Next() < .7f ? Prop.Shrub : Prop.Weed, W3(f.P(s, 0, 1 + j * 1.45f + r.Range(-.2f, .2f))), r.Range(0, 360), r.Range(.45f, .85f)); d.Put(Prop.Fruit, W3(f.P(-3, .02f, F - 1.5f)), Yaw(f.dir));
        }

        /// Solis Eye Hospital, south of Raam Honda, still going up: bare concrete floors behind scaffolding, clad in brown below.
        void SolisBlock(Building b)
        {
            const float H = 14; var con = C(150, 146, 140); Shell(b, H, 4, C(196, 196, 194), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Concrete); Face(f, 0, W, 0, H, .005f, -1, 1, 1, C(92, 90, 88), .3f); for (int j = 0; j <= 4; j++) Bar(pt, f, -.1f, W + .1f, j * 3.4f, j * 3.4f + .4f, 0, .9f, con); for (int i = 0; i <= 4; i++) { float s = Mathf.Lerp(.25f, W - .25f, i / 4f); Bar(pt, f, s - .25f, s + .25f, 0, H + (i % 2 == 0 ? .9f : .4f), 0, .8f, con); } for (int j = 2; j < 4; j++) for (int i = 0; i < 4; i++) Bar(pt, f, W * i / 4 + .5f, W * (i + 1) / 4 - .5f, j * 3.4f + .4f, j * 3.4f + 1.3f, .1f, .3f, C(166, 120, 94));
            var br = d.Far(Mat.Paint); Bar(br, f, 0, W, 3.2f, 6.6f, .9f, 1.1f, C(74, 47, 38)); Mark(f, W * .32f, 4, 1.12f, 8, 142); Board(f, W * .77f, 4.2f, 1.36f, 7, 143, 5); Face(f, .5f, W - .5f, .3f, 3.1f, .06f, 4, 8, 1, C(62, 66, 70), .4f); Bar(br, f, 0, W, 2.9f, 3.2f, .9f, 1.2f, C(120, 52, 44));
            // scaffolding of poles
            var m = d.Near(Mat.Metal); var k = C(124, 98, 70); for (float s = -.4f; s <= W + .5f; s += 1.7f) { Bar(m, f, s - .035f, s + .035f, 6.7f, H + 1.2f, 1.5f, 1.57f, k); Bar(m, f, s - .035f, s + .035f, 6.7f, H + 1.2f, 2.5f, 2.57f, k); } for (float y = 6.8f; y < H + 1; y += 1.7f) foreach (float o in new[] { 1.5f, 2.5f }) Bar(m, f, -.6f, W + .6f, y, y + .06f, o, o + .06f, k); for (float s = -.4f; s < W - 2; s += 5.1f) { Strut(m, f.P(s, 6.8f, 2.6f), f.P(s + 5.1f, 11.9f, 2.6f), .06f, k); Strut(m, f.P(s + 5.1f, 6.8f, 2.6f), f.P(s, 11.9f, 2.6f), .06f, k); } Bar(d.Far(Mat.Iron), f, 0, W, 0, 1.9f, 3.4f, 3.45f, C(176, 178, 180)); d.solid.Panel(f.P(0, 0, 3.45f), f.P(0, 2, 3.45f), f.P(W, 2, 3.45f), f.P(W, 0, 3.45f), White);
            float F = Court(f, 9, .9f); var r = new Rng(88); for (int i = 0; i < 12; i++) d.Put(r.Next() < .4f ? Prop.Cement : r.Next() < .5f ? Prop.Trash : Prop.Weed, W3(f.P(r.Range(1, W - 1), 0, r.Range(4.2f, Mathf.Max(4.6f, F - .8f)))), r.Range(0, 360), 1);
        }

        // ---------------------------------------------------------------- the junction with the Gandhi statue, north of Suchitra

        /// G.R. Plaza: teal glass covered in boards. Across the side road stand the Gandhi statue, the police booth and the blue hoarding.
        void GrPlaza(Building b)
        {
            const float H = 14.4f, T = .8f; int e = Landmarks[b.id].front; var teal = C(84, 138, 152); var dark = C(40, 44, 48); Shell(b, H, 4, C(196, 190, 180), e); var f = Edge(b, e); float W = f.W, k = W - 5; var pt = d.Far(Mat.Paint); Face(f, 0, W - 1, 4.3f, H - .4f, .03f, 4, 11, 4, teal, .3f); Bar(pt, f, W - 1, W, 0, H + .3f, 0, .9f, C(170, 160, 148)); Bar(pt, f, 0, W, H - .4f, H + .5f, 0, .6f, C(190, 190, 186)); foreach (float y in new[] { 7.2f, 10.3f }) Bar(pt, f, 0, W - 1, y, y + .5f, 0, .3f, C(112, 122, 126)); for (float s = 0; s < W; s += W / 11) Bar(d.Near(Mat.Metal), f, s, s + .05f, 4.3f, H - .4f, .03f, .12f, C(60, 66, 70));
            Board(f, 4.4f, H - 1.6f, .9f, 8, 147, 3); Board(f, 11.3f, H - 1.6f, .9f, 5.4f, 148, 3); Mark(f, W - 6.8f, H + .55f, .5f, 6, 155); Board(f, 5.8f, 8.4f, .7f, 11, 149, 8); Board(f, 15.6f, 8.2f, .7f, 6.4f, 150, 4.5f); Board(f, 22, 8.2f, .7f, 6, 151, 4.5f); Board(f, 5.2f, 5.4f, .7f, 8.6f, 152, 5); Board(f, 13.8f, 4.5f, .75f, 7.4f, 153, 3); Board(f, 21.4f, 5.2f, .7f, 7, 154, 5); Mark(f, 5, 4.35f, .06f, 6.4f, 132);
            Bar(pt, f, 0, k, 3.5f, 4.25f, 0, 1.6f, C(196, 192, 182)); Mark(f, 14, 3.5f, 1.62f, 4.4f, 156, 6); Bar(pt, f, 0, W, 0, T, 0, 1.6f, C(136, 132, 126)); Shop(f, .5f, 6.6f, T, 3.5f, 13, C(96, 94, 90)); Shop(f, 7, 13.4f, T, 3.5f, 14, C(96, 94, 90)); Shop(f, 13.8f, k - .4f, T, 3.5f, 13, C(110, 108, 104)); Bar(pt, f, k, W - 1, T, 4.2f, .02f, .5f, dark); Face(f, k + .4f, W - 1.4f, T, 3.2f, .52f, 4, 3, 1, C(34, 36, 40), .2f); Bar(pt, f, k + .3f, W - 1.3f, 3.5f, 4, .5f, .54f, C(226, 142, 44)); d.solid.Panel(f.P(0, 0, 1.6f), f.P(0, 2, 1.6f), f.P(W, 2, 1.6f), f.P(W, 0, 1.6f), White); foreach (var (s0, s1) in new[] { (1f, 6f), (8f, 13f), (15f, 20f) }) Steps(f, s0, s1, T, 1.6f, C(128, 124, 118));
            float F = Court(f, 8, .9f); Apron(f, F); Parked(f, 1, W - 6, F - 1.4f, 201, .35f); d.Put(Prop.Auto, W3(f.P(3, .02f, F + .2f)), Yaw(f.dir) + 5);
            Statue(L(new Vector3(272, .17f, 1007.2f)), Vector3.left); Booth(L(new Vector3(272.3f, .17f, 1012.6f)), Vector3.left); Hoarding(new Vector2(253.2f, 1004.6f), new Vector2(256.4f, 1056)); Hoarding(new Vector2(214, 1006.2f), new Vector2(253.2f, 1004.6f));
            // direction board on the south corner, seen from the side road
            { var q = new Front(new Vector2(270.6f, 989), new Vector2(270.6f, 986.2f), O); Bar(d.Far(Mat.Metal), q, 1.33f, 1.47f, 0, 3.2f, -.12f, .02f, C(40, 42, 46)); Board(q, 1.4f, 3, .16f, 2.7f, 160, 1.5f); d.posts.Add((new Vector3(270.6f, 0, 987.6f), .12f, 4)); }
            // tall post with four lamps
            { var at = L(new Vector3(270.4f, .17f, 1009.8f)); Strut(d.Far(Mat.Metal), at, at + Vector3.up * 11, .16f, C(60, 62, 66)); foreach (var v in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { Strut(d.Near(Mat.Metal), at + Vector3.up * 10.6f, at + Vector3.up * 11 + v * .8f, .06f, C(60, 62, 66)); d.Near(Mat.Metal).Box(at + Vector3.up * 10.9f + v, Vector3.right, Vector3.forward, .5f, .16f, .5f, C(40, 42, 46)); } d.posts.Add((at + O, .15f, 11)); }
        }

        /// Mahatma Gandhi seated cross-legged, in white, on a round plinth faced with brown slats. face is the way he looks.
        void Statue(Vector3 at, Vector3 face)
        {
            var m = d.Far(Mat.Paint); var white = C(232, 232, 228); var up = Vector3.up; var side = Vector3.Cross(up, face); var brown = C(92, 58, 44); Turn(m, at, up, side, new[] { (1.6f, 0f), (1.6f, 1.75f), (1.75f, 1.8f), (1.75f, 1.95f), (0f, 1.96f) }, 24, C(120, 96, 80)); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; var v = side * Mathf.Cos(a) + face * Mathf.Sin(a); d.Near(Mat.Paint).Box(at + v * 1.62f, Vector3.Cross(up, v), v, .15f, 1.72f, .06f, Shade(brown, i % 3 == 0 ? 1.15f : .95f)); }
            var p = at + up * 1.95f; void Ball(Vector3 c, float r, float tall, float wide) { var q = new (float, float)[9]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * (i / 8f - .5f); q[i] = (r * Mathf.Cos(a), tall * Mathf.Sin(a)); } Turn(m, c, up, side * wide, q, 14, white); }
            Turn(m, p, up, side, new[] { (1.2f, 0f), (1.24f, .12f), (1.1f, .22f), (0f, .23f) }, 20, white); Ball(p + up * .42f, .62f, .26f, 1.1f); foreach (int s in new[] { -1, 1 }) { Strut(m, p + side * s * .3f + up * .42f, p + side * s * .92f + face * .42f + up * .38f, .42f, white); Ball(p + side * s * .92f + face * .42f + up * .38f, .25f, .23f, 1); Strut(m, p + side * s * .92f + face * .45f + up * .32f, p - side * s * .25f + face * .72f + up * .28f, .32f, white); Strut(m, p + side * s * .46f + up * 1.42f, p + side * s * .62f + face * .12f + up * .92f, .22f, white); Strut(m, p + side * s * .62f + face * .12f + up * .92f, p + side * s * .16f + face * .62f + up * .6f, .18f, white); Ball(p + side * s * .44f + up * 1.42f, .17f, .16f, 1); Ball(p + side * s * .27f + up * 1.94f, .05f, .09f, 1); }
            Turn(m, p, up, side * 1.12f, new[] { (.42f, .4f), (.44f, .8f), (.47f, 1.15f), (.42f, 1.42f), (.24f, 1.58f), (.12f, 1.64f), (.12f, 1.75f) }, 16, white); Ball(p + up * 1.95f + face * .03f, .25f, .31f, 1); Ball(p + up * 1.9f + face * .27f, .05f, .08f, 1); Strut(m, p + side * .4f + up * 1.45f + face * .1f, p - side * .35f + up * .75f + face * .4f, .2f, C(222, 222, 216)); d.posts.Add((at + O, 1.7f, 4));
        }

        /// Six-sided booth of the traffic police with a lit cube of boards on its roof.
        void Booth(Vector3 at, Vector3 face)
        {
            var m = d.Far(Mat.Paint); var up = Vector3.up; var side = Vector3.Cross(up, face); var navy = C(29, 44, 96); Turn(m, at, up, side, new[] { (1.35f, 0f), (1.35f, .45f), (1.1f, .46f), (1.1f, 1.35f) }, 6, navy); Turn(m, at, up, side, new[] { (1.13f, .95f), (1.13f, 1.12f) }, 6, C(201, 54, 49)); Turn(m, at, up, side, new[] { (1.4f, 2.75f), (1.4f, 3.2f), (0f, 3.25f) }, 6, navy); Turn(m, at, up, side, new[] { (0f, 2.74f), (1.4f, 2.75f) }, 6, C(60, 64, 78)); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var v = (side * Mathf.Cos(a) + face * Mathf.Sin(a)) * 1.05f; Strut(m, at + v + up * 1.3f, at + v + up * 2.8f, .1f, navy); }
            m.Box(at + up * 3.3f, side, face, 2.9f, 1.8f, 2.9f, C(36, 38, 44)); for (int i = 0; i < 4; i++) { var n = Quaternion.Euler(0, i * 90, 0) * face; var r = Vector3.Cross(n, up); var c = at + O + n * 1.46f; var q = new Front(new Vector2(c.x - r.x, c.z - r.z), new Vector2(c.x + r.x, c.z + r.z), O); if (Vector3.Dot(q.nrm, n) < 0) q = new Front(q.c, q.a, O); Mark(q, 1, 3.38f + at.y, .02f, 2.8f, 161, 1.7f); Mark(q, 1, 2.8f + at.y, -.2f, 1.6f, 162, 7); } d.posts.Add((at + O, 1.3f, 3));
        }

        /// Hoarding of blue corrugated sheets round a building site, on the ground from a to b.
        void Hoarding(Vector2 a, Vector2 b)
        {
            var f = new Front(a, b, O); var m = d.Far(Mat.Iron); int n = Mathf.Max(1, Mathf.RoundToInt(f.W / 2.4f)); for (int i = 0; i < n; i++) { float s0 = f.W * i / n, s1 = f.W * (i + 1) / n, h = 3.6f + (i * 7 % 5) * .07f; var c = Shade(C(44, 104, 176), .9f + (i * 5 % 7) * .03f); m.Panel(f.P(s0, 0, 0), f.P(s0, h, 0), f.P(s1, h, 0), f.P(s1, 0, 0), c); m.Panel(f.P(s1, 0, 0), f.P(s1, h, 0), f.P(s0, h, 0), f.P(s0, 0, 0), c); Bar(d.Near(Mat.Metal), f, s0, s0 + .06f, 0, h + .2f, -.1f, -.03f, C(90, 92, 96)); }
            d.solid.Panel(f.P(0, 0, 0), f.P(0, 3, 0), f.P(f.W, 3, 0), f.P(f.W, 0, 0), White); d.solid.Panel(f.P(f.W, 0, 0), f.P(f.W, 3, 0), f.P(0, 3, 0), f.P(0, 0, 0), White);
        }

        /// Bajaj and Mahindra showroom: white frame round two glazed floors, delivery vans in the yard.
        void Bajaj(Building b)
        {
            const float H = 8; var white = C(222, 224, 226); Shell(b, H, 2, white, 0); var f = Edge(b, 0); float W = f.W, m = W * .54f; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, white, .3f); Face(f, .5f, W - .5f, .2f, 3.4f, .05f, 4, 6, 1, C(70, 80, 86), .4f); Face(f, .5f, W - .5f, 3.9f, 6.1f, .05f, 4, 6, 1, C(78, 92, 100), .5f); foreach (float s in new[] { 0f, m * .5f, m - .25f, (m + W) * .5f, W - .5f }) Bar(pt, f, s, s + .5f, 0, H, 0, .9f, white); Bar(pt, f, 0, W, 3.4f, 3.9f, 0, .9f, white); Bar(pt, f, -.3f, W + .3f, H - .3f, H + .6f, -.5f, 1.4f, C(196, 184, 160)); Bar(pt, f, 0, m, 6.1f, 7.3f, 0, 1, C(31, 99, 180)); Bar(pt, f, m, W, 6.1f, 7.3f, 0, 1, C(35, 37, 40)); Mark(f, m * .5f, 6.15f, 1.02f, 5.2f, 157, 5); Mark(f, (m + W) * .5f, 6.15f, 1.02f, 5.2f, 158, 5); Shop(f, .8f, m - .4f, .2f, 3.3f, 180, C(70, 76, 82));
            float F = Court(f, 12, .9f); Apron(f, F); Parked(f, .5f, m, 3.4f, 211, .2f); foreach (float s in new[] { m + 1.2f, m + 3.6f, m + 6f }) d.Put(s < m + 5 ? Prop.Van : Prop.Suv, W3(f.P(s, .02f, 5)), Yaw(f.nrm) + s % 5); { float s = 2.4f, o = F - 1.4f; Bar(pt, f, s - .7f, s + .7f, 0, 3.4f, o - .1f, o + .1f, C(31, 99, 180)); Mark(f, s, 2.4f, o + .12f, 1.3f, 157, 5); d.posts.Add((W3(f.P(s, 0, o)), .7f, 3)); }
        }

        /// Low black front of the wine shop and lounge.
        void BusStopLounge(Building b)
        {
            const float H = 3.6f; Shell(b, H, 1, C(96, 94, 92), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Shop(f, .3f, W * .42f, .1f, 2.6f, 86, C(74, 68, 58)); Face(f, W * .45f, W - .3f, .1f, 2.6f, .03f, 4, 4, 1, C(48, 46, 44), .3f); Bar(pt, f, -.2f, W + .2f, 2.6f, 4.9f, 0, 1.1f, C(26, 27, 29)); for (float s = 0; s < W; s += .4f) Bar(d.Near(Mat.Paint), f, s, s + .1f, 2.6f, 4.9f, 1.1f, 1.15f, C(18, 19, 21)); Mark(f, W * .5f, 2.75f, 1.17f, W - 1.2f, 159, 5); float F = Court(f, 12, .9f); Apron(f, F); Parked(f, .4f, W, 3.2f, 221, .1f); Parked(f, .4f, W, 6, 222, .25f);
        }

        /// Unfinished block south of the showroom: bare columns and slabs behind a blue hoarding.
        void NewBlock(Building b)
        {
            const float H = 17; var p = Poly(b.pts); var con = d.Far(Mat.Concrete); var grey = C(158, 154, 146); d.walls.Add(new Skyline.Wall { a = p[0], b = p[1], top = H }); for (int i = 0; i < 4; i++) { var s = Edge(b, i); d.solid.Panel(s.P(0, 0, 0), s.P(0, H, 0), s.P(s.W, H, 0), s.P(s.W, 0, 0), White); } var f = Edge(b, 0); float W = f.W; const float D = 20;
            for (int j = 1; j <= 5; j++) Bar(con, f, -.8f, W + .8f, j * 3.4f - .3f, j * 3.4f, -D, .8f, grey); for (int i = 0; i <= 5; i++) for (int k = 0; k <= 3; k++) { float s = Mathf.Lerp(.3f, W - .3f, i / 5f), o = -.4f - k * (D - 1) / 3; Bar(con, f, s - .28f, s + .28f, 0, H + (k == 0 ? 1.1f : 0), o - .28f, o + .28f, grey); if (k == 0) for (int u = 0; u < 4; u++) Bar(d.Near(Mat.Metal), f, s - .2f + u * .13f, s - .18f + u * .13f, H + 1.1f, H + 2.1f, o, o + .02f, C(122, 70, 44)); } Bar(con, f, W * .4f, W * .6f, 0, H, -D * .7f, -D * .5f, C(140, 136, 130));
            var q0 = new Vector2(f.a.x, f.a.y) + new Vector2(f.nrm.x, f.nrm.z) * 6; var q1 = new Vector2(f.c.x, f.c.y) + new Vector2(f.nrm.x, f.nrm.z) * 6; Hoarding(q0, q1);
        }

        /// V.K. Royal Space on Doolapally Road: pink and yellow floors over Harinya Sarees, Punjab National Bank below.
        void RoyalSpace(Building b)
        {
            const float H = 16.4f, T = 1; int e = Landmarks[b.id].front; var yellow = C(226, 186, 104); var pink = C(208, 122, 130); var cream = C(232, 224, 204); Shell(b, H, 5, yellow, e); var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, yellow, .3f); foreach (var (s0, s1, y0, y1) in new[] { (W * .28f, W * .74f, 10.2f, 16.4f), (0f, W * .14f, 4.4f, 10.2f), (W * .5f, W * .72f, 7.4f, 10.2f), (W - 1.6f, W, 0f, 13.4f) }) Bar(pt, f, s0, s1, y0, y1, 0, .08f, pink);
            foreach (float y in new[] { 7.2f, 10.2f, 13.2f, 16.2f }) Bar(pt, f, -.25f, W + .25f, y, y + .3f, 0, .55f, cream); for (int j = 0; j < 3; j++) for (int i = 0; i < 5; i++) Pane(f, W * (i + .5f) / 5, 8.1f + j * 3, 1.7f, 1.5f, cream, C(70, 78, 84), i % 2 == j % 2, .06f);  Bar(pt, f, W * .3f, W * .7f, H + .3f, H + 1.5f, -.2f, .1f, pink); Mark(f, W * .5f, H + .1f, .12f, 6.4f, 166);
            Face(f, .5f, W * .78f, 4.8f, 7, .06f, 4, 6, 1, C(74, 84, 88), .4f); Board(f, W * .5f, 6.4f, 1, 8.4f, 165, 6); Bar(pt, f, 0, W, 0, T, 0, 2, C(150, 140, 128)); Bar(pt, f, 0, W, 3.5f, 4.7f, 0, 1.3f, C(140, 32, 54)); Mark(f, W * .24f, 3.55f, 1.32f, 7.8f, 163, 7); Mark(f, W * .85f, 3.65f, 1.32f, 4.6f, 163, 7); Board(f, W * .57f, 3.6f, 1.55f, 4.6f, 164, 4); Shop(f, .5f, W * .4f, T, 3.5f, 181, C(84, 88, 90)); Face(f, W * .43f, W * .7f, T, 3.5f, .05f, 4, 4, 1, C(52, 62, 92), .3f); Shop(f, W * .73f, W - .8f, T, 3.5f, 181, C(120, 112, 80)); foreach (float s in new[] { W * .72f, W - .5f }) Bar(pt, f, s, s + .4f, 0, 7.2f, 1.2f, 1.7f, C(224, 224, 220)); Bar(pt, f, W * .72f, W, 6.9f, 7.5f, 0, 1.8f, C(224, 224, 220));
            d.solid.Panel(f.P(0, 0, 2), f.P(0, 2, 2), f.P(W, 2, 2), f.P(W, 0, 2), White); Steps(f, 1.2f, 4.4f, T, 2, C(130, 124, 116)); Steps(f, W * .44f, W * .66f, T, 2, C(130, 124, 116)); Rail(f, 4.6f, W * .43f, T, 1.95f); Rail(f, W * .67f, W, T, 1.95f); float F = Court(f, 13, .9f); d.Put(Prop.Suv, W3(f.P(W * .5f, .02f, 7.6f)), Yaw(f.dir) + 14); d.Put(Prop.Hatch, W3(f.P(W * .82f, .02f, 5)), Yaw(f.dir) + 6); Parked(f, .4f, 4.6f, 5.4f, 231, .2f);
            // tea kiosk on the corner, tin shed and cart by the road, the baker's board
            { var kf = new Front(new Vector2(f.a.x, f.a.y) + new Vector2(f.dir.x, f.dir.z) * (W - 4.4f) + new Vector2(f.nrm.x, f.nrm.z) * (F - 3), new Vector2(f.a.x, f.a.y) + new Vector2(f.dir.x, f.dir.z) * (W - 1) + new Vector2(f.nrm.x, f.nrm.z) * (F - 3), O); Bar(pt, kf, 0, 3.4f, 0, 1, -.1f, .8f, C(40, 40, 42)); Bar(pt, kf, 0, 3.4f, 0, 2.6f, -1.8f, -1.7f, C(92, 88, 82)); foreach (float s in new[] { .02f, 3.3f }) Bar(pt, kf, s, s + .08f, 0, 2.6f, -1.8f, .8f, C(92, 88, 82)); Mark(kf, 1.7f, 1.05f, -1.68f, 2.1f, 34, 1.5f); Awning(kf, -.3f, 3.7f, 2.7f, 1.7f, .5f, C(224, 138, 92), C(232, 206, 176)); Mark(kf, 1.7f, 2.72f, .1f, 2.6f, 168); d.posts.Add((W3(kf.P(1.7f, 0, -.4f)), 1.5f, 3)); }
            Bar(d.Far(Mat.Iron), f, 1.2f, 3.6f, 0, 2.3f, F - 4.6f, F - 2.4f, C(168, 172, 176)); Bar(pt, f, 1, 1.2f, 0, 2.2f, F - 4.6f, F - 2.4f, C(38, 92, 178)); d.posts.Add((W3(f.P(2.4f, 0, F - 3.5f)), 1.4f, 2)); d.Put(Prop.Fruit, W3(f.P(5.4f, .02f, F - 2)), Yaw(f.dir)); foreach (float s in new[] { -8.6f, -5.4f }) { Bar(d.Far(Mat.Metal), f, s - .05f, s + .05f, 0, 3.4f, 5.9f, 6, C(80, 82, 86)); d.posts.Add((W3(f.P(s, 0, 5.95f)), .1f, 3)); } Board(f, -7, 3.3f, 6.2f, 4, 167, 2.5f);
        }

        /// Bank of India, Kompally: salmon hostel block with deep balconies, banks on the raised ground floor, hoardings on the side and the roof.
        void BankOfIndia(Building b)
        {
            const float H = 17, T = 1; int e = Landmarks[b.id].front; var salmon = C(214, 144, 112); var slate = C(152, 164, 180); var orange = C(224, 160, 62); Shell(b, H, 5, salmon, e); var f = Edge(b, e); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, salmon, .3f); Bar(pt, f, 0, W, 10.6f, H, 0, .03f, C(128, 138, 154));
            // balconies: slab, parapet and brackets on every floor
            for (int j = 0; j < 5; j++) { float y = 4 + j * 3.2f; var k = j < 2 ? salmon : j == 2 ? C(206, 150, 122) : j == 3 ? slate : orange; Bar(pt, f, 0, W, y, y + .22f, 0, 1.7f, Shade(k, .92f)); if (j == 2) { Rail(f, .2f, W * .2f, y + .2f, 1.62f); Rail(f, W * .74f, W - .2f, y + .2f, 1.62f); Bar(pt, f, W * .16f, W * .2f, y + .2f, y + 1.2f, 1.5f, 1.7f, salmon); } else Bar(pt, f, 0, W, y + .2f, y + 1.25f, 1.52f, 1.7f, k); if (j == 4) Bar(pt, f, 0, W * .3f, y + .2f, y + 1.26f, 1.7f, 1.71f, salmon); for (int i = 0; i <= 5; i++) { float s = Mathf.Lerp(.15f, W - .15f, i / 5f); Bar(pt, f, s - .13f, s + .13f, y - .4f, y, 0, 1.6f, Shade(k, .85f)); if (j < 4 && (i == 0 || i == 5)) Bar(pt, f, s - .15f, s + .15f, y, y + 3.2f, 0, 1.7f, j < 2 ? salmon : slate); } }
            for (int j = 0; j < 3; j++) for (int i = 0; i < 6; i++) { float s = W * (i + .6f) / 6.2f, y = 4 + j * 3.2f; Pane(f, s, y + 1.4f, 1.1f, 1.1f, C(196, 128, 98), C(62, 58, 56), false, .03f); if (j == 0) d.Put(Prop.Aircon, W3(f.P(s + 1.1f, y + 1.5f, .3f)), Yaw(-f.nrm)); } for (int i = 0; i < 4; i++) Bar(pt, f, W * (i + .3f) / 4, W * (i + .3f) / 4 + 1, 13.7f, 15.4f, .03f, .06f, C(64, 60, 60));
            Board(f, W * .55f, 10.55f, 1.95f, 9.4f, 172, 6); Board(f, W * .3f, 7.35f, 1.95f, 6.6f, 172, 6); Board(f, W * .63f, 7.35f, 1.95f, 4.6f, 173, 4); Board(f, 3.7f, 4.55f, 2.1f, 6.4f, 171, 5); Bar(pt, f, -.6f, W * .55f, 3, 4.4f, 0, 1.9f, C(42, 120, 189)); Mark(f, 4.4f, 3.1f, 1.93f, 9.4f, 169, 8); Mark(f, W * .5f - .3f, 3.1f, 1.93f, 3, 170, 3); Bar(pt, f, W * .7f, W + .1f, 3, 4.4f, 0, 1.9f, C(152, 34, 47)); Mark(f, W * .85f, 3.15f, 1.93f, 5.9f, 174, 6);
            Bar(pt, f, 0, W, 0, T, 0, 2.2f, C(158, 148, 136)); Face(f, 1.4f, 5.4f, T, 3, .05f, 4, 6, 1, C(60, 62, 64), .3f); Shop(f, 6, 9.6f, T, 3, 181, C(120, 132, 140)); Shop(f, W * .72f, W - .6f, T, 3, 181, C(72, 78, 82)); Bar(pt, f, W * .56f, W * .68f, 0, .95f, 2.2f, 2.22f, C(22, 20, 20)); d.solid.Panel(f.P(0, 0, 2.2f), f.P(0, 2, 2.2f), f.P(W, 2, 2.2f), f.P(W, 0, 2.2f), White); Steps(f, .8f, W * .5f, T, 2.2f, C(96, 94, 92)); Rail(f, W * .5f, W, T, 2.15f);
            // hoardings: tall frames on the north side, one on the roof
            var g = Edge(b, e - 1); var met = d.Far(Mat.Metal); var side = g.dir; for (int i = 0; i < 2; i++) { float s = g.W - 4.4f - i * 7; Bar(met, g, s - 3.3f, s + 3.3f, 6.4f, 17.6f, .5f, .62f, C(38, 40, 44)); for (int j = 0; j < 3; j++) Ad(Mat.Ads, g.P(s, 6.7f + j * 3.6f, .64f), side, 6.2f, 3 + i * 5 + j * 2, false); } for (int i = 0; i < 5; i++) { var a = g.P(g.W - 1 - i * 2.6f, H, -2.4f); Strut(met, a, a + Vector3.up * 7, .12f, C(70, 72, 76)); Strut(met, a - g.nrm * 2.4f, a + Vector3.up * 6, .1f, C(70, 72, 76)); } Bar(met, g, g.W - 12, g.W - .6f, H + 2, H + 7.4f, -2.3f, -2.2f, C(38, 40, 44)); Ad(Mat.Ads, g.P(g.W - 6.3f, H + 2.1f, -2.18f), side, 10.4f, 14, false);
            float F = Court(f, 9, .9f); Parked(f, 0, W * .42f, 5.4f, 241, .25f); d.Put(Prop.Snacks, W3(f.P(W * .5f, .02f, F - 2.6f)), Yaw(f.nrm)); d.Put(Prop.Suv, W3(f.P(W * .8f, .02f, F - 1.7f)), Yaw(f.dir) + 6);
        }

        /// The traders north of the bank: pumps, laminates and tiles in a long two-level row with steps up and half-sunk shops below.
        void TradersRow(Building b)
        {
            const float H = 7, T = 1.3f; int e = Landmarks[b.id].front; Shell(b, H, 2, C(178, 172, 162), e); var f = Edge(b, e); float W = f.W, m = W * .5f; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, C(160, 154, 144), .3f); for (int i = 0; i <= 5; i++) { float s = Mathf.Min(W - .4f, i * W / 5); Bar(pt, f, s, s + .4f, 0, H, 0, 1.6f, C(96, 110, 126)); }
            Bar(pt, f, 0, W, 4.3f, 4.6f, 0, 2.4f, C(150, 144, 134)); Bar(pt, f, 0, m, 6, H + .5f, 1.4f, 1.6f, C(45, 127, 174)); Mark(f, m * .5f, 6.05f, 1.62f, m - .3f, 175, 8); Board(f, m * .27f, 4.55f, 1.9f, 5, 176, 4); Board(f, m * .76f, 4.55f, 1.9f, 5, 176, 4); Bar(pt, f, m, W, 4.6f, 7.3f, 1.4f, 1.7f, C(134, 56, 38)); Mark(f, m + W * .15f, 4.9f, 1.73f, W * .29f, 177, 4.5f); Mark(f, W - W * .1f, 5, 1.73f, W * .19f, 178, 4);
            for (int i = 0; i < 5; i++) { float s0 = i * W / 5 + .5f, s1 = (i + 1) * W / 5 - .1f; Shop(f, s0, s1, T, 4.2f, i == 2 ? 86 : 182, C(92, 88, 80)); } Bar(pt, f, 0, W, 0, T, 0, 2.4f, C(134, 126, 116)); for (int i = 0; i < 5; i++) Bar(pt, f, i * W / 5 + 2.7f, (i + 1) * W / 5 - .2f, .1f, 1.1f, 2.4f, 2.42f, C(38, 36, 36)); d.solid.Panel(f.P(0, 0, 2.4f), f.P(0, 2.4f, 2.4f), f.P(W, 2.4f, 2.4f), f.P(W, 0, 2.4f), White); for (int i = 0; i < 5; i++) Steps(f, i * W / 5 + .5f, i * W / 5 + 2.5f, T, 2.4f, C(142, 134, 124));
            float F = Court(f, 13, .9f); Parked(f, 1, W - 1, 6.2f, 251, .55f); d.Put(Prop.Sedan, W3(f.P(W * .6f, .02f, F - 2)), Yaw(f.dir) + 5); foreach (float s in new[] { W + 1.4f, W + 4.4f }) { Bar(d.Far(Mat.Metal), f, s - .05f, s + .05f, 0, 2.4f, 5, 5.1f, C(70, 72, 76)); d.posts.Add((W3(f.P(s, 0, 5.05f)), .1f, 2)); } Board(f, W + 2.9f, 2.3f, 5.3f, 3.6f, 179, 2.6f); var r = new Rng(61); for (int i = 0; i < 5; i++) d.Put(Prop.Tyre, W3(f.P(2.2f + i * .35f, 0, 5 + r.Range(-.3f, .3f))), r.Range(0, 360));
        }

        /// The building with Resonance's Suchitra campus: bands of blue glass between brown panels, banks and a grocer on a raised floor.
        void ResonanceBlock(Building b)
        {
            const float T = 1.4f, G = 5.6f, Q = 3.45f, H = G + 5 * Q; var brown = C(118, 78, 66); var pale = C(206, 200, 188); var blue = C(66, 128, 196); Shell(b, H, 6, C(206, 208, 208), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, G, .01f, -1, 1, 1, C(222, 220, 214), .2f); Face(f, 0, W, G, H, .02f, 4, 24, 5, blue, .4f);
            for (int i = 0; i <= 5; i++) { float y = G + i * Q; Bar(pt, f, -.6f, W + .6f, y - .75f, y + .5f, 0, .7f, brown); Bar(pt, f, -.75f, W + .75f, y - .95f, y - .75f, 0, .95f, pale); Bar(pt, f, -.7f, W + .7f, y + .5f, y + .6f, 0, .85f, pale); for (float s = 1.5f; s < W; s += 2.4f) Bar(d.Near(Mat.Paint), f, s, s + .03f, y - .75f, y + .5f, .7f, .71f, C(90, 58, 50)); }
            for (int i = 0; i < 5; i++) { float y = G + i * Q; Bar(pt, f, W * .66f, W * .78f, y + .9f, y + 2.5f, .1f, 1.15f, C(196, 194, 184)); for (int k = 0; k < 4; k++) Bar(pt, f, W * .69f + k * .55f, W * .69f + k * .55f + .12f, y - 1.1f, y + .9f, .75f, .87f, C(214, 212, 204)); } Mark(f, W * .72f, G + .95f, 1.17f, 3, 78, 2);
            Board(f, 8, G - .9f, 1.05f, 9.4f, 71, 7.5f); Board(f, 17.8f, G - .95f, 1.05f, 9, 72, 5.5f); Board(f, 27.6f, G - 2, .7f, 11, 74, 9); Board(f, 17.8f, G - 2.1f, .7f, 9, 73, 9); Board(f, 17.6f, G + .85f, .95f, 8.4f, 77, 6); Board(f, 17.8f, G + Q - .55f, 1, 8.2f, 76, 6.5f); Board(f, 9.6f, G + Q - .6f, 1, 7, 75, 5.5f); Board(f, 2.7f, G + Q - .6f, 1, 5, 79, 4.5f);
            Bar(pt, f, 0, 3, T, G - 1, .02f, .06f, C(60, 60, 62)); Face(f, 4, 12.4f, T, 4, .03f, 4, 6, 1, C(170, 176, 178), .3f); Bar(pt, f, 4, 12.4f, 3.7f, 4.4f, 0, .4f, C(40, 44, 58)); Shop(f, 13.6f, 21.8f, T, 3.5f, 34, C(70, 74, 64)); Face(f, 23.4f, 29, T, 3.5f, .03f, 4, 4, 1, C(58, 46, 38), .5f); Face(f, 30.4f, 32.8f, T, 3.5f, .03f, 4, 2, 1, C(74, 60, 48), .2f); foreach (float s in new[] { 3.1f, 12.6f, 22.2f, 29.2f, 33.2f }) Bar(pt, f, s, s + .8f, 0, G - .9f, 0, .45f, C(230, 229, 224));
            Bar(pt, f, 0, W, 0, T, 0, 2.6f, C(196, 194, 186)); d.solid.Panel(f.P(0, 0, 2.6f), f.P(0, 2.4f, 2.6f), f.P(W, 2.4f, 2.6f), f.P(W, 0, 2.6f), White); var green = C(34, 96, 74); Steps(f, 8.6f, 11.4f, T, 2.6f, green); Rail(f, 0, 8.6f, T, 2.55f); Rail(f, 11.4f, W, T, 2.55f); Bar(pt, f, 11.4f, 11.5f, 0, T, 2.6f, 5, green);
            float F = Court(f, 9, .9f); Apron(f, F); Parked(f, .6f, 8, 5, 101, .15f); Parked(f, 13, W, 5, 102, .2f); { float s = -2.6f, o = F - 1.2f; Bar(d.Far(Mat.Metal), f, s - .06f, s + .06f, 0, 6.2f, o - .06f, o + .06f, C(120, 122, 124)); Board(f, s, 3, o + .32f, 3.4f, 80, 1.1f); d.posts.Add((W3(f.P(s, 0, o)), .2f, 6)); } d.Put(Prop.Tanks, W3(f.P(10, H, -7)), 20); d.Put(Prop.Tanks, W3(f.P(24, H, -8)), 70);
        }

        /// Daredia One: grey panels with deep blue windows and a tall covered way through the middle under a slanted canopy.
        void DarediaOne(Building b)
        {
            const float H = 18.6f; var grey = C(118, 120, 126); var dark = C(72, 74, 80); var blue = C(54, 116, 184); Shell(b, H, 5, grey, 0); var f = Edge(b, 0); float W = f.W, m0 = W * .47f, m1 = W * .60f; var pt = d.Far(Mat.Paint); var con = d.Near(Mat.Paint); Face(f, 0, W, 0, H + .1f, .005f, -1, 1, 1, C(104, 106, 112), .3f);
            for (float s = 0; s < W - .1f; s += W / 32) Bar(con, f, s, s + .025f, 4.3f, H, .4f, .415f, dark); for (float y = 4.4f; y < H; y += 1.4f) Bar(con, f, 0, W, y, y + .025f, .4f, .415f, dark);
            // the panels stand proud of the windows
            float[] rows = { 4.95f, 8.35f, 12f, 15.1f }; float[] high = { 2.3f, 2.3f, 1.9f, 1.9f }; foreach (var (s0, s1, n) in new[] { (0f, m0, 4), (m1, W, 4) }) { float g = (s1 - s0) / n; for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) { float a = s0 + g * i + g * .16f, c = s0 + g * (i + 1) - g * .14f; Face(f, a, c, rows[j], rows[j] + high[j], .03f, 4, 3, 1, j < 2 ? C(112, 122, 122) : blue, (i + j) * .23f % 1); } for (int i = 0; i <= n; i++) { float a = i == 0 ? s0 : s0 + g * i - g * .14f, c = i == n ? s1 : s0 + g * i + g * .16f; Bar(pt, f, a, c, 4.1f, H, 0, .4f, grey); } for (int j = 0; j <= 4; j++) { float y0 = j == 0 ? 3.7f : rows[j - 1] + high[j - 1], y1 = j == 4 ? H : rows[j]; Bar(pt, f, s0, s1, y0, y1, 0, .4f, grey); } }
            Bar(pt, f, m0, m1, 12, H, 0, .4f, grey); for (int j = 2; j < 4; j++) if (j == 3) Face(f, m0 + 1, m1 - 1, rows[j], rows[j] + 1.9f, .42f, 4, 4, 1, blue, .5f);
            // covered way: cream frame, glass balconies in the shade
            Bar(pt, f, m0, m1, 0, 12, .02f, .05f, C(70, 66, 60)); foreach (float y in new[] { 3.9f, 7.6f, 11.4f }) Bar(pt, f, m0, m1, y, y + .5f, .05f, .2f, C(206, 198, 178)); foreach (float s in new[] { m0, (m0 + m1) * .5f, m1 - .35f }) Bar(pt, f, s, s + .35f, 0, 12, .05f, .3f, C(206, 198, 178)); Face(f, m0 + .4f, (m0 + m1) * .5f, 4.4f, 7.6f, .07f, 4, 2, 1, C(88, 96, 92), .3f); Face(f, (m0 + m1) * .5f + .4f, m1 - .4f, 4.4f, 7.6f, .07f, 4, 2, 1, C(98, 106, 100), .6f); Face(f, m0 + .4f, m1 - .4f, .2f, 3.8f, .07f, 4, 4, 1, C(150, 152, 142), .6f);
            { Vector3 a = f.P(m0 - .8f, 12.4f, .4f), c = f.P(m0 + 1.2f, 13, 4.4f), e = f.P(m1 + 1.6f, 12.6f, 3), g = f.P(m1 + 1.8f, 12.2f, .4f), u = Vector3.up * .45f; pt.Panel(g + u, e + u, c + u, a + u, dark); pt.Panel(a, c, e, g, C(150, 148, 142)); pt.Panel(c, c + u, e + u, e, dark); pt.Panel(a, a + u, c + u, c, dark); pt.Panel(e, e + u, g + u, g, dark); } Mark(f, (m0 + m1) * .5f + .4f, 13.4f, 2.6f, 8.6f, 88);
            // shops
            float k = m0 / 4; Shop(f, .4f, k - .2f, .4f, 3.4f, 87, C(70, 76, 78)); Bar(pt, f, 0, k, 3.4f, 4.3f, 0, .6f, dark); Mark(f, k * .5f + .2f, 3.45f, .63f, 5.4f, 91, 7); Bar(pt, f, -.05f, k * 2 + .4f, 7.15f, 8.6f, .1f, .75f, C(51, 33, 29)); Mark(f, k, 7.2f, .78f, k * 1.9f, 89, 8);
            for (int i = 0; i < 8; i++) { if (i == 0) continue; float a = i < 4 ? k * i : m1 + (W - m1) / 4 * (i - 4), c = i < 4 ? k * (i + 1) : m1 + (W - m1) / 4 * (i - 3); if (i == 2 || i == 6) { Shop(f, a + .4f, c - .4f, .4f, 3.4f, i == 2 ? 199 : 84, C(60, 60, 60)); continue; } var o = f; float h = 3.3f; d.Far(Mat.Shutter).Panel(f.P(a + .4f, .4f, .05f), f.P(a + .4f, h, .05f), f.P(c - .4f, h, .05f), f.P(c - .4f, .4f, .05f), C(150, 152, 156)); }
            for (int i = 0; i <= 8; i++) { float s = i < 5 ? k * i : m1 + (W - m1) / 4 * (i - 4); Bar(pt, f, Mathf.Max(0, s - .4f), Mathf.Min(W, s + .4f), 0, 4, 0, .4f, grey); } Board(f, k * 2.5f, 3.45f, .7f, k * .86f, 90, 5); Bar(pt, f, 0, m0, 0, .4f, 0, 1.1f, C(96, 96, 98)); Bar(pt, f, m1, W, 0, .4f, 0, 1.1f, C(96, 96, 98));
            float F = Court(f, 10, .9f); Apron(f, F); Parked(f, 1, m0 - 9, 3.4f, 111, .5f); Parked(f, m1 - 3, m1 + 6, 3.4f, 112, .2f); d.Put(Prop.Suv, W3(f.P(m0 - 5, .02f, 4.6f)), Yaw(-f.dir)); d.Put(Prop.Hatch, W3(f.P(m1 + 11, .02f, 4.6f)), Yaw(f.dir)); d.Put(Prop.Palm, W3(f.P(-1.6f, 0, 2.6f)), 40, .8f); d.Put(Prop.Tanks, W3(f.P(14, H, -9)), 20); d.Put(Prop.Tanks, W3(f.P(38, H, -9)), 80);
        }

        /// Shwetha Shubham: cream flats with white slatted ducts, a pergola and the guard house with its orange name.
        void ShubhamBlock(Building b)
        {
            const float H = 19.4f; var cream = C(236, 226, 196); var sand = C(214, 198, 160); var white = C(240, 240, 238); Shell(b, H, 6, cream, 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H + .1f, .005f, -1, 1, 1, cream, .3f); Face(f, 0, W, 0, 6.2f, .02f, -1, 1, 1, sand, .6f); var glass = C(92, 98, 104);
            for (int k = 0; k < 2; k++) { float a = k * W * .5f; Bar(pt, f, a + 9.6f, a + 14.4f, 3.2f, H + .2f, 0, .12f, white); for (int i = 0; i < 5; i++) { float y = 3.9f + i * 3.1f; Pane(f, a + 3.6f, y, 2, 1.45f, white, glass); Pane(f, a + 7.6f, y + .3f, .75f, 1.05f, white, glass); Bar(pt, f, a + 10.1f, a + 13.9f, y, y + 1.7f, .12f, .14f, C(74, 76, 78)); for (float s = a + 10.1f; s < a + 13.9f; s += .24f) Bar(d.Near(Mat.Paint), f, s, s + .1f, y, y + 1.7f, .14f, .24f, white); } Bar(pt, f, a + 14.7f, a + 16.6f, 3.2f, H, 0, .05f, C(196, 176, 132)); for (int i = 0; i < 6; i++) Bar(pt, f, a + 14.5f, a + 16.8f, 3 + i * 3.1f, 3.5f + i * 3.1f, 0, .5f, cream); }
            Bar(pt, f, 2, 10.6f, 0, 2.9f, .03f, .07f, C(44, 42, 40)); Pane(f, 25, .9f, 2, 1.4f, white, glass);
            float F = Court(f, 14, .9f), o1 = F - 1.6f, o0 = o1 - 3.6f; // guard house by the road
            Bar(pt, f, 17, 25.4f, 0, 3.1f, o0, o1, sand); Bar(pt, f, 16.2f, 26.2f, 3.1f, 3.35f, o0 - .8f, o1 + .8f, C(196, 182, 146)); Bar(pt, f, 17.2f, 25.2f, 3.35f, 4.4f, o0, o1 - .1f, sand); Face(f, 21.4f, 25, .9f, 2.6f, o1 + .02f, 4, 2, 1, C(48, 52, 56), .4f); Pane(f, 19.4f, .9f, 1.5f, 1.4f, white, glass, false, o1); d.solid.Panel(f.P(17, 0, o1), f.P(17, 3, o1), f.P(25.4f, 3, o1), f.P(25.4f, 0, o1), White); d.posts.Add((W3(f.P(18.6f, 0, (o0 + o1) * .5f)), 1.8f, 3)); d.posts.Add((W3(f.P(23.8f, 0, (o0 + o1) * .5f)), 1.8f, 3));
            Board(f, 18.6f, 5.1f, o1 - .5f, 5.4f, 94, 1.9f); foreach (float s in new[] { 16.8f, 20.4f }) Bar(d.Far(Mat.Metal), f, s, s + .1f, 4.4f, 7.4f, o1 - .9f, o1 - .8f, C(140, 142, 144)); var post = C(172, 162, 146); for (int i = 0; i < 7; i++) Bar(pt, f, 11.4f + i * .75f, 11.6f + i * .75f, 0, 5.6f, o1 - .4f, o1, post); for (float o = 1; o < o1; o += .8f) Bar(d.Near(Mat.Paint), f, 11, 17, 5.6f, 5.75f, o, o + .12f, post); Bar(pt, f, 11, 11.3f, 5.4f, 5.8f, 0, o1, post); Bar(pt, f, 16.7f, 17, 5.4f, 5.8f, 0, o1, post);
            // way out with a striped barrier, way in under a metal roof
            for (int i = 0; i < 12; i++) Bar(pt, f, 4 + i * .55f, 4.55f + i * .55f, .95f, 1.05f, o1 - .5f, o1 - .42f, i % 2 == 0 ? C(204, 44, 40) : C(238, 238, 236)); Bar(pt, f, 10.6f, 11, 0, 1.2f, o1 - .7f, o1 - .2f, C(150, 152, 154)); Bar(d.Far(Mat.Iron), f, 25.6f, 33.4f, 4.6f, 4.75f, o0 - 1, o1 + .6f, C(176, 170, 156)); Bar(pt, f, 33, 33.3f, 0, 4.6f, o1 - .3f, o1, post); Bar(pt, f, 26, 26.3f, 0, 4.6f, o1 - .3f, o1, post); Rail(f, 17, 25.2f, 0, o1 + 1); Apron(f, F); d.Put(Prop.Neem, W3(f.P(15, 0, F - .5f)), 40, .8f); d.Put(Prop.Bike, W3(f.P(16.4f, .02f, F - .3f)), Yaw(f.dir) + 30); foreach (float s in new[] { .6f, 1.6f, 2.6f }) d.Put(Prop.Shrub, W3(f.P(s, 0, o1)), s * 80, .9f);
        }

        /// Gate of Royal Meadows on Cine Planet Road: two ribbed towers with a beam between them.
        void Meadows()
        {
            var at = new Vector2(623.8f, 3696f); if (at.x < O.x || at.x >= O.x + 256 || at.y < O.z || at.y >= O.z + 256) return; var n = new Vector2(-0.47f, -0.88f).normalized; var u = new Vector2(-n.y, n.x); var f = new Front(at - u * 7, at + u * 7, O); var pt = d.Far(Mat.Paint); var beige = C(222, 204, 172); var brown = C(142, 102, 82); var rust = C(150, 72, 54);
            foreach (float s in new[] { -3.4f, 14f }) { Bar(pt, f, s, s + 3.4f, 0, 3, -.9f, .9f, brown); Bar(pt, f, s, s + 3.4f, 3, 9.6f, -.85f, .85f, beige); foreach (float q in new[] { 0f, .5f, 2.7f, 3.2f }) Bar(pt, f, s + q, s + q + .2f, 3.2f, 9.5f, .85f, .97f, C(204, 184, 150)); Bar(pt, f, s + .9f, s + 2.5f, 3.8f, 8, .85f, .9f, C(206, 188, 156)); for (int i = 0; i < 7; i++) Bar(pt, f, s + .1f + i * .48f, s + .34f + i * .48f, 9.6f, 9.95f, -1.4f, 1.4f, rust); Bar(pt, f, s + .7f, s + 2.7f, 2.5f, 2.65f, .9f, 1.6f, rust); Face(f, s + 1, s + 2.4f, .3f, 2.4f, .92f, 4, 2, 1, C(120, 110, 90), .4f); d.posts.Add((W3(f.P(s + 1.7f, 0, 0)), 1.7f, 9)); }
            Bar(pt, f, 0, 14, 6.6f, 7.9f, -.75f, .75f, beige); for (float s = .6f; s < 14; s += .9f) Bar(pt, f, s, s + .2f, 6.45f, 6.62f, -.7f, .7f, C(196, 176, 142)); Mark(f, 7, 6.6f, .78f, 5.2f, 92);
            foreach (float s in new[] { 2.2f, 10.8f }) { Bar(pt, f, s, s + 1, 0, 2.5f, -.5f, .5f, C(150, 132, 112)); for (int i = 0; i < 9; i++) Bar(d.Near(Mat.Paint), f, s - .02f, s + 1.02f, .2f + i * .26f, .23f + i * .26f, -.52f, .52f, C(108, 92, 78)); Bar(d.Near(Mat.Metal), f, s + .4f, s + .6f, 2.5f, 3.1f, -.1f, .1f, C(30, 30, 32)); d.posts.Add((W3(f.P(s + .5f, 0, 0)), .6f, 2)); }
            foreach (var (s0, s1) in new[] { (0f, 2.2f), (3.2f, 10.8f), (11.8f, 14f) }) { Bar(pt, f, s0, s1, .15f, .45f, -.1f, .1f, C(206, 200, 176)); Bar(pt, f, s0, s1, 1.8f, 2, -.1f, .1f, C(206, 200, 176)); for (float s = s0; s < s1; s += .2f) Bar(d.Near(Mat.Paint), f, s, s + .09f, .45f, 1.8f, -.05f, .05f, C(214, 208, 186)); } d.solid.Panel(f.P(-3.4f, 0, .5f), f.P(-3.4f, 3, .5f), f.P(17.4f, 3, .5f), f.P(17.4f, 0, .5f), White);
            // black name board on the left, slotted garden wall either side
            foreach (var (s0, s1) in new[] { (-14f, -3.4f), (17.4f, 28f) }) { Bar(pt, f, s0, s1, 0, 1.5f, -.15f, .15f, beige); Bar(pt, f, s0, s1, 1.5f, 1.65f, -.22f, .22f, brown); for (float s = s0 + .5f; s < s1 - .4f; s += 1.1f) Bar(d.Near(Mat.Paint), f, s, s + .16f, .6f, 1.2f, .15f, .17f, C(96, 82, 70)); d.solid.Panel(f.P(s0, 0, .2f), f.P(s0, 2, .2f), f.P(s1, 2, .2f), f.P(s1, 0, .2f), White); } Board(f, -7.2f, .5f, .75f, 6.4f, 93, 2.3f);
            d.Put(Prop.Palm, W3(f.P(-5, 0, -2.4f)), 30, .55f); d.Put(Prop.Palm, W3(f.P(19.6f, 0, -2.2f)), 130, .6f); d.Put(Prop.Palm, W3(f.P(5.6f, 0, -7)), 200, .5f); d.Put(Prop.Gulmohar, W3(f.P(-9, 0, -4)), 80, .7f); d.Put(Prop.Neem, W3(f.P(24, 0, -4)), 10, .8f);
        }

        /// Vijetha supermarket on Cine Planet Road: white and brown floors with the Deccan Zayka above, food stalls along the side lane.
        void VijethaBlock(Building b)
        {
            const float H = 16.5f, T = .9f; var white = C(222, 220, 212); var brown = C(116, 66, 54); Shell(b, H, 5, white, 0, 3); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, white, .3f); void Brown(in Front g, float s0, float s1, float y0, float y1) { Bar(pt, g, s0, s1, y0, y1, 0, .07f, brown); for (float y = y0 + .8f; y < y1; y += .9f) Bar(d.Near(Mat.Paint), g, s0, s1, y, y + .035f, .07f, .08f, C(206, 196, 186)); }
            Brown(f, 0, 4.2f, 7.6f, 10.2f); Brown(f, 6.8f, 10.8f, 7.6f, 10.2f); Brown(f, 13, W, 7.4f, 10); Brown(f, 6.6f, 10.6f, 10.9f, 12.4f); Brown(f, 12, 14.6f, 12.6f, 15.4f); Brown(f, 1, 5.4f, 13.8f, 15.6f); foreach (var (s, y) in new[] { (5.5f, 8.4f), (11.9f, 8.4f), (15.4f, 8.1f), (5.5f, 11.4f), (11.6f, 11.4f), (15.6f, 11.6f), (6.6f, 14.2f), (11, 14.2f), (15.8f, 14.4f) }) Pane(f, s, y, 1.5f, 1.2f, white, C(66, 72, 78), false, .05f);
            Bar(pt, f, -.2f, W + .2f, 3.7f, 5.5f, 0, 1.5f, C(15, 138, 76)); Mark(f, W * .5f, 3.65f, 1.52f, W - 1.4f, 183, 8); Face(f, .8f, W * .72f, 5.6f, 7.2f, .05f, 4, 5, 1, C(48, 60, 68), .3f); Board(f, 5, 6.6f, .7f, 7.4f, 184, 6); Board(f, 12.6f, 6.3f, .75f, 6, 185, 6); Board(f, 5.6f, 11.8f, .7f, 9.4f, 186, 4); Board(f, 3.6f, H - .2f, .5f, 4.8f, 188, 2.6f);
            Bar(pt, f, 0, W, 0, T, 0, 2.4f, C(170, 158, 140)); Shop(f, 1.6f, W * .5f, T, 3.6f, 34, C(96, 92, 84)); Shop(f, W * .5f + .2f, W * .8f, T, 3.6f, 34, C(96, 92, 84)); Bar(pt, f, W * .84f, W - .6f, T, 3.2f, .05f, .09f, C(56, 46, 44)); foreach (float s in new[] { 0f, W - .3f }) Bar(pt, f, s, s + .3f, 0, 3.7f, 1.1f, 1.4f, C(196, 196, 190)); d.solid.Panel(f.P(0, 0, 2.4f), f.P(0, 2, 2.4f), f.P(W, 2, 2.4f), f.P(W, 0, 2.4f), White); Steps(f, W * .36f, W * .56f, T, 2.4f, C(120, 116, 110)); Rail(f, 1.4f, W * .35f, T, 2.35f); Rail(f, W * .57f, W, T, 2.35f);
            float F = Court(f, 7, .9f); Apron(f, F); Parked(f, .4f, W * .34f, 5.2f, 261, .3f); Parked(f, W * .6f, W, 5.2f, 262, .15f); foreach (float s in new[] { .6f, 1.3f }) for (int i = 0; i < 3; i++) d.Put(i % 2 == 0 ? Prop.Crate : Prop.CrateB, W3(f.P(s, i * .32f, 2.9f)), s * 40);
            // the side towards the lane
            var g = Edge(b, 3); float V = g.W; Face(g, 0, V, 0, H, .005f, -1, 1, 1, white, .5f); for (int j = 0; j < 3; j++) { Brown(g, .2f + j * .3f, 3.2f + j * .2f, 7.6f + j * 3, 9.8f + j * 3); Brown(g, 5.6f, 8.4f, 7.6f + j * 3, 9.8f + j * 3); Pane(g, 4.5f, 8.2f + j * 3, 1.2f, 1.2f, white, C(66, 72, 78), false, .05f); Pane(g, V - 1.6f, 8.2f + j * 3, 1.3f, 1.2f, white, C(66, 72, 78), false, .05f); } Face(g, .5f, V - .4f, 5, 7, .05f, 4, 7, 1, C(48, 64, 68), .6f); Board(g, V * .56f, 14.4f, .6f, V * .82f, 187, 6.5f); Board(g, 6.4f, 3.9f, .6f, 6, 184, 6);
            for (int i = 0; i < 3; i++) { float s0 = .4f + i * 3.6f; var k = i == 0 ? C(178, 52, 44) : i == 1 ? C(214, 158, 44) : C(196, 196, 190); Bar(pt, g, s0, s0 + 3, 0, 2.5f, 1.6f, 3.4f, k); Bar(pt, g, s0 + .2f, s0 + 2.8f, 1, 2.1f, 3.4f, 3.43f, C(40, 34, 30)); if (i < 2) { Mark(g, s0 + 1.5f, 1.02f, 3.45f, 1.55f, 34, 1.5f); Mark(g, s0 + 1.5f, .25f, 3.44f, 2.6f, 198); } var top = new Front(g.a + new Vector2(g.nrm.x, g.nrm.z) * 3.4f, g.c + new Vector2(g.nrm.x, g.nrm.z) * 3.4f, O); Awning(top, s0 - .1f, s0 + 3.1f, 2.6f, 1.3f, .4f, i == 1 ? C(186, 60, 52) : C(206, 190, 160), C(214, 204, 180)); d.posts.Add((W3(g.P(s0 + 1.5f, 0, 2.5f)), 1.3f, 2)); }
        }

        /// Roma Hospital in DVR Grand: ribbed grey floors with long brown banners, a blue fascia and a raised entrance.
        void RomaHospital(Building b)
        {
            const float H = 18, T = 1.3f; var slate = C(92, 108, 118); var blue = C(32, 53, 154); Shell(b, H, 5, C(170, 172, 174), 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, slate, .3f); for (int j = 0; j < 4; j++) { float y = 7.2f + j * 2.75f; Bar(pt, f, -.1f, W + .1f, y - .1f, y + .95f, 0, .5f, slate); for (float s = .3f; s < W; s += .55f) Bar(d.Near(Mat.Paint), f, s, s + .04f, y - .1f, y + .95f, .5f, .52f, C(188, 196, 200)); if (j < 3) { Bar(pt, f, 0, W, y + .95f, y + 2.65f, 0, .3f, C(74, 58, 52)); Mark(f, W * .5f, y + 1, .32f, W * .82f, j == 2 ? 192 : 190, j == 2 ? 2.4f * 3.6f : 7); } }
            Bar(pt, f, -.2f, W + .2f, 3.9f, 5.9f, 0, 1.7f, blue); Mark(f, W * .5f, 3.75f, 1.72f, W * .8f, 189, 5); Face(f, .2f, W - .2f, 5.9f, 7.1f, .05f, 4, 7, 1, C(38, 48, 104), .4f); Bar(pt, f, 0, W, 3.2f, 3.9f, 0, 1.2f, C(28, 40, 110)); Mark(f, W * .78f, 3.22f, 1.22f, 3.3f, 193, 5); Board(f, W * .55f, H - .2f, .6f, 4.6f, 191, 3); Board(f, W - 1.8f, H - .3f, .6f, 3, 192, 2.4f);
            Bar(pt, f, 0, W, 0, T, 0, 2.2f, C(62, 62, 66)); Shop(f, .4f, W * .45f, T, 3.2f, 181, C(96, 104, 108)); Shop(f, W * .5f, W - .4f, T, 3.2f, 87, C(110, 118, 116)); d.solid.Panel(f.P(0, 0, 2.2f), f.P(0, 2.2f, 2.2f), f.P(W, 2.2f, 2.2f), f.P(W, 0, 2.2f), White); Steps(f, W * .58f, W * .74f, T, 2.2f, C(56, 54, 54)); pt.Panel(f.P(W - .4f, T, 2.2f), f.P(W - .4f, .03f, 5.8f), f.P(W * .77f, .03f, 5.8f), f.P(W * .77f, T, 2.2f), C(132, 126, 118)); Rail(f, 0, W * .57f, T, 2.15f);
            float F = Court(f, 7, .9f); Apron(f, F); d.Put(Prop.Suv, W3(f.P(W * .32f, .02f, F - 1.9f)), Yaw(f.dir) + 16); { float s = W - .3f, o = F - .7f; Bar(pt, f, s - .35f, s + .35f, 0, 5, o - .08f, o + .08f, blue); Mark(f, s, 3.9f, o + .1f, .68f, 189, 5); Mark(f, s, .6f, o + .1f, .66f, 192, 2.4f); d.posts.Add((W3(f.P(s, 0, o)), .4f, 5)); }
            foreach (float s in new[] { W + 2, W + 5.4f }) { Bar(d.Far(Mat.Metal), f, s - .06f, s + .06f, 0, 6.2f, 2, 2.12f, C(36, 38, 42)); d.posts.Add((W3(f.P(s, 0, 2)), .12f, 6)); } Board(f, W + 3.7f, 4.2f, 2.4f, 3.8f, 194, 1.9f); Board(f, W + 3.7f, 2.4f, 2.4f, 3.6f, 192, 2.4f);
        }

        /// Flats opposite Daredia One: ten floors of deep balconies with glass rails, behind a slotted wall and a hedge.
        void BalconyTower(Building b)
        {
            const float H = 33; var pink = C(206, 176, 156); Shell(b, H, 10, pink, 0); var f = Edge(b, 0); float W = f.W; var pt = d.Far(Mat.Paint); Face(f, 0, W, 0, H, .005f, -1, 1, 1, pink, .3f); for (int j = 0; j < 10; j++) { float y = 3 + j * 3.1f, r = j % 3 == 1 ? 2.6f : 2.1f; Bar(pt, f, -1.4f, W + .8f, y, y + .32f, -.4f, r, C(226, 214, 198)); Bar(pt, f, -1.3f, W + .7f, y + .32f, y + 1.2f, r - .12f, r - .06f, C(158, 184, 180)); Bar(pt, f, -1.35f, W + .75f, y + 1.2f, y + 1.26f, r - .14f, r - .04f, C(210, 212, 210)); for (int i = 0; i < 4; i++) Face(f, W * i / 4 + .8f, W * (i + 1) / 4 - .6f, y + .35f, y + 2.7f, .04f, 4, 3, 1, C(70, 74, 78), (i + j) * .13f % 1); foreach (float s in new[] { W * .33f, W * .68f }) Bar(pt, f, s, s + .4f, y, y + 3.1f, 0, 1.4f, C(188, 154, 134)); } Bar(pt, f, -1.6f, W + 1, H - .2f, H + .3f, -3, 3, C(232, 222, 208)); Bar(pt, f, W * .3f, W * .7f, H, H + 3, -9, -3, pink);
            float F = Court(f, 8, .9f), o = F - 1.6f; Bar(pt, f, -5, W + 6, 0, .9f, o - .2f, o, C(196, 164, 126)); Bar(pt, f, -5, W + 6, 1.9f, 2.3f, o - .3f, o + .1f, C(214, 190, 164)); for (float s = -5; s < W + 6; s += 2.6f) { Bar(pt, f, s, s + .4f, .9f, 1.9f, o - .2f, o, C(214, 190, 164)); for (int i = 0; i < 4; i++) Bar(d.Near(Mat.Paint), f, s + .4f, s + 2.6f, 1 + i * .24f, 1.1f + i * .24f, o - .14f, o - .06f, C(112, 60, 48)); } d.solid.Panel(f.P(-5, 0, o), f.P(-5, 2.4f, o), f.P(W + 6, 2.4f, o), f.P(W + 6, 0, o), White); for (float s = -4.6f; s < W + 6; s += 1.2f) d.Put(Prop.Hedge, W3(f.P(s, 0, o + .7f)), Yaw(f.dir) + 90 + s * 30 % 9, 1.05f);
        }

        /// Gate of KVR Convention, opposite Vijetha: a stone portal edged in black, a dark name wall with gold letters, the school's board.
        void Kvr()
        {
            var at = new Vector2(791, 3589); if (at.x < O.x || at.x >= O.x + 256 || at.y < O.z || at.y >= O.z + 256) return; var n = new Vector2(.55f, .835f); var u = new Vector2(-n.y, n.x); var f = new Front(at - u * 4.2f, at + u * 4.2f, O); float W = f.W; var pt = d.Far(Mat.Paint); var stone = C(96, 68, 52); var black = C(24, 23, 24); foreach (float s in new[] { -2.2f, W }) { Bar(d.Far(Mat.Block), f, s, s + 2.2f, 0, 5.2f, -.5f, .5f, stone); Bar(pt, f, s - .15f, s + .1f, 0, 6.6f, -.6f, .6f, black); Bar(pt, f, s + 2.1f, s + 2.35f, 0, 6.6f, -.6f, .6f, black); d.posts.Add((W3(f.P(s + 1.1f, 0, 0)), 1.1f, 6)); }
            Bar(d.Far(Mat.Block), f, -2.2f, W + 2.2f, 4.6f, 6.4f, -.5f, .5f, stone); Bar(pt, f, -2.4f, W + 2.4f, 6.4f, 6.65f, -.65f, .65f, black); Bar(pt, f, 0, W, 4.4f, 4.6f, -.55f, .55f, black); Mark(f, W * .5f, 4.45f, .53f, 7.4f, 195); foreach (int i in new[] { 0, 1 }) { float s = i == 0 ? .2f : W - 2.4f; Bar(pt, f, s, s + 2.2f, .1f, 2.4f, -1.6f, -1.5f, C(204, 184, 152)); for (float q = s; q < s + 2.2f; q += .3f) Bar(d.Near(Mat.Paint), f, q, q + .03f, .1f, 2.4f, -1.5f, -1.48f, C(170, 150, 122)); }
            Bar(pt, f, W + 2.4f, W + 11.6f, 0, 3.4f, -.8f, -.5f, C(58, 34, 26)); Mark(f, W + 7.4f, .7f, -.48f, 5.6f, 196, 2.4f); Rail(f, W + 2.6f, W + 11.4f, 0, 1.4f); Bar(pt, f, -11, -2.3f, 0, 2.6f, -.4f, -.2f, C(92, 66, 50)); Board(f, -5.4f, 1.5f, .4f, 5.4f, 197, 2.4f); d.solid.Panel(f.P(W + 2.4f, 0, -.4f), f.P(W + 2.4f, 3, -.4f), f.P(W + 11.6f, 3, -.4f), f.P(W + 11.6f, 0, -.4f), White); d.solid.Panel(f.P(-11, 0, -.1f), f.P(-11, 3, -.1f), f.P(0, 3, -.1f), f.P(0, 0, -.1f), White); d.solid.Panel(f.P(0, 0, -1.6f), f.P(0, 3, -1.6f), f.P(W, 3, -1.6f), f.P(W, 0, -1.6f), White); d.Far(Mat.Paver).Panel(f.P(W, .024f, -9), f.P(W, .024f, 3), f.P(0, .024f, 3), f.P(0, .024f, -9), C(196, 190, 180));
            d.Put(Prop.Fruit, W3(f.P(W + 13.4f, .02f, 1)), Yaw(f.dir)); foreach (var (s, o, p) in new[] { (-6f, -4f, Prop.Neem), (W + 6, -4.5f, Prop.Ficus), (-2f, -7f, Prop.Palm), (W + 1, -8f, Prop.Young) }) d.Put(p, W3(f.P(s, 0, o)), s * 50, p == Prop.Palm ? .4f : .75f);
        }

        /// The long cream block on Suchitra Road beside J.B. Plaza: brown pilasters, small shops under a mix of boards.
        void Parade(Building b)
        {
            const float H = 14.2f, G = 3.3f; var cream = C(222, 208, 178); var brown = C(158, 104, 76); Shell(b, H, 4, cream, 0); var f = Edge(b, 0); float W = f.W, w = W / 6; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var dark = C(38, 34, 32);
            Face(f, 0, W, G, H, 0, 1, 12, 3, cream, .35f); foreach (float y in new[] { 6.9f, 10.5f, H - .1f }) Bar(con, f, 0, W, y, y + .32f, 0, .34f, brown);
            for (int i = 0; i <= 6; i++) { float s = Mathf.Clamp(i * w, .22f, W - .22f); Bar(con, f, s - .22f, s + .22f, 0, H, 0, .3f, brown); if (i == 6) break; for (int k = 0; k < 2; k++) { var a = f.P(i * w + (k == 0 ? .22f : w - .22f), 6.1f, .24f); var o = f.P(i * w + (k == 0 ? 1.1f : w - 1.1f), 6.9f, .24f); var c = f.P(i * w + (k == 0 ? .22f : w - .22f), 6.9f, .24f); if (k == 0) con.Quad(a, c, o, Vector3.Lerp(a, o, .5f), default, default, default, default, default, brown); else con.Quad(a, Vector3.Lerp(a, o, .5f), o, c, default, default, default, default, default, brown); } }
            // shop by shop, left to right
            Bar(con, f, 0, W, 0, .42f, 0, .75f, C(150, 142, 130)); Bar(con, f, 0, W, 0, .2f, .75f, 1.1f, C(140, 132, 122)); Bar(pt, f, 0, W, .42f, G, -.3f, .02f, dark); for (int i = 0; i < 6; i++) { float s = i * w + w * .5f; if (i is 0 or 3) Face(f, s - 2.3f, s + 2.3f, .45f, 3, .05f, 4, 3, 1, C(110, 96, 84), .2f * i); else if (i == 1) { Bar(con, f, s - 2.4f, s + .4f, .45f, 1.3f, 0, .12f, C(206, 204, 198)); Face(f, s - 2.4f, s + 2.4f, 1.3f, 3, .06f, 4, 3, 1, C(90, 92, 96), .7f); } else Mark(f, s, .45f, .07f, i == 2 ? 3.8f : 3.9f, 34, 1.5f); }
            Mark(f, 1.6f, .7f, .1f, 1.6f, 35, .9f); Board(f, w * .5f, 3.0f, .5f, 5, 31, 3); Board(f, w * 1.5f, 3.05f, .48f, 5.3f, 28, 3.6f); Board(f, w * 2.5f, 3.0f, .52f, 5.2f, 29, 2.6f); Bar(pt, f, w * 3 + .3f, w * 4 - .3f, 3.1f, 4.3f, .28f, .46f, C(232, 226, 92)); Board(f, w * 4.4f, 3.0f, .5f, 3.1f, 32, 2.6f); Board(f, w * 5.5f, 3.05f, .5f, 4.2f, 33, 3);
            Board(f, w * .95f, 4.85f, .55f, 9.4f, 27, 5); Board(f, w * 4.6f, 4.55f, .55f, 6.4f, 30, 3);
            pt.Panel(f.P(W - .4f, 3, .3f), f.P(W - .4f, 2.6f, 1.7f), f.P(w * 4 + .3f, 2.6f, 1.7f), f.P(w * 4 + .3f, 3, .3f), C(206, 190, 150)); pt.Panel(f.P(w * 4 + .3f, 2.4f, 1.7f), f.P(w * 4 + .3f, 2.6f, 1.7f), f.P(W - .4f, 2.6f, 1.7f), f.P(W - .4f, 2.4f, 1.7f), C(190, 172, 130));
            d.Put(Prop.Bin, W3(f.P(w * 1.2f, .42f, .5f)), Yaw(f.nrm)); d.Put(Prop.Tanks, W3(f.P(W - 5, H, -5)), 30); d.Put(Prop.Tanks, W3(f.P(9, H, -6)), 80);
        }

        /// Axis Bank, Suchitra branch, above a basement gym, with Rajasthan Dhaba over it.
        void Axis(Building b)
        {
            const float H = 13.4f; int e = Landmarks[b.id].front; var gold = C(208, 164, 34); Shell(b, H, 4, C(214, 206, 188), e); var f = Edge(b, e); float W = f.W; var con = d.Far(Mat.Paint); var pt = d.Far(Mat.Paint); var met = d.Near(Mat.Metal); var white = C(226, 224, 220); var steel = C(182, 184, 186); var wine = C(128, 26, 70); const float T = 2.1f, D = 2.2f;
            // half-sunk shops under the terrace
            Bar(con, f, 0, W, 0, T, -.4f, 0, white); d.Far(Mat.Shutter).Panel(f.P(W * .14f, 0, .03f), f.P(W * .14f, T - .2f, .03f), f.P(W * .42f, T - .2f, .03f), f.P(W * .42f, 0, .03f), C(222, 150, 40)); Bar(pt, f, W * .47f, W * .83f, 0, T - .35f, -.1f, .03f, C(24, 24, 26)); d.solid.Panel(f.P(0, 0, D), f.P(0, 3, D), f.P(W, 3, D), f.P(W, 0, D), White); Bar(con, f, W * .10f, W * .90f, T - .12f, T, 0, D, C(150, 148, 142)); Mark(f, W * .65f, T - .34f, D + .02f, 2.7f, 25, 6); foreach (float k in new[] { .10f, .445f, .87f }) Bar(con, f, W * k, W * k + .22f, 0, T - .12f, 0, D, white);
            // a flight of stairs on either side
            foreach (bool left in new[] { true, false }) { float s0 = left ? -.1f : W * .88f, s1 = left ? W * .12f : W + .1f; Bar(con, f, s0, s1, T - .12f, T, 0, .5f, C(120, 120, 116)); for (int i = 0; i < 10; i++) Bar(con, f, s0, s1, 0, T - (i + 1) * .19f, .5f + i * .28f, .78f + i * .28f, C(112, 112, 108)); foreach (float s in new[] { s0 + .03f, s1 - .07f }) { for (int i = 0; i < 4; i++) Bar(met, f, s, s + .04f, Mathf.Max(0, T - i * .62f), T + 1 - i * .62f, .5f + i * .92f, .54f + i * .92f, steel); for (int j = 0; j < 3; j++) { float y = T + 1 - j * .3f; Vector3 a = f.P(s, y, .5f), c = f.P(s, y - 1.86f, 3.28f), w = f.dir * .04f, h = Vector3.up * .04f; met.Panel(a, a + h, c + h, c, steel); met.Panel(c, c + h, a + h, a, steel); met.Panel(a + h, a + w + h, c + w + h, c + h, steel); } } }
            for (int j = 0; j < 4; j++) Bar(met, f, W * .12f, W * .88f, T + .25f + j * .25f, T + .28f + j * .25f, D - .06f, D - .02f, steel); for (float s = W * .12f; s <= W * .89f; s += W * .127f) Bar(met, f, s - .02f, s + .02f, T, T + 1.02f, D - .07f, D - .02f, steel);
            // bank front, boards
            Bar(con, f, 0, W, T, 5.2f, -.4f, .02f, white); Face(f, W * .2f, W * .5f, T, 4.7f, .05f, 4, 3, 1, C(80, 70, 70), .4f); Mark(f, W * .34f, T + .3f, .09f, 2.2f, 26, 1.5f); Mark(f, W * .73f, T + .1f, .09f, 3.7f, 26, 1.5f); Board(f, W * .5f, 5.15f, .55f, W + .6f, 23, 9); Board(f, W * .52f, 5.2f + (W + .6f) / 9 + .1f, .5f, W * .82f, 24, 6);
            // mustard wall with white-framed windows, wine-red strip
            float y0 = 5.2f; Face(f, 0, W, y0, H + .8f, .02f, -1, 1, 3, gold, .4f); Bar(con, f, 0, W * .06f, y0, H + .8f, 0, .14f, white); Bar(con, f, W * .95f, W, y0, H + .8f, 0, .14f, white); Bar(con, f, W * .06f, W * .2f, 9.8f, H + .8f, 0, .1f, white); Bar(pt, f, W * .09f, W * .155f, 10, H + .5f, .1f, .13f, wine);
            foreach (var (s0, s1, a0, a1) in new[] { (.24f, .5f, 10.6f, 13f), (.6f, .88f, 10.6f, 13f), (.22f, .5f, 8f, 9.3f), (.56f, .88f, 8f, 9.3f) }) { Bar(con, f, W * s0 - .14f, W * s1 + .14f, a0 - .14f, a1 + .14f, 0, .12f, white); Face(f, W * s0, W * s1, a0, a1, .14f, 4, 2, 1, C(120, 140, 146), .6f); }
            Bar(pt, f, W * .93f, W * .97f, 8.8f, 11, .1f, 1.1f, C(186, 60, 40));
        }

        /// The railed garden between the old highway arm and the slip road, and the teapot fountain at its tip.
        static readonly Vector2[] GardenPlot = { new Vector2(4.6f, -3.2f), new Vector2(10.6f, -4.2f), new Vector2(16.0f, 8), new Vector2(23.6f, 27), new Vector2(27.6f, 36), new Vector2(20.8f, 36.4f) };
        static readonly Vector2 Teapot = new Vector2(3.6f, -9.6f);
        void Garden(bool own)
        {
            var ring = new Vector2[8]; for (int i = 0; i < 8; i++) ring[i] = Teapot + new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4)) * 3.3f; foreach (var q in new[] { GardenPlot, ring }) { Vector2 lo = q[0], hi = q[0]; foreach (var v in q) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } Solid(q, Rect.MinMaxRect(lo.x - 2, lo.y - 2, hi.x + 2, hi.y + 2)); }
            if (!own) return; var con = d.Far(Mat.Paint); var met = d.Near(Mat.Metal); var wall = C(150, 142, 130); var iron = C(34, 30, 30); var g = GardenPlot; var soil = new List<Vector2>(); foreach (var q in g) soil.Add(new Vector2(q.x - O.x, q.y - O.z)); d.Far(Mat.Grass).Poly(soil, .72f, C(150, 130, 104));
            for (int i = 0; i < g.Length; i++)
            {
                var f = new Front(g[i], g[(i + 1) % g.Length], O); float W = f.W; Bar(con, f, 0, W, 0, .95f, -.24f, 0, wall); d.solid.Panel(f.P(0, 0, 0), f.P(0, 1.9f, 0), f.P(W, 1.9f, 0), f.P(W, 0, 0), White); foreach (float y in new[] { 1.05f, 1.45f, 1.85f }) Bar(met, f, 0, W, y, y + .045f, -.14f, -.1f, iron); int n = Mathf.Max(1, Mathf.RoundToInt(W / 1.7f));
                for (int k = 0; k <= n; k++) { float s = W * k / n; Bar(met, f, s - .035f, s + .035f, .95f, 1.95f, -.155f, -.085f, iron); if (k == n) break; float e = W * (k + 1) / n; foreach (var (y0, y1) in new[] { (1.06f, 1.46f), (1.46f, 1.06f) }) { Vector3 a = f.P(s, y0, -.1f), c = f.P(e, y1, -.1f), t = Vector3.up * .035f; met.Panel(a, a + t, c + t, c, iron); met.Panel(c - f.nrm * .02f, c + t - f.nrm * .02f, a + t - f.nrm * .02f, a - f.nrm * .02f, iron); } }
            }
            var r = new Rng(77); foreach (var (x, z, k) in new[] { (9.2f, .6f, .62f), (11.6f, 6.6f, .7f), (14.6f, 13.4f, .66f), (17.4f, 20.6f, .72f), (18.2f, 25.6f, .7f), (6.4f, -1.6f, .5f) }) d.Put(Prop.Rain, new Vector3(x, .7f, z), r.Range(0, 360), k); for (int i = 0; i < 26; i++) { float t = r.Next(); var c = Vector2.Lerp(new Vector2(7.8f, -1.6f), new Vector2(23.6f, 33.4f), t) + new Vector2(r.Range(-1.5f, 1.5f), r.Range(-.6f, .6f)); d.Put(r.Next() < .6f ? Prop.Shrub : Prop.Weed, new Vector3(c.x, .7f, c.y), r.Range(0, 360), r.Range(.6f, 1.1f)); }
            Pot(L(Teapot)); Wrapped(new Vector3(22.4f, .7f, 31.4f));
            // painted blocks and a banner rail close the end of the old arm
            var u = new Vector3(.417f, 0, .909f); var e2 = new Vector3(.909f, 0, -.417f); for (int i = 0; i < 6; i++) { var at = new Vector3(-5, 0, -2) - u * 6.6f + e2 * (i * 1.62f - 5.4f); con.Box(L(at), e2, u, 1.5f, .85f, .5f, i % 2 == 0 ? C(226, 168, 34) : C(40, 40, 42)); d.posts.Add((at, .7f, 1)); }
        }
        /// Turned shape about an axis: rings of radius r at height y along up.
        void Turn(MeshBuf m, Vector3 at, Vector3 up, Vector3 side, (float r, float y)[] q, int seg, Color32 col)
        {
            var fwd = Vector3.Cross(up, side); Vector3 At(int i, float a) => at + up * q[i].y + (side * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * q[i].r; int b = m.v.Count;
            for (int i = 0; i < q.Length; i++) { int p = Mathf.Max(0, i - 1), n = Mathf.Min(q.Length - 1, i + 1); float dr = q[n].r - q[p].r, dy = q[n].y - q[p].y; for (int k = 0; k <= seg; k++) { float a = k * Mathf.PI * 2 / seg; var o = side * Mathf.Cos(a) + fwd * Mathf.Sin(a); m.Add(At(i, a), (o * dy - up * dr).normalized, new Vector4(k * .3f, q[i].y), default, col); } }
            for (int i = 0; i + 1 < q.Length; i++) for (int k = 0; k < seg; k++) { int x = b + i * (seg + 1) + k, y = x + seg + 1; var nn = Vector3.Cross(m.v[y] - m.v[x], m.v[x + 1] - m.v[x]); bool ok = Vector3.Dot(nn, m.n[x] + m.n[y]) >= 0; if (ok) { m.t.Add(x); m.t.Add(y); m.t.Add(y + 1); m.t.Add(x); m.t.Add(y + 1); m.t.Add(x + 1); } else { m.t.Add(x); m.t.Add(y + 1); m.t.Add(y); m.t.Add(x); m.t.Add(x + 1); m.t.Add(y + 1); } }
        }
        void Pot(Vector3 c)
        {
            var con = d.Far(Mat.Paint); var tank = d.Far(Mat.Tank); var up = Vector3.up; var x = Vector3.right; var stone = C(150, 146, 138); var cream = C(236, 226, 200); var grey = C(96, 98, 100);
            Turn(con, c, up, x, new[] { (3.2f, 0f), (3.2f, .55f), (3.05f, .6f), (2.75f, .6f) }, 28, stone); Turn(con, c, up, x, new[] { (2.75f, .35f), (0f, .36f) }, 28, C(72, 84, 88)); Turn(con, c, up, x, new[] { (2f, .3f), (2f, 1f), (0f, 1.02f) }, 24, grey); Turn(con, c, up, x, new[] { (1.5f, 1f), (1.5f, 1.35f), (0f, 1.36f) }, 24, grey);
            Turn(tank, c, up, x, new[] { (.35f, 1.35f), (.6f, 1.4f), (1.35f, 1.7f), (1.42f, 1.78f), (.8f, 1.74f), (0f, 1.72f) }, 24, cream); Turn(tank, c, up, x, new[] { (.55f, 1.74f), (.78f, 1.95f), (.88f, 2.6f), (.92f, 2.64f), (.82f, 2.6f), (.7f, 2.2f), (0f, 2.15f) }, 24, cream);
            Turn(tank, c, up, x, new[] { (.16f, 2.1f), (.09f, 2.6f), (.07f, 4.72f) }, 10, C(206, 222, 228)); // the pouring water hides the pipe that carries the pot
            var tilt = Quaternion.Euler(0, 200, 0) * Quaternion.Euler(0, 0, 62); Vector3 pu = tilt * up, ps = tilt * x, pf = Vector3.Cross(pu, ps), pc = c + up * 5.0f + ps * .95f + Quaternion.Euler(0, 200, 0) * x * .99f; /* the spout ends right above the cup */
            Turn(tank, pc, pu, ps, new[] { (0f, -.86f), (.5f, -.84f), (.62f, -.76f), (.94f, -.35f), (1f, 0f), (.93f, .4f), (.7f, .72f), (.45f, .84f), (.45f, .9f), (.3f, 1.0f), (.1f, 1.06f), (.14f, 1.14f), (.1f, 1.24f), (0f, 1.27f) }, 24, cream);
            void Tube(Vector3[] q, float[] r, Color32 k) { for (int i = 0; i + 1 < q.Length; i++) { var a = q[i + 1] - q[i]; float l = a.magnitude; a /= l; var s = Vector3.Cross(a, pf).normalized; Turn(tank, q[i], a, s, new[] { (r[i], 0f), (r[i + 1], l + .02f) }, 10, k); } }
            Tube(new[] { pc + ps * -.8f + pu * -.2f, pc + ps * -1.2f + pu * .05f, pc + ps * -1.45f + pu * .5f, pc + ps * -1.7f + pu * .72f }, new[] { .3f, .2f, .14f, .12f }, cream); var h = new Vector3[9]; var hr = new float[9]; for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.8f, 1.8f, i / 8f); h[i] = pc + ps * (.72f + Mathf.Cos(a) * .78f) + pu * (Mathf.Sin(a) * .62f); hr[i] = .085f; } Tube(h, hr, cream);
            // painted roses and leaves
            var q2 = new Rng(5); for (int i = 0; i < 16; i++) { float a = q2.Range(0, 6.28f), y = q2.Range(-.35f, .35f), R = Mathf.Sqrt(Mathf.Max(0, 1 - y * y * .55f)) + .012f; var n = (ps * Mathf.Cos(a) + pf * Mathf.Sin(a)) ; var at = pc + n * R + pu * y; var s = Vector3.Cross(n, pu); float w = q2.Range(.09f, .17f); d.Near(Mat.Paint).Panel(at - s * w - pu * w * .8f, at - s * w + pu * w * .8f, at + s * w + pu * w * .8f, at + s * w - pu * w * .8f, i % 3 == 0 ? C(66, 122, 62) : i % 3 == 1 ? C(196, 62, 84) : C(214, 120, 130)); }
            d.posts.Add((c + O, 3.2f, 2));
        }
        Vector3 W3(Vector3 local) => local + O;
    }
}
