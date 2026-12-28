// Prints a camera for tools/look.sh for each named place: on the nearest road, a little way back, looking at it. Usage: node tools/views.mjs [back] "Name" ...
import fs from 'node:fs';
const w=JSON.parse(fs.readFileSync('Game/Assets/StreamingAssets/World/world.json'));let a=process.argv.slice(2),back=+a[0];if(back)a.shift();else back=16;
const E=w.edges,pts=e=>Array.from({length:e.pts.length/2},(_,i)=>[e.pts[i*2],e.pts[i*2+1]]);const P=p=>p;
for(const q of a){const [name,sel]=q.split('#');const ps=w.places.filter(p=>p.name.toLowerCase().includes(name.toLowerCase()));const p=ps[+sel||0];if(!p){console.error('none',q);continue}
 let best=[1e9];for(const e of E){const L=pts(e);for(let i=0;i+1<L.length;i++){const [ax,az]=P(L[i]),[bx,bz]=P(L[i+1]);const dx=bx-ax,dz=bz-az,l=Math.hypot(dx,dz)||1;let t=((p.x-ax)*dx+(p.z-az)*dz)/l/l;t=Math.max(0,Math.min(1,t));const x=ax+dx*t,z=az+dz*t,d=Math.hypot(p.x-x,p.z-z);if(d<best[0])best=[d,x-dx/l*back,z-dz/l*back,e.name]}}
 const [d,x,z,n]=best;const yaw=Math.atan2(p.x-x,p.z-z)*180/Math.PI;console.log(`${name.replace(/\W+/g,'_')}${sel??''}=${x.toFixed(1)},2.2,${z.toFixed(1)},${yaw.toFixed(0)},-4`);console.error(p.name,'d',d.toFixed(0),n)}
