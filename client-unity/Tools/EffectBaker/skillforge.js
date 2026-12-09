// @ts-nocheck
// 스킬 이펙트 라이브러리 (SKILL FORGE V16, 'THE LAST RAID 용사 통합 모션 & 스킬 라이브러리'에서 그대로 옮김).
// 각 스킬의 fx(t, 뒤레이어, 앞레이어, S)를 게임에서 그대로 재생한다. 위치 상수(PX·TX 등)는 시전마다 setScene으로 바꾼다.
// ---------- palettes ----------
const F=['#fff4c2','#ffcf4a','#ff8a2a','#d8402a','#7a1e22'],I=['#ffffff','#bdf3ff','#6ad0f5','#3a86d0','#26407a'],D=['#f1d8ff','#b47aff','#7a40e0','#46208a','#1e0e3a'],
L=['#ffffff','#fff6a8','#9fe8ff','#4a9cff','#2a4ab0'],H=['#ffffff','#d8ffb0','#7ee86a','#2fae5a','#1a6a46'],G=['#ffffff','#fff2b0','#ffd04a','#e09a2a','#8a5420'],
BL=['#ffd0d0','#ff6070','#d8203a','#8a1028','#3a0818'],ST=['#ffffff','#dfe8f5','#a8b8d0','#6a7a98','#3a4258'],E=['#e8d8b8','#b89a70','#7a6248','#4a3a2e','#2a221c'],
PO=['#e8ffd0','#a8f060','#5cc040','#2e7a30','#183a20'],SH=['#e0d0ff','#a080e8','#6a48b8','#3a2070','#150a2a'],OUT='#0e0e14',SMK=['#8a8aa0','#5a5a70','#3a3a4c'];
const PALETTE=[...F,...I,...D,...L,...H,...G,...BL,...ST,...E,...PO,...SH,OUT,...SMK].map(h=>[parseInt(h.slice(1,3),16),parseInt(h.slice(3,5),16),parseInt(h.slice(5,7),16)]);
const BAYER=[0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5].map(v=>(v+0.5)/16);
const qcache=new Map();
function nearest(r,g,b){const k=(r<<16)|(g<<8)|b;let v=qcache.get(k);if(v!==undefined)return v;let best=0,bd=1e9;for(let i=0;i<PALETTE.length;i++){const p=PALETTE[i],d=(p[0]-r)**2*0.3+(p[1]-g)**2*0.59+(p[2]-b)**2*0.11;if(d<bd){bd=d;best=i;}}qcache.set(k,best);return best;}
function quantize(cv){const g=cv.getContext('2d'),im=g.getImageData(0,0,cv.width,cv.height),d=im.data,W=cv.width;
  for(let i=0,p=0;i<d.length;i+=4,p++){const a=d[i+3];if(!a)continue;const x=p%W,y=(p/W)|0;if(a/255<BAYER[(x&3)+((y&3)<<2)]){d[i+3]=0;continue;}
    const r=Math.min(255,d[i]*255/a),gg=Math.min(255,d[i+1]*255/a),b=Math.min(255,d[i+2]*255/a);const c=PALETTE[nearest(r|0,gg|0,b|0)];d[i]=c[0];d[i+1]=c[1];d[i+2]=c[2];d[i+3]=255;}
  g.putImageData(im,0,0);}

// ---------- helpers (draw on ctx c) ----------
let c;let W=200,Hh=110,PX=42,PY=96,BX=150,BY=56,TX=128,TY=58,GY=96;
let TIP={x:PX+15,y:PY-23};
function rng(s){return function(){s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};}
const R=(x,y,w,h,col,a=1)=>{c.globalAlpha=a;c.fillStyle=col;c.fillRect(Math.round(x),Math.round(y),Math.round(w),Math.round(h));c.globalAlpha=1;};
const disc=(x,y,r,col,a=1,sy=1)=>{if(r<=0)return;c.globalAlpha=a;c.fillStyle=col;c.beginPath();c.ellipse(x,y,r,r*sy,0,0,Math.PI*2);c.fill();c.globalAlpha=1;};
const ring=(x,y,r,th,col,a=1,sy=1,a0=0,a1=Math.PI*2)=>{if(r<=0)return;c.globalAlpha=a;c.strokeStyle=col;c.lineWidth=th;c.beginPath();c.ellipse(x,y,r,r*sy,0,a0,a1);c.stroke();c.globalAlpha=1;};
const line=(x1,y1,x2,y2,w,col,a=1)=>{c.globalAlpha=a;c.strokeStyle=col;c.lineWidth=w;c.lineCap='square';c.beginPath();c.moveTo(x1,y1);c.lineTo(x2,y2);c.stroke();c.globalAlpha=1;};
const poly=(pts,col,a=1)=>{c.globalAlpha=a;c.fillStyle=col;c.beginPath();pts.forEach((p,i)=>i?c.lineTo(p[0],p[1]):c.moveTo(p[0],p[1]));c.closePath();c.fill();c.globalAlpha=1;};
function star(x,y,r,n,col,a=1,rot=0,inner=0.32){const p=[];for(let i=0;i<n*2;i++){const rr=i%2?r*inner:r,an=rot+i*Math.PI/n;p.push([x+Math.cos(an)*rr,y+Math.sin(an)*rr]);}poly(p,col,a);}
const twinkle=(x,y,s,col,a=1)=>{R(x-s,y,s*2+1,1,col,a);R(x,y-s,1,s*2+1,col,a);if(s>2)R(x-1,y-1,3,3,col,a);};
const dia=(x,y,s,col,a=1)=>poly([[x,y-s],[x+s*0.6,y],[x,y+s],[x-s*0.6,y]],col,a);
const ease=k=>1-(1-k)*(1-k),cl=v=>Math.max(0,Math.min(1,v)),seg=(t,a,b)=>cl((t-a)/(b-a)),inw=(t,a,b)=>t>=a&&t<b;
function jag(x1,y1,x2,y2,seed,amp,w,col,a=1){const r=rng(seed),n=Math.max(3,Math.round(Math.hypot(x2-x1,y2-y1)/7));let px=x1,py=y1;c.globalAlpha=a;c.strokeStyle=col;c.lineWidth=w;c.lineJoin='miter';c.beginPath();c.moveTo(x1,y1);
  for(let i=1;i<=n;i++){const u=i/n;let x=x1+(x2-x1)*u,y=y1+(y2-y1)*u;if(i<n){x+=(r()-0.5)*amp;y+=(r()-0.5)*amp;}c.lineTo(Math.round(x),Math.round(y));}c.stroke();c.globalAlpha=1;}
// ballistic particle set: deterministic by index
function burst(x,y,t,n,seed,{spd=60,g=120,life=0.6,cols=F,size=2,up=0,shape='sq',spread=Math.PI*2,dir=0}={}){if(t<0)return;const r=rng(seed);for(let i=0;i<n;i++){const an=dir+(r()-0.5)*spread,v=spd*(0.4+r()*0.6),lf=life*(0.6+r()*0.4),k=t/lf;if(k>=1){r();continue;}
  const px=x+Math.cos(an)*v*t,py=y+Math.sin(an)*v*t*0.8-up*t+0.5*g*t*t,col=cols[Math.min(cols.length-1,Math.floor(k*cols.length))],s=Math.max(1,Math.round(size*(1-k*0.6))),al=1-k*k;
  if(shape==='dia')dia(px,py,s+1,col,al);else if(shape==='tw')twinkle(px,py,s,col,al);else R(px-s/2,py-s/2,s,s,col,al);}}
function smoke(x,y,t,n,seed,{rise=20,r0=2,r1=6,life=0.8,cols=SMK,spread=10}={}){if(t<0)return;const r=rng(seed);for(let i=0;i<n;i++){const d=r()*0.15,lf=life*(0.7+r()*0.3),k=(t-d)/lf;if(k<0||k>=1){r();r();continue;}const ox=(r()-0.5)*spread*2,oy=r()*4;
  disc(x+ox+ox*k*0.6,y-oy-rise*ease(k),r0+(r1-r0)*k,cols[Math.min(cols.length-1,Math.floor(k*cols.length))],1-k);}}
function impactStar(x,y,k,col1,col2,R0=10,n=8){if(k<0||k>1)return;if(k<0.12){disc(x,y,R0*0.9,'#ffffff');return;}const kk=(k-0.12)/0.88;star(x,y,R0*(0.7+kk*0.8),n,col1,1-kk,kk*0.6);star(x,y,R0*(0.35+kk*0.4),n,col2,1-kk,kk*0.6);}
function stepRing(x,y,k,R1,col,sy=0.5,th=3){if(k<0||k>1)return;ring(x,y,2+R1*ease(k),Math.max(1,Math.round(th*(1-k))+0.5),col,1-k*0.5,sy);}
function stunStars(x,y,t,col=G[1]){for(let i=0;i<4;i++){const an=t*5+i*Math.PI/2;twinkle(x+Math.cos(an)*12,y+Math.sin(an)*3,2,i%2?col:G[0]);}}
function bolt2(x1,y1,x2,y2,seed,k){const w=k<0.25?3:2;jag(x1,y1,x2,y2,seed,10,w+2,L[3],1-k*0.5);jag(x1,y1,x2,y2,seed,10,w,k<0.25?L[0]:L[1]);if(k<0.5){const r=rng(seed+7);for(let b=0;b<2;b++){const u=0.3+r()*0.4,bx=x1+(x2-x1)*u,by=y1+(y2-y1)*u;jag(bx,by,bx+(r()-0.5)*30,by+r()*18,seed+b*3,6,1,L[2]);}}}
function pathPos(a,b,k,arc=0){return{x:a.x+(b.x-a.x)*k,y:a.y+(b.y-a.y)*k-arc*Math.sin(Math.PI*k)};}
function swordPx(x,y,s,rot=0,a=1){c.save();c.translate(Math.round(x),Math.round(y));c.rotate(rot);c.scale(s,s);c.globalAlpha=a;const P=(pts,col)=>{c.fillStyle=col;c.beginPath();pts.forEach((p,i)=>i?c.lineTo(p[0],p[1]):c.moveTo(p[0],p[1]));c.closePath();c.fill();};const A=(x0,y0,r,a0,a1,w,col)=>{c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.arc(x0,y0,r,a0,a1);c.stroke();};const gem=(x0,y0,r,cDark,cMid,cLite)=>{P([[x0,y0-r-0.6],[x0+r+0.6,y0],[x0,y0+r+0.6],[x0-r-0.6,y0]],OUT);P([[x0,y0-r],[x0+r,y0],[x0,y0+r],[x0-r,y0]],cDark);P([[x0,y0-r],[x0,y0],[x0-r,y0]],cMid);c.fillStyle=cLite;c.fillRect(x0-r*0.45,y0-r*0.45,Math.max(0.5,r*0.35),Math.max(0.5,r*0.35));};if(s>=1.8)P([[0,2.2],[4,-3],[4,-17.4],[-4,-17.4],[-4,-3]],I[1]);P([[0,1.2],[3.2,-3.2],[3.2,-17.2],[-3.2,-17.2],[-3.2,-3.2]],OUT);P([[0,0.2],[2.5,-3.2],[2.5,-17],[-2.5,-17],[-2.5,-3.2]],G[3]);P([[0,0.2],[0,-17],[-2.5,-17],[-2.5,-3.2]],G[2]);P([[0,-1.4],[1.6,-3.8],[1.6,-16.4],[-1.6,-16.4],[-1.6,-3.8]],ST[2]);P([[0,-1.4],[0,-16.4],[-1.6,-16.4],[-1.6,-3.8]],ST[0]);c.fillStyle=ST[3];c.fillRect(-0.25,-15.8,0.5,11);gem(0,-6.5,0.9,BL[3],BL[2],BL[0]);gem(0,-12,0.9,BL[3],BL[2],BL[0]);c.fillStyle=G[1];c.fillRect(-2.5,-3.4,0.6,0.6);c.fillRect(1.9,-9.4,0.6,0.6);P([[-8.6,-17.2],[8.6,-17.2],[7.6,-20.2],[-7.6,-20.2]],OUT);P([[-8,-17.6],[8,-17.6],[7.1,-19.8],[-7.1,-19.8]],G[3]);P([[-8,-17.6],[8,-17.6],[7.6,-18.6],[-7.6,-18.6]],G[2]);for(const sd of [-1,1]){A(sd*8.3,-15.7,1.7,0,Math.PI*2,1.1,OUT);A(sd*8.3,-15.7,1.7,sd>0?-1.4:-1.7+Math.PI,sd>0?3.3:3.3+Math.PI,0.7,G[2]);c.fillStyle=G[1];c.fillRect(sd*8.3-0.4,-16.1,0.8,0.8);  P([[sd*3,-20],[sd*5.2,-22.4],[sd*4.6,-20.2]],OUT);P([[sd*3.2,-20.1],[sd*5,-22],[sd*4.4,-20.2]],G[2]);}gem(0,-19,2,BL[3],BL[2],BL[0]);P([[-1.4,-20.6],[1.4,-20.6],[1.4,-26.2],[-1.4,-26.2]],OUT);P([[-0.9,-20.8],[0.9,-20.8],[0.9,-26],[-0.9,-26]],ST[3]);c.fillStyle=ST[4];c.fillRect(0.1,-25.8,0.8,4.8);c.fillStyle=G[2];for(let k=0;k<3;k++)c.fillRect(-1,-21.8-k*1.5,2,0.55);P([[-2.4,-25.8],[2.4,-25.8],[1.6,-27],[-1.6,-27]],OUT);P([[-2,-26],[2,-26],[1.3,-26.8],[-1.3,-26.8]],G[2]);gem(0,-28.3,1.3,BL[3],BL[2],BL[0]);c.restore();c.globalAlpha=1;}
function arrowPx(x,y,ang,col=E[1],head=ST[0],fl=G[2],len=12){c.save();c.translate(Math.round(x),Math.round(y));c.rotate(ang);c.fillStyle=OUT;c.fillRect(-len,-1,len+2,3);c.fillStyle=col;c.fillRect(-len+1,0,len,1);c.fillStyle=head;poly([[4,0],[0,-2],[0,2]],head);c.fillStyle=fl;c.fillRect(-len,-2,3,1);c.fillRect(-len,2,3,1);c.restore();}
function hawkPx(x,y,f,flap){
  c.save();c.translate(Math.round(x),Math.round(y));c.scale(f,1);
  const wing=[-6,-2,2,5][((flap%4)+4)%4],tip=[-10,-5,1,6][((flap%4)+4)%4],tail=[1,0,-1,0][((flap%4)+4)%4];
  poly([[-1,-1],[-18,-5+wing],[-12,0+tip*0.25],[-5,2+tail],[-1,1]],OUT);
  poly([[1,-1],[18,-7+wing],[12,-1+tip*0.22],[5,2+tail],[1,1]],OUT);
  poly([[-1,-1],[-16,-4+wing],[-11,0+tip*0.22],[-4,1+tail],[-1,0]],E[3]);
  poly([[1,-1],[16,-6+wing],[11,-1+tip*0.2],[4,1+tail],[1,0]],E[3]);
  poly([[-2,-3],[3,-5],[8,-3],[10,0],[8,3],[2,5],[-4,4],[-7,1],[-6,-1]],OUT);
  poly([[-1,-2],[2,-4],[6,-3],[8,0],[6,2],[2,4],[-3,3],[-5,1],[-4,-1]],E[1]);
  poly([[0,-1],[2,-3],[4,-2],[5,0],[4,2],[1,3],[-1,2],[-2,0],[-1,-1]],E[0]);
  R(5,-1,2,1,'#f6e7b0'); R(6,0,1,1,OUT);
  poly([[-7,2],[-12,4+tail],[-8,5],[-3,4]],OUT); poly([[-6,2],[-10,4+tail],[-7,4],[-3,3]],E[2]);
  poly([[-2,4],[-1,7],[0,7],[0,4]],OUT); poly([[2,4],[1,7],[2,7],[3,4]],OUT);
  R(-2,5,1,2,'#d8893a'); R(2,5,1,2,'#d8893a');
  c.restore();
}
function runeCircle(x,y,r,t,col1,col2,sy=0.4,k=1){ring(x,y,r,1,col1,1,sy,0,Math.PI*2*k);ring(x,y,r*0.75,1,col2,0.9,sy,0,Math.PI*2*k);
  for(let i=0;i<8;i++){const an=i/8*Math.PI*2+t*1.2;if(i/8>k)continue;R(x+Math.cos(an)*r*0.87-1,y+Math.sin(an)*r*0.87*sy-1,2,2,(Math.floor(t*6)+i)%3?col1:col2);}}
function trapPx(x,y,a=1,blink=false){
  c.save(); c.globalAlpha=a;
  R(x-9,y-2,19,5,OUT); R(x-8,y-1,17,3,'#4a4e58'); R(x-7,y,15,1,'#7c8088');
  for(let i=0;i<5;i++){const tx=x-7+i*3; poly([[tx,y],[tx+1,y-4],[tx+2,y]],OUT,a); poly([[tx,y],[tx+1,y-3],[tx+2,y]],ST[1],a);}
  for(let i=0;i<5;i++){const tx=x-7+i*3; poly([[tx,y],[tx+1,y+4],[tx+2,y]],OUT,a); poly([[tx,y],[tx+1,y+3],[tx+2,y]],ST[2],a);}
  R(x-1,y-1,3,3,blink?BL[1]:BL[3]); if(blink) R(x,y,1,1,'#ffffff');
  c.restore();
}
// ---------- skill definitions ----------
// each: id,cls,name,tag,ref,notes,dur,hits,stop,fx(t,S,bot,top) ; P(t) -> player override {dx,dy,pose,scale,ghosts:[{dx,dy,a}],outline,tint}
// V16: shared projected shield, no body rectangle.
function projectedShield(x,y,t,a,evo,hit){
 if(a<=0)return; c.save(); c.translate(Math.round(x),Math.round(y));
 const col=evo?'#a8eaff':'#65ddff', bright='#e9ffff';
 const shape=[[-9,-16],[-4,-17],[0,-20],[4,-17],[9,-16],[12,-12],[12,1],[9,9],[4,15],[0,19],[-4,15],[-9,9],[-12,1],[-12,-12]];
 const path=(pts)=>{c.beginPath();pts.forEach(([u,v],i)=>i?c.lineTo(u,v):c.moveTo(u,v));c.closePath();};
 const edge=(pts,color,width,alpha)=>{path(pts);c.strokeStyle=color;c.lineWidth=width;c.globalAlpha=alpha*a;c.stroke();};
 path(shape);c.fillStyle='#143e75';c.globalAlpha=.18*a;c.fill();
 edge(shape,'#299acb',4,.18+hit*.25);edge(shape,col,1.6,.85);edge(shape.map(([u,v])=>[u*.78,v*.81]),col,0.7,.48);
 c.save();path(shape);c.clip();
 for(let j=-3;j<=3;j++)for(let i=-2;i<=2;i++){const xx=i*8+(j%2)*4,yy=j*7;const hex=Array.from({length:6},(_,k)=>[xx+4*Math.cos(k*Math.PI/3),yy+4*Math.sin(k*Math.PI/3)]);edge(hex,col,.5,.17+hit*.2);}
 const sy=-22+(t*30)%44; c.globalAlpha=.35*a;c.strokeStyle=bright;c.lineWidth=1;c.beginPath();c.moveTo(-15,sy);c.lineTo(15,sy);c.stroke();
 c.restore();
 edge([[-7,-12],[0,-8],[7,-12],[4,-4],[0,1],[-4,-4]],bright,1,.75);
 edge([[0,1],[4,6],[0,11],[-4,6]],col,1,.75);
 for(const [u,v] of [[-9,-16],[9,-16],[0,19],[-12,1],[12,1]]){c.globalAlpha=a;c.fillStyle=bright;c.fillRect(u-1,v-1,2,2);}
 if(hit>0){edge(shape,bright,1.8,hit);}
 c.restore();
}
function shieldDemo(t,b,top,S,evo){
 const end=evo?2.15:1.95, a=seg(t,.05,.22)*(1-seg(t,end-.2,end));
 const x=PX+25+(S.dx||0),y=PY-21;
 const impacts=evo?[.9]:[.9,1.4];
 let pulse=0;for(const h of impacts)pulse=Math.max(pulse,t>=h?1-seg(t,h,h+.22):0);
 c=top; if(a>0)projectedShield(x,y,t,a,evo,pulse);
 for(const h of impacts){const yy=y+(evo?0:h===.9?-4:4),k=seg(t,h-.28,h);if(k>0&&k<1){const xx=x+12+(TX-x-12)*(1-k);disc(xx,yy,3,F[2]);line(xx+3,yy,xx+12,yy,1,F[1],.8);}
 const q=t-h;if(q>=0&&q<.32){ring(x+12,yy,3+q*35,1,'#a8efff',1-q/.32,1.25);impactStar(x+12,yy,q/.32,'#6bdfff','#ffffff',9,6);}}
 if(evo){if(t>=.9&&t<1.03){const k=seg(t,.9,1.03);disc(x+12,y,2+k*3,'#d5ffff');for(let i=0;i<5;i++){const an=t*18+i*6.283/5;line(x+12+Math.cos(an)*8,y+Math.sin(an)*8,x+12,y,1,'#73dcff',.7);}}
 const k=seg(t,1.03,1.25);if(k>0&&k<1){const xx=x+12+(TX-x-12)*k,yy=y+(TY-y)*k;poly([[xx+6,yy],[xx,yy-3],[xx-14,yy],[xx,yy+3]],'#4caeff',.75);poly([[xx+5,yy],[xx,yy-1],[xx-8,yy],[xx,yy+1]],'#e8ffff');}const q=t-1.25;if(q>=0&&q<.4){impactStar(TX,TY,q/.4,'#7edfff','#ffffff',13,6);ring(TX,TY,4+q*32,1,'#91eaff',1-q/.4,.75);}}
}

