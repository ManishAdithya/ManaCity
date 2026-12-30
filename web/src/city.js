import * as T from 'three';
import { U, SKY } from './sky.js';
import { clamp, lerp, rnd } from './util.js';
import { propMat, leafMat, glows, trunkGeo, crown, bushGeo, palmGeo, lampGeo, poleGeo } from './props.js';
import { HOLE } from './junction.js';
import NH from './nh.json';
import WATER from './water.json';

// ---------- The highway through Suchitra: middle line, 4 m steps, from south to north
export const HALF = 5.6; // half of one side's width
export const LAMP = 36;
const road = (() => {
  const R = NH.map(l => [(l[1] + l[2]) / 2, clamp(l[2] - l[1], 14.5, 20), l[0]]), cr = (a, b, c, d, t) => .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t), F = [];
  for (let i = 0; i < R.length - 1; i++) { const a = R[Math.max(0, i - 1)], b = R[i], c = R[i + 1], d = R[Math.min(R.length - 1, i + 2)]; for (let k = 0; k < 25; k++) { const t = k / 25; F.push([cr(a[0], b[0], c[0], d[0], t), lerp(b[1], c[1], t), lerp(b[2], c[2], t)]); } }
  const X = [], Z = [], G = []; let acc = 0, next = 0; for (let i = 1; i < F.length; i++) { const l = Math.hypot(F[i][0] - F[i - 1][0], F[i][2] - F[i - 1][2]); while (next <= acc + l) { const t = (next - acc) / l; X.push(lerp(F[i - 1][0], F[i][0], t)); Z.push(lerp(F[i - 1][2], F[i][2], t)); G.push(F[i][1]); next += 4; } acc += l; }
  const n = X.length, TX = [], TZ = []; for (let i = 0; i < n; i++) { const a = Math.max(0, i - 4), b = Math.min(n - 1, i + 4), l = Math.hypot(X[b] - X[a], Z[b] - Z[a]); TX.push((X[b] - X[a]) / l); TZ.push((Z[b] - Z[a]) / l); }
  return { X, Z, G: G.map((g, i) => g * Math.abs(TZ[i]) / 2), TX, TZ, n, L: (n - 1) * 4 };
})();
export const LEN = road.L;
export const at = (s, v = 0, o = {}) => { // v to the left of the way north, in metres
  const u = clamp(s / 4, 0, road.n - 1.001), i = Math.floor(u), t = u - i; o.tx = lerp(road.TX[i], road.TX[i + 1], t); o.tz = lerp(road.TZ[i], road.TZ[i + 1], t); o.g = lerp(road.G[i], road.G[i + 1], t);
  o.x = lerp(road.X[i], road.X[i + 1], t) + o.tz * v; o.z = lerp(road.Z[i], road.Z[i + 1], t) - o.tx * v; return o;
};
export const sAt = z => { let a = 0, b = road.n - 1; while (b - a > 1) { const m = (a + b) >> 1; road.Z[m] > z ? a = m : b = m; } return a * 4; };

// ---------- Flat things are painted one over the other, so nothing flickers from high up
const flat = (order, vs, fs, u = {}) => { const m = new T.ShaderMaterial({ uniforms: { ...U, ...u }, vertexShader: vs, fragmentShader: SKY + fs, depthTest: false, depthWrite: false, side: T.DoubleSide, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor }); m.order = order; return m; };
const mesh = (g, m) => { const o = new T.Mesh(g, m); o.frustumCulled = false; o.renderOrder = m.order ?? 0; return o; };
const STREAM = /* glsl */`uniform float uGrow;
vec3 stream(float s,float v,float hw,float one,float id,vec3 T0,vec3 w,float near){
  float D=distance(cameraPosition,w),lw=3.3,lane=floor(abs(v)/lw),ds=one>.5?1.:(v>0.?1.:-1.);if(one>.5)lane+=v>0.?3.:0.;
  float lv=abs(v)-(lane-(one>.5&&v>0.?3.:0.)+.5)*lw,gap=34.,x=s*ds-uTime*(11.+3.*h21(vec2(lane,id)));float c=floor(x/gap);vec3 sum=vec3(0.);
  float r=h21(vec2(c,lane+id*3.1+ds)),on=step(r,.60),dx=x-(c+.3+.4*fract(r*17.))*gap,L=max(1.5,D*uPx*1.6),W=max(.75,D*uPx*1.0);
  float face=dot(T0*ds,normalize(cameraPosition-w));vec3 col=mix(vec3(1.,.10,.035)*.9,vec3(1.,.80,.52)*1.25,smoothstep(-.15,.15,face));
  float g=on*exp(-dx*dx/(L*L))*exp(-lv*lv/(W*W))+on*.25*exp(-dx*dx/(L*L*9.))*exp(-lv*lv/(W*W*5.));
  return col*g*smoothstep(near,near*2.2,D)*(1.1+.9*uNight)*step(abs(v),hw);}
float born(vec3 w){return smoothstep(0.,160.,uGrow-length(w.xz));}
vec3 ignite(vec3 w){float e=(length(w.xz)-uGrow);return vec3(1.,.52,.12)*exp(-e*e/9000.)*2.6*step(uGrow,14000.);}
`;

