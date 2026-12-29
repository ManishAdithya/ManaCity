// Turns the Copernicus GLO-30 surface model into the shape of the bare ground: data/refs/dem.tif -> StreamingAssets/World/relief.bytes
// The satellite sees roofs and tree tops. So: a low percentile in a small window after taking the general slope out, then smoothing. Heights are estimates, good to a few metres; small dips are lost.
// File: int32 columns, rows; float32 west, south, cell, base; then int16 centimetres above base, row by row from the south.
import fs from 'node:fs'; import zlib from 'node:zlib'; import { ORIGIN, KX, KZ } from './geo.mjs';
const CELL = 32, X0 = -8000, X1 = 8000, Z0 = -6400, Z1 = 9984;
function tif(file) {
  const b = fs.readFileSync(file), o = b.readUInt32LE(4), n = b.readUInt16LE(o), T = {};
  for (let i = 0; i < n; i++) { const p = o + 2 + i * 12, tag = b.readUInt16LE(p), ty = b.readUInt16LE(p + 2), c = b.readUInt32LE(p + 4), sz = { 3: 2, 4: 4, 12: 8 }[ty] || 1, at = c * sz > 4 ? b.readUInt32LE(p + 8) : p + 8; T[tag] = Array.from({ length: Math.min(c, 9999) }, (_, k) => ty === 3 ? b.readUInt16LE(at + k * 2) : ty === 4 ? b.readUInt32LE(at + k * 4) : ty === 12 ? b.readDoubleLE(at + k * 8) : b[at + k]); }
  const W = T[256][0], H = T[257][0], tw = T[322][0], th = T[323][0], across = Math.ceil(W / tw), out = new Float32Array(W * H);
  T[324].forEach((f, i) => { // tiles, deflate, floating point predictor
    const r = zlib.inflateSync(b.subarray(f, f + T[325][i])), tx = i % across * tw, ty = Math.floor(i / across) * th, t = Buffer.alloc(4);
    for (let y = 0; y < th && ty + y < H; y++) { const row = r.subarray(y * tw * 4, (y + 1) * tw * 4); for (let k = 1; k < row.length; k++) row[k] = (row[k] + row[k - 1]) & 255; for (let x = 0; x < tw && tx + x < W; x++) { t[3] = row[x]; t[2] = row[tw + x]; t[1] = row[2 * tw + x]; t[0] = row[3 * tw + x]; out[(ty + y) * W + tx + x] = t.readFloatLE(0); } }
  });
  return { W, H, out, lon: T[33922][3], lat: T[33922][4], step: T[33550][0] };
}
const d = tif('data/refs/dem.tif'), nx = (X1 - X0) / CELL + 1, nz = (Z1 - Z0) / CELL + 1, raw = new Float32Array(nx * nz);
for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const c = (ORIGIN.lon + (X0 + i * CELL) / KX - d.lon) / d.step - .5, r = (d.lat - ORIGIN.lat - (Z0 + j * CELL) / KZ) / d.step - .5, x = Math.floor(c), y = Math.floor(r), u = c - x, v = r - y, g = (a, b) => d.out[Math.max(0, Math.min(d.H - 1, y + b)) * d.W + Math.min(d.W - 1, x + a)]; raw[j * nx + i] = (g(0, 0) * (1 - u) + g(1, 0) * u) * (1 - v) + (g(0, 1) * (1 - u) + g(1, 1) * u) * v; }
const at = (a, i, j) => a[Math.max(0, Math.min(nz - 1, j)) * nx + Math.max(0, Math.min(nx - 1, i))];
function blur(a, sigma) { const R = Math.ceil(sigma * 2.5), k = []; for (let i = -R; i <= R; i++) k.push(Math.exp(-i * i / (2 * sigma * sigma))); const s = k.reduce((p, q) => p + q); let b = new Float32Array(a.length), c = new Float32Array(a.length); for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { let t = 0; for (let q = -R; q <= R; q++) t += at(a, i + q, j) * k[q + R]; b[j * nx + i] = t / s; } for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { let t = 0; for (let q = -R; q <= R; q++) t += at(b, i, j + q) * k[q + R]; c[j * nx + i] = t / s; } return c; }
const trend = blur(raw, 5), low = new Float32Array(raw.length), W = 3;
for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const v = []; for (let b = -W; b <= W; b++) for (let a = -W; a <= W; a++) if (a * a + b * b <= W * W + 1) v.push(at(raw, i + a, j + b) - at(trend, i + a, j + b)); v.sort((p, q) => p - q); low[j * nx + i] = trend[j * nx + i] + v[Math.floor(v.length * .25)]; }
const out = blur(low, 2.2); const mid = out[Math.round(-Z0 / CELL) * nx + Math.round(-X0 / CELL)]; // zero is the ground at Suchitra Junction
let lo = 1e9, hi = -1e9; const cm = new Int16Array(out.length); out.forEach((h, i) => { cm[i] = Math.round((h - mid) * 100); lo = Math.min(lo, h); hi = Math.max(hi, h); });
const head = Buffer.alloc(24); head.writeInt32LE(nx, 0); head.writeInt32LE(nz, 4); head.writeFloatLE(X0, 8); head.writeFloatLE(Z0, 12); head.writeFloatLE(CELL, 16); head.writeFloatLE(mid, 20);
fs.writeFileSync('Game/Assets/StreamingAssets/World/relief.bytes', Buffer.concat([head, Buffer.from(cm.buffer)]));
const G = (x, z) => { const i = (x - X0) / CELL, j = (z - Z0) / CELL, a = Math.floor(i), b = Math.floor(j), u = i - a, v = j - b; return (at(out, a, b) * (1 - u) + at(out, a + 1, b) * u) * (1 - v) + (at(out, a, b + 1) * (1 - u) + at(out, a + 1, b + 1) * u) * v; };
const w = JSON.parse(fs.readFileSync('Game/Assets/StreamingAssets/World/world.json')), gr = [], big = []; for (const e of w.edges) { const p = e.pts, n = Math.max(1, Math.round(e.length / 20)); if (e.length < 15) continue; const g = Math.abs(G(p[0], p[1]) - G(p.at(-2), p.at(-1))) / e.length * 100; for (let k = 0; k < n; k++) { gr.push(g); if (/trunk|primary|secondary/.test(e.cls)) big.push(g); } }
const q = (a, f) => a.sort((x, y) => x - y)[Math.floor((a.length - 1) * f)].toFixed(1); console.log(`ground ${lo.toFixed(0)} to ${hi.toFixed(0)} m, Suchitra ${mid.toFixed(0)}; slope of roads in %, half / 95 of 100 / steepest: all ${q(gr, .5)} / ${q(gr, .95)} / ${q(gr, 1)}, main ${q(big, .5)} / ${q(big, .95)} / ${q(big, 1)}; ${nx}x${nz}, ${(cm.byteLength / 1024).toFixed(0)} KB`);
for (const [n, x, z] of [['Kompally', 1480, 4450], ['Pet Basheerabad', 426, 1700], ['Alwal', 3425, 302], ['Bowenpally', -390, -3800], ['Quthbullapur', -1877, 577], ['Bolarum', 4131, 3355], ['Balanagar', -3100, -3700]]) console.log(n, (G(x, z) - mid).toFixed(1));
