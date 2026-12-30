import * as T from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { MeshoptDecoder } from 'three/addons/libs/meshopt_decoder.module.js';
import { U, SKY } from './sky.js';
import { clamp, lerp, seg, brake, soft, rnd } from './util.js';
import { propMat, glows, merge, bar, truss, box, hoardingGeo } from './props.js';
import { at, LEN, HALF } from './city.js';
import META from './letters.json';

const loader = new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
export const glb = async url => (await loader.loadAsync(url)).scene;

// ---------- Solid letters
const letterMat = () => new T.ShaderMaterial({
  uniforms: { ...U, uOn: { value: 1 }, uSweep: { value: -2 }, uW: { value: 1 } },
  vertexShader: 'varying vec3 vW,vN,vL;varying float vX;void main(){vec4 p=modelMatrix*vec4(position,1.);vW=p.xyz;vN=normalize(mat3(modelMatrix)*normal);vL=normal;vX=position.x;gl_Position=projectionMatrix*viewMatrix*p;}',
  fragmentShader: SKY + `uniform float uOn,uSweep,uW;varying vec3 vW,vN,vL;varying float vX;void main(){vec3 n=normalize(vN),v=normalize(cameraPosition-vW);float fr=pow(1.-max(dot(n,v),0.),4.),front=smoothstep(.75,.97,abs(normalize(vL).z));
    vec3 a=mix(vec3(.80,.345,.022),vec3(.885,.80,.655),front);vec3 c=a*(mix(uGnd,uSkyA*1.4,n.y*.5+.5)+uKey*max(dot(n,uSun),0.));c+=sky(reflect(-v,n))*(.05+.5*fr)*mix(vec3(1.,.7,.35),vec3(1.),front);
    float sw=exp(-pow((vX/uW-uSweep)*7.,2.));c+=a*uOn*mix(.42,.80,front)*(1.+.25*uNight)*(1.+sw*1.3);gl_FragColor=vec4(haze(c,vW),1.);}`,
});
export class Font {
  constructor(buf, files) {
    const [np, nn, ni] = new Int32Array(buf, 0, 4); this.P = new Int16Array(buf, 16, np); this.N = new Int8Array(buf, 16 + np * 2, nn); this.I = new Uint16Array(buf, 16 + np * 2 + nn, ni); this.files = files;
  }
  make(name) {
    const g = new T.Group(), m = letterMat(); let hw = 0, top = -9, low = 9; g.letters = META[name].map(([v, vc, i, ic]) => {
      const p = new Float32Array(vc * 3); let mx = 1e9, Mx = -1e9; for (let k = 0; k < vc * 3; k++) { p[k] = this.P[v * 3 + k] / 1000; if (k % 3 === 0) { mx = Math.min(mx, p[k]); Mx = Math.max(Mx, p[k]); } if (k % 3 === 1) { top = Math.max(top, p[k]); low = Math.min(low, p[k]); } } hw = Math.max(hw, Mx, -mx);
      const q = new T.BufferGeometry(); q.setAttribute('position', new T.BufferAttribute(p, 3)); q.setAttribute('normal', new T.BufferAttribute(this.N.slice(v * 3, (v + vc) * 3), 3, true)); q.setIndex(new T.BufferAttribute(this.I.slice(i, i + ic), 1));
      const o = new T.Mesh(q, m); o.x = (mx + Mx) / 2; o.renderOrder = 12; g.add(o); return o;
    }); g.mat = m; g.w = hw * 2; g.top = top; g.low = low; m.uniforms.uW.value = hw; return g;
  }
}
export const drop = (word, k, high) => word.letters.forEach((l, i) => { const n = word.letters.length, a = i / n * .55, t = brake(seg(k, a, a + .45)); l.visible = k > a; l.position.y = (1 - t) * high; l.rotation.x = (1 - t) * -.9; l.position.z = (1 - t) * high * .35; });

