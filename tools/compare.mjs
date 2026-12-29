// Sets the game beside a street photo from the same spot, looking the same way.
// Usage: node tools/compare.mjs <folder> <photo> …      photo = sequence_index[:yaw offset[:pitch[:side offset in metres]]], e.g. 9017817_00572:-3
// Photos: KartaView contributors, CC BY-SA 4.0, kept outside git in data/refs/kv. Result: Builds/shots/<folder>/<photo>.jpg, photo on the left.
import fs from 'fs'; import { spawnSync } from 'child_process';
const [folder, ...list] = process.argv.slice(2), seq = JSON.parse(fs.readFileSync('data/refs/kv/seq.json')), all = JSON.parse(fs.readFileSync('data/refs/index/kv_idx.json')), dir = `Builds/shots/${folder}`, args = [], jobs = [];
// drives without a noted heading look along the line from the photo before to the one after
const find = (s, i) => { const q = all.filter(p => p.s === s).sort((a, b) => a.i - b.i), k = q.findIndex(p => p.i === i), a = q[Math.max(0, k - 1)], b = q[Math.min(q.length - 1, k + 2)]; return k < 0 ? null : { ...q[k], h: Math.atan2(b.x - a.x, b.z - a.z) * 180 / Math.PI }; };
for (const a of list) {
  const [id, yaw = 0, pitch = 0, off = 0] = a.split(':'), [s, i] = id.split('_'), p = seq[s]?.find(q => +q.i === +i) ?? find(s, +i); if (!p) throw 'no photo ' + id;
  const turned = s === '11710170', h = +p.h + +yaw, r = h * Math.PI / 180, x = p.x + Math.cos(r) * off, z = p.z - Math.sin(r) * off, fov = turned ? 58 : 41;
  args.push(`${id}=${x.toFixed(1)},1.45,${z.toFixed(1)},${h.toFixed(1)},${pitch},${fov}`); jobs.push({ id, turned, s });
}
if (!process.env.ONLY_JOIN) spawnSync('bash', ['tools/look.sh', folder, ...args], { stdio: 'inherit', env: { S: '9', ...process.env } });
for (const { id, turned, s } of jobs) spawnSync('ffmpeg', ['-v', 'error', '-y', '-i', `data/refs/kv/${id}.jpg`, '-i', `${dir}/${id}.png`, '-filter_complex', turned ? '[0]transpose=1,scale=720:720[a];[1]crop=1080:1080,scale=720:720[b];[a][b]hstack' : `[0]${s === '2088238' ? 'hflip,vflip,' : ''}scale=960:540,setsar=1[a];[1]scale=960:540,setsar=1[b];[a][b]hstack`, '-q:v', '3', `${dir}/${id}.jpg`], { stdio: 'inherit' });
