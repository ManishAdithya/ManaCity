// Shared by the map tools: game metres <-> latitude/longitude <-> UTM zone 44N, and sampling of the measured building heights.
import fs from 'node:fs'; import zlib from 'node:zlib';
export const ORIGIN = { lat: 17.4995, lon: 78.4766 }, KX = 111320 * Math.cos((ORIGIN.lat * Math.PI) / 180), KZ = 110650;
export const toLatLon = (x, z) => [ORIGIN.lat + z / KZ, ORIGIN.lon + x / KX], toGame = (lat, lon) => [(lon - ORIGIN.lon) * KX, (lat - ORIGIN.lat) * KZ];
export function utm(x, z) {
  const [la, lo] = toLatLon(x, z), lat = (la * Math.PI) / 180, dl = ((lo - 81) * Math.PI) / 180, a = 6378137, f = 1 / 298.257223563, e2 = f * (2 - f), ep = e2 / (1 - e2), N = a / Math.sqrt(1 - e2 * Math.sin(lat) ** 2), T = Math.tan(lat) ** 2, C = ep * Math.cos(lat) ** 2, A = Math.cos(lat) * dl;
  const M = a * ((1 - e2 / 4 - (3 * e2 * e2) / 64) * lat - ((3 * e2) / 8 + (3 * e2 * e2) / 32) * Math.sin(2 * lat) + ((15 * e2 * e2) / 256) * Math.sin(4 * lat));
  return [500000 + 0.9996 * N * (A + ((1 - T + C) * A ** 3) / 6 + ((5 - 18 * T + T * T + 72 * C) * A ** 5) / 120), 0.9996 * (M + N * Math.tan(lat) * ((A * A) / 2 + ((5 - T + 9 * C + 4 * C * C) * A ** 4) / 24))];
}
/// Height in metres at a game position, 0 for open ground, or null without data. The heights sit 0 to 3 m north of the OpenStreetMap outlines, found by trying offsets on 700 buildings.
export function heights(root) {
  const j = root + '/data/heights.json'; if (!fs.existsSync(j)) return () => null; const h = JSON.parse(fs.readFileSync(j)), b = zlib.gunzipSync(fs.readFileSync(root + '/data/heights.bin.gz'));
  return (x, z) => { const [e, n] = utm(x, z + 1.5), i = Math.floor((e - h.e0) / h.px), k = Math.floor((h.n1 - n) / h.px); return i < 0 || k < 0 || i >= h.w || k >= h.h ? null : b[k * h.w + i] / 4; };
}
/// Some mapped "buildings" are whole compounds. Those have little that stands up inside them.
export function hollow(tags, p, H) {
  if (Object.keys(tags).some((k) => /levels|height|man_made|name|amenity|shop|religion/.test(k)) || !/^(yes|commercial|industrial|residential|house)$/.test(tags.building)) return false; let A = 0, x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; p.forEach((a, i) => { const b = p[(i + 1) % p.length]; A += a[0] * b[1] - b[0] * a[1]; x0 = Math.min(x0, a[0]); x1 = Math.max(x1, a[0]); z0 = Math.min(z0, a[1]); z1 = Math.max(z1, a[1]); }); if (Math.abs(A / 2) < 900) return false;
  let n = 0, up = 0; for (let x = x0 + 2; x < x1; x += 4) for (let z = z0 + 2; z < z1; z += 4) { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if (p[i][1] > z !== p[j][1] > z && x < ((p[j][0] - p[i][0]) * (z - p[i][1])) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; if (c) { const h = H(x, z); if (h === null) return false; n++; up += h > 2; } }
  return n > 20 && up / n < 0.4;
}
