// Contact sheet of open street photos (Mapillary CC BY-SA, KartaView CC BY-SA; reference only, kept outside git) nearest to a place.
// Usage: MLY_TOKEN_FILE=<file> node tools/near.mjs <out.jpg> <x> <z> <radius> [pictures 9] [columns 3] [least metres apart 12]
import fs from 'node:fs'; import { spawnSync } from 'node:child_process';
const out = process.argv[2], [x, z, r, n = 9, cols = 3, step = 12] = process.argv.slice(3).map(Number); const D = 'data/refs';
const only = process.env.ONLY; const all = [...JSON.parse(fs.readFileSync(`${D}/index/mly_idx.json`)).filter(p => !p.p).map(p => ({ ...p, f: `${D}/mly/${p.id}.jpg` })), ...JSON.parse(fs.readFileSync(`${D}/index/kv_idx.json`)).map(p => ({ ...p, f: `${D}/kv/${p.s}_${p.i}.jpg` }))].filter(p => Math.hypot(p.x - x, p.z - z) < r && (!only || (only === 'mly') === !!p.id));
all.sort((a, b) => (b.d > '2022') - (a.d > '2022') || Math.hypot(a.x - x, a.z - z) - Math.hypot(b.x - x, b.z - z)); const pick = [];
for (const p of all) { if (pick.length >= n) break; if (pick.some(q => Math.hypot(q.x - p.x, q.z - p.z) < step && Math.abs(((q.h - p.h + 540) % 360) - 180) < 60)) continue; pick.push(p); }
const token = process.env.MLY_TOKEN_FILE ? fs.readFileSync(process.env.MLY_TOKEN_FILE, 'utf8').trim() : ''; const ua = { 'User-Agent': 'asset-fetch-script/1.0' };
await Promise.all(pick.map(async p => { if (fs.existsSync(p.f)) return; try { let u = p.u; if (p.id) { const j = await (await fetch(`https://graph.mapillary.com/${p.id}?fields=thumb_1024_url&access_token=${encodeURIComponent(token)}`, { headers: ua })).json(); u = j.thumb_1024_url; } const q = await fetch(u, { headers: ua }); if (q.ok) fs.writeFileSync(p.f, Buffer.from(await q.arrayBuffer())); } catch { } }));
const l = pick.filter(p => fs.existsSync(p.f)); if (!l.length) { console.log('none of', all.length); process.exit(); }
const W = Math.floor(1920 / cols), H = Math.round(W * .7), v = l.map((_, i) => `[${i}]scale=${W}:${H}:force_original_aspect_ratio=decrease,pad=${W}:${H}:(ow-iw)/2:(oh-ih)/2,setsar=1[v${i}]`).join(';');
spawnSync('ffmpeg', ['-v', 'error', '-y', ...l.flatMap(p => ['-i', p.f]), '-filter_complex', v + ';' + (l.length > 1 ? l.map((_, i) => `[v${i}]`).join('') + `xstack=inputs=${l.length}:fill=black:layout=` + l.map((_, i) => `${i % cols * W}_${Math.floor(i / cols) * H}`).join('|') : '[v0]null'), '-frames:v', '1', '-q:v', '4', out], { stdio: 'inherit' });
console.log(`${out}: ${l.length} of ${all.length}; ` + l.map((p, i) => `${i}:(${p.x},${p.z}) h${p.h} ${p.d.slice(0, 7)}`).join('  '));