// ---------- The gantry with the name of the game across the highway
export const gantry = (font, s, scale, from, tallY = 18, side = 0) => {
  const g = new T.Group(), o = at(s, side), word = font.make('logo_latin'), hw = word.w * scale / 2, y = tallY; word.scale.setScalar(scale); word.position.set(0, y - word.low * scale + 1.1, 0); g.add(word); g.word = word;
  const st = '#5d574e', leg = Math.max(o.g + HALF + 6.5, hw * .62), parts = [truss([-hw * 1.03, y - 1, -.4], [hw * 1.03, y - 1, -.4], 2, .12, st)];
  for (const x of leg > hw ? [-hw * .92, hw * .92] : [-leg, leg, -hw * .96, hw * .96]) parts.push(truss([x, 0, -.4], [x, y - 2, -.4], 1.7, .11, st), box(x, .4, -.4, 3, .8, 3, '#4b463f'));
  const n = Math.round(hw / 1.6), gl = glows(n * 2 + 2); for (let i = 0; i < n * 2; i++) { const x = (i + .5 - n) * hw / n; parts.push(box(x, y + .25, .95, .22, .22, .22, '#ffc070', 1)); gl.put(i, x, y + .25, 1.05, .8, .42, .12, .85); }
  for (const k of [0, 1]) { const x = (k ? 1 : -1) * hw * .96; parts.push(box(x, y + 1.6, -.4, .3, .5, .3, '#ff2a12', 1)); gl.put(n * 2 + k, x, y + 1.7, -.2, 1, .06, .02, 2); } gl.sent(); g.add(gl); g.glow = gl;
  const f = new T.Mesh(merge(parts), propMat({ gloss: .5, emi: 5 })); f.renderOrder = 10; g.add(f); g.frame = f; g.position.set(o.x, 0, o.z); g.rotation.y = Math.atan2(from.x - o.x, from.z - o.z); return g;
};

// ---------- Pictures and films on hoardings
export const picture = (src, onload) => { const t = new T.TextureLoader().load(src, onload); t.generateMipmaps = true; t.minFilter = T.LinearMipmapLinearFilter; t.anisotropy = 4; return t; };
const RAIN = /* glsl */`
vec2 drops(vec2 p,float t){ // own drops on glass: some stand, some run down
  vec2 o=vec2(0.);for(int l=0;l<2;l++){float z=l==0?7.:13.;vec2 q=p*z;vec2 id=floor(q);vec2 f=fract(q)-.5;float r=h21(id+float(l)*31.);vec2 c=(vec2(h21(id+5.),h21(id+9.))-.5)*.55;float life=fract(t*(.10+.12*r)+r*9.);float rad=.24*r*smoothstep(0.,.12,life)*(1.-smoothstep(.75,1.,life));vec2 d=(f-c)*vec2(1.,.82);float k=length(d)/max(rad,.001);if(k<1.)o+=d/max(rad,.001)*sqrt(1.-k*k)*.055/(float(l)+1.);}
  vec2 q=vec2(p.x*9.,p.y*1.6);float col=floor(q.x),r=h21(vec2(col,4.));q.y+=t*(.35+.5*r)+r*17.;float cell=floor(q.y);float r2=h21(vec2(col,cell));vec2 f=vec2(fract(q.x)-.5,fract(q.y)-.5);f.x-=(r2-.5)*.5+sin(p.y*22.+r*30.)*.07;float hd=length(f*vec2(1.,3.4)-vec2(0.,-.9));if(r2>.45){float k=hd/.26;if(k<1.)o+=vec2(f.x,(f.y+.26))*sqrt(1.-k*k)*.20;float tr=smoothstep(.16,.0,abs(f.x))*step(-.26,f.y)*smoothstep(.5,-.26,f.y);o.x+=f.x*tr*.12;}
  return o;}`;
