// City for the browser: every building as a box (8 bytes each), roads as chains, water, letters
import fs from 'fs';
const W='Game/Assets/StreamingAssets/World/',O='Builds/web3/out/';fs.mkdirSync(O,{recursive:true});
const w=JSON.parse(fs.readFileSync(W+'world.json','utf8'));const Q=.3;const q=v=>Math.max(-32767,Math.min(32767,Math.round(v/Q)));
// ---- buildings
const B=[];
for(const t of fs.readdirSync(W+'tiles')){if(!t.endsWith('.json'))continue;for(const b of JSON.parse(fs.readFileSync(W+'tiles/'+t,'utf8')).buildings||[]){
  const p=[];for(let i=0;i<b.pts.length;i+=2)p.push([b.pts[i],-b.pts[i+1]]);if(p.length<3)continue;
  let A=0;for(let i=0;i<p.length;i++){const n=p[(i+1)%p.length];A+=p[i][0]*n[1]-n[0]*p[i][1]}A=Math.abs(A)/2;
  let best=null;for(let i=0;i<p.length;i++){const n=p[(i+1)%p.length],a=Math.atan2(n[1]-p[i][1],n[0]-p[i][0]);if(Math.hypot(n[0]-p[i][0],n[1]-p[i][1])<.5)continue;const c=Math.cos(a),s=Math.sin(a);let x0=1e9,x1=-1e9,y0=1e9,y1=-1e9;for(const[x,y]of p){const u=x*c+y*s,v=-x*s+y*c;x0=Math.min(x0,u);x1=Math.max(x1,u);y0=Math.min(y0,v);y1=Math.max(y1,v)}const ar=(x1-x0)*(y1-y0);if(!best||ar<best.ar)best={ar,a,w:x1-x0,d:y1-y0,cx:((x0+x1)/2)*c-((y0+y1)/2)*s,cz:((x0+x1)/2)*s+((y0+y1)/2)*c}}
  if(!best)continue;const k=Math.min(1,Math.sqrt(A/best.ar)+.06);let a=best.a;while(a<0)a+=Math.PI;while(a>=Math.PI)a-=Math.PI;
  B.push({x:best.cx,z:best.cz,w:best.w*k,d:best.d*k,a,h:b.height,A,kind:b.kind})}}
const G=1400,ch=new Map();for(const b of B){const k=Math.floor(b.x/G)+','+Math.floor(b.z/G);(ch.get(k)||ch.set(k,[]).get(k)).push(b)}
const head=[],pos=[],dim=[];for(const[k,l]of[...ch].sort((a,b)=>b[1].length-a[1].length)){l.sort((a,b)=>b.A*b.h-a.A*a.h);const[i,j]=k.split(',').map(Number);head.push(i,j,l.length);for(const b of l){pos.push(q(b.x),q(b.z));dim.push(Math.min(255,Math.max(4,Math.round(b.w*2))),Math.min(255,Math.max(4,Math.round(b.d*2))),Math.round(b.a/Math.PI*256)&255,Math.min(255,Math.max(5,Math.round(b.h*2))))}}
const h=Buffer.from(Int32Array.from([ch.size,B.length,...head]).buffer);fs.writeFileSync(O+'city.bin',Buffer.concat([h,Buffer.from(Int16Array.from(pos).buffer),Buffer.from(Uint8Array.from(dim).buffer)]));
console.log('buildings',B.length,'chunks',ch.size,'max height',Math.max(...B.map(b=>b.h)),'bytes',fs.statSync(O+'city.bin').size);
// ---- roads: main ones chained so that lights run along them without a break
const cls=c=>/trunk|motorway/.test(c)?0:/primary/.test(c)?1:/secondary|tertiary/.test(c)?2:3;
const E=w.edges.map(e=>{const p=[];for(let i=0;i<e.pts.length;i+=2)p.push([e.pts[i],-e.pts[i+1]]);return{...e,p,c:cls(e.cls)}});
const at=w.nodes.map(()=>[]);E.forEach((e,i)=>{if(e.c<3){at[e.a].push([i,0]);at[e.b].push([i,1])}});
const used=new Set(),chains=[];const dir=(a,b)=>{const l=Math.hypot(b[0]-a[0],b[1]-a[1])||1;return[(b[0]-a[0])/l,(b[1]-a[1])/l]};
const order=E.map((e,i)=>i).filter(i=>E[i].c<3).sort((a,b)=>E[a].c-E[b].c||E[b].length-E[a].length);
for(const i of order){if(used.has(i))continue;used.add(i);const e=E[i];let pts=e.p.slice();
  const grow=(node,fwd)=>{for(;;){const tail=fwd?dir(pts.at(-2),pts.at(-1)):dir(pts[1],pts[0]);let b=null,bd=.8;for(const[j,end]of at[node]){if(used.has(j))continue;const f=E[j];if(f.oneway!==e.oneway||Math.abs(f.c-e.c)>0)continue;if(e.oneway&&(fwd?end!==0:end!==1))continue;const s=end?dir(f.p.at(-1),f.p.at(-2)):dir(f.p[0],f.p[1]);const d=s[0]*tail[0]+s[1]*tail[1];if(d>bd){bd=d;b=[j,end]}}
    if(!b)return;const f=E[b[0]];used.add(b[0]);const s=b[1]?f.p.slice().reverse():f.p;if(fwd)pts=pts.concat(s.slice(1));else pts=s.slice(1).reverse().concat(pts);node=b[1]?f.a:f.b}};
  grow(e.b,true);grow(e.a,false);chains.push({c:e.c,o:e.oneway?1:0,w:e.width,p:pts,n:e.name})}
