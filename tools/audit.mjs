// Checks the generated map: which roads have a building standing in a lane, and which roads cannot be reached. Usage: node tools/audit.mjs [list]
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const W = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../Game/Assets/StreamingAssets/World'), w = JSON.parse(fs.readFileSync(path.join(W, 'world.json'), 'utf8'));
const CELL = 24, grid = new Map(); let count = 0;
for (const t of w.tiles) for (const b of JSON.parse(fs.readFileSync(path.join(W, 'tiles', t + '.json'), 'utf8')).buildings) {
  const p = []; for (let i = 0; i < b.pts.length; i += 2) p.push([b.pts[i], b.pts[i + 1]]); b.p = p; count++;
  const xs = p.map((q) => q[0]), zs = p.map((q) => q[1]); b.x0 = Math.min(...xs) - 1; b.x1 = Math.max(...xs) + 1; b.z0 = Math.min(...zs) - 1; b.z1 = Math.max(...zs) + 1;
  for (let x = Math.floor((Math.min(...xs) - 2) / CELL); x <= Math.floor((Math.max(...xs) + 2) / CELL); x++) for (let z = Math.floor((Math.min(...zs) - 2) / CELL); z <= Math.floor((Math.max(...zs) + 2) / CELL); z++) { const k = x + ',' + z; if (!grid.has(k)) grid.set(k, []); grid.get(k).push(b); }
}
const seg = (p, a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], t = Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / (dx * dx + dz * dz || 1e-9))); return Math.hypot(p[0] - a[0] - dx * t, p[1] - a[1] - dz * t); };
const inside = (p, g) => { let r = false; for (let i = 0, j = g.length - 1; i < g.length; j = i++) if (g[i][1] > p[1] !== g[j][1] > p[1] && p[0] < ((g[j][0] - g[i][0]) * (p[1] - g[i][1])) / (g[j][1] - g[i][1]) + g[i][0]) r = !r; return r; };
const clear = (p) => { let d = 9, who; for (const b of grid.get(Math.floor(p[0] / CELL) + ',' + Math.floor(p[1] / CELL)) || []) { if (p[0] < b.x0 || p[0] > b.x1 || p[1] < b.z0 || p[1] > b.z1) continue; if (inside(p, b.p)) return [-1, b]; for (let i = 0; i < b.p.length; i++) { const q = seg(p, b.p[i], b.p[(i + 1) % b.p.length]); if (q < d) { d = q; who = b; } } } return [d, who]; };
const NEED = 0.95, by = {}; let bad = 0, metres = 0, total = 0; const list = [], houses = new Set();
w.edges.forEach((e, ei) => {
  const p = []; for (let i = 0; i < e.pts.length; i += 2) p.push([e.pts[i], e.pts[i + 1]]); const lanes = [];
  const use = e.oneway ? e.width : e.width / 2, lw = use / e.lanes; for (let l = 0; l < e.lanes; l++) { lanes.push(-e.width / 2 + lw * (l + 0.5)); if (!e.oneway) lanes.push(e.width / 2 - lw * (l + 0.5)); }
  let hit = 0, n = 0, first = null;
  for (let k = 1; k < p.length; k++) { const [a, b] = [p[k - 1], p[k]], L = Math.hypot(b[0] - a[0], b[1] - a[1]); if (L < 0.01) continue; const d = [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; for (let s = 0; s < L; s += 1) { n++; let blocked = 0; for (const o of lanes) { const q = [a[0] + d[0] * s + d[1] * o, a[1] + d[1] * s - d[0] * o], [c, who] = clear(q); if (c < NEED) { blocked++; if (who) houses.add(who.id); first ??= q; } } if (blocked) hit++; } }
  total += n; const c = (by[e.cls] ??= { roads: 0, blocked: 0, metres: 0 }); c.roads++; if (hit) { bad++; metres += hit; c.blocked++; c.metres += hit; list.push([hit, ei, e.cls, e.name, e.width, first.map(Math.round).join(',')]); }
});
console.log({ buildings: count, roads: w.edges.length, blockedRoads: bad, blockedMetres: metres, totalMetres: total, buildingsInTheWay: houses.size }); console.table(by);
// strongly connected part of the road graph: everything outside cannot be both reached and left
const out = w.nodes.map(() => []), inn = w.nodes.map(() => []); w.edges.forEach((e, i) => { out[e.a].push([e.b, i]); inn[e.b].push([e.a, i]); if (!e.oneway) { out[e.b].push([e.a, i]); inn[e.a].push([e.b, i]); } });
const walk = (g, s) => { const seen = new Uint8Array(w.nodes.length), q = [s]; seen[s] = 1; while (q.length) for (const [m] of g[q.pop()]) if (!seen[m]) { seen[m] = 1; q.push(m); } return seen; };
let s0 = 0, bd = 1e9; w.nodes.forEach((n, i) => { const d = Math.hypot(n.x, n.z); if (d < bd && w.edges.some((e) => (e.a === i) && e.cls === 'trunk')) { bd = d; s0 = i; } });
const F = walk(out, s0), B = walk(inn, s0); let noReach = 0, noLeave = 0, len = 0; w.edges.forEach((e) => { const r = F[e.a], l = B[e.b]; if (!r) noReach++; if (!l) noLeave++; if (!r || !l) len += e.length; });
console.log({ roadsNotReachable: noReach, roadsWithNoWayOut: noLeave, metres: Math.round(len), bridges: w.edges.filter((e) => e.bridge).length, layered: w.edges.filter((e) => e.layer !== 0).length });
if (process.argv[2]) console.log(list.sort((a, b) => b[0] - a[0]).slice(0, 40).map((x) => x.join(' ')).join('\n'));
