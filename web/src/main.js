import * as T from 'three';
import { $, $$, clamp, lerp, seg, brake, soft, softer, unpack } from './util.js';
import { U, setLight, makeSky } from './sky.js';
import { Post } from './post.js';
import { City, at, sAt, HALF } from './city.js';
import { glb, Font, gantry, drop, Board, Area, Traffic, Rider } from './things.js';
import { hoardingGeo, propMat, glows } from './props.js';
import { Garage } from './garage.js';
import { Junction, HOLE } from './junction.js';
import { AREAS, page } from './page.js';
import { sound } from './sound.js';

const root = document.documentElement, phone = root.classList.contains('phone'), canvas = $('#c'), Q = new URLSearchParams(location.search);
const q = { keep: [], phone, msaa: 4, bloom: phone ? 4 : 5, dpr: phone ? 2.1 : 1.5, lod: phone ? 80 : 105, cars: phone ? 50 : 80 };
const fail = e => { console.error(e); if (!Q.has('stay')) location.replace('simple/' + location.hash); };

let W = 0, H = 0, wide = 1, tall = false, sc = q.dpr;
const start = async () => {
  const gl = new T.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance', stencil: false }); gl.outputColorSpace = T.LinearSRGBColorSpace; gl.toneMapping = T.NoToneMapping; gl.autoClear = false; gl.setClearColor(0x161514, 1);
  const post = new Post(gl, q), cam = new T.PerspectiveCamera(46, 1, .25, 60000), scene = new T.Scene(), P = page({ phone });
  const big = $('#lvh'), size = force => {
    const w = innerWidth, h = Math.max(innerHeight, big.offsetHeight || 0); if (!force && w === W && Math.abs(h - H) < 2) return; W = w; H = h; tall = W / H < .85; wide = clamp((W / H - .5) / 1.1);
    const most = phone ? 2.0e6 : 2.7e6; let r = Math.min(devicePixelRatio || 1, sc); r = Math.min(r, Math.sqrt(most / (W * H))); gl.setPixelRatio(1); gl.setSize(Math.round(W * r), Math.round(H * r), false); post.size(Math.round(W * r), Math.round(H * r)); cam.aspect = W / H;
  }; size(true);

  // ---------- Load: the city, the letters, the rider and the traffic
  const need = { 'data/city.bin': 840, 'data/roads.bin': 218, 'data/logo.bin': 171, 'data/suchitra.bin': 514, 'data/bike.glb': 859, 'data/rider.glb': 250, 'data/traffic.glb': 174 }, got = {}, all = Object.values(need).reduce((a, b) => a + b); const bar = $('#load i');
  const tellP = (u, k) => { got[u] = k; bar.style.transform = `scaleX(${Math.min(1, Object.values(got).reduce((a, b) => a + b, 0) / all)})`; }, bin = u => unpack(u, n => tellP(u, Math.min(need[u], n / 1000))).then(b => (tellP(u, need[u]), b)), model = u => glb(u).then(b => (tellP(u, need[u]), b));
  const s0 = sAt(112), sLogo = s0 + 56, sBoard = sAt(46) + 470, RUN = sBoard + 50 - s0; q.keep = [[s0 - 40, s0 + 20, 1], [s0 + 225, sBoard + 60, 1]]; const city = new City(q); scene.add(makeSky(), city.g);
  const LANE = 3.1, o0 = at(s0), oL = at(sLogo), oB = at(sBoard), heading = Math.atan2(oL.x - o0.x, -(oL.z - o0.z));
  const bw = 34, bh = bw * 9 / 16, bV = oB.g + HALF + 5 + bw / 2, oBc = at(sBoard, bV), bAz = Math.atan2(oBc.x - at(sBoard - 90, oB.g).x, -(oBc.z - at(sBoard - 90, oB.g).z)), clear = [];
  clear.push([0, 0, HOLE + 2, 0]); for (let i = -6; i < 90; i += 9) clear.push([oBc.x - Math.sin(bAz) * i, oBc.z + Math.cos(bAz) * i, 15 + (i < 12 ? 6 : 0), 0]); for (let i = 12; i < 420; i += 12) clear.push([oBc.x + Math.sin(bAz) * i, oBc.z - Math.cos(bAz) * i, 16, Math.min(60, 5 + i * .22)]);
  const [bCity, bRoads, bLogo, gBike, gRider, gTraffic, bJun, tJun] = await Promise.all([bin('data/city.bin'), bin('data/roads.bin'), bin('data/logo.bin'), model('data/bike.glb'), model('data/rider.glb'), model('data/traffic.glb'), bin('data/suchitra.bin'), new T.TextureLoader().loadAsync('data/suchitra.webp')]);
  city.roads(bRoads); city.buildings(bCity, clear);

  // Light for the painted metal: the evening sky itself
  const pm = new T.PMREMGenerator(gl), envs = [0, 1.9].map(t => { setLight(t, heading, .09); const s = new T.Scene(); s.add(makeSky()); const g = new T.Mesh(new T.CircleGeometry(40, 24).rotateX(-Math.PI / 2).translate(0, -1.6, 0), new T.MeshBasicMaterial({ color: new T.Color().setRGB(.05, .035, .025) })); s.add(g); return pm.fromScene(s, 0, .1, 100).texture; });
  const key = new T.DirectionalLight(0xffa455, 3), hemi = new T.HemisphereLight(0x8a7fa8, 0x5a3820, 1.0), lampL = new T.PointLight(0xffa04a, 0, 26, 1.6); scene.add(key, key.target, hemi, lampL);
  const rider = new Rider(gBike, gRider), traffic = new Traffic(gTraffic, scene, q.cars); scene.add(rider.g); const junction = new Junction(bJun, tJun, city, traffic); scene.add(junction.g);
  const TALL = 10.8, font = new Font(bLogo), logo = gantry(font, sLogo, 1, at(s0 - 4, oL.g + LANE), TALL, 6.5); scene.add(logo);

  // ---------- The hoarding that turns: Suchitra filmed in the game, in four lights
  const board = new Board(bw, bh, 20), bg = new T.Group(), by = 17.5; bg.position.set(oBc.x, 0, oBc.z); bg.rotation.y = -bAz; const bf = new T.Mesh(hoardingGeo(bw, bh, by, 2.2), propMat({ gloss: .4, emi: 5 })); bf.frustumCulled = false; bf.renderOrder = 10; board.mesh.position.set(0, by, 1.2); const bl = glows(5); for (let i = 0; i < 5; i++) bl.put(i, (i - 2) * bw / 5, by + bh / 2 + 1.3, 3.1, 1.2, .72, .30, 4.2); bl.sent(); bg.add(bf, board.mesh, bl); scene.add(bg);
  const back = bf.geometry.clone(); const films = ['morning', 'sunset', 'night', 'monsoon'].map(n => ({ n })); const film = (i, live) => {
    const f = films[i]; if (!f) return; if (!f.tex) { const im = new T.TextureLoader().load(`img/${f.n}.webp`); im.generateMipmaps = false; im.minFilter = T.LinearFilter; f.tex = im; } if (!live || f.v) return f.tex;
    const v = f.v = Object.assign(document.createElement('video'), { muted: true, loop: true, playsInline: true, preload: 'auto', src: `video/${f.n}-hd.mp4` }); v.setAttribute('muted', ''); v.setAttribute('playsinline', ''); const go = () => { if (f.on) return; f.on = 1; const t = new T.VideoTexture(v); t.minFilter = t.magFilter = T.LinearFilter; t.generateMipmaps = false; f.tex = t; }; if (v.requestVideoFrameCallback) v.requestVideoFrameCallback(go); else v.addEventListener('timeupdate', go, { once: true }); return f.tex;
  }; film(0);
  const play = (list) => films.forEach((f, i) => { if (!f.v) return; const on = list.includes(i); if (on && f.v.paused) { const lead = films.find((x, k) => x.v && !x.v.paused && k !== i); if (lead) try { f.v.currentTime = lead.v.currentTime; } catch { /* not ready */ } f.v.play().catch(() => {}); } else if (!on && !f.v.paused) f.v.pause(); });

  // ---------- The areas
  const areas = []; let aFont = null; const wantAreas = () => { if (aFont) return; aFont = unpack('data/areas.bin').then(b => { const f = new Font(b); AREAS.slice(1).forEach(a => { const s = new Area(f, a, tall); scene.add(s.g); areas.push(s); }); }).catch(console.error); };
  const garage = new Garage(gl, q); let gLoad = 0; const wantGarage = () => { if (!gLoad) { gLoad = 1; garage.load(gBike).then(warm).catch(console.error); } };
  // The garage is sent to the graphics card bit by bit before it is needed, so that the page does not stumble there
  const warm = async () => {
    const all = f => { const off = []; garage.scene.traverse(o => { if (!o.visible) { off.push(o); o.visible = true; } }); const r = f(); off.forEach(o => { o.visible = false; }); return r; }, pics = new Set();
    await all(() => gl.compileAsync(garage.scene, garage.cam)); garage.scene.traverse(o => { for (const m of [o.material].flat()) if (m) for (const k of ['map', 'normalMap', 'roughnessMap', 'metalnessMap', 'emissiveMap', 'aoMap']) if (m[k]) pics.add(m[k]); });
    for (const t of pics) { gl.initTexture(t); await new Promise(requestAnimationFrame); }
    const rt = new T.WebGLRenderTarget(8, 8); all(() => { const cull = []; garage.scene.traverse(o => { if (o.frustumCulled) { cull.push(o); o.frustumCulled = false; } }); gl.setRenderTarget(rt); gl.render(garage.scene, garage.cam); gl.setRenderTarget(null); cull.forEach(o => { o.frustumCulled = true; }); }); rt.dispose();
  };

  // Beam of light over the place that was searched
  const beam = new T.Mesh(new T.CylinderGeometry(1, 1, 1, 32, 1, true).translate(0, .5, 0), new T.ShaderMaterial({ transparent: true, depthWrite: false, side: T.DoubleSide, blending: T.AdditiveBlending, uniforms: { k: { value: 0 }, top: { value: 1e5 } }, vertexShader: 'varying float y;varying vec3 n,v;void main(){y=position.y;vec4 m=modelViewMatrix*vec4(position,1.);n=normalMatrix*normal;v=-m.xyz;gl_Position=projectionMatrix*m;}', fragmentShader: 'uniform float k,top;varying float y;varying vec3 n,v;void main(){float f=abs(dot(normalize(n),normalize(v)));gl_FragColor=vec4(vec3(1.,.60,.16)*k*pow(max(1.-y,0.),1.4)*(.35+f*f*1.3)*(1.-smoothstep(top-120.,top,gl_FragCoord.y)),1.);}' })); beam.renderOrder = 25; beam.frustumCulled = false; scene.add(beam);
  const rings = new T.Mesh(new T.PlaneGeometry(2, 2).rotateX(-Math.PI / 2), new T.ShaderMaterial({ transparent: true, depthWrite: false, depthTest: false, blending: T.AdditiveBlending, uniforms: { k: { value: 0 }, t: U.uTime }, vertexShader: 'varying vec2 u;void main(){u=uv*2.-1.;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', fragmentShader: 'uniform float k,t;varying vec2 u;void main(){float r=length(u);float a=0.;for(int i=0;i<3;i++){float p=fract(t*.38+float(i)/3.);a+=exp(-pow((r-p)*26.,2.))*(1.-p);}gl_FragColor=vec4(vec3(1.,.62,.18)*(a+exp(-r*r*60.))*k*step(r,1.),1.);}' })); rings.renderOrder = 24; scene.add(rings);

  // ---------- Where the camera is, for each part of the page
  const V = { p: new T.Vector3(), az: 0, pitch: 0, roll: 0, fov: 46, day: 0, sun: heading, warp: 0, fog: 0 }, tmp = {}, a3 = new T.Vector3(), b3 = new T.Vector3(), near = (a, r) => { while (a - r > Math.PI) a -= 2 * Math.PI; while (r - a > Math.PI) a += 2 * Math.PI; return a; };
  const lookAt = (v, x, y, z) => { const dx = x - v.p.x, dz = z - v.p.z; v.az = Math.atan2(dx, -dz); v.pitch = Math.atan2(y - v.p.y, Math.hypot(dx, dz)); };
  const rideD = p => { const t = clamp((p - .05) / .95); return RUN * (t < .35 ? t * t / .35 * .5 / .825 * 1.0 : (t - .175) / .825); };
  const boardView = () => { const f = Math.tan((tall ? 62 : 46) * Math.PI / 360), d = Math.min(bh / 2 / f, bw / 2 / (f * W / H)) * .965; return d; };
  // offsets from the rider: [p, right, up, back, look right, look up, look ahead]
  const KEYS = [[0, -1.75, 1.05, 4.7, 2.2, 7.7, 62], [.10, -1.75, 1.05, 4.7, 2.2, 7.7, 62], [.22, -1.7, .85, 5.2, .6, 6.5, 40], [.34, -3.1, .75, 1.0, .6, 1.1, 1.2], [.44, 1.2, 1.15, -4.2, 0, 1.05, .2], [.53, -2.9, .95, .6, .5, 1.1, 2.0], [.66, -.6, 3.4, 8.5, -.5, 2.6, 26], [.78, .4, 5.5, 10.5, -6, 5.5, 52]];
  const KTALL = [[0, -.2, 1.25, 6.6, 8.2, -1.2, 78], [.10, -.2, 1.25, 6.6, 8.2, -1.2, 78], [.20, -.6, 1.3, 6.4, .2, 1.9, 10], [.27, -2.4, 1.3, 5.6, 0, 1.2, .6], [.34, -3.9, 1.35, 2, 0, 1, 0], [.40, -3.8, 1.3, -2.4, 0, 1, 0], [.45, -2.3, 1.1, -4.8, 0, 1.05, .2], [.50, -3.8, 1.3, -2.4, 0, 1, 0], [.56, -4.2, 1.5, 1.8, 0, 1.1, 0], [.62, -2, 2.6, 7, 0, 1.8, 5], [.69, -.4, 3.8, 9.5, -.3, 2.6, 26], [.78, .3, 5.8, 11.5, -5, 6, 52]];
  const keyAt = p => { const K = tall ? KTALL : KEYS; let i = 0; while (i < K.length - 2 && p > K[i + 1][0]) i++; const a = K[i], b = K[i + 1], t = clamp((p - a[0]) / (b[0] - a[0])), A = K[Math.max(0, i - 1)], B = K[Math.min(K.length - 1, i + 2)], r = []; for (let k = 1; k < 7; k++) { const m0 = i ? (b[k] - A[k]) / (b[0] - A[0]) * (b[0] - a[0]) : 0, m1 = i < K.length - 2 ? (B[k] - a[k]) / (B[0] - a[0]) * (b[0] - a[0]) : 0, t2 = t * t, t3 = t2 * t; r.push((2 * t3 - 3 * t2 + 1) * a[k] + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * b[k] + (t3 - t2) * m1); } return r; };
  const fwd = (az, o = new T.Vector3()) => o.set(Math.sin(az), 0, -Math.cos(az));
  const boardPose = (v, d) => { fwd(bAz, a3); v.p.set(oBc.x - a3.x * (d - 1.4), by, oBc.z - a3.z * (d - 1.4)); v.az = bAz; v.pitch = 0; };
  const ride = (v, p) => {
    const d = rideD(p), o = at(s0 + d, 0, tmp), a = o.g + LANE, r = at(s0 + d, a, {}), k = keyAt(Math.min(p, .78)), px = r.x - r.tz * k[0] - r.tx * k[2], pz = r.z + r.tx * k[0] - r.tz * k[2]; v.p.set(px, k[1], pz); lookAt(v, r.x - r.tz * k[3] + r.tx * k[5], k[4], r.z + r.tx * k[3] + r.tz * k[5]); v.fov = tall ? 62 : 46; v.roll = 0; v.day = .02 + p * .10; v.sun = heading; v.warp = .05 * Math.sin(Math.PI * seg(p, .5, .8));
    const w = softer(seg(p, .70, 1)); if (w > 0) { const q0 = v.p.clone(), az = v.az, pi = v.pitch, B = { p: new T.Vector3() }; boardPose(B, boardView()); a3.copy(B.p).addScaledVector(fwd(bAz, b3), -46); a3.y = by - 2; const u = 1 - w; v.p.set(0, 0, 0).addScaledVector(q0, u * u).addScaledVector(a3, 2 * u * w).addScaledVector(B.p, w * w); v.az = lerp(az, near(bAz, az), soft(seg(w, 0, .75))); v.pitch = lerp(pi, 0, soft(seg(w, 0, .75))); v.warp = .10 * Math.sin(Math.PI * w); v.day = lerp(v.day, .15, w); }
    return d;
  };
  const inside = (v, p) => { const e = softer(seg(p, .88, 1)); boardPose(v, boardView()); if (tall) { const s = lerp(0, lerp(-.19, .13, soft(seg(p, .18, .72))), softer(seg(p, 0, .10))) * bw * (1 - e); fwd(bAz, a3); v.p.x -= a3.z * s; v.p.z += a3.x * s; } v.fov = tall ? 62 : 46; v.roll = 0; v.day = .15; v.sun = heading; v.warp = .16 * Math.sin(Math.PI * e); if (e > 0) { fwd(bAz, a3); v.p.addScaledVector(a3, e * (boardView() + 60)); v.p.y = by + e * e * 46; v.pitch = -.05 * e; } };
  const STOPS = [], stops = () => { STOPS.length = 0; const b = {}; b.p = new T.Vector3(); boardPose(b, boardView()); fwd(bAz, a3); b.p.addScaledVector(a3, boardView() + 60); b.p.y = by + 46; STOPS.push({ p: b.p, az: bAz, pitch: -.05, day: .15 }); for (const a of AREAS.slice(1)) { const D = tall ? 330 * Math.max(1, .46 / (W / H)) : 238 * Math.max(1, 1.72 / (W / H)), h = tall ? 84 : 58, f = fwd(a.az); STOPS.push({ p: new T.Vector3(a.x - f.x * D, h, a.z - f.z * D), az: a.az, pitch: tall ? .07 : .012, day: a.day }); } }; stops();
  const over = (v, t) => { const f = Math.tan(v.fov * Math.PI / 360), D = Math.max(9600, 4900 / (f * W / H)), pit = tall ? -.98 : -.72, y = Math.sin(-pit) * D, sway = Math.sin(t * .06) * .10; v.p.set((tall ? 150 : -1500) + Math.sin(sway) * D * .4, y, (tall ? -500 : -100) + Math.cos(-pit) * D); v.az = -sway * .5; v.pitch = pit; v.roll = 0; v.day = 1.72; v.sun = .5; v.warp = 0; };
  const travel = (v, A, B, w, lift, z0 = 30) => { const f1 = fwd(A.az, a3), p0 = A.p.clone().addScaledVector(f1, z0), L = p0.distanceTo(B.p), c1 = p0.clone().addScaledVector(f1, L * .36), c2 = B.p.clone().addScaledVector(fwd(B.az, b3), -L * .36); c1.y += L * lift; c2.y += L * lift * .8; const u = 1 - w; v.p.set(0, 0, 0).addScaledVector(p0, u * u * u).addScaledVector(c1, 3 * u * u * w).addScaledVector(c2, 3 * u * w * w).addScaledVector(B.p, w * w * w); v.az = lerp(A.az, B.az, soft(w)); v.pitch = lerp(A.pitch, B.pitch, w) - .30 * Math.pow(Math.sin(Math.PI * w), 1.5); v.roll = -clamp((B.az - A.az) * .26, -.34, .34) * Math.sin(Math.PI * w) ** 2; v.day = lerp(A.day, B.day, soft(w)); v.warp = .13 * Math.sin(Math.PI * w) ** 2; };
  const DW = .20; // half of a stop, in units of the way between two stops
  const fly = (v, u, t) => { v.fov = tall ? 62 : 46; v.roll = 0; const i = Math.min(7, Math.round(u)), e = u - i; if (i > 0 && Math.abs(e) <= DW) { const S = STOPS[i]; v.p.copy(S.p).addScaledVector(fwd(S.az, a3), (e / DW * .5 + .5) * 30); v.az = S.az; v.pitch = S.pitch; v.day = S.day; v.warp = 0; } else { const k = Math.min(6, Math.floor(u)), a = k ? k + DW : 0, w = softer(seg(u, a, k + 1 - DW)); travel(v, STOPS[k], STOPS[k + 1], w, k ? .17 : .10, k ? 30 : 0); } v.sun = v.az + .32; };
  let picked = null, pk = 0, pT = 0;
  const overview = (v, p, t) => { const e = softer(seg(p, 0, .34)), S = STOPS[7], Z = { p: new T.Vector3() }; Z.fov = v.fov = tall ? 62 : 46; over(Z, t); if (e < 1) { fly(v, 7 + DW, t); const u = 1 - e, c = v.p.clone(); c.y += 3600; const az = near(S.az, 0); v.p.multiplyScalar(u * u).addScaledVector(c, 2 * u * e).addScaledVector(Z.p, e * e); v.az = lerp(az, Z.az, soft(e)); v.pitch = lerp(S.pitch, Z.pitch, soft(clamp(e * 1.25))); v.day = lerp(S.day, Z.day, e); v.sun = lerp(near(S.az + .32, .5), .5, e); v.warp = .12 * Math.sin(Math.PI * e); } else Object.assign(v, { az: Z.az, pitch: Z.pitch, roll: 0, day: Z.day, sun: Z.sun, warp: 0 }), v.p.copy(Z.p);
    if (picked && pk > 0) { const w = softer(pk), R = tall ? 900 : 760, an = .35 + (t - pT) * .05, X = picked.x + Math.sin(an) * R, Zz = picked.z + Math.cos(an) * R, n = v.p.clone(), m = { p: a3.set(X, 430, Zz) }; lookAt(m, picked.x, tall ? 190 : 40, picked.z); v.p.lerp(m.p, w); v.az = lerp(v.az, near(m.az, v.az), w); v.pitch = lerp(v.pitch, m.pitch, w); v.warp = Math.max(v.warp, .10 * Math.sin(Math.PI * w)); } };
  const END = sAt(-2500); let endS = END;
  const finale = (v, p, dt) => { endS += 15 * dt; if (endS > sAt(-5000)) endS = END; const o = at(endS, 0, tmp), r = at(endS, o.g + LANE, {}), k = tall ? [-.35, 1.5, 6.8, 1.2, .9, 26] : [-2.2, 1.35, 5.2, 2.6, 3.0, 24], x = Math.sin(U.uTime.value * .21) * .5; v.p.set(r.x - r.tz * (k[0] + x) - r.tx * k[2], k[1], r.z + r.tx * (k[0] + x) - r.tz * k[2]); lookAt(v, r.x - r.tz * k[3] + r.tx * k[5], k[4], r.z + r.tx * k[3] + r.tz * k[5]); v.fov = tall ? 62 : 46; v.roll = 0; v.day = lerp(1.75, .12, soft(seg(p, .15, .95))); v.sun = Math.atan2(r.tx, -r.tz); v.warp = 0; };

  // On upright screens the picture moves (and steps back a little) until the rider, the board or the place stands between the bar and the words
  const fit = (a, b, lo, hi) => { const z = clamp((hi - lo) / ((b - a) * H), .6, 1); return [z, H / 2 + ((a + b) / 2 - .5) * H * z - (lo + hi) / 2]; }, mix2 = (a, b, k) => [lerp(a[0], b[0], k), lerp(a[1], b[1], k)], FULL = [1, 0];
  const framing = (which, p) => { const R = P.room, t = R.bar, cap = fit(.335, .625, t, R.cap - 16);
    if (which === 'top') return mix2(mix2(fit(.265, .665, t, R.hero - 8), fit(.31, .71, t, R.say - 10), soft(seg(p, .055, .24))), FULL, softer(seg(p, .70, .92)));
    if (which === 'places') return mix2(FULL, cap, softer(seg(p, 0, .10)));
    if (which === 'map') return mix2(mix2(cap, fit(.20, .80, R.ask - 40, R.facts), softer(seg(p, 0, .30))), fit(.46, .72, R.found + 24, innerHeight - 40), softer(pk));
    if (which === 'end') return fit(.43, .70, t, R.last - 10); return FULL; };

  // ---------- Parts of the page
  const el = Object.fromEntries(['top', 'game', 'places', 'map', 'rides', 'end'].map(i => [i, $('#' + i)])), box = {}; const measure = () => { const h = innerHeight; for (const k in el) { const r = el[k].getBoundingClientRect(); box[k] = [r.top + scrollY, Math.max(1, r.height - h), r.height]; } P.measure(); };
  let sy = scrollY, last = performance.now(), born = 0, intro = 0, dist = 0, slow = 0, frames = 0, ptx = 0, pty = 0, mx = 0, my = 0, lit = -1, steps = 0; const prog = k => (sy - box[k][0]) / box[k][1];
  addEventListener('resize', () => { const t0 = tall; size(); measure(); stops(); setGantry(); if (t0 !== tall) clearWay(); }); new ResizeObserver(measure).observe(document.body); addEventListener('pointermove', e => { if (e.pointerType === 'mouse') { ptx = e.clientX / W * 2 - 1; pty = e.clientY / H * 2 - 1; } }, { passive: true });
  P.garage(garage); P.on.pick = a => { picked = a ? { x: a.x, z: a.z, name: a.name } : null; pT = U.uTime.value; pk = Math.min(pk, .0); }; P.on.snap = () => { sy = scrollY; };
  const project = (x, y, z) => { b3.set(x, y, z).project(cam); return b3.z < 1 ? [(b3.x * .5 + .5) * W, (.5 - b3.y * .5) * H] : null; };
  const lightUp = day => { const n = clamp(day / 1.9); scene.environment = envs[day > 1.2 ? 1 : 0]; scene.environmentIntensity = day > 1.2 ? 1.6 : 1.15 - .5 * n; key.color.setRGB(U.uKey.value.x, U.uKey.value.y, U.uKey.value.z); key.intensity = 2.4; hemi.intensity = lerp(1.5, .35, n); };
  const fitLogo = () => { const d = 58, f = Math.tan((tall ? 62 : 46) * Math.PI / 360), wv = 2 * d * f * W / H, z = tall && P.room ? framing('top', 0)[0] : 1, s = clamp(wv * (tall ? .90 / z : .76) / logo.word.w, 1.6, 12); return s; };
  // the gantry is made once for this window; when the shape of the window changes a lot it is made again
  let gant = logo, gs = 0; const setGantry = () => { const s = fitLogo(); if (Math.abs(s - gs) < .25) return; gs = s; const g = gantry(font, sLogo, s, at(s0 - 4, oL.g + LANE), TALL, 6.5); scene.remove(gant); gant = g; scene.add(g); };

  const frame = now => {
    requestAnimationFrame(frame); const raw = now - last; last = now; if (document.hidden) return; const dt = Math.min(.05, raw / 1000), t = U.uTime.value += dt; sy += (scrollY - sy) * (1 - Math.exp(-dt * 8.5)); if (Math.abs(scrollY - sy) < .3) sy = scrollY;
    intro += dt; mx += (ptx - mx) * (1 - Math.exp(-dt * 3)); my += (pty - my) * (1 - Math.exp(-dt * 3)); P.tick(sy, t, dt);
    const pr = prog('rides'), inG = pr > .085 && sy < box.rides[0] + box.rides[2] - 2, vis = P.open(sy); if (!vis) { play([]); P.labels(0); return; }
    const pe = prog('end'), pt = prog('top'), pg = prog('game'), pp = prog('places'), pm2 = prog('map'); let which = 'top', d = 0;
    if (sy + innerHeight > box.rides[0] - innerHeight * 2) wantGarage(); if (sy > box.top[1] * .35) wantAreas(); if (pt > .30 && pg < 1) { film(0, 1); film(1, 1); if (pg > .08) film(2, 1); if (pg > .30) film(3, 1); }
    if (inG) { garage.update(pr, t, dt, W / H, { mx, my }, P, H); post.u.uWarp.value = 0; post.u.uB.value = .07; post.u.uVig.value = 1; post.render(garage.scene, garage.cam); play([]); P.labels(0); return meter(raw); }
    // the city wakes up from Suchitra outwards
    const gr = softer(clamp(intro / 3.4)); U.uGrow.value = sy > innerHeight * 1.5 ? 20000 : Math.max(U.uGrow.value === 20000 ? 20000 : 0, lerp(30, 9000, gr * gr) + (gr >= 1 ? 11000 : 0));
    if (sy > box.end[0] - innerHeight * 1.05) { which = 'end'; finale(V, clamp(pe), dt); } else if (pm2 >= 0) { which = 'map'; overview(V, clamp(pm2), t); } else if (pp >= 0) { which = 'places'; fly(V, clamp(pp) * (7 + DW), t); } else if (pg >= 0) { which = 'game'; inside(V, clamp(pg)); } else { d = ride(V, clamp(pt)); }
    pk = clamp(pk + (picked && which === 'map' ? dt / 2.6 : -dt / 1.2)); const k = which === 'end' ? .4 : which === 'top' ? 1 : which === 'game' ? .25 : which === 'map' ? .15 : .5;
    cam.fov = V.fov; cam.position.copy(V.p); const sh = which === 'top' ? 1 - seg(pt, .8, 1) : 1; fwd(V.az, a3); cam.position.x += -a3.z * mx * .35 * k * sh; cam.position.z += a3.x * mx * .35 * k * sh; cam.position.y += -my * .16 * k * sh; cam.rotation.set(V.pitch - my * .012 * k, -V.az - mx * .022 * k, V.roll, 'YXZ'); if (tall) { const [z, y] = framing(which, which === 'top' ? clamp(pt) : which === 'places' ? clamp(pp) : which === 'map' ? clamp(pm2) : 0); cam.zoom = z; cam.setViewOffset(W, H, 0, y, W, H); } else if (cam.view) { cam.zoom = 1; cam.clearViewOffset(); } cam.updateProjectionMatrix(); cam.updateMatrixWorld();
    if (which === 'top' && intro < 4) { const e = 1 - brake(clamp(intro / 3.6)); cam.position.y += e * 6; cam.rotation.x += e * .05; }
    setLight(V.day, V.sun, which === 'top' ? .10 : .075); U.uFog.value = 1 / (2100 + V.p.y * 5.2); U.uPx.value = 2 * Math.tan(cam.fov * Math.PI / 360) / cam.zoom / post.h; U.uLod.value = q.lod * (1 + V.p.y / 1500); post.u.uWarp.value = phone ? 0 : V.warp; post.u.uB.value = .085; post.u.uVig.value = which === 'game' ? 1 - .75 * Math.min(1, seg(pg, 0, .03) * (1 - seg(pg, .9, 1))) : 1; lightUp(V.day);
    // rider, lamps, traffic
    const s = which === 'end' ? endS : s0 + d, ground = cam.position.y < 420; rider.g.visible = which === 'top' || which === 'end'; const road = rider.g.visible ? s : sNear(cam.position); if (ground) {
      const o = at(s, 0, tmp), r = at(s, o.g + LANE), nd = which === 'end' ? endS : d, v = (nd - dist) / Math.max(dt, .001); dist = nd; if (rider.g.visible) { rider.v = lerp(rider.v, clamp(v, -30, 40), 1 - Math.exp(-dt * 6)); const a = at(s + 6), b = at(s - 6), turn = (Math.atan2(a.tx, -a.tz) - Math.atan2(b.tx, -b.tz)) / 12; rider.update(dt, t, r, nd, -turn * 60 * .5); city.uBike.value.set(r.x + r.tx * .9, r.z + r.tz * .9, r.tx, r.tz); city.uHead.value = .35 + .65 * U.uNight.value; const nl = Math.round((s - 18) / 36) * 36 + 18, lp = at(nl, o.g - HALF + 3.4); lampL.position.set(lp.x, 9.5, lp.z); lampL.intensity = 90 * U.uLamp.value; key.position.copy(rider.g.position).addScaledVector(U.uSun.value, 60); key.position.y += 6; key.target.position.copy(rider.g.position); P.speed(which === 'top' ? Math.abs(rider.v) * 3.6 : 0); sound.engine(Math.abs(rider.v)); } else { city.uHead.value = 0; sound.engine(-1); }
      traffic.update(dt, road, cam.position, rider.g.visible ? r : null);
    }
    traffic.gl.visible = traffic.sh.visible = ground; for (const n in traffic.im) traffic.im[n].visible = ground;
    // letters fall into place one by one, a band of light runs over them now and then
    drop(gant.word, seg(intro, 1.5, 4.0), 34); gant.word.mat.uniforms.uSweep.value = -1.5 + 3 * ((t * .16) % 1.7); gant.visible = V.p.y < 700; gant.glow.material.uniforms.uAll.value = seg(intro, 1.4, 2.2) * (.5 + .7 * U.uNight.value);
    // board
    const f = which === 'game' ? pg : 0, turn = brake(0) + [.20, .43, .66].reduce((a, x) => a + seg(f, x, x + .115), 0), st = Math.min(2, Math.floor(turn - .0001 < 0 ? 0 : turn - .0001)); board.u.uTurn.value = Math.min(turn, 2.99999); board.u.uStep.value = Math.min(st, 2); board.u.tA.value = film(st) || null; board.u.tB.value = film(st + 1) || null; board.u.uOpen.value = which === 'game' ? softer(seg(pg, .88, 1)) : which === 'top' ? 0 : 1; board.u.uLine.value = which === 'top' ? 1 - .75 * seg(pt, .85, 1) : .25 + .75 * Math.max(...[.20, .43, .66].map(x => Math.sin(Math.PI * seg(f, x - .01, x + .125)))); board.u.uRain.value = seg(f, .74, .80) * (1 - seg(f, .88, .93)); bg.visible = V.p.y < 420 && which !== 'end';
    const near2 = which === 'game' || (which === 'top' && pt > .3); play(near2 ? (turn >= 2.999 ? [3] : turn % 1 > 0 ? [st, st + 1] : [Math.round(turn), Math.min(3, Math.round(turn) + 1)]) : []);
    // areas
    const u = which === 'places' ? clamp(pp) * (7 + DW) : which === 'map' ? 7 + DW + pm2 * 6 : which === 'end' ? 99 : 0; areas.forEach((a, i) => { const e = u - (i + 1); if (Math.abs(e) < 1.4) a.load(); a.set(e < -.62 || e > .7 ? 0 : seg(e, -.52, -.06), t); });
    const bk = which === 'map' ? softer(seg(pk, .55, 1)) : 0; beam.visible = rings.visible = bk > 0; if (bk > 0) { beam.position.set(picked.x, 0, picked.z); beam.scale.set(9, 900 * bk, 9); beam.material.uniforms.k.value = .55 * bk; beam.material.uniforms.top.value = tall ? (H - P.room.found - 6) / H * post.h : 1e5; rings.position.set(picked.x, .5, picked.z); rings.scale.setScalar(150); rings.material.uniforms.k.value = .55 * bk; }
    P.labels(which === 'map' ? seg(pm2, .30, .40) * (1 - seg(pr, -.05, -.004)) : 0, project, picked, pk);
    city.update(cam); junction.update(cam); post.render(scene, cam); meter(raw);
  };
  const clearWay = () => { const v = { p: new T.Vector3() }, way = []; for (let p = .10; p < .98; p += .006) { const d = ride(v, p), r = at(s0 + d, at(s0 + d, 0, tmp).g + LANE, {}); way.push([v.p.x, v.p.z]); if (p > .22 && p < .64) for (const k of [.3, .6]) way.push([lerp(v.p.x, r.x, k), lerp(v.p.z, r.z, k)]); } junction.open(way, !tall); };
  const sNear = p => sAt(clamp(p.z, -5380, 580));
  // When the pictures come too slowly, fewer dots are drawn, step by step. When it was only a short jam, the sharp picture comes back
  const lod0 = q.lod, sc0 = Math.min(q.dpr, devicePixelRatio || 1), level = n => { steps = n; if (phone) { sc = [2.1, 1.85, 1.65, 1.65, 1.4][n]; post.q.msaa = [4, 4, 2, 0, 0][n]; post.q.bloom = n ? 3 : 4; q.lod = lod0 * .8 ** n; } else { sc = n ? Math.max(.6, sc0 * .84 ** n) : q.dpr; post.q.msaa = n > 1 ? 0 : 4; post.q.bloom = n > 3 ? 3 : 5; q.lod = lod0 * (n > 1 ? .8 : 1) * (n > 3 ? .8 : 1); } size(true); };
  let good = 0, raised = false, missed = 0; const meter = raw => {
    if (raw > 400) return; slow += raw; if (++frames < 45) return; const ms = slow / frames; slow = frames = 0; if (intro < 5) return;
    if (ms > (phone ? 36 : 27)) { good = 0; if (raised) { raised = false; missed++; } if (steps < (phone ? 4 : 6)) level(steps + 1); } else if (steps && missed < 2 && ms < (phone ? 24 : 19)) { if (++good > 4) { good = 0; raised = true; level(steps - 1); } } else good = 0;
  };
  clearWay(); root.classList.add('ready'); measure(); setGantry(); document.fonts?.ready.then(() => { measure(); setGantry(); }); sy = scrollY; if (sy > 100) intro = 5; gl.compile(scene, cam); requestAnimationFrame(t => { last = t; frame(t); }); P.start(); lit = 1;
  window.chowrastha = { gl, post, V, cam, info: () => ({ ms: slow / Math.max(1, frames), dpr: sc, steps, calls: gl.info.render.calls, tris: gl.info.render.triangles, w: post.w, h: post.h }) };
};
start().catch(fail);
