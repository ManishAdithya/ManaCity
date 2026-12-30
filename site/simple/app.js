(() => {
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const still = matchMedia('(prefers-reduced-motion:reduce)').matches, thrifty = navigator.connection && navigator.connection.saveData;
const phone = document.documentElement.classList.contains('phone');

// The bar shows its logo and button once the start menu is out of sight.
const bar = $('#bar');
new IntersectionObserver(([e]) => bar.classList.toggle('on', !e.isIntersecting), { rootMargin: '-90px 0px 0px' }).observe($('.menu'));

// Suchitra in four lights. All four films show the same traffic, so a new light takes over at the same moment.
const scene = $('#scene'), films = {};
let now = 'sunset';
const layer = t => {
  if (films[t]) return films[t];
  let el;
  if (still || thrifty) { el = $(`[data-t=${t}]`, scene) || Object.assign(new Image(), { src: `../img/${t}.webp`, alt: '' }); }
  else { el = Object.assign(document.createElement('video'), { src: `../video/${t}.mp4`, muted: true, loop: true, playsInline: true, preload: 'auto' }); el.setAttribute('muted', ''); el.setAttribute('playsinline', ''); }
  if (!el.isConnected) scene.append(el);
  return films[t] = el;
};
const light = async t => {
  now = t; const el = layer(t), old = $$('.on', scene).filter(e => e !== el);
  if (el.play) {
    const lead = old.find(e => e.play && !e.paused);
    if (el.readyState < 3) await new Promise(r => { el.addEventListener('canplay', r, { once: true }); setTimeout(r, 6000); });
    if (now !== t) return;
    if (lead) el.currentTime = (lead.currentTime + .05) % (el.duration || 11);
    try { await el.play(); } catch { /* the phone saves power: the still picture stays */ }
    if (now !== t) return;
    if (el.readyState < 2) { el.remove(); delete films[t]; const im = Object.assign(new Image(), { src: `../img/${t}.webp`, alt: '' }); scene.append(im); films[t] = im; requestAnimationFrame(() => im.classList.add('on')); old.forEach(e => e.classList.remove('on')); return; }
  } else if (!el.complete) await new Promise(r => { el.onload = el.onerror = r; });
  if (now !== t) return;
  scene.append(el); el.offsetWidth; el.classList.add('on');
  setTimeout(() => { if (now === t) old.forEach(e => { e.classList.remove('on'); e.pause && e.pause(); }); }, 1150);
};
addEventListener('load', () => light(now));
$('#time').addEventListener('change', e => light(e.target.value));
new IntersectionObserver(([e]) => { const v = films[now]; if (v && v.play) e.isIntersecting ? v.play().catch(() => {}) : v.pause(); }).observe(scene);

// Trailer
const film = $('#film'), tv = $('#trailerVideo');
$('#play').onclick = () => { tv.src = '../video/trailer.mp4'; tv.controls = true; film.classList.add('playing'); tv.play().catch(() => {}); tv.focus(); };

// Things that arrive when they come into view
const seen = new IntersectionObserver(es => es.forEach(e => {
  if (!e.isIntersecting) return; seen.unobserve(e.target);
  e.target.classList.remove('wait'); e.target.classList.add('seen');
}), { rootMargin: '0px 0px -8%' });
$$('.say h2,.over h2,.life h2,.install h2,.install ol>li,.keys h2,.pc h2,.help h2,.end h2').concat($$('.stones li')).forEach(e => {
  e.classList.add('in'); if (e.getBoundingClientRect().top > innerHeight) e.classList.add('wait');
  if (e.matches('.stones li')) return; seen.observe(e);
});
new IntersectionObserver(([e], o) => { if (e.isIntersecting) { o.disconnect(); $$('.stones li').forEach(l => l.classList.remove('wait')); } }, { rootMargin: '0px 0px -10%' }).observe($('.stones'));
if (!still && !thrifty) { const once = new IntersectionObserver(es => es.forEach(e => { if (e.isIntersecting) { once.unobserve(e.target); e.target.play().catch(() => {}); } }), { threshold: .5 }); $$('[data-once]').forEach(v => once.observe(v)); }

// Download: always the newest published version. The links in the page work without this.
fetch('https://api.github.com/repos/ManishAdithya/ManaCity/releases/latest').then(r => r.ok ? r.json() : null).then(r => {
  const a = r && r.assets.find(a => /win-x64\.zip$/.test(a.name)); if (!a) return;
  $$('[data-get]').forEach(l => l.href = a.browser_download_url);
  $$('[data-size]').forEach(l => l.textContent = Math.round(a.size / 1e6) + ' MB'); $$('[data-ver]').forEach(l => l.textContent = r.tag_name.replace(/^v/, ''));
  if (a.digest) $('[data-hash]').textContent = a.digest.replace('sha256:', '');
}).catch(() => {});
$$('[data-get]').forEach(l => l.addEventListener('click', () => {
  const s = $('#started'); s.hidden = false; s.innerHTML = 'Your download has started. While you wait, here is what to do next. <a href="' + l.href + '">Nothing happened? Try again</a>';
  setTimeout(() => $('#install').scrollIntoView(), 500);
}));
$$('[data-send]').forEach(b => b.onclick = async () => {
  const url = 'https://chowrastha.vercel.app/', say = (t, s) => { b.textContent = t; $('[data-sent]').textContent = s; };
  if (navigator.share) { try { await navigator.share({ title: 'Chowrastha', text: 'Chowrastha, a free riding game in North Hyderabad. Open this on a Windows PC to download it:', url }); return; } catch (e) { if (e.name === 'AbortError') return; } }
  try { await navigator.clipboard.writeText(url); say('Link copied', 'Paste it into a message or an e-mail to yourself, then open it on your PC.'); } catch { say('chowrastha.vercel.app', 'Open this address on your Windows PC.'); }
});

// Map
const starts = [
  ['Suchitra', 0, 0, '0', 'sunset', 'My Friend’s Circle, the signal, the cup statue and Karachi Bakery'],
  ['Pet Basheerabad', 426, 1700, '2.9', 'petbasheerabad', 'The wide road between Suchitra and Kompally'],
  ['Quthbullapur', -1877, 577, '3.5', 'quthbullapur', 'Shop rows and a street full of autos'],
  ['Kompally', 1480, 4450, '4.7', 'kompally', 'Under the unfinished flyover on the highway'],
  ['Alwal', 3425, 302, '5.0', 'alwal', 'The busy main road, seen over the rooftops'],
  ['Bowenpally', -390, -3800, '5.3', 'bowenpally', 'The highway at night, with the lamps on'],
  ['Jeedimetla', -3839, 3002, '6.4', 'jeedimetla', 'Two lanes, buses and big old trees'],
  ['Bolarum', 4131, 3355, '7.5', 'bolarum', 'The road beside the railway line'],
];
const cv = $('#map'), cx = cv.getContext('2d'), roads = [null, null, null], sign = $('#sign'), card = $('#card');
let cam = { x: 0, y: 1500, s: .05 }, goal = null, pin = { name: 'Suchitra', x: 0, y: 0 }, grow = still ? 1e9 : 0, W = 0, H = 0, dpr = 1, wide = true, raf = 0, shown = false, last = 0;
const fit = () => { dpr = Math.min(devicePixelRatio || 1, 2); W = cv.clientWidth; H = cv.clientHeight; cv.width = W * dpr; cv.height = H * dpr; wide = innerWidth > 1000; };
const home = () => ({ x: 300, y: 1700, s: wide ? H / 14300 : W / 11500 });
const near = (x, y) => ({ x, y, s: wide ? .16 : .1 });
const mid = () => wide ? [W * .665, H * .45] : [W / 2, H * .44];
const draw = t => {
  raf = 0; const dt = Math.min(50, t - last || 16); last = t; let more = false;
  if (goal) { const k = still ? 1 : 1 - Math.exp(-dt / 260); cam.x += (goal.x - cam.x) * k; cam.y += (goal.y - cam.y) * k; cam.s *= Math.pow(goal.s / cam.s, k); if (Math.abs(goal.s / cam.s - 1) < .002 && Math.hypot(goal.x - cam.x, goal.y - cam.y) * cam.s < .4) { cam = { ...goal }; goal = null; } else more = true; }
  if (shown && grow < 14000) { grow += dt * (2.2 + grow / 1500); more = true; }
  const [mx, my] = mid(); cx.setTransform(dpr, 0, 0, dpr, 0, 0); cx.clearRect(0, 0, W, H);
  if (roads[0]) {
    cx.save(); cx.translate(mx, my); cx.scale(cam.s * 2, -cam.s * 2); cx.translate(-cam.x / 2, -cam.y / 2);
    if (grow < 14000) { cx.beginPath(); cx.arc(0, 0, grow / 2, 0, 7); cx.clip(); }
    const px = 1 / (cam.s * 2); cx.lineCap = cx.lineJoin = 'round';
    [['#4a4237', .7], ['#a27a35', 1.3], ['#E9A11B', 2.4]].forEach(([c, w], i) => { cx.strokeStyle = c; cx.lineWidth = w * px * Math.max(1, cam.s / .08); cx.stroke(roads[2 - i]); });
    cx.restore();
  }
  const at = (x, y) => [mx + (x - cam.x) * cam.s, my - (y - cam.y) * cam.s];
  cx.textBaseline = 'middle'; const small = W < 500, taken = [];
  const label = (name, x, y, on) => {
    const [a, b] = at(x, y); if (a < -60 || a > W + 60 || b < -30 || b > H + 30 || Math.hypot(x, y) > grow) return;
    cx.font = `700 ${on ? 21 : small ? 15 : 17}px Anek,sans-serif`; const w = cx.measureText(name).width, h = on ? 34 : 24, up = on ? 34 : 20;
    const box = [a - w / 2 - 9, b - up - h / 2, a + w / 2 + 9, b - up + h / 2]; if (taken.some(o => box[0] < o[2] && box[2] > o[0] && box[1] < o[3] && box[3] > o[1])) return; taken.push(box);
    cx.fillStyle = on ? '#E9A11B' : '#161514e6'; cx.beginPath(); cx.roundRect(a - w / 2 - 9, b - up - h / 2, w + 18, h, 5); cx.fill();
    cx.beginPath(); cx.moveTo(a - 6, b - up + h / 2 - 1); cx.lineTo(a + 6, b - up + h / 2 - 1); cx.lineTo(a, b - 4); cx.fill();
    cx.fillStyle = on ? '#161514' : '#F4EAD5'; cx.fillText(name, a - w / 2, b - up + 2);
    cx.beginPath(); cx.arc(a, b, on ? 5 : 3.5, 0, 7); cx.fillStyle = '#F4EAD5'; cx.fill();
  };
  label(pin.name, pin.x, pin.y, true); starts.forEach(s => s[0] !== pin.name && label(s[0], s[1], s[2]));
  if (more) kick();
};
const kick = () => { if (!raf) raf = requestAnimationFrame(draw); };
const go = (name, x, y, to) => { pin = { name, x, y }; goal = to || near(x, y); last = performance.now(); kick(); };
const pick = i => {
  const s = starts[i]; $$('button', sign).forEach((b, k) => b.setAttribute('aria-pressed', k === i));
  const im = $('img', card); im.src = `../img/${s[4]}.webp`; im.alt = s[0] + ' in the game'; $('b', card).textContent = s[0]; $('figcaption span', card).textContent = s[5];
};
starts.forEach((s, i) => { const li = document.createElement('li'), b = document.createElement('button'); b.type = 'button'; b.append(s[0]); const k = document.createElement('span'); k.textContent = s[3]; b.append(k); b.setAttribute('aria-pressed', i === 0); b.onclick = () => { pick(i); go(s[0], s[1], s[2]); if (!wide) cv.scrollIntoView({ block: 'center' }); }; li.append(b); sign.append(li); });
let places = [];
const words = { hall: 'function hall', food: 'food', sport: 'sports', prayer: 'place of worship', depot: 'bus depot', station: 'railway station', police: 'police', office: 'office', place: 'place', area: 'area' };
const load = async () => {
  try {
    const [r, p] = await Promise.all([fetch('../roads.bin').then(r => r.arrayBuffer()), fetch('../places.json').then(r => r.json())]);
    const v = new Int16Array(r); let i = 0;
    for (let c = 0; c < 3; c++) { const path = new Path2D(); for (let n = v[i++]; n > 0; n--) { const m = v[i++]; for (let k = 0; k < m; k++, i += 2) k ? path.lineTo(v[i], v[i + 1]) : path.moveTo(v[i], v[i + 1]); } roads[c] = path; }
    places = p; await document.fonts.ready; kick();
  } catch { $('.over>p').textContent = 'The map could not be loaded. The places below are still right.'; }
};
new IntersectionObserver(([e], o) => { if (e.isIntersecting) { o.disconnect(); load(); } }, { rootMargin: '900px' }).observe(cv);
new IntersectionObserver(([e], o) => { if (e.isIntersecting) { o.disconnect(); shown = true; last = performance.now(); kick(); } }, { threshold: .25 }).observe(cv);
new ResizeObserver(() => { fit(); if (!goal && pin.name === 'Suchitra') cam = home(); kick(); }).observe(cv);
fit(); cam = home();

const q = $('#q'), hits = $('#hits'), plain = s => s.toLowerCase().normalize('NFD').replace(/[^a-z0-9 ]/g, '');
const choose = p => { hits.replaceChildren(); q.value = p[0]; const i = starts.findIndex(s => s[0] === p[0]); if (i >= 0) pick(i); else {
    let b = 0, d = 1e9; starts.forEach((s, k) => { const e = Math.hypot(s[1] - p[1], s[2] - p[2]); if (e < d) { d = e; b = k; } });
    pick(b); $('b', card).textContent = p[0]; $('figcaption span', card).textContent = `It’s in the game. Start at ${starts[b][0]} (in the picture), ${d < 950 ? Math.max(1, Math.round(d / 100)) * 100 + ' m' : (d / 1000).toFixed(1) + ' km'} away in a straight line.`;
  } go(p[0], p[1], p[2]); if (!wide) cv.scrollIntoView({ block: 'center' }); };
const list = () => {
  const t = plain(q.value).trim(); hits.replaceChildren(); if (!t) return;
  const f = places.map(p => { const n = plain(p[0]), i = n.indexOf(t); return i < 0 && !(words[p[4]] || p[4]).startsWith(t) ? null : [i === 0 ? 0 : i > 0 && n[i - 1] === ' ' ? 1 : i > 0 ? 2 : 3, p[3], p]; }).filter(Boolean).sort((a, b) => a[0] - b[0] || a[1] - b[1]).slice(0, 6);
  if (!f.length) { const li = document.createElement('li'), p = document.createElement('p'); p.textContent = 'Not among the named places. The street may still be there: look for it on the map, or tell us and it may come later.'; li.append(p); hits.append(li); return; }
  f.forEach(([, , p]) => { const li = document.createElement('li'), b = document.createElement('button'), k = document.createElement('small'); b.type = 'button'; b.append(p[0]); k.textContent = words[p[4]] || p[4]; b.append(k); b.onclick = () => choose(p); li.append(b); hits.append(li); });
};
q.addEventListener('input', list); q.addEventListener('focus', () => { if (!places.length) load(); });
$('#find').addEventListener('submit', e => { e.preventDefault(); const b = $('button', hits); if (b) b.click(); q.blur(); });
$('#find').addEventListener('keydown', e => { const b = $$('button', hits), i = b.indexOf(document.activeElement); if (e.key === 'ArrowDown') { e.preventDefault(); (b[i + 1] || b[0])?.focus(); } if (e.key === 'ArrowUp') { e.preventDefault(); i > 0 ? b[i - 1].focus() : q.focus(); } if (e.key === 'Escape') { hits.replaceChildren(); q.focus(); } });
document.addEventListener('click', e => { if (!$('#find').contains(e.target)) hits.replaceChildren(); });
})();
