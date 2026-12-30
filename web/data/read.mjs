import fs from 'fs';
export const read=()=>{const b=fs.readFileSync('Builds/web3/out/suchitra.bin');let p=0;const i32=()=>{const v=b.readInt32LE(p);p+=4;return v};
const str=()=>{let n=0,s=0,c;do{c=b[p++];n|=(c&127)<<s;s+=7}while(c&128);const t=b.toString('utf8',p,p+n);p+=n;return t};
const M=i32(),R={};for(let i=0;i<M;i++){const name=str(),V=i32(),T=i32();const f=new Float32Array(V*14),c=new Uint8Array(V*4);for(let k=0;k<V;k++){const o=p+k*60;for(let j=0;j<14;j++)f[k*14+j]=b.readFloatLE(o+j*4);for(let j=0;j<4;j++)c[k*4+j]=b[o+56+j]}p+=V*60;const t=new Int32Array(T);for(let k=0;k<T;k++)t[k]=b.readInt32LE(p+k*4);p+=T*4;R[name]={V,T:T/3,f,c,t}}return R};
