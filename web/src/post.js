import * as T from 'three';

// The picture is drawn once, its bright parts are spread softly (lamps, letters, sun), then graded.
const tri = () => { const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(new Float32Array([-1, -1, 0, 3, -1, 0, -1, 3, 0]), 3)); return g; };
const VS = 'varying vec2 vU;void main(){vU=position.xy*.5+.5;gl_Position=vec4(position.xy,0.,1.);}';
const mat = (u, f) => new T.ShaderMaterial({ uniforms: u, vertexShader: VS, fragmentShader: 'varying vec2 vU;' + f, depthTest: false, depthWrite: false });
export class Post {
  constructor(gl, q) {
    this.gl = gl; this.q = q; this.cam = new T.Camera(); this.sc = new T.Scene(); this.m = new T.Mesh(tri()); this.m.frustumCulled = false; this.sc.add(this.m); this.lv = [];
    this.down = mat({ t: { value: null }, d: { value: new T.Vector2() }, k: { value: 0 } }, `uniform sampler2D t;uniform vec2 d;uniform float k;
      vec3 s(vec2 o){return texture2D(t,vU+o*d).rgb;}
      void main(){vec3 c=s(vec2(0.))*.25+(s(vec2(-1.,-1.))+s(vec2(1.,-1.))+s(vec2(-1.,1.))+s(vec2(1.,1.)))*.125+(s(vec2(-2.,0.))+s(vec2(2.,0.))+s(vec2(0.,-2.))+s(vec2(0.,2.)))*.0625;
      if(k>0.){c=min(max(c,vec3(0.)),vec3(20.));float l=max(c.r,max(c.g,c.b));c*=smoothstep(k*.55,k*1.9,l);}gl_FragColor=vec4(c,1.);}`);
    this.up = mat({ t: { value: null }, b: { value: null }, d: { value: new T.Vector2() } }, `uniform sampler2D t,b;uniform vec2 d;
      void main(){vec3 c=vec3(0.);for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){float w=(x==0?2.:1.)*(y==0?2.:1.);c+=texture2D(t,vU+vec2(x,y)*d).rgb*w;}gl_FragColor=vec4(c/16.*.86+texture2D(b,vU).rgb,1.);}`);
    this.u = { t: { value: null }, b: { value: null }, uB: { value: .16 }, uWarp: { value: 0 }, uC: { value: new T.Vector2(.5, .5) }, uFade: { value: 0 }, uTime: { value: 0 }, uAsp: { value: 1 }, uVig: { value: 1 } };
    this.out = mat(this.u, `uniform sampler2D t,b;uniform float uB,uWarp,uFade,uTime,uAsp,uVig;uniform vec2 uC;
      vec3 tone(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}
      void main(){vec2 v=vU-uC;vec3 c;
        if(uWarp>.004){c=vec3(0.);float j=fract(sin(dot(gl_FragCoord.xy,vec2(12.9898,78.233)))*43758.5);for(int i=0;i<8;i++){float k=(float(i)+j)/8.;vec2 u=uC+v*(1.-uWarp*k);c+=vec3(texture2D(t,uC+(u-uC)*(1.+uWarp*.10)).r,texture2D(t,u).g,texture2D(t,uC+(u-uC)*(1.-uWarp*.10)).b);}c/=8.;}
        else c=texture2D(t,vU).rgb;
        c=max(c,vec3(0.))+max(texture2D(b,vU).rgb,vec3(0.))*uB;
        vec2 q=(vU-.5)*vec2(min(uAsp,1.3),1.);c*=mix(1.,1.-.62*smoothstep(.25,1.05,length(q)*1.25),uVig);
        c=tone(c);c=pow(c,vec3(1./2.2));c+=(fract(sin(dot(gl_FragCoord.xy+uTime*61.,vec2(12.9898,78.233)))*43758.5)-.5)*.018;
        gl_FragColor=vec4(mix(c,vec3(.0863,.0824,.0784),uFade),1.);}`);
  }
  size(w, h) {
    const o = { type: T.HalfFloatType, depthBuffer: false, minFilter: T.LinearFilter, magFilter: T.LinearFilter };
    if (this.rt) { this.rt.dispose(); this.lv.forEach(l => { l.a.dispose(); l.b.dispose(); }); }
    this.rt = new T.WebGLRenderTarget(w, h, { ...o, depthBuffer: true, samples: this.q.msaa }); this.lv = [];
    for (let i = 0, x = w, y = h; i < this.q.bloom; i++) { x = Math.max(2, x >> 1); y = Math.max(2, y >> 1); this.lv.push({ x, y, a: new T.WebGLRenderTarget(x, y, o), b: new T.WebGLRenderTarget(x, y, o) }); }
    this.w = w; this.h = h; this.u.uAsp.value = w / h;
  }
  pass(m, to) { this.m.material = m; this.gl.setRenderTarget(to); this.gl.render(this.sc, this.cam); }
  render(scene, cam) {
    const gl = this.gl, l = this.lv, n = l.length; gl.setRenderTarget(this.rt); gl.clear(); gl.render(scene, cam);
    let src = this.rt.texture, w = this.w, h = this.h;
    for (let i = 0; i < n; i++) { this.down.uniforms.t.value = src; this.down.uniforms.d.value.set(1 / w, 1 / h); this.down.uniforms.k.value = i ? 0 : 1.15; this.pass(this.down, l[i].a); src = l[i].a.texture; w = l[i].x; h = l[i].y; }
    for (let i = n - 2; i >= 0; i--) { this.up.uniforms.t.value = i === n - 2 ? l[n - 1].a.texture : l[i + 1].b.texture; this.up.uniforms.b.value = l[i].a.texture; this.up.uniforms.d.value.set(1 / l[i + 1].x, 1 / l[i + 1].y); this.pass(this.up, l[i].b); }
    this.u.t.value = this.rt.texture; this.u.b.value = n ? l[0].b.texture : null; this.pass(this.out, null);
  }
}