export class Board {
  constructor(w, h, n) {
    this.w = w; this.h = h; this.n = n; const s = w / n, r = s / (2 * Math.sqrt(3)), P = [], F = [], Q = [], I = []; this.r = r;
    for (let f = 0; f < 3; f++) { const a = f * 2.0944, c = Math.cos(a), k = Math.sin(a), b = P.length / 3; for (const [x, y] of [[-.5, -.5], [.5, -.5], [.5, .5], [-.5, .5]]) { const X = x * s; P.push(X * c + r * k, y * h, -X * k + r * c); F.push(f); Q.push(x + .5, y + .5); } I.push(b, b + 1, b + 2, b, b + 2, b + 3); }
    const g = new T.InstancedBufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array(P), 3)); g.setAttribute('aF', new T.BufferAttribute(new Float32Array(F), 1)); g.setAttribute('aU', new T.BufferAttribute(new Float32Array(Q), 2)); g.setIndex(I); g.setAttribute('iN', new T.InstancedBufferAttribute(new Float32Array(Array.from({ length: n }, (_, i) => i)), 1)); g.instanceCount = n;
    this.u = { ...U, tA: { value: null }, tB: { value: null }, uTurn: { value: 0 }, uStep: { value: 0 }, uOpen: { value: 0 }, uRain: { value: 0 }, uLine: { value: 1 }, uSun2: { value: 1 } };
    this.mesh = new T.Mesh(g, new T.ShaderMaterial({
      uniforms: this.u, side: T.DoubleSide,
      vertexShader: `attribute float aF,iN;attribute vec2 aU;uniform float uTurn,uOpen;varying vec3 vW,vN;varying vec2 vU;varying float vF,vE;
      void main(){float n=${n.toFixed(1)},w=${w.toFixed(3)},s=w/n,k=iN/(n-1.),u=clamp(fract(uTurn)*1.9-k*.9,0.,1.);u=u*u*(3.-2.*u);float a=-(floor(uTurn)+u)*2.0944395-uOpen*(1.5+k*.4);
      float c=cos(a),z=sin(a);vec3 p=vec3(position.x*c+position.z*z,position.y,-position.x*z+position.z*c);float x=(iN+.5-n*.5)*s;float sd=sign(x);p.x+=x+sd*uOpen*uOpen*w*.62;p.z+=uOpen*uOpen*sin(k*9.)*3.;vU=vec2((iN+aU.x)/n,aU.y);vE=aU.x;vF=aF;
      float fa=a+aF*2.0944395;vN=mat3(modelMatrix)*vec3(sin(fa),0.,cos(fa));vec4 q=modelMatrix*vec4(p,1.);vW=q.xyz;gl_Position=projectionMatrix*viewMatrix*q;}`,
      fragmentShader: SKY + RAIN + `uniform sampler2D tA,tB;uniform float uStep,uRain,uLine;varying vec3 vW,vN;varying vec2 vU;varying float vF,vE;
      void main(){vec3 v=normalize(cameraPosition-vW);float f0=mod(uStep,3.),f1=mod(uStep+1.,3.);bool A=abs(vF-f0)<.5,B=abs(vF-f1)<.5;vec2 u=vU;float rn=uRain*(A||B?1.:0.);
      if(rn>.01){vec2 o=drops(vU*vec2(${(w / h).toFixed(3)},1.),uTime);u-=o*rn*vec2(.56,1.)*2.2;}
      vec3 c=A?texture2D(tA,u).rgb:B?texture2D(tB,u).rgb:vec3(.03);c=untone(pow(c,vec3(2.2)));if(rn>.01){vec2 o=drops(vU*vec2(${(w / h).toFixed(3)},1.),uTime);c*=1.+dot(o,vec2(4.,9.))*rn*1.6;}
      float face=max(dot(normalize(vN),v),0.);c*=mix(.10,1.,smoothstep(0.,.9,face));c+=vec3(1.,.8,.5)*pow(1.-face,3.)*.10*uLine;float e=min(vE,1.-vE),fw=fwidth(vE);c*=1.-uLine*.55*(1.-smoothstep(.0,.02+fw,e));gl_FragColor=vec4(c,1.);}`,
    })); this.mesh.frustumCulled = false; this.mesh.renderOrder = 13;
  }
}
const picMat = () => new T.ShaderMaterial({ uniforms: { ...U, t: { value: null }, uOn: { value: 0 } }, vertexShader: 'varying vec2 vU;varying vec3 vW;void main(){vU=uv;vec4 p=modelMatrix*vec4(position,1.);vW=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}', fragmentShader: SKY + 'uniform sampler2D t;uniform float uOn;varying vec2 vU;varying vec3 vW;void main(){vec3 c=untone(pow(texture2D(t,vU).rgb,vec3(2.2)));float l=exp(-pow(abs(fract(vU.x*5.)-.5)*3.2,2.))*smoothstep(.45,1.,vU.y);c*=uOn*(1.+.22*l);gl_FragColor=vec4(mix(c,haze(c,vW),.35),1.);}' });

