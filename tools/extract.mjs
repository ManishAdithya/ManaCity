// Converts cached OpenStreetMap extracts (data/osm/*.json) into game-space world data.
// Game space: metres, X east, Z north, origin at Suchitra Junction. Usage: node tools/extract.mjs
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { heights, hollow } from './geo.mjs';
const measured = heights(path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'));

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const OUT = path.join(ROOT, 'Game/Assets/StreamingAssets/World');
const ORIGIN = { lat: 17.4995, lon: 78.4766 };
const TILE = 256;
const KX = 111320 * Math.cos((ORIGIN.lat * Math.PI) / 180);
const KZ = 110650;
const r1 = (v) => Math.round(v * 10) / 10;
const r2 = (v) => Math.round(v * 100) / 100;

// class -> [drawn width of a one-way carriageway, drawn width when two-way, lanes per direction, speed km/h]
const ROAD = {
  trunk: [10.5, 14, 3, 60], primary: [9, 13, 2, 50], secondary: [7.5, 11, 2, 45], tertiary: [6.5, 9, 1, 40],
  trunk_link: [6, 8, 1, 35], primary_link: [6, 8, 1, 35], secondary_link: [5.5, 7.5, 1, 30], tertiary_link: [5, 7, 1, 30],
  unclassified: [5.5, 7, 1, 30], residential: [4.5, 6, 1, 25], living_street: [4, 5, 1, 20], service: [3.5, 4.5, 1, 15],
};
const PRIVATE = new Set(['private', 'no', 'military']);

const els = new Map();
for (const f of fs.readdirSync(path.join(ROOT, 'data/osm')).filter((f) => f.endsWith('.json')))
  for (const e of JSON.parse(fs.readFileSync(path.join(ROOT, 'data/osm', f), 'utf8')).elements) {
    const k = e.type + e.id, old = els.get(k);
    if (!old || (e.tags && !old.tags)) els.set(k, e);
  }
const proj = (n) => [(n.lon - ORIGIN.lon) * KX, (n.lat - ORIGIN.lat) * KZ];
const nodePos = (id) => { const n = els.get('node' + id); return n && proj(n); };
const ways = [...els.values()].filter((e) => e.type === 'way' && e.tags && e.nodes);

// ---------- road graph: split ways wherever they share a node ----------
// the drop-off lane before the glass block at Suchitra: the block itself reaches out to it, as street photos and measured heights show
const inYard = (w) => w.tags.highway === 'service' && w.nodes.every((n) => { const p = nodePos(n); return p && p[0] > 30 && p[0] < 68 && p[1] > 112 && p[1] < 182; });
const roadWays = ways.filter((w) => ROAD[w.tags.highway] && w.tags.area !== 'yes' && !PRIVATE.has(w.tags.access) && !inYard(w));
const use = new Map();
for (const w of roadWays) w.nodes.forEach((n, i) => use.set(n, (use.get(n) || 0) + (i === 0 || i === w.nodes.length - 1 ? 2 : 1)));
const nodes = [], nodeIndex = new Map(), edges = [];
const nodeOf = (id) => {
  if (!nodeIndex.has(id)) {
    const p = nodePos(id), t = els.get('node' + id).tags || {};
    nodeIndex.set(id, nodes.length);
    nodes.push({ x: r2(p[0]), z: r2(p[1]), signal: t.highway === 'traffic_signals' });
  }
  return nodeIndex.get(id);
};
for (const w of roadWays) {
  const t = w.tags, c = ROAD[t.highway];
  let ids = w.nodes.filter((id) => els.has('node' + id));
  if (t.oneway === '-1') ids = ids.reverse();
  const oneway = ['yes', '1', '-1', 'true'].includes(t.oneway) || t.junction === 'roundabout';
  const tagged = parseInt(t.lanes) || 0;
  let start = 0;
  for (let i = 1; i < ids.length; i++) {
    if (use.get(ids[i]) < 2 && i !== ids.length - 1) continue;
    const pts = ids.slice(start, i + 1).map(nodePos);
    let len = 0;
    for (let k = 1; k < pts.length; k++) len += Math.hypot(pts[k][0] - pts[k - 1][0], pts[k][1] - pts[k - 1][1]);
    if (len > 0.5)
      edges.push({
        a: nodeOf(ids[start]), b: nodeOf(ids[i]), cls: t.highway, name: t['name:en'] || t.name || '', oneway,
        lanes: tagged ? Math.max(1, oneway ? tagged : Math.round(tagged / 2)) : c[2], width: oneway ? c[0] : c[1], speed: c[3],
        bridge: !!t.bridge && t.bridge !== 'no', layer: parseInt(t.layer) || 0, length: r1(len), pts: pts.flat().map(r2), _p: pts,
      });
    start = i;
  }
}

// ---------- no dead ends for one-way traffic, no roads cut off from the rest ----------
// The extract stops at its border and private gates are left out, so some carriageways lead nowhere. Short estimated links close those gaps.
const joined = { turns: 0, links: 0, twoWay: 0, stillCutOff: 0, metresCutOff: 0 };
function link(a, b, cls) {
  const A = nodes[a], B = nodes[b], len = Math.hypot(A.x - B.x, A.z - B.z), c = ROAD[cls], p = [[A.x, A.z], [B.x, B.z]];
  edges.push({ a, b, cls, name: '', oneway: false, lanes: 1, width: c[1], speed: c[3], bridge: false, layer: 0, length: r1(len), pts: p.flat().map(r2), _p: p });
}
function reach() { // which nodes the ride can get to and come back from
  const out = nodes.map(() => []), inn = nodes.map(() => []); for (const e of edges) { out[e.a].push(e.b); inn[e.b].push(e.a); if (!e.oneway) { out[e.b].push(e.a); inn[e.a].push(e.b); } }
  const walk = (g) => { const seen = new Uint8Array(nodes.length), q = [hub]; seen[hub] = 1; while (q.length) for (const m of g[q.pop()]) if (!seen[m]) { seen[m] = 1; q.push(m); } return seen; };
  return { F: walk(out), B: walk(inn), out, inn };
}
const hub = nodes.reduce((b, n, i) => (Math.hypot(n.x, n.z) < Math.hypot(nodes[b].x, nodes[b].z) && edges.some((e) => e.a === i && e.cls === 'trunk') ? i : b), 0);
const gap = (i, j) => Math.hypot(nodes[i].x - nodes[j].x, nodes[i].z - nodes[j].z);
{
  let g = reach(); const sinks = [], springs = [];
  for (let i = 0; i < nodes.length; i++) { if (g.inn[i].length && !g.out[i].length) sinks.push(i); if (g.out[i].length && !g.inn[i].length) springs.push(i); }
  // the northern highway ends at the border on one side only: its other half runs on alone for a kilometre, so it now starts opposite the end
  for (const i of sinks) { const into = edges.find((e) => e.b === i); if (into.cls !== 'trunk' || springs.some((j) => gap(i, j) < 75)) continue; let best = null;
    for (const e of edges) if (e.cls === 'trunk' && e.oneway && springs.includes(e.a)) for (let k = 1; k < e._p.length; k++) { const [u, v] = [e._p[k - 1], e._p[k]], dx = v[0] - u[0], dz = v[1] - u[1], t = Math.max(0, Math.min(1, ((nodes[i].x - u[0]) * dx + (nodes[i].z - u[1]) * dz) / (dx * dx + dz * dz || 1e-9))), q = [u[0] + dx * t, u[1] + dz * t], d = Math.hypot(q[0] - nodes[i].x, q[1] - nodes[i].z); if (d < 40 && (!best || d < best.d)) best = { d, e, k, q }; }
    if (!best) continue; const { e, k, q } = best; e._p = [q, ...e._p.slice(k)]; e.pts = e._p.flat().map(r2); e.length = r1(e._p.slice(1).reduce((n, v, j) => n + Math.hypot(v[0] - e._p[j][0], v[1] - e._p[j][1]), 0)); Object.assign(nodes[e.a], { x: r2(q[0]), z: r2(q[1]) }); joined.shortened = (joined.shortened || 0) + 1; }
  for (const i of sinks) { let b = -1; for (const j of springs) if (gap(i, j) < 75 && (b < 0 || gap(i, j) < gap(i, b))) b = j; if (b >= 0) { const e = edges.find((q) => q.b === i); link(i, b, ROAD[e.cls][3] >= 40 ? 'tertiary' : 'residential'); joined.turns++; } }
  for (let round = 0; round < 12; round++) { // the rest of the one-way traps are small lanes or lone halves of a pair: open them both ways
    g = reach(); let n = 0; for (const e of edges) if (e.oneway && g.F[e.a] !== g.F[e.b] | g.B[e.a] !== g.B[e.b]) { e.oneway = false; n++; } joined.twoWay += n; if (!n) break;
  }
  const comp = new Int32Array(nodes.length).fill(-1), und = nodes.map(() => []); for (const e of edges) { und[e.a].push(e.b); und[e.b].push(e.a); } const parts = [];
  const cells = new Map(), C = 45, key = (n) => Math.floor(n.x / C) + ',' + Math.floor(n.z / C); nodes.forEach((n, i) => { const k = key(n); if (!cells.has(k)) cells.set(k, []); cells.get(k).push(i); });
  for (let i = 0; i < nodes.length; i++) if (comp[i] < 0) { const q = [i], all = []; comp[i] = parts.length; while (q.length) { const k = q.pop(); all.push(k); for (const m of und[k]) if (comp[m] < 0) { comp[m] = parts.length; q.push(m); } } parts.push(all); }
  const root = parts.map((_, i) => i), find = (i) => (root[i] === i ? i : (root[i] = find(root[i])));
  for (let round = 0; round < 6; round++) parts.forEach((all, ci) => {
    if (find(ci) === find(comp[hub])) return; let best = null; for (const i of all) { const cx = Math.floor(nodes[i].x / C), cz = Math.floor(nodes[i].z / C); for (let x = -1; x <= 1; x++) for (let z = -1; z <= 1; z++) for (const j of cells.get(cx + x + ',' + (cz + z)) || []) if (find(comp[j]) !== find(ci)) { const d = gap(i, j); if (d < C && (!best || d < best[0])) best = [d, i, j]; } }
    if (best) { link(best[1], best[2], 'service'); root[find(ci)] = find(comp[best[2]]); joined.links++; }
  });
  g = reach(); for (const e of edges) if (!g.F[e.a] || !g.B[e.b]) { joined.stillCutOff++; joined.metresCutOff += Math.round(e.length); }
  console.log('road network', joined);
}

// ---------- room for the divider ----------
// The two halves of a main road are drawn close together in the map, often closer than two carriageways are wide. They move apart until a divider fits between them.
// Stretches that have no divider in reality stay as they are.
// Flyover works on the highway, from street photos of 2024 and 2026: each half keeps about 8.4 m and a strip of bare earth with piers lies between them.
const WORKS = [{ z0: -1560, z1: -205, gap: 9.5 }, { z0: 45, z1: 440, gap: 8.5 }];
const workGap = (e, p) => { if (e.cls !== 'trunk' || p[0] > 2600) return 0; let g = 0; for (const w of WORKS) { const t = Math.max(0, Math.min(1, (p[1] - w.z0) / 70, (w.z1 - p[1]) / 70)); g = Math.max(g, w.gap * t * t * (3 - 2 * t)); } return g; };
const UNDIVIDED = [{ name: 'Karimnagar highway, north Alwal', x: 4767, z: 2051, r: 1100 }];
// Places without shops along the road: college grounds and long compound walls.
const QUIET = [{ name: 'Loyola Academy', x: 843, z: 395, r: 175 }, { name: 'Compound walls, north Alwal', x: 4767, z: 2051, r: 230 }];
const within = (list, x, z) => list.some((q) => Math.hypot(q.x - x, q.z - z) < q.r);
{
  const half = (e) => e.oneway && e.speed >= 45 && !e.bridge, C = 40, cells = new Map(), DIV = 0.9;
  edges.forEach((e, i) => { if (e.speed < 25) return; for (let k = 1; k < e._p.length; k++) { const [a, b] = [e._p[k - 1], e._p[k]], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 20) || 1, seen = new Set(); for (let q = 0; q <= n; q++) { const c = Math.floor((a[0] + ((b[0] - a[0]) * q) / n) / C) + ',' + Math.floor((a[1] + ((b[1] - a[1]) * q) / n) / C); if (!seen.has(c)) { seen.add(c); if (!cells.has(c)) cells.set(c, []); cells.get(c).push([i, a, b]); } } } });
  // nearest road on one side: sign 1 right, -1 left
  const beside = (p, d, self, sign, ok) => { let best = null; const cx = Math.floor(p[0] / C), cz = Math.floor(p[1] / C); for (let x = -1; x <= 1; x++) for (let z = -1; z <= 1; z++) for (const [i, a, b] of cells.get(cx + x + ',' + (cz + z)) || []) { if (i === self) continue; const e = edges[i], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1e-9, v = [(b[0] - a[0]) / l, (b[1] - a[1]) / l], along = v[0] * d[0] + v[1] * d[1]; if (!ok(e, along)) continue; const t = (p[0] - a[0]) * v[0] + (p[1] - a[1]) * v[1]; if (t < -1 || t > l + 1) continue; const q = [a[0] + v[0] * t - p[0], a[1] + v[1] * t - p[1]], off = (q[0] * d[1] - q[1] * d[0]) * sign; if (off > 0.3 && off < 26 && (!best || off < best.off)) best = { off, e }; } return best; };
  const plans = [], at = nodes.map(() => []); let moved = 0, most = 0, short = 0;
  for (const e of edges) if (e.oneway && half(e)) { const m = e._p[Math.floor(e._p.length / 2)], q = e._p.length > 2 ? m : [(e._p[0][0] + e._p[1][0]) / 2, (e._p[0][1] + e._p[1][1]) / 2]; if (workGap(e, q) > 4) e.width = Math.min(e.width, 8.4); }
  edges.forEach((e, i) => { if (!half(e)) return; const P = [e._p[0]]; for (let k = 1; k < e._p.length; k++) { const [a, b] = [e._p[k - 1], e._p[k]], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 14) || 1; for (let q = 1; q <= n; q++) P.push([a[0] + ((b[0] - a[0]) * q) / n, a[1] + ((b[1] - a[1]) * q) / n]); }
    const D = P.map((_, k) => { const a = P[Math.max(0, k - 1)], b = P[Math.min(P.length - 1, k + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1e-9; return [(b[0] - a[0]) / l, (b[1] - a[1]) / l]; });
    let push = P.map((p, k) => { if (within(UNDIVIDED, ...p)) return 0; const o = beside(p, D[k], i, 1, (q, al) => half(q) && al < -0.85); if (!o) return null; const wide = workGap(e, p), lack = (e.width + o.e.width) / 2 + Math.max(DIV, wide) - o.off; if (lack <= 0) return 0; const l = beside(p, D[k], i, -1, (q, al) => Math.abs(al) > 0.85), room = l ? Math.max(0, l.off - (e.width + l.e.width) / 2 - 0.9) : 9, u = Math.max(0, Math.min(1, (o.off - 2) / 4)); return Math.min(lack / 2, wide > DIV ? 6.5 : 2.6, room) * u * u * (3 - 2 * u); });
    push = push.map((v, k) => v ?? push.slice(0, k).reverse().find((q) => q != null) ?? push.find((q) => q != null) ?? 0); for (let n = 0; n < 3; n++) push = push.map((v, k) => (push[Math.max(0, k - 1)] + v * 2 + push[Math.min(push.length - 1, k + 1)]) / 4);
    if (Math.max(...push) < 0.05) { at[e.a].push([0, 0]); at[e.b].push([0, 0]); return; } const V = push.map((v, k) => [-D[k][1] * v, D[k][0] * v]); at[e.a].push(V[0]); at[e.b].push(V.at(-1)); plans.push({ e, P, V }); });
  const go = at.map((l) => (l.length ? [l.reduce((s, v) => s + v[0], 0) / l.length, l.reduce((s, v) => s + v[1], 0) / l.length] : [0, 0]));
  for (const { e, P, V } of plans) { const A = go[e.a], B = go[e.b], n = P.length - 1; e._p = P.map((p, k) => { const wa = Math.max(0, 1 - k / 4), wb = Math.max(0, 1 - (n - k) / 4); const v = [0, 1].map((c) => V[k][c] + (A[c] - V[0][c]) * wa * (n > 0 ? 1 : 0) + (B[c] - V[n][c]) * wb); most = Math.max(most, Math.hypot(...v)); return [p[0] + v[0], p[1] + v[1]]; }); e._p[0] = [nodes[e.a].x + A[0], nodes[e.a].z + A[1]]; e._p[n] = [nodes[e.b].x + B[0], nodes[e.b].z + B[1]]; e._moved = true; moved += e.length; }
  for (const e of edges) { if (!e._moved) { const A = go[e.a], B = go[e.b]; if (!A[0] && !A[1] && !B[0] && !B[1]) continue; e._p = e._p.map((p) => [...p]); const n = e._p.length - 1; e._p[0] = [e._p[0][0] + A[0], e._p[0][1] + A[1]]; e._p[n] = [e._p[n][0] + B[0], e._p[n][1] + B[1]]; short++; } delete e._moved; e.pts = e._p.flat().map(r2); e.length = r1(e._p.slice(1).reduce((s, v, j) => s + Math.hypot(v[0] - e._p[j][0], v[1] - e._p[j][1]), 0)); }
  nodes.forEach((n, i) => { n.x = r2(n.x + go[i][0]); n.z = r2(n.z + go[i][1]); }); console.log('halves moved apart', { km: r1(moved / 1000), most: r1(most), sideRoadsFollowed: short });
}
// ---------- spatial index of road segments ----------
const CELL = 32, grid = new Map();
const cell = (x, z) => Math.floor(x / CELL) + ',' + Math.floor(z / CELL);
edges.forEach((e, ei) => {
  for (let k = 1; k < e._p.length; k++) {
    const [a, b] = [e._p[k - 1], e._p[k]], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / (CELL / 2)) || 1, seen = new Set();
    for (let s = 0; s <= n; s++) {
      const key = cell(a[0] + ((b[0] - a[0]) * s) / n, a[1] + ((b[1] - a[1]) * s) / n);
      if (!seen.has(key)) { seen.add(key); if (!grid.has(key)) grid.set(key, []); grid.get(key).push([ei, a, b]); }
    }
  }
});
const segDist = (p, a, b) => {
  const dx = b[0] - a[0], dz = b[1] - a[1], l = dx * dx + dz * dz || 1e-9;
  const t = Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / l));
  return Math.hypot(p[0] - a[0] - dx * t, p[1] - a[1] - dz * t);
};
function nearRoads(p, rings = 2) {
  const cx = Math.floor(p[0] / CELL), cz = Math.floor(p[1] / CELL), best = new Map();
  for (let i = -rings; i <= rings; i++) for (let j = -rings; j <= rings; j++)
    for (const [ei, a, b] of grid.get(cx + i + ',' + (cz + j)) || []) {
      const d = segDist(p, a, b);
      if (d < (best.get(ei) ?? 1e9)) best.set(ei, d);
    }
  return best;
}

