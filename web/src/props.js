import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { U, SKY } from './sky.js';
import { rnd } from './util.js';

// Simple things of the street, coloured by corner. Alpha 0 marks a lamp: it glows by itself.
export const paint = (g, hex, lit = 0, shade) => {
  if (g.index) g = g.toNonIndexed(); const n = g.attributes.position.count, c = new T.Color(hex), a = new Float32Array(n * 4), p = g.attributes.position;
  for (let i = 0; i < n; i++) { const k = shade ? shade(p.getX(i), p.getY(i), p.getZ(i)) : 1; a.set([c.r * k, c.g * k, c.b * k, lit ? 0 : 1], i * 4); }
  g.setAttribute('color', new T.BufferAttribute(a, 4)); g.deleteAttribute('uv'); return g;
};
export const merge = l => mergeGeometries(l);
export const box = (x, y, z, w, h, d, hex, lit) => paint(new T.BoxGeometry(w, h, d).translate(x, y, z), hex, lit);
const q0 = new T.Quaternion(), up = new T.Vector3(0, 1, 0);
export const bar = (a, b, r, hex, sides = 4, r2 = r) => {
  const A = new T.Vector3(...a), B = new T.Vector3(...b), d = B.clone().sub(A), l = d.length(); const g = new T.CylinderGeometry(r2, r, l, sides, 1, true);
  g.applyQuaternion(q0.setFromUnitVectors(up, d.normalize())); g.translate((A.x + B.x) / 2, (A.y + B.y) / 2, (A.z + B.z) / 2); return paint(g, hex);
};
// Lattice beam between two points, as in a gantry
export const truss = (a, b, s, r, hex) => {
  const A = new T.Vector3(...a), B = new T.Vector3(...b), d = B.clone().sub(A), L = d.length(), n = Math.max(1, Math.round(L / (s * 1.35))); d.normalize();
  const u = Math.abs(d.y) > .7 ? new T.Vector3(1, 0, 0) : new T.Vector3(0, 1, 0), v = d.clone().cross(u).normalize(); u.copy(v).cross(d).normalize();
  const P = (i, k) => A.clone().addScaledVector(d, L * i / n).addScaledVector(u, (k === 0 || k === 3 ? -.5 : .5) * s).addScaledVector(v, (k < 2 ? -.5 : .5) * s).toArray(); const o = [];
  for (let k = 0; k < 4; k++) o.push(bar(P(0, k), P(n, k), r, hex));
  for (let i = 0; i < n; i++) for (let k = 0; k < 4; k++) { const m = (k + 1) % 4; o.push(bar(P(i, i & 1 ? k : m), P(i + 1, i & 1 ? m : k), r * .55, hex, 3)); }
  return merge(o);
};

const VS = (wind) => `varying vec3 vW,vN;varying vec4 vC;uniform float uTime;attribute vec4 color;
void main(){vec4 p=vec4(position,1.);vec3 n=normal;
#ifdef USE_INSTANCING
  p=instanceMatrix*p;n=mat3(instanceMatrix)*n;
  ${wind ? 'float h=max(position.y-2.,0.);p.xz+=vec2(sin(uTime*1.1+instanceMatrix[3].x),cos(uTime*.8+instanceMatrix[3].z))*h*h*.0022;' : ''}
#endif
  p=modelMatrix*p;vW=p.xyz;vN=mat3(modelMatrix)*n;vC=color;gl_Position=projectionMatrix*viewMatrix*p;}`;
const FS = SKY + `varying vec3 vW,vN;varying vec4 vC;uniform float uGloss,uEmi,uSee;
void main(){vec3 n=normalize(vN),v=normalize(cameraPosition-vW);if(!gl_FrontFacing)n=-n;
  float nl=max(dot(n,uSun),0.),fr=pow(1.-max(dot(n,v),0.),4.);
  vec3 c=vC.rgb*(mix(uGnd,uSkyA*1.5,n.y*.5+.5)+uKey*nl+vec3(1.,.58,.22)*uLamp*.10*max(n.y*.6+.4,0.));
  c+=sky(reflect(-v,n))*(.02+fr*.55)*uGloss*(.4+.6*vC.a);
  c+=uKey*pow(max(dot(-v,uSun),0.),4.)*pow(1.-abs(dot(n,v)),2.)*.8*vC.rgb*3.;
  c=mix(vC.rgb*uEmi*.42,c,step(.5,vC.a));gl_FragColor=vec4(haze(c,vW),1.);}`;