// ---------- One area of the game: its name in the air and a hoarding with a picture from the game
export class Area {
  constructor(font, a, tall) {
    this.a = a; this.g = new T.Group(); this.g.position.set(a.x, 0, a.z); this.g.rotation.y = -a.az; this.loaded = false; this.k = 0;
    const w = this.word = font.make(a.key), W = tall ? 100 : 134, sc = Math.min(W / w.w, tall ? 20 : 27); this.sc = sc; w.scale.setScalar(sc); const hw = tall ? 104 : 102, hh = hw * 9 / 16; this.hw = hw;
    w.position.set(tall ? 0 : -78, tall ? 150 : 74, 6); w.rotation.y = tall ? 0 : .10; const yb = tall ? 96 : 66, h = this.h = new T.Group(); h.position.set(tall ? 0 : 60, 0, 0); h.rotation.y = tall ? 0 : -.14;
    const m = this.m = propMat({ gloss: .3, emi: 4 }), f = new T.Mesh(hoardingGeo(hw, hh, yb, .5), m); f.renderOrder = 10; f.frustumCulled = false; h.add(f); const p = this.p = new T.Mesh(new T.PlaneGeometry(hw, hh), picMat()); p.position.set(0, yb, .5); p.renderOrder = 13; h.add(p); this.g.add(h, w);
    const low = 74 + w.low * sc, x = w.w * sc / 2; if (!tall) { const t = new T.Mesh(merge([truss([-x * .8, 0, 0], [-x * .8, low, 0], 3, .22, '#6b645a'), truss([x * .8, 0, 0], [x * .8, low, 0], 3, .22, '#6b645a'), truss([-x * 1.02, low - 2, 0], [x * 1.02, low - 2, 0], 3, .2, '#6b645a')]), m); t.position.set(-78, 0, 3); t.rotation.y = .10; t.renderOrder = 10; this.g.add(t); this.t = t; }
    const s = hw / 32, gl = this.gl = glows(5); for (let i = 0; i < 5; i++) gl.put(i, (i - 2) * hw / 5, yb + hh / 2 + 1.2 * s, 2.8 * s, 1, .62, .26, 11); gl.sent(); h.add(gl); this.g.visible = false;
  }
  load() { if (this.loaded) return; this.loaded = true; picture(`img/${this.a.pic}.webp`, t => { this.p.material.uniforms.t.value = t; this.ready = true; }); }
  set(k, time) { this.g.visible = k > 0; if (!this.g.visible) return; drop(this.word, seg(k, 0, .75), 7); const f = seg(k, .35, .8), on = this.ready ? f * (f < 1 ? .6 + .4 * Math.sin(time * 40 + f * 30) : 1) : 0; this.p.material.uniforms.uOn.value = on; this.gl.material.uniforms.uAll.value = f * .9; this.word.mat.uniforms.uSweep.value = -1.6 + 3.4 * ((time * .22) % 1.6); }
}

