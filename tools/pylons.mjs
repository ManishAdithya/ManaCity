import fs from 'node:fs';const d=JSON.parse(fs.readFileSync(process.argv[2]));const KX=111320*Math.cos(17.4995*Math.PI/180);const N={};for(const e of d.elements)if(e.type=='node'&&e.lat){const o=N[e.id]||{};N[e.id]={x:Math.round((e.lon-78.4766)*KX),z:Math.round((e.lat-17.4995)*110650),t:o.t||e.tags?.power=='tower'}}
const out=[];for(const e of d.elements)if(e.type=='way'&&e.tags?.power=='line'){const kv=+(e.tags.voltage||0)/1000;if(!kv)continue;let run=[];const end=()=>{if(run.length>1)out.push([kv,run]);run=[]};for(const n of e.nodes){const p=N[n];if(!p)continue;if(!p.t){if(Math.abs(p.x)>6500||Math.abs(p.z)>7500)end();continue}if(run.length&&Math.hypot(p.x-run.at(-1).x,p.z-run.at(-1).z)>520)end();run.push(p)}end()}
const src=`// High-tension lines as mapped in OpenStreetMap (ODbL): every point is a tower. Written by tools/pylons.mjs.
using HR.Core;
using UnityEngine;

namespace HR.World
{
    sealed partial class TileBuilder
    {
        static readonly (int kv, float[] at)[] Lines = {
${out.map(([k,r])=>`            (${k}, new float[] { ${r.map(p=>p.x+', '+p.z).join(', ')} }),`).join('\n')}
        };

        /// Where a tower really stands: the mapped point, or the middle of the divider next to it when the point falls on the carriageway.
        Vector3 Stand(float[] at, int i, out float room)
        {
            int n = at.Length / 2; var p = new Vector2(at[i * 2], at[i * 2 + 1]); int j = i + 1 < n ? i + 1 : i - 1; var u = new Vector2(at[j * 2] - p.x, at[j * 2 + 1] - p.y).normalized; var s = new Vector2(-u.y, u.x); room = ix.RoadGap(p); if (room > 2.4f) return new Vector3(p.x, 0, p.y);
            foreach (int side in new[] { -1, 1 }) { float a0 = -1; for (float t = 0; t <= 18; t += .25f) { float g = ix.RoadGap(p + s * (t * side)); if (g > .1f && a0 < 0) a0 = t; else if (g < 0 && a0 >= 0) { var q = p + s * ((a0 + t - .25f) * .5f * side); room = ix.RoadGap(q); return new Vector3(q.x, 0, q.y); } } }
            var best = p; float top = -99; for (float t = -14; t <= 14; t += .5f) { var q = p + s * t; float g = ix.RoadGap(q), k = Mathf.Min(g, 2.2f) - Mathf.Abs(t) * .06f; if (k > top) { top = k; best = q; room = g; } } return new Vector3(best.x, 0, best.y);
        }

        /// Lattice towers and their wires. A tile builds the towers inside it and the span from each to the next.
        void Pylons()
        {
            foreach (var (kv, at) in Lines) for (int i = 0; i < at.Length / 2; i++)
                {
                    var p = Stand(at, i, out float room); var g = new Vector3(at[i * 2], 0, at[i * 2 + 1]); if (g.x < O.x || g.x >= O.x + 256 || g.z < O.z || g.z >= O.z + 256) continue; bool last = i + 1 == at.Length / 2; var q = last ? p : Stand(at, i + 1, out _); var b = i > 0 ? Stand(at, i - 1, out _) : p; var u = (q - b).normalized; float k = kv > 200 ? 1.3f : 1;
                    if (room > .75f) Lattice(p, u, k, Mathf.Clamp(room - .2f, .6f, 2.3f)); if (last) continue; var u2 = i + 2 < at.Length / 2 ? (Stand(at, i + 2, out _) - p).normalized : (q - p).normalized; Vector3 r0 = new Vector3(u.z, 0, -u.x), r1 = new Vector3(u2.z, 0, -u2.x); var m = d.Far(Mat.Cable); float span = Vector3.Distance(p, q), sag = span * .022f;
                    for (int w = 0; w < 7; w++)
                    {
                        float x = w == 6 ? 0 : (w % 2 == 0 ? -1 : 1) * Arm(w / 2) * k, y = w == 6 ? 28.6f * k : (17 + w / 2 * 3.9f) * k - 1.45f, t = w == 6 ? .014f : .022f; Vector3 was = default; for (int s = 0; s <= 14; s++) { float e = s / 14f; var c = L(Vector3.Lerp(p + r0 * x, q + r1 * x, e)) + Vector3.up * (y - sag * (w == 6 ? 2.6f : 4) * e * (1 - e)); if (s > 0) { var up = Vector3.up * t; var sd = r0 * t; m.Panel(was - up, was + up, c + up, c - up, Black); m.Panel(was - sd, was + sd, c + sd, c - sd, Black); } was = c; }
                    }
                }
        }
        static float Arm(int k) => k == 1 ? 4.3f : 3.7f;

        void Lattice(Vector3 at, Vector3 u, float k, float half)
        {
            var m = d.Far(Mat.Metal); var steel = C(128, 132, 134); var r = new Vector3(u.z, 0, -u.x); var x = L(at); float[] ys = { 0, 3.4f, 6.4f, 9.2f, 11.8f, 14.2f, 16.4f, 18.4f, 20.3f, 22.2f, 24.1f, 25.8f }; float Half(float y) => y < 16.4f ? Mathf.Lerp(half, .62f, y / 16.4f) : Mathf.Lerp(.62f, .42f, (y - 16.4f) / 9.4f); Vector3 P(int a, float y) { float h = Half(y) * (y < 1 ? 1 : k); return x + r * (a is 0 or 3 ? -h : h) + u * (a < 2 ? -h : h) + Vector3.up * y * k; }
            for (int i = 0; i + 1 < ys.Length; i++) for (int a = 0; a < 4; a++) { int c = (a + 1) % 4; Strut(m, P(a, ys[i]), P(a, ys[i + 1]), .13f, steel); Strut(m, P(a, ys[i]), P(c, ys[i + 1]), .065f, steel); Strut(m, P(c, ys[i]), P(a, ys[i + 1]), .065f, steel); if (i > 0) Strut(m, P(a, ys[i]), P(c, ys[i]), .06f, steel); }
            var top = x + Vector3.up * 28.6f * k; for (int a = 0; a < 4; a++) { Strut(m, P(a, 25.8f), top, .08f, steel); d.Far(Mat.Kerb).Box(P(a, 0) - Vector3.up * .05f, r, u, .42f, .4f, .42f, C(150, 146, 138)); }
            for (int j = 0; j < 3; j++) foreach (int s in new[] { -1, 1 }) { float y = (17 + j * 3.9f) * k; var tip = x + r * (Arm(j) * k * s) + Vector3.up * y; int a = s < 0 ? 0 : 1, c = s < 0 ? 3 : 2; float y0 = 17 + j * 3.9f; Strut(m, P(a, y0), tip, .08f, steel); Strut(m, P(c, y0), tip, .08f, steel); Strut(m, P(a, y0 + 1.5f), tip, .06f, steel); Strut(m, P(c, y0 + 1.5f), tip, .06f, steel); Strut(d.Far(Mat.Metal), tip, tip + Vector3.down * 1.4f, .16f, C(74, 60, 54)); }
            d.posts.Add((at, half * 1.15f, 8));
        }
    }
}
`;fs.writeFileSync('Game/Assets/HR/World/Pylons.cs',src);console.log(out.map(([k,r])=>k+':'+r.length).join(' '));
