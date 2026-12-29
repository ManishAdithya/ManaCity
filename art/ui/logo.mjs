// Cuts the supplied bilingual logo into its three parts (shade, Latin letters, Telugu letters) so the game can paint them one after the other. Usage: node art/ui/logo.mjs
import fs from 'fs'; import path from 'path'; import { execFileSync } from 'child_process'; import { pathToFileURL } from 'url';
const root = path.resolve(import.meta.dirname, '../..'), svg = fs.readFileSync(path.join(root, 'data/design/Chowrastha-Final/Chowrastha-Brand/motion/logo-reveal_colour-on-dark.svg'), 'utf8').replace(/<style>[\s\S]*?<\/style>/, '').replace(/ style="[^"]*"/g, ''), out = path.join(root, 'Game/Assets/HR/UI/Brand');
const edge = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Google/Chrome/Application/chrome.exe'].find(fs.existsSync), tmp = fs.mkdtempSync(path.join(process.env.TEMP, 'logo-'));
const parts = { 'logo-shade': i => i < 2, 'logo-latin': i => i >= 2 && i < 12, 'logo-telugu': i => i >= 12 }; // order of the shapes in the file
for (const [name, keep] of Object.entries(parts)) {
  let n = 0, i = 0; const cut = svg.replace(/<path [\s\S]*?\/>/g, m => keep(i++) ? (n++, m) : '').replace(/<svg [^>]*>/, m => m.replace(/width="[^"]*"/, 'width="1624"').replace(/height="[^"]*"/, 'height="466"').replace(/viewBox="[^"]*"/, 'viewBox="0 0 1621.37 464.96"'));
  const f = path.join(tmp, name + '.html'); fs.writeFileSync(f, '<style>body{margin:0}svg{display:block}</style>' + cut);
  execFileSync(edge, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--user-data-dir=' + path.join(tmp, 'u'), '--window-size=1624,466', '--default-background-color=00000000', '--screenshot=' + path.join(out, name + '.png'), pathToFileURL(f).href], { timeout: 60000, stdio: 'ignore' }); console.log(name, n, 'shapes');
}
fs.rmSync(tmp, { recursive: true, force: true });