const SK=[
// ======== MAGE ========
{cls:'mage',name:'파이어볼',tag:'딜',ref:'참고: Hyper Light Drifter · Noita 불 표현',dur:1.5,hits:[0.55],
 notes:['물방울 모양 불덩이 + 3프레임 깜빡이는 불꼬리','터질 때 흰 섬광 → 8갈래 불꽃 별 → 굵기가 줄어드는 링','검은 연기 덩어리가 피어오르고 바닥에 그을음'],
 P:t=>({pose:t<0.15?'atk':'idle'}),
 fx(t,b){if(inw(t,0,0.1))star(TIP.x,TIP.y,5,4,F[1],1,t*20);
  if(inw(t,0.08,0.55)){const k=seg(t,0.08,0.55),p=pathPos(TIP,{x:TX,y:TY},k,6);const fl=Math.floor(t*24)%3;for(let i=3;i>=1;i--){const q=pathPos(TIP,{x:TX,y:TY},Math.max(0,k-i*0.045),6);disc(q.x,q.y+(fl===i%3?1:0),4-i,i>1?F[3]:F[2]);}
   disc(p.x,p.y,4.5,F[3]);disc(p.x+0.5,p.y-0.5,3.5,F[2]);disc(p.x+1,p.y-1,2,F[1]);R(p.x+1,p.y-1,1,1,F[0]);
   for(let i=0;i<8;i++){const tb=0.08+i*0.05;if(t<tb||t>tb+0.3)continue;const q=pathPos(TIP,{x:TX,y:TY},seg(tb,0.08,0.55),6),kk=(t-tb)/0.3;R(q.x,q.y+kk*8,1,1,kk<0.5?F[1]:F[3],1-kk);}}
  const k=t-0.55;if(k>=0){impactStar(TX,TY,k/0.3,F[1],F[0],13);stepRing(TX,TY,k/0.35,30,F[2],0.7,3);smoke(TX,TY-4,k-0.05,6,3,{rise:22,r1:7});burst(TX,TY,k,14,5,{spd:90,g:160,life:0.6,cols:F.slice(0,4),size:2});
   const a=1-cl(k/1);c=b;disc(TX,GY,14,'#2a1a18',0.6*a,0.3);c=b.top;}}},
{cls:'mage',name:'체인 라이트닝',tag:'딜',ref:'참고: Risk of Rain · Enter the Gungeon 번개',dur:1.6,hits:[0.18,0.36,0.54],
 notes:['굵은 지그재그 번개 (첫 프레임은 새하얗게, 다음은 노랑·하늘)','양옆으로 작은 가지 번개가 튀어나감','맞은 몸 위로 전기가 기어다니는 잔전류'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t){for(let i=0;i<3;i++){const ts=0.18*(i+1)-0.04,k=(t-ts)/0.16;if(k<0||k>1)continue;const r=rng(i*31),to={x:TX+(r()-0.5)*24,y:TY+(r()-0.5)*20};const from=i===0?TIP:{x:to.x+(r()-0.5)*30,y:-4};
   bolt2(from.x,from.y,to.x,to.y,i*17+Math.floor(t*30),k);if(k<0.3){star(to.x,to.y,8,4,L[0],1,0.4);}else{ring(to.x,to.y,4+k*10,1,L[2],1-k,0.8);}}
  if(t>0.2&&t<1.2){for(let j=0;j<3;j++){const r=rng(Math.floor(t*12)+j*9);const x=BX-14+r()*30,y=BY-16+r()*34;jag(x,y,x+(r()-0.5)*12,y+(r()-0.5)*10,j+Math.floor(t*30),4,1,L[r()<0.5?1:2],1-seg(t,0.8,1.2));}}}},
{cls:'mage',name:'다크 오브',tag:'딜',ref:'참고: Hollow Knight 그림자 · Dead Cells 저주',dur:1.9,hits:[1.0],
 notes:['검은 핵 + 보라 테두리 + 주위를 도는 혼령 3개','맞으면 주변 픽셀을 빨아들였다가(0.1초)','공허 구멍이 열리며 보라 파편이 사방으로'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b){if(inw(t,0,0.2)){const k=seg(t,0,0.2);disc(TIP.x,TIP.y,2+k*4,D[4]);ring(TIP.x,TIP.y,2+k*4,1,D[2]);}
  if(inw(t,0.2,0.9)){const k=seg(t,0.2,0.9),p=pathPos(TIP,{x:TX,y:TY},k*k*0.3+k*0.7,4);smoke(p.x-6,p.y,0.2,1,Math.floor(t*10),{rise:2,r0:3,r1:4,life:0.3,cols:[D[3],D[4]]});
   for(let i=1;i<5;i++){const q=pathPos(TIP,{x:TX,y:TY},Math.max(0,k-i*0.035),4);disc(q.x,q.y,5-i,D[3],0.7-i*0.12);}
   disc(p.x,p.y,6,D[4]);ring(p.x,p.y,6,1,D[2]);R(p.x-3,p.y-3,2,2,D[0]);for(let i=0;i<3;i++){const an=t*9+i*2.1;R(p.x+Math.cos(an)*9-1,p.y+Math.sin(an)*6-1,2,2,D[1]);}}
  if(inw(t,0.9,1.0)){const k=seg(t,0.9,1.0);for(let i=0;i<14;i++){const an=i/14*Math.PI*2,r=30*(1-k);R(TX+Math.cos(an)*r,TY+Math.sin(an)*r*0.8,2,2,D[1]);}disc(TX,TY,6-k*2,D[4]);}
  const k=t-1.0;if(k>=0&&k<0.9){const kk=k/0.9;disc(TX,TY,Math.min(18,k*120),D[4],1-kk);ring(TX,TY,Math.min(18,k*120)+1,2,D[2],1-kk);if(k>0.25)disc(TX,TY,(k-0.25)*50,'#202230',1);
   stepRing(TX,TY,k/0.4,34,D[1],0.8,3);burst(TX,TY,k,14,9,{spd:110,g:40,life:0.6,cols:[D[0],D[1],D[2]],shape:'dia',size:2});if(k<0.1)star(TX,TY,16,6,D[0]);
   c=b;disc(TX,GY,20,D[4],0.6*(1-kk),0.3);c=b.top;}}},
{cls:'mage',name:'아이스 스피어',tag:'딜',ref:'참고: Dead Cells 냉기 · Celeste 크리스탈',dur:1.4,hits:[0.32],
 notes:['면이 나뉜 크리스탈 창 (하이라이트 1줄)','지나간 자리에 서리 결정이 떨어짐','맞으면 산산조각 + 보스 발밑에서 얼음 가시 3개 솟음'],
 P:t=>({pose:t<0.12?'atk':'idle'}),
 fx(t,b){if(inw(t,0.06,0.32)){const k=seg(t,0.06,0.32),p=pathPos(TIP,{x:TX,y:TY},k);const an=Math.atan2(TY-TIP.y,TX-TIP.x);c.save();c.translate(Math.round(p.x),Math.round(p.y));c.rotate(an);
   poly([[8,0],[3,-3],[-10,-2],[-12,0],[-10,2],[3,3]],I[4]);poly([[7,0],[3,-2],[-9,-1],[-10,0],[-9,1],[3,2]],I[2]);R(-8,-1,13,1,I[0]);R(4,-1,3,2,I[0]);c.restore();
   for(let i=0;i<6;i++){const tb=0.06+i*0.04;if(t<tb)continue;const q=pathPos(TIP,{x:TX,y:TY},seg(tb,0.06,0.32)),kk=(t-tb)/0.5;if(kk<1)dia(q.x,q.y+kk*10,1.5,kk<0.4?I[0]:I[1],1-kk);}}
  const k=t-0.32;if(k>=0){impactStar(TX,TY,k/0.25,I[1],I[0],10,4);burst(TX,TY,k,14,4,{spd:100,g:220,life:0.7,cols:[I[0],I[1],I[2]],shape:'dia',size:2});
   for(let j=0;j<3;j++){const sx=TX-14+j*14,h=[14,20,12][j]*Math.min(1,k*8)*(1-seg(k,0.6,0.9));if(h>1){poly([[sx-4,GY],[sx,GY-h],[sx+4,GY]],I[4]);poly([[sx-3,GY],[sx,GY-h+2],[sx+3,GY]],I[2]);R(sx-1,GY-h+3,1,h-4,I[0]);}}
   c=b;ring(TX,GY,10+k*30,1,I[1],1-cl(k/0.6),0.3);c=b.top;}}},
{cls:'mage',name:'힐링 서클',tag:'힐·버프',ref:'참고: Terraria · Stardew Valley 마법진',dur:2.2,hits:[],
 notes:['룬 문자가 박힌 마법진이 한 바퀴 그려지며 펼쳐짐','+ 모양과 잎사귀 픽셀이 반짝이며 올라감','부드러운 빛 대신 바깥 링이 1픽셀씩 맥박'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b){const k=seg(t,0.05,0.4),out=1-seg(t,1.8,2.2);c=b;runeCircle(PX,GY,30+(Math.floor(t*4)%2),t,H[2],H[1],0.38,k);if(out<1)ring(PX,GY,30,1,H[3],out,0.38);c=b.top;
  for(let i=0;i<10;i++){const r=rng(i*13),tb=0.3+r()*1.4,kk=(t-tb)/0.8;if(kk<0||kk>1)continue;const x=PX-24+r()*48,y=GY-4-r()*6-kk*30;if(i%3)twinkle(x,y,1,kk<0.5?H[0]:H[1],1-kk);else{R(x,y,2,1,H[2]);R(x+1,y-1,1,1,H[1]);}}
  if(Math.floor(t*3)%2&&t>0.4&&t<1.9){twinkle(PX+6,PY-34,1,H[0]);}}},
{cls:'mage',name:'아케인 실드',tag:'힐·버프',flash:[],ref:'참고: Enter the Gungeon 블랭크 · Hades 보호막',dur:2.2,hits:[1.1],
 notes:['1픽셀 테두리 육각 벌집 보호막 (가운데는 비워서 캐릭터가 잘 보이게)','반짝이는 하이라이트가 테두리를 따라 돎','맞으면 맞은 쪽 육각 칸만 하얗게 깨졌다 복구'],
 P:t=>({pose:t<0.15?'atk':'idle'}),
 fx(t){const cx=PX,cy=PY-17,k=seg(t,0,0.2),hit=t>=1.1&&t<1.35,out=1-seg(t,1.9,2.2);if(out<=0)return;
  ring(cx,cy,20*k,1,I[2],out,1.3);c.save();c.beginPath();c.ellipse(cx,cy,20*k,26*k,0,0,Math.PI*2);c.clip();
  for(let yy=-30;yy<30;yy+=7)for(let xx=-24;xx<24;xx+=8){const ox=((yy/7)&1)?4:0,hx=cx+xx+ox,hy=cy+yy;const near=hit&&hx>cx+6;c.globalAlpha=(near?1:0.35)*out;c.strokeStyle=near?I[0]:I[1];c.lineWidth=1;c.beginPath();for(let q=0;q<6;q++){const an=q/6*Math.PI*2;c[q?'lineTo':'moveTo'](hx+Math.cos(an)*4,hy+Math.sin(an)*4);}c.closePath();c.stroke();}c.restore();c.globalAlpha=1;
  const an=t*3;ring(cx,cy,20*k,2,I[0],out,1.3,an,an+0.6);if(hit){const kk=seg(t,1.1,1.35);star(cx+20,cy,7,4,I[0],1-kk);ring(cx+20,cy,3+kk*10,1,I[1],1-kk,1.3);}
  if(t>=1.0&&t<1.1){const kk=seg(t,1.0,1.1);disc(cx+60-kk*40,cy,3,F[2]);}}},
{cls:'mage',name:'마나 버스트',tag:'힐·버프',ref:'참고: Hades 축복 · 고전 RPG 버프',dur:2.0,hits:[],
 notes:['발밑에서 금빛 기둥 4개가 짧게 솟음','4갈래 반짝이 별이 몸 주위를 돌며 깜빡','버프 중엔 발밑 금색 링 + 가끔 올라가는 금가루'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b){if(t<0.12)star(PX,PY-17,14,8,G[1],1,t*8);const k=seg(t,0.05,0.5);for(let i=0;i<4;i++){const x=PX-14+i*9,h=(18+(i%2)*8)*ease(k)*(1-seg(t,0.4,0.7));if(h>1){R(x,GY-h,3,h,G[2]);R(x+1,GY-h,1,h,G[0]);}}
  for(let i=0;i<4;i++){const an=t*3+i*Math.PI/2;if((Math.floor(t*8)+i)%3)twinkle(PX+Math.cos(an)*14,PY-16+Math.sin(an)*5,2,i%2?G[0]:G[2]);}
  c=b;ring(PX,GY,13,1,G[2],0.9,0.35);c=b.top;for(let i=0;i<5;i++){const r=rng(i+3),tb=(r()*2+Math.floor(t))%2,kk=(t-tb)/0.6;if(kk>0&&kk<1)R(PX-10+r()*20,PY-4-kk*30,1,1,G[1],1-kk);}}},
{cls:'mage',name:'정화의 빛',tag:'힐·버프',ref:'참고: Hollow Knight 벤치 · 고전 성직자 마법',dur:1.8,hits:[],
 notes:['하늘에서 굵기 3단계(바깥→안쪽)로 나뉜 빛기둥이 꽂힘','깃털 모양 빛가루가 비처럼 떨어짐','발밑 십자 반짝임으로 마무리'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t){const k=seg(t,0.05,0.18),o=1-seg(t,0.8,1.3);if(o>0){const yb=GY*ease(k),w1=Math.round(7*o),w2=Math.round(4*o);R(PX-w1,0,w1*2,yb,G[2]);R(PX-w2,0,w2*2,yb,G[1]);R(PX-1,0,2,yb,'#ffffff');R(PX-w1-1,yb-2,w1*2+2,2,G[2]);}
  if(t>0.15)for(let i=0;i<10;i++){const r=rng(i*7),tb=0.15+r()*0.9,kk=(t-tb)/0.6;if(kk<0||kk>1)continue;const x=PX-16+r()*32,y=kk*GY*0.9;R(x,y,1,3,ST[0],1-kk);R(x+1,y+1,1,1,G[1],1-kk);}
  if(inw(t,0.18,0.7)){const kk=seg(t,0.18,0.7);twinkle(PX,GY-2,4+Math.round(kk*3),G[0],1-kk);ring(PX,GY,6+kk*20,1,G[2],1-kk,0.35);}}},
{cls:'mage',name:'원소 대폭주',tag:'궁극기',flashDur:0.03,ref:'참고: Noita 마법 난사 · Magicka',dur:2.4,hits:[0.42,0.58,0.74,0.9,1.06,1.22,1.38,1.54,1.7,1.86],stop:0.03,
 notes:['발밑 2겹 마법진이 서로 반대로 돌고 별 문양이 그려짐','불·얼음·흑마법·번개를 각자 다른 모양 탄으로 연사','지팡이 끝에서 4색 구슬이 회전 + 쏠 때마다 총구 섬광'],
 P:t=>({pose:t>0.2&&t<2.0?'atk':'idle'}),
 fx(t,b){const on=t>0.1&&t<2.1,k=seg(t,0.1,0.4);if(on){c=b;runeCircle(PX,GY,34,t,D[2],G[2],0.38,k);c.save();c.translate(PX,GY);c.scale(1,0.38);c.rotate(-t);c.globalAlpha=0.8*k;c.strokeStyle=D[1];c.lineWidth=1;c.beginPath();for(let i=0;i<5;i++){const a1=i/5*Math.PI*2,a2=(i+2)/5*Math.PI*2;c.moveTo(Math.cos(a1)*25,Math.sin(a1)*25);c.lineTo(Math.cos(a2)*25,Math.sin(a2)*25);}c.stroke();c.restore();c.globalAlpha=1;c=b.top;
   const cols=[F[2],I[2],D[1],L[1]];for(let i=0;i<4;i++){const an=t*14+i*Math.PI/2;R(TIP.x+Math.cos(an)*5-1,TIP.y+Math.sin(an)*5-1,2,2,cols[i]);}}
  const els=['f','i','d','l'];for(let n=0;n<10;n++){const ts=0.26+n*0.16,kk=(t-ts)/0.16,el=els[n%4];const r=rng(n*5),to={x:TX+(r()-0.5)*20,y:TY+(r()-0.5)*20};
   if(kk>=0&&kk<1){if(kk<0.2)star(TIP.x,TIP.y,4,4,'#ffffff');if(el==='l'){bolt2(TIP.x,TIP.y,to.x,to.y,n+Math.floor(t*30),kk);}else{const p=pathPos(TIP,to,kk,el==='d'?8:2);
     if(el==='f'){disc(p.x,p.y,3,F[3]);disc(p.x+0.5,p.y-0.5,2,F[1]);}else if(el==='i'){dia(p.x,p.y,3,I[2]);R(p.x,p.y-1,1,2,I[0]);}else{disc(p.x,p.y,3,D[4]);ring(p.x,p.y,3,1,D[1]);}}}
   const ki=t-ts-0.16;if(ki>=0&&ki<0.25){const col=el==='f'?F:el==='i'?I:el==='d'?D:L;impactStar(to.x,to.y,ki/0.25,col[1],col[0],7,el==='i'?4:6);}}
  if(inw(t,2.0,2.2)){const kk=seg(t,2.0,2.2);ring(TIP.x,TIP.y,4+kk*16,1,'#ffffff',1-kk);}}},
{cls:'mage',name:'대천사 강림',tag:'궁극기',ref:'참고: 고전 JRPG 천사 소환 · Hades 연출',dur:2.6,hits:[],
 notes:['깃털 3겹으로 그린 날개가 3프레임으로 펄럭임','머리 위 금빛 고리 + 뒤에서 도는 빛살 줄무늬','몸이 살짝 떠오르고 흰 깃털이 흔들리며 떨어짐'],
 P:t=>({dy:-Math.min(6,t*20)+(t>0.3?Math.round(Math.sin(t*4)):0),pose:t<0.2?'atk':'idle'}),
 fx(t,b,top,S){const k=seg(t,0,0.3),fy=S.dy,cx=PX,cy=PY-20+fy;if(t<0.2){arcBeam(cx,0,cx,GY,9,t,.8*(1-k),[G[3],G[1],G[0]]);}
  for(let i=0;i<6;i++){const an=t*0.8+i/6*Math.PI*2,L3=26+(Math.floor(t*6+i)%2)*4;c.globalAlpha=k;c.fillStyle=G[2];c.beginPath();c.moveTo(cx+Math.cos(an)*10,cy+Math.sin(an)*10);c.lineTo(cx+Math.cos(an-0.06)*L3,cy+Math.sin(an-0.06)*L3);c.lineTo(cx+Math.cos(an+0.06)*L3,cy+Math.sin(an+0.06)*L3);c.fill();c.globalAlpha=1;}
  S.behind=()=>{const fl=[0,0.12,0.22,0.12][Math.floor(t*8)%4];for(const sd of [-1,1])for(let i=5;i>=0;i--){const an=-Math.PI/2+sd*(0.5+i*0.24-fl),L3=(17-i*1.6)*k,x0=cx+sd*3,y0=cy-5;const x1=x0+Math.cos(an)*L3,y1=y0+Math.sin(an)*L3;
    line(x0,y0,x1,y1,4,OUT);line(x0,y0,x1,y1,2,i%2?ST[0]:G[1]);R(x1-1,y1-1,2,2,ST[0]);}};
  ring(cx,cy-17,6,1,G[2],k,0.35);R(cx-1,cy-19,2,1,G[0]);
  for(let i=0;i<8;i++){const r=rng(i*3),tb=0.3+r()*2,kk=(t-tb)/1.1;if(kk<0||kk>1)continue;const x=cx-20+r()*40+Math.sin(kk*9+i)*4,y=cy-20+kk*40;R(x,y,1,3,ST[0],1-kk);R(x+1,y,1,2,ST[2],1-kk);}}},
// ======== TANK ========
{cls:'tank',name:'도발',tag:'방어',ref:'참고: 만화 분노 표시 · Monster Hunter 도발',dur:1.6,hits:[],
 notes:['머리 위에 빨간 분노 마크(💢)가 통통 튀며 등장','발밑에서 두꺼운 충격파 2겹 (점점 얇아짐)','보스 머리 위 "!" 가 깜빡이며 탱커 쪽으로 고개'],
 P:t=>({pose:t<0.25?'atk':'idle'}),
 fx(t,b){const k=seg(t,0,0.15),sc=k<1?k*1.3:1+0.1*Math.sin(t*12)*(1-seg(t,0.4,0.8));const x=PX+6,y=PY-38;if(t<1.4){for(let i=0;i<4;i++){const an=i*Math.PI/2+Math.PI/4;c.save();c.translate(x+Math.cos(an)*4*sc,y+Math.sin(an)*4*sc);c.rotate(an);R(-1,-3*sc,2,6*sc,BL[2]);c.restore();}}
  c=b;stepRing(PX,GY,seg(t,0.05,0.5),60,BL[2],0.35,3);stepRing(PX,GY,seg(t,0.18,0.7),45,F[2],0.35,2);c=b.top;
  if(t>0.3&&Math.floor(t*6)%2){R(BX-8,BY-46,3,8,BL[2]);R(BX-8,BY-36,3,3,BL[2]);}}},
{cls:'tank',name:'방패 들기',tag:'방어',flash:[],ref:'참고: Halo 에너지 실드 · 성기사 보호막',dur:2.2,hits:[0.9,1.4],
 notes:['캐릭터 앞에 청색 룬 홀로그램 방패가 전개됨','반투명 육각 격자와 빛나는 방패 윤곽','피격 지점에 파문과 스파크'],
 P:t=>{let dx=0;for(const h of [0.9,1.4]){const k=seg(t,h,h+0.15);if(k>0&&k<1)dx=-2*(1-k);}return{pose:'idle',dx,dy:0};},
 fx(t,b,top,S){shieldDemo(t,b,top,S,false);}},
{cls:'tank',name:'수호 연결',tag:'방어',ref:'참고: 고전 RPG 링크 마법',dur:2.0,hits:[],
 notes:['굵은 금색 사슬 고리가 몸 주위를 돎 (고리 방향 번갈아)','앞쪽 고리는 캐릭터 앞에, 뒤쪽은 뒤에 그려 입체감','시전 순간 사슬이 촤르륵 감기는 느낌으로 펼쳐짐'],
 P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b,top,S){const k=seg(t,0,0.3),out=1-seg(t,1.7,2.0);const draw=(front)=>{for(let i=0;i<12;i++){if(i/12>k)continue;const an=t*2+i/12*Math.PI*2,s=Math.sin(an);if((s>0)!==front)continue;const x=PX+Math.cos(an)*16,y=PY-14+s*5;
   if(i%2){R(x-2,y-1,5,3,OUT,out);R(x-1,y,3,1,G[2],out);}else{R(x-1,y-2,3,5,OUT,out);R(x,y-1,1,3,G[1],out);}}};S.behind=()=>draw(false);draw(true);}},
{cls:'tank',name:'방패 돌진',tag:'방어',ref:'참고: Celeste 대시 먼지 · Zelda 방패 박치기',dur:1.8,hits:[0.32],
 notes:['출발 전 뒤로 살짝 웅크리는 예비동작','달리는 동안 발밑에 동글동글 먼지 구름 + 가로 속도선','부딪히면 큰 금빛 별 + 보스 머리 위 별이 빙글빙글 (기절)'],
 P:t=>{const k=seg(t,0.12,0.32),back=t<0.12?-2*seg(t,0,0.12):0,ret=seg(t,1.2,1.6);const dx=back+k*46*(1-ret);return{dx,pose:t>0.1&&t<0.6?'atk':'idle',ghosts:t>0.12&&t<0.4?[{dx:dx-10,a:0.5},{dx:dx-20,a:0.25}]:[]};},
 fx(t,b,top,S){const dx=S.dx;if(t>0.12&&t<0.5){for(let i=0;i<4;i++){const kk=(t-0.12-i*0.05)/0.3;if(kk<0||kk>1)continue;disc(PX+i*12-2,GY-2-kk*4,2+kk*2,ST[1],1-kk);}for(let i=0;i<4;i++)line(PX+dx-30-i*6,PY-30+i*6,PX+dx-16-i*6,PY-30+i*6,1,ST[0],0.7*(1-seg(t,0.3,0.45)));}
  const k=t-0.32;if(k>=0){impactStar(PX+dx+16,PY-18,k/0.3,G[1],G[0],14,8);burst(PX+dx+16,PY-18,k,10,2,{spd:70,g:100,life:0.5,cols:[G[0],G[1],G[2]],size:2});if(k<1.3)stunStars(BX-6,BY-44,t);}}},
{cls:'tank',name:'도끼 휘두르기',tag:'광전사',ref:'참고: Dead Cells 대형 무기 스미어',dur:1.3,hits:[0.24],stop:0.08,
 notes:['도끼 궤적이 꽉 찬 초승달 모양 스미어로 2프레임 (빨강 + 안쪽 흰 테두리)','휘두른 뒤 궤적이 체크무늬로 듬성듬성 사라짐','맞으면 히트스톱이 조금 더 길게 (묵직함)'],
 P:t=>({pose:t>0.1&&t<0.5?'atk':'idle',dx:t<0.1?-2:0}),
 fx(t){const k=seg(t,0.14,0.3);if(t>0.14&&t<0.55){const a0=-1.9,a1=a0+2.6*Math.min(1,k*1.3),al=1-seg(t,0.3,0.55),cx=PX+6,cy=PY-16;
   c.globalAlpha=al;c.fillStyle=BL[2];c.beginPath();c.ellipse(cx,cy,30,22,0,a0,a1);c.ellipse(cx+6,cy+1,20,13,0,a1,a0,true);c.fill();
   c.strokeStyle=BL[0];c.lineWidth=1;c.beginPath();c.ellipse(cx,cy,30,22,0,a0,a1);c.stroke();c.globalAlpha=1;}
  const kk=t-0.24;if(kk>=0){impactStar(TX-6,TY+4,kk/0.3,BL[1],BL[0],12,6);burst(TX-6,TY+4,kk,10,8,{spd:80,g:200,life:0.55,cols:[BL[0],BL[1],BL[2]],size:2,dir:0,spread:2.4});}}},
{cls:'tank',name:'피의 갈증',tag:'광전사',ref:'참고: Bloodborne 흡혈 · Vampire Survivors',dur:2.2,hits:[0.25],
 notes:['짧게 베고 나면 보스에서 피 방울이 곡선을 그리며 날아와 몸에 흡수','흡수될 때마다 캐릭터 테두리가 빨갛게 1프레임 번쩍','픽셀 방울 (2x2) 위주라 지저분하지 않게'],
 P:t=>({pose:t<0.3?'atk':'idle',outline:t>0.6&&t<1.8&&Math.floor(t*10)%3===0?BL[2]:null}),
 fx(t){if(t>0.15&&t<0.32){const k=seg(t,0.15,0.32);c.globalAlpha=1-k;c.strokeStyle=BL[1];c.lineWidth=2;c.beginPath();c.arc(PX+8,PY-18,18,-1.2,-1.2+k*2.2);c.stroke();c.globalAlpha=1;}
  for(let i=0;i<12;i++){const tb=0.35+i*0.1,k=(t-tb)/0.6;if(k<0||k>1)continue;const r=rng(i*11),sx=TX+(r()-0.5)*16,sy=TY+(r()-0.5)*16;const x=sx+(PX-sx)*k,y=sy+(PY-18-sy)*k-Math.sin(k*Math.PI)*(14+r()*10);R(x-1,y-1,2,2,BL[2]);R(x-1,y-1,1,1,BL[0]);R(x+(TX>x?1:-1),y,1,1,BL[3],0.7);}}},
{cls:'tank',name:'분노 축적',tag:'광전사',flash:[],ref:'참고: Street Fighter 분노 오라 · DBZ 기',dur:2.4,hits:[0.8,1.4],
 notes:['맞을 때마다 몸 테두리 빨간 불꽃 혀가 한 단계씩 커짐','픽셀 불꽃(삼각형)이 아래에서 위로 넘실거림','중첩 수만큼 머리 위 빨간 칸이 차오름'],
 P:t=>({outline:BL[2],pose:'idle'}),
 fx(t,b,top,S){const st=t<0.8?1:t<1.4?2:3;for(let i=0;i<4+st*3;i++){const r=rng(i*7+Math.floor(t*10)),x=PX-10+r()*20,h=(4+st*3)*(0.5+r()*0.6),y=GY-2-r()*20;poly([[x-2,y],[x,y-h],[x+2,y]],r()<0.5?BL[2]:F[2],0.9);R(x,y-h+1,1,2,F[1]);}
  for(let i=0;i<5;i++)R(PX-10+i*4,PY-40,3,2,i<st?BL[2]:'#2a2d3a');for(const h of [0.8,1.4]){const kk=seg(t,h,h+0.25);if(kk>0&&kk<1){ring(PX,PY-16,10+kk*14,1,BL[1],1-kk,1.2);}const fk=seg(t,h-0.25,h);if(fk>0&&fk<1)disc(PX+50-fk*40,PY-18,2,F[2]);}}},
{cls:'tank',name:'대지 강타',tag:'광전사',ref:'참고: Zelda 해머 · Hollow Knight 착지',dur:2.0,hits:[0.55],stop:0.1,
 notes:['높이 뛰어올라 공중에서 잠깐 멈췄다가 쾅','바닥이 거미줄처럼 갈라지고 돌덩이가 튀어오름','먼지 링 + 보스까지 바닥을 타고 가는 충격파'],
 P:t=>{const k=seg(t,0.1,0.55);return{dy:-Math.sin(Math.min(1,k)*Math.PI)*26*(k<0.7?1:1),pose:t>0.3&&t<0.8?'atk':'idle'};},
 fx(t,b){if(t<0.1){disc(PX,GY,6,ST[1],0.6,0.3);}const k=t-0.55;if(k<0)return;c=b;const a=1-seg(k,1,1.4);c.strokeStyle=OUT;c.lineWidth=1;c.globalAlpha=a;const r=rng(4);for(let i=0;i<8;i++){const an=i/8*Math.PI*2+r()*0.3,L2=8+r()*16;c.beginPath();c.moveTo(PX,GY);c.lineTo(PX+Math.cos(an)*L2*0.5+r()*3,GY+Math.sin(an)*L2*0.18);c.lineTo(PX+Math.cos(an)*L2,GY+Math.sin(an)*L2*0.35);c.stroke();}c.globalAlpha=1;c=b.top;
  burst(PX,GY-2,k,14,6,{spd:70,g:260,up:60,life:0.8,cols:[E[1],E[2],E[3]],size:3,dir:-Math.PI/2,spread:2.6});stepRing(PX,GY,k/0.4,30,E[0],0.35,3);
  const sk=seg(k,0,0.4);if(sk>0&&sk<1){const x=PX+sk*90;poly([[x-4,GY],[x,GY-6],[x+4,GY]],E[1],1-sk*0.5);}if(k>0.4&&k<0.6)impactStar(TX,GY-6,(k-0.4)/0.2,E[0],'#ffffff',8,6);}},
{cls:'tank',name:'절대 방어',tag:'궁극기',flash:[],ref:'참고: Overwatch 라인하르트 · Dark Souls 대방패',dur:2.6,hits:[1.0,1.4,1.8],
 notes:['거대한 탑 방패가 쿵 하고 바닥에 박히며 먼지','방패 앞쪽으로 반투명 반원 결계 (1픽셀 테두리)','공격이 닿을 때마다 결계에 물결 링 + 금빛 스파크'],
 P:t=>({pose:t>0.05&&t<2.4?'atk':'idle'}),
 fx(t){if(t<0.05||t>2.4)return;const k=seg(t,0.05,0.2),x=PX+16,y=GY-(1-k)*30;R(x-7,y-30,15,31,OUT);R(x-6,y-29,13,29,G[3]);R(x-4,y-27,9,25,I[3]);R(x-1,y-26,3,23,G[1]);R(x-4,y-17,9,3,G[1]);R(x-3,y-26,1,20,'#7aa8e8');
  if(t>=0.2&&t<0.5){const kk=seg(t,0.2,0.5);smoke(x,GY,kk*0.6,5,8,{rise:6,r0:2,r1:5,life:0.6,cols:[E[0],E[1]],spread:12});}
  const ka=seg(t,0.2,0.4);ring(x,PY-16,30*ka,1,G[2],0.8*(1-seg(t,2.2,2.4)),1.2,-1.3,1.3);
  for(const h of [1.0,1.4,1.8]){const fk=seg(t,h-0.2,h);if(fk>0&&fk<1)disc(x+70-fk*38,PY-16+(h-1.4)*20,3,F[2]);const kk=seg(t,h,h+0.35);if(kk>0&&kk<1){const yy=PY-16+(h-1.4)*20;ring(x+30,yy,3+kk*10,1,G[0],1-kk,1.5,-1.5,1.5);impactStar(x+30,yy,kk,G[1],G[0],6,4);}}}},
{cls:'tank',name:'버서커 모드',tag:'궁극기 · ✔ 기존 유지',flash:[],ref:'지금 게임에 들어간 디자인 그대로 (확정)',dur:2.6,hits:[],
 notes:['붉은 섬광 + 충격파와 함께 몸이 1.3배로 커짐','몸 전체가 붉게 물들고 발밑 붉은 빛 + 불꽃이 계속 솟아오름','머리 위로 연기가 피어오름 (현재 게임 버전과 동일)'],
 P:t=>({scale:t>0.3?1.3:1,filter:t>0.3?'sepia(1) saturate(7) hue-rotate(-45deg) brightness(1.05)':'none',dx:t>0.3?Math.sin(t*3)*10:0}),
 fx(){},legacy(g,t,S){zerkL(g,t,S);}},
