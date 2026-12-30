// Makes the map data of the website from the world of the game: site/roads.bin and site/places.json. Usage: node tools/site.mjs
// It also prints how far each start is from Suchitra by road, for the green sign in site/app.js.
import fs from 'fs';
const w=JSON.parse(fs.readFileSync('Game/Assets/StreamingAssets/World/world.json'));
const P=[['Suchitra',0,0],['Kompally',1480,4450],['Pet Basheerabad',426,1700],['Alwal',3425,302],['Bowenpally',-390,-3800],['Bolarum',4131,3355],['Jeedimetla',-3839,3002],['Quthbullapur',-1877,577]];
let mx=[1e9,1e9,-1e9,-1e9];const big=[],small=[];let n=0;
const dp=(p,e)=>{if(p.length<3)return p;let m=0,k=0;const[a,b]=[p[0],p.at(-1)],dx=b[0]-a[0],dy=b[1]-a[1],L=Math.hypot(dx,dy)||1;for(let i=1;i<p.length-1;i++){const d=Math.abs((p[i][0]-a[0])*dy-(p[i][1]-a[1])*dx)/L;if(d>m){m=d;k=i}}return m>e?[...dp(p.slice(0,k+1),e).slice(0,-1),...dp(p.slice(k),e)]:[a,b]};
for(const e of w.edges){const p=[];for(let i=0;i<e.pts.length;i+=2)p.push([e.pts[i],e.pts[i+1]]);for(const[x,y]of p){mx[0]=Math.min(mx[0],x);mx[1]=Math.min(mx[1],y);mx[2]=Math.max(mx[2],x);mx[3]=Math.max(mx[3],y)}
 const c=/trunk|primary/.test(e.cls)?0:/secondary|tertiary/.test(e.cls)?1:2;const q=dp(p,c<2?3:8).map(v=>v.map(t=>Math.round(t/2)));n+=q.length;big.push([c,q])}
console.log('bounds',mx,'points',n);
const v=[];for(const c of[0,1,2]){const L=big.filter(b=>b[0]==c);v.push(L.length);for(const[,q]of L){v.push(q.length);for(const t of q)v.push(...t)}}
const buf=Buffer.from(new Int16Array(v).buffer);fs.writeFileSync('site/roads.bin',buf);console.log('bytes',buf.length);
// shortest way by road from Suchitra
const N=w.nodes.map(a=>Array.isArray(a)?a:[a.x,a.z]);const adj=N.map(()=>[]);for(const e of w.edges){adj[e.a].push([e.b,e.length]);if(!e.oneway)adj[e.b].push([e.a,e.length])}
const near=(x,z)=>{let b=1e9,k=0;for(const e of w.edges)if(/trunk|primary|secondary|tertiary/.test(e.cls))for(const i of[e.a,e.b]){const d=Math.hypot(N[i][0]-x,N[i][1]-z);if(d<b){b=d;k=i}}return[k,b]};
const D=N.map(()=>1e9),q=[];const s=near(0,0)[0];D[s]=0;q.push([0,s]);while(q.length){let m=0;for(let i=1;i<q.length;i++)if(q[i][0]<q[m][0])m=i;const[d,u]=q.splice(m,1)[0];if(d>D[u])continue;for(const[t,l]of adj[u])if(d+l<D[t]){D[t]=d+l;q.push([d+l,t])}}
for(const[n,x,z]of P){const[k,b]=near(x,z);console.log(n,x,z,(D[k]/1000).toFixed(1),'km  off',b|0)}
// Places for the search: areas, then the known places, without the military ones, then four landmarks that were built by hand
const list=f=>fs.readFileSync('Game/Assets/StreamingAssets/World/'+f,'utf8').split(/\r?\n/).filter(l=>l&&l[0]!='#').map(l=>l.split('|').map(s=>s.trim()));
const places=[...list('areas.txt').map(([n,x,z])=>[n,+x,+z,0,'area']),...list('known.txt').map(([n,x,z,w,k])=>[n,+x,+z,+w,k]).filter(p=>p[4]!='base'),
 ['Karachi Bakery',-35,16,0,'food'],['Reliance Trends',-17,36,0,'shop'],['My Friend’s Circle Restaurant',68,-35,0,'food'],['Telangana Thalli statue',3975,328,1,'statue']];
fs.writeFileSync('site/places.json',JSON.stringify(places));console.log('places',places.length);
