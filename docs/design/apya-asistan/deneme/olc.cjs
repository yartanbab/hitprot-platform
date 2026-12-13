// Eşleştirme denemesi — ürün kodu DEĞİL. Çalıştırma: node olc.cjs (ayrıntı: node olc.cjs v)
const {parse,C}=require('./match.cjs');const cat=require('./catalog.cjs');const {pos,neg}=require('./tests.cjs');
const Q=cat.map(([key,topic,al])=>({key,topic,al:al.map(a=>parse(a).c)}));
const df={};for(const q of Q){const s=new Set(q.al.flatMap(a=>[...a.keys()]));for(const k of s)df[k]=(df[k]||0)+1}
const W=k=>{const base=Math.log(1+Q.length/(df[k]||.6));return base*(C[k][0]=='K'?1.25:1)};
const P={yes:+process.env.Y||.62,margin:+process.env.M||.08,maybe:+process.env.L||.34,extra:.55,unk:.35};
const learned=new Map();const sig=p=>[...p.c.keys()].sort().join("+")+"|"+[...p.unk].sort().join("+");
const acts=Q.map(x=>new Set(x.al.flatMap(a=>[...a.keys()]).filter(k=>C[k][0]=="E")));
// eylem dilleri: hiçbir hazır soruda karşılığı yoksa kesin cevap verilmez
const REAL=new Set(["SIL","YAZDIR","EKLE","ATA","YUKLE","DEGISTIR","YUKSELT","DOLDUR"]);
function ask(q,prev){const p=parse(q);if(prev&&![...p.c.keys()].some(k=>C[k][0]=="K"))for(const k of prev.p.c.keys())if(C[k][0]=="K")p.c.set(k,.9);
 const L=learned.get(sig(p));if(L){const ks=[...L];return{out:ks.length==1?"cevap":"aday",top:ks.map(key=>({key,s:1})),p,ogrenildi:true}}const hasTopic=[...p.c.keys()].some(k=>C[k][0]=='K');
 const r=Q.map(x=>{let best=0;for(const a of x.al){let hit=0,tot=0;for(const k of a.keys()){tot+=W(k);if(p.c.has(k))hit+=W(k)*p.c.get(k)}let ex=0;for(const k of p.c.keys())if(!a.has(k))ex+=W(k);best=Math.max(best,hit/(tot+P.extra*ex+P.unk*p.unk.length))}return{key:x.key,s:best}}).sort((a,b)=>b.s-a.s);
 const [a,b]=r;let out;
 const qa=[...p.c.keys()].filter(k=>REAL.has(k));const ta=acts[Q.findIndex(x=>x.key==a.key)];const foreign=qa.some(k=>(k=="SIL"||k=="YAZDIR")&&!ta.has(k));
 const exact=[...p.c].some(([k,v])=>v==1);
 if(foreign)out=hasTopic?"konu":"genel";else if(!exact&&p.unk.length>=[...p.c.keys()].length)out="genel";else if(a.s>=P.yes&&a.s-b.s>=P.margin)out='cevap';else if(a.s>=P.maybe)out='aday';else if(hasTopic)out='konu';else out='genel';
 return{out,top:r.slice(0,3),p}}
// yazım hatası üretici (sabit tohum)
let seed=7;const rnd=()=>(seed=(seed*1103515245+12345)%2147483648)/2147483648;const near={a:'sq',s:'ad',d:'sf',f:'dg',g:'fh',h:'gj',j:'hk',k:'jl',l:'ki',e:'wr',r:'et',t:'ry',y:'tu',u:'yi',i:'uo',o:'ip',p:'o',b:'vn',n:'bm',m:'n',v:'cb',c:'xv',z:'x'};
const tr=s=>s.replace(/[ışğçöü]/g,c=>({'ı':'i','ş':'s','ğ':'g','ç':'c','ö':'o','ü':'u'}[c]));
function typo(s,n){const w=s.split(' ');const idx=w.map((x,i)=>x.length>=5?i:-1).filter(i=>i>=0);for(let k=0;k<n&&idx.length;k++){const i=idx.splice(Math.floor(rnd()*idx.length),1)[0];let x=w[i];const p=1+Math.floor(rnd()*(Math.min(x.length,6)-1));const t=Math.floor(rnd()*4);
 if(t==0)x=x.slice(0,p)+x.slice(p+1);else if(t==1){const o=near[tr(x[p])]||'e';x=x.slice(0,p)+o[Math.floor(rnd()*o.length)]+x.slice(p+1)}else if(t==2&&p+1<x.length)x=x.slice(0,p)+x[p+1]+x[p]+x.slice(p+2);else x=x.slice(0,p)+x[p]+x.slice(p);w[i]=x}return w.join(' ')}
