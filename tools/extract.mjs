// Converts cached OpenStreetMap extracts (data/osm/*.json) into game-space world data.
// Game space: metres, X east, Z north, origin at Suchitra Junction. Usage: node tools/extract.mjs
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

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
const roadWays = ways.filter((w) => ROAD[w.tags.highway] && w.tags.area !== 'yes' && !PRIVATE.has(w.tags.access));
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
const hash = (n) => { let h = n >>> 0; h = Math.imul(h ^ (h >>> 16), 0x45d9f3b); h = Math.imul(h ^ (h >>> 16), 0x45d9f3b); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
const area = (p) => { let s = 0; for (let i = 0; i < p.length; i++) { const a = p[i], b = p[(i + 1) % p.length]; s += a[0] * b[1] - b[0] * a[1]; } return s / 2; };
const clearance = new Float32Array(edges.length).fill(1e9);
const buildings = [];
function addBuilding(id, tags, ids) {
  let p = ids.map(nodePos).filter(Boolean);
  if (p.length > 1 && Math.hypot(p[0][0] - p.at(-1)[0], p[0][1] - p.at(-1)[1]) < 0.05) p.pop();
  p = p.filter((q, i) => Math.hypot(q[0] - p[(i + 1) % p.length][0], q[1] - p[(i + 1) % p.length][1]) > 0.15);
  if (p.length < 3) return;
  let A = area(p);
  if (Math.abs(A) < 6) return;
  if (A < 0) { p.reverse(); A = -A; } // counter-clockwise seen from above
  // the wall that faces the most important nearby road becomes the frontage
  let front = 0, frontScore = 1e9, frontDist = 1e3, frontEdge = -1;
  for (let i = 0; i < p.length; i++) {
    const a = p[i], b = p[(i + 1) % p.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]);
    for (const q of [a, [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]])
      for (const [ei, d] of nearRoads(q, 1)) clearance[ei] = Math.min(clearance[ei], d);
    if (L < 2) continue;
    const nx = (b[1] - a[1]) / L, nz = -(b[0] - a[0]) / L;
    for (const [ei, d] of nearRoads([(a[0] + b[0]) / 2 + nx * 3, (a[1] + b[1]) / 2 + nz * 3], 1)) {
      const major = ROAD[edges[ei].cls][3] >= 40 ? 12 : 0, s = d - major - Math.min(L, 15) * 0.3;
      if (s < frontScore) { frontScore = s; front = i; frontDist = d; frontEdge = ei; }
    }
  }
  const cls = frontEdge >= 0 ? edges[frontEdge].cls : '';
  const main = frontEdge >= 0 && ROAD[cls][3] >= 40 && frontDist < 32;
  const u = hash(id), lv = parseFloat(tags['building:levels']), ht = parseFloat(tags.height);
  let levels = lv, est = false;
  if (!(levels > 0)) {
    est = !(ht > 0);
    levels = ht > 0 ? Math.max(1, Math.round(ht / 3.2)) : A < 35 ? 1 : A < 90 ? 1 + Math.floor(u * 2.4) : main ? 2 + Math.floor(u * 3.6) : A < 260 ? 1 + Math.floor(u * 3.5) : A < 900 ? 3 + Math.floor(u * 3) : 2 + Math.floor(u * 3);
  }
  const kindTag = tags.building;
  const kind = /industrial|warehouse|hangar|factory/.test(kindTag) ? 'industrial' : /temple|mosque|church|shrine|religious/.test(kindTag) || tags.amenity === 'place_of_worship' ? 'worship'
    : tags.shop || /commercial|retail|office|hotel|mall/.test(kindTag) || (main && A > 40) ? 'commercial' : A > 700 && levels > 3 ? 'apartment' : 'house';
  const cx = p.reduce((s, q) => s + q[0], 0) / p.length, cz = p.reduce((s, q) => s + q[1], 0) / p.length;
  buildings.push({ id: String(id), kind, name: tags.name || '', levels, height: r1(ht > 0 ? ht : levels * 3.15 + 0.4), estimated: est, front, frontDist: r1(Math.min(frontDist, 999)), main, area: r1(A), x: r1(cx), z: r1(cz), pts: p.flat().map(r2) });
}
for (const e of els.values()) {
  if (!e.tags?.building || e.tags.building === 'no') continue;
  if (e.type === 'way') addBuilding(e.id, e.tags, e.nodes);
  else if (e.type === 'relation') for (const m of e.members || []) { const w = m.role === 'outer' && els.get('way' + m.ref); if (w?.nodes && !w.tags?.building) addBuilding(e.id * 7 + m.ref, e.tags, w.nodes); }
}
// narrow lanes that mapped houses squeeze, so footprints stay where they are mapped
edges.forEach((e, i) => { const minor = e.speed <= 30, fit = 2 * (clearance[i] - 0.4); if (fit < e.width) e.width = r1(Math.max(minor ? 3 : e.width * 0.75, fit)); });

// ---------- areas, points ----------
const areas = [];
for (const w of ways) {
  const t = w.tags, kind = t.natural === 'water' || t.landuse === 'reservoir' ? 'water' : t.leisure === 'park' || t.leisure === 'garden' ? 'park' : t.leisure === 'pitch' || t.leisure === 'playground' ? 'pitch' : t.natural === 'wood' || t.landuse === 'forest' ? 'wood' : t.landuse === 'military' ? 'restricted' : '';
  if (!kind || w.nodes[0] !== w.nodes.at(-1)) continue;
  const p = w.nodes.slice(0, -1).map(nodePos).filter(Boolean);
  if (p.length > 2) { if (area(p) < 0) p.reverse(); areas.push({ kind, name: t.name || '', pts: p.flat().map(r1) }); }
}
const points = [];
for (const e of els.values()) if (e.type === 'node' && e.tags) {
  const t = e.tags, kind = t.place ? 'place' : t.shop ? 'shop' : t.amenity ? 'amenity' : t.natural === 'tree' ? 'tree' : t.highway === 'bus_stop' ? 'bus_stop' : '';
  if (kind) { const p = proj(e); points.push({ kind, sub: t.place || t.shop || t.amenity || '', name: t['name:en'] || t.name || '', x: r1(p[0]), z: r1(p[1]) }); }
}

// ---------- write ----------
fs.rmSync(OUT, { recursive: true, force: true });
fs.mkdirSync(path.join(OUT, 'tiles'), { recursive: true });
const tiles = new Map();
for (const b of buildings) { const k = Math.floor(b.x / TILE) + '_' + Math.floor(b.z / TILE); if (!tiles.has(k)) tiles.set(k, []); tiles.get(k).push(b); }
for (const [k, list] of tiles) fs.writeFileSync(path.join(OUT, 'tiles', k + '.json'), JSON.stringify({ buildings: list }));
edges.forEach((e) => delete e._p);
fs.writeFileSync(path.join(OUT, 'world.json'), JSON.stringify({ attribution: '© OpenStreetMap contributors, ODbL 1.0', originLat: ORIGIN.lat, originLon: ORIGIN.lon, tileSize: TILE, tiles: [...tiles.keys()], nodes, edges, areas, points }));
console.log({ nodes: nodes.length, edges: edges.length, buildings: buildings.length, estimatedHeights: buildings.filter((b) => b.estimated).length, tiles: tiles.size, areas: areas.length, points: points.length });
