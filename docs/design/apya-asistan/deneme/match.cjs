// Deneme: esnek Türkçe soru eşleştirici (dış yapay zekâ yok)
const fold=s=>s.toLocaleLowerCase('tr-TR').replace(/[ışğçöüâîû]/g,c=>({'ı':'i','ş':'s','ğ':'g','ç':'c','ö':'o','ü':'u','â':'a','î':'i','û':'u'}[c]));
// kavram → kökler. tür: K=konu, E=eylem, D=durum. '=' ile başlayan kök yalnız birebir
const C={
 GIDER:['K','gider','masraf','harcama'],FIS:['K','=fis','fisi','fisini','fisler','makbuz','fotograf','foto'],FATURA:['K','fatura'],GELIR:['K','gelir','tahsilat'],
 GOREV:['K','gorev','=is','=isi','=isim','=isler','=islerim','isleri','yapilacak'],PROJE:['K','proje'],BUTCE:['K','butce'],HIBE:['K','hibe','destek','cagri','tesvik','=fon','fonlar'],
 BASVURU:['K','basvur'],TAKVIM:['K','takvim','ajanda'],BELGE:['K','belge','dosya','evrak','dokuman'],BILDIRIM:['K','bildirim','uyari'],PAKET:['K','paket','abonelik','uyelik'],
 KURUM:['K','kurum','sirket','firma'],UYUM:['K','uyum','puan','skor'],ILGI:['E','ilgi','ilgilen'],
 EKLE:['E','ekle','olustur','=ac','acar','acma','acil','aciyo','=gir','girer','giril','giriyo','girmek','kaydet'],YENI:['D','yeni'],ATA:['E','=ata','atar','atama','atiyo','sorumlu','devret'],
 GOR:['E','=gor','gorur','gorun','goru','nerede','nerde','nereden','nerden','=bul','bulur','bulab','goster','=bak','bakar'],YUKLE:['E','yukle'],
 DEGISTIR:['E','degistir','ayarla','tercih','kapat','duzenle','guncelle'],YUKSELT:['E','yukselt','buyut','yenile'],SIL:['E','=sil','siler','silin','silme','kaldir','iptal'],
 DOLDUR:['E','doldur','tamamla'],YAZDIR:['E','yazdir','indir','excel','=pdf'],
 GECIK:['D','gecik','gecmis','kacir'],HAFTA:['D','hafta','bugun'],BANA:['D','=bana','benim','ustum','uzerim'],KAC:['D','=kac','kacta','sayisi'],RISK:['D','risk','tehlike'],
 EKSIK:['D','eksik'],SON:['D','=son','deadline','bitis','yakin'],DURUM:['D','durum','asama','sonuc'],UYGUN:['D','uygun'],ANLAM:['E','=ne','demek','anlam','nedir','nasil hesap'],BIT:['D','bitmeli','bitecek','bitir']
};
const STOP=new Set(['nasil','bir','bu','mi','mu','var','ve','icin','ile','ben','biz','lazim','istiyorum','istiyom','yapilir','yapabilirim','yaparim','yapcam','nasi','acaba','lutfen','hangi','ne','zaman','olarak','o','de','da','daha','en','birine','birisine','neler','neyim','nereye','kisi','arkadasa','hangileri','olan','olur','sayfa','sayfasi','ekran','ekrani','miyim','mıyım','bende','biri','seyi','gerekiyor','gerek','olmus','kadar'].map(fold));
const roots=[];for(const[k,[t,...w]]of Object.entries(C))for(const r of w){const ex=r[0]=='=';roots.push({k,t,r:ex?r.slice(1):r,ex})}
// kökün, kelimenin en iyi ÖN EKİNE uzaklığı (ekler serbest) — komşu harf yer değişimi 1 sayılır
function prefDist(r,w){const n=r.length,m=w.length,d=Array.from({length:n+1},(_,i)=>{const a=new Array(m+1).fill(0);a[0]=i;return a});for(let j=0;j<=m;j++)d[0][j]=j;
 for(let i=1;i<=n;i++)for(let j=1;j<=m;j++){const c=r[i-1]==w[j-1]?0:1;d[i][j]=Math.min(d[i-1][j]+1,d[i][j-1]+1,d[i-1][j-1]+c);if(i>1&&j>1&&r[i-1]==w[j-2]&&r[i-2]==w[j-1])d[i][j]=Math.min(d[i][j],d[i-2][j-2]+1)}
 return Math.min(...d[n])}
const tol=n=>n<=3?0:n<=6?1:2;
function concept(w){let best=null;for(const x of roots){let dist;
  if(x.ex){dist=w==x.r?0:99}else{if(w.startsWith(x.r))dist=0;else{if(w.length<3||(w.length==3&&(x.r.length!=4||w[0]!=x.r[0])))continue;dist=prefDist(x.r,w);if(dist>tol(x.r.length))continue;if(w[0]!=x.r[0])dist+=.5;if(Math.abs(w.length-x.r.length)>6)dist+=.5}}
  if(dist>2.5)continue;const s=dist*10-x.r.length;if(!best||s<best.s)best={k:x.k,t:x.t,d:dist,s,r:x.r}}
 return best}
const stopList=[...STOP].filter(s=>s.length>=4);
const isStop=w=>STOP.has(w)||(w.length>=4&&stopList.some(s=>Math.abs(s.length-w.length)<=1&&s[0]==w[0]&&full(s,w)<=1));
function full(a,b){const n=a.length,m=b.length,d=Array.from({length:n+1},(_,i)=>{const r=new Array(m+1).fill(0);r[0]=i;return r});for(let j=0;j<=m;j++)d[0][j]=j;for(let i=1;i<=n;i++)for(let j=1;j<=m;j++){d[i][j]=Math.min(d[i-1][j]+1,d[i][j-1]+1,d[i-1][j-1]+(a[i-1]==b[j-1]?0:1));if(i>1&&j>1&&a[i-1]==b[j-2]&&a[i-2]==b[j-1])d[i][j]=Math.min(d[i][j],d[i-2][j-2]+1)}return d[n][m]}
const collapse=w=>w.replace(/(.)\1{2,}/g,'$1');
function parse(q){const out={c:new Map(),unk:[],fix:[]};const ws=fold(q).split(/[^a-z0-9]+/).filter(Boolean).map(collapse);
 for(let i=0;i<ws.length;i++){const w=ws[i];let b=null;
  if(!STOP.has(w)||w=='ne'){b=concept(w);if(b&&b.d>0&&isStop(w))b=null}
  // bölünmüş kelime: "fat ura"
  if((!b||b.d>0)&&i+1<ws.length&&!STOP.has(w)){const j=concept(w+ws[i+1]);if(j&&j.d==0&&(w+ws[i+1]).length>=5){b=j;i++}}
  if(b){const p=out.c.get(b.k)||0;out.c.set(b.k,Math.max(p,1-b.d*.15));if(b.d>0)out.fix.push(w+'→'+b.r)}else if(!isStop(w))out.unk.push(w)}
 return out}
module.exports={fold,parse,C};
