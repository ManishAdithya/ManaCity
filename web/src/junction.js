import * as T from 'three';
import { U, SKY } from './sky.js';
import { rnd } from './util.js';
import { propMat, leafMat, trunkGeo, crown, bushGeo, palmGeo, lampGeo, poleGeo, glows, merge, box, bar } from './props.js';

// Suchitra Junction as it stands in the game: its streets, buildings, boards, wires and trees, written out by tools/unity.sh web.
// Inside this distance from the middle the game's own streets are drawn, further out the light model of the city.
export const HOLE = 126;
const LM = 150; // half the side of the map of lamp light, in metres

const read = buf => {
  const n = new DataView(buf).getInt32(0, true), h = JSON.parse(new TextDecoder().decode(new Uint8Array(buf, 4, n))), B = 4 + n;
  const get = k => { const e = h[k], b = B + e.o; if (e.t === 'f') return new Float32Array(buf, b, e.n); const s = new Uint8Array(buf, b, e.n);
    if (e.t === 'd') { const c = e.n / 2, o = new Int16Array(c); let p = 0; for (let i = 0; i < c; i++) { const z = s[i] | s[c + i] << 8; p = (p + ((z >>> 1) ^ -(z & 1))) << 16 >> 16; o[i] = p; } return o; }
    if (e.t === 'i') { const c = e.n / 3, o = new Uint32Array(c); let p = 0; for (let i = 0; i < c; i++) { const z = s[i] | s[c + i] << 8 | s[2 * c + i] << 16; p += (z >>> 1) ^ -(z & 1); o[i] = p; } return o; }
    return [s, e.k, e.n / e.k]; };
  return { h, get };
};
const RISE = `uniform float uGrow;float rise(vec2 p){float g=clamp((uGrow-length(p)-20.)/90.,0.,1.);return 1.-pow(1.-g,3.);}`;
const GLOW = `uniform sampler2D tL;vec3 spill(vec3 w,vec3 n){vec2 q=w.xz+n.xz*1.2;return texture2D(tL,q/${(LM * 2).toFixed(1)}+.5).rgb;}`;