// ---------- Vehicles on the highway
const bake = o => { const g = new T.BufferGeometry(), s = o.geometry, n = s.attributes.position.count, p = new Float32Array(n * 3), m = new Float32Array(n * 3), c = new Float32Array(n * 4), v = new T.Vector3(), N = new T.Matrix3().getNormalMatrix(o.matrixWorld); for (let i = 0; i < n; i++) { v.fromBufferAttribute(s.attributes.position, i).applyMatrix4(o.matrixWorld).toArray(p, i * 3); v.fromBufferAttribute(s.attributes.normal, i).applyMatrix3(N).normalize().toArray(m, i * 3); const a = s.attributes.color; c.set([a.getX(i), a.getY(i), a.getZ(i), a.itemSize > 3 ? a.getW(i) : 1], i * 4); } g.setAttribute('position', new T.BufferAttribute(p, 3)); g.setAttribute('normal', new T.BufferAttribute(m, 3)); g.setAttribute('color', new T.BufferAttribute(c, 4)); if (s.index) g.setIndex(s.index); return g; };
const SIZE = { auto: [1.4, .75, 1.3], cng: [1.4, .75, 1.3], bus: [5.6, 1.05, 2.6], sedan: [2.15, .65, 1.6], hatch: [1.8, .7, 1.5], truck: [3.9, 1, 2.6], scooter: [.95, .8, .6] };
const shade = n => { const g = new T.InstancedBufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array([-1, 0, -1, -1, 0, 1, 1, 0, 1, 1, 0, -1]), 3)); g.setIndex([0, 1, 2, 0, 2, 3]); g.setAttribute('iA', new T.InstancedBufferAttribute(new Float32Array(n * 4), 4)); g.setAttribute('iB', new T.InstancedBufferAttribute(new Float32Array(n * 2), 2)); g.instanceCount = n;
  const m = new T.Mesh(g, new T.ShaderMaterial({ depthTest: false, depthWrite: false, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor, vertexShader: 'attribute vec4 iA;attribute vec2 iB;varying vec2 vQ;void main(){vQ=position.xz;vec2 p=position.xz*iB,f=iA.zw;vec2 q=iA.xy+vec2(-f.y,f.x)*p.x-f*p.y;gl_Position=projectionMatrix*viewMatrix*vec4(q.x,0.,q.y,1.);}', fragmentShader: 'varying vec2 vQ;void main(){vec2 q=abs(vQ);float a=(1.-smoothstep(.45,1.,q.x))*(1.-smoothstep(.72,1.,q.y));gl_FragColor=vec4(0.,0.,0.,a*.80);}' })); m.frustumCulled = false; m.renderOrder = 6;
  m.put = (i, o, w, l) => { g.attributes.iA.setXYZW(i, o.x, o.z, o.tx, o.tz); g.attributes.iB.setXY(i, w, l); }; m.sent = () => { g.attributes.iA.needsUpdate = g.attributes.iB.needsUpdate = true; }; return m; };
