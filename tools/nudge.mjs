// Moves a few mapped roads that OpenStreetMap draws into the ramp of a flyover. Run once after tools/extract.mjs.
import fs from 'node:fs'; const F = 'Game/Assets/StreamingAssets/World/world.json', w = JSON.parse(fs.readFileSync(F)); if (w.nudged) { console.log('already done'); process.exit(); }
const E = (name, near) => { const found = w.edges.map((e, i) => [i, e]).filter(([, e]) => near.every(([x, z]) => { for (let k = 0; k < e.pts.length; k += 2) if (Math.hypot(e.pts[k] - x, e.pts[k + 1] - z) < 1) return true; return false; })); if (found.length != 1) throw `${name}: ${found.length} roads there`; return found[0][1]; };
const pairs = e => { const p = []; for (let k = 0; k < e.pts.length; k += 2) p.push([e.pts[k], e.pts[k + 1]]); return p; }, two = v => +v.toFixed(2), len = e => { let l = 0; for (let k = 2; k < e.pts.length; k += 2) l += Math.hypot(e.pts[k] - e.pts[k - 2], e.pts[k + 1] - e.pts[k - 1]); return Math.round(l * 10) / 10; };
const put = (e, p) => { e.pts = p.flat().map(two); e.length = len(e); };
const near = (p, e) => { let b = [1e9]; const q = pairs(e); for (let k = 1; k < q.length; k++) { const [ax, az] = q[k - 1], dx = q[k][0] - ax, dz = q[k][1] - az, t = Math.max(0, Math.min(1, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz))), c = [ax + dx * t, az + dz * t], d = Math.hypot(p[0] - c[0], p[1] - c[1]); if (d < b[0]) b = [d, c]; } return b; };
const fine = (p, step) => { const r = [p[0]]; for (let k = 1; k < p.length; k++) { const l = Math.hypot(p[k][0] - p[k - 1][0], p[k][1] - p[k - 1][1]), n = Math.max(1, Math.round(l / step)); for (let j = 1; j <= n; j++) r.push([p[k - 1][0] + (p[k][0] - p[k - 1][0]) * j / n, p[k - 1][1] + (p[k][1] - p[k - 1][1]) * j / n]); } return r; };
const off = (p, e, d) => { const [l, c] = near(p, e); return l >= d ? p : [c[0] + (p[0] - c[0]) / l * d, c[1] + (p[1] - c[1]) / l * d]; };
const tidy = p => p.filter((q, k) => { if (!k || k == p.length - 1) return true; const a = p[k - 1], b = p[k + 1], dx = b[0] - a[0], dz = b[1] - a[1]; return Math.abs((q[0] - a[0]) * dz - (q[1] - a[1]) * dx) / Math.hypot(dx, dz) > .004; });
{ // slip road north of the R K Puram flyover, in two pieces with a side road between them
  const fly = E('R K Puram', [[5298.68, -2543.04], [5925.84, -2228.67]]), a = E('slip 1', [[5688.41, -2359.95], [5870.51, -2251.74]]), b = E('slip 2', [[5870.51, -2251.74], [5942.54, -2215.67]]), s = E('side', [[5647.4, -2105.59], [5870.51, -2251.74]]), n = w.nodes[a.b], to = off([n.x, n.z], fly, 8.45).map(two);
  const ease = (q, r) => { const t = Math.max(0, Math.min(1, (q[0] - 5750) / 50)); return [q[0] + (r[0] - q[0]) * t, q[1] + (r[1] - q[1]) * t]; }; // further west the deck is up on piers
  for (const e of [a, b]) { const p = fine(pairs(e), 8); put(e, tidy(p.map((q, k) => e == a && !k || e == b && k == p.length - 1 ? q : ease(q, off(q, fly, 8.45))))); } n.x = to[0]; n.z = to[1]; a.pts.splice(-2, 2, ...to); b.pts.splice(0, 2, ...to); s.pts.splice(-2, 2, ...to); for (const e of [a, b, s]) e.length = len(e);
}
{ // Balanagar Road beside the foot of the Babu Jagjivan Ram flyover
  const fly = E('Jagjivan Ram', [[-3613.7, -3435.01], [-2554.71, -3937.52]]), e = E('Balanagar Road', [[-3644.37, -3423.37], [-3557.5, -3447.84]]), p = fine(pairs(e), 8); put(e, p.map((q, k) => { if (!k || k == p.length - 1) return q; const [d, c] = near(q, fly); return [q[0] + (q[0] - c[0]) / d * .55, q[1] + (q[1] - c[1]) / d * .55]; }));
}
{ // the road from Bharath Nagar station meets the highway at the foot of the first Moosapet carriageway instead of cutting through its ramp
  const e = E('station road', [[-5007.33, -3743.78], [-5005.29, -3683.36]]), foot = E('foot', [[-5020.57, -3688.64], [-5005.29, -3683.36]]); put(e, [pairs(e)[0], [-5025.2, -3703.8], [-5020.57, -3688.64]]); e.b = foot.a;
}
w.nudged = true; fs.writeFileSync(F, JSON.stringify(w)); console.log('done');
