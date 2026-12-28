// Building heights from Google's Open Buildings 2.5D Temporal Dataset (2023, CC BY 4.0), read straight out of its cloud-hosted GeoTIFFs at 2 m a pixel.
// Usage: node tools/heights.mjs      Result: data/heights.bin.gz (one byte per pixel, quarter metres) and data/heights.json (its frame, UTM zone 44N)
import fs from 'node:fs'; import zlib from 'node:zlib';
const TILES = process.argv.slice(2), HOST = 'https://storage.googleapis.com/open-buildings-temporal-data/', UA = { 'User-Agent': 'osm-extract-script/1.0' };
const BOX = { e0: 226500, e1: 239500, n0: 1931400, n1: 1945400 }, PX = 2;
const get = async (n, a, b) => { for (let t = 0; ; t++) try { const r = await fetch(HOST + n, { headers: { ...UA, Range: `bytes=${a}-${b}` } }); if (!r.ok) throw r.status; return Buffer.from(await r.arrayBuffer()); } catch (e) { if (t > 3) throw e; } };
const W = (BOX.e1 - BOX.e0) / PX, H = (BOX.n1 - BOX.n0) / PX, out = Buffer.alloc(W * H);
for (const name of TILES) {
  const h = await get(name, 0, 4194303), at = (o) => h.readUInt32LE(o), dirs = [];
  for (let o = at(4); o; ) { const n = h.readUInt16LE(o), d = {}; for (let i = 0; i < n; i++) { const p = o + 2 + i * 12, t = h.readUInt16LE(p), ty = h.readUInt16LE(p + 2), c = at(p + 4), s = ty === 3 ? 2 : ty === 4 ? 4 : ty === 12 ? 8 : 1, a = c * s > 4 ? at(p + 8) : p + 8; d[t] = { c, get: (k) => (s === 2 ? h.readUInt16LE(a + k * 2) : s === 4 ? at(a + k * 4) : h.readDoubleLE(a + k * 8)) }; } dirs.push(d); o = at(o + 2 + n * 12); }
  const top = dirs[0], e = top[33922].get(3), n = top[33922].get(4), full = top[256].get(0), d = dirs.find((q) => Math.round(full / q[256].get(0)) === 4 && !((q[254]?.get(0) || 0) & 4)); console.log(name, dirs.map((q) => q[256].get(0) + (q[254]?.get(0) ? '*' + q[254].get(0) : '')).join(' '), 'bits', d[258].get(0), 'planar', d[284].get(0), 'pred', d[317]?.get(0));
  const w = d[256].get(0), hh = d[257].get(0), tw = d[322].get(0), across = Math.ceil(w / tw), down = Math.ceil(hh / tw), jobs = []; const px = full * 0.5 / w;
  for (let r = 0; r < down; r++) for (let c = 0; c < across; c++) { const x0 = e + c * tw * px, y0 = n - r * tw * px; if (x0 > BOX.e1 || x0 + tw * px < BOX.e0 || y0 < BOX.n0 || y0 - tw * px > BOX.n1) continue; jobs.push([r, c]); }
  let bytes = 0; const work = async () => { for (let j; (j = jobs.pop()); ) { const [r, c] = j, k = across * down + r * across + c, len = d[325].get(k); if (!len) continue; bytes += len; const raw = zlib.inflateSync(await get(name, d[324].get(k), d[324].get(k) + len - 1)), row = tw * 4, line = Buffer.alloc(row);
    for (let y = 0; y < tw; y++) { for (let i = 1; i < row; i++) raw[y * row + i] = (raw[y * row + i] + raw[y * row + i - 1]) & 255; for (let x = 0; x < tw; x++) for (let b = 0; b < 4; b++) line[x * 4 + b] = raw[y * row + (3 - b) * tw + x];
      const Y = Math.floor((BOX.n1 - (n - (r * tw + y + 0.5) * px)) / PX); if (Y < 0 || Y >= H) continue; for (let x = 0; x < tw; x++) { const X = Math.floor((e + (c * tw + x + 0.5) * px - BOX.e0) / PX); if (X >= 0 && X < W) out[Y * W + X] = Math.max(0, Math.min(255, Math.round((line.readFloatLE(x * 4) || 0) * 4))); } } } };
  await Promise.all(Array.from({ length: 12 }, work)); console.log((bytes / 1048576).toFixed(1), 'MB read');
}
fs.writeFileSync('data/heights.bin.gz', zlib.gzipSync(out, { level: 9 })); fs.writeFileSync('data/heights.json', JSON.stringify({ ...BOX, px: PX, w: W, h: H, source: 'Google Open Buildings 2.5D Temporal Dataset, 2023-06-30, CC BY 4.0' }));
const hist = {}; for (const v of out) { const k = Math.min(60, Math.floor(v / 12) * 3); hist[k] = (hist[k] || 0) + 1; } console.log(hist);
