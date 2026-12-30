import * as T from 'three';
import { clamp, lerp } from './util.js';

// Light of the day, shared by everything in the city. 0 golden evening, 1 late dusk, 2 night.
const L = [
  { hor: [1.30, .47, .115], mid: [.50, .135, .125], zen: [.040, .050, .150], sun: [2.6, 1.05, .30], key: [1.75, .74, .27], sky: [.27, .20, .27], gnd: [.17, .095, .055], night: 0, lit: .34, lamp: .45 },
  { hor: [.62, .185, .075], mid: [.17, .060, .115], zen: [.012, .017, .062], sun: [.95, .28, .10], key: [.46, .19, .12], sky: [.105, .085, .155], gnd: [.10, .055, .034], night: .55, lit: .50, lamp: .85 },
  { hor: [.115, .052, .030], mid: [.020, .017, .034], zen: [.0035, .005, .016], sun: [.05, .025, .02], key: [.040, .045, .075], sky: [.030, .033, .062], gnd: [.070, .040, .020], night: 1, lit: .56, lamp: 1.1 },
];
const v3 = () => ({ value: new T.Vector3() }), f = v => ({ value: v });
export const U = { uSun: v3(), uHor: v3(), uMid: v3(), uZen: v3(), uSunC: v3(), uKey: v3(), uSkyA: v3(), uGnd: v3(), uNight: f(0), uLit: f(.3), uLamp: f(.5), uTime: f(0), uFog: f(1 / 2300), uGrow: f(0), uLod: f(90), uPx: f(.001), tN: { value: null } };
{ // soft noise from a small picture: much lighter for phones than working it out for every point
  const n = 256, d = new Uint8Array(n * n * 4); let s = 1234567; for (let i = 0; i < d.length; i++) { s = Math.imul(s ^ s >>> 15, 2246822519) + 40503 | 0; d[i] = (s ^ s >>> 13) & 255; } const t = new T.DataTexture(d, n, n); t.wrapS = t.wrapT = T.RepeatWrapping; t.magFilter = T.LinearFilter; t.minFilter = T.LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true; U.tN.value = t;
}
const mixTo = (u, a, b, t) => u.value.set(lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t));
export const setLight = (t, az, el = .075) => {
  t = clamp(t, 0, 1.999); const i = Math.floor(t), k = t - i, a = L[i], b = L[i + 1];
  mixTo(U.uHor, a.hor, b.hor, k); mixTo(U.uMid, a.mid, b.mid, k); mixTo(U.uZen, a.zen, b.zen, k); mixTo(U.uSunC, a.sun, b.sun, k);
  mixTo(U.uKey, a.key, b.key, k); mixTo(U.uSkyA, a.sky, b.sky, k); mixTo(U.uGnd, a.gnd, b.gnd, k);
  U.uNight.value = lerp(a.night, b.night, k); U.uLit.value = lerp(a.lit, b.lit, k); U.uLamp.value = lerp(a.lamp, b.lamp, k);
  U.uSun.value.set(Math.sin(az) * Math.cos(el), Math.sin(el), -Math.cos(az) * Math.cos(el));
};

export const SKY = /* glsl */`
uniform sampler2D tN;uniform vec3 uSun,uHor,uMid,uZen,uSunC,uKey,uSkyA,uGnd; uniform float uNight,uLit,uLamp,uTime,uFog,uPx;
float h21(vec2 p){p=fract(p*vec2(.1031,.1030)+.37);p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x*7.13+p.y);}
float ns(vec2 p){vec2 i=floor(p),f=fract(p);return texture2D(tN,(i+f*f*(3.-2.*f)+.5)/256.).r;}
vec3 sky(vec3 d){
  float h=max(d.y,0.),s=max(dot(d,uSun),0.);
  vec3 c=mix(uHor,uMid,smoothstep(0.,.24,h)); c=mix(c,uZen,smoothstep(.07,.62,h));
  float away=.5-.5*dot(normalize(d.xz+1e-4),normalize(uSun.xz));
  c=mix(c,mix(uMid,uZen,.45)*1.1,away*.72*(1.-smoothstep(.1,.6,h)));
  return c+uSunC*(pow(s,6.)*.07+pow(s,48.)*.22);
}
vec3 haze(vec3 c,vec3 w){vec3 v=w-cameraPosition;float d=length(v);v/=d;float f=1.-exp(-pow(d*uFog,1.35));return mix(c,sky(normalize(vec3(v.x,max(v.y,.015),v.z))),f);}
vec3 untone(vec3 y){y=clamp(y,0.,.97);vec3 a=2.43*y-2.51,b=.59*y-.03,c=.14*y;return(-b-sqrt(max(b*b-4.*a*c,0.)))/(2.*a);}
`;

export const makeSky = () => {
  const m = new T.Mesh(new T.SphereGeometry(1, 48, 24, 0, Math.PI * 2, 0, Math.PI * .54), new T.ShaderMaterial({
    uniforms: U, side: T.BackSide, depthTest: false, depthWrite: false,
    vertexShader: 'varying vec3 vD;void main(){vD=position;vec4 p=projectionMatrix*vec4(mat3(viewMatrix)*position*10.,1.);gl_Position=p;}',
    fragmentShader: SKY + /* glsl */`varying vec3 vD;
    float fbm(vec2 p){float a=.5,r=0.;for(int i=0;i<5;i++){r+=a*ns(p);p=p*2.03+17.1;a*=.5;}return r;}
    void main(){vec3 d=normalize(vD);vec3 c=sky(d);float s=max(dot(d,uSun),0.);
      c+=uSunC*smoothstep(.99972,.99984,s)*3.2*(1.-uNight)*smoothstep(-.01,.02,d.y);
      if(d.y>0.){vec2 q=d.xz/(d.y+.10);float k=fbm(q*vec2(.55,1.25)+vec2(uTime*.006,3.));float a=smoothstep(.46,.80,k)*smoothstep(.015,.13,d.y)*(1.-smoothstep(.55,.95,d.y));
        vec3 lit=mix(uMid*.55+uZen*.5,uHor*1.15+uSunC*.12,pow(s,1.6)*.85+.10);c=mix(c,lit,a*.62);
        vec2 g=vec2(atan(d.x,d.z)*90.,asin(d.y)*90.);vec2 id=floor(g);float r=h21(id);vec2 o=fract(g)-.5-.35*(vec2(h21(id+3.),h21(id+7.))-.5);
        c+=vec3(.9,.95,1.)*step(.962,r)*exp(-dot(o,o)*90.)*uNight*(.5+.5*sin(uTime*1.7+r*400.))*.9*smoothstep(.06,.3,d.y)*(1.-a);}
      gl_FragColor=vec4(c,1.);}`,
  }));
  m.frustumCulled = false; m.renderOrder = -100; return m;
};