// ---------- buildings ----------
const hash = (n) => { if (typeof n === 'string') { let q = 2166136261; for (const c of n) q = Math.imul(q ^ c.charCodeAt(0), 16777619); n = q; } let h = n >>> 0; h = Math.imul(h ^ (h >>> 16), 0x45d9f3b); h = Math.imul(h ^ (h >>> 16), 0x45d9f3b); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
const area = (p) => { let s = 0; for (let i = 0; i < p.length; i++) { const a = p[i], b = p[(i + 1) % p.length]; s += a[0] * b[1] - b[0] * a[1]; } return s / 2; };
const buildings = [], outlines = [], hollowed = [];
function outline(id, tags, ids) {
  let p = ids.map(nodePos).filter(Boolean);
  if (p.length > 1 && Math.hypot(p[0][0] - p.at(-1)[0], p[0][1] - p.at(-1)[1]) < 0.05) p.pop();
  p = p.filter((q, i) => Math.hypot(q[0] - p[(i + 1) % p.length][0], q[1] - p[(i + 1) % p.length][1]) > 0.15);
  if (p.length < 3) return;
  let A = area(p);
  if (Math.abs(A) < 6) return;
  if (hollow(tags, p, measured)) { hollowed.push(Math.round(p[0][0]) + ',' + Math.round(p[0][1]) + ' ' + Math.round(Math.abs(A)) + ' m2'); return; }
  if (A < 0) p.reverse(); // counter-clockwise seen from above
  outlines.push({ id, tags, p });
}

// ---------- fit streets and houses ----------
// Roads and footprints are traced from different pictures, a few metres apart, so mapped houses often stand in the lane.
// First a lane narrows down to what its class needs, then the house gives way: it is moved back, or its corner is cut, whichever changes it less.
const MARGIN = (e) => (e.speed >= 60 ? 1.2 : e.speed >= 40 ? 0.9 : 0.45); // kerb and mirrors
const FLOOR = (e) => (e.speed >= 40 ? e.width * 0.75 : e.speed >= 30 ? 4.4 : e.speed >= 25 ? 3.8 : 3.4);
const ins = (p, g) => { let r = false; for (let i = 0, j = g.length - 1; i < g.length; j = i++) if (g[i][1] > p[1] !== g[j][1] > p[1] && p[0] < ((g[j][0] - g[i][0]) * (p[1] - g[i][1])) / (g[j][1] - g[i][1]) + g[i][0]) r = !r; return r; };
const crosses = (a, b, c, d) => { const o = (p, q, r) => (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0]); return o(a, b, c) > 0 !== o(a, b, d) > 0 && o(c, d, a) > 0 !== o(c, d, b) > 0; };
/// Distance between an outline and a road segment, and the direction that takes the outline away from it.
function apart(p, a, b) {
  let d = 1e9, away = null; const L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1e-9, dx = (b[0] - a[0]) / L, dz = (b[1] - a[1]) / L; let cx = 0, cz = 0; for (const q of p) { cx += q[0] / p.length; cz += q[1] / p.length; }
  const side = (cx - a[0]) * -dz + (cz - a[1]) * dx >= 0 ? 1 : -1, n = [-dz * side, dx * side];
  let over = ins([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], p) || ins(a, p) || ins(b, p);
  for (let i = 0; i < p.length; i++) {
    const u = p[i], v = p[(i + 1) % p.length]; if (crosses(a, b, u, v)) over = true;
    const t = Math.max(0, Math.min(L, (u[0] - a[0]) * dx + (u[1] - a[1]) * dz)), q = [u[0] - a[0] - dx * t, u[1] - a[1] - dz * t], h = Math.hypot(...q); if (h < d) { d = h; away = h > 0.05 ? [q[0] / h, q[1] / h] : n; }
    for (const e of [a, b]) { const l = Math.hypot(v[0] - u[0], v[1] - u[1]) || 1e-9, s = Math.max(0, Math.min(1, ((e[0] - u[0]) * (v[0] - u[0]) + (e[1] - u[1]) * (v[1] - u[1])) / (l * l))), w = [u[0] + (v[0] - u[0]) * s - e[0], u[1] + (v[1] - u[1]) * s - e[1]], k = Math.hypot(...w); if (k < d) { d = k; away = k > 0.05 ? [w[0] / k, w[1] / k] : n; } }
  }
  if (!over) return { d, away, n };
  let deep = 0; for (const u of p) { const along = (u[0] - a[0]) * dx + (u[1] - a[1]) * dz; if (along > -1 && along < L + 1) deep = Math.min(deep, (u[0] - a[0]) * n[0] + (u[1] - a[1]) * n[1]); }
  return { d: Math.min(deep, -0.05), away: n, n };
}
/// Road segments within reach of an outline.
function around(p) {
  const out = new Map(); let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9; for (const q of p) { x0 = Math.min(x0, q[0]); z0 = Math.min(z0, q[1]); x1 = Math.max(x1, q[0]); z1 = Math.max(z1, q[1]); }
  for (let i = Math.floor((x0 - 12) / CELL); i <= Math.floor((x1 + 12) / CELL); i++) for (let j = Math.floor((z0 - 12) / CELL); j <= Math.floor((z1 + 12) / CELL); j++)
    for (const s of grid.get(i + ',' + j) || []) if (Math.max(s[1][0], s[2][0]) > x0 - 12 && Math.min(s[1][0], s[2][0]) < x1 + 12 && Math.max(s[1][1], s[2][1]) > z0 - 12 && Math.min(s[1][1], s[2][1]) < z1 + 12) out.set(s[0] + '|' + s[1], s);
  return [...out.values()];
}
const need = (e) => e.width / 2 + MARGIN(e);
const fitted = { asMapped: 0, moved: 0, cut: 0, dropped: 0, shift: 0 };
function clipTo(p, a, n, off) { // keep the part of p beyond the line through a, off metres along n
  const g = (q) => (q[0] - a[0]) * n[0] + (q[1] - a[1]) * n[1] - off, r = [];
  for (let i = 0; i < p.length; i++) { const u = p[i], v = p[(i + 1) % p.length], x = g(u), y = g(v); if (x >= 0) r.push(u); if (x >= 0 !== y >= 0) { const t = x / (x - y); r.push([u[0] + (v[0] - u[0]) * t, u[1] + (v[1] - u[1]) * t]); } }
  return r.filter((q, i) => Math.hypot(q[0] - r[(i + 1) % r.length][0], q[1] - r[(i + 1) % r.length][1]) > 0.15);
}
const HOUSE = 24, homes = new Map(); // outlines by cell, to see who the neighbours are
const boxOf = (p) => [Math.min(...p.map((q) => q[0])), Math.min(...p.map((q) => q[1])), Math.max(...p.map((q) => q[0])), Math.max(...p.map((q) => q[1]))];
/// Share of p that lies inside other houses, from a grid of samples.
function crowded(p, self) {
  const [x0, z0, x1, z1] = boxOf(p), near = new Set(); for (let i = Math.floor(x0 / HOUSE); i <= Math.floor(x1 / HOUSE); i++) for (let j = Math.floor(z0 / HOUSE); j <= Math.floor(z1 / HOUSE); j++) for (const o of homes.get(i + ',' + j) || []) if (o !== self) near.add(o);
  let n = 0, hit = 0; for (let i = 0.5; i < 9; i++) for (let j = 0.5; j < 9; j++) { const q = [x0 + ((x1 - x0) * i) / 9, z0 + ((z1 - z0) * j) / 9]; if (!ins(q, p)) continue; n++; for (const o of near) if (o.p && ins(q, o.p)) { hit++; break; } } return n ? hit / n : 0;
}
function fit(o) {
  const segs = around(o.p), worst = (p) => { let w = null; for (const [ei, a, b] of segs) { const e = edges[ei], r = apart(p, a, b), lack = need(e) - r.d; if (lack > 0.02 && (!w || lack > w.lack)) w = { lack, a, ...r, e }; } return w; };
  if (!worst(o.p)) { fitted.asMapped++; return; }
  const A = Math.abs(area(o.p)), before = crowded(o.p, o); let best = null;
  // a: step back, up to 4.5 m, as long as it does not end up inside a neighbour
  let p = o.p, dx = 0, dz = 0; for (let k = 0; k < 24; k++) { const w = worst(p); if (!w) { const d = Math.hypot(dx, dz), c = Math.max(0, crowded(p, o) - before); if (d <= 4.5 && c < 0.3) best = { p, cost: d * 0.04 + c * 1.6, how: 'moved', d }; break; } const s = Math.min(w.lack + 0.03, 3); dx += w.away[0] * s; dz += w.away[1] * s; if (Math.hypot(dx, dz) > 6) break; p = o.p.map((q) => [q[0] + dx, q[1] + dz]); }
  // b: cut the part that stands in the street
  p = o.p; for (let k = 0; k < 10 && p.length > 2; k++) { const w = worst(p); if (!w) { const left = Math.abs(area(p)) / A; if (left > 0.4 && left * A > 16) { const c = { p, cost: 1 - left, how: 'cut' }; if (!best || c.cost < best.cost) best = c; } break; }
    p = clipTo(p, w.a, w.n, need(w.e) + 0.04); }
  if (best) { o.p = best.p; fitted[best.how]++; if (best.d) fitted.shift += best.d; } else { o.p = null; fitted.dropped++; }
}