const dp=(p,e)=>{if(p.length<3)return p;let m=0,k=0;const[a,b]=[p[0],p.at(-1)],dx=b[0]-a[0],dy=b[1]-a[1],L=Math.hypot(dx,dy)||1;for(let i=1;i<p.length-1;i++){const d=L<1.01?Math.hypot(p[i][0]-a[0],p[i][1]-a[1]):Math.abs((p[i][0]-a[0])*dy-(p[i][1]-a[1])*dx)/L;if(d>m){m=d;k=i}}return m>e?[...dp(p.slice(0,k+1),e).slice(0,-1),...dp(p.slice(k),e)]:[a,b]};
const R=[];let n=0,small=0;R.push(chains.length);for(const c of chains){const p=dp(c.p,[.6,.8,1.4][c.c]);n+=p.length;R.push(c.c|c.o<<4,Math.round(c.w*10),p.length);for(const t of p)R.push(q(t[0]),q(t[1]))}
const S=E.filter(e=>e.c==3);const at0=R.length;R.push(S.length&32767,S.length>>15);for(const e of S){const p=dp(e.p,5);small+=p.length;R.push(p.length);for(const t of p)R.push(q(t[0]),q(t[1]))}
fs.writeFileSync(O+'roads.bin',Buffer.from(Int16Array.from(R).buffer));console.log('chains',chains.length,'main points',n,'small',S.length,small,'bytes',R.length*2,'longest',chains.slice().sort((a,b)=>b.p.length-a.p.length).slice(0,6).map(c=>c.n+' '+c.p.length+' '+c.o));
// ---- the highway through Suchitra, middle between its two sides
const nh=E.filter(e=>e.c==0&&e.p.some(p=>Math.abs(p[0])<2600&&p[1]<900&&p[1]>-5600));const side=z=>{const xs=[];for(const e of nh)for(let i=1;i<e.p.length;i++){const a=e.p[i-1],b=e.p[i];if((a[1]-z)*(b[1]-z)<=0&&a[1]!==b[1])xs.push([a[0]+(b[0]-a[0])*(z-a[1])/(b[1]-a[1]),e.name,e.cls])}return xs};
const line=[];for(let z=600;z>=-5400;z-=50){const xs=side(z).filter(x=>x[2]=='trunk');if(!xs.length)continue;const v=xs.map(x=>x[0]).sort((a,b)=>a-b);line.push([z,...v.map(x=>+x.toFixed(1))])}
console.log(line.filter((_,i)=>i%6==0).map(l=>l.join(' ')).join(' | '));fs.writeFileSync(O+'nh.json',JSON.stringify(line));
// ---- water
const wa=w.areas.filter(a=>a.kind=='water').map(a=>{const p=[];for(let i=0;i<a.pts.length;i+=2)p.push([a.pts[i],-a.pts[i+1]]);return dp(p,4).map(t=>[q(t[0]),q(t[1])]).flat()}).filter(p=>p.length>=8);fs.writeFileSync(O+'water.json',JSON.stringify(wa));console.log('water',wa.length,JSON.stringify(wa).length);
// ---- letters: front and side apart, quantised
const L={};const T='Builds/trailer/letters/';const bufs=[];let off=0;
for(const f of ['logo_latin','suchitra','pet_basheerabad','kompally','bolarum','alwal','bowenpally','quthbullapur','jeedimetla']){const b=fs.readFileSync(T+f+'.bin');let o=0;const i32=()=>{o+=4;return b.readInt32LE(o-4)},f32=()=>{o+=4;return b.readFloatLE(o-4)};const N=i32(),ls=[];for(let i=0;i<N;i++){const v=i32(),fa=i32(),si=i32(),P=[],M=[],F=[];for(let k=0;k<v*3;k++)P.push(f32());for(let k=0;k<v*3;k++)M.push(f32());for(let k=0;k<fa+si;k++)F.push(i32());
   // weld equal corners, back to right-handed
   const map=new Map(),ix=[],pp=[],nn=[];for(let k=0;k<v;k++){const key=[P[3*k],P[3*k+1],-P[3*k+2]].map(x=>Math.round(x*500)).concat([M[3*k],M[3*k+1],-M[3*k+2]].map(x=>Math.round(x*40))).join();let j=map.get(key);if(j===undefined){j=pp.length/3;map.set(key,j);pp.push(P[3*k],P[3*k+1],-P[3*k+2]);nn.push(M[3*k],M[3*k+1],-M[3*k+2])}ix.push(j)}
   const tri=[];const add=(a,b2)=>{for(let k=a;k<b2;k+=3){const[x,y,z]=[ix[k],ix[k+1],ix[k+2]];if(x!==y&&y!==z&&x!==z)tri.push(x,z,y)}};add(0,fa);const fn=tri.length;add(fa,fa+si);ls.push({pp,nn,tri,fn})}
  L[f]=ls}
