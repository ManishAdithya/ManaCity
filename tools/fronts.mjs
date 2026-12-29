// House fronts read by eye from open street photos (contact sheets of tools/houseshots.mjs): "number wall trim floors face" a line becomes Game/Assets/StreamingAssets/World/fronts.txt.
// Kept there: building id, its place, wall and second colour (hex, as they look by day), storeys, kind of front (o plain, f balconies along it, a arches, x box frame, g glass), id of the Mapillary photo.
// Usage: node tools/fronts.mjs <notes.txt> <sheets folder>
import fs from 'node:fs'; const [notes, dir] = process.argv.slice(2), list = JSON.parse(fs.readFileSync(dir + '/list.json')), at = new Map(), T = 'Game/Assets/StreamingAssets/World/tiles/';
for (const f of fs.readdirSync(T)) if (f.endsWith('.json')) for (const b of JSON.parse(fs.readFileSync(T + f)).buildings) at.set(b.id, b);
const out = [], tally = {}, off = {}; for (const l of fs.readFileSync(notes, 'utf8').trim().split('\n')) {
  const [n, wall, trim, floors, face] = l.trim().split(/\s+/), [id, photo] = list[n], b = at.get(id); if (!b || !/^[0-9a-f]{6}$/i.test(wall) || !/^[0-9a-f]{6}$/i.test(trim) || !/^[ofaxg]$/.test(face)) { console.log('left out:', l, id); continue; }
  tally[face] = (tally[face] || 0) + 1; if (+floors) { const k = `${b.estimated ? 'guessed' : 'mapped'} ${Math.sign(+floors - b.levels)}`; off[k] = (off[k] || 0) + 1; } out.push([id, Math.round(b.x), Math.round(b.z), wall.toLowerCase(), trim.toLowerCase(), floors, face, photo].join(' '));
}
fs.writeFileSync('Game/Assets/StreamingAssets/World/fronts.txt', out.sort().join('\n') + '\n'); console.log(out.length, 'fronts', tally, 'storeys compared with the map (more +1, fewer -1):', off);