/// Height of the roof from the measured 2 m heights: high in the range, because the edges are blurred. 0 when nothing was measured.
function roofOf(p) {
  const [x0, z0, x1, z1] = boxOf(p), v = []; for (let x = x0 + 1; x < x1; x += 2) for (let z = z0 + 1; z < z1; z += 2) if (ins([x, z], p)) { const q = measured(x, z); if (q !== null) v.push(q); }
  if (!v.length) return 0; v.sort((a, b) => a - b); const t = v[Math.floor(v.length * 0.8)]; return t < 2 ? 0 : t;
}
function describe({ id, tags, p }) {
  let A = area(p); if (A < 0) { p.reverse(); A = -A; }
  // the wall that faces the most important nearby road becomes the frontage
  let front = 0, frontScore = 1e9, frontDist = 1e3, frontEdge = -1;
  for (let i = 0; i < p.length; i++) {
    const a = p[i], b = p[(i + 1) % p.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]);
    if (L < 2) continue;
    const nx = (b[1] - a[1]) / L, nz = -(b[0] - a[0]) / L;
    for (const [ei, d] of nearRoads([(a[0] + b[0]) / 2 + nx * 3, (a[1] + b[1]) / 2 + nz * 3], 1)) {
      const major = ROAD[edges[ei].cls][3] >= 40 ? 12 : 0, s = d - major - Math.min(L, 15) * 0.3;
      if (s < frontScore) { frontScore = s; front = i; frontDist = d; frontEdge = ei; }
    }
  }
  const cls = frontEdge >= 0 ? edges[frontEdge].cls : '';
  const main = frontEdge >= 0 && ROAD[cls][3] >= 40 && frontDist < 32;
  const u = hash(id), lv = parseFloat(tags['building:levels']), ht = parseFloat(tags.height) || (lv > 0 ? 0 : roofOf(p));
  let levels = lv, est = false;
  if (!(levels > 0)) {
    est = !(ht > 0);
    levels = ht > 0 ? Math.max(1, Math.round(ht / 3.2)) : A < 35 ? 1 : A < 90 ? 1 + Math.floor(u * 2.4) : main ? 2 + Math.floor(u * 3.6) : A < 260 ? 1 + Math.floor(u * 3.5) : A < 900 ? 3 + Math.floor(u * 3) : 2 + Math.floor(u * 3);
  }
  const kindTag = tags.building;
  const kind = /industrial|warehouse|hangar|factory/.test(kindTag) ? 'industrial' : /temple|mosque|church|shrine|religious/.test(kindTag) || tags.amenity === 'place_of_worship' ? 'worship'
    : tags.shop || /commercial|retail|office|hotel|mall/.test(kindTag) || (main && A > 40) ? 'commercial' : A > 700 && levels > 3 ? 'apartment' : 'house', quiet = within(QUIET, p[0][0], p[0][1]) && kind === 'commercial' && !tags.shop;
  const cx = p.reduce((s, q) => s + q[0], 0) / p.length, cz = p.reduce((s, q) => s + q[1], 0) / p.length;
  buildings.push({ id: String(id), kind: quiet ? (A > 420 ? 'campus' : 'house') : kind, name: tags.name || '', levels, height: r1(ht > 0 ? ht : levels * 3.15 + 0.4), estimated: est, front, frontDist: r1(Math.min(frontDist, 999)), main: main && !quiet, area: r1(A), x: r1(cx), z: r1(cz), pts: p.flat().map(r2) });
}
for (const e of els.values()) {
  if (!e.tags?.building || e.tags.building === 'no') continue;
  if (e.type === 'way') outline(e.id, e.tags, e.nodes);
  else if (e.type === 'relation') for (const m of e.members || []) { const w = m.role === 'outer' && els.get('way' + m.ref); if (w?.nodes && !w.tags?.building) outline(e.id * 7 + m.ref, e.tags, w.nodes); }
}
console.log('compounds mapped as buildings, left out', hollowed.length, hollowed.slice(0, 12).join(' | '));
for (const o of outlines) for (const [ei, a, b] of around(o.p)) { const e = edges[ei], d = apart(o.p, a, b).d; e._room = Math.min(e._room ?? 1e9, d); }
for (const e of edges) { const room = 2 * (e._room - MARGIN(e)); if (room < e.width) e.width = r1(Math.max(FLOOR(e), room)); delete e._room; }
// a lane is at least 2.6 m wide: two buses must be able to stand side by side, whatever the lane tag says
{ let n = 0; for (const e of edges) { const most = Math.max(1, Math.floor((e.oneway ? e.width : e.width / 2) / 2.6 + 0.05)); if (e.lanes > most) { e.lanes = most; n++; } } console.log('roads with fewer, wider lanes', n); }
// An extra lane that lasts only a few metres, because the houses on both sides of it left less room, forces buses to swing out and straight back in. Such stretches take the width of their neighbours.
{ const ends = new Map(); edges.forEach((e) => { for (const n of new Set([e.a, e.b])) { if (!ends.has(n)) ends.set(n, []); ends.get(n).push(e); } }); let n = 0;
  const out = (e, at) => { const p = e.a === at ? e._p : [...e._p].reverse(), l = Math.hypot(p[1][0] - p[0][0], p[1][1] - p[0][1]) || 1e-9; return [(p[1][0] - p[0][0]) / l, (p[1][1] - p[0][1]) / l]; };
  const onward = (e, at) => { const u = out(e, at); let best = null, s = -0.85; for (const o of ends.get(at)) { if (o === e || o.cls !== e.cls || o.oneway !== e.oneway || (e.oneway && (e.b === at) !== (o.a === at))) continue; const v = out(o, at), d = u[0] * v[0] + u[1] * v[1]; if (d < s) { s = d; best = o; } } return best; };
  for (const e of edges) { if (e.lanes < 2 || e.length > 60) continue; const run = [e]; let len = e.length; const rim = [];
    for (const start of [e.a, e.b]) { let cur = e, at = start; for (let k = 0; k < 12 && len < 60; k++) { const o = onward(cur, at); if (!o || run.includes(o)) { rim.push(null); break; } if (o.lanes !== e.lanes) { rim.push(o); break; } run.push(o); len += o.length; at = o.a === at ? o.b : o.a; cur = o; } }
    if (len >= 60 || rim.length < 2 || !rim[0] || !rim[1] || rim[0].lanes >= e.lanes || rim[1].lanes >= e.lanes) continue; const lanes = Math.max(rim[0].lanes, rim[1].lanes), width = Math.max(rim[0].width, rim[1].width); for (const o of run) { o.lanes = lanes; o.width = Math.min(o.width, width); n++; } }
  console.log('short extra lanes smoothed', n); }
