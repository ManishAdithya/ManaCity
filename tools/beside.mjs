// Like compare.mjs, for Mapillary photos (CC BY-SA 4.0, kept outside git in data/refs/mly). Usage: node tools/beside.mjs <folder> <id[:yaw offset[:pitch[:side offset m[:fov]]]]> …   (ONLY_JOIN=1 keeps the game pictures)
import fs from 'node:fs'; import { spawnSync } from 'node:child_process';
const [folder, ...list] = process.argv.slice(2), M = JSON.parse(fs.readFileSync('data/refs/index/mly_idx.json')), dir = `Builds/shots/${folder}`, args = [], jobs = [];
for (const a of list) {
  const [id, yaw = 0, pitch = 0, off = 0, fov] = a.split(':'), p = M.find(q => q.id === id); if (!p) throw 'no photo ' + id;
  const sq = Math.abs(p.w - p.ht) < 50, h = p.h + +yaw, r = h * Math.PI / 180, n = `${p.x}_${p.z}`;
  args.push(`${n}=${(p.x + Math.cos(r) * off).toFixed(1)},1.5,${(p.z - Math.sin(r) * off).toFixed(1)},${h.toFixed(1)},${pitch},${fov || (sq ? 62 : 48)}`); jobs.push({ id, n, sq, d: p.d });
}
if (!process.env.ONLY_JOIN) spawnSync('bash', ['tools/look.sh', folder, ...args], { stdio: 'inherit', env: { S: '9', ...process.env } });
for (const { id, n, sq, d } of jobs) { const w = sq ? 720 : 900, h = sq ? 720 : 675; spawnSync('ffmpeg', ['-v', 'error', '-y', '-i', `data/refs/mly/${id}.jpg`, '-i', `${dir}/${n}.png`, '-filter_complex', `[0]scale=${w}:${h}:force_original_aspect_ratio=increase,crop=${w}:${h},setsar=1,drawtext=fontfile='C\\:/Windows/Fonts/arialbd.ttf':text='${n} ${d}':x=8:y=8:fontsize=22:fontcolor=yellow:box=1:boxcolor=black[a];[1]scale=-2:${h},crop=${w}:${h},setsar=1[b];[a][b]hstack`, '-q:v', '3', `${dir}/${n}.jpg`], { stdio: 'inherit' }); }