export class Traffic {
  constructor(scene, group, n) {
    scene.updateMatrixWorld(true); this.im = {}; const mat = propMat({ gloss: 1, emi: 3.2 }), names = Object.keys(SIZE), cars = this.cars = [];
    const lanes = [[1, -3.75, 15], [1, 0, 11.5], [-1, -3.75, 16], [-1, 0, 12.5], [-1, 3.75, 9]], per = Math.floor(n / lanes.length); this.span = 760;
    lanes.forEach(([d, a, v], k) => { for (let i = 0; i < per; i++) { const r = rnd(i * 7 + k * 31), t = a === -3.75 ? ['sedan', 'hatch', 'sedan', 'bus', 'hatch', 'truck'][Math.floor(r * 6)] : ['auto', 'scooter', 'hatch', 'auto', 'cng', 'scooter', 'sedan', d < 0 && a === 0 ? 'bus' : 'auto'][Math.floor(r * 8)]; cars.push({ t, d, a, v, s: (i + rnd(i * 3 + k) * .35) * this.span / per, w: rnd(i * 13 + k) }); } });
    const count = {}; cars.forEach(c => { c.i = count[c.t] = (count[c.t] ?? -1) + 1; });
    scene.traverse(o => { if (o.isMesh) { const k = names.find(x => o.name.startsWith(x) || (o.parent && o.parent.name.startsWith(x))); if (!k || this.im[k] || count[k] === undefined) return; const im = new T.InstancedMesh(bake(o), mat, count[k] + 1); im.frustumCulled = false; im.renderOrder = 10; this.im[k] = im; group.add(im); } });
    this.gl = glows(cars.length * 2); this.sh = shade(cars.length + 1); group.add(this.gl, this.sh); this.o = {}; this.M = new T.Matrix4(); this.Q = new T.Quaternion(); this.V = new T.Vector3(); this.one = new T.Vector3(1, 1, 1); this.zero = new T.Vector3(); this.Y = new T.Vector3(0, 1, 0);
  }
  update(dt, s0, cam, bike) {
    const o = this.o, night = .55 + .45 * U.uNight.value; this.cars.forEach((c, i) => {
      c.s += c.v * c.d * dt; const lo = s0 - 200; let s = c.s; s = lo + (((s - lo) % this.span) + this.span) % this.span; c.s = s; at(s, 0, o); const v = c.d * (o.g + c.a) + Math.sin(s * .03 + c.w * 9) * .12; at(s, v, o); const [hl, y, hh] = SIZE[c.t]; const e = Math.min(1, Math.min(s - lo, lo + this.span - s) / 25), born = Math.hypot(o.x, o.z) < U.uGrow.value; const f = c.d, tx = o.tx * f, tz = o.tz * f;
      this.Q.setFromAxisAngle(this.Y, Math.atan2(-tx, -tz)); this.V.set(o.x, .02, o.z); this.im[c.t]?.setMatrixAt(c.i, this.M.compose(this.V, this.Q, born && s > 4 && s < LEN - 4 ? this.one : this.zero));
      const vx = cam.x - o.x, vz = cam.z - o.z, l = Math.hypot(vx, vz) || 1, d = (vx * tx + vz * tz) / l, fr = clamp(d * 1.4) * e, bk = clamp(-d * 1.4) * e, on = born ? night : 0;
      this.gl.put(i * 2, o.x + tx * hl, y, o.z + tz * hl, 1.5 * fr * on, 1.2 * fr * on, .8 * fr * on, 1.5); this.gl.put(i * 2 + 1, o.x - tx * hl, y + .1, o.z - tz * hl, 1.5 * bk * on, .10 * bk * on, .035 * bk * on, 1.15);
      o.tx = tx; o.tz = tz; this.sh.put(i, o, hh * .62, hl * 1.12);
    }); if (bike) this.sh.put(this.cars.length, bike, .55, 1.15); for (const k in this.im) this.im[k].instanceMatrix.needsUpdate = true; this.gl.sent(); this.sh.sent();
  }
}

