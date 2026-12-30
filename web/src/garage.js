import * as T from 'three';
import { glb, rig, BIKE, AUTO } from './things.js';
import { clamp, lerp, seg, brake, soft, softer, rnd } from './util.js';
import { sound } from './sound.js';

// A dark workshop. The motorcycle and the auto come together out of their real parts.
const strip = (x, y, z, w, d, c, i) => { const m = new T.Mesh(new T.BoxGeometry(w, .05, d), new T.MeshBasicMaterial({ color: new T.Color(c).multiplyScalar(i) })); m.position.set(x, y, z); return m; };
export class Garage {
  constructor(gl, q) { this.gl = gl; this.q = q; this.scene = new T.Scene(); this.scene.background = new T.Color(.0065, .006, .0055); this.cam = new T.PerspectiveCamera(34, 1, .05, 100); this.turn = 0; this.spin = 0; this.drag = 0; this.steer = 0; this.v = 0; this.roll = 0; this.keys = {}; this.room(); }
  room() {
    const s = this.scene, e = new T.Scene(); e.background = new T.Color(.012, .011, .011); // what the paint mirrors: long tubes on the ceiling, amber on the left, a cool door on the right
    e.add(strip(-1.3, 3.2, 0, .32, 7, '#fff1da', 16), strip(1.3, 3.2, 0, .32, 7, '#fff1da', 16)); const a = strip(-5, 1.6, .5, .1, 3, '#ff9a2a', 9); a.scale.y = 40; const b = strip(5, 1.5, -1, .1, 2.4, '#9fc4ff', 4.5); b.scale.y = 44; const c = strip(0, 1.4, 6, 5, .1, '#ffd9a8', 1.6); c.scale.y = 30; e.add(a, b, c, strip(0, -1.5, 0, 14, 14, '#2a2520', .6)); const pm = new T.PMREMGenerator(this.gl); s.environment = pm.fromScene(e, .015, .1, 50).texture; s.environmentIntensity = 1.15;
    const k = new T.DirectionalLight('#ffe2b8', 1.6); k.position.set(-3, 5, 3); const r = new T.DirectionalLight('#ffa640', 1.5); r.position.set(-4, 1.6, -4); const f = new T.DirectionalLight('#a9c8ff', .7); f.position.set(5, 2, -2); s.add(k, r, f);
    // floor: poured concrete, a turntable with the amber and black kerb round it
    this.floor = new T.Mesh(new T.PlaneGeometry(40, 40).rotateX(-Math.PI / 2), new T.ShaderMaterial({ transparent: true, uniforms: { uT: { value: 0 }, uR: { value: 0 }, uS: { value: 1 } }, vertexShader: 'varying vec3 w;void main(){w=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', fragmentShader: `uniform float uT,uR,uS;varying vec3 w;
      float h(vec2 p){p=fract(p*vec2(.1031,.1030)+.37);p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x*7.13+p.y);}float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+1.),f.x),f.y);}
      void main(){float r=length(w.xz),fw=fwidth(r)+.0005,k=n(w.xz*2.)*.5+n(w.xz*9.)*.3+n(w.xz*40.)*.2;vec3 c=vec3(.034,.031,.028)*(.6+.8*k);
        c+=vec3(1.,.72,.42)*.050*exp(-r*r*.10);vec2 g=abs(fract(w.xz/2.4+.5)-.5)*2.4;c*=1.-.6*(1.-smoothstep(.004,.012+fw,min(g.x,g.y)));
        float R=1.72*uS,a=atan(w.z,w.x)+uR,s=smoothstep(-.06,.06,sin(a*22.));float ring=smoothstep(R-fw,R+fw,r)*(1.-smoothstep(R+.12-fw,R+.12+fw,r));c=mix(c,mix(vec3(.010),vec3(.80,.36,.02),s)*(.45+.55*k),ring);
        float in0=1.-smoothstep(R-fw,R+fw,r);c=mix(c,c*1.35+.002,in0);float al=mix(.90,.80,in0)-.10*k;al=mix(al,1.,smoothstep(3.,8.,r));c*=1.-smoothstep(3.5,11.,r);gl_FragColor=vec4(c,al);}` })); this.floor.renderOrder = 2; s.add(this.floor);
    // tubes that are seen, and a shutter wall behind
    const tube = (x, z, l) => { const m = strip(x, 3.4, z, .07, l, '#fff0d6', 5); s.add(m); (this.tubes ||= []).push(m); }; for (const z of [-5.2, -2.2]) for (const x of [-2.4, 0, 2.4]) tube(x, z, 1.9);
    const w = new T.Mesh(new T.PlaneGeometry(26, 7), new T.ShaderMaterial({ vertexShader: 'varying vec2 u;varying vec3 p;void main(){u=uv;p=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', fragmentShader: 'varying vec2 u;varying vec3 p;void main(){float s=fract(p.y*7.);float l=.35+.65*smoothstep(0.,.5,s)*(1.-smoothstep(.5,1.,s))*1.6;float g=exp(-pow(p.x/5.,2.))*exp(-pow((p.y-1.2)/2.4,2.));vec3 c=vec3(.16,.088,.034)*l*g*1.9;gl_FragColor=vec4(c,1.);}' })); w.position.set(0, 3.2, -7.5); s.add(w);
    // dust in the light
    const n = 260, d = new Float32Array(n * 3); for (let i = 0; i < n; i++) d.set([(rnd(i) - .5) * 9, rnd(i + 9) * 3.2, (rnd(i + 99) - .5) * 7], i * 3); const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(d, 3)); this.dust = new T.Points(g, new T.PointsMaterial({ color: '#ffcf90', size: .012, transparent: true, opacity: .5, depthWrite: false, blending: T.AdditiveBlending })); s.add(this.dust);
  }
  async load(bike) {
    this.bike = this.kit(rig(bike, BIKE), 1); this.auto = this.kit(rig(await glb('data/auto.glb'), AUTO), 1.35); this.auto.g.visible = false; this.auto.show(0);
  }
  // Every part gets its own place in the air
  kit(model, far) {
    const g = new T.Group(), mir = new T.Group(), m2 = model.clone(true); g.add(model); mir.add(m2); mir.scale.y = -1; const parts = []; g.updateMatrixWorld(true); const col = m => { const l = []; m.traverse(o => { if (o.isMesh) l.push(o); }); return l; }, A = col(model), B = col(m2), c = new T.Vector3(), bb = new T.Box3();
    A.forEach((o, i) => { bb.setFromObject(o).getCenter(c); const s = bb.getSize(new T.Vector3()).length(); parts.push({ o, m: B[i], c: c.clone(), s, p: o.position.clone(), q: o.quaternion.clone() }); }); parts.sort((a, b) => (a.c.y - a.s * .15) - (b.c.y - b.s * .15));
    const V = new T.Vector3(), E = new T.Euler(), Qn = new T.Quaternion(), inv = new T.Matrix3(); parts.forEach((p, i) => { const a = Math.atan2(p.c.z, p.c.x + (rnd(i) - .5) * .5) + (rnd(i + 3) - .5) * .7, r = (1.15 + rnd(i + 7) * 1.0) * far; p.d = new T.Vector3(Math.cos(a) * r, (.35 + rnd(i + 11) * 1.35) * far * .75, Math.sin(a) * r * .8); p.r = new T.Euler((rnd(i + 1) - .5) * 3.6, (rnd(i + 2) - .5) * 4.4, (rnd(i + 5) - .5) * 3.6); p.t0 = i / parts.length * .62; });
    const pw = new T.Quaternion(); const show = (k, t = 0) => { for (const [i, p] of parts.entries()) { const u = 1 - brake(seg(k, p.t0, p.t0 + .38)), o = p.o; if (o.userData.u === u && u === 0) continue; o.userData.u = u; // the offset is given in the room, the part may hang on the turning handlebar
        o.parent.getWorldQuaternion(pw).invert(); g.getWorldQuaternion(Qn); V.copy(p.d).multiplyScalar(u); V.y += Math.sin(t * .9 + i) * .03 * Math.min(1, u * 3); V.applyQuaternion(Qn).applyQuaternion(pw); o.position.copy(p.p).add(V); E.set(p.r.x * u, p.r.y * u, p.r.z * u); o.quaternion.setFromEuler(E).multiply(p.q);
        if (u > 0) { const c0 = V.copy(p.c); const loc = o.parent.worldToLocal(g.localToWorld(c0.clone())); const off = loc.clone().sub(p.p); const rot = off.clone().applyEuler(E); o.position.add(off.sub(rot)); } p.m.position.copy(o.position); p.m.quaternion.copy(o.quaternion); } };
    this.scene.add(g); g.add(mir); return { g, model, m2, show, steer: model.steer, wheels: model.wheels, s2: this.twin(model, m2, model.steer), w2: model.wheels.map(w => this.twin(model, m2, w)), r: .316 };
  }
  twin(a, b, o) { const p = []; while (o !== a) { p.unshift(o.parent.children.indexOf(o)); o = o.parent; } return p.reduce((n, i) => n.children[i], b); }
  update(p, t, dt, asp, m, P, H = 1) {
    if (!this.auto) { this.floor.material.uniforms.uT.value = t; }
    const tall = asp < .85, K = this.keys, B = this.bike, A = this.auto; const phase = p < .56 ? 0 : 1; // 0 motorcycle, 1 auto
    const st = (K.a ? 1 : 0) - (K.d ? 1 : 0); this.steer = lerp(this.steer, st, 1 - Math.exp(-dt * 7)); this.v = K.w ? Math.min(14, this.v + dt * 7) : K.s ? Math.max(0, this.v - dt * 22) : Math.max(0, this.v - dt * 2.4); this.roll += this.v * dt; this.spin *= Math.exp(-dt * 2.2); this.turn += this.spin * dt ; sound.engine(this.v > .2 || K.w ? this.v : -1);
    const fov = tall ? 44 : 30; this.cam.fov = fov; this.cam.aspect = asp; const auto = softer(seg(p, .56, .64)), D = tall ? lerp(5.6, 6.6, auto) : lerp(5.0, 6.2, auto), an = -.62 + m.mx * .10, zoom = 1 + .28 * (1 - softer(seg(p, .10, .30))) , y = lerp(1.15, 1.35, auto) - m.my * .12;
    this.cam.position.set(Math.sin(an) * D * zoom, y + .35 * (zoom - 1) * 3, Math.cos(an) * D * zoom); const sx = tall ? 0 : lerp(-.62, -.80, auto), ty = tall ? lerp(.18, .34, auto) : lerp(.52, .74, auto); this.cam.lookAt(Math.cos(an) * sx, ty, -Math.sin(an) * sx); for (const m of this.tubes) m.visible = !tall; if (tall) { const R = P.room, lo = R.ride + 8, hi = R.pad - 10, per = H / (2 * D * Math.tan(fov * Math.PI / 360)), h = lerp(1.22, 1.86, auto) * per, z = clamp((hi - lo) / h, .55, 1); this.cam.zoom = z; this.cam.setViewOffset(asp * H, H, 0, H / 2 - (lerp(.50, .86, auto) - ty) * per * z - (lo + hi) / 2, asp * H, H); } else if (this.cam.view) { this.cam.zoom = 1; this.cam.clearViewOffset(); } this.cam.updateProjectionMatrix(); this.floor.material.uniforms.uS.value = lerp(1, 1.12, auto); this.floor.material.uniforms.uR.value = this.turn; this.dust.rotation.y = t * .02;
    const base = this.turn + 1.86 + Math.sin(t * .28) * .30; if (B) { const go = seg(p, .52, .62), gx = go * go * 9; B.g.visible = go < 1; B.show(seg(p, .10, .36), t); const lead = softer(seg(p, .485, .53)); const yaw = lerp(base, Math.round((base - Math.PI / 2) / (2 * Math.PI)) * 2 * Math.PI + Math.PI / 2, lead); B.g.rotation.y = yaw; const f = -gx; B.g.position.set(f * Math.sin(Math.PI / 2), 0, 0); const roll = this.roll + gx; B.wheels.concat(B.w2).forEach(w => { w.rotation.x = -roll / B.r; }); B.steer.rotation.y = B.s2.rotation.y = this.steer * .42 * (1 - lead); B.model.rotation.z = B.m2.rotation.z = this.steer * Math.min(1, this.v / 9) * .20; B.model.position.y = B.m2.position.y = this.v > .1 ? Math.sin(t * 60) * .0012 : 0; }
    if (A) { const k = seg(p, .60, .86); A.g.visible = p > .585; A.show(k, t); A.g.rotation.y = base + .78; A.wheels.concat(A.w2).forEach(w => { w.rotation.x = -this.roll / .2; }); A.steer.rotation.y = A.s2.rotation.y = this.steer * .45; A.model.position.y = A.m2.position.y = this.v > .1 ? Math.sin(t * 52) * .003 : 0; }
    this.phase = phase;
  }
}