// ======== SWORDSMAN ========
{cls:'swordsman',name:'돌진 베기',tag:'연속베기',ref:'참고: Katana Zero · Hyper Light Drifter 대시',dur:1.6,hits:[0.3],
 notes:['2프레임 만에 순간이동하듯 돌진, 지나간 길에 흰 잔상 3개','보스를 가로지르는 1픽셀 흰 선 → 선이 위아래로 갈라지며 사라짐','0.2초 늦게 베인 자리에서 스파크'],
 P:t=>{const k=seg(t,0.18,0.24),back=seg(t,1.1,1.4);const dx=k*120*(1-back);return{dx,pose:t>0.1&&t<0.6?'atk':'idle',ghosts:t>0.22&&t<0.6?[{dx:30,a:0.6,col:ST[0]},{dx:60,a:0.4,col:ST[1]},{dx:90,a:0.25,col:ST[2]}].map(g=>({...g,a:g.a*(1-seg(t,0.3,0.6))})):[]};},
 fx(t){if(t>0.22&&t<0.6){const k=seg(t,0.24,0.6);if(k<0.2)line(PX,PY-18,PX+130,PY-18,1,'#ffffff');else{const o=k*6;line(PX+10,PY-18-o,PX+130,PY-18-o,1,ST[1],1-k);line(PX+10,PY-18+o,PX+130,PY-18+o,1,ST[2],1-k);}}
  const k=t-0.5;if(k>=0)impactStar(TX,PY-18,k/0.3,ST[1],ST[0],10,4);if(k>=0)burst(TX,PY-18,k,8,3,{spd:70,g:120,life:0.5,cols:[ST[0],ST[1]],size:1});}},
{cls:'swordsman',name:'회전베기',tag:'연속베기',flash:[],ref:'참고: Diablo 회오리 · Dead Cells 회전 공격',dur:1.8,hits:[0.3,0.5,0.7,0.9],stop:0.03,
 notes:['몸 둘레에 원형 스미어(굵은 흰 링)가 2프레임씩 번갈아 그려짐','바깥으로 짧은 바람 줄기가 튀어나감','캐릭터가 좌우로 빠르게 뒤집히며 회전 표현'],
 P:t=>({face:t>0.15&&t<1.1?(Math.floor(t*16)%2?1:-1):1,pose:t>0.15&&t<1.1?'atk':'idle'}),
 fx(t){if(t>0.15&&t<1.1){const fr=Math.floor(t*16)%2,a0=t*14;ring(PX,PY-14,22,3,ST[1],0.9,0.55,a0,a0+4.2);ring(PX,PY-14,22,1,'#ffffff',1,0.55,a0+fr,a0+fr+2.5);
   for(let i=0;i<4;i++){const an=a0+i*1.57,r1=26,r2=32;line(PX+Math.cos(an)*r1,PY-14+Math.sin(an)*r1*0.55,PX+Math.cos(an)*r2,PY-14+Math.sin(an)*r2*0.55,1,ST[2],0.8);}}
  for(const h of [0.3,0.5,0.7,0.9]){const kk=seg(t,h,h+0.2);if(kk>0&&kk<1)twinkle(PX+26,PY-14+(h*30%8)-4,3,ST[0],1-kk);}}},
{cls:'swordsman',name:'출혈 일격',tag:'연속베기',ref:'참고: Dead Cells · Blasphemous 피 연출',dur:1.6,hits:[0.24],
 notes:['붉은 초승달 스미어 (안쪽 흰 테두리)','맞은 곳에서 피가 포물선으로 튀고 바닥에 핏자국 점','출혈 중엔 보스 몸에서 핏방울이 뚝뚝'],
 P:t=>({pose:t>0.1&&t<0.45?'atk':'idle'}),
 fx(t,b){if(t>0.14&&t<0.45){const k=seg(t,0.14,0.26),al=1-seg(t,0.26,0.45),a0=-1.6,a1=a0+2.2*k,cx=PX+8,cy=PY-18;c.globalAlpha=al;c.fillStyle=BL[2];c.beginPath();c.ellipse(cx,cy,24,18,0,a0,a1);c.ellipse(cx+5,cy,16,11,0,a1,a0,true);c.fill();c.strokeStyle='#ffffff';c.lineWidth=1;c.beginPath();c.ellipse(cx+5,cy,16,11,0,a0,a1);c.stroke();c.globalAlpha=1;}
  const k=t-0.24;if(k>=0){impactStar(TX-4,TY,k/0.25,BL[1],BL[0],9,6);burst(TX-4,TY,k,12,4,{spd:60,g:240,up:40,life:0.7,cols:[BL[1],BL[2],BL[3]],size:2,dir:-0.6,spread:1.8});
   c=b;for(let i=0;i<5;i++){const r=rng(i+40);if(k>0.3+r()*0.3)R(TX-10+r()*30,GY-1+r()*3,2,1,BL[3],1-seg(k,1,1.3));}c=b.top;for(let i=0;i<3;i++){const tb=0.3+i*0.3,kk=(k-tb)/0.4;if(kk>0&&kk<1)R(BX-10+i*9,BY-6+kk*30,1,2,BL[2],1-kk);}}}},
{cls:'swordsman',name:'연속 찌르기',tag:'연속베기',ref:'참고: Dead Cells 레이피어 · 원피스 연속기',dur:1.4,hits:[0.2,0.3,0.4,0.5,0.6],stop:0.025,
 notes:['높이가 조금씩 다른 찌르기 선 5개 (첫 프레임 흰색 → 하늘색)','찌를 때마다 끝에 작은 십자 스파크','마지막 찌르기는 굵게 + 별 섬광'],
 P:t=>({pose:t>0.12&&t<0.75?'atk':'idle',dx:t>0.12&&t<0.75?(Math.floor(t*20)%2):0}),
 fx(t){for(let i=0;i<5;i++){const h=0.2+i*0.1,k=seg(t,h-0.04,h+0.12);if(k<=0||k>=1)continue;const y=PY-20+[0,-4,3,-2,0][i],last=i===4;line(PX+14,y,PX+14+(TX-PX-10)*Math.min(1,k*2.5),y,last?3:1,k<0.3?'#ffffff':I[1],1-k*0.7);
   if(k>0.3)twinkle(TX-2,y,last?4:2,ST[0],1-k);if(last&&k>0.3)impactStar(TX,y,(k-0.3)/0.7,I[1],'#ffffff',10,4);}}},
{cls:'swordsman',name:'패링',tag:'카운터',flash:[1.05],ref:'참고: Sekiro 튕겨내기 · Hollow Knight 패링',dur:2.2,hits:[0.8,1.05],stop:0.12,
 notes:['보스 공격이 닿는 순간 0.12초 정지 + 칼날에 커다란 흰 4갈래 섬광','주황 불꽃 파편이 칼끝에서 확 튐','바로 이어서 반격 일직선 베기'],
 P:t=>({pose:t>0.75&&t<1.3?'atk':'idle',dx:t>0.8&&t<1.0?-3:0}),
 fx(t){const fk=seg(t,0.55,0.8);if(fk>0&&fk<1){disc(PX+70-fk*54,PY-20,3,BL[2]);R(PX+74-fk*54,PY-21,6,2,BL[1],0.6);}
  const k=t-0.8;if(k>=0&&k<0.5){const kk=k/0.5;if(kk<0.3)star(PX+16,PY-22,18*(1-kk*0.5),4,'#ffffff',1,0.78);else star(PX+16,PY-22,10*(1-kk),4,ST[1],1-kk,0.78);
   burst(PX+16,PY-22,k,14,6,{spd:110,g:200,life:0.5,cols:[F[0],F[1],F[2]],size:1,shape:'sq'});}
  const k2=t-1.05;if(k2>=0&&k2<0.4){const kk=k2/0.4;line(PX+16,PY-20,TX+10,TY,kk<0.25?2:1,kk<0.25?'#ffffff':I[1],1-kk);impactStar(TX,TY,kk,I[1],'#ffffff',10,4);}}},
{cls:'swordsman',name:'반격의 자세',tag:'카운터',ref:'참고: Ghost of Tsushima 대치 · 사무라이 쇼다운',dur:2.4,hits:[1.0,1.5],stop:0.06,
 notes:['칼을 거두고 서면 몸에 파란 1픽셀 외곽선 + 꽃잎처럼 날리는 빛 조각','공격받는 순간 캐릭터가 사라졌다 보스 앞에 나타나 X자 베기','반격 후 원래 자리로 잔상 남기며 복귀'],
 P:t=>{const c1=t>=1.0&&t<1.2,c2=t>=1.5&&t<1.7;return{outline:I[2],dx:c1||c2?70:0,pose:c1||c2?'atk':'idle',ghosts:c1||c2?[{dx:35,a:0.4,col:I[1]}]:[]};},
 fx(t){for(let i=0;i<6;i++){const r=rng(i*9),tb=(r()*2.4+t*0.0),kk=((t+r()*2.4)%2.4)/2.4;const x=PX-30+kk*70+Math.sin(kk*12+i)*4,y=PY-40+kk*40+Math.cos(kk*8+i)*3;R(x,y,2,1,i%2?I[1]:ST[0],0.8);}
  for(const h of [1.0,1.5]){const fk=seg(t,h-0.2,h);if(fk>0&&fk<1)disc(PX+60-fk*40,PY-18,2,BL[2]);const kk=seg(t,h+0.02,h+0.25);if(kk>0&&kk<1){line(TX-12,TY-12,TX+8,TY+8,kk<0.3?2:1,'#ffffff',1-kk);line(TX-12,TY+8,TX+8,TY-12,kk<0.3?2:1,'#ffffff',1-kk);}}}},
{cls:'swordsman',name:'검기',tag:'카운터',ref:'참고: Bleach 월아천충 · Dead Cells 투척검',dur:1.4,hits:[0.45],
 notes:['초승달 모양 검기 스프라이트 (바깥 하늘색 · 안쪽 흰색)','뒤로 같은 모양 잔상 2개가 체크무늬로 따라옴','맞으면 초승달이 두 조각으로 쪼개지며 흩어짐'],
 P:t=>({pose:t>0.05&&t<0.3?'atk':'idle'}),
 fx(t){const k=seg(t,0.1,0.45);const cres=(x,a,s=1)=>{c.globalAlpha=a;c.fillStyle=I[2];c.beginPath();c.ellipse(x,PY-18,7*s,13*s,0,-1.3,1.3);c.ellipse(x-4*s,PY-18,5*s,10*s,0,1.3,-1.3,true);c.fill();c.strokeStyle='#ffffff';c.lineWidth=1;c.beginPath();c.ellipse(x,PY-18,7*s,13*s,0,-1.1,1.1);c.stroke();c.globalAlpha=1;};
  if(t>0.1&&t<0.45){const x=PX+16+(TX-PX-16)*k;cres(x-16,0.35);cres(x-8,0.6);cres(x,1);}
  const kk=t-0.45;if(kk>=0&&kk<0.5){const q=kk/0.5;c.save();c.translate(0,-q*10);cres(TX+q*6,1-q,0.7);c.restore();c.save();c.translate(0,q*10);cres(TX+q*6,1-q,0.7);c.restore();twinkle(TX,PY-18,3,'#ffffff',1-q);}}},
{cls:'swordsman',name:'일섬',tag:'카운터',ref:'참고: Katana Zero · 사무라이 영화 발도술',dur:2.6,hits:[1.4],stop:0.15,
 notes:['기를 모으는 동안 화면이 어두워지고 빛 조각이 칼집으로 빨려 들어감','순간 화면을 가로지르는 흰 선 하나 → 캐릭터는 이미 보스 뒤에','정적 0.4초 후 보스에 X자 칼자국이 터짐'],
 P:t=>{const done=t>=0.95&&t<2.2;return{dx:done?150:0,pose:t>0.85&&t<1.2?'atk':'idle',face:done?-1:1};},
 fx(t,b,top,S){if(t<0.95){const k=seg(t,0,0.9);S.dark=0.55*k;for(let i=0;i<8;i++){const an=i/8*Math.PI*2+t,r=30*(1-((t*2+i/8)%1));R(PX+Math.cos(an)*r,PY-18+Math.sin(an)*r*0.7,1,1,ST[0]);}if(t>0.8)twinkle(PX+10,PY-22,3+Math.round((t-0.8)*20),'#ffffff');}
  if(t>=0.95&&t<1.4){S.dark=0.55*(1-seg(t,1.2,1.4));const k=seg(t,0.95,1.4);line(PX,PY-18,PX+150,PY-18,k<0.1?3:1,'#ffffff',1-k*0.6);}
  const k=t-1.4;if(k>=0&&k<0.6){const q=k/0.6;for(const [x1,y1,x2,y2] of [[TX-16,TY-16,TX+14,TY+14],[TX-16,TY+14,TX+14,TY-16],[TX-20,TY,TX+20,TY]]){line(x1,y1,x2,y2,q<0.2?3:1,q<0.2?'#ffffff':ST[1],1-q);}impactStar(TX,TY,q,ST[1],'#ffffff',16,4);}}},
{cls:'swordsman',name:'그림자 분신',tag:'궁극기 · ✔ 기존 유지',flash:[],ref:'지금 게임에 들어간 디자인 그대로 (확정)',dur:2.4,hits:[1.0],
 notes:['보라 연기가 터지며 양옆에 검보라 분신 2개 등장','분신은 내 동작을 그대로 따라 하고 은은한 보라 빛을 냄','내가 때리면 분신에게서 보라 칼빛이 날아가 같이 때림 (현재 게임 버전과 동일)'],
 P:t=>({pose:t>0.85&&t<1.2?'atk':'idle',clonesL:t>0.25&&t<2.2?[{dx:-25,dy:5},{dx:25,dy:5}]:[]}),
 fx(t){for(const dx of [-25,25]){smoke(PX+dx,PY-10,t,7,dx+50,{rise:6,r0:3,r1:7,life:0.5,cols:[SH[2],SH[3],SH[4]],spread:8});}},
 legacy(g,t,S,P){clonesL(g,t,S,P.clonesL||[]);const k=t-1.0;if(k>=0&&k<0.2){g.save();g.globalCompositeOperation='lighter';for(const dx of [-25,25]){g.strokeStyle=`rgba(176,107,255,${1-k/0.2})`;g.lineWidth=2;g.beginPath();g.moveTo(PX+dx,PY-16);g.lineTo(TX,TY);g.stroke();}g.restore();}}},
{cls:'swordsman',name:'천 개의 검',tag:'궁극기',ref:'참고: Fate 무한의 검제 · Dead Cells 검비',dur:3.0,hits:[0.5,0.7,0.9,1.1,1.3,1.5,2.05],stop:0.03,
 notes:['칼날을 아래로 향한 검들이 위에서 빛줄기를 끌며 내리꽂힘','꽂힌 검은 땅에 박힌 채로 남았다가 체크무늬로 사라짐','마지막 거대한 검: 그림자가 먼저 커지고 → 쾅 + 균열 + 먼지 링'],
 P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){for(let i=0;i<8;i++){const r=rng(i*19),tl=0.3+i*0.2,x=TX-30+r()*50,gy=GY-r()*8,k=seg(t,tl-0.2,tl);if(t<tl-0.2)continue;const stay=t-tl;if(stay>1.2)continue;
   const y=gy-(1-k)*90,rot=(r()-0.5)*0.4;if(k<1){line(x,y-30,x,y-70,1,ST[0],0.6);c=b;disc(x,gy,3*k,OUT,0.4,0.3);c=b.top;}swordPx(x,y+(k>=1?3:0),1,rot,stay>0.8?1-seg(stay,0.8,1.2):1);if(stay>=0&&stay<0.2)impactStar(x,gy-2,stay/0.2,ST[1],'#ffffff',6,4);}
  const tb=2.05,k=seg(t,1.7,tb);if(t>1.6){c=b;disc(TX,GY,22*k,OUT,0.5,0.3);c=b.top;const y=GY-(1-k)*120;if(k<1)R(TX-3,0,6,y-50,ST[0],0.5);swordPx(TX,y+(k>=1?8:0),2.6,0,1-seg(t,2.7,3.0));
   const q=t-tb;if(q>=0){impactStar(TX,GY-6,q/0.35,ST[1],'#ffffff',22,8);stepRing(TX,GY,q/0.5,50,ST[0],0.35,3);burst(TX,GY-4,q,14,3,{spd:80,g:260,up:50,life:0.8,cols:[E[1],E[2],E[3]],size:2,dir:-Math.PI/2,spread:2.8});
    c=b;c.strokeStyle=OUT;c.lineWidth=1;c.globalAlpha=1-seg(q,0.6,0.95);const r=rng(77);for(let i=0;i<7;i++){const an=i/7*Math.PI*2,L2=10+r()*14;c.beginPath();c.moveTo(TX,GY);c.lineTo(TX+Math.cos(an)*L2,GY+Math.sin(an)*L2*0.35);c.stroke();}c.globalAlpha=1;c=b.top;}}}},
