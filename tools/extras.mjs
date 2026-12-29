// Extra things from OpenStreetMap (ODbL) that belong to the finished road graph: turn restrictions, overhead water tanks, gates.
// data/osm-extra/*.json (tools/fetch-osm.sh) + world.json -> StreamingAssets/World/extras.json. Run after tools/extract.mjs.
import fs from 'node:fs'; import { ORIGIN, KX, KZ } from './geo.mjs';
const OUT = 'Game/Assets/StreamingAssets/World', w = JSON.parse(fs.readFileSync(`${OUT}/world.json`)), els = new Map();
for (const dir of ['data/osm', 'data/osm-extra']) for (const f of fs.readdirSync(dir)) if (f.endsWith('.json')) for (const e of JSON.parse(fs.readFileSync(`${dir}/${f}`)).elements) { const k = e.type + e.id, o = els.get(k); if (!o || (e.tags && !o.tags)) els.set(k, e); }
const P = id => { const n = els.get('node' + id); return n && [(n.lon - ORIGIN.lon) * KX, (n.lat - ORIGIN.lat) * KZ]; }, r1 = v => Math.round(v * 10) / 10;
const at = w.nodes.map(() => []); w.edges.forEach((e, i) => { at[e.a].push(i); at[e.b].push(i); });
const away = (e, n) => { const p = e.pts, a = e.a === n ? [p[0], p[1], p[2], p[3]] : [p.at(-2), p.at(-1), p.at(-4), p.at(-3)], l = Math.hypot(a[2] - a[0], a[3] - a[1]) || 1; return [(a[2] - a[0]) / l, (a[3] - a[1]) / l]; };
const bans = [], missed = []; for (const e of els.values()) if (e.type === 'relation' && e.tags?.type === 'restriction') {
  const kind = e.tags.restriction || '', via = e.members.find(m => m.role === 'via' && m.type === 'node'), F = e.members.find(m => m.role === 'from'), T = e.members.find(m => m.role === 'to'); if (!via || !F || !T || !P(via.ref)) { missed.push(e.id + ' ' + kind); continue; }
  const p = P(via.ref); let node = -1, bd = 25; w.nodes.forEach((n, i) => { const d = Math.hypot(n.x - p[0], n.z - p[1]); if (d < bd && at[i].length > 2) { bd = d; node = i; } });
  const pick = m => { const y = els.get('way' + m.ref); if (!y?.nodes || node < 0) return -1; let k = y.nodes.indexOf(via.ref); if (k < 0) return -1; const q = P(y.nodes[k + 1] ?? y.nodes[k - 1]); if (!q) return -1; const l = Math.hypot(q[0] - p[0], q[1] - p[1]) || 1, d = [(q[0] - p[0]) / l, (q[1] - p[1]) / l]; let b = -1, bs = .8; for (const i of at[node]) { const a = away(w.edges[i], node), s = a[0] * d[0] + a[1] * d[1]; if (s > bs) { bs = s; b = i; } } return b; };
  const from = pick(F), to = pick(T); if (from < 0 || to < 0 || from === to) { missed.push(e.id + ' ' + kind); continue; }
  if (kind.startsWith('no_')) bans.push({ from, node, to }); else if (kind.startsWith('only_')) for (const i of at[node]) if (i !== to && i !== from) bans.push({ from, node, to: i });
}
const towers = [], gates = []; for (const e of els.values()) if (e.tags?.man_made === 'water_tower') {
  const p = e.type === 'node' ? [P(e.id)] : (e.nodes || []).map(P).filter(Boolean); if (!p.length || !p[0]) continue; const x = p.reduce((s, q) => s + q[0], 0) / p.length, z = p.reduce((s, q) => s + q[1], 0) / p.length; if (towers.some(t => Math.hypot(t.x - x, t.z - z) < 6)) continue;
  const r = e.type === 'node' ? 4.5 : Math.max(2.5, Math.min(12, p.reduce((s, q) => s + Math.hypot(q[0] - x, q[1] - z), 0) / p.length)); towers.push({ x: r1(x), z: r1(z), r: r1(r) }); }
for (const e of els.values()) if (e.type === 'node' && /^(gate|lift_gate)$/.test(e.tags?.barrier || '')) { const p = P(e.id); gates.push({ kind: e.tags.barrier, sub: '', name: '', x: r1(p[0]), z: r1(p[1]) }); }
fs.writeFileSync(`${OUT}/extras.json`, JSON.stringify({ bans, towers, gates })); console.log({ bans: bans.length, missed, towers: towers.length, gates: gates.length });