export const propMat = (o = {}) => new T.ShaderMaterial({ uniforms: { ...U, uGloss: { value: o.gloss ?? .3 }, uEmi: { value: o.emi ?? 4 }, uSee: { value: 1 } }, vertexShader: VS(o.wind), fragmentShader: FS, side: o.both ? T.DoubleSide : T.FrontSide });

// Soft lights: lamps, head and tail lights
export const glowMat = () => new T.ShaderMaterial({
  uniforms: { ...U, uAll: { value: 1 } }, transparent: true, depthWrite: false, blending: T.AdditiveBlending,
  vertexShader: `attribute vec3 iP;attribute vec4 iC;uniform float uPx,uFog,uAll;varying vec2 vQ;varying vec3 vC;
  void main(){vec4 m=viewMatrix*modelMatrix*vec4(iP,1.);float D=length(m.xyz),s=max(iC.a,D*uPx*2.4);m.xyz*=1.-min(.6/D,.3);m.xy+=position.xy*s*(1.-min(.6/D,.3));vQ=position.xy;vC=iC.rgb*uAll*exp(-pow(D*uFog,1.35))*min(1.,iC.a/s*1.6)*smoothstep(.8,3.,D);gl_Position=projectionMatrix*m;}`,
  fragmentShader: 'varying vec2 vQ;varying vec3 vC;void main(){float r=length(vQ);if(r>1.)discard;float a=1.-r;gl_FragColor=vec4(vC*(a*a*a*.11+exp(-r*r*70.)*.62),1.);}',
});
export const glows = n => {
  const g = new T.InstancedBufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0]), 3)); g.setIndex([0, 1, 2, 0, 2, 3]);
  g.setAttribute('iP', new T.InstancedBufferAttribute(new Float32Array(n * 3), 3)); g.setAttribute('iC', new T.InstancedBufferAttribute(new Float32Array(n * 4), 4)); g.instanceCount = n;
  const m = new T.Mesh(g, glowMat()); m.frustumCulled = false; m.renderOrder = 20;
  m.put = (i, x, y, z, r, gg, b, s) => { g.attributes.iP.setXYZ(i, x, y, z); g.attributes.iC.setXYZW(i, r, gg, b, s); };
  m.sent = () => { g.attributes.iP.needsUpdate = g.attributes.iC.needsUpdate = true; }; return m;
};

// Leaves as small cards round a few round branches, each card shows a spray of leaves
let leafT; const leafTex = () => { if (leafT) return leafT; const c = document.createElement('canvas'); c.width = c.height = 256; const x = c.getContext('2d'); for (let i = 0; i < 46; i++) { const a = rnd(i) * 6.28, r = Math.sqrt(rnd(i + 50)) * 92, X = 128 + Math.cos(a) * r, Y = 128 + Math.sin(a) * r; x.save(); x.translate(X, Y); x.rotate(a + (rnd(i + 9) - .5) * 2); const l = 24 + rnd(i + 3) * 14, k = .55 + .45 * rnd(i + 77); x.fillStyle = `rgb(${255 * k | 0},${255 * k | 0},${235 * k | 0})`; x.beginPath(); x.moveTo(-l, 0); x.quadraticCurveTo(0, -l * .62, l, 0); x.quadraticCurveTo(0, l * .62, -l, 0); x.fill(); x.restore(); } leafT = new T.CanvasTexture(c); leafT.anisotropy = 4; return leafT; };
export const leafMat = () => new T.ShaderMaterial({ uniforms: { ...U, tL: { value: leafTex() } }, side: T.DoubleSide,
  vertexShader: `varying vec3 vW,vN;varying vec3 vC;varying vec2 vU;uniform float uTime;attribute vec3 color;void main(){vU=uv;vec4 p=instanceMatrix*vec4(position,1.);float h=max(position.y,0.);p.xyz+=vec3(sin(uTime*1.1+instanceMatrix[3].x+position.x),sin(uTime*2.3+position.z*3.)*.3,cos(uTime*.8+instanceMatrix[3].z+position.z))*h*.012;vW=p.xyz;vN=mat3(instanceMatrix)*normal;vC=color;gl_Position=projectionMatrix*viewMatrix*p;}`,
  fragmentShader: SKY + `uniform sampler2D tL;varying vec3 vW,vN;varying vec3 vC;varying vec2 vU;void main(){vec4 t=texture2D(tL,vU);if(t.a<.42)discard;vec3 n=normalize(vN),v=normalize(cameraPosition-vW);vec3 a=vC*t.rgb;vec3 c=a*(mix(uGnd,uSkyA*1.7,n.y*.5+.5)+uKey*max(dot(n,uSun)*.8+.2,0.)*.8+vec3(1.,.58,.22)*uLamp*.13);c+=a*uKey*pow(max(dot(-v,uSun),0.),3.)*1.5;gl_FragColor=vec4(haze(c,vW),1.);}` });