// ======== ARCHER ========
{cls:'archer',name:'관통 사격',tag:'저격',ref:'참고: Hollow Knight · Enter the Gungeon 고속탄',dur:1.3,hits:[0.28],
 notes:['시위를 당기는 0.15초 동안 화살촉이 반짝','날아가는 길에 바람 고리(타원)가 생겼다 퍼지며 사라짐','보스를 뚫고 나가 화면 끝까지 흰 줄기'],
 P:t=>({pose:t<0.3?'atk':'idle',dx:t>0.15&&t<0.22?-2:0}),
 fx(t){if(t<0.15)twinkle(TIP.x+3,TIP.y,1+Math.round(t*16),ST[0]);if(t>0.15&&t<0.6){const k=seg(t,0.15,0.4),x=TIP.x+(W+10-TIP.x)*k;arrowPx(x,TIP.y,0,E[1],ST[0],G[2],14);if(x>TIP.x+14)arcBeam(TIP.x,TIP.y,x-14,TIP.y,3,t,.8*(1-seg(t,.4,.6)),[PO[3],PO[1],ST[0]]);
   for(let i=0;i<4;i++){const rx=TIP.x+20+i*22,born=0.15+(rx-TIP.x)/(W-TIP.x)*0.25,kk=(t-born)/0.3;if(kk>0&&kk<1)ring(rx,TIP.y,2+kk*3,1,ST[1],1-kk,2.2);}}
  const k=t-0.28;if(k>=0&&k<0.3)impactStar(TX,TIP.y,k/0.3,ST[1],'#ffffff',8,4);}},
{cls:'archer',name:'매의 눈',tag:'저격',ref:'참고: Assassin\'s Creed 독수리의 눈 · 고전 RPG',dur:2.4,hits:[0.8,1.1,1.4],
 notes:['머리 위에 픽셀 눈동자 아이콘이 번쩍 뜸','다음 3발은 황금 화살 (금가루 꼬리)','맞으면 일반보다 큰 금색 치명타 별'],
 P:t=>({pose:t>0.6&&t<1.5?'atk':'idle'}),
 fx(t){const k=seg(t,0,0.15),o=1-seg(t,0.5,0.7);if(o>0){const x=PX,y=PY-42;R(x-6,y-2,13,5,OUT,o);R(x-5,y-1,11,3,G[1],o*k);R(x-1,y-2,3,5,OUT,o);R(x,y-1,1,1,'#ffffff',o);}
  for(let i=0;i<3;i++){const h=0.8+i*0.3,ts=h-0.18,kk=seg(t,ts,h);if(kk>0&&kk<1){const x=TIP.x+(TX-TIP.x)*kk;arrowPx(x,TIP.y,0,G[2],G[0],G[1],12);for(let j=1;j<4;j++)R(x-12-j*5,TIP.y+(j%2),1,1,G[1],1-j*0.25);}
   const q=t-h;if(q>=0&&q<0.35){impactStar(TX,TIP.y,q/0.35,G[2],G[0],13,6);if(q<0.2)twinkle(TX+8,TIP.y-10,2,G[0]);}}}},
{cls:'archer',name:'집중 사격',tag:'저격',ref:'참고: Destiny 조준 · Splinter Cell 집중',dur:2.6,hits:[2.1],
 notes:['발밑에 조준 브래킷 4개가 점점 조여 들어옴','다 조여지면 초록 → 금색으로 바뀌며 반짝','그때 쏜 화살은 굵고 빛나는 화살'],
 P:t=>({pose:t>1.9&&t<2.3?'atk':'idle'}),
 fx(t,b){const k=seg(t,0,1.8),full=t>1.8,col=full?G[2]:PO[1],r=22-14*k;c=b;for(let i=0;i<4;i++){const an=i*Math.PI/2+Math.PI/4,x=PX+Math.cos(an)*r,y=GY+Math.sin(an)*r*0.4;R(x-2,y,4,1,col);R(x+(Math.cos(an)>0?1:-2),y-1,1,2,col);}c=b.top;
  if(full&&t<2.1&&Math.floor(t*10)%2)twinkle(PX,PY-40,3,G[0]);const q=seg(t,1.9,2.1);if(q>0&&q<1){const x=TIP.x+(TX-TIP.x)*q;line(x-14,TIP.y,x,TIP.y,3,G[1]);arrowPx(x,TIP.y,0,G[2],'#ffffff',G[1],14);}
  const kk=t-2.1;if(kk>=0&&kk<0.35)impactStar(TX,TIP.y,kk/0.35,G[1],'#ffffff',14,8);}},
{cls:'archer',name:'후방 도약',tag:'저격',ref:'참고: Celeste 대시 · Dead Cells 백스텝',dur:1.8,hits:[0.62],
 notes:['출발할 때 발밑 먼지 퐁','뒤로 포물선 점프 + 잔상 2개','공중 최고점에서 몸을 비틀며 화살 발사'],
 P:t=>{const k=seg(t,0.1,0.55),ret=seg(t,1.2,1.6);const dx=-k*30*(1-ret),dy=-Math.sin(Math.min(1,k)*Math.PI)*16;return{dx,dy,pose:t>0.25&&t<0.5?'atk':'idle',ghosts:t>0.12&&t<0.55?[{dx:dx+8,dy:dy+2,a:0.4,col:PO[1]},{dx:dx+16,dy:dy+3,a:0.2,col:PO[2]}]:[]};},
 fx(t,b,top,S){if(t>0.08&&t<0.4)smoke(PX,GY,t-0.08,4,3,{rise:4,r0:2,r1:4,life:0.35,cols:[E[0],E[1]],spread:5});
  const q=seg(t,0.32,0.62);if(q>0&&q<1){const sx=PX-24,sy=PY-31,x=sx+(TX-sx)*q,y=sy+(TY-sy)*q;arrowPx(x,y,Math.atan2(TY-sy,TX-sx),E[1],ST[0],PO[1],12);}const kk=t-0.62;if(kk>=0&&kk<0.3)impactStar(TX,TY,kk/0.3,PO[1],'#ffffff',9,4);}},
{cls:'archer',name:'덫 설치',tag:'사냥꾼',ref:'참고: Monster Hunter 덫 · Zelda 곰덫',dur:2.6,hits:[1.4],
 notes:['덫이 포물선으로 날아가 땅에 탁 박힘 (작은 먼지)','설치된 덫은 빨간 점이 깜빡','밟으면 이빨이 철컥 닫히는 2프레임 + 금속 스파크 + 기절 별'],
 P:t=>({pose:t<0.25?'atk':'idle'}),
 fx(t,b){const tx=TX-8,k=seg(t,0.05,0.35);if(t<0.05)return;const p=pathPos({x:PX+10,y:PY-20},{x:tx,y:GY},k,24);const snap=t>=1.4,x=Math.round(p.x),y=Math.round(p.y);
  if(t<2.4){c=b;R(x-8,y-1,17,3,OUT);R(x-7,y,15,1,ST[3]);for(let i=0;i<5;i++){const xx=x-6+i*3;if(snap){R(xx,y-6,1,5,ST[1]);}else{R(xx,y-3+(i%2),1,2,ST[1]);R(xx,y+1-(i%2),1,2,ST[1]);}}if(!snap&&k>=1&&Math.floor(t*3)%2)R(x,y-1,1,1,BL[1]);c=b.top;}
  if(k>=1&&t<0.55)smoke(tx,GY,t-0.35,3,4,{rise:3,r0:1,r1:3,life:0.25,cols:[E[0]],spread:5});const q=t-1.4;if(q>=0&&q<0.3){impactStar(tx,GY-4,q/0.3,ST[1],'#ffffff',9,4);burst(tx,GY-4,q,8,5,{spd:60,g:100,life:0.35,cols:[F[0],F[1]],size:1});}if(q>=0&&q<1)stunStars(BX-6,BY-44,t);}},
{cls:'archer',name:'독화살',tag:'사냥꾼',ref:'참고: Darkest Dungeon 역병 · Terraria 독',dur:2.4,hits:[0.4],
 notes:['초록 화살에서 독방울이 똑똑 떨어지며 날아감','맞으면 초록 튀김 + 보스 주변에 거품이 올라와 톡 터짐','은은한 독 안개는 체크무늬로 표현'],
 P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){const k=seg(t,0.15,0.4);if(t>0.15&&t<0.4){const x=TIP.x+(TX-TIP.x)*k;arrowPx(x,TIP.y,0,PO[2],PO[0],PO[1],12);}for(let i=0;i<4;i++){const tb=0.17+i*0.05,kk=(t-tb)/0.4;if(kk>0&&kk<1){const x=TIP.x+(TX-TIP.x)*seg(tb,0.15,0.4);R(x,TIP.y+2+kk*20,1,2,PO[1],1-kk);}}
  const q=t-0.4;if(q>=0){if(q<0.3)impactStar(TX,TIP.y,q/0.3,PO[1],PO[0],9,6);for(let i=0;i<7;i++){const r=rng(i*5),tb=r()*1.6,kk=(q-tb)/0.6;if(kk<0||kk>1)continue;const x=BX-18+r()*36,y=BY+10-kk*26;if(kk<0.85)ring(x,y,1.5+r(),1,PO[1],1,1);else twinkle(x,y,1,PO[0]);}
   for(let i=0;i<4;i++){const r=rng(i*13),x=BX-14+r()*28,y=BY+14-r()*24,rr=3+r()*3+Math.sin(q*3+i)*1;disc(x,y,rr,PO[3],0.55*(1-seg(q,1.4,2)));}}}},
{cls:'archer',name:'다발 사격',tag:'사냥꾼',ref:'참고: Risk of Rain 헌트리스 · 고전 STG 산탄',dur:1.4,hits:[0.4],
 notes:['활 앞에 부채꼴 총구 섬광 (짧은 선 5개)','화살 5발이 각자 짧은 꼬리를 끌며 퍼짐','맞은 곳마다 작은 십자 스파크'],
 P:t=>({pose:t<0.35?'atk':'idle'}),
 fx(t){if(t>0.12&&t<0.2)for(let i=-2;i<=2;i++){const an=i*0.18;line(TIP.x+2,TIP.y,TIP.x+2+Math.cos(an)*8,TIP.y+Math.sin(an)*8,1,ST[0]);}
  for(let i=-2;i<=2;i++){const an=i*0.12,k=seg(t,0.14,0.4),d=(TX-TIP.x)/Math.cos(an);if(k>0&&k<1){const x=TIP.x+Math.cos(an)*d*k,y=TIP.y+Math.sin(an)*d*k;arrowPx(x,y,an,E[1],ST[0],G[2],10);line(x-16*Math.cos(an),y-16*Math.sin(an),x-10*Math.cos(an),y-10*Math.sin(an),1,ST[1],0.5);}
   const q=t-0.4;if(q>=0&&q<0.25)twinkle(TX,TIP.y+Math.sin(an)*d,2,ST[0],1-q/0.25);}}},
{cls:'archer',name:'폭탄 화살',tag:'사냥꾼',ref:'참고: Enter the Gungeon · Bomberman 폭발',dur:2.2,hits:[0.6],stop:0.08,
 notes:['화살 끝에 매단 둥근 폭탄 + 도화선 불꽃이 깜빡','폭발은 흰 원 1프레임 → 노랑·주황 뭉게 구름 덩어리','구름이 회색 연기로 바뀌어 체크무늬로 사라짐 + 파편'],
 P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){const k=seg(t,0.15,0.6);if(t>0.15&&t<0.6){const p=pathPos(TIP,{x:TX,y:TY},k,14);arrowPx(p.x,p.y,-0.3+k*0.6,E[1],ST[0],G[2],10);disc(p.x+2,p.y-1,3,OUT);disc(p.x+2,p.y-1,2,ST[3]);R(p.x+2,p.y-5,1,2,E[2]);if(Math.floor(t*20)%2)R(p.x+2,p.y-6,1,1,F[1]);}
  const q=t-0.6;if(q<0)return;if(q<0.05){disc(TX,TY,16,'#ffffff');return;}const r=rng(21);for(let i=0;i<7;i++){const an=r()*Math.PI*2,d=r()*10,lf=0.5+r()*0.4,kk=q/lf;if(kk>1)continue;const x=TX+Math.cos(an)*d*(1+kk),y=TY+Math.sin(an)*d*(1+kk)-kk*10,rr=6+r()*5;
   disc(x,y,rr*(1-kk*0.3),kk<0.3?F[1]:kk<0.6?F[2]:SMK[1],1-kk*kk);if(kk<0.5)disc(x-1,y-1,rr*0.5,F[0],1-kk*2);}
  smoke(TX,TY-6,q-0.25,6,33,{rise:18,r0:4,r1:9,life:1,cols:SMK});burst(TX,TY,q,12,12,{spd:90,g:220,up:40,life:0.7,cols:[F[1],E[2],E[3]],size:2});}},
{cls:'archer',name:'저격 모드',tag:'궁극기',ref:'참고: Metal Gear 저격 · Hotline Miami 연출',dur:3.0,hits:[2.05],stop:0.15,
 notes:['화면이 원형 조준경으로 가려짐 (테두리 굵게, 십자선 빨강)','충전 링이 시계 방향으로 차오르고 활 끝 반짝이가 커짐','발사: 1프레임 굵은 흰 빔 → 점점 가늘어짐 + 반동으로 뒤로 밀림'],
 P:t=>({pose:t>0.2&&t<2.4?'atk':'idle',dx:t>2.05&&t<2.3?-4:0}),
 fx(t,b,top,S){const on=t>0.15&&t<2.3;if(on){const k=seg(t,0.15,0.35),ch=seg(t,0.4,1.95),cx=TX+4,cy=TY-10,Rr=26;S.scope={cx,cy,R:Rr*k+(1-k)*120,ch};}
  if(t>0.4&&t<2.05)twinkle(TIP.x+3,TIP.y,1+Math.round(seg(t,0.4,1.95)*4),G[0]);const q=t-2.05;if(q>=0&&q<0.5){const kk=q/0.5;arcBeam(TIP.x,TIP.y,W+5,TIP.y+(TY-10-TIP.y)*(W+5-TIP.x)/(TX+4-TIP.x),7*(1-kk)+1,t,1-kk,[G[3],G[1],ST[0]]);
   star(TIP.x+2,TIP.y,10*(1-kk),4,'#ffffff',1-kk);impactStar(TX+4,TY-10,kk,G[1],'#ffffff',18,8);}}},
{cls:'archer',name:'천공의 매',tag:'궁극기',ref:'참고: Far Cry 매 · 고전 소환수 연출',dur:3.0,hits:[1.35,2.35],
 notes:['4프레임으로 날갯짓하는 도트 매가 보스 위를 선회','급강하할 때 몸 뒤로 속도선 + 날개 접기','부딪히면 깃털이 흔들리며 떨어지고 다시 날아오름'],
 P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){let x,y,f,fl=Math.floor(t*10);const dives=[1.1,2.1];let dv=null;for(const d of dives)if(t>=d&&t<d+0.25)dv=d;if(t<0.4){const k=seg(t,0,0.4);x=PX+k*80;y=PY-30-k*40;f=1;}
  else if(dv){const k=seg(t,dv,dv+0.25);const sx=BX+30,sy=8;x=sx+(TX-sx)*k*k;y=sy+(TY-sy)*k*k;f=-1;fl=1;for(let i=1;i<4;i++)line(x+i*6,y-i*7,x+i*6+4,y-i*7-5,1,ST[0],0.7);}
  else{const an=t*2.2;x=BX+Math.cos(an)*36;y=14+Math.sin(an)*6;f=Math.sin(an)<0?1:-1;}
  c=b;disc(x,GY,6,OUT,0.3,0.3);c=b.top;hawkPx(x,y,f,fl);for(const d of dives){const q=t-d-0.25;if(q>=0&&q<1){if(q<0.25)impactStar(TX,TY,q/0.25,E[0],'#ffffff',10,6);for(let i=0;i<6;i++){const r=rng(i*3+d*10),kk=q/1;const fx2=TX+(r()-0.5)*30+Math.sin(q*8+i)*4,fy=TY-6+q*30*r();R(fx2,fy,1,3,i%2?E[0]:E[1],1-kk);}}}}},
];

// ================= 진화형 (만렙 + 퀘스트) =================
const base=n=>SK.find(s=>s.name===n);
function bigBoom(x,y,k,cols,R0=20,seed=1){if(k<0)return;if(k<0.06){disc(x,y,R0*1.3,'#ffffff');return;}impactStar(x,y,k/0.4,cols[1],cols[0],R0,8);stepRing(x,y,k/0.5,R0*3,cols[2],0.6,4);stepRing(x,y,(k-0.08)/0.6,R0*4,cols[3],0.4,2);
  burst(x,y,k,22,seed,{spd:R0*7,g:200,up:30,life:0.9,cols:cols.slice(0,4),size:3});smoke(x,y-4,k-0.1,8,seed+3,{rise:R0*1.4,r0:R0*0.25,r1:R0*0.55,life:1.2,cols:SMK,spread:R0*0.6});}
function vbolt(x,y0,y1,seed,k,w=4){jag(x,y0,x,y1,seed,14,w+3,L[3],1-k*0.6);jag(x,y0,x,y1,seed,14,w,k<0.2?'#ffffff':L[1]);}
function tornado(x,y,t,h,col1,col2,a=1){for(let i=0;i<6;i++){const yy=y-i*h/6,r=6+i*3.5,an=t*14+i;ring(x+Math.sin(t*6+i)*2,yy,r,1,i%2?col1:col2,a,0.35,an,an+4);}}
function chainLine(x1,y1,x2,y2,t,col=G[2]){const n=Math.floor(Math.hypot(x2-x1,y2-y1)/5);for(let i=0;i<=n;i++){const u=i/n,x=x1+(x2-x1)*u,y=y1+(y2-y1)*u+Math.sin(u*Math.PI)*4;if((i+Math.floor(t*10))%2){R(x-2,y-1,4,3,OUT);R(x-1,y,2,1,col);}else{R(x-1,y-2,3,4,OUT);R(x,y-1,1,2,G[1]);}}}
function rockSpire(x,gy,h,lean,seed){if(h<2)return;const r=rng(seed),w=5+r()*2,tx=x+lean*h,ty=gy-h;const L2=[],R2=[];for(let j=0;j<=4;j++){const u=j/4,cx=x+(tx-x)*u,cy=gy-h*u,ww=w*(1-u)*(0.85+r()*0.3);L2.push([cx-ww-(j%2?1:0),cy]);R2.push([cx+ww+(j%2?0:1),cy]);}
  const pts=[...L2,[tx,ty-1],...R2.reverse()];poly(pts.map(p=>[p[0]-1,p[1]]),OUT);poly(pts.map(p=>[p[0]+1,p[1]]),OUT);poly(pts,E[2]);
  poly([...L2,[tx,ty],[tx,ty+3],...L2.map(p=>[p[0]+w*0.5*(1-(gy-p[1])/h),p[1]]).reverse()],E[1]);poly([[tx,ty],...R2.slice(0,3)],E[3],0.9);
  c.strokeStyle=E[4];c.lineWidth=1;c.beginPath();c.moveTo(x+lean*h*0.2,gy-h*0.15);c.lineTo(x+lean*h*0.45+1,gy-h*0.4);c.lineTo(x+lean*h*0.5-1,gy-h*0.55);c.stroke();R(tx-1,ty,2,2,E[0]);}
