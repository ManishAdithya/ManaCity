export const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
export const lerp = (a, b, t) => a + (b - a) * t;
export const seg = (p, a, b) => clamp((p - a) / (b - a));
export const brake = t => 1 - Math.pow(1 - t, 3); // things slide in and brake smoothly
export const soft = t => t * t * (3 - 2 * t);
export const softer = t => t * t * t * (t * (t * 6 - 15) + 10);
export const rnd = n => { const s = Math.sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); };
export const $ = (s, r = document) => r.querySelector(s);
export const $$ = (s, r = document) => [...r.querySelectorAll(s)];

// Files are stored gzipped, because the host does not compress binary files by itself.
export const unpack = async (url, on) => {
  const r = await fetch(url); if (!r.ok) throw new Error(url + ' ' + r.status);
  const parts = []; let n = 0; const rd = r.body.getReader();
  for (;;) { const { done, value } = await rd.read(); if (done) break; parts.push(value); n += value.length; if (on) on(n); }
  const blob = new Blob(parts), h = new Uint8Array(await blob.slice(0, 2).arrayBuffer());
  if (h[0] !== 0x1f || h[1] !== 0x8b) return blob.arrayBuffer();
  return new Response(blob.stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
};