const settle = () => { homes.clear(); for (const o of outlines) if (o.p) { const [x0, z0, x1, z1] = boxOf(o.p); for (let i = Math.floor(x0 / HOUSE); i <= Math.floor(x1 / HOUSE); i++) for (let j = Math.floor(z0 / HOUSE); j <= Math.floor(z1 / HOUSE); j++) { const k = i + ',' + j; if (!homes.has(k)) homes.set(k, []); homes.get(k).push(o); } } };
// The island with the golden statue in old Alwal stands between two short one-way arms.
for (const e of edges) if (e.name === 'towards alwal' && e.oneway && e.length < 25 && e._p.some((p) => Math.hypot(p[0] - 2967, p[1] - 748) < 12)) { e.width = 4.4; e.lanes = 1; }
// Buildings OpenStreetMap does not have (tools/footprints.mjs). They come after the streets have found their width, so a rough outline never narrows a road.
{ const f = path.join(ROOT, 'data/extra-buildings.json'); if (fs.existsSync(f)) JSON.parse(fs.readFileSync(f)).forEach((b) => { const x = b.p.reduce((s, q) => s + q[0], 0) / b.p.length, z = b.p.reduce((s, q) => s + q[1], 0) / b.p.length; if (within(QUIET, x, z)) return; outlines.push({ id: b.s + Math.round(x * 10) + '_' + Math.round(z * 10), tags: { building: 'yes' }, p: b.p.map((q) => [...q]), src: b.s }); }); else console.log('no data/extra-buildings.json: only OpenStreetMap buildings'); }
settle(); for (const o of outlines) fit(o); settle();
// Sharp corners: vehicles cut across them, so a house corner that reaches into a turn is shaved off. Same lane and turn shapes as the game (RoadMath, Audit).
{ const at = new Map(); edges.forEach((e, i) => { for (const n of new Set([e.a, e.b])) { if (!at.has(n)) at.set(n, []); at.get(n).push(i); } });
  const lens = new Map(), len = (e) => lens.get(e) ?? lens.set(e, e._p.slice(1).reduce((s, q, i) => s + Math.hypot(q[0] - e._p[i][0], q[1] - e._p[i][1]), 0)).get(e), unit = (a, b) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1e-9; return [(b[0] - a[0]) / l, (b[1] - a[1]) / l]; };
  const from = (e, n) => (e.a === n ? unit(e._p[0], e._p[1]) : unit(e._p.at(-1), e._p.at(-2))), angle = (u, v) => (Math.acos(Math.max(-1, Math.min(1, u[0] * v[0] + u[1] * v[1]))) * 180) / Math.PI;
  const trim = (i, n) => { const e = edges[i]; let t = 0; for (const j of at.get(n)) { if (j === i) continue; const o = edges[j], g = angle(from(e, n), from(o, n)); if (g > 150) continue; const r = (g * Math.PI) / 180, s = Math.max(0.35, Math.sin(r)); t = Math.max(t, o.width / 2 / s + (g < 90 ? ((e.width / 2) * Math.abs(Math.cos(r))) / s : 0)); } return Math.min(t, len(e) * 0.45, 18); };
  const pose = (e, n, d, out) => { const p = e.a === n ? e._p : [...e._p].reverse(); let k = 1; while (k < p.length - 1 && d > Math.hypot(p[k][0] - p[k - 1][0], p[k][1] - p[k - 1][1])) d -= Math.hypot(p[k][0] - p[k - 1][0], p[k][1] - p[k - 1][1]), k++; let u = unit(p[k - 1], p[k]); const c = [p[k - 1][0] + u[0] * d, p[k - 1][1] + u[1] * d]; if (!out) u = [-u[0], -u[1]]; const usable = e.oneway ? e.width : e.width / 2, off = -e.width / 2 + usable / e.lanes / 2; return [[c[0] + u[1] * off, c[1] - u[0] * off], u]; };
  const mix = (a, b, u) => [a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u]; let shaved = 0;
  for (const [n, list] of at) for (const f of list) for (const t of list) {
    if (f === t) continue; const a = edges[f], b = edges[t]; if ((a.oneway && a.b !== n) || (b.oneway && b.a !== n)) continue;
    const [p0, d0] = pose(a, n, trim(f, n), false), [p1, d1] = pose(b, n, trim(t, n), true), arc = Math.max(0.2, Math.hypot(p1[0] - p0[0], p1[1] - p0[1]) * 1.1) * 0.36, c0 = [p0[0] + d0[0] * arc, p0[1] + d0[1] * arc], c1 = [p1[0] - d1[0] * arc, p1[1] - d1[1] * arc];
    for (let k = 0; k <= 10; k++) { const u = k / 10, x = mix(p0, c0, u), y = mix(c0, c1, u), z = mix(c1, p1, u), q = mix(mix(x, y, u), mix(y, z, u), u);
      for (const o of homes.get(Math.floor(q[0] / HOUSE) + ',' + Math.floor(q[1] / HOUSE)) || []) { if (!o.p) continue; const r = apart(o.p, q, [q[0] + 0.01, q[1]]), hit = ins(q, o.p); if (!hit && r.d >= 0.95) continue;
        const cx = o.p.reduce((s, v) => s + v[0], 0) / o.p.length, cz = o.p.reduce((s, v) => s + v[1], 0) / o.p.length, w = hit ? unit(q, [cx, cz]) : r.away, cut = clipTo(o.p, q, w, 1); if (cut.length > 2 && Math.abs(area(cut)) > 16 && Math.abs(area(cut)) > 0.4 * Math.abs(area(o.p))) { o.p = cut; shaved++; } } } }
  console.log('house corners shaved at sharp turns', shaved); }