function megaRockSpire(x,gy,h,lean,seed){
  if(h<4)return; const r=rng(seed), tx=x+lean*h*0.55, ty=gy-h, w=10+h*0.08+r()*2;
  const pts=[[x-w*0.9,gy],[x-w*1.2,gy-h*0.15],[x-w*0.95,gy-h*0.42],[x-w*0.45,gy-h*0.8],[x-w*0.1,ty+5],[tx,ty],[tx+w*0.25,ty+4],[x+w*0.65,gy-h*0.76],[x+w*1.08,gy-h*0.38],[x+w*1.25,gy-h*0.12],[x+w*0.95,gy],[x+w*0.25,gy-2]];
  poly(pts.map(p=>[p[0]-(p[0]<x?1:-1),p[1]]),OUT); poly(pts,E[2]);
  poly([[x-w*0.9,gy],[x-w*0.78,gy-h*0.12],[x-w*0.58,gy-h*0.38],[x-w*0.18,gy-h*0.7],[tx-1,ty+6],[x-1,gy-h*0.52],[x-w*0.15,gy]],E[1]);
  poly([[tx,ty],[tx+w*0.25,ty+4],[x+w*0.65,gy-h*0.76],[x+w*0.45,gy-h*0.44]],E[3],0.95);
  for(let i=0;i<3;i++){const u=0.2+i*0.22; line(x+lean*h*u,gy-h*(0.15+i*0.18),x+lean*h*(u+0.18),gy-h*(0.34+i*0.18),1,E[4],0.9);}
  R(tx-1,ty+1,2,2,E[0]);
  for(let i=0;i<2;i++){const sx=x+(i?1:-1)*(w*0.8+r()*3),sh=h*(0.28+r()*0.14); poly([[sx-3,gy],[sx,gy-sh],[sx+3,gy]],OUT); poly([[sx-2,gy],[sx,gy-sh+2],[sx+2,gy]],E[2]);}
}
const EV=[
// ===== MAGE =====
{cls:'mage',from:'파이어볼',name:'메테오',dur:2.6,hits:[1.05],stop:0.12,ref:'참고: Diablo 메테오 · Noita 운석',
 notes:['떨어질 자리에 빨간 마법진 + 그림자가 점점 커짐','불꼬리를 끌며 운석이 사선으로 내리꽂힘','초대형 폭발 + 바닥에 용암 균열이 빛나다 식음'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){const k=seg(t,0.1,1.05);if(t<1.05){c=b;runeCircle(TX,GY,26,t,F[3],F[2],0.35,seg(t,0.1,0.4));disc(TX,GY,22*k,OUT,0.5,0.3);c=b.top;}
  if(inw(t,0.5,1.05)){const q=seg(t,0.5,1.05),x=TX-90+90*q,y=-20+(GY-10+20)*q;for(let i=6;i>=1;i--){disc(x-i*7,y-i*8,10-i,i>3?F[3]:F[2],1-i*0.1);}smoke(x-30,y-34,0.2,2,Math.floor(t*10),{rise:3,r0:3,r1:5,life:0.3});
   disc(x,y,9,E[4]);disc(x-1,y-1,8,E[3]);R(x-4,y-4,4,3,E[2]);R(x+1,y+1,3,2,E[2]);ring(x,y,10,1,F[1],1);}
  const q=t-1.05;if(q>=0){bigBoom(TX,GY-8,q,F,22,7);c=b;const a=1-seg(q,0.8,1.5);disc(TX,GY,28,'#1a1010',0.7*a,0.3);c.strokeStyle=q<0.6?F[1]:F[3];c.lineWidth=1;c.globalAlpha=a;const r=rng(9);for(let i=0;i<9;i++){const an=i/9*Math.PI*2,L2=14+r()*14;c.beginPath();c.moveTo(TX,GY);c.lineTo(TX+Math.cos(an)*L2*0.6,GY+Math.sin(an)*L2*0.2);c.lineTo(TX+Math.cos(an)*L2,GY+Math.sin(an)*L2*0.38);c.stroke();}c.globalAlpha=1;c=b.top;}}},
{cls:'mage',from:'체인 라이트닝',name:'뇌신의 심판',flashDur:0.025,dur:2.4,hits:[0.5,0.7,0.9,1.1,1.3],stop:0.04,ref:'참고: Risk of Rain · 토르 번개',
 notes:['하늘에 먹구름이 몰려옴','굵은 번개 기둥 5개가 하늘에서 연속 낙뢰','보스 발밑에 전기장이 남아 지지직'],P:t=>({pose:t<0.4?'atk':'idle'}),
 fx(t,b){const cl2=seg(t,0,0.4)*(1-seg(t,1.9,2.4));for(let i=0;i<9;i++)disc(60+i*18,4+(i%2)*3,9,i%2?SMK[2]:SMK[1],cl2);
  for(let i=0;i<5;i++){const h=0.5+i*0.2,k=(t-h+0.04)/0.2;if(k<0||k>1)continue;const x=TX-24+((i*37)%48);vbolt(x,4,GY,i*7+Math.floor(t*30),k,4);if(k<0.3){impactStar(x,GY-4,k/0.3,L[1],'#ffffff',10,4);}stepRing(x,GY,k,24,L[2],0.35,2);}
  if(t>0.5&&t<2.1){c=b;ring(TX,GY,26,1,L[3],0.8,0.3);c=b.top;for(let j=0;j<3;j++){const r=rng(Math.floor(t*14)+j*5),x=TX-24+r()*48;jag(x,GY,x+(r()-0.5)*14,GY-r()*8,j+Math.floor(t*30),4,1,L[1]);}}}},
{cls:'mage',from:'다크 오브',name:'블랙홀',dur:2.8,hits:[2.0],stop:0.15,ref:'참고: Hollow Knight 공허 · 우주 연출',
 notes:['구체가 보스 앞에서 블랙홀로 열림 (주위로 보라 강착 원반이 돎)','주변 입자와 빛이 나선을 그리며 빨려 들어감','마지막에 확 쪼그라들었다가 보라 파편 대폭발'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){if(inw(t,0.1,0.6)){const p=pathPos(TIP,{x:TX,y:TY},seg(t,0.1,0.6),4);disc(p.x,p.y,5,D[4]);ring(p.x,p.y,5,1,D[2]);}
  if(inw(t,0.6,2.0)){const k=seg(t,0.6,0.9),sh=seg(t,1.8,2.0),r=14*k*(1-sh*0.9);for(let i=0;i<20;i++){const r0=rng(i*3),ph=(t*0.9+r0())%1,rr=50*(1-ph),an=r0()*6.28+ph*8;R(TX+Math.cos(an)*rr,TY+Math.sin(an)*rr*0.6,ph>0.7?1:2,ph>0.7?1:2,ph>0.6?D[0]:D[1]);}
   ring(TX,TY,r+7,2,D[2],1,0.35,t*4,t*4+4);ring(TX,TY,r+10,1,D[1],0.8,0.35,t*4+3,t*4+5.5);disc(TX,TY,r,'#05030a');ring(TX,TY,r,1,D[1]);}
  const q=t-2.0;if(q>=0)bigBoom(TX,TY,q,D,18,5);}},
{cls:'mage',from:'아이스 스피어',name:'빙하 감옥',dur:2.4,hits:[0.36,1.6],stop:0.1,ref:'참고: Frozen 얼음 마법 · Dead Cells 빙결',
 notes:['고드름 창 3개가 동시에 날아감','맞은 보스 주위로 얼음 결정이 자라나 감옥처럼 가둠 (보스 정지)','1초 뒤 감옥이 와장창 깨지며 큰 피해'],P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b){for(const oy of [-10,0,10]){const k=seg(t,0.08,0.36);if(t>0.08&&t<0.36){const p=pathPos({x:TIP.x,y:TIP.y+oy*0.3},{x:TX,y:TY+oy},k);c.save();c.translate(Math.round(p.x),Math.round(p.y));poly([[8,0],[3,-3],[-10,-2],[-12,0],[-10,2],[3,3]],I[4]);poly([[7,0],[3,-2],[-9,-1],[-10,0],[-9,1],[3,2]],I[2]);R(-8,-1,13,1,I[0]);c.restore();}}
  const g=seg(t,0.4,0.9),br=t>=1.6;if(t>0.4&&!br){const cr=[[BX-34,GY,20],[BX-18,GY,30],[BX,GY,38],[BX+18,GY,30],[BX+32,GY,22]];for(const [x,y,h] of cr){const hh=h*ease(g);if(hh<2)continue;poly([[x-6,y],[x,y-hh],[x+6,y]],I[4],0.95);poly([[x-4,y],[x,y-hh+2],[x+4,y]],I[2],0.85);R(x-1,y-hh+3,1,hh*0.7,I[0]);}
   if(Math.floor(t*4)%2)twinkle(BX-10,BY-20,2,'#ffffff');}
  const q=t-1.6;if(q>=0){bigBoom(BX,BY,q,I,16,3);burst(BX,BY,q,24,8,{spd:120,g:240,life:0.8,cols:[I[0],I[1],I[2]],shape:'dia',size:3});}}},
{cls:'mage',from:'힐링 서클',name:'생명의 성역',dur:2.8,hits:[],ref:'참고: Ori 생명의 빛 · Stardew 마법 꽃',
 notes:['마법진이 2배로 커지고 3겹으로 펼쳐짐','원 둘레를 따라 작은 꽃들이 차례로 피어남','초록 빛줄기가 원 전체에서 솟아오름'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){const k=seg(t,0.05,0.5),o=1-seg(t,2.4,2.8);c=b;runeCircle(PX+10,GY,46,t,H[2],H[1],0.36,k);ring(PX+10,GY,20,1,H[3],o*k,0.36);c=b.top;
  for(let i=0;i<10;i++){const an=i/10*Math.PI*2,fk=seg(t,0.4+i*0.06,0.6+i*0.06)*o;if(fk<=0)continue;const x=PX+10+Math.cos(an)*44,y=GY+Math.sin(an)*16;R(x-1,y-2,3,1,H[1],fk);R(x-2,y-1,1,1,i%2?BL[0]:G[1],fk);R(x+2,y-1,1,1,i%2?BL[0]:G[1],fk);R(x,y-1,1,1,G[2],fk);R(x,y,1,2,H[3],fk);}
  for(let i=0;i<14;i++){const r=rng(i*7),tb=0.4+r()*2,kk=(t-tb)/0.7;if(kk<0||kk>1)continue;const x=PX+10-40+r()*80,y=GY-2-kk*40;R(x,y,1,4,H[1],1-kk);}}},
{cls:'mage',from:'아케인 실드',name:'수호의 결계',dur:2.6,hits:[1.2,1.55],flash:[1.55],ref:'참고: Enter the Gungeon 반사 · Hades 결계',
 notes:['캐릭터 하나가 아니라 주변 전체를 덮는 큰 육각 돔','돔에 닿은 투사체는 하늘색으로 바뀌어 보스에게 반사','반사된 탄이 맞으면 육각 파편이 튐'],P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t){const k=seg(t,0,0.3),o=1-seg(t,2.2,2.6),cx=PX+6,cy=GY-14;ring(cx,cy+6,40*k,1,I[2],o,0.8,Math.PI,Math.PI*2);ring(cx,cy+6,40*k,1,I[3],o*0.6,0.25);
  c.save();c.beginPath();c.ellipse(cx,cy+6,40*k,32*k,0,Math.PI,Math.PI*2);c.clip();for(let yy=-40;yy<8;yy+=7)for(let xx=-44;xx<44;xx+=8){const ox=((yy/7)&1)?4:0;c.globalAlpha=0.28*o;c.strokeStyle=I[1];c.lineWidth=1;c.beginPath();for(let q=0;q<6;q++){const an=q/6*Math.PI*2;c[q?'lineTo':'moveTo'](cx+xx+ox+Math.cos(an)*4,cy+yy+Math.sin(an)*4);}c.closePath();c.stroke();}c.restore();c.globalAlpha=1;
  ring(cx,cy+6,40*k,2,'#ffffff',o,0.8,Math.PI+t*2%3,Math.PI+t*2%3+0.5);
  const fk=seg(t,0.9,1.2);if(fk>0&&fk<1)disc(cx+90-fk*48,cy-8,3,F[2]);const rk=seg(t,1.2,1.55);if(rk>0&&rk<1){const x=cx+42+(TX-cx-42)*rk;disc(x,cy-8+(TY-cy+8)*rk,3,I[1]);R(x-6,cy-8+(TY-cy+8)*rk,5,1,I[0],0.7);}if(t>=1.2&&t<1.4)impactStar(cx+42,cy-8,seg(t,1.2,1.4),I[1],'#ffffff',8,6);
  const q=t-1.55;if(q>=0&&q<0.4){impactStar(TX,TY,q/0.4,I[1],I[0],10,6);burst(TX,TY,q,10,2,{spd:70,g:80,life:0.5,cols:[I[0],I[1]],shape:'dia',size:2});}}},
{cls:'mage',from:'마나 버스트',name:'마나 각성',dur:2.6,hits:[],ref:'참고: 드래곤볼 각성 · Hades 신의 축복',
 notes:['발밑에서 굵은 금빛 기둥이 솟았다 갈라짐','등 뒤로 빛의 날개 모양 줄기 + 머리 위 왕관 반짝이','마나 고리가 몸을 타고 위로 계속 올라감'],P:t=>({pose:t<0.3?'atk':'idle',outline:t>0.3?G[2]:null}),
 fx(t){const k=seg(t,0,0.25),o=1-seg(t,0.25,0.6);if(o>0){arcBeam(PX,GY,PX,0,8,t,o,[G[3],G[1],G[0]]);}
  if(t>0.3){for(const sd of [-1,1])for(let i=0;i<4;i++){const an=-Math.PI/2+sd*(0.6+i*0.3),L3=16-i*2;line(PX+sd*3,PY-24,PX+sd*3+Math.cos(an)*L3,PY-24+Math.sin(an)*L3,1,i%2?G[1]:G[2],0.9);}
   for(let i=0;i<3;i++){const ph=(t*0.8+i/3)%1;ring(PX,PY-ph*36,9-ph*3,1,G[2],1-ph,0.35);}if(Math.floor(t*6)%2){twinkle(PX-3,PY-38,1,G[0]);twinkle(PX+3,PY-38,1,G[0]);twinkle(PX,PY-40,2,G[1]);}}}},
{cls:'mage',from:'정화의 빛',name:'신성 폭발',dur:2.4,hits:[0.75],stop:0.1,ref:'참고: 고전 JRPG 홀리 · Diablo 성기사',
 notes:['빛기둥 3개가 나와 → 중간 → 보스 순서로 꽂힘','보스 위치에서 거대한 십자가 모양으로 빛이 폭발','빛가루가 넓게 비처럼 쏟아짐'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){const xs=[PX,(PX+TX)/2,TX];xs.forEach((x,i)=>{const t0=0.1+i*0.2,k=seg(t,t0,t0+0.12),o=1-seg(t,t0+0.4,t0+0.8);if(k<=0||o<=0)return;const yb=GY*ease(k);R(x-5*o,0,10*o,yb,G[2]);R(x-2*o,0,4*o,yb,G[1]);R(x,0,1,yb,'#ffffff');});
  const q=t-0.75;if(q>=0&&q<0.8){const kk=q/0.8,a=1-kk,L3=10+kk*50;R(TX-L3,TY-3,L3*2,6,G[2],a);R(TX-3,TY-L3,6,L3*2,G[2],a);R(TX-L3,TY-1,L3*2,2,'#ffffff',a);R(TX-1,TY-L3,2,L3*2,'#ffffff',a);impactStar(TX,TY,kk,G[1],'#ffffff',14,4);}
  for(let i=0;i<16;i++){const r=rng(i*5),tb=0.6+r()*1.2,kk=(t-tb)/0.7;if(kk<0||kk>1)continue;const x=20+r()*170,y=kk*GY;R(x,y,1,3,G[1],1-kk);}}},
{cls:'mage',from:'원소 대폭주',name:'아카식 레코드',dur:3.0,hits:[0.42,0.58,0.74,0.9,1.06,1.22,1.38,2.35],stop:0.04,flashDur:0.03,ref:'참고: Magicka 원소 조합 · Noita',
 notes:['지팡이가 2개로 늘어나 양쪽에서 연사','마지막에 4원소가 하나로 합쳐진 무지개 광선','광선 뒤로 화면 전체가 흔들리며 거대 폭발'],P:t=>({pose:t>0.2&&t<2.7?'atk':'idle'}),
 fx(t,b){const bs=base('원소 대폭주');if(t<1.6)bs.fx(Math.min(t,2.0),b);const T2={x:TIP.x-6,y:TIP.y-12};
  if(t>0.1&&t<2.7){const cols=[F[2],I[2],D[1],L[1]];for(let i=0;i<4;i++){const an=-t*14+i*Math.PI/2;R(T2.x+Math.cos(an)*5-1,T2.y+Math.sin(an)*5-1,2,2,cols[i]);}R(T2.x-1,T2.y-1,3,3,'#ffffff');}
  if(inw(t,1.6,2.3)){const k=seg(t,1.6,2.3);for(let i=0;i<4;i++){const an=t*10+i*Math.PI/2,r=20*(1-k);R(TIP.x+Math.cos(an)*r,TIP.y-6+Math.sin(an)*r,3,3,[F[2],I[2],D[1],L[1]][i]);}disc(TIP.x,TIP.y-6,2+k*5,'#ffffff');}
  const q=t-2.3;if(q>=0&&q<0.6){const kk=q/0.6,w=Math.round(12*(1-kk))+2,y=TIP.y-6;const cols=[D[2],I[2],L[1],F[2]];arcBeam(TIP.x,y,W+6,y,w*.8,t,1-kk,[D[3],I[2],L[0]]);for(let i=0;i<4;i++){const u=(t*2+i/4)%1;line(TIP.x+u*120,y+Math.sin(u*18-t*20)*w*.6,TIP.x+u*120+10,y+Math.sin((u+.08)*18-t*20)*w*.6,2,cols[i],1-kk);}bigBoom(TX,y,q-0.05,[ '#ffffff',L[1],D[1],F[2],F[3]],16,4);}}},
{cls:'mage',from:'대천사 강림',name:'부활의 빛',dur:3.0,hits:[],ref:'참고: 고전 JRPG 부활 · Final Fantasy 성스러운 연출',
 notes:['하늘에 빛의 문(원)이 열리고 빛줄기가 내려옴','날개가 2배로 커지고 깃털 폭풍이 휘몰아침','쓰러진 아군 자리에서 빛 기둥과 함께 부활 (파티 전용)'],P:t=>({dy:-Math.min(8,t*20)+(t>0.4?Math.round(Math.sin(t*4)):0),pose:t<0.2?'atk':'idle'}),
 fx(t,b,top,S){const bs=base('대천사 강림');bs.fx(t,b,top,S);const inner=S.behind,k=seg(t,0,0.4);S.behind=()=>{c.save();c.translate(PX,PY-24+S.dy);c.scale(1.7,1.7);c.translate(-PX,-(PY-24+S.dy));inner&&inner();c.restore();};
  ring(PX,8,30*k,2,G[2],1,0.3);ring(PX,8,22*k,1,G[1],1,0.3);for(let i=0;i<5;i++){const x=PX-20+i*10;arcBeam(x,8,x+(i-2)*3,8+(PY-30)*k,2.5,t,.65,[G[3],G[1],G[0]]);}
  for(let i=0;i<20;i++){const r=rng(i*11),ph=(t*0.6+r())%1,an=r()*6.28+ph*6,rr=10+ph*50;R(PX+Math.cos(an)*rr,PY-20+Math.sin(an)*rr*0.6,1,3,i%2?ST[0]:G[1],1-ph);}
  if(t>1.6){const kk=seg(t,1.6,2.2);holyColumn(PX+70,t,1.6,2.9,7);twinkle(PX+70,GY-10,3,'#ffffff',kk);}}},
