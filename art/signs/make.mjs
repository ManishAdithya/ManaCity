// Renders sign atlases with a browser, which shapes Telugu correctly. Usage: node art/signs/make.mjs
// Shop names are invented and generic. Place names are public localities.
import fs from 'node:fs'; import path from 'node:path'; import { execFileSync } from 'node:child_process'; import { fileURLToPath, pathToFileURL } from 'node:url';
const HERE = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(HERE, '../../Game/Assets/Resources/World');
const shops = `శ్రీ లక్ష్మీ కిరాణా|Sri Lakshmi Kirana & General Store
బాలాజీ మెడికల్స్|Balaji Medicals
హైదరాబాదీ బిర్యానీ హౌస్|Hyderabadi Biryani House
సాయి మొబైల్స్|Sai Mobiles - Sales & Service
వెంకటేశ్వర స్వీట్స్|Venkateshwara Sweets & Bakery
రాయల్ ఇరానీ కేఫ్|Royal Irani Cafe
మహాలక్ష్మి శారీస్|Mahalakshmi Sarees
అన్నపూర్ణ టిఫిన్స్|Annapurna Tiffins
తెలంగాణ హార్డ్‌వేర్|Telangana Hardware & Paints
విజయ ఎలక్ట్రికల్స్|Vijaya Electricals
గణేష్ ఆటో వర్క్స్|Ganesh Auto Works
పద్మావతి జ్యువెలర్స్|Padmavathi Jewellers
డెక్కన్ ఫ్యాషన్స్|Deccan Fashions
సూర్య ఆప్టికల్స్|Surya Opticals
కృష్ణ బుక్ డిపో|Krishna Book Depot
న్యూ స్టైల్ సెలూన్|New Style Saloon
మనా ఫ్రెష్ చికెన్|Mana Fresh Chicken Centre
గ్రీన్ వ్యాలీ వెజ్|Green Valley Pure Veg
శివ టైర్స్|Siva Tyres & Wheel Alignment
రమ్య టైలర్స్|Ramya Ladies Tailors
స్టార్ ఫుట్‌వేర్|Star Footwear
సిటీ డయాగ్నోస్టిక్స్|City Diagnostics
విద్యా ట్యుటోరియల్స్|Vidya Tutorials
హరిత నర్సరీ|Haritha Nursery & Seeds
మిలన్ ఫర్నిచర్|Milan Furniture
ఓం సాయి ట్రావెల్స్|Om Sai Tours & Travels
చార్మినార్ కబాబ్స్|Charminar Kebabs
లలిత ఫ్యాన్సీ స్టోర్|Lalitha Fancy Store
పవన్ స్టీల్ సెంటర్|Pavan Steel Centre
ఆరోగ్య డెంటల్|Arogya Dental Care
జూస్ జంక్షన్|Juice Junction
రాజా పాన్ షాప్|Raja Pan Shop & Cool Drinks`.split('\n').map((l) => l.split('|'));
const pal = [['#b3121d', '#fff', '#ffe14a'], ['#0b3f8f', '#fff', '#ffd93b'], ['#f3c20c', '#b01217', '#17264d'], ['#0c6b3a', '#fff', '#ffe98a'], ['#f4f1e8', '#b01217', '#123a7a'], ['#17181c', '#ffc928', '#fff'], ['#e8641b', '#fff', '#fff3c4'], ['#5a1670', '#fff', '#ffd84d'], ['#0f8a9b', '#fff', '#fff'], ['#f7f7f3', '#0c6b3a', '#c0141c']];
const phone = (i) => `Ph: 90000 ${String(10000 + i * 137).slice(0, 5)}`;
const sign = (i) => { const [te, en] = shops[(i * 13) % shops.length], [bg, a, b] = pal[(i * 7 + (i >> 3)) % pal.length], v = i % 4, two = v === 1; return `<div class="s v${v}" style="background:${v === 3 ? `linear-gradient(90deg,${bg} 0 72%,${b} 72%)` : bg};color:${a}"><div class="w"><b class="te" style="color:${b}">${te}</b><i class="en">${en}</i>${two ? `<u>${phone(i)}</u>` : ''}</div>${v === 3 ? `<em style="color:${bg}">OPEN<br>9 - 10</em>` : ''}</div>`; };
const css = `*{margin:0;box-sizing:border-box}body{width:4096px;font-family:"Nirmala UI","Arial Narrow",Arial;background:#222}.g{display:grid;grid-template-columns:repeat(4,1024px);grid-auto-rows:256px}.s{height:256px;overflow:hidden;display:flex;align-items:center;justify-content:center;position:relative;border:10px solid rgba(0,0,0,.28)}.s:after{content:"";position:absolute;inset:0;background:radial-gradient(circle at 20% 110%,rgba(60,40,20,.42),transparent 45%),radial-gradient(circle at 85% -10%,rgba(40,30,20,.3),transparent 40%),linear-gradient(rgba(255,255,255,.10),transparent 40%,rgba(50,35,20,.28))}.w{text-align:center;width:100%;padding:0 26px}.te{display:block;font-size:84px;line-height:104px;white-space:nowrap}.en{display:block;font:800 50px/62px "Arial Narrow",Arial;font-stretch:condensed;letter-spacing:1px;white-space:nowrap;text-transform:uppercase}.v1 .te{font-size:66px;line-height:82px}.v1 .en{font-size:46px}.v1 u{font:600 32px Arial;text-decoration:none}.v2 .en{font-size:66px;line-height:80px}.v2 .te{font-size:62px;line-height:82px}.v3 .w{width:72%}.v3 .te{font-size:62px}.v3 .en{font-size:36px}.v3 em{width:28%;text-align:center;font:800 46px Arial}`;
const places = [['సుచిత్ర', 'SUCHITRA'], ['కొంపల్లి', 'KOMPALLY'], ['మేడ్చల్', 'MEDCHAL'], ['బోయిన్‌పల్లి', 'BOWENPALLY'], ['అల్వాల్', 'ALWAL'], ['బొల్లారం', 'BOLARUM'], ['జీడిమెట్ల', 'JEEDIMETLA'], ['కుత్బుల్లాపూర్', 'QUTHBULLAPUR'], ['పేట్ బషీరాబాద్', 'PET BASHEERABAD'], ['సికింద్రాబాద్', 'SECUNDERABAD'], ['నిజామాబాద్', 'NIZAMABAD'], ['దూలపల్లి', 'DULAPALLY']];
const board = ([te, en], i) => `<div class="b"><b>${te}</b><i>${en}</i><u>${i % 2 ? '&#8594;' : '&#8593;'}</u></div>`;
const css2 = `*{margin:0;box-sizing:border-box}body{width:2048px;background:#0a5c36}.g{display:grid;grid-template-columns:repeat(2,1024px)}.b{height:341.33px;background:#0a6a3c;color:#fff;border:12px solid #fff;border-radius:34px;outline:8px solid #0a6a3c;outline-offset:-20px;padding:34px 50px;position:relative;font-family:"Nirmala UI"}.b b{display:block;font-size:104px;line-height:130px;white-space:nowrap}.b i{font:700 76px/90px "Arial Narrow",Arial}.b u{position:absolute;right:46px;top:90px;font:900 150px/150px Arial;text-decoration:none}`;
const dial = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="-512 -512 1024 1024"><circle r="512" fill="#ece8da"/><circle r="492" fill="none" stroke="#222" stroke-width="6"/>${Array.from({ length: 61 }, (_, i) => { const a = (-130 + i * (260 / 60)) * Math.PI / 180, big = i % 5 === 0, r = big ? 400 : 430; return `<line x1="${Math.sin(a) * r}" y1="${-Math.cos(a) * r}" x2="${Math.sin(a) * 472}" y2="${-Math.cos(a) * 472}" stroke="#15161a" stroke-width="${big ? 13 : 5}"/>` + (big && i % 10 === 0 ? `<text x="${Math.sin(a) * 325}" y="${-Math.cos(a) * 325 + 28}" font-family="Arial Narrow,Arial" font-weight="700" font-size="82" text-anchor="middle" fill="#15161a">${i * 2}</text>` : ''); }).join('')}<text y="-110" font-family="Arial" font-size="46" text-anchor="middle" fill="#333">km/h</text><rect x="-120" y="150" width="240" height="70" rx="8" fill="#15161a"/><text y="203" font-family="Consolas" font-size="56" letter-spacing="8" text-anchor="middle" fill="#eee">027418</text></svg>`;
const pages = { signs: [4096, 4096, `<style>${css}</style><div class="g">${Array.from({ length: 64 }, (_, i) => sign(i)).join('')}</div>`], boards: [2048, 2048, `<style>${css2}</style><div class="g">${places.map(board).join('')}</div>`], dial: [1024, 1024, `<style>*{margin:0}svg{display:block}body{background:#ece8da}</style>${dial}`] };
const edge = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Google/Chrome/Application/chrome.exe'].find(fs.existsSync), tmp = fs.mkdtempSync(path.join(process.env.TEMP, 'signs-'));
for (const [k, [w, h, html]] of Object.entries(pages)) { const f = path.join(tmp, k + '.html'); fs.writeFileSync(f, '<!doctype html><meta charset="utf-8">' + html); execFileSync(edge, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', `--user-data-dir=${path.join(tmp, 'p')}`, `--window-size=${w},${h}`, `--screenshot=${path.join(tmp, k + '.png')}`, pathToFileURL(f).href], { stdio: 'ignore', timeout: 40000 }); execFileSync('ffmpeg', ['-v', 'error', '-y', '-i', path.join(tmp, k + '.png'), '-vf', `crop=${w}:${h}:0:0`, '-q:v', '2', path.join(OUT, k + '.jpg')]); console.log(k, fs.statSync(path.join(OUT, k + '.jpg')).size); }