export class City {
  constructor(q) { this.q = q; this.g = new T.Group(); this.chunks = []; this.ground(); this.water(); this.highway(); this.street(); }
  ground() {
    const g = new T.PlaneGeometry(90000, 90000).rotateX(-Math.PI / 2);
    this.floor = mesh(g, flat(1, 'varying vec3 vW;void main(){vec4 p=modelMatrix*vec4(position,1.);vW=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}', `varying vec3 vW;uniform float uJun;void main(){if(uJun>.99&&dot(vW.xz,vW.xz)<${(HOLE - 10) ** 2}.)discard;
      float d=distance(vW,cameraPosition),n=ns(vW.xz*.021)*.5+ns(vW.xz*.12)*.32+ns(vW.xz*.7)*.18*(1.-smoothstep(60.,400.,d));
      vec3 b=mix(vec3(.105,.078,.056),vec3(.21,.155,.105),n);b=mix(b,vec3(.052,.078,.034),smoothstep(.52,.74,ns(vW.xz*.0052+9.))*.75);
      vec3 c=b*(uSkyA*1.15+uKey*.11)+b*vec3(1.,.55,.2)*mix(.10,.012,smoothstep(300.,3000.,d))*uLamp;gl_FragColor=vec4(haze(c,vW),1.);}`, { uJun: this.uJun = { value: 1 } })); this.g.add(this.floor);
  }
  water() {
    const s = [], ix = []; let n = 0; for (const f of WATER) { const c = []; for (let i = 0; i < f.length; i += 2) c.push(new T.Vector2(f[i] * .3, f[i + 1] * .3)); if (c.length > 3 && c[0].distanceTo(c[c.length - 1]) < .5) c.pop(); for (const t of T.ShapeUtils.triangulateShape(c, [])) ix.push(t[0] + n, t[1] + n, t[2] + n); c.forEach(p => s.push(p.x, 0, p.y)); n += c.length; }
    const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array(s), 3)); g.setIndex(ix);
    this.g.add(mesh(g, flat(2, 'varying vec3 vW;void main(){vW=position;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}', `varying vec3 vW;void main(){vec3 v=normalize(vW-cameraPosition);
      vec2 w=vec2(ns(vW.xz*.09+uTime*.4),ns(vW.xz*.11-uTime*.35))-.5;vec3 r=normalize(vec3(v.x+w.x*.10,abs(v.y)+.02,v.z+w.y*.10));float f=.25+.75*pow(1.-abs(v.y),3.);gl_FragColor=vec4(haze(sky(r)*f*1.05+uZen*.5,vW),1.);}`)));
  }
  roads(buf) {
    const v = new Int16Array(buf); let i = 0; const P = [], M = [], Q = [], S = [], I = []; const n = v[i++];
    for (let c = 0; c < n; c++) {
      const k = v[i++], hw = v[i++] / 20, m = v[i++], p = []; for (let j = 0; j < m; j++) p.push([v[i++] * .3, v[i++] * .3]); const b = P.length / 3; let s = 0;
      for (let j = 0; j < m; j++) {
        const a = p[Math.max(0, j - 1)], q = p[j], d = p[Math.min(m - 1, j + 1)]; let x1 = q[0] - a[0], z1 = q[1] - a[1], x2 = d[0] - q[0], z2 = d[1] - q[1]; let l1 = Math.hypot(x1, z1), l2 = Math.hypot(x2, z2); s += l1; if (!l1) { x1 = x2; z1 = z2; l1 = l2; } if (!l2) { x2 = x1; z2 = z1; l2 = l1; } x1 /= l1 || 1; z1 /= l1 || 1; x2 /= l2 || 1; z2 /= l2 || 1;
        let tx = x1 + x2, tz = z1 + z2; const l = Math.hypot(tx, tz) || 1; tx /= l; tz /= l; const e = Math.min(1.6, 1 / Math.max(.4, tx * x1 + tz * z1));
        for (const side of [1, -1]) { P.push(q[0], 0, q[1]); M.push(tz * e, -tx * e, tx, tz); Q.push(side, hw, k >> 4, c); S.push(s); }
        if (j) { const o = b + j * 2; I.push(o - 2, o - 1, o, o, o - 1, o + 1); }
      }
    }
    const g = new T.BufferGeometry(), f = (a, k) => new T.BufferAttribute(new Float32Array(a), k); g.setAttribute('position', f(P, 3)); g.setAttribute('aM', f(M, 4)); g.setAttribute('aQ', f(Q, 4)); g.setAttribute('aS', f(S, 1)); g.setIndex(I);
    this.main = mesh(g, flat(4, `attribute vec4 aM,aQ;attribute float aS;uniform float uPx;varying vec3 vW,vT;varying float vV,vS,vH;varying vec2 vO;
      void main(){float D=distance(cameraPosition,position);vH=max(aQ.y,D*uPx*1.15);float w=max(aQ.y+26.,D*uPx*3.5);vV=aQ.x*w;vS=aS;vO=aQ.zw;vT=vec3(aM.z,0.,aM.w);vW=position+vec3(aM.x,0.,aM.y)*vV;gl_Position=projectionMatrix*viewMatrix*vec4(vW,1.);}`,
    STREAM + `varying vec3 vW,vT;varying float vV,vS,vH;varying vec2 vO;
      void main(){float e=abs(vV)-vH,fw=fwidth(vV)+.02,core=1.-smoothstep(-fw,fw,e),D=distance(cameraPosition,vW),b=born(vW);vec3 lamp=vec3(1.,.53,.17);
      vec3 c=vec3(.075,.068,.064)*(uSkyA*1.7+uKey*.16)+lamp*uLamp*(.045+.03*smoothstep(600.,4000.,D));
      float m=1.-smoothstep(.10,.10+fw*1.2,abs(abs(vV)-vH+.5));float dash=vO.x>.5?0.:(1.-smoothstep(.08,.08+fw*1.2,abs(vV)))*step(fract(vS/9.),.4);c+=vec3(.30,.27,.2)*(m*.5+dash)*(1.-smoothstep(120.,500.,D))*(uSkyA+uKey*.2+uLamp*.12);
      c+=stream(vS,vV,vH,vO.x,vO.y,vT,vW,90.);
      float f=exp(-pow(D*uFog,1.35));vec3 gl=lamp*uLamp*.062*exp(-max(e,0.)/8.5)*(.55+.45*sin(vS*.17)*sin(vS*.17));gl_FragColor=vec4((haze(c,vW)*core+gl*f*(1.-core*.6)+ignite(vW)*f*exp(-max(e,0.)/14.))*b,core*b);}`)); this.g.add(this.main);
    const cnt = v[i++] + v[i++] * 32768, A = []; for (let c = 0; c < cnt; c++) { const m = v[i++]; for (let j = 0; j < m - 1; j++, i += 2) A.push(v[i], v[i + 1], v[i + 2], v[i + 3]); i += 2; }
    const h = new T.InstancedBufferGeometry(); h.setAttribute('position', new T.BufferAttribute(new Float32Array([0, -1, 0, 1, -1, 0, 1, 1, 0, 0, 1, 0]), 3)); h.setIndex([0, 1, 2, 0, 2, 3]); h.setAttribute('iA', new T.InstancedBufferAttribute(new Int16Array(A), 4)); h.instanceCount = A.length / 4;
    this.lanes = mesh(h, flat(3, `attribute vec4 iA;uniform float uPx;varying vec3 vW;varying float vV,vK;void main(){vec2 a=iA.xy*.3,b=iA.zw*.3,d=normalize(b-a+1e-4),n=vec2(-d.y,d.x),m=mix(a,b,position.x);float D=distance(cameraPosition,vec3(m.x,0.,m.y)),w=max(2.7,D*uPx*.7);vK=min(1.,2.7/w+.12);m+=n*position.y*w+d*(position.x*2.-1.)*w*.45;vV=position.y;vW=vec3(m.x,0.,m.y);gl_Position=projectionMatrix*viewMatrix*vec4(vW,1.);}`,
      STREAM + `varying vec3 vW;varying float vV,vK;void main(){float b=born(vW),D=distance(cameraPosition,vW);vec3 c=vec3(.115,.098,.082)*(uSkyA*1.4+uKey*.16)+vec3(1.,.55,.2)*uLamp*(.030+.028*smoothstep(500.,3500.,D));
      float a=(1.-smoothstep(.72,1.,abs(vV)))*vK*b;gl_FragColor=vec4((haze(c,vW)+ignite(vW)*.35)*a,a);}`)); this.g.add(this.lanes);
  }
  highway() {
    const n = road.n, P = [], V = [], S = [], G = [], D = [], I = [], W = 21; for (let i = 0; i < n; i++) for (const k of [1, -1]) { P.push(road.X[i] + road.TZ[i] * W * k, 0, road.Z[i] - road.TX[i] * W * k); V.push(W * k); S.push(i * 4); G.push(road.G[i]); D.push(road.TX[i], 0, road.TZ[i]); if (i && k > 0) { const o = i * 2; I.push(o - 2, o - 1, o, o, o - 1, o + 1); } }
    const g = new T.BufferGeometry(), f = (a, k) => new T.BufferAttribute(new Float32Array(a), k); g.setAttribute('position', f(P, 3)); g.setAttribute('aV', f(V, 1)); g.setAttribute('aS', f(S, 1)); g.setAttribute('aG', f(G, 1)); g.setAttribute('aT', f(D, 3)); g.setIndex(I);
    this.uBike = { value: new T.Vector4() }; this.uHead = { value: 1 };
    this.nh = mesh(g, flat(5, 'attribute float aV,aS,aG;attribute vec3 aT;varying vec3 vW,vT;varying float vV,vS,vG;void main(){vW=position;vV=aV;vS=aS;vG=aG;vT=aT;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}',
      STREAM + `uniform vec4 uBike;uniform float uHead,uJun;varying vec3 vW,vT;varying float vV,vS,vG;
      void main(){if(uJun>.99&&dot(vW.xz,vW.xz)<${(HOLE - 10) ** 2}.)discard;float a=abs(vV)-vG,D=distance(cameraPosition,vW),fw=fwidth(vV)+.004,fs=fwidth(vS)+.004,fine=1.-smoothstep(12.,90.,D);
      float n=mix(.5,ns(vW.xz*2.7)*.5+ns(vW.xz*13.)*.5,fine),big=ns(vec2(vS*.045,vV*.4));
      float tar=1.-smoothstep(5.6-fw,5.6+fw,abs(a));vec3 alb=vec3(.068,.064,.062)*(.62+.55*n+.28*big);
      alb*=1.-.16*smoothstep(.5,.1,abs(abs(fract(a/3.73)-.5)-.24));
      float mk=1.-smoothstep(.065,.065+fw*1.1,abs(abs(a)-1.87));float ph=fract(vS/9.);mk*=smoothstep(0.,fs/9.,ph)*(1.-smoothstep(.36,.36+fs/9.,ph));mk=max(mk,1.-smoothstep(.06,.06+fw*1.1,abs(abs(a)-5.2)));mk*=1.-smoothstep(150.,520.,D);
      alb=mix(alb,vec3(.60,.56,.47),mk*(.55+.4*n));
      vec2 tl=vec2(vS,a)/.6;vec2 tf=abs(fract(tl)-.5);float gr=smoothstep(.44,.5,max(tf.x,tf.y))*fine;vec3 pav=mix(vec3(.26,.225,.19),vec3(.30,.15,.10),step(.72,h21(floor(tl)))*.6)*(.7+.5*n)*(1.-gr*.45);
      float path=smoothstep(5.6,5.62+fw,a);alb=mix(alb,pav,path);
      vec3 lamp=vec3(1.,.56,.20),v=normalize(vW-cameraPosition);float ds=mod(vS,36.)-18.,pool=exp(-ds*ds/95.)*exp(-(a+1.6)*(a+1.6)/30.);pool=mix(pool,.30,smoothstep(500.,2500.,D));
      vec3 c=alb*(uSkyA*1.5+uKey*.17);c+=alb*lamp*uLamp*(pool*3.4+.25)+lamp*uLamp*pool*.012;
      float fr=pow(1.-abs(v.y),5.);vec3 r=normalize(vec3(v.x+(n-.5)*.05,abs(v.y)+.012+.05*n*fine,v.z+(n-.5)*.05));c+=sky(r)*fr*(.13+.22*big)*tar*(1.-mk*.5)*(1.-.45*uNight);
      vec2 h=vW.xz-uBike.xy;float fx=dot(h,uBike.zw),fy=dot(h,vec2(-uBike.w,uBike.z));float bm=smoothstep(.7,3.6,fx)*exp(-max(fx,0.)/13.)*exp(-fy*fy/(.7+max(fx,0.)*max(fx,0.)*.045));c+=(alb*4.6+.018)*vec3(1.,.90,.72)*bm*uHead;
      c+=stream(vS,sign(vV)*(a+5.6),11.2,1.,vV>0.?7.:9.,vT*sign(vV),vW,190.);
      float al=1.-smoothstep(8.6,10.5+big*2.,a),b=born(vW),f=exp(-pow(D*uFog,1.35));vec3 gl=lamp*uLamp*.10*exp(-max(a-7.,0.)/6.)*(.4+.6*pool);
      gl_FragColor=vec4((haze(c,vW)*al+gl*f*(1.-al)+ignite(vW)*f*.8)*b,al*b);}`, { uBike: this.uBike, uHead: this.uHead, uJun: this.uJun })); this.g.add(this.nh);
    // The raised strip in the middle, with its amber and black kerb
    const p2 = [], n2 = [], s2 = [], i2 = []; for (let i = 0; i < n; i++) { const m = road.G[i] - HALF, X = road.X[i], Z = road.Z[i], lx = road.TZ[i], lz = -road.TX[i]; for (const [k, y, nx, ny] of [[1, 0, 1, 0], [1, .3, 1, 0], [1, .3, 0, 1], [-1, .3, 0, 1], [-1, .3, -1, 0], [-1, 0, -1, 0]]) { p2.push(X + lx * m * k, y, Z + lz * m * k); n2.push(lx * nx, ny, lz * nx); s2.push(i * 4); } if (i) for (const j of [0, 2, 4]) { const o = i * 6 + j; i2.push(o - 6, o, o - 5, o - 5, o, o + 1); } }
    const k = new T.BufferGeometry(); k.setAttribute('position', f(p2, 3)); k.setAttribute('normal', f(n2, 3)); k.setAttribute('aS', f(s2, 1)); k.setIndex(i2);
    this.kerb = mesh(k, new T.ShaderMaterial({ uniforms: { ...U }, side: T.DoubleSide, vertexShader: 'attribute float aS;varying vec3 vW,vN;varying float vS;void main(){vW=position;vN=normal;vS=aS;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}', fragmentShader: SKY + `uniform float uGrow;varying vec3 vW,vN;varying float vS;void main(){if(length(vW.xz)>uGrow||length(vW.xz)<${HOLE + 4}.)discard;float D=distance(cameraPosition,vW),fw=fwidth(vS/1.8);float t=abs(fract(vS/1.8)-.5)*2.;float s=smoothstep(.5-fw*2.,.5+fw*2.,t);s=mix(s,.5,smoothstep(.3,.8,fw));
      vec3 k=mix(vec3(.018,.017,.016),vec3(.72,.36,.03),s);vec3 soil=mix(vec3(.11,.075,.045),vec3(.05,.085,.03),smoothstep(.35,.65,ns(vW.xz*.9)));vec3 a=mix(k,soil,step(.5,vN.y));float ds=mod(vS,36.)-18.;
      vec3 v=normalize(cameraPosition-vW);vec3 c=a*(uSkyA*1.6+uGnd+uKey*(.12+max(dot(vN,uSun),0.))+vec3(1.,.56,.2)*uLamp*(.35+1.7*exp(-ds*ds/120.)));gl_FragColor=vec4(haze(c,vW),1.);}` })); this.kerb.renderOrder = 8; this.g.add(this.kerb);
  }
  street() {
    const hole = (m = 0, q = o) => Math.hypot(q.x, q.z) < HOLE + m;
    const M = new T.Matrix4(), Q = new T.Quaternion(), Y = new T.Vector3(0, 1, 0), o = {}, put = (im, i, s, v, y, turn, sc) => { at(s, v, o); Q.setFromAxisAngle(Y, Math.atan2(-o.tx, -o.tz) + turn); im.setMatrixAt(i, M.compose(new T.Vector3(o.x, y, o.z), Q, new T.Vector3(sc, sc, sc))); };
    const inst = (g, m, n) => { const im = new T.InstancedMesh(g, m, n); im.frustumCulled = false; im.renderOrder = 10; this.g.add(im); return im; };
    const nL = Math.floor(LEN / LAMP), reach = 3.4, lamps = inst(lampGeo(reach), propMat({ emi: 5, gloss: .4 }), nL), gl = this.lampGlow = glows(nL * 2);
    for (let i = 0; i < nL; i++) { const s = i * LAMP + 18; at(s, 0, o); const off = hole(4); put(lamps, i, s, 0, off ? -60 : .3, 0, off ? .001 : 1); at(s, 0, o); for (const k of [0, 1]) { const x = (k ? 1 : -1) * (reach + .38); gl.put(i * 2 + k, o.x + o.tz * x, 10.4, o.z - o.tx * x, off ? 0 : 1, off ? 0 : .58, off ? 0 : .22, 2.6); } } gl.sent(); this.g.add(gl);
    const N = this.q.phone ? 120 : 230, leaf = leafMat(), wood = propMat({ gloss: .05 }), t1 = inst(trunkGeo(), wood, N), l1 = inst(crown(1), leaf, N), t2 = inst(trunkGeo(), wood, N), l2 = inst(crown(5), leaf, N), pm = inst(palmGeo(), propMat({ wind: 1, both: 1, gloss: .35 }), N); const keep = this.q.keep || [];
    for (let i = 0; i < N; i++) for (const [k, im] of [[0, t1], [1, t2], [2, pm]]) { const r = rnd(i * 3 + k), s = (i + rnd(i * 7 + k * 31) * .8) * LEN / N + 8, side = rnd(i * 11 + k * 5) < .5 ? 1 : -1; at(s, 0, o); const off = hole() || keep.some(([a, b, w]) => s > a && s < b && (!w || w === side)); put(im, i, s, side * (o.g + (k === 2 ? 15 : 9.6) + r * (k === 2 ? 14 : 3)), off ? -60 : 0, r * 6.28, off ? .001 : (k === 2 ? .85 : .8) + r * .5); }
    for (const [a, b] of [[t1, l1], [t2, l2]]) b.instanceMatrix = a.instanceMatrix;
    const bush = inst(bushGeo(), leaf, N * 3);
    for (let i = 0; i < N * 3; i++) { const s = (i + rnd(i) * .7) * LEN / N / 3; at(s, 0, o); const off = hole(4); put(bush, i, s, (rnd(i + 5) - .5) * 1.2, off ? -60 : .26, rnd(i) * 6, off ? .001 : .8 + rnd(i * 3) * .55); }
    const np = Math.floor(LEN / 32), poles = inst(poleGeo(), propMat({ gloss: .1 }), np), w = [], a = {}, b = {}; for (let i = 0; i < np; i++) { const s = i * 32 + 5; at(s, 0, o); const v = -(o.g + 8.1), off = hole(); at(s + 32, 0, b); const next = hole(0, b); put(poles, i, s, v, off ? -60 : 0, 0, off ? .001 : 1); if (i + 1 < np && !off && !next) for (const [x, y] of [[-.9, 8.3], [-.35, 8.3], [.35, 8.3], [.9, 8.3], [-.6, 7.5], [.6, 7.5]]) { at(s, v + x, a); at(s + 32, 0, o); at(s + 32, -(o.g + 8.1) + x, b); for (let k = 0; k < 7; k++) for (const t of [k / 7, (k + 1) / 7]) w.push(lerp(a.x, b.x, t), y - 3.2 * t * (1 - t) * (1 + rnd(i + x) * .5), lerp(a.z, b.z, t)); } }
    const wg = new T.BufferGeometry(); wg.setAttribute('position', new T.BufferAttribute(new Float32Array(w), 3)); this.wires = new T.LineSegments(wg, new T.ShaderMaterial({ uniforms: U, vertexShader: 'varying vec3 vW;void main(){vW=position;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}', fragmentShader: SKY + 'varying vec3 vW;void main(){if(distance(vW,cameraPosition)>420.)discard;gl_FragColor=vec4(haze(vec3(.012),vW),1.);}' })); this.wires.frustumCulled = false; this.wires.renderOrder = 11; this.g.add(this.wires);
    this.small = [lamps, t1, t2, l1, l2, pm, bush, poles, this.wires, gl]; // only drawn near the ground
  }
  buildings(buf, clear) {
    const h = new Int32Array(buf, 0, 2), nC = h[0], n = h[1], head = new Int32Array(buf, 8, nC * 3); let o = 8 + nC * 12; const P = new Int16Array(buf, o, n * 2); o += n * 4; const D = new Uint8Array(buf, o, n * 4), G = 1400;
    // Keep the highway, its paths and the places of the big signs free
    const t = {}; for (let i = 0; i < n; i++) { const x = P[i * 2] * .3, z = P[i * 2 + 1] * .3, r = Math.max(D[i * 4], D[i * 4 + 1]) * .25; if (z < 640 && z > -5440) { const s = sAt(z); at(s, 0, t); if (Math.abs((x - t.x) * t.tz - (z - t.z) * t.tx) < t.g + 12.5 + r * .9) D[i * 4 + 3] = 0; } for (const c of clear) if (Math.hypot(x - c[0], z - c[1]) < c[2] + r && D[i * 4 + 3] > (c[3] || 0) * 2) D[i * 4 + 3] = (c[3] || 0) * 2; }
    const V = [], Nn = [], A = [], I = []; const face = (nx, ny, nz, c, part) => { const b = V.length / 3; c.forEach(p => { V.push(...p); Nn.push(nx, ny, nz); A.push(part); }); I.push(b, b + 1, b + 2, b, b + 2, b + 3); };
    for (const k of [0, 1]) { const e = .5; face(0, 0, 1, [[-e, 0, e], [e, 0, e], [e, 1, e], [-e, 1, e]], k); face(0, 0, -1, [[e, 0, -e], [-e, 0, -e], [-e, 1, -e], [e, 1, -e]], k); face(1, 0, 0, [[e, 0, e], [e, 0, -e], [e, 1, -e], [e, 1, e]], k); face(-1, 0, 0, [[-e, 0, -e], [-e, 0, e], [-e, 1, e], [-e, 1, -e]], k); face(0, 1, 0, [[-e, 1, e], [e, 1, e], [e, 1, -e], [-e, 1, -e]], k); }
    const f = (a, k) => new T.BufferAttribute(new Float32Array(a), k), pos = f(V, 3), nor = f(Nn, 3), par = f(A, 1);
    const m = this.bm = new T.ShaderMaterial({ uniforms: { ...U }, vertexShader: `attribute float aPart;attribute vec2 iP;attribute vec4 iD;uniform float uGrow,uLod;varying vec3 vW,vN;varying vec2 vF;flat varying vec4 vI;
      void main(){float a=iD.z*.012271846,c=cos(a),s=sin(a);vec2 P=iP*.3;vec3 z=vec3(iD.x,iD.w,iD.y)*.5;float seed=fract(sin(dot(iP,vec2(.129898,.78233)))*4375.85453);
      float big=max(.01,sqrt(z.x*z.y*z.z)),D=distance(cameraPosition,vec3(P.x,0.,P.y)),k=1.-smoothstep(uLod*big*.72,uLod*big,D),r=length(P);
      float g=clamp((uGrow-r)/(120.+r*.16),0.,1.);g=1.-pow(1.-g,3.);k*=g;vec3 l=position,S=z;
      if(aPart>.5){float ok=step(9.,z.y)*step(8.,min(z.x,z.z))+step(.55,seed);l=vec3(l.x*.34+(seed-.5)*.55,1.+l.y*2.5*min(ok,1.)/max(z.y,.1),l.z*.40+(fract(seed*7.3)-.5)*.5);S.xz*=vec2(.34,.4);}
      l*=z;l.y*=k;vF=abs(normal.x)>.5?vec2(position.z*S.z+S.z*.5,l.y):abs(normal.z)>.5?vec2(position.x*S.x+S.x*.5,l.y):l.xz;vI=vec4(seed,z.y*k,aPart,k);
      vec2 q=vec2(l.x*c-l.z*s,l.x*s+l.z*c)+P;vN=vec3(normal.x*c-normal.z*s,normal.y,normal.x*s+normal.z*c);vW=vec3(q.x,l.y,q.y);gl_Position=projectionMatrix*viewMatrix*vec4(vW,1.);if(k<.01)gl_Position=vec4(2.,2.,2.,1.);}`,
    fragmentShader: SKY + `varying vec3 vW,vN;varying vec2 vF;flat varying vec4 vI;
      vec3 wall(float s){return s<.2?vec3(.62,.47,.29):s<.36?vec3(.50,.29,.20):s<.48?vec3(.30,.38,.42):s<.68?vec3(.62,.55,.45):s<.8?vec3(.47,.28,.29):s<.9?vec3(.42,.45,.33):vec3(.52,.49,.46);}
      vec3 shopC(float q){return q<.2?vec3(1.,.42,.03):q<.38?vec3(.85,.07,.05):q<.52?vec3(.05,.42,.20):q<.66?vec3(.06,.22,.75):q<.8?vec3(1.,.80,.50):vec3(.75,.10,.40);}
      void main(){vec3 n=normalize(vN),v=normalize(vW-cameraPosition),e=vec3(0.);float s=vI.x,D=distance(vW,cameraPosition),nl=max(dot(n,uSun),0.);
      vec3 b=wall(s)*(.78+.3*ns(vF*.7+s*40.));vec3 c=b*(mix(uGnd*1.2,uSkyA*1.25,n.y*.5+.5)+uKey*nl*1.15);c*=mix(.42,1.,smoothstep(0.,8.,vW.y));c+=b*vec3(1.,.5,.16)*uLamp*.42*exp(-max(vW.y,0.)*.24);
      if(n.y<.5&&vI.z<.5){vec2 g=vF/vec2(2.75,3.15),fw=clamp(fwidth(g),vec2(.002),vec2(3.)),id=floor(g),f=abs(fract(g)-.5);float far=smoothstep(.22,.85,max(fw.x,fw.y)),face=floor(n.x*2.+.5)+3.*floor(n.z*2.+.5);
        float w=(1.-smoothstep(.29-fw.x,.29+fw.x,f.x))*(1.-smoothstep(.27-fw.y,.27+fw.y,f.y))*step(1.,id.y)*step(vF.y+.9,vI.y);float r=h21(id+s*91.7+face*7.1),on=step(r,uLit);
        vec3 wc=r<.035?vec3(.45,.75,1.):mix(vec3(1.,.50,.14),vec3(1.,.74,.42),h21(id*1.7+s*9.));c=mix(c,sky(reflect(v,n))*.42+vec3(.01),w*.8*(1.-far*.7));
        vec3 lit=wc*(.26+.95*pow(h21(id+3.1+s*17.),2.))*(.7+.5*smoothstep(-.3,.3,fract(g.y)-.5));e=mix(lit*on*w,vec3(1.,.55,.2)*uLit*.13*step(3.2,vF.y),far);
        float ch=step(.96,1.-abs(fract(vF.y/3.15)-.02))*(1.-far);c*=1.-.35*ch;
        if(vF.y<4.4&&vI.y>5.){float sw=vF.x/4.3,sh=floor(sw),q=h21(vec2(sh+face*3.,s*53.)),x=fract(sw);float has=step(q,.46);float bd=smoothstep(2.95,3.0,vF.y)*(1.-smoothstep(4.1,4.15,vF.y))*step(.04,x)*step(x,.96);
          vec3 bc=shopC(fract(q*9.7));vec2 t=floor(vec2(vF.x*3.4,0.));float tx=step(.28,h21(t+sh*3.7))*step(3.32,vF.y)*step(vF.y,3.78)*step(.16,x)*step(x,.84)*step(.22,fract(vF.x*3.4));
          float op=step(vF.y,2.8)*step(.08,x)*step(x,.92);vec3 inn=vec3(1.,.62,.27)*(.35+.65*ns(vec2(vF.x*2.6,vF.y*3.3+q*50.)))*smoothstep(0.,1.6,vF.y);
          float nr=1.-smoothstep(260.,900.,D);vec3 ec=bd*mix(bc*.75,vec3(1.,.93,.78)*1.5,tx*nr)+op*inn*step(fract(q*31.),.75)*1.15;c=mix(c,vec3(.02),has*max(bd,op)*.85);e=mix(e,ec*(.32+.55*uLamp),has*(1.-smoothstep(900.,2600.,D)*.6));}
      }else if(n.y>.5){vec2 q=vF;c*=.72+.35*ns(q*.5+s*30.);}
      c+=e*(.75+.9*uNight);c=haze(c,vW)+e*.22*exp(-D*uFog*.7);gl_FragColor=vec4(clamp(c,0.,mix(6.,1.4,smoothstep(900.,2600.,D))),1.);}` });
    let st = 0; for (let k = 0; k < nC; k++) { const [i, j, c] = [head[k * 3], head[k * 3 + 1], head[k * 3 + 2]], g = new T.InstancedBufferGeometry(); g.setAttribute('position', pos); g.setAttribute('normal', nor); g.setAttribute('aPart', par); g.setIndex(I);
      g.setAttribute('iP', new T.InstancedBufferAttribute(P.subarray(st * 2, (st + c) * 2), 2)); g.setAttribute('iD', new T.InstancedBufferAttribute(D.subarray(st * 4, (st + c) * 4), 4)); g.boundingSphere = new T.Sphere(new T.Vector3((i + .5) * G, 20, (j + .5) * G), G * .72 + 60);
      const big = []; for (let a = 0; a <= 24; a++) { const u = st + Math.min(c - 1, Math.floor(c * a / 24)); big.push(Math.sqrt(D[u * 4] * D[u * 4 + 1] * Math.max(1, D[u * 4 + 3]) / 8)); } for (let a = 23; a >= 0; a--) big[a] = Math.max(big[a], big[a + 1]);
      const o = new T.Mesh(g, m); o.renderOrder = 9; o.c = c; o.big = big; o.cx = (i + .5) * G; o.cz = (j + .5) * G; this.g.add(o); this.chunks.push(o); st += c; }
  }
  update(cam) {
    const y = cam.position.y, lod = U.uLod.value; this.floor.position.set(cam.position.x, 0, cam.position.z); const low = y < 420; this.small.forEach(o => o.visible = low);
    for (const o of this.chunks) { const d = Math.hypot(Math.max(0, Math.abs(cam.position.x - o.cx) - 700), Math.max(0, Math.abs(cam.position.z - o.cz) - 700), y); let k = 0; while (k < 24 && o.big[k] * lod >= d) k++; o.geometry.instanceCount = Math.ceil(o.c * k / 24); o.visible = k > 0; o.geometry.setDrawRange(0, d < 1100 ? 60 : 30); }
  }
}
