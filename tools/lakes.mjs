// Lakes that OpenStreetMap (ODbL) stores as relations, which tools/extract.mjs does not read: data/osm-extra/lakes.json -> areas of world.json. Run after tools/extract.mjs, as often as you like.
import fs from 'node:fs'; import { ORIGIN, KX, KZ } from './geo.mjs';
const F = 'Game/Assets/StreamingAssets/World/world.json', w = JSON.parse(fs.readFileSync(F)), r1 = v => Math.round(v * 10) / 10;
const area = p => { let s = 0; for (let i = 0; i < p.length; i++) { const a = p[i], b = p[(i + 1) % p.length]; s += a[0] * b[1] - b[0] * a[1]; } return s / 2; };
let n = 0; for (const e of JSON.parse(fs.readFileSync('data/osm-extra/lakes.json')).elements) {
  const left = e.members.filter(m => m.role !== 'inner').map(m => m.geometry.map(q => [(q.lon - ORIGIN.lon) * KX, (q.lat - ORIGIN.lat) * KZ])), same = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]) < .5;
  while (left.length) {
    let ring = left.shift(); while (!same(ring[0], ring.at(-1))) { const i = left.findIndex(p => same(p[0], ring.at(-1)) || same(p.at(-1), ring.at(-1))); if (i < 0) break; const [p] = left.splice(i, 1); ring = ring.concat((same(p[0], ring.at(-1)) ? p : p.reverse()).slice(1)); }
    if (!same(ring[0], ring.at(-1))) { console.log('open shore left out', e.id); continue; } ring.pop(); if (area(ring) < 0) ring.reverse();
    const pts = ring.flat().map(r1); if (w.areas.some(a => a.kind === 'water' && a.pts[0] === pts[0] && a.pts[1] === pts[1])) continue; w.areas.push({ kind: 'water', name: e.tags.name || '', pts }); n++; console.log(e.tags.name || e.id, Math.round(Math.abs(area(ring))), 'm2'); }
}
fs.writeFileSync(F, JSON.stringify(w)); console.log(n, 'lakes added');