// ---------- The rider and the motorcycle
export const rig = (src, piv) => { // wheels and handlebar turn about their own axes
  const g = src.clone(true); g.updateMatrixWorld(true); const mk = p => { const o = new T.Group(); o.position.set(...p); return o; }, all = []; g.traverse(o => { if (o.isMesh) all.push(o); }); const w = {}; const steer = mk(piv.steer); g.add(steer); steer.updateMatrixWorld(true);
  for (const [k, p] of Object.entries(piv.wheels)) { w[k] = mk(p); g.add(w[k]); w[k].updateMatrixWorld(true); if (k === 'Wheel_F') steer.attach(w[k]); }
  const named = o => { let n = o; while (n && !/^(Steer|Wheel_|Mirror|auto|motorcycle)/.test(n.name)) n = n.parent; return n ? n.name : ''; }; all.forEach(o => { const n = named(o), k = Object.keys(w).find(x => n.startsWith(x)); if (k) w[k].attach(o); else if (n.startsWith('Steer')) steer.attach(o); }); g.steer = steer; g.wheels = Object.values(w); return g;
};
export const BIKE = { steer: [0, 1.0, -.36], wheels: { Wheel_F: [0, .3165, -.676], Wheel_R: [0, .3161, .676] } };
export const AUTO = { steer: [0, .985, -.665], wheels: { Wheel_F: [0, .2, -1.09], Wheel_RL: [-.52, .2, .91], Wheel_RR: [.52, .2, .91] } };
export class Rider {
  constructor(bike, rider) {
    this.g = new T.Group(); this.tilt = new T.Group(); this.g.add(this.tilt); this.b = rig(bike, BIKE); this.tilt.add(this.b, rider); this.m = []; rider.traverse(o => { if (o.isMesh) { o.frustumCulled = false; if (o.morphTargetInfluences) this.m.push(o); } }); this.g.traverse(o => { if (o.isMesh) o.renderOrder = 10; });
    const gl = this.gl = glows(2); this.tilt.add(gl); this.spin = 0; this.v = 0; this.lean = 0;
    const cg = new T.ConeGeometry(1.5, 7, 24, 1, true).rotateX(Math.PI / 2).translate(0, 0, -3.5); this.cone = new T.Mesh(cg, new T.ShaderMaterial({ transparent: true, depthWrite: false, side: T.DoubleSide, blending: T.AdditiveBlending, uniforms: { k: { value: .06 } }, vertexShader: 'varying float z;varying vec3 n,v;void main(){z=-position.z/7.;vec4 m=modelViewMatrix*vec4(position,1.);n=normalMatrix*normal;v=-m.xyz;gl_Position=projectionMatrix*m;}', fragmentShader: 'uniform float k;varying float z;varying vec3 n,v;void main(){float f=abs(dot(normalize(n),normalize(v)));gl_FragColor=vec4(vec3(1.,.86,.62)*k*pow(max(1.-z,0.),1.6)*f*f,1.);}' })); this.cone.position.set(0, .92, -.55); this.cone.rotation.x = -.07; this.cone.renderOrder = 19; this.tilt.add(this.cone);
  }
  morph(n, v) { this.m.forEach(o => { const i = o.morphTargetDictionary[n]; if (i !== undefined) o.morphTargetInfluences[i] = v; }); }
  update(dt, t, o, dist, turn, brake) {
    this.g.position.set(o.x, 0, o.z); this.g.rotation.y = Math.atan2(-o.tx, -o.tz); const v = this.v, still = 1 - clamp(Math.abs(v) / 2.2); this.foot = lerp(this.foot ?? 1, still, 1 - Math.exp(-dt * 7)); this.lean = lerp(this.lean, clamp(turn * Math.min(Math.abs(v), 26) * 1.15, -.42, .42), 1 - Math.exp(-dt * 5));
    this.tilt.rotation.z = this.lean + this.foot * .045 + Math.sin(t * 1.7) * .004; this.tilt.position.y = Math.sin(t * 47) * .0011 * (1 + still) + Math.sin(dist * .9) * .004 * clamp(v / 8); this.b.wheels.forEach(w => { w.rotation.x = -dist / .316; }); this.b.steer.rotation.y = this.lean * .22 + this.foot * -.05;
    this.morph('FootL', this.foot); this.morph('FootR', 0); this.morph('Lean', clamp(Math.abs(v) / 30) * .7); this.morph('Look', this.foot * .5 * (Math.sin(t * .55) + Math.sin(t * .23)) * .8); this.morph('Brace', brake || 0);
    const n = .6 + .4 * U.uNight.value; this.gl.put(0, 0, .93, -.62, 1.6 * n, 1.3 * n, .85 * n, .75); this.gl.put(1, 0, .80, 1.0, 1.7, .10, .03, .42 + .25 * (brake || 0)); this.gl.sent(); this.cone.material.uniforms.k.value = .05 + .09 * U.uNight.value;
  }
}
