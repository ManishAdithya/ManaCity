// Draws the Telugu place names as one white sheet, because the game engine's text cannot join Telugu letters. The browser shapes them (HarfBuzz) with Anek Telugu ExtraBold 87.5%.
// Usage: node art/ui/names.mjs   ->  Game/Assets/HR/UI/Resources/UI/telugu-names.png and telugu.json.
import fs from 'fs'; import path from 'path'; import { execFileSync } from 'child_process'; import { pathToFileURL } from 'url';
const root = path.resolve(import.meta.dirname, '../..'), out = path.join(root, 'Game/Assets/HR/UI/Resources/UI'), url = p => pathToFileURL(path.join(root, p)).href;
const edge = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Google/Chrome/Application/chrome.exe'].find(fs.existsSync);
const names = fs.readFileSync(path.join(root, 'art/ui/telugu.txt'), 'utf8').trim().split(/\r?\n/).map(l => l.split('|'));
const words = [...new Set(names.map(n => n[1]))], tmp = fs.mkdtempSync(path.join(process.env.TEMP, 'names-')), W = 2048, SIZE = 48, H = 92, BASE = 54;
const page = `<meta charset=utf8><style>@font-face{font-family:T;src:url(${url('Game/Assets/HR/UI/Fonts/AnekTelugu-SemiCondensedExtraBold.ttf')})}body{margin:0}canvas{display:block}#o{display:none}</style><canvas id=c width=${W} height=512></canvas><pre id=o></pre><script>
const words=${JSON.stringify(words)};document.fonts.load('${SIZE}px T','అ').then(()=>{const c=document.getElementById('c'),g=c.getContext('2d');g.font='${SIZE}px T';g.fillStyle='#fff';let x=0,y=0,r=[];
for(const w of words){const m=g.measureText(w),l=Math.ceil(m.actualBoundingBoxLeft)+3,n=l+Math.ceil(m.actualBoundingBoxRight)+3;if(x+n>${W}){x=0;y+=${H + 4}}g.fillText(w,x+l,y+${BASE});r.push([w,x,y,n,Math.round(m.actualBoundingBoxAscent),Math.round(m.actualBoundingBoxDescent)]);x+=n+4}
document.getElementById('o').textContent=JSON.stringify(r);document.title='done'});</script>`;
const f = path.join(tmp, 'p.html'); fs.writeFileSync(f, page); const args = ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', '--virtual-time-budget=4000', '--user-data-dir=' + path.join(tmp, 'u'), `--window-size=${W},512`, '--default-background-color=00000000'];
fs.mkdirSync(out, { recursive: true }); const dom = execFileSync(edge, [...args, '--dump-dom', pathToFileURL(f).href], { encoding: 'utf8', timeout: 60000 });
const rects = JSON.parse(dom.match(/<pre id="o">(.*?)<\/pre>/s)[1].replace(/&amp;/g, '&')); execFileSync(edge, [...args, '--screenshot=' + path.join(out, 'telugu-names.png'), pathToFileURL(f).href], { timeout: 60000 });
const at = Object.fromEntries(rects.map(r => [r[0], r])); let low = 0, up = 0; for (const r of rects) { up = Math.max(up, r[4]); low = Math.max(low, r[5]); }
fs.writeFileSync(path.join(out, 'telugu.json'), JSON.stringify({ size: SIZE, baseline: BASE, height: H, names: names.map(([en, te]) => ({ name: en, x: at[te][1], y: at[te][2], w: at[te][3] })) }));
console.log(names.length, 'names,', words.length, 'drawings, rows down to', Math.max(...rects.map(r => r[2])) + H, 'tallest', up, 'deepest', low); fs.rmSync(tmp, { recursive: true, force: true });