const pk=[];const meta={};let vb=[],nb=[],ib=[];for(const[k,ls]of Object.entries(L)){meta[k]=ls.map(l=>{const r=[vb.length/3,l.pp.length/3,ib.length,l.tri.length,l.fn];for(const x of l.pp)vb.push(Math.round(x*1000));for(const x of l.nn)nb.push(Math.round(x*127));for(const x of l.tri)ib.push(x);return r})}
while(nb.length%4)nb.push(0);const mx=Math.max(...ib.slice(0,1e5));fs.writeFileSync(O+'letters.bin',Buffer.concat([Buffer.from(Int32Array.from([vb.length,nb.length,ib.length,0]).buffer),Buffer.from(Int32Array.from(vb).buffer).length?Buffer.from(Int16Array.from(vb.map(x=>Math.max(-32767,Math.min(32767,x)))).buffer):Buffer.alloc(0),Buffer.from(Int8Array.from(nb).buffer),Buffer.from(Uint16Array.from(ib).buffer)]));fs.writeFileSync(O+'letters.json',JSON.stringify(meta));
console.log('letters verts',vb.length/3,'tris',ib.length/3,'bytes',fs.statSync(O+'letters.bin').size,'range',Math.min(...vb.slice(0,30000)),Math.max(...vb.slice(0,30000)),Object.entries(L).map(([k,l])=>k+' '+(l.reduce((m,x)=>x.pp.reduce((a,v,i)=>i%3?a:Math.max(a,v),m),0)*2).toFixed(1)).join(', '));