function measure(name,list){let d=0,c=0,wrong=0,other=0;const bad=[];for(const[e,q]of list){const r=ask(q);const ks=r.top.map(x=>x.key);if(r.out=='cevap'){if(ks[0]==e)d++;else{wrong++;bad.push(['YANLIŞ',q,e,ks[0]])}}else if(r.out=='aday'){if(ks.includes(e))c++;else{other++;bad.push(['aday-yok',q,e,ks.join('|')])}}else{other++;bad.push([r.out,q,e,ks[0]+' '+r.top[0].s.toFixed(2)])}}
 const n=list.length,f=x=>(100*x/n).toFixed(1).padStart(5);console.log(name.padEnd(34),'n='+n,'| doğrudan',f(d),'| aday içinde',f(c),'| toplam',f(d+c),'| kesin YANLIŞ',f(wrong),'| ötekiler',f(other));return bad}
const H=require("./holdout.cjs");
const b0=measure('temiz yazılmış',pos);measure('Türkçe harfsiz',pos.map(([e,q])=>[e,tr(q)]));
const rep=(n,k)=>Array.from({length:k}).flatMap(()=>pos.map(([e,q])=>[e,typo(q,n)]));
const b1=measure('1 yazım hatası (x10)',rep(1,10));const b2=measure('2 yazım hatası (x10)',rep(2,10));
const bh=measure("YENİ cümle, temiz",H.pos);measure("YENİ cümle, 1 hata (x10)",Array.from({length:10}).flatMap(()=>H.pos.map(([e,q])=>[e,typo(q,1)])));measure("YENİ cümle, 2 hata (x10)",Array.from({length:10}).flatMap(()=>H.pos.map(([e,q])=>[e,typo(q,2)])));
measure("HER kelimesi bozuk, elle",require("./heavy.cjs")).forEach(x=>console.log("   ",x.join(" · ")));
function negs(name,neg){let nd=0,na=0,nk=0,ng=0;const nb=[];for(const[q,t]of neg){const r=ask(q);if(r.out=="cevap"){nd++;nb.push(q+" → "+r.top[0].key)}else if(r.out=="aday"){na++;nb.push("(aday) "+q+" → "+r.top.map(x=>x.key+" "+x.s.toFixed(2)).join(", "))}else if(r.out=="konu")nk++;else ng++}console.log(name.padEnd(34),"n="+neg.length,"| kesin yanlış",nd,"| aday",na,"| konu kartı",nk,"| genel",ng);return nb}
const nh=negs("YENİ, cevabı olmayan",H.neg);let nd=0,na=0,nk=0,ng=0;const nb=[];for(const[q,t]of neg){const r=ask(q);if(r.out=='cevap'){nd++;nb.push(q+' → '+r.top[0].key+' '+r.top[0].s.toFixed(2))}else if(r.out=='aday'){na++;nb.push('(aday) '+q+' → '+r.top.map(x=>x.key+' '+x.s.toFixed(2)).join(', '))}else if(r.out=='konu')nk++;else ng++}
console.log('cevabı olmayan 30 soru: kesin yanlış',nd,'| aday',na,'| konu kartı',nk,'| genel yönlendirme',ng);
// öğrenme: kullanıcı doğru adayı seçti / yanlışı düzeltti — yalnız o yazılışın kavram imzası öğrenilir
{const all=[...pos,...H.pos];let k=0;for(const[e,q]of all){const r=ask(q);if(r.out!="cevap"||r.top[0].key!=e){const g=sig(r.p);if(!learned.has(g))learned.set(g,new Set());learned.get(g).add(e);k++}}
console.log("--- ÖĞRENME sonrası ("+k+" düzeltme)");measure("eski+yeni cümle, temiz",all);seed=99;measure("eski+yeni, 1 hata (x10)",Array.from({length:10}).flatMap(()=>all.map(([e,q])=>[e,typo(q,1)])));measure("eski+yeni, 2 hata (x10)",Array.from({length:10}).flatMap(()=>all.map(([e,q])=>[e,typo(q,2)])));negs("cevabı olmayan 45",[...neg,...H.neg]);learned.clear()}
// takip sorusu
for(const[a,b]of[["fatura nasıl eklerim","peki nasıl silerim"],["bana uygun hibe var mı","son günü ne zaman"],["projemin bütçesi nerede","kaçı riskte"],["gider nasıl eklerim","fotoğrafla olur mu"]]){const r1=ask(a),r2=ask(b,r1);console.log("takip:",a,"⇒",b,"→",r2.out,r2.top[0].key)}
if(process.argv[2]){console.log("--- YENİ temiz hatalar");bh.forEach(x=>console.log(x.join(" · ")));console.log("--- YENİ olumsuz");nh.forEach(x=>console.log(x));console.log('--- temiz hatalar');b0.forEach(x=>console.log(x.join(' · ')));console.log('--- 1 hatalı YANLIŞ');b1.filter(x=>x[0]=='YANLIŞ').slice(0,25).forEach(x=>console.log(x.join(' · ')));console.log('--- olumsuz');nb.forEach(x=>console.log(x))}
module.exports={ask};