for (const o of outlines) if (o.p) describe(o);
console.log('houses fitted to streets', { ...fitted, shift: r1(fitted.shift / Math.max(1, fitted.moved)) + ' m on average' });

// ---------- areas, points ----------
const areas = [];
for (const w of ways) {
  const t = w.tags, kind = t.natural === 'water' || t.landuse === 'reservoir' ? 'water' : t.leisure === 'park' || t.leisure === 'garden' ? 'park' : t.leisure === 'pitch' || t.leisure === 'playground' ? 'pitch' : t.natural === 'wood' || t.landuse === 'forest' ? 'wood' : t.landuse === 'military' ? 'restricted' : '';
  if (!kind || w.nodes[0] !== w.nodes.at(-1)) continue;
  const p = w.nodes.slice(0, -1).map(nodePos).filter(Boolean);
  if (p.length > 2) { if (area(p) < 0) p.reverse(); areas.push({ kind, name: t.name || '', pts: p.flat().map(r1) }); }
}
// Every named public place gets a board. Homes and the names of people's houses are left out on purpose.
const places = [], tidy = (n) => n.replace(/\(.*?\)|\u200b/g, ' ').replace(/ward no.*$/i, '').replace(/\s+/g, ' ').replace(/[ ,;-]+$/, '').trim();
const SORT = [['fuel', /^fuel$/], ['worship', /^place_of_worship$/], ['health', /hospital|clinic|doctors|dentist|health_post|dispensary/i], ['pharmacy', /pharmacy|medical_supply/], ['bank', /^(bank|atm)$/], ['food', /restaurant|cafe|fast_food|bakery|ice_cream|bar|confectionery|food_court/], ['big', /cinema|theatre|mall|conference_centre|events_venue|marketplace|supermarket|department_store/], ['school', /school|college|library|prep_school|kindergarten/], ['public', /police|post_office|community_centre|fire_station|townhall|bus_station/], ['shop', /./]];
function place(e, t, p) {
  const sub = t.amenity || t.shop || (t.building && /commercial|retail|college|school|temple/.test(t.building) && t.name ? t.building : ''); if (!sub || sub === 'childcare' || /^(toilets|parking|bench|shelter|drinking_water|grave_yard|bicycle_parking|waste|telephone)/.test(sub)) return;
  const sort = /temple/.test(sub) ? 'worship' : SORT.find(([, r]) => r.test(sub))[0], name = tidy(t['name:en'] || t.name || ''); if (!name && sort !== 'fuel' && sort !== 'worship' || name.length > 60) return;
  const near = places.find((q) => Math.hypot(q.x - p[0], q.z - p[1]) < 45 && (q.name.toLowerCase() === name.toLowerCase() || !name && q.sort === sort)); if (near) return; // mapped twice
  places.push({ name, te: t['name:te'] || '', sort, faith: t.religion || (/church/i.test(name) ? 'christian' : /masjid|mosque|dargah|eidgah/i.test(name) ? 'muslim' : sort === 'worship' ? 'hindu' : ''), brand: t.brand || t.operator || '', x: r1(p[0]), z: r1(p[1]) });
}
const middle = (ids) => { const p = ids.map(nodePos).filter(Boolean); return p.length ? [p.reduce((q, v) => q + v[0], 0) / p.length, p.reduce((q, v) => q + v[1], 0) / p.length] : null; };
for (const e of els.values()) if (e.tags) { const p = e.type === 'node' ? proj(e) : e.nodes ? middle(e.nodes) : null; if (p) place(e, e.tags, p); }
places.sort((a, b) => a.x - b.x || a.z - b.z); places.forEach((p, i) => { p.cell = p.name ? i : -1; }); { let c = 0; for (const p of places) if (p.name) p.cell = c++; }
const rails = [];
for (const w of ways) if (/^(rail|light_rail)$/.test(w.tags.railway || '') && !['abandoned', 'razed'].includes(w.tags.service)) { const p = w.nodes.map(nodePos).filter(Boolean); if (p.length > 1) rails.push({ layer: parseInt(w.tags.layer) || 0, bridge: !!w.tags.bridge, wired: w.tags.electrified === 'contact_line', pts: p.flat().map(r2) }); }
const points = [];
for (const e of els.values()) if (e.type === 'node' && e.tags) {
  const t = e.tags, kind = t.place ? 'place' : t.shop ? 'shop' : t.amenity ? 'amenity' : t.natural === 'tree' ? 'tree' : t.highway === 'bus_stop' ? 'bus_stop' : '';
  if (kind) { const p = proj(e); points.push({ kind, sub: t.place || t.shop || t.amenity || '', name: t['name:en'] || t.name || '', x: r1(p[0]), z: r1(p[1]) }); }
}