// ===== TANK =====
{cls:'tank',from:'도발',name:'절대 도발',dur:2.2,hits:[0.6],ref:'참고: Monster Hunter · Rammus 도발',
 notes:['분노 마크가 2배로 커지고 금빛 사슬이 보스 목에 걸림','사슬이 팽팽해지며 보스를 한 걸음 끌어당김','도발 중 몸 주변 빨간 방어 오라'],P:t=>({pose:t<0.4?'atk':'idle',outline:t>0.3?BL[2]:null}),
 fx(t){const bs=base('도발');bs.fx(t,c.canvas===fxB?c:fxB.getContext('2d').top?fxB.getContext('2d'):fxB.getContext('2d'));}},
{cls:'tank',from:'방패 들기',name:'반사 방패',dur:2.4,hits:[0.9,1.25],flash:[1.25],ref:'참고: Zelda 방패 반사 · Shovel Knight',
 notes:['캐릭터 앞에 청색 룬 홀로그램 방패가 전개됨','적 투사체를 흡수하고 청백색 에너지 탄으로 반사','몸통 네모 테두리 없이 충돌 파문과 섬광'],P:t=>{let dx=0;const k=seg(t,0.9,1.05);if(k>0&&k<1)dx=-2*(1-k);return{pose:'idle',dx};},
 fx(t,b,top,S){shieldDemo(t,b,top,S,true);}},
{cls:'tank',from:'수호 연결',name:'희생의 사슬',dur:2.4,hits:[],ref:'참고: 고전 RPG 보호 결계',
 notes:['바닥에 금색 마름모 결계가 펼쳐짐','네 꼭짓점에서 사슬이 솟아 탱커에게 연결','결계 안 아군 피해를 탱커가 나눠 받음 (파티 전용)'],P:t=>({pose:t<0.2?'atk':'idle'}),
 fx(t,b){const k=seg(t,0,0.4),o=1-seg(t,2.0,2.4),cx=PX,cy=GY,rx=86*k,ry=28*k;c=b;c.globalAlpha=o;c.strokeStyle=G[2];c.lineWidth=1;c.beginPath();c.moveTo(cx-rx,cy);c.lineTo(cx,cy-ry);c.lineTo(cx+rx,cy);c.lineTo(cx,cy+ry);c.closePath();c.stroke();c.globalAlpha=0.15*o;c.fillStyle=G[2];c.fill();c.globalAlpha=1;c=b.top;
  const pts=[[cx-rx,cy],[cx,cy-ry],[cx+rx,cy],[cx,cy+ry]];if(t>0.4&&o>0)for(const [x,y] of pts)chainLine(x,y,PX,PY-16,t);for(const [x,y] of pts)if(k>0.5)twinkle(x,y,2,G[1],o);}},
{cls:'tank',from:'방패 돌진',name:'철벽 돌격',dur:2.0,hits:[0.36],stop:0.1,ref:'참고: Celeste 대시 · 성기사 돌격',
 notes:['돌진한 길에 금빛 방벽 잔상이 줄지어 남음 (아군 보호)','부딪히면 큰 금빛 충격파가 두 겹','기절 별 + 보스가 살짝 밀려남'],P:t=>{const k=seg(t,0.12,0.36),ret=seg(t,1.4,1.8);const dx=k*46*(1-ret);return{dx,pose:t>0.1&&t<0.6?'atk':'idle',ghosts:t>0.12&&t<0.45?[{dx:dx-10,a:0.5,col:G[1]},{dx:dx-20,a:0.25,col:G[2]}]:[]};},
 fx(t,b,top,S){const bs=base('방패 돌진');bs.fx(t,b,top,S);for(let i=0;i<4;i++){const x=PX+6+i*11,tb=0.12+i*0.05,a=(t>tb?1:0)*(1-seg(t,0.9,1.4));if(a<=0)continue;c.strokeStyle=G[2];c.globalAlpha=a;c.lineWidth=1;c.strokeRect(x-3,PY-26,7,24);c.globalAlpha=0.2*a;c.fillStyle=G[1];c.fillRect(x-3,PY-26,7,24);c.globalAlpha=1;}
  const q=t-0.36;if(q>=0){stepRing(PX+S.dx+16,GY,q/0.5,60,G[2],0.35,3);stepRing(PX+S.dx+16,GY,(q-0.1)/0.5,40,G[1],0.35,2);}}},
{cls:'tank',from:'도끼 휘두르기',name:'대회전 참격',flashDur:0.025,dur:2.0,hits:[0.3,0.55,0.8],stop:0.06,ref:'참고: Diablo 휠윈드 · Dead Cells 도끼',
 notes:['도끼를 들고 360도 두 바퀴 회전 (빨간 원형 스미어)','회전할 때마다 피 소용돌이 입자','마지막 바퀴에서 바닥까지 내려찍는 마무리'],P:t=>({face:t>0.15&&t<0.95?(Math.floor(t*14)%2?1:-1):1,pose:t>0.15&&t<1.0?'atk':'idle'}),
 fx(t){if(t>0.15&&t<0.95){const a0=t*12;c.globalAlpha=0.9;c.fillStyle=BL[2];c.beginPath();c.ellipse(PX,PY-14,30,17,0,a0,a0+4);c.ellipse(PX,PY-14,20,11,0,a0+4,a0,true);c.fill();c.globalAlpha=1;ring(PX,PY-14,30,1,BL[0],1,0.57,a0,a0+4);
   for(let i=0;i<6;i++){const an=a0+i,r=34+((t*60+i*7)%10);R(PX+Math.cos(an)*r,PY-14+Math.sin(an)*r*0.57,2,2,BL[1],0.8);}}
  const q=t-0.95;if(q>=0&&q<0.5){impactStar(PX+16,GY-4,q/0.5,BL[1],'#ffffff',14,6);stepRing(PX,GY,q/0.5,50,BL[2],0.35,3);}for(const h of [0.3,0.55,0.8]){const kk=seg(t,h,h+0.2);if(kk>0&&kk<1)twinkle(TX-8,TY,3,BL[0],1-kk);}}},
{cls:'tank',from:'피의 갈증',name:'피의 군주',dur:2.6,hits:[0.4],stop:0.08,ref:'참고: Bloodborne · Vampire Survivors',
 notes:['보스 발밑에서 피 가시가 솟아 찌름','굵은 피의 줄기가 보스에서 탱커에게 흘러 들어옴','탱커 몸이 붉게 빛나며 크게 회복'],P:t=>({pose:t<0.4?'atk':'idle',outline:t>0.6&&t<2.2?BL[2]:null}),
 fx(t){const k=seg(t,0.3,0.4)*(1-seg(t,0.9,1.2));for(let i=0;i<5;i++){const x=TX-20+i*10,h=(16+(i%2)*10)*k;if(h>1){poly([[x-3,GY],[x,GY-h],[x+3,GY]],BL[3]);poly([[x-2,GY],[x,GY-h+2],[x+2,GY]],BL[2]);R(x,GY-h+3,1,3,BL[0]);}}
  if(t>0.6&&t<2.2){for(let i=0;i<24;i++){const ph=((t-0.6)*1.2+i/24)%1,x=TX+(PX-TX)*ph,y=TY+(PY-18-TY)*ph-Math.sin(ph*Math.PI)*16+Math.sin(ph*20+i)*2;R(x-1,y-1,3,2,i%3?BL[2]:BL[1]);}}}},
{cls:'tank',from:'분노 축적',name:'분노 폭발',dur:2.6,hits:[1.4],stop:0.12,ref:'참고: Street Fighter 레이지 · DBZ 기 폭발',
 notes:['분노 칸 5개가 빠르게 차오르며 불꽃이 커짐','다 차면 몸에서 불기둥이 사방으로 폭발','충격파가 보스까지 닿아 큰 피해'],P:t=>({outline:BL[2],pose:t>1.3&&t<1.7?'atk':'idle'}),
 fx(t,b,top,S){const bs=base('분노 축적');const st=Math.min(5,Math.floor(t/0.25)+1);for(let i=0;i<5;i++)R(PX-10+i*4,PY-40,3,2,i<st?BL[2]:'#2a2d3a');if(t<1.4)bs.fx(Math.min(2.3,1.5+t*0.2),b,top,S);
  const q=t-1.4;if(q>=0){for(let i=0;i<8;i++){const an=i/8*Math.PI*2,kk=q/0.6;if(kk>1)break;const x=PX+Math.cos(an)*kk*30,h=24*(1-kk);poly([[x-3,GY],[x,GY-h],[x+3,GY]],F[2],1-kk);}bigBoom(PX,PY-16,q,F,14,9);stepRing(PX,GY,q/0.7,120,BL[2],0.3,3);}}},
{cls:'tank',from:'대지 강타',name:'지진',dur:2.8,hits:[0.55,0.95,1.35],stop:0.08,ref:'참고: Zelda 지진 · Diablo 대지 분쇄',
 notes:['내려찍기 3연속, 충격파가 갈수록 멀리 감','보스 발밑에서 큰 바위 기둥이 폭발하듯 솟아오름','바닥 균열이 점점 넓게 퍼지고 돌파편이 튐'],P:t=>{const k=seg(t,0.1,0.55);return{dy:-Math.sin(Math.min(1,k)*Math.PI)*20,pose:t>0.3&&t<1.5?'atk':'idle'};},
 fx(t,b){const bs=base('대지 강타');bs.fx(Math.min(t,2.0),b);[0.95,1.35].forEach((h,i)=>{const q=t-h;if(q>=0){stepRing(PX,GY,q/0.5,60+i*30,E[0],0.35,3);burst(PX,GY-2,q,8,i+20,{spd:60,g:260,up:50,life:0.7,cols:[E[1],E[2]],size:2,dir:-Math.PI/2,spread:2.4});}});
  [0.75,1.15,1.55].forEach((h,i)=>{const up=seg(t,h,h+0.12),dn=seg(t,h+0.82,h+1.12),k=up*(1-dn);if(k<=0)return;const r=rng(i*31+5),x=TX-22+i*22,H2=(30+i*10)*ease(k),lean=(i-1)*0.14;
   megaRockSpire(x,GY,H2,lean,i*10+100);
   for(let s2=0;s2<2;s2++){const sx=x+(s2?1:-1)*(12+r()*4),sh=H2*(0.38+r()*0.16),sl=lean+(s2?0.28:-0.28);megaRockSpire(sx,GY,sh,sl,i*10+s2+120);}
   if(up<1)burst(x,GY-2,t-h,10,i+40,{spd:70,g:320,up:80,life:0.55,cols:[E[1],E[2],E[3]],size:2,dir:-Math.PI/2,spread:2.35});
   if(dn>0)burst(x,GY-H2*0.45,t-h-0.82,12,i+60,{spd:55,g:280,life:0.55,cols:[E[2],E[3],E[4]],size:2});
   if(up<1&&up>0){smoke(x,GY,t-h,5,i+70,{rise:8,r0:3,r1:8,life:0.55,cols:[E[0],E[1]],spread:12}); for(let j=0;j<5;j++){const an=-1.2+j*0.6; line(x,GY-2,x+Math.cos(an)*(12+up*18),GY-8+Math.sin(an)*(8+up*10),1,E[3],0.7);}}
  });}},
{cls:'tank',from:'절대 방어',name:'신의 방벽',dur:3.2,hits:[0.9,1.25,1.6,2.3],flash:[2.3],stop:0.12,ref:'참고: Overwatch 방벽 · 성기사 성스러운 방패',
 notes:['금테 두른 문장 방패 (날개 문양 + 가운데 보석)가 쿵 내려꽂힘','막을 때마다 보석에 빛이 모이고 방패 위 금빛 마름모가 하나씩 켜짐','3개가 차면 빛이 보석으로 빨려 들어간 뒤 일렁이는 4겹 금빛 레이저로 한꺼번에 반사'],P:t=>({pose:t>0.05&&t<3.0?'atk':'idle'}),
 fx(t,b){if(t<0.05||t>3.0)return;const k=seg(t,0.05,0.2),x=PX+18,gy=GY,y=gy-(1-k)*30,top=y-34,gx=x,gyem=y-20;const ch=(t>0.9?1:0)+(t>1.25?1:0)+(t>1.6?1:0),firing=t>=2.3&&t<2.95,charging=t>=1.9&&t<2.3;
  if(t>=0.2&&t<0.5){smoke(x,gy,(t-0.2)*0.6,6,8,{rise:6,r0:2,r1:6,life:0.6,cols:[E[0],E[1]],spread:12});stepRing(x,gy,seg(t,0.2,0.5),30,G[2],0.35,2);}
  const ka=seg(t,0.25,0.45);ring(x,PY-18,34*ka,1,G[2],0.7*(1-seg(t,2.8,3.0)),1.15,-1.3,1.3);
  const sh=[[x-11,top],[x+11,top],[x+11,top+14],[x+6,top+26],[x,top+32],[x-6,top+26],[x-11,top+14]];poly(sh.map(p=>[p[0]+(p[0]<x?-1:1),p[1]+(p[1]<top+1?-1:p[1]>top+31?1:0)]),OUT);poly(sh,G[3]);
  const inn=sh.map(p=>[x+(p[0]-x)*0.78,top+3+(p[1]-top)*0.84]);poly(inn,I[3]);poly(inn.slice(0,4).concat([[x,top+28]]).map(p=>[Math.min(p[0],x+1),p[1]]),I[4],0.5);
  R(x-11,top,22,1,G[1]);R(x-11,top,1,14,G[1]);line(x-6,top+27,x-1,top+31,1,G[1]);
  for(const sd of [-1,1]){for(let i=0;i<3;i++){line(x+sd*3,gyem-2+i,x+sd*(9-i*1.5),gyem-6+i*3,1,G[2]);}R(x+sd*9-1,gyem-7,2,1,G[1]);}
  const gl=firing?1:charging?0.6+0.4*seg(t,1.9,2.3):ch/3;disc(gx,gyem,4,OUT);disc(gx,gyem,3,gl>0.9?'#ffffff':gl>0.5?G[1]:I[2]);R(gx-1,gyem-2,1,1,'#ffffff');if(gl>0.3&&Math.floor(t*8)%2)twinkle(gx+3,gyem-3,1,'#ffffff');
  for(let i=0;i<3;i++){const on=i<ch&&!firing;dia(x-6+i*6,top-6,2.5,OUT);dia(x-6+i*6,top-6,1.6,on?G[1]:'#2a2d3a');if(on&&Math.floor(t*6+i)%2)R(x-6+i*6,top-7,1,1,'#ffffff');}
  if(Math.floor(t*4)%2&&!firing){const rr=Math.floor(t*12)%7;R(sh[rr][0],sh[rr][1],1,1,'#ffffff');}
  for(const h of [0.9,1.25,1.6]){const fk=seg(t,h-0.22,h);const yy=PY-18+(h-1.25)*16;if(fk>0&&fk<1)disc(x+76-fk*62,yy,3,F[2]);const kk=seg(t,h,h+0.35);if(kk>0&&kk<1){ring(x+13,yy,3+kk*10,1,G[0],1-kk,1.6,-1.5,1.5);impactStar(x+13,yy,kk,G[1],G[0],7,4);for(let j=0;j<5;j++){const an=j/5*Math.PI*2;R(x+13+Math.cos(an)*14*(1-kk)-0,yy+Math.sin(an)*14*(1-kk),1,1,G[1]);}}}
  if(charging){const kk=seg(t,1.9,2.3);for(let i=0;i<14;i++){const an=i/14*Math.PI*2+t*3,rr=40*(1-((kk*1.5+i/14)%1));R(gx+Math.cos(an)*rr,gyem+Math.sin(an)*rr*0.7,i%3?1:2,i%3?1:2,i%2?G[1]:'#ffffff');}star(gx,gyem,4+kk*8,8,G[1],0.9,t*6);}
  if(firing){const q=seg(t,2.3,2.95),w0=(q<0.08?18:16*(1-q*0.85))+2;const y0=gyem,x0=gx+4;
   for(let xx=x0;xx<W;xx+=2){const ph=xx*0.18-t*40,wob=Math.sin(ph)*1.5;const ww=w0+wob*2;R(xx,y0-ww/2,2,ww,G[3],0.75);R(xx,y0-ww*0.36+wob*0.3,2,ww*0.72,G[2]);R(xx,y0-ww*0.2,2,ww*0.4,G[1]);R(xx,y0-Math.max(1,ww*0.08),2,Math.max(2,ww*0.16),'#ffffff');}
   star(x0,y0,10+w0*0.6,8,G[1],1,t*10);star(x0,y0,6+w0*0.3,4,'#ffffff',1,-t*12);
   for(let i=0;i<5;i++){const rx=x0+((t*260+i*40)%(W-x0));ring(rx,y0,w0*0.45+2,1,'#ffffff',0.8,2.4);}
   for(let i=0;i<10;i++){const r=rng(i*7+Math.floor(t*20)),px2=x0+r()*(W-x0),py2=y0+(r()-0.5)*w0*1.4;twinkle(px2,py2,1,r()<0.5?'#ffffff':G[1]);}
   impactStar(TX,y0,(t-2.3)/0.5,G[1],'#ffffff',18,8);burst(TX,y0,t-2.3,16,4,{spd:110,g:120,life:0.6,cols:[G[0],G[1],G[2]],size:2,dir:0,spread:2.6});}}},
{cls:'tank',from:'버서커 모드',name:'분노의 화신',dur:3.0,hits:[2.45],stop:0.18,ref:'참고: Diablo 광전사 · Hades 신의 분노',
 notes:['기본 버서커보다 더 거대한 붉은 강림진과 충격파로 시작','강화 상태 동안 붉은 번개, 불기둥, 피빛 오라가 몸 주위를 폭발적으로 맴돎','종료 순간 거대한 마신 폭발이 터지며 바닥 균열과 파편이 크게 퍼짐'],P:t=>({scale:t>0.32&&t<2.45?1.42:1,filter:t>0.32&&t<2.45?'sepia(1) saturate(8) hue-rotate(-48deg) brightness(1.08) contrast(1.08)':'none',dx:t>0.32&&t<2.45?Math.sin(t*5)*6:0}),
 fx(t,b,top,S){const rise=seg(t,0,0.32), enraged=t>0.32&&t<2.45, fade=1-seg(t,2.45,3.0);
  if(t<0.45){stepRing(PX,GY,rise,70,BL[2],0.35,4); stepRing(PX,GY,seg(t,0.08,0.4),110,F[2],0.25,2); ring(PX,GY,16+rise*36,1,'#ffffff',0.65*(1-rise),0.45);}
  if(enraged){ for(let i=0;i<6;i++){const an=t*2.4+i*Math.PI/3,rx=34+Math.sin(t*6+i)*5,ry=12+Math.cos(t*5+i)*4; R(PX+Math.cos(an)*rx,PY-18+Math.sin(an)*ry,2,2,i%2?BL[1]:F[2],0.85); }
    for(let i=0;i<3;i++){const ph=(t*1.1+i/3)%1,yy=GY-ph*42; poly([[PX-16+i*8,yy],[PX-14+i*8,yy-8-ph*8],[PX-12+i*8,yy]],i%2?BL[2]:F[2],0.8*(1-ph));}
    if(Math.floor(t*8)%2){vbolt(PX-18,PY-44,GY-4,31,t%1,3); vbolt(PX+18,PY-40,GY-6,41,(t*1.3)%1,2);} 
    c=b; stepRing(PX,GY,(Math.sin(t*7)+1)/2,42,BL[3],0.08,5); c=b.top;
    for(let i=0;i<7;i++){const ang=i/7*Math.PI*2+t*1.4; line(PX+Math.cos(ang)*14,PY-18+Math.sin(ang)*6,PX+Math.cos(ang)*30,PY-18+Math.sin(ang)*16,1,i%2?BL[1]:BL[2],0.55*fade);}
  }
  const q=t-2.45; if(q>=0){bigBoom(PX,PY-18,q,BL,26,6); stepRing(PX,GY,q/0.7,150,BL[2],0.28,4); for(let i=0;i<8;i++){const an=i/8*Math.PI*2; line(PX,GY-4,PX+Math.cos(an)*(22+q*70),GY-4+Math.sin(an)*(8+q*30),1,F[2],1-q/0.7);} }
 },legacy(g,t,S){if(t<2.45)zerkL(g,Math.min(t,2.2),S);}},
