// Downloads the CC0 (Poly Haven) and MIT (Microsoft Rocketbox) source assets into art/source. Skips files already present.
// Usage: node tools/fetch-assets.mjs [textures|hdris|models|people|licensed ...]
// 'licensed' (CC-BY models, art/licensed.json) comes from the Objaverse copy of Sketchfab and is only needed to rebuild vehicles.
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { gunzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
const SRC = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../art/source');
const H = { 'User-Agent': 'asset-fetch-script/1.0' };
const TEXTURES = { '2k': ['asphalt_02', 'asphalt_04', 'concrete_pavement', 'painted_plaster_wall'],
  '1k': ['beige_wall_001', 'damaged_plaster', 'concrete_wall_008', 'corrugated_iron_02', 'painted_metal_shutter', 'concrete_floor_worn_001', 'brown_mud_dry', 'dirt', 'brick_wall_10', 'bark_brown_02', 'concrete_pavers', 'grey_plaster_02', 'gingham_check', 'rough_linen', 'concrete_block_wall', 'red_laterite_soil_stones', 'road_damaged', 'asbestos_sheet', 'blue_plaster_weathered', 'square_pavers', 'granite_tile_03', 'stone_brick_wall_001'] };
const HDRIS = ['kloppenheim_06_puresky', 'kloofendal_28d_misty_puresky', 'wasteland_clouds_puresky', 'kloppenheim_02_puresky', 'overcast_soil_puresky', 'kloofendal_48d_partly_cloudy_puresky', 'belfast_sunset_puresky', 'industrial_sunset_02_puresky'];
const MODELS = ['concrete_road_barrier', 'modular_electricity_poles', 'modular_electric_cables', 'street_lamp_01', 'old_tyre', 'plastic_crate_01', 'plastic_crate_02', 'trashbag', 'metal_trash_can', 'utility_box_01', 'power_box_01', 'water_manhole_cover', 'small_lpg_tank', 'cement_bag', 'cardboard_box_01', 'plastic_bottle_gallon', 'CoffeeCart_01', 'painted_wooden_bench', 'covered_car', 'shrub_02', 'shrub_03', 'shrub_04', 'weed_plant_02', 'pachira_aquatica_01', 'searsia_lucida', 'jacaranda_tree', 'island_tree_01', 'island_tree_02', 'tree_small_02', 'modular_urban_apartments_facade', 'exterior_aircon_unit', 'plastic_monobloc_chair_01', 'modular_pipes_plastic_01', 'rollershutter_door'];
const PEOPLE = fs.existsSync(path.join(SRC, 'people.json')) ? JSON.parse(fs.readFileSync(path.join(SRC, 'people.json'))) : [];

const jobs = [];
async function get(url, file) {
  if (fs.existsSync(file)) return;
  for (let t = 0; ; t++) try {
    const r = await fetch(url, { headers: H, signal: AbortSignal.timeout(300000) });
    if (!r.ok) throw new Error(r.status + ' ' + url);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file + '.part', Buffer.from(await r.arrayBuffer())); fs.renameSync(file + '.part', file); return;
  } catch (e) { if (t >= 2) throw e; }
}
const files = async (id) => (await fetch('https://api.polyhaven.com/files/' + id, { headers: H, signal: AbortSignal.timeout(30000) })).json();
const want = process.argv.length > 2 ? process.argv.slice(2) : ['textures', 'hdris', 'models', 'people'];
if (want.includes('textures')) for (const [res, ids] of Object.entries(TEXTURES)) for (const id of ids) jobs.push(async () => {
  const f = await files(id);
  for (const [map, out] of [['Diffuse', 'diff'], ['nor_gl', 'nor'], ['arm', 'arm']]) { const u = f[map]?.[res]?.jpg?.url; if (u) await get(u, path.join(SRC, 'textures', `${id}_${out}.jpg`)); else console.log('no', map, 'for', id); }
});
if (want.includes('hdris')) for (const id of HDRIS) jobs.push(async () => get((await files(id)).hdri[!/^(kloofendal_48d|belfast|industrial)/.test(id) ? '4k' : '2k'].hdr.url, path.join(SRC, 'hdris', id + '.hdr')));
if (want.includes('models')) for (const id of MODELS) jobs.push(async () => {
  const m = (await files(id)).fbx['1k'].fbx; const dir = path.join(SRC, 'models', id);
  await get(m.url, path.join(dir, id + '.fbx')); for (const [p, x] of Object.entries(m.include || {})) await get(x.url, path.join(dir, p));
});
if (want.includes('people')) for (const p of PEOPLE) jobs.push(async () => {
  const base = `https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/${p.dir}/`, dir = path.join(SRC, 'people', p.id);
  await get(base + `Export/${p.id}.fbx`, path.join(dir, p.id + '.fbx'));
  for (const t of p.textures) { const jpg = path.join(dir, t.replace('.tga', t.includes('opacity') ? '.png' : '.jpg')); if (fs.existsSync(jpg)) continue; const tga = path.join(dir, t); await get(base + 'Textures/' + t, tga); execFileSync('ffmpeg', ['-v', 'error', '-y', '-i', tga, '-vf', 'scale=1024:-1', '-q:v', '3', jpg]); fs.unlinkSync(tga); }
});
if (want.includes('licensed')) {
  const base = 'https://huggingface.co/datasets/allenai/objaverse/resolve/main/', r = await fetch(base + 'object-paths.json.gz', { headers: H, signal: AbortSignal.timeout(300000) });
  const paths = JSON.parse(gunzipSync(Buffer.from(await r.arrayBuffer())));
  for (const m of JSON.parse(fs.readFileSync(path.join(SRC, '../licensed.json')))) jobs.push(async () => get(base + paths[m.uid], path.join(SRC, 'licensed', m.id + '.glb')));
}
let next = 0, failed = 0;
await Promise.all(Array.from({ length: 5 }, async () => { while (next < jobs.length) { const j = jobs[next++]; try { await j(); } catch (e) { failed++; console.log('FAILED', e.message); } } }));
console.log(`done: ${jobs.length - failed}/${jobs.length}`); process.exit(failed ? 1 : 0);