export const leafGeo = (seed, blobs, cards, size, tint) => { const P = [], N = [], Uv = [], C = [], I = [], c = new T.Color(), u = new T.Vector3(), v = new T.Vector3(), n = new T.Vector3(), q = new T.Vector3(); let k = 0; for (const [x, y, z, r, f] of blobs) for (let i = 0; i < cards; i++) { const a = rnd(seed + k * 1.7) * 6.283, h = rnd(seed + k * 2.9) * 2 - .75, s = Math.sqrt(Math.max(0, 1 - Math.min(1, h * h))); n.set(Math.cos(a) * s, h, Math.sin(a) * s).normalize(); const d = r * (.62 + .42 * rnd(seed + k * 4.1)); q.set(x + n.x * d, Math.max(size * .32, y + n.y * d * f), z + n.z * d); u.set(rnd(k + 3) - .5, rnd(k + 5) - .5, rnd(k + 8) - .5).cross(n).normalize(); v.copy(n).cross(u); const w = size * (.75 + .5 * rnd(k + 13)), b = P.length / 3; for (const [e, g] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { P.push(q.x + (u.x * e + v.x * g) * w * .5, Math.max(.02, q.y + (u.y * e + v.y * g) * w * .5), q.z + (u.z * e + v.z * g) * w * .5); N.push(n.x * .8, n.y * .8 + .45, n.z * .8); Uv.push(e * .5 + .5, g * .5 + .5); c.set(tint(k)); const o = .50 + .62 * Math.max(0, n.y * .5 + .5); C.push(c.r * o, c.g * o, c.b * o); } I.push(b, b + 1, b + 2, b, b + 2, b + 3); k++; }
  const g = new T.BufferGeometry(), F = (a, m) => new T.BufferAttribute(new Float32Array(a), m); g.setAttribute('position', F(P, 3)); g.setAttribute('normal', F(N, 3)); g.setAttribute('uv', F(Uv, 2)); g.setAttribute('color', F(C, 3)); g.setIndex(I); return g; };
export const trunkGeo = () => merge([bar([0, 0, 0], [.15, 3.1, .1], .2, '#4a3a2c', 6, .13), bar([.1, 2.6, .1], [1.2, 4.6, .4], .1, '#4a3a2c', 5, .05), bar([.1, 2.7, .1], [-1.0, 4.7, -.6], .1, '#4a3a2c', 5, .05), bar([.12, 2.9, .1], [.1, 5.2, 1.0], .08, '#4a3a2c', 5, .04)]);
export const crown = seed => { const b = []; for (let i = 0; i < 7; i++) { const a = i * 1.05 + seed, r = i ? 1.5 + rnd(seed + i * 3) * .5 : 0; b.push([Math.cos(a) * r, 4.9 + rnd(seed + i) * 1.4 + (i ? 0 : 1.2), Math.sin(a) * r, 1.25 + rnd(seed + i * 5) * .6, .8]); } return leafGeo(seed, b, 30, 1.25, k => ['#5d7d35', '#6d8c3b', '#4d6d30', '#7a9444'][k % 4]); };
export const bushGeo = () => leafGeo(3, [[0, .30, 0, .55, .7], [.45, .28, .25, .42, .7], [-.42, .26, -.2, .45, .7]], 26, .42, k => rnd(k * 3.3) < .55 ? ['#d23a78', '#e2568e', '#b92f68'][k % 3] : ['#55752f', '#47662b'][k % 2]);
export const palmGeo = () => {
  const o = []; let p = [0, 0, 0]; const H = 9.5; for (let i = 1; i <= 6; i++) { const t = i / 6, q = [Math.pow(t, 1.8) * 1.5, H * t, Math.pow(t, 2) * .3]; o.push(bar(p, q, .2 - .07 * t, '#5d4c3a', 6, .19 - .07 * t)); p = q; }
  const v = []; const F = 13; for (let f = 0; f < F; f++) {
    const a = f / F * 6.283 + rnd(f) * .3, L = 3.5 + rnd(f + 9) * .6, lift = f % 2 ? 1.5 : .55, P = t => [p[0] + Math.cos(a) * L * t * (1 - .12 * t), p[1] + lift * Math.sin(t * 2.2) - 2.1 * t * t * (f % 2 ? .75 : 1.25), p[2] + Math.sin(a) * L * t * (1 - .12 * t)]; const s = [-Math.sin(a), 0, Math.cos(a)];
    for (let i = 0; i < 14; i++) { const t = .1 + i / 14 * .9, A = P(t), B = P(Math.min(1, t + .06)), w = .95 * Math.sin(Math.min(1, t * 1.05 + .12) * 2.9) + .12; for (const k of [-1, 1]) { const C = P(Math.min(1.12, t + .16)); v.push(...A, ...B, C[0] + s[0] * w * k, C[1] - w * .55, C[2] + s[2] * w * k); } }
  }
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array(v), 3)); g.computeVertexNormals(); o.push(paint(g, '#4b6428')); return merge(o);
};
export const lampGeo = reach => {
  const o = [bar([0, 0, 0], [0, 9.6, 0], .11, '#8b8880', 6, .07), box(0, .25, 0, .5, .5, .5, '#6d6a63')];
  for (const k of [-1, 1]) { let p = [0, 9.2, 0]; for (let i = 1; i <= 4; i++) { const t = i / 4, q = [k * reach * t, 9.2 + 1.15 * Math.sin(t * 1.5), 0]; o.push(bar(p, q, .045, '#8b8880', 4)); p = q; } o.push(box(p[0] + k * .35, p[1] - .03, 0, .95, .1, .3, '#77746d'), box(p[0] + k * .38, p[1] - .1, 0, .7, .06, .22, '#ffb45e', 1)); }
  return merge(o);
};
export const poleGeo = () => merge([bar([0, 0, 0], [0, 8.6, 0], .15, '#9a948a', 5, .1), bar([-1, 8.1, 0], [1, 8.1, 0], .05, '#4c4a46'), bar([-.7, 7.3, 0], [.7, 7.3, 0], .05, '#4c4a46'), ...[-.9, -.35, .35, .9].map(x => bar([x, 8.1, 0], [x, 8.32, 0], .05, '#c9bfae', 5)), ...[-.6, .6].map(x => bar([x, 7.3, 0], [x, 7.52, 0], .05, '#c9bfae', 5))]);
// Hoarding: sheet w by h on lattice legs, five lamps above it. The sheet itself comes separately.
export const hoardingGeo = (w, h, y, th = .5) => {
  const s = w / 32, o = [], b = y - h / 2, t = y + h / 2, st = '#6b645a', dk = '#38342f';
  o.push(box(0, y, -th * 1.1 * s, w + .8 * s, h + .8 * s, th * .6 * s, dk));
  for (const [x, yy, ww, hh] of [[0, t + .3 * s, w + 1.2 * s, .6 * s], [0, b - .3 * s, w + 1.2 * s, .6 * s], [-w / 2 - .3 * s, y, .6 * s, h + 1.2 * s], [w / 2 + .3 * s, y, .6 * s, h + 1.2 * s]]) o.push(box(x, yy, 0, ww, hh, 1.15 * s, st));
  const n = 20; for (let i = 0; i < n; i++) o.push(box((i + .5 - n / 2) * w / n, b - 1.05 * s, .15 * s, w / n, .8 * s, .8 * s, i & 1 ? '#161514' : '#E9A11B'));
  for (const x of [-w * .3, w * .3]) o.push(truss([x, 0, -1.6 * s], [x, t - .5 * s, -1.6 * s], 2 * s, .13 * s, st)); o.push(truss([-w * .3, b + h * .2, -1.6 * s], [w * .3, b + h * .2, -1.6 * s], 1.5 * s, .1 * s, st), truss([-w * .3, b + h * .8, -1.6 * s], [w * .3, b + h * .8, -1.6 * s], 1.5 * s, .1 * s, st));
  for (let i = 0; i < 5; i++) { const x = (i - 2) * w / 5; o.push(bar([x, t + .3 * s, 0], [x, t + 1.9 * s, 1.2 * s], .07 * s, st), bar([x, t + 1.9 * s, 1.2 * s], [x, t + 1.7 * s, 2.6 * s], .07 * s, st), box(x, t + 1.55 * s, 2.8 * s, 1.1 * s, .35 * s, .6 * s, dk), box(x, t + 1.34 * s, 2.75 * s, .9 * s, .1 * s, .45 * s, '#ffc37a', 1)); }
  return merge(o);
};