// ===== SWORDSMAN =====
{cls:'swordsman',from:'돌진 베기',name:'섬광일섬',dur:2.2,hits:[0.25,0.45,0.65],stop:0.05,ref:'참고: Katana Zero · 블리치 순보',
 notes:['보스를 꿰뚫고 왕복 3번 (앞→뒤→앞)','지나갈 때마다 흰 선이 남아 3줄이 겹침','마지막에 세 줄이 동시에 터지며 별 섬광'],P:t=>{const legs=[0.2,0.4,0.6];let dx=0;if(t>=0.2&&t<0.4)dx=130;else if(t>=0.4&&t<0.6)dx=0;else if(t>=0.6&&t<1.5)dx=130;return{dx,face:(t>=0.2&&t<0.4)||(t>=0.6&&t<1.5)?-1:1,pose:t>0.15&&t<1.0?'atk':'idle'};},
 fx(t){[[0.2,-20],[0.4,-16],[0.6,-24]].forEach(([h,y],i)=>{const k=seg(t,h,1.3);if(t<h)return;line(PX,PY+y,PX+130,PY+y-2+i*2,k<0.05?2:1,k<0.1?'#ffffff':ST[1],1-k*0.8);});const q=t-1.0;if(q>=0&&q<0.5){for(let i=0;i<3;i++)impactStar(TX-10+i*10,PY-20+i*2,q/0.5,ST[1],'#ffffff',10,4);}}},
{cls:'swordsman',from:'회전베기',name:'칼날 폭풍',dur:2.4,hits:[0.5,0.75,1.0,1.25],stop:0.03,ref:'참고: League 야스오 · Diablo 회오리',
 notes:['회전하며 회오리바람을 몸에 두르고 앞으로 이동','회오리 고리가 아래에서 위로 겹겹이 돌아감','회오리에 휘말린 돌·바람 조각이 날아감'],P:t=>{const k=seg(t,0.2,1.4),ret=seg(t,1.8,2.2);return{dx:k*70*(1-ret),face:t>0.2&&t<1.5?(Math.floor(t*16)%2?1:-1):1,pose:t>0.2&&t<1.5?'atk':'idle'};},
 fx(t,b,top,S){if(t>0.2&&t<1.6){const x=PX+S.dx;tornado(x,GY,t,40,ST[1],ST[2],1-seg(t,1.4,1.6));for(let i=0;i<5;i++){const an=t*10+i*1.3,r=14+i*2;R(x+Math.cos(an)*r,GY-6-i*6,2,2,i%2?E[2]:ST[0]);}}}},
{cls:'swordsman',from:'출혈 일격',name:'피의 축제',dur:2.4,hits:[0.24,1.3],stop:0.1,ref:'참고: Blasphemous · 사무라이 영화 피 연출',
 notes:['출혈이 5개 쌓이면 보스 위에 핏방울 표시 5개','마지막 한 칼에 출혈이 한꺼번에 터짐','꽃잎처럼 붉은 파편이 크게 퍼지며 큰 피해'],P:t=>({pose:(t>0.1&&t<0.45)||(t>1.2&&t<1.45)?'atk':'idle'}),
 fx(t,b){const bs=base('출혈 일격');if(t<1.2)bs.fx(t,b);const n=Math.min(5,Math.floor(seg(t,0.3,1.1)*5+0.001)+ (t>0.3?1:0));if(t<1.3)for(let i=0;i<n;i++){R(BX-12+i*6,BY-46,3,4,BL[2]);R(BX-12+i*6,BY-46,1,1,BL[0]);}
  const q=t-1.3;if(q>=0&&q<1){for(let i=0;i<10;i++){const an=i/10*Math.PI*2,kk=q/0.7;if(kk>1)break;const r=6+kk*30;poly([[TX,TY],[TX+Math.cos(an-0.15)*r,TY+Math.sin(an-0.15)*r*0.8],[TX+Math.cos(an)*(r+6),TY+Math.sin(an)*(r+6)*0.8],[TX+Math.cos(an+0.15)*r,TY+Math.sin(an+0.15)*r*0.8]],i%2?BL[2]:BL[1],1-kk);}impactStar(TX,TY,q/0.4,BL[0],'#ffffff',14,8);}}},
{cls:'swordsman',from:'연속 찌르기',name:'백열섬',flashDur:0.025,dur:2.0,hits:[0.2,0.25,0.3,0.35,0.4,0.45,0.5,0.55,0.6,0.65,0.7,0.75,0.95],stop:0.015,ref:'참고: 죠죠 러시 · Dead Cells 레이피어',
 notes:['눈에 안 보이는 속도로 찌르기 선이 수십 개 난무','선들이 부채꼴로 겹치며 하얗게 번쩍','마지막 굵은 한 번 찌르기로 마무리'],P:t=>({pose:t>0.15&&t<1.1?'atk':'idle',dx:t>0.15&&t<0.9?(Math.floor(t*30)%2)*2:0}),
 fx(t){if(t>0.18&&t<0.85)for(let i=0;i<7;i++){const r=rng(Math.floor(t*40)*7+i),y=PY-26+r()*16,y2=TY-14+r()*28;line(PX+14,y,TX+r()*10,y2,1,r()<0.4?'#ffffff':I[1],0.9);if(r()<0.4)twinkle(TX+r()*10,y2,1,'#ffffff');}
  const q=t-0.95;if(q>=0&&q<0.5){line(PX+14,PY-20,TX+20,PY-20,Math.max(1,Math.round(4*(1-q*2))),'#ffffff');impactStar(TX,PY-20,q/0.5,I[1],'#ffffff',16,4);}}},
{cls:'swordsman',from:'패링',name:'완벽한 반격',dur:2.8,hits:[0.8,1.3,1.4,1.5,1.6,1.7],flash:[1.3,1.4,1.5,1.6,1.7],stop:0.08,ref:'참고: Sekiro 인살 · Metal Gear Rising 잔단',
 notes:['패링 성공 순간 화면이 흑백으로 멈춤','멈춘 시간 속에서 보스에 5연속 칼선이 그어짐','색이 돌아오는 순간 칼선이 한꺼번에 터짐'],P:t=>({pose:t>0.75&&t<1.9?'atk':'idle',dx:t>1.2&&t<1.9?80:0}),
 fx(t,b,top,S){const bs=base('패링');if(t<1.2)bs.fx(Math.min(t,1.0),b);if(t>=0.9&&t<1.75)S.gray=1;
  for(let i=0;i<5;i++){const h=1.3+i*0.1;if(t<h)continue;const r=rng(i*13),an=r()*Math.PI,x1=TX+Math.cos(an)*24,y1=TY+Math.sin(an)*20,x2=TX-Math.cos(an)*24,y2=TY-Math.sin(an)*20,fade=1-seg(t,1.75,2.2);line(x1,y1,x2,y2,t<h+0.04?2:1,'#ffffff',fade);}
  const q=t-1.75;if(q>=0&&q<0.5)impactStar(TX,TY,q/0.5,I[1],'#ffffff',20,8);}},
{cls:'swordsman',from:'반격의 자세',name:'명경지수',dur:2.6,hits:[1.0,1.5],stop:0.06,ref:'참고: Ghost of Tsushima · 동양 수묵 연출',
 notes:['발밑에 물결 링이 고요하게 퍼짐','공격받으면 물 분신이 대신 맞고 터지며 반격','반격 칼선에 물방울 튀김'],P:t=>{const c1=t>=1.0&&t<1.2,c2=t>=1.5&&t<1.7;return{outline:I[2],dx:c1||c2?70:0,pose:c1||c2?'atk':'idle'};},
 fx(t,b){c=b;for(let i=0;i<3;i++){const ph=(t*0.6+i/3)%1;ring(PX,GY,6+ph*30,1,I[2],1-ph,0.3);}c=b.top;
  for(const h of [1.0,1.5]){const fk=seg(t,h-0.2,h);if(fk>0&&fk<1)disc(PX+60-fk*40,PY-18,2,BL[2]);const kk=seg(t,h,h+0.4);if(kk>0&&kk<1){burst(PX,PY-16,t-h,10,h*10,{spd:50,g:160,life:0.5,cols:[I[0],I[1],I[2]],size:2});line(TX-12,TY-12,TX+8,TY+8,1,'#ffffff',1-kk);line(TX-12,TY+8,TX+8,TY-12,1,'#ffffff',1-kk);burst(TX,TY,t-h,8,h*20,{spd:50,g:140,life:0.5,cols:[I[0],I[1]],size:1});}}}},
{cls:'swordsman',from:'검기',name:'천검',flashDur:0.025,dur:1.8,hits:[0.5,0.52,0.54,0.56,0.58],stop:0.02,ref:'참고: Bleach · Dead Cells 투척검',
 notes:['초승달 검기 5발이 부채꼴로 동시에','각 검기마다 잔상 꼬리','보스에 겹쳐 맞으며 연속 섬광'],P:t=>({pose:t>0.05&&t<0.35?'atk':'idle'}),
 fx(t){const k=seg(t,0.1,0.5);if(t>0.1&&t<0.5)for(let i=-2;i<=2;i++){const an=i*0.14,x=PX+16+(TX-PX-16)*k,y=PY-18+Math.sin(an)*(TX-PX)*k;c.save();c.translate(x,y);c.rotate(an);c.fillStyle=I[2];c.beginPath();c.ellipse(0,0,5,10,0,-1.3,1.3);c.ellipse(-3,0,4,8,0,1.3,-1.3,true);c.fill();c.strokeStyle='#ffffff';c.lineWidth=1;c.beginPath();c.ellipse(0,0,5,10,0,-1.1,1.1);c.stroke();c.restore();}
  const q=t-0.5;if(q>=0&&q<0.5)for(let i=-2;i<=2;i++)impactStar(TX,PY-18+i*8,q/0.5,I[1],'#ffffff',7,4);}},
{cls:'swordsman',from:'일섬',name:'무명',dur:3.0,hits:[1.7],stop:0.25,ref:'참고: Katana Zero · 사무라이 참수 연출',
 notes:['화면이 흑백 + 어둡게, 모든 소리가 멈춘 느낌','화면 전체를 가로지르는 한 줄 → 화면 위쪽이 살짝 어긋남','정적 후 거대한 X자 칼선과 함께 색이 돌아옴'],P:t=>{const done=t>=1.0&&t<2.6;return{dx:done?150:0,pose:t>0.9&&t<1.3?'atk':'idle',face:done?-1:1};},
 fx(t,b,top,S){if(t<1.0){S.dark=0.6*seg(t,0,0.9);S.gray=seg(t,0.2,0.9);if(t>0.8)twinkle(PX+10,PY-22,3+Math.round((t-0.8)*20),'#ffffff');}
  if(t>=1.0&&t<1.7){S.dark=0.6;S.gray=1;line(-2,PY-18,W+2,PY-18,t<1.05?3:1,'#ffffff');if(t>1.1)S.split=2;}
  const q=t-1.7;if(q>=0&&q<0.8){const kk=q/0.8;S.gray=1-kk;line(TX-40,TY-40,TX+40,TY+40,Math.max(1,Math.round(4*(1-kk))),'#ffffff',1-kk);line(TX-40,TY+40,TX+40,TY-40,Math.max(1,Math.round(4*(1-kk))),'#ffffff',1-kk);impactStar(TX,TY,kk,ST[1],'#ffffff',24,8);}}},
{cls:'swordsman',from:'그림자 분신',name:'그림자 군단',dur:2.8,hits:[1.0,2.3],ref:'기본 분신 연출은 현재 게임 버전 그대로',
 notes:['분신 모습은 지금 게임 디자인 그대로','진화하면 분신이 2명 → 4명','분신이 사라질 때 보라 연기 폭발 피해'],P:t=>({pose:t>0.85&&t<1.2?'atk':'idle',clonesL:t>0.25&&t<2.2?[{dx:-25,dy:5},{dx:25,dy:5},{dx:-13,dy:-3},{dx:13,dy:-3}]:[]}),
 fx(t){for(const dx of [-25,25,-13,13])smoke(PX+dx,PY-10,t,6,dx+50,{rise:6,r0:3,r1:6,life:0.5,cols:[SH[2],SH[3],SH[4]],spread:7});const q=t-2.2;if(q>=0)for(const dx of [-25,25,-13,13])smoke(PX+dx,PY-12,q,6,dx+200,{rise:10,r0:3,r1:8,life:0.6,cols:[SH[1],SH[2],SH[3]],spread:6});},
 legacy(g,t,S,P){clonesL(g,t,S,P.clonesL||[]);const k=t-1.0;if(k>=0&&k<0.2){g.save();g.globalCompositeOperation='lighter';for(const c2 of P.clonesL||[]){g.strokeStyle=`rgba(176,107,255,${1-k/0.2})`;g.lineWidth=2;g.beginPath();g.moveTo(PX+c2.dx,PY+c2.dy-16);g.lineTo(TX,TY);g.stroke();}g.restore();}}},
{cls:'swordsman',from:'천 개의 검',name:'검신 강림',dur:3.0,hits:[1.45],stop:0.2,ref:'참고: Fate · Dark Souls 대검',
 notes:['하늘에서 거대한 검이 내려와 손잡이를 잡음 (원래 들고 있던 칼은 사라짐)','검을 머리 위로 들고 뛰어올라 앞으로 크게 내려찍음','세로로 갈라지는 거대한 칼선 + 바닥 균열'],
 P:t=>{const k=seg(t,0.9,1.45),ret=seg(t,2.3,2.7);return{dx:k*60*(1-ret),dy:-Math.sin(Math.min(1,k)*Math.PI)*24,nosword:t>0.45&&t<2.3,pose:t>0.45&&t<1.25?'atk0':t>=1.25&&t<2.0?'atk':'idle'};},
 fx(t,b,top,S){
  const drawGreat=(x,y,rot,a=1)=>fallingSteel(x,y,2.7,rot,a);
  if(t<0.48){
    const k=seg(t,0,0.48),x=PX+2,y=PY-122+(k*88);
    drawGreat(x,y,Math.PI,1);
    R(x-1,0,3,Math.max(0,y-42),ST[0],0.45);
    if(Math.floor(t*10)%2===0)twinkle(x,y-48,2,'#ffffff');
  }else if(t<1.25){
    const x=PX+1+S.dx,y=PY-33+S.dy;
    drawGreat(x,y,Math.PI,1);
    if(Math.floor(t*8)%2)twinkle(x,y-46,2,'#ffffff');
  }else if(t<2.0){
    const k=seg(t,1.25,1.45),rot=Math.PI+k*Math.PI/2,x=PX+12+S.dx,y=PY-18+S.dy;
    drawGreat(x,y,rot,1);
    if(k<1){c.globalAlpha=0.55;c.strokeStyle=ST[1];c.lineWidth=3;c.beginPath();c.arc(x,y,46,-Math.PI/2,-Math.PI/2+k*Math.PI/2);c.stroke();c.globalAlpha=1;}
  }
  const q=t-1.45;
  if(q>=0){
    arcBeam(TX-8,0,TX-8,GY,7,t,1-seg(q,0,.55),[ST[3],ST[2],ST[0]]);
    line(TX-10,GY-26,TX-10,GY+4,2,'#ffffff',1-seg(q,0.1,0.5));
    for(let i=0;i<7;i++){const kk=(q-i*0.03)/0.35;if(kk<0||kk>1)continue;line(TX-16+i*3,GY-8,TX-26+i*3,GY+18+kk*8,1,E[2],1-kk);}
    bigBoom(TX-8,GY-10,q,[ '#ffffff',ST[1],ST[2],E[2],E[3]],18,5);
  }
}},
// ===== ARCHER =====
{cls:'archer',from:'관통 사격',name:'레일 애로우',dur:2.2,hits:[0.95],stop:0.12,ref:'참고: Halo 레일건 · Enter the Gungeon',
 notes:['활 끝으로 바람 고리가 빨려 들어오며 충전','발사 순간 화면 끝까지 굵은 빛줄기 (점점 가늘어짐)','빛줄기를 따라 바람 고리가 연달아 터짐'],P:t=>({pose:t<1.1?'atk':'idle',dx:t>0.9&&t<1.1?-4:0}),
 fx(t){if(t<0.9){const k=seg(t,0,0.9);for(let i=0;i<3;i++){const ph=(t*2+i/3)%1;ring(TIP.x+3,TIP.y,10*(1-ph)+2,1,ST[1],ph,1.8);}twinkle(TIP.x+3,TIP.y,1+Math.round(k*4),'#ffffff');}
  const q=t-0.9;if(q>=0&&q<0.7){const kk=q/0.7,w=Math.max(1,Math.round(10*(1-kk)));arcBeam(TIP.x,TIP.y,W+7,TIP.y,Math.max(2,w*.8),t,1-kk,[PO[3],PO[1],ST[0]]);for(let i=0;i<6;i++){const rx=TIP.x+15+i*24;ring(rx,TIP.y,3+kk*8,1,ST[0],1-kk,2.2);}impactStar(TX,TIP.y,kk,ST[1],'#ffffff',14,4);}}},
{cls:'archer',from:'매의 눈',name:'사냥꾼의 표식',dur:2.6,hits:[0.9,1.7],stop:0.1,ref:'참고: Assassin\'s Creed · Monster Hunter 표식',
 notes:['보스에 빨간 사냥 표식(회전하는 조준 괄호)이 새겨짐','표식에 맞힌 화살은 황금색 확정 치명타','1초 뒤 표식이 터지며 쌓인 피해 폭발'],P:t=>({pose:t>0.6&&t<1.0?'atk':'idle'}),
 fx(t){if(t>0.3&&t<1.7){const k=seg(t,0.3,0.5),an=t*2,r=16-k*4;for(let i=0;i<4;i++){const a=an+i*Math.PI/2,x=TX+Math.cos(a)*r,y=TY+Math.sin(a)*r;R(x-2,y-2,4,1,BL[2]);R(x-2,y-2,1,4,BL[2]);}R(TX-1,TY-1,3,3,BL[1]);}
  const ak=seg(t,0.7,0.9);if(ak>0&&ak<1){const x=TIP.x+(TX-TIP.x)*ak;arrowPx(x,TIP.y+(TY-TIP.y)*ak,0.1,G[2],G[0],G[1],12);}const q=t-0.9;if(q>=0&&q<0.35)impactStar(TX,TY,q/0.35,G[2],G[0],10,6);
  const q2=t-1.7;if(q2>=0)bigBoom(TX,TY,q2,BL,14,4);}},
{cls:'archer',from:'집중 사격',name:'명경 사격',flashDur:0.025,dur:2.6,hits:[1.0,1.15,1.3,1.45,1.6],stop:0.04,ref:'참고: Destiny 정밀 사격',
 notes:['조준 브래킷이 빠르게 조여 금색으로 완성','금빛 화살 5발 속사 (각각 치명타 별)','쏘는 동안 발밑 금색 링이 맥박'],P:t=>({pose:t>0.85&&t<1.8?'atk':'idle',dx:t>0.85&&t<1.7?(Math.floor(t*14)%2?-1:0):0}),
 fx(t,b){const k=seg(t,0,0.8),col=t>0.8?G[2]:PO[1],r=22-14*k;c=b;for(let i=0;i<4;i++){const an=i*Math.PI/2+Math.PI/4,x=PX+Math.cos(an)*r,y=GY+Math.sin(an)*r*0.4;R(x-2,y,4,1,col);}if(t>0.8)ring(PX,GY,10+(Math.floor(t*8)%2),1,G[2],1,0.35);c=b.top;
  for(let i=0;i<5;i++){const h=1.0+i*0.15,ak=seg(t,h-0.12,h);if(ak>0&&ak<1){const x=TIP.x+(TX-TIP.x)*ak;arrowPx(x,TIP.y,0,G[2],'#ffffff',G[1],12);}const q=t-h;if(q>=0&&q<0.3)impactStar(TX,TIP.y+(i%2?-4:4),q/0.3,G[1],'#ffffff',9,6);}}},
{cls:'archer',from:'후방 도약',name:'바람걸음',dur:2.4,hits:[0.6,1.25],ref:'참고: Celeste · 엘프 궁수 연출',
 notes:['뒤로 두 번 연속 도약, 발밑에 회오리 바람 고리','도약마다 공중에서 화살 2발씩','바람 조각(초록 선)이 몸을 따라 흐름'],P:t=>{const k1=seg(t,0.1,0.45),k2=seg(t,0.75,1.1),ret=seg(t,1.8,2.2);const dx=(-k1*20-k2*20)*(1-ret),dy=-Math.sin(Math.min(1,k1)*Math.PI)*14-Math.sin(Math.min(1,k2)*Math.PI)*14;return{dx,dy,pose:(t>0.25&&t<0.5)||(t>0.9&&t<1.15)?'atk':'idle'};},
 fx(t,b,top,S){for(const t0 of [0.1,0.75]){const q=t-t0;if(q>=0&&q<0.4){ring(PX+S.dx,GY,4+q*20,1,PO[1],1-q/0.4,0.35);ring(PX+S.dx,GY-4,3+q*14,1,ST[1],1-q/0.4,0.35);}}
  for(let i=0;i<4;i++){const r=rng(i+Math.floor(t*8)*4);line(PX+S.dx-6+r()*12,PY+S.dy-30+r()*24,PX+S.dx-14+r()*12,PY+S.dy-30+r()*24,1,PO[1],0.6);}
  [[0.35,0.6],[1.0,1.25]].forEach(([s0,h],j)=>{for(const oy of [-3,3]){const ak=seg(t,s0,h);if(ak>0&&ak<1){const sx=PX-(j?40:20),sy=PY-30,x=sx+(TX-sx)*ak,y=sy+(TY+oy-sy)*ak;arrowPx(x,y,Math.atan2(TY+oy-sy,TX-sx),E[1],ST[0],PO[1],10);}}const q=t-h;if(q>=0&&q<0.3)impactStar(TX,TY,q/0.3,PO[1],'#ffffff',8,4);});}},
{cls:'archer',from:'덫 설치',name:'폭발 덫',dur:2.8,hits:[1.4,1.55,1.7],stop:0.05,ref:'참고: Bomberman 연쇄 · Monster Hunter 폭탄',
 notes:['덫 3개가 한 줄로 날아가 박힘 (빨간 불빛 깜빡)','하나를 밟으면 줄줄이 연쇄 폭발','폭발마다 불꽃 구름 + 화면 흔들림'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){[0,1,2].forEach(i=>{
   const tx=TX-30+i*22, throw0=0.05+i*0.08, throw1=0.35+i*0.08, k=seg(t,throw0,throw1), h=1.4+i*0.15;
   if(t<throw0)return;
   const p=pathPos({x:PX+10,y:PY-20},{x:tx,y:GY-2},k,20),x=Math.round(p.x),y=Math.round(p.y);
   if(t<h){c=b.top;trapPx(x,y,1,k>=1&&Math.floor(t*5+i)%2===0);if(k>=1&&t>h-0.2){for(let s=0;s<3;s++)R(x-4+s*4,GY+1-(s%2),1,1,E[1],0.8);} }
   const q=t-h;
   if(q>=0&&q<0.22){const open=1-seg(q,0,0.22); trapPx(tx,GY-2,1,false); c.save(); c.globalAlpha=1-open; line(tx-8,GY-2,tx,GY-8,1,'#ffffff',0.8); line(tx+8,GY-2,tx,GY+4,1,'#ffffff',0.8); c.restore(); impactStar(tx,GY-2,q/0.22,ST[1],'#ffffff',8,4);}
   if(q>=0)bigBoom(tx,GY-6,q,F,10,i+3);
});}},
{cls:'archer',from:'독화살',name:'역병 화살',dur:2.8,hits:[0.4],ref:'참고: Darkest Dungeon · Plague Tale',
 notes:['맞은 자리에서 독구름이 크게 부풀어 퍼짐','구름 속에 해골 모양이 잠깐 떠오름','구름에 닿은 곳마다 초록 거품이 터짐'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){const bs=base('독화살');bs.fx(Math.min(t,0.6));const q=t-0.4;if(q<0)return;smoke(TX,TY+8,q,12,51,{rise:10,r0:5,r1:14,life:2.2,cols:[PO[2],PO[3],PO[4]],spread:24});
  if(q>0.6&&q<1.6){const a=1-seg(q,1.2,1.6),x=TX-2,y=TY-8;R(x-6,y-5,12,9,PO[0],a);R(x-4,y-2,3,3,PO[4],a);R(x+1,y-2,3,3,PO[4],a);R(x-1,y+2,2,1,PO[4],a);R(x-4,y+4,8,3,PO[0],a);R(x-3,y+5,1,2,PO[4],a);R(x,y+5,1,2,PO[4],a);R(x+3,y+5,1,2,PO[4],a);}
  for(let i=0;i<8;i++){const r=rng(i*9),tb=r()*2,kk=(q-tb)/0.5;if(kk<0||kk>1)continue;const x=TX-30+r()*60,y=TY+20-r()*30-kk*10;if(kk<0.8)ring(x,y,1.5,1,PO[1]);else twinkle(x,y,1,PO[0]);}}},
{cls:'archer',from:'다발 사격',name:'화살비',flashDur:0.025,dur:2.6,hits:[0.9,1.0,1.1,1.2,1.3,1.4,1.5,1.6,1.7],stop:0.02,ref:'참고: Total War 화살비 · 고전 RPG',
 notes:['하늘 높이 화살 한 발을 쏘아 올림','보스 주위 넓은 범위에 화살이 비처럼 사선으로 쏟아짐','땅에 박힌 화살들이 잠시 남았다 사라짐'],P:t=>({pose:t<0.35?'atk':'idle'}),
 fx(t,b){const k=seg(t,0.15,0.5);if(t>0.15&&t<0.5){arrowPx(TIP.x+k*20,TIP.y-k*TIP.y,-Math.PI/2+0.3,E[1],ST[0],G[2],10);}c=b;ring(TX,GY,40,1,BL[2],seg(t,0.4,0.6)*(1-seg(t,1.8,2.1)),0.3);c=b.top;
  for(let i=0;i<22;i++){const r=rng(i*17),h=0.8+r()*0.9,x=TX-36+r()*72,gy=GY-r()*10,k2=seg(t,h-0.15,h);if(t<h-0.15)continue;const stay=t-h;if(stay>0.9)continue;const y=gy-(1-k2)*90,x2=x-(1-k2)*30;
   arrowPx(x2,y,Math.PI/2-0.32,E[1],ST[0],G[2],9);if(stay>=0&&stay<0.15)twinkle(x,gy,1,'#ffffff');}}},
{cls:'archer',from:'폭탄 화살',name:'집속탄',flashDur:0.025,dur:2.6,hits:[0.6,0.85,0.95,1.05,1.15,1.25,1.35],stop:0.04,ref:'참고: Worms 집속탄 · Enter the Gungeon',
 notes:['첫 폭발과 함께 작은 폭탄 6개가 사방으로 튀어 나감','작은 폭탄들이 바닥에 떨어지며 연쇄로 펑펑','마지막에 큰 연기 구름이 남음'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t){const bs=base('폭탄 화살');bs.fx(Math.min(t,1.6));for(let i=0;i<6;i++){const h=0.85+i*0.1,k=seg(t,0.62,h),an=-Math.PI/2+(i-2.5)*0.5,tx=TX+Math.cos(an)*40,ty=GY-2-i%2*6;if(t>0.62&&t<h){const p=pathPos({x:TX,y:TY},{x:tx,y:ty},k,22);disc(p.x,p.y,2,OUT);R(p.x,p.y-3,1,1,F[1]);}const q=t-h;if(q>=0)bigBoom(tx,ty,q,F,6,i+30);}}},
{cls:'archer',from:'저격 모드',name:'헤드샷',dur:3.2,hits:[2.4],stop:0.3,ref:'참고: Sniper Elite 킬캠 · Max Payne 불릿타임',
 notes:['조준경이 보스 머리에 자동으로 붙고 빨간 표시','발사하면 흑백 슬로모션으로 화살이 천천히 날아가는 장면','머리에 맞는 순간 색이 돌아오며 초대형 금빛 치명타'],P:t=>({pose:t>0.2&&t<2.6?'atk':'idle'}),
 fx(t,b,top,S){const hx=110,hy=44;if(t>0.15&&t<1.9){const k=seg(t,0.15,0.35),ch=seg(t,0.4,1.8);S.scope={cx:hx,cy:hy,R:26*k+(1-k)*120,ch};if(t>0.6&&Math.floor(t*5)%2){R(hx-1,hy-12,3,3,BL[1]);}}
  if(t>=1.9&&t<2.4){S.gray=1;const k=seg(t,1.9,2.4);const x=TIP.x+(hx-TIP.x)*k,y=TIP.y+(hy-TIP.y)*k,an=Math.atan2(hy-TIP.y,hx-TIP.x);arrowPx(x,y,an,G[2],'#ffffff',G[1],14);for(let i=1;i<4;i++){const px2=TIP.x+(hx-TIP.x)*Math.max(0,k-i*0.08),py2=TIP.y+(hy-TIP.y)*Math.max(0,k-i*0.08);ring(px2,py2,3+i,1,ST[0],0.8-i*0.2,1.8);}}
  const q=t-2.4;if(q>=0&&q<0.7){impactStar(hx,hy,q/0.7,G[1],'#ffffff',26,8);stepRing(hx,hy,q/0.6,40,G[2],0.8,3);if(q<0.6)stunStars(hx+4,hy-14,t);}}},
{cls:'archer',from:'천공의 매',name:'폭풍의 왕',dur:3.2,hits:[1.1,1.3,1.5,2.4],stop:0.05,ref:'참고: 고전 소환수 · Far Cry',
 notes:['매가 3마리로 늘어나 하늘을 선회','보스 주위에 회오리바람이 생겨 보스를 묶음','3마리가 차례로 급강하 후 마지막 회오리 폭발'],P:t=>({pose:t<0.3?'atk':'idle'}),
 fx(t,b){
  if(t>0.6&&t<2.6)tornado(BX-6,GY,t,70,ST[1],PO[1],1-seg(t,2.4,2.6));
  for(let j=0;j<3;j++){
    const d=1.0+j*0.2; let x,y,f,fl=Math.floor(t*10)+j;
    if(t>=d&&t<d+0.2){
      const k=seg(t,d,d+0.2); x=BX+22-k*24; y=8+(TY-8)*k; f=-1; fl=1;
      for(let i=0;i<3;i++){const kk=(t-d-i*0.03)/0.2; if(kk<0||kk>1)continue; line(x+10+i*2,y-2,x+28+i*3,y-8,1,E[2],1-kk);}
    }else{
      const an=t*2.2+j*2.1; x=BX+Math.cos(an)*40; y=12+j*4+Math.sin(an)*5; f=Math.sin(an)<0?1:-1;
      for(let i=0;i<3;i++){const fan=an-0.6+i*0.6; line(x-Math.cos(fan)*10,y-Math.sin(fan)*2,x-Math.cos(fan)*18,y-Math.sin(fan)*4,1,PO[1],0.25);}
    }
    hawkPx(x,y,f,fl);
  }
  for(let j=0;j<3;j++){const q=t-1.1-j*0.2;if(q>=0&&q<0.3){impactStar(TX,TY,q/0.3,E[0],'#ffffff',9,6);for(let i=0;i<5;i++)R(TX-6+i*3,TY-10+i,1,2,'#f4e3b2',1-q/0.3);}}
  const q=t-2.4; if(q>=0)bigBoom(BX-6,BY,q,[ '#ffffff',ST[1],PO[1],ST[2],ST[3]],14,6);
}},
];
// fix: 절대 도발 needs proper fx (draw base + chain)
EV.find(e=>e.name==='절대 도발').fx=function(t,b,top,S){const bs=base('도발');bs.fx(t,b,top,S);const x=PX+6,y=PY-38;if(t<1.8){for(let i=0;i<4;i++){const an=i*Math.PI/2+Math.PI/4;c.save();c.translate(x+Math.cos(an)*8,y-4+Math.sin(an)*8);c.rotate(an);R(-1.5,-5,3,10,BL[1]);c.restore();}}
  if(t>0.4&&t<1.9){const k=seg(t,0.4,0.6);chainLine(PX+8,PY-18,PX+8+(BX-40-PX-8)*k,BY-6,t);}ring(PX,PY-16,16,1,BL[2],0.6*(t>0.3&&t<1.9?1:0),1.3);};