export class Junction {
  constructor(buf, t, road, traffic) {
    const { h, get } = read(buf), g = this.g = new T.Group(), P = h.props; this.glow = this.light(P, get('pics'), get('facade')); this.uOn = road.uJun;
    const add = (geo, mat, order) => { const m = new T.Mesh(geo, mat); m.frustumCulled = false; m.renderOrder = order; g.add(m); return m; };
    const inter = (a, k, map) => { const b = new T.InterleavedBuffer(a, k), q = new T.BufferGeometry(); for (const [n, s, o] of map) q.setAttribute(n, new T.InterleavedBufferAttribute(b, s, o)); return q; };
    const u = { ...U, tL: { value: this.glow }, uOn: this.uOn, uBike: road.uBike, uHead: road.uHead };

    // ---------- Ground, paving and roads: painted one over the other like the rest of the ground
    const flat = (vs, fs) => new T.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: SKY + GLOW + `uniform vec4 uBike;uniform float uHead,uOn,uGrow;
      vec3 lit(vec3 a,vec3 w){return a*(uSkyA*1.5+uKey*.17)+(a*3.4+.006)*spill(w,vec3(0.))*uLamp;}
      vec3 head(vec3 a,vec3 w){vec2 h=w.xz-uBike.xy;float x=dot(h,uBike.zw),y=dot(h,vec2(-uBike.w,uBike.z));return (a*4.6+.018)*vec3(1.,.90,.72)*smoothstep(.7,3.6,x)*exp(-max(x,0.)/13.)*exp(-y*y/(.7+max(x,0.)*max(x,0.)*.045))*uHead;}
      float edge(vec3 w){float r=length(w.xz);return (1.-smoothstep(118.,140.,r))*smoothstep(0.,60.,uGrow-r)*uOn;}` + fs, depthTest: false, depthWrite: false, side: T.DoubleSide, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor });
    add(inter(get('flat'), 7, [['position', 3, 0], ['aC', 4, 3]]), flat('attribute vec4 aC;varying vec3 vW;varying vec4 vC;void main(){vW=position;vC=aC;gl_Position=projectionMatrix*viewMatrix*vec4(position.x,0.,position.z,1.);}', `varying vec3 vW;varying vec4 vC;
      void main(){float D=distance(vW,cameraPosition),fine=1.-smoothstep(14.,80.,D),n=ns(vW.xz*.13)*.5+ns(vW.xz*.7)*.32+ns(vW.xz*5.)*.18,k=vC.a;
      vec3 a=mix(vec3(.13,.097,.068),vec3(.235,.175,.12),n);if(k>.5&&k<1.5)a=mix(vec3(.15,.128,.105),vec3(.24,.205,.165),n);if(k>1.5&&k<2.5)a=mix(vec3(.045,.075,.022),vec3(.10,.13,.042),n);
      if(k>2.5){vec2 q=vec2(vW.x*.914+vW.z*.407,vW.z*.914-vW.x*.407)/.6,f=abs(fract(q)-.5);float gr=smoothstep(.43,.5,max(f.x,f.y))*fine;vec3 t=pow(vC.rgb,vec3(2.2));a=mix(vec3(.25,.215,.18),vec3(.31,.15,.10),step(.70,h21(floor(q)))*.65)*mix(vec3(1.),t/max(.05,dot(t,vec3(.33))),.35)*(.68+.5*n)*(1.-gr*.45);}
      float al=edge(vW);vec3 c=lit(a,vW)+head(a,vW);gl_FragColor=vec4(haze(c,vW)*al,al);}`), 5.2);
    add(inter(get('road'), 14, [['position', 2, 0], ['aU', 4, 2], ['aL', 4, 6], ['aC', 4, 10]]), flat('attribute vec4 aU,aL,aC;varying vec3 vW;varying vec4 vU,vL,vC;void main(){vW=vec3(position.x,0.,position.y);vU=aU;vL=aL;vC=aC;gl_Position=projectionMatrix*viewMatrix*vec4(vW,1.);}', `varying vec3 vW;varying vec4 vU,vL,vC;
      float bd(float x,float a,float b,float w){return smoothstep(a-w,a+w,x)*(1.-smoothstep(b-w,b+w,x));}
      void main(){vec3 v=normalize(vW-cameraPosition);float D=distance(vW,cameraPosition),fine=1.-smoothstep(12.,90.,D),n=mix(.5,ns(vW.xz*2.7)*.5+ns(vW.xz*13.)*.5,fine),big=ns(vW.xz*.09)*.6+ns(vW.xz*.31)*.4;
      float x=vU.x,y=vU.y,W=max(vU.z,1.),L=vU.w,lanes=max(1.,floor(vL.x+.5)),lw=W/lanes,one=step(.9,vL.y),mk=step(.5,vC.g),mj=step(.5,vC.r),fx=fwidth(x)*.6+.004,fy=fwidth(y)*.6+.004;
      vec3 a=vec3(.066,.063,.062)*(.62+.55*n+.34*big);float lane=fract(x/lw);a*=1.-mk*.15*exp(-pow((abs(lane-.5)-.24)*9.,2.));
      float s=0.;if(mk>.5&&mj>.5){float k=floor(x/lw+.5),dk=x-k*lw,in_=step(.5,k)*step(k,lanes-.5),mid=(1.-one)*step(abs(k-lanes*.5),.1);s=in_*(1.-mid)*bd(mod(y,9.),0.,3.,fy)*bd(dk,-.065,.065,fx)+in_*mid*bd(abs(dk),.07,.17,fx);
        float e=min(x,W-x);s+=bd(e,.28,.40,fx);for(int i=0;i<2;i++){float z=i==0?y:L-y,has=i==0?vL.z:vL.w;if(has>.5&&z<8.){float lead=i==0?(one>.5?0.:step(W*.5,x)):(one>.5?1.:step(x,W*.5));s=s*(1.-bd(z,-1.,6.4,fy))+bd(z,1.2,4.2,fy)*bd(mod(x,1.1),0.,.55,fx)+bd(z,5.3,5.75,fy)*lead;}}}
      s=clamp(s,0.,1.)*(1.-smoothstep(160.,420.,D))*(.42+.5*ns(vW.xz*1.7));a=mix(a,vec3(.62,.59,.51),s);
      float dust=smoothstep(1.6,.05,min(x,W-x)+(n-.5)*1.4)*mk*.5;a=mix(a,vec3(.21,.16,.115),dust);
      vec3 c=lit(a,vW)+head(a,vW);float fr=pow(1.-abs(v.y),5.);vec3 r=normalize(vec3(v.x+(n-.5)*.05,abs(v.y)+.012+.05*n*fine,v.z+(n-.5)*.05));c+=sky(r)*fr*(.13+.22*big)*(1.-s*.5)*(1.-.45*uNight)+spill(vW,vec3(0.))*fr*.35*uLamp;
      float al=edge(vW);gl_FragColor=vec4(haze(c,vW)*al,al);}`), 5.4);

    // ---------- Everything solid, coloured by corner
    const X = get('sx'), Y = get('sy'), Z = get('sz'), n = X.length, pos = new Int16Array(n * 4), [ns] = get('sn'), nor = new Int8Array(n * 4), [cs] = get('sc'), col = new Uint8Array(n * 4);
    for (let i = 0; i < n; i++) { pos[i * 4] = X[i]; pos[i * 4 + 1] = Y[i]; pos[i * 4 + 2] = Z[i]; for (let k = 0; k < 3; k++) nor[i * 4 + k] = ns[k * n + i] << 24 >> 24; for (let k = 0; k < 4; k++) col[i * 4 + k] = cs[k * n + i]; }
    const s = new T.BufferGeometry(); s.setAttribute('position', new T.BufferAttribute(pos, 4)); s.setAttribute('normal', new T.BufferAttribute(nor, 4, true)); s.setAttribute('aC', new T.BufferAttribute(col, 4, true)); s.setIndex(new T.BufferAttribute(get('si'), 1));
    const LIT = `vec3 nrm(vec3 n,vec3 w){return dot(n,n)<.02?normalize(cross(dFdx(w),dFdy(w))+1e-6):normalize(n);}vec3 body(vec3 a,vec3 n,vec3 v,vec3 w,float gloss){float nl=max(dot(n,uSun),0.),fr=pow(1.-max(dot(n,v),0.),4.);
      vec3 c=a*(mix(uGnd*1.25,uSkyA*1.55,n.y*.5+.5)+uKey*nl*1.1)*mix(.55,1.,smoothstep(0.,3.,w.y));c+=a*uMid*.20*max(0.,-dot(n,uSun)*.6+.4);c+=a*spill(w,n)*uLamp*4.2*exp(-max(w.y-1.,0.)*.16)+a*vec3(1.,.56,.22)*uLamp*.10;
      c+=sky(reflect(-v,n))*(.015+fr*.5)*gloss;c+=uKey*pow(max(dot(-v,uSun),0.),4.)*pow(1.-abs(dot(n,v)),2.)*1.6*a;return c;}`;
    add(s, new T.ShaderMaterial({ uniforms: u, side: T.DoubleSide, vertexShader: RISE + 'attribute vec4 aC;varying vec3 vW,vN;varying vec4 vC;void main(){vec3 p=position.xyz*.00625;p.y*=rise(p.xz);vW=p;vN=normal;vC=aC;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}', fragmentShader: SKY + GLOW + LIT + `varying vec3 vW,vN;varying vec4 vC;
      void main(){vec3 n=nrm(vN,vW),v=normalize(cameraPosition-vW);vec3 a=pow(vC.rgb,vec3(2.2))*(.80+.30*ns(vec2(vW.x+vW.z,vW.y)*.8));gl_FragColor=vec4(haze(body(a,n,v,vW,vC.a),vW),1.);}` }), 9.5);

    // ---------- Walls with windows
    add(inter(get('facade'), 17, [['position', 3, 0], ['normal', 3, 3], ['aU', 4, 6], ['aS', 4, 10], ['aC', 3, 14]]), new T.ShaderMaterial({ uniforms: u, side: T.DoubleSide, vertexShader: RISE + 'attribute vec4 aU,aS;attribute vec3 aC;varying vec3 vW,vN,vC;varying vec2 vU;flat varying vec4 vS;flat varying vec2 vB;void main(){vec3 p=position;p.y*=rise(p.xz);vW=p;vN=normal;vC=aC;vU=aU.xy;vB=aU.zw;vS=aS;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}', fragmentShader: SKY + GLOW + LIT + `varying vec3 vW,vN,vC;varying vec2 vU;flat varying vec4 vS;flat varying vec2 vB;
      void main(){vec3 n=nrm(vN,vW),v=normalize(cameraPosition-vW),e=vec3(0.);float code=floor(vS.y*2.+.5)*.5,style=code-max(0.,floor(code/16.))*16.,sd=fract(vS.x*7.31);if(code<0.)style=-1.;
      vec3 a=pow(vC,vec3(2.2))*(.78+.3*ns(vU*.7+sd*40.));bool pane=style>4.5;float gloss=.05;
      if(style>-.5&&vB.x>.5){vec2 g=vU/vS.zw*max(vec2(1.),vB),fw=clamp(fwidth(g),vec2(.002),vec2(3.)),id=floor(g),f=abs(fract(g)-.5);vec2 hs=pane?vec2(.465,.455):style>2.5?vec2(.40,.34):vec2(.27,.27);float far=smoothstep(.25,.9,max(fw.x,fw.y));
        float w=(1.-smoothstep(hs.x-fw.x,hs.x+fw.x,f.x))*(1.-smoothstep(hs.y-fw.y,hs.y+fw.y,f.y));w=mix(w,hs.x*hs.y*4.,far);float r=h21(id+floor(sd*91.7)),on=step(r,pane?.80:uLit*1.15);
        vec3 warm=r<.05&&!pane?vec3(.5,.78,1.):mix(vec3(1.,.55,.18),vec3(1.,.78,.48),h21(id*1.7+sd*9.));vec3 gl=sky(reflect(-v,n))*(.18+.5*pow(1.-max(dot(n,v),0.),3.))+(pane?a*.25*uSkyA:vec3(.008));
        float room=.55+.6*ns(vec2(vU.x*2.3,vU.y*2.9+sd*30.));vec3 lit=warm*on*(pane?.42*room*(.45+.55*smoothstep(.0,.9,fract(g.y))):.35+1.2*pow(h21(id+3.1+sd*17.),2.));e=lit*w*(.36+.48*uLamp);a=mix(a,vec3(.02),w);vec3 c=body(a,n,v,vW,gloss)*(1.-w)+gl*w+e;gl_FragColor=vec4(haze(c,vW)+e*.12,1.);return;}
      gl_FragColor=vec4(haze(body(a,n,v,vW,gloss),vW),1.);}` }), 9.5);

    // ---------- Boards and names, lit from in front
    t.anisotropy = 8; t.generateMipmaps = true; t.minFilter = T.LinearMipmapLinearFilter;
    add(inter(get('pics'), 9, [['position', 3, 0], ['normal', 3, 3], ['aU', 2, 6], ['aE', 1, 8]]), new T.ShaderMaterial({ uniforms: { ...u, t: { value: t } }, side: T.DoubleSide, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -2, vertexShader: RISE + 'attribute vec2 aU;attribute float aE;varying vec3 vW,vN;varying vec2 vU;varying float vE;void main(){vec3 p=position;p.y*=rise(p.xz);vW=p;vN=normal;vU=aU;vE=aE;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}', fragmentShader: SKY + GLOW + LIT + `uniform sampler2D t;varying vec3 vW,vN;varying vec2 vU;varying float vE;
      void main(){vec4 q=texture2D(t,vU);if(q.a<.03)discard;vec3 a=pow(q.rgb,vec3(2.2)),n=normalize(vN),v=normalize(cameraPosition-vW);vec3 c=body(a,n,v,vW,.05)+a*vE*(.30+.42*uLamp)*vec3(1.,.90,.76);gl_FragColor=vec4(haze(c,vW),q.a);}` }), 11);

    // ---------- Trees, lamps, poles, signals, parked vehicles
    const M = new T.Matrix4(), Q = new T.Quaternion(), S = new T.Vector3(), V = new T.Vector3(), UP = new T.Vector3(0, 1, 0), pick = l => l.flatMap(k => (P[k] || []).map(p => [...p, k]));
    const inst = (geo, mat, list, sc, r = 0, order = 10, dy = 0) => { if (!list.length) return null; const im = new T.InstancedMesh(geo, mat, list.length); list.forEach((p, i) => { const k = sc(p) * p[4]; im.setMatrixAt(i, M.compose(V.set(p[0], p[1] + dy, p[2]), Q.setFromAxisAngle(UP, -p[3] * Math.PI / 180), S.set(k, k, k))); }); im.frustumCulled = false; im.renderOrder = order; g.add(im); all.push({ im, list, r, own: im.instanceMatrix.array.slice() }); return im; }, all = this.all = [];
    const leaf = leafMat(), wood = propMat({ gloss: .05 }), metal = propMat({ emi: 5, gloss: .4 }), size = { Rain: 1.15, Neem: .9, Ficus: .85, Young: .5, Thorn: .55, Gulmohar: .95, Euca: 1.2 }, trees = pick(Object.keys(size)), sz = p => size[p[5]] * (.9 + .2 * rnd(p[0]));
    [0, 1].forEach(k => { const l = trees.filter((_, i) => i % 2 === k); inst(trunkGeo(), wood, l, sz, 2.6); inst(crown(k ? 5 : 1), leaf, l, sz, 2.6); });
    inst(palmGeo(), propMat({ wind: 1, both: 1, gloss: .35 }), pick(['Palm']), () => .9, 2); inst(bushGeo(), leaf, pick(['Shrub']).filter((_, i) => i % 2 === 0), () => .8);
    const lamps = pick(['Lamp']), reach = 2.6, lg = this.lampGlow = glows(lamps.length * 2); inst(lampGeo(reach), metal, lamps, () => 1, 1.3); lamps.forEach((p, i) => { const a = p[3] * Math.PI / 180, x = Math.cos(a), z = Math.sin(a); for (const k of [0, 1]) { const o = (k ? 1 : -1) * (reach + .38); lg.put(i * 2 + k, p[0] + x * o, 10.1, p[2] + z * o, 1, .58, .22, 2.6); } }); lg.sent(); g.add(lg);
    inst(poleGeo(), propMat({ gloss: .1 }), pick(['Pole']), () => 1, 1.6); inst(merge([box(0, .3, 0, .85, .6, .32, '#aaa59b'), box(.12, .3, .17, .5, .5, .02, '#55524d')]), propMat({ gloss: .2 }), pick(['Aircon']), () => 1);
    { const c = new T.CylinderGeometry(.55, .6, 1.25, 12).translate(0, .7, 0).toNonIndexed(), k = new Float32Array(c.attributes.position.count * 4).fill(.02); for (let i = 3; i < k.length; i += 4) k[i] = 1; c.setAttribute('color', new T.BufferAttribute(k, 4)); c.deleteAttribute('uv'); inst(c, propMat({ gloss: .5 }), pick(['Tanks']), () => 1); }
    // yellow and black signal posts, as at Suchitra
    const post = (h, arm) => { const o = []; for (let i = 0; i < h / .5; i++) o.push(box(0, .25 + i * .5, 0, .17, .5, .17, i & 1 ? '#17150f' : '#d79a10')); const head = (x, y) => { o.push(box(x, y, 0, .42, 1.2, .3, '#c98f12')); for (let i = 0; i < 3; i++) o.push(box(x, y + .36 - i * .36, -.17, .25, .25, .04, ['#ff2414', '#3a2a08', '#0c2a16'][i], i === 0 ? 1 : 0)); }; head(0, 3.1); if (arm) { o.push(bar([0, 6.1, 0], [4.8, 6.4, 0], .08, '#d79a10', 5)); head(4.6, 5.95); } return merge(o); };
    const sg = pick(['SignalArm', 'Signal']); inst(post(6.4, 1), propMat({ emi: 7, gloss: .3 }), sg.filter(p => p[5] === 'SignalArm'), () => 1, 1); inst(post(3.8, 0), propMat({ emi: 7, gloss: .3 }), sg.filter(p => p[5] === 'Signal'), () => 1, 1);
    const rl = this.red = glows(Math.max(1, sg.length)); this.glowRed = () => { sg.forEach((p, i) => { const a = p[3] * Math.PI / 180, arm = p[5] === 'SignalArm', o = arm ? 4.6 : 0, x = p[0] + Math.cos(a) * o + Math.sin(a) * .3, z = p[2] + Math.sin(a) * o - Math.cos(a) * .3; rl.put(i, x, arm ? 6.31 : 3.46, z, p.off ? 0 : 1.6, p.off ? 0 : .10, p.off ? 0 : .04, .9); }); rl.sent(); }; this.glowRed(); g.add(rl);
    // parked beside the road
    const like = { Auto: 'auto', Hatch: 'hatch', HatchB: 'hatch', HatchC: 'hatch', Sedan: 'sedan', SedanB: 'sedan', Suv: 'hatch', SuvC: 'hatch', Van: 'hatch' }; for (const k of ['auto', 'hatch', 'sedan']) { const im = traffic.im[k]; if (im) inst(im.geometry, im.material, pick(Object.keys(like).filter(n => like[n] === k)), p => /Suv|Van/.test(p[5]) ? 1.1 : 1, 3.4); }
  }
  // Takes away what would stand right in front of the camera: way = places [x, z] of the camera and between it and the rider
  open(way, posts) { for (const { im, list, r, own } of this.all) { if (!r) continue; const post = /Pole|Lamp|Signal/.test(list[0][5]); const m = im.instanceMatrix.array; m.set(own); list.forEach((p, i) => { if ((post || !posts) && way.some(w => Math.hypot(w[0] - p[0], w[1] - p[2]) < r)) { m.fill(0, i * 16, i * 16 + 15); p.off = 1; } else p.off = 0; }); im.instanceMatrix.needsUpdate = true; } this.glowRed(); }
  // Where lamps and lit shops throw their light on the ground
  light(P, pics, fac) {
    const N = 512, c = document.createElement('canvas'); c.width = c.height = N; const x = c.getContext('2d'); x.fillStyle = '#000'; x.fillRect(0, 0, N, N); x.globalCompositeOperation = 'lighter';
    const spot = (X, Z, r, col, k) => { const u = (X / (LM * 2) + .5) * N, v = (Z / (LM * 2) + .5) * N, R = r / (LM * 2) * N, g = x.createRadialGradient(u, v, 0, u, v, R); for (let i = 0; i <= 6; i++) { const t = i / 6, a = Math.exp(-t * t * 4.2) * (1 - t) * k; g.addColorStop(t, `rgba(${col},${a.toFixed(4)})`); } x.fillStyle = g; x.fillRect(u - R, v - R, R * 2, R * 2); };
    for (const p of P.Lamp || []) spot(p[0], p[2], 26, '255,150,58', .85); for (const p of P.Mast || []) spot(p[0], p[2], 26, '255,170,80', .5);
    const seen = new Set(), front = (a, k, i, col, s) => { const X = a[i] + a[i + 3] * 3, Z = a[i + 2] + a[i + 5] * 3, key = Math.round(X / 5) + ',' + Math.round(Z / 5); if (seen.has(key)) return; seen.add(key); spot(X, Z, 11, col, s); };
    for (let i = 0; i < pics.length; i += 27) if (pics[i + 8] > .6 && pics[i + 1] < 7) front(pics, 9, i, '255,205,140', .34);
    for (let i = 0; i < fac.length; i += 51) if (fac[i + 1] < 3 && fac[i + 11] > 4.5 && fac[i + 11] < 6 && Math.abs(fac[i + 4]) < .3) front(fac, 17, i, '255,190,110', .34);
    const t = new T.CanvasTexture(c); t.flipY = false; t.generateMipmaps = false; t.minFilter = T.LinearFilter; return t;
  }
  update(cam) { const d = Math.hypot(cam.position.x, cam.position.y, cam.position.z); this.g.visible = d < 2600; this.uOn.value = 1 - Math.min(1, Math.max(0, (d - 420) / 260)); }
}