// ---------- write ----------
for (const d of [OUT, path.join(OUT, 'tiles')]) if (fs.existsSync(d)) for (const f of fs.readdirSync(d)) if (f.endsWith('.json')) fs.rmSync(path.join(d, f)); // Unity's .meta files stay
fs.mkdirSync(path.join(OUT, 'tiles'), { recursive: true });
const tiles = new Map();
for (const b of buildings) { const k = Math.floor(b.x / TILE) + '_' + Math.floor(b.z / TILE); if (!tiles.has(k)) tiles.set(k, []); tiles.get(k).push(b); }
for (const [k, list] of tiles) fs.writeFileSync(path.join(OUT, 'tiles', k + '.json'), JSON.stringify({ buildings: list }));
edges.forEach((e) => delete e._p);
fs.writeFileSync(path.join(OUT, 'world.json'), JSON.stringify({ attribution: '© OpenStreetMap contributors, ODbL 1.0', originLat: ORIGIN.lat, originLon: ORIGIN.lon, tileSize: TILE, tiles: [...tiles.keys()], nodes, edges, areas, points, places, rails, quiet: QUIET }));
console.log({ nodes: nodes.length, edges: edges.length, buildings: buildings.length, estimatedHeights: buildings.filter((b) => b.estimated).length, tiles: tiles.size, areas: areas.length, points: points.length, places: places.length, boards: places.filter((p) => p.name).length, rails: rails.length });