function glowL(g,x,y,r,rgb,a){if(a<=0)return;const gr=g.createRadialGradient(x,y,0,x,y,r);gr.addColorStop(0,`rgba(${rgb},${a})`);gr.addColorStop(0.4,`rgba(${rgb},${a*0.45})`);gr.addColorStop(1,`rgba(${rgb},0)`);g.save();g.globalCompositeOperation='lighter';g.fillStyle=gr;g.fillRect(x-r,y-r,r*2,r*2);g.restore();}
function partsL(g,list){g.save();for(const p of list){g.globalAlpha=p.a;g.globalCompositeOperation=p.add?'lighter':'source-over';g.fillStyle=p.c;g.fillRect(Math.round(p.x),Math.round(p.y),p.s,p.s);}g.restore();}
const FIREL=['#fff7c2','#ffd23d','#ff8a1f','#e8341f','#7a1e16'];
function zerkL(g,t,S,t0=0.3){if(t<t0-0.02)return;const k=t-t0;const x=PX+S.dx,y=PY;if(k<0.4){g.save();g.fillStyle=`rgba(255,40,30,${0.35*(1-k/0.4)})`;g.fillRect(0,0,W,Hh);g.restore();glowL(g,x,y-20,60*(0.5+k),'255,60,40',0.6*(1-k/0.4));g.save();g.globalCompositeOperation='lighter';g.strokeStyle=`rgba(255,60,40,${1-k/0.6})`;g.lineWidth=3;g.beginPath();g.ellipse(x,y,10+k*90,(10+k*90)*0.45,0,0,Math.PI*2);g.stroke();g.restore();}
  glowL(g,x,y,40,'255,60,30',0.35);const ps=[];const r=rng(1);for(let i=0;i<26;i++){const ph=(t*1.6+r())%1,an=r()*6.28;ps.push({x:x+Math.cos(an)*11+Math.cos(an)*3*ph,y:y-r()*38-ph*40,s:Math.max(1,Math.round(4*(1-ph))),c:FIREL[Math.min(4,Math.floor(ph*5))],a:1-ph*ph,add:true});}
  for(let i=0;i<5;i++){const ph=(t*0.7+i/5)%1;ps.push({x:x-6+((i*7)%13),y:y-40-ph*14,s:Math.round(4+ph*6),c:i%2?'#5a4a4a':'#3a3034',a:0.6*(1-ph),add:false});}partsL(g,ps);}
function clonesL(g,t,S,list){for(const cl of list){const r=rng(cl.dx*7+3),ps=[];for(let i=0;i<8;i++){const ph=(t*1.3+r())%1;ps.push({x:PX+cl.dx-6+r()*12,y:PY+cl.dy-r()*30-ph*14,s:Math.max(1,Math.round(3*(1-ph))),c:i%3?'#3a1468':'#8a4cff',a:1-ph,add:false});}partsL(g,ps);}}

// V13: original hand-authored pixel silhouettes and flowing energy paths.
function arcBeam(x,y,ex,ey,width,t,a,colors){
 if(a<=0||width<=0)return;const d=Math.hypot(ex-x,ey-y);if(d<1)return;
 const ux=(ex-x)/d,uy=(ey-y)/d,nx=-uy,ny=ux;
 const pt=(u,v)=>[Math.round(x+ux*d*u+nx*v),Math.round(y+uy*d*u+ny*v)];
 const profile=u=>Math.pow(Math.sin(Math.PI*u),.53)*(.78+.22*Math.sin(u*23-t*28))+.06;
 for(const [m,col,op] of [[1.65,colors[0],.34],[1,colors[0],1],[.66,colors[1],1],[.29,colors[2],1]]){
  const upper=[],lower=[];for(let j=0;j<=36;j++){const u=j/36, wob=Math.sin(u*26-t*32)*width*.09; const w=width*m*profile(u);upper.push(pt(u,w+wob));lower.push(pt(u,-w+wob));}poly(upper.concat(lower.reverse()),col,a*op);
 }
 for(let i=0;i<11;i++){const u=(t*2.7+i/11)%1, side=i%2?1:-1,v=side*width*(.8+.4*Math.sin(i*8+t*12));const q=pt(u,v),z=pt(Math.min(1,u+.035+(i%3)*.018),v*.65);line(q[0],q[1],z[0],z[1],1,colors[i%3],a*.85);}
 for(let i=0;i<4;i++){const u=(t*1.8+i/4)%1;const q=pt(u,0);c.save();c.translate(q[0],q[1]);c.rotate(Math.atan2(uy,ux));ring(0,0,Math.max(2,width*.65),1,colors[2],a*.65,1.9);c.restore();}
}
function holyColumn(x,t,begin,end,r=10){const q=t-begin;if(q<0||t>end)return;const k=seg(q,0,.16),a=1-seg(t,end-.4,end);const y=GY*k;ring(x,7,Math.min(17,5+q*28),1,G[1],a,.32);ring(x,7,Math.min(12,3+q*20),1,G[2],a,.32);arcBeam(x,0,x,y,r*(.7+.3*Math.sin(q*13)**2),t,a,[G[3],G[1],ST[0]]);if(k>.9){ring(x,GY,8+q*8,1,G[1],a,.32);ring(x,GY,5+q*5,1,G[0],a,.32);}for(let i=0;i<13;i++){const ph=(q*1.7+i/13)%1,xx=x+Math.sin(ph*8+i*2.4)*(r+5+ph*3),yy=ph*y;dia(xx,yy,1+(i%3===0),i%2?G[1]:G[0],a*Math.sin(ph*Math.PI));}}
function fallingSteel(x,y,scale,rot,a){c.save();c.translate(Math.round(x),Math.round(y));c.rotate(rot);c.scale(scale,scale);
 // point at local origin, slim forged blade, dark fuller, swept quillons, leather grip
 const shape=[[0,1],[-4,-7],[-4,-26],[-6,-29],[-10,-27],[-10,-30],[-3,-33],[-2,-41],[-4,-43],[0,-46],[4,-43],[2,-41],[3,-33],[10,-30],[10,-27],[6,-29],[4,-26],[4,-7]];
 poly(shape,OUT,a);poly([[0,0],[-3,-8],[-3,-27],[0,-30],[3,-27],[3,-8]],ST[2],a);poly([[0,0],[-3,-8],[-3,-27],[0,-29]],ST[0],a);poly([[0,-3],[0,-27],[2,-25],[2,-9]],ST[3],a);line(-1,-10,-1,-25,1,ST[1],a);poly([[-9,-29],[-4,-31],[0,-30],[4,-31],[9,-29],[9,-27],[4,-28],[0,-28],[-4,-28],[-9,-27]],G[3],a);line(-8,-29,-3,-30,1,G[1],a);line(3,-30,8,-29,1,G[1],a);R(-2,-41,4,10,BL[4],a);for(let j=0;j<4;j++)line(-2,-39+j*2,1,-40+j*2,1,BL[2],a);dia(0,-43,3,ST[3],a);dia(0,-43,1.5,G[1],a);c.restore();}
const remake=(list,name,notes,fx,P)=>{const s=list.find(v=>v.name===name);if(!s)throw Error(name);s.notes=notes;s.ref='THE LAST RAID · V13 오리지널 이펙트 시안';s.fx=fx;if(P)s.P=P;};
remake(SK,'천 개의 검',['은빛 장검과 붉은 가죽 손잡이 · 강철 날의 명암','공중의 짧은 균열에서 검이 가속 낙하하고 날 끝부터 지면에 박힘','마지막 대검 착지와 함께 돌 파편, 원형 충격파'],function(t,b,top){const hits=[.5,.7,.9,1.1,1.3,1.5,2.05];hits.forEach((h,i)=>{const big=i===6,r=rng(817+i*19),x=big?TX:TX-35+r()*69,gy=big?GY:GY-3-r()*14,lead=big?.48:.32,q=t-h,k=seg(t,h-lead,h),rot=big?0:(r()-.5)*.28,sz=big?1.65:.69;if(t<h-lead||q>.92)return;const a=1-seg(q,.53,.92),y=gy-(1-k*k)*(big?125:100);if(q<0){c=b;disc(x,gy,(big?17:7)*k,OUT,.65,.28);c=top;for(let j=0;j<3;j++)line(x+(j-1)*4,y-18*sz,x+(j-1)*6,y-48*sz-j*6,1,j===1?ST[0]:ST[3],.65*k);ring(x,9,5+5*k,1,BL[2],.6*(1-k),.3);}fallingSteel(x,y+(q>=0?3:0),sz,rot,a);if(q>=0){c=b;stepRing(x,gy,q/(big?.65:.32),big?43:12,ST[2],.3,big?3:1);for(let j=0;j<(big?8:3);j++){const an=j*2.4,rr=(big?24:8)*Math.min(1,q*9);line(x,gy,x+Math.cos(an)*rr,gy+Math.sin(an)*rr*.35,1,OUT,a);}c=top;impactStar(x,gy-2,q/.28,ST[1],ST[0],big?19:6,6);burst(x,gy,q,big?24:7,i+24,{spd:big?86:42,g:180,up:32,life:.48,cols:[ST[0],ST[2],E[2]],size:2});}});});
function ward(t,b,top,evo=false){const end=evo?3:2.4, a=seg(t,.06,.33)*(1-seg(t,end-.25,end));if(a<=0)return;const x=PX,y=PY-30,rad=(evo?32:27)*seg(t,.06,.33);c=b;ring(x,GY,rad+5,2,G[3],a,.33);ring(x,GY,rad,1,G[1],a,.33);for(let i=0;i<12;i++){const an=i*Math.PI/6+t*.3;dia(x+Math.cos(an)*rad,GY+Math.sin(an)*rad*.33,1.5,G[1],a);}c=top;
 // segmented curved ward, not a shield icon
 for(let i=0;i<9;i++){let an=-Math.PI/2+i*Math.PI/9;ring(x,y,rad,2,G[3],a*.8,1.13,an,an+.26);ring(x,y,rad+1,1,G[1],a,1.13,an,an+.22);}
 for(let i=0;i<5;i++){const an=-1.35+i*.67;const xx=x+Math.cos(an)*rad,yy=y+Math.sin(an)*rad*1.13;dia(xx,yy,2.4,G[2],a);dia(xx,yy,1,G[0],a);}
 for(let i=0;i<10;i++){const ph=(t*.8+i/10)%1,an=i*2.4+t*.6;dia(x+Math.cos(an)*(rad-3),GY-ph*62,1,G[1],a*Math.sin(ph*Math.PI));}
 const hits=evo?[.9,1.25,1.6]:[1,1.4,1.8];hits.forEach((h,i)=>{const q=t-h,yy=y+(i-1)*13,xx=x+Math.sqrt(Math.max(0,rad*rad-(yy-y)**2));if(q<0&&q>-.23){const k=seg(t,h-.23,h);const ex=xx+(1-k)*65;line(ex,yy,ex+9,yy,2,F[2]);disc(ex,yy,2,F[0]);}if(q>=0&&q<.42){const k=q/.42;ring(xx,yy,3+18*k,1,G[0],1-k,1.1);impactStar(xx,yy,k,G[1],G[0],9,6);burst(xx,yy,q,12,i+17,{spd:62,g:60,life:.38,cols:[G[0],G[1],G[2]],size:1.5,dir:0,spread:2});}});
 if(evo){for(let i=0;i<hits.filter(h=>t>=h).length;i++)dia(x-7+i*7,y-35,2,G[1],a);if(t>1.9&&t<2.3){const k=seg(t,1.9,2.3);ring(x+rad,y,15*(1-k)+2,1,G[1],a,1.2);star(x+rad,y,3+5*k,6,G[0],a,t*7);}if(t>=2.3&&t<2.95){let q=(t-2.3)/.65;arcBeam(x+rad,y,W+8,y,10,t,1-q,[G[3],G[1],G[0]]);impactStar(TX,y,q,G[1],G[0],17,8);}}}
remake(SK,'절대 방어',['별도 방패 그림 제거 · 캐릭터가 자세를 고정하고 방어','금빛 분절 결계와 발밑 룬이 펼쳐짐','적의 공격을 튕겨낼 때 결계가 국소적으로 파동'],(t,b,top)=>ward(t,b,top),t=>({pose:'idle',dx:t<.25?-Math.sin(t/.25*Math.PI)*2:0}));
remake(EV,'신의 방벽',['절대 방어의 결계 강화 · 추가 방패 그림 없음','방어 성공마다 결계 상단의 빛 결정 충전','충전 에너지가 날카로운 금빛 파동으로 반사'],(t,b,top)=>ward(t,b,top,true),t=>({pose:'idle'}));
remake(SK,'정화의 빛',['상공에 금빛 원형 성인이 열리고 빛이 집중','여러 겹의 유선형 성광과 나선형 빛 입자','발밑 성광의 파문이 퍼지고 잔광이 소멸'],function(t,b,top){c=b;holyColumn(PX,t,.06,1.4,10);c=top;for(let i=0;i<9;i++){const ph=(t*.9+i/9)%1,a=seg(t,.1,.3)*(1-seg(t,1.1,1.6));dia(PX+Math.sin(ph*8+i*2)*14,GY-65*ph,1.5,G[0],a*Math.sin(ph*Math.PI));}if(t>.2&&t<1.2)ring(PX,GY,8+(t-.2)*17,1,G[1],1-seg(t,.7,1.2),.32);},t=>({pose:'idle'}));
remake(EV,'신성 폭발',['세 개의 성광이 순차적으로 강림','십자형 별빛 폭발과 원형 파문','금빛 잔광과 파편'],function(t,b,top){[PX,(PX+TX)/2,TX].forEach((x,i)=>{c=i===0?b:top;holyColumn(x,t,.08+i*.23,1.12+i*.24,7+i*2);});c=top;const q=t-.75;if(q>=0&&q<.85){const k=q/.85;star(TX,TY,10+44*Math.sin(k*Math.PI/2),4,G[2],1-k,0,.11);star(TX,TY,8+32*k,4,G[0],1-k,0,.10);impactStar(TX,TY,k,G[1],G[0],18,8);burst(TX,TY,q,20,22,{spd:78,g:85,life:.65,cols:[G[0],G[1],G[2]],size:2});}});


function ornament(s,t,P,front,back){
 const n=s.evo?2:1, x=PX+(P.dx||0),y=PY+(P.dy||0), col={mage:['#67399a','#b779ef','#f7dfff'],swordsman:['#78263d','#cf5263','#fff0dd'],tank:['#77522c','#d2a15e','#fff0bd'],archer:['#3d6547','#9dcb75','#f5e0a4']}[s.cls];
 const hit=s.hits.find(h=>Math.abs(t-h)<0.5), phase=hit===undefined?-1:t-hit;
 const u=Math.min(1,t/.22), fade=1-Math.min(1,Math.max(0,(t-.22)/.38));
 if(t<.60){c=back; if(s.cls==='mage'){ring(x,y,15+4*u,1,col[0],fade,.30);ring(x,y,11+3*u,1,col[1],fade,.30);for(let i=0;i<8;i++){let a=i*Math.PI/4+t*2;dia(x+Math.cos(a)*19,y+Math.sin(a)*6,1.5,col[2],fade);}} else if(s.cls==='tank'){ring(x,y,11+10*u,2,col[0],fade,.28);for(let i=0;i<6;i++){let a=i*Math.PI/3;R(x+Math.cos(a)*20,y+Math.sin(a)*5,2,1,col[1],fade);}} else if(s.cls==='archer'){for(let i=0;i<5;i++){let a=i*1.25+t*4;dia(x+Math.cos(a)*17,y-20+Math.sin(a)*10,1,col[1],fade);}} else {for(let i=0;i<4;i++)line(x-18-i*2,y-12-i*5,x-7,y-15-i*5,1,col[i%2],fade);}}
 if(phase>=0&&phase<.45){c=front;const q=phase/.45; if(s.cls==='swordsman'){for(let i=0;i<6*n;i++){let a=-1.4+i*.36;let r=5+q*23;line(TX+Math.cos(a)*r,TY+Math.sin(a)*r,TX+Math.cos(a)*(r+5*(1-q)),TY+Math.sin(a)*(r+5*(1-q)),1,col[i%3],1-q);}}else if(s.cls==='tank'){c=back;ring(TX,GY,8+q*25*n,2,col[1],1-q,.32);for(let i=0;i<6*n;i++){let a=i*2.4;R(TX+Math.cos(a)*q*25,GY+Math.sin(a)*q*8,2,2,col[i%2],1-q);}}else if(s.cls==='archer'){for(let i=0;i<5*n;i++){let xx=TX-25*q-i*3;line(xx,TY+(i%3-1)*4,xx+8*(1-q),TY+(i%3-1)*4,1,col[i%3],1-q);}}else{for(let i=0;i<6*n;i++){let a=i*6.283/(6*n)+q;dia(TX+Math.cos(a)*(8+q*19),TY+Math.sin(a)*(8+q*19),1.5,col[i%3],1-q);}}}
 c=front;
}


// ===== 게임용 API =====
for (const e of EV) { e.evo = true; }
export const SKILLS = SK;
export const EVOLUTIONS = EV;
export { quantize };
// 시전 하나를 그리기 전에 위치를 맞춘다 (이펙트 좌표 = 화면 좌표 / 2)
export function setScene(o) {
  W = o.w; Hh = o.h; PX = o.px; PY = o.py; TX = o.tx; TY = o.ty; GY = o.gy; BX = o.tx + 22; BY = o.ty - 2;
  TIP = { x: PX + 15, y: PY - 23 };
}
// t초 시점을 그린다. top·back은 2D 컨텍스트 (back.top = top 필요). S(dark 등)를 돌려줌
export function drawSkill(s, t, top, back) {
  const S = { dx: 0, dy: 0, dark: 0, scope: null, behind: null };
  back.top = top;
  c = top;
  s.fx(t, back, top, S);
  if (S.behind) { c = top; S.behind(); }
  const P = Object.assign({ dx: 0, dy: 0, motionTime: t }, s.P ? s.P(t) : {});
  ornament(s, t, P, top, back);
  c = top;
  return S;
}
export function poseAt(s, t) {
  const P = Object.assign({ dx: 0, dy: 0, motionTime: t }, s.P ? s.P(t) : {});
  const hit = s.hits.find((h) => t >= Math.max(0, h - 0.32) && t < h + 0.16);
  if (hit !== undefined && !['힐·버프', '방어'].includes(s.tag)) { P.pose = 'atk'; P.motionTime = Math.max(0, t - hit + 0.32); }
  return P;
}
