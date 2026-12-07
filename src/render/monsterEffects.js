/* Stage 1 monster effects from the supplied Monster Lab V14. */
(function () {
  const TAU = 2 * Math.PI;
  const clamp = (v, min = 0, max = 1) => Math.max(min, Math.min(max, v));
  const mix = (from, to, p) => from + (to - from) * p;
  const rows = ['down', 'up', 'left', 'right'];
  const pixels = new Map();
  let samplingCanvas;
  let canSample = true;

  function deathPixels(kind, dir) {
    if (!canSample) return [];
    const key = `${kind}:${dir}`;
    if (pixels.has(key)) return pixels.get(key);
    if (!samplingCanvas) {
      samplingCanvas = document.createElement('canvas');
      samplingCanvas.width = samplingCanvas.height = 104;
    }
    const g = samplingCanvas.getContext('2d', { willReadFrequently: true });
    g.clearRect(0, 0, 104, 104);
    g.drawImage(TLR.sprites.A[`mon${kind}_walk`], 0, 104 * Math.max(0, rows.indexOf(dir)), 104, 104, 0, 0, 104, 104);
    let rgba;
    try { rgba = g.getImageData(0, 0, 104, 104).data; }
    catch (error) {
      // file:// can restrict reads of local sprite pixels.
      if (error.name !== 'SecurityError') throw error;
      canSample = false;
      return [];
    }
    const sample = [];
    for (let y = 0; y < 104; y += 3) {
      for (let x = 0; x < 104; x += 3) {
        const i = (y * 104 + x) * 4;
        if (rgba[i + 3] > 160) sample.push([x, y, `rgb(${rgba[i]},${rgba[i + 1]},${rgba[i + 2]})`]);
      }
    }
    pixels.set(key, sample);
    return sample;
  }

  const skills = [
  [0,'혈흔 삼연참','시간차를 둔 세 갈래 칼날이 붉은 참격을 뒤따른다.','slash',1.72],
  [1,'늑골 감옥','방패를 내려찍어 적을 갈비뼈로 가둔 뒤 돌진해 감옥을 부순다.','shield',2.32],
  [2,'처형의 삼시','세 화살이 서로 다른 궤도로 표적에 모인다.','arrow',1.92],
  [3,'삼혼 추적장','보주 주위를 도는 세 원혼이 차례로 표적에 떨어진다.','magic',2.15],
  [4,'쌍아 관통','창병의 돌진을 따라 두 번째 창날이 표적을 꿰뚫는다.','spear',1.9],
  [5,'연쇄 화약장','중앙 폭발에 이어 좌우 화약이 잇따라 터진다.','bomb',2.55],
  [6,'오망 혼령제','다섯 해골 인장이 사제에게 연결되고 부하가 일어난다.','ritual',3.55],
  [7,'단층 파쇄','대검이 닿은 자리부터 다섯 바위 송곳이 솟는다.','heavy',2.18],
  [8,'그림자 도륙','세 방향의 짧은 칼날이 교차 참격에 합류한다.','assassin',1.86],
  [9,'왕관포 · 영혼 수확','왕관 주위의 혼을 모아 금빛 심지의 마력포를 발사한다.','lord',2.45],
  [9,'왕의 형장 · 낙검','바닥에 찍힌 다섯 인장 위로 중앙부터 처형검이 낙하한다.','slam',2.38],
  [9,'적월 · 삼중 혈륜','날이 돋은 피의 고리가 세 차례 다른 반경으로 퍼진다.','wave',2.82]];

  function rnd(i){let x=Math.sin(i*127.1+311.7)*43758.5453;return x-Math.floor(x)}
  function px(c,x,y,color,w=1,h=w,a=1){if(a<=0)return;c.globalAlpha=clamp(a);c.fillStyle=color;c.fillRect(Math.round(x),Math.round(y),Math.max(1,Math.round(w)),Math.max(1,Math.round(h)));c.globalAlpha=1}
  function line(c,x,y,X,Y,col,w=1,a=1){let dx=X-x,dy=Y-y,n=Math.max(1,Math.ceil(Math.max(Math.abs(dx),Math.abs(dy))));for(let i=0;i<=n;i++)px(c,x+dx*i/n-w/2,y+dy*i/n-w/2,col,w,w,a)}
  function ring(c,x,y,rx,ry,col,w=1,a=1,start=0,end=TAU){if(rx<=0||ry<=0)return;let n=Math.max(10,Math.ceil((end-start)*Math.max(rx,ry)));for(let i=0;i<=n;i++){let v=mix(start,end,i/n);px(c,x+Math.cos(v)*rx,y+Math.sin(v)*ry,col,w,w,a)}}
  function disk(c,x,y,rx,ry,col,a=1){if(rx<=0||ry<=0)return;for(let dy=-Math.floor(ry);dy<=ry;dy++){let dx=Math.sqrt(Math.max(0,1-dy*dy/(ry*ry)))*rx;px(c,x-dx,y+dy,col,dx*2+1,1,a)}}

  function easePose(v){v=clamp(v);return v*v*(3-2*v)}

  function pixBurst(c,x,y,p,cols,n=40,power=50,grav=40,scale=1,seed=0){
    if(p<0||p>1.2)return;
    for(let i=0;i<n;i++){
      let a=rnd(i*7+seed)*TAU,v=(.3+rnd(i*11+seed)*.85)*power,k=p*(.72+rnd(i*17+seed)*.42);
      let px0=x+Math.cos(a)*v*k, py0=y+Math.sin(a)*v*k*.72+grav*k*k;
      let col=cols[i%cols.length], size=Math.max(1,Math.round((2+rnd(i*19+seed)*2)*scale*(1-p*.38)));
      px(c,px0,py0,col,size,size,1-p*.72)
      if(i%5===0) line(c,px0-Math.cos(a)*6,py0-Math.sin(a)*4,px0,py0,col,1,.6*(1-p));
    }
  }

  function smokePuffs(c,x,y,p){
    if(p<0||p>1)return;
    for(let i=0;i<12;i++){
      let a=(i/12)*TAU+0.3*i,rr=12+p*(10+i*3);disk(c,x+Math.cos(a)*rr,y+Math.sin(a)*rr*.55-p*10,5+p*8,4+p*7,i%3===0?'#c4afb5':i%2===0?'#7b4d5f':'#5b3446',.35*(1-p)+.08)
    }
  }

  function boom(c,x,y,p,core=['#fff4cf','#ffbf72','#ff724f'],smoke=['#7b3445','#562b3b','#c1a596']){
    if(p<0||p>=1)return;let e=clamp(p);
    for(let j=0;j<5;j++){
      let rr=8+e*(12+j*12);disk(c,x,y-12,rr*(1-j*.1),rr*(.68-j*.08),j<3?core[Math.min(j,core.length-1)]:smoke[Math.min(j-3,smoke.length-1)],(.92-j*.15)*(1-easePose((e-.4)/.6)))
    }
    ring(c,x,y,18+e*80,12+e*44,'#fff1cd',2,1-e); ring(c,x,y,12+e*54,8+e*30,'#ff7e5d',2,.95*(1-e));
    pixBurst(c,x,y-18,e,['#fff5d6','#ffc47d','#ff7c53','#8d4052','#d1c1c6'],60,94,64,1.25,91);
    smokePuffs(c,x,y,e)
  }
  function death(c, kind, dir, x, y, q, s) {
    if(q>=1)return;
    if(q>.48){const u=(q-.48)/.52;ring(c,x,y,10+16*u,4+5*u,'#cd81ff',1,Math.sin(Math.PI*u));c.save();c.globalAlpha=Math.sin(Math.PI*u)*.36;c.filter='sepia(1) saturate(5) hue-rotate(225deg)';TLR.sprites.monster(c, kind, 'idle', dir, 0, x, y-u*30, s*.65);c.restore()}
    const sample = deathPixels(kind, dir);
    boom(c,x,y,Math.min(1,q*1.08),['#fff8dc','#ffc27d','#ff6f55'],['#7d3140','#583141','#c7b8bf']);
    for(let j=0;j<sample.length;j++){
      let p=sample[j],a=rnd(j+14)*TAU,r=(7+rnd(j+97)*68)*q,up=(rnd(j+81)-.6)*18;
      let size=2+(rnd(j+77)*3|0);
      px(c,x+(p[0]-52)*s+Math.cos(a)*r,y+(p[1]-96)*s+Math.sin(a)*r*.78+q*q*30+up*q,p[2],size,size,1-q)
    }
    for(let b=0;b<18;b++){
      let a=rnd(b*21+9)*TAU,r=(16+rnd(b*17+11)*58)*q;
      let col=b%2?'#e7d8dc':'#9e8088';
      line(c,x+Math.cos(a)*r*.5,y-8+Math.sin(a)*r*.38,x+Math.cos(a)*r,y-12+Math.sin(a)*r*.55,col,2,.8*(1-q))
    }
  }
  // Scan-convert onto the sprite grid to keep narrow edges and facets crisp.
  function facet(c,points,color,alpha=1){
   if(alpha<=0)return;
   const ys=points.map(v=>v[1]);
   for(let y=Math.ceil(Math.min(...ys));y<Math.max(...ys);y++){
    const cuts=[];
    for(let i=0;i<points.length;i++){
     const a=points[i],b=points[(i+1)%points.length];
     if((a[1]<=y&&b[1]>y)||(b[1]<=y&&a[1]>y))cuts.push(a[0]+(y-a[1])*(b[0]-a[0])/(b[1]-a[1]));
    }
    cuts.sort((a,b)=>a-b);
    for(let i=0;i+1<cuts.length;i+=2){let l=Math.round(cuts[i]),r=Math.round(cuts[i+1]);if(r>l)px(c,l,y,color,r-l,1,alpha)}
   }
  }

  function vfx(c,k,p,t,x,y,tx,ty,dx,dy,scale,bodyX,bodyY){
   const targetY=ty-26,originY=y-29,window=(a,b)=>clamp((p-a)/(b-a));
   const red=['#422337','#9f4051','#e17a70','#f3d8b1'], gold=['#493441','#976542','#d6a168','#f3dcad'],violet=['#39243e','#78467d','#c07ac6','#f6cbe4'],steel=['#40323c','#836e76','#bdabb0','#ecdbcb'];
   function ribbon(path,width,colors,alpha=1){
    for(let layer=0;layer<4;layer++){
     let left=[],right=[];
     for(let n=0;n<=24;n++){
      const u=n/24,[cx,cy]=path(u),[ex,ey]=path(u+.001),len=Math.hypot(ex-cx,ey-cy)||1;
      const w=width*Math.pow(Math.max(0,Math.sin(Math.PI*u)),.72),outer=w*[1,.78,.48,.15][layer],shift=w*layer*.13;
      const nx=-(ey-cy)/len,ny=(ex-cx)/len;
      left.push([cx+nx*(outer+shift),cy+ny*(outer+shift)]);right.push([cx+nx*(shift-outer),cy+ny*(shift-outer)]);
     }
     facet(c,left.concat(right.reverse()),colors[layer],alpha)
    }
   }
   function flare(cx,cy,r,cols,rot=0){
    if(r<1)return;
    for(let layer=0;layer<3;layer++){
     let pts=[];for(let i=0;i<16;i++){const a=i*Math.PI/8+rot,len=r*(i%2?.15:i%4?.52:1)*(1-layer*.29);pts.push([cx+Math.cos(a)*len,cy+Math.sin(a)*len])}facet(c,pts,cols[layer+1])
    }
   }
   function chips(cx,cy,u,cols,n=16){
    if(u<=0||u>=1)return;
    for(let j=0;j<n;j++){
     const a=rnd(29+j)*TAU,spread=(16+52*rnd(j+91))*u,xx=cx+Math.cos(a)*spread,yy=cy+Math.sin(a)*spread*.64-17*u+22*u*u;
     const len=(4+rnd(j+54)*6)*(1-u);ribbon(v=>[xx+Math.cos(a)*len*v,yy+Math.sin(a)*len*v],1.5,cols,1-u)
    }
   }
   // Small palette-indexed emblems share the sprite's native pixel grid.
   function stamp(rows,cx,cy,cols,alpha=1,unit=1,flip=1){
    rows.forEach((row,j)=>{for(let i=0;i<row.length;i++){const n=Number(row[i]);if(n)px(c,cx+(i-(row.length>>1))*unit*flip,cy+(j-(rows.length>>1))*unit,cols[n-1],unit,unit,alpha)}})
   }
   const fleck=['00110','01231','12310','11000'];
   const ember=['0000001000000','0000012100100','0010013201200','0121133223100','0122334432110','1233444343321','1234333332321','1223322323221','0122223222210','0011222211100','0000111100000'];
   const cinder=['00001100000','00112210000','01233221100','12343223210','12332232221','01222212210','00112122100','00001110000'];
   const skull=['001111100','012333210','123443321','123333321','121131121','012313210','001232100','001010100'];
   const soul=['000001000','000012000','001012100','001223100','012333210','123434321','012333210','001221100','000110000'];
   const crown=['100010001','210232012','123343321','012222210','013434310','001111100'];
   const gripX=bodyX+dx*11*scale,gripY=bodyY-48*scale+dy*8*scale;
   const launchHeight={arrow:48,spear:45,magic:79,lord:71}[k]||40;
   const launchOffset={arrow:35,spear:26,magic:16,lord:25}[k]||10;
   const launchX=bodyX+dx*launchOffset*scale,launchY=bodyY-launchHeight*scale+dy*14*scale;
   const point=(along,across)=>[gripX+dx*along-dy*across,gripY+dy*along+dx*across];
   const dest=(u,v)=>[mix(launchX,tx,u)-dy*v,mix(launchY,targetY,u)+dx*v];
   if(['slash','heavy','assassin'].includes(k)){
    const heavy=k==='heavy',shadow=k==='assassin',cols=heavy?steel:shadow?violet:red;
    const strokes=shadow?3:heavy?1:2;
    for(let j=0;j<strokes;j++){
     const u=window(.27+j*.125,.71+j*.125);if(!u||u===1)continue;
     const e=easePose(u),reach=heavy?67:shadow?41:51;
     const path=v=>{let a=-1.8+3.1*e-(1-v)*2.15+j*.25,ax=Math.cos(a)*reach,ay=Math.sin(a)*reach*.72*(j%2?-1:1);return shadow?[tx+ax*dx-ay*dy,targetY+ax*dy+ay*dx]:point(ax,ay)};
     const opacity=Math.min(1,(1-u)*5);
     // Separate tapered tufts give the leading edge a cut-steel face and a torn wake.
     for(let band=0;band<3;band++){
      const start=[.03,.21,.47][band],end=[.97,.84,.74][band];
      const width=(heavy?10:7)*Math.sin(Math.PI*u)**.55*[1,.42,.23][band];
      const strip=v=>{const pos=start+(end-start)*v,[cx,cy]=path(pos),[nx,ny]=path(pos+.002),len=Math.hypot(nx-cx,ny-cy)||1;
       const offset=band*(heavy?6:4)*(1-v)+Math.floor(v*7)%2;
       return [cx-(ny-cy)/len*offset,cy+(nx-cx)/len*offset]};
      ribbon(strip,width,cols,opacity);
      for(const knot of [.32,.58,.76]){const [cx,cy]=strip(knot);px(c,cx,cy,cols[band?1:3],band?2:3,1,opacity)}
     }
     for(let splinter=0;splinter<4;splinter++){
      const [cx,cy]=path(.09+splinter*.13),drift=u*(4+splinter*2);
      stamp(fleck,cx-dx*drift,cy-dy*drift+splinter*2,cols,opacity*(1-u))
     }
    }
    flare(tx,targetY,Math.sin(Math.PI*window(.47,.71))*(heavy?30:21),cols,.28);chips(tx,targetY,window(.48,.91),cols);return
   }
   if(k==='shield'){
    let u=window(.1,.72),a=Math.sin(Math.PI*u),[cx,cy]=point(25+9*u,0);
    const outline=[[-13,-17],[-6,-18],[0,-23],[7,-18],[14,-16],[13,3],[9,13],[0,23],[-10,13],[-14,2]];
    for(const [m,col] of [[1,'#67465a'],[.92,'#ffc579'],[.77,'#423654'],[.62,'#826250']])facet(c,outline.map(([a,b])=>[cx+a*m,cy+b*m]),col,a);
    for(const side of [-1,1]){
     for(const [ox,oy] of [[9,-12],[10,0],[6,9]]){px(c,cx+side*ox,cy+oy,gold[0],3,3,a);px(c,cx+side*ox,cy+oy,gold[3],1,1,a)}
     for(let row=0;row<3;row++)line(c,cx+side*4,cy-12+row*4,cx+side*7,cy-14+row*4,gold[1],1,a)
    }
    stamp(skull,cx,cy,[gold[0],gold[1],gold[2],gold[3]],a);for(const side of [-1,1]){line(c,cx+side*4,cy+7,cx,cy+13,gold[2],1,a);px(c,cx+side*9,cy-10,gold[3],2,1,a)}flare(tx,targetY,32*Math.sin(Math.PI*window(.43,.68)),gold,.25);chips(tx,targetY,window(.44,.88),gold);return
   }
   if(['arrow','spear','magic','lord'].includes(k)){
    const magic=k==='magic'||k==='lord',boss=k==='lord',cols=magic?violet:gold;
    const u=easePose(window(.29,.64)),a=Math.sin(Math.PI*window(.24,.88));
    if(a>0){
     const head=u,tail=boss?0:Math.max(0,head-(magic?.55:.72));
     ribbon(v=>dest(mix(tail,head,v),magic?Math.sin(v*11-t*10)*4:0),(boss?13:magic?6:k==='spear'?5:3)*a,cols);
     if(magic){for(let j=0;j<2;j++)ribbon(v=>dest(mix(tail,head,v),Math.sin(v*10-t*9+j*Math.PI)*Math.sin(Math.PI*v)*(boss?16:9)),2*a,cols)}
     if(magic){
      const [xx,yy]=dest(head,0);stamp(boss?crown:soul,xx,yy-1,cols,a,boss?2:1);for(let n=1;n<=4;n++){const [hx,hy]=dest(Math.max(tail,head-.09*n),Math.sin(t*7+n)*4);stamp(fleck,hx,hy,cols,a*(1-n*.14),1,n%2?1:-1)};
      for(let n=0;n<3;n++){const f=n/3+t*1.5,rx=Math.cos(f*TAU)*7,ry=Math.sin(f*TAU)*3;px(c,xx+rx,yy+ry,cols[n+1],2,1,a)}
     }else{
      const [xx,yy]=dest(head,0),pt=(l,w)=>[xx+dx*l-dy*w,yy+dy*l+dx*w],spear=k==='spear';
      line(c,...pt(-20,0),...pt(1,0),cols[0],3,a);line(c,...pt(-20,-1),...pt(1,-1),cols[2],1,a);
      facet(c,[[12,0],[-4,-4],[-1,0],[-4,4]].map(([l,w])=>pt(l,w)),steel[0],a);
      facet(c,[[10,0],[-3,-3],[0,0]].map(([l,w])=>pt(l,w)),steel[3],a);
      facet(c,[[9,0],[0,0],[-3,3]].map(([l,w])=>pt(l,w)),steel[1],a);
      for(let j=0;j<3;j++)line(c,...pt(spear?-5-j*2:-16-j,-1),...pt(spear?-5-j*2:-20-j,spear?2:-4),spear?gold[1]:red[2],1,a)
     }
    }
    flare(tx,targetY,(boss?38:23)*Math.sin(Math.PI*window(.59,.8)),cols,.12);chips(tx,targetY,window(.61,.97),cols);return
   }
   if(k==='bomb'){
    let u=window(.69,1);if(!u||u>=1)return;
    for(let j=0;j<11;j++){
     const a=j*2.4,r=(12+22*rnd(j+71))*Math.sqrt(u),cx=tx+Math.cos(a)*r,cy=ty-11+Math.sin(a)*r*.58-u*22;
     const cool=u>.51+j*.017,unit=j%3===0?2:1;
     const cols=cool?['#3b2d3a','#60404a','#8f5851','#b77a62']:['#563141','#a54a43','#e78850','#ffe0a1'];
     stamp(cool?cinder:ember,cx,cy,cols,Math.min(1,u*12,(1-u)*5),unit,j%2?1:-1);
    }
    for(let j=0;j<7;j++){const ang=j*2.4,r=(21+4*j)*u,cx=tx+Math.cos(ang)*r,cy=ty-12+Math.sin(ang)*r*.6-26*u+28*u*u;
     facet(c,[[cx-2,cy-2],[cx+3,cy-1],[cx+1,cy+3],[cx-2,cy+1]],steel[0],1-u);line(c,cx-2,cy-2,cx+2,cy-1,steel[2],1,1-u)}
    flare(tx,ty-16,42*(1-u)**2,gold,.2);chips(tx,ty-18,u,gold,32);return
   }
   if(k==='ritual'){
    const u=window(.06,.95),a=Math.sin(Math.PI*u);
    for(let j=0;j<6;j++){
     const angle=t*.9+j*TAU/6,cx=x+Math.cos(angle)*39,cy=y+Math.sin(angle)*15;
     const h=(19+7*Math.sin(t*4+j))*a;stamp(j%2?skull:crown,cx,cy-h-3,j%2?violet:gold,a);
     ribbon(v=>[cx,cy-h*v],3*a,violet);flare(cx,cy-h,4*a,gold,.1);
     line(c,cx,cy,x+Math.cos(angle+TAU/3)*39,y+Math.sin(angle+TAU/3)*15,'#ae70d9',1,a)
    }return
   }
   const wave=k==='wave',u=window(.49,.98);if(!u||u===1)return;
   const cx=wave?x:tx,cy=wave?y:ty;
   for(let j=0;j<12;j++){
    const a=j*TAU/12,r=(wave?66:42)*Math.sqrt(u),bx=cx+Math.cos(a)*r,by=cy+Math.sin(a)*r*.47,h=(12+21*rnd(j+37))*Math.sin(Math.PI*u),tip=[bx+Math.cos(a)*h*.52,by-h],w=3+h*.13;
    const rootX=cx+Math.cos(a)*r*.36,rootY=cy+Math.sin(a)*r*.17;
    line(c,rootX,rootY,bx-w*.7,by+1,wave?red[0]:steel[0],2,1-u);line(c,bx-w*.7,by+1,bx,by,wave?red[2]:gold[2],1,1-u);
    facet(c,[[bx-w,by],tip,[bx+w,by],[bx+1,by+2]],wave?red[0]:steel[0]);facet(c,[[bx-w+1,by-1],tip,[bx,by]],wave?red[2]:gold[2]);facet(c,[tip,[bx+w-1,by],[bx+1,by]],wave?red[1]:steel[1]);
   }
   chips(cx,cy,u,wave?red:gold)
  }

  const masterFx=(()=>{let c;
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
      const r = d[i], gg = d[i + 1], b = d[i + 2];const c=PALETTE[nearest(r|0,gg|0,b|0)];d[i]=c[0];d[i+1]=c[1];d[i+2]=c[2];d[i+3]=255;}
    g.putImageData(im,0,0);}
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
  function arrowPx(x,y,ang,col=E[1],head=ST[0],fl=G[2],len=12){c.save();c.translate(Math.round(x),Math.round(y));c.rotate(ang);c.fillStyle=OUT;c.fillRect(-len,-1,len+2,3);c.fillStyle=col;c.fillRect(-len+1,0,len,1);c.fillStyle=head;poly([[4,0],[0,-2],[0,2]],head);c.fillStyle=fl;c.fillRect(-len,-2,3,1);c.fillRect(-len,2,3,1);c.restore();}
  function bigBoom(x,y,k,cols,R0=20,seed=1){if(k<0)return;if(k<0.06){disc(x,y,R0*1.3,'#ffffff');return;}impactStar(x,y,k/0.4,cols[1],cols[0],R0,8);stepRing(x,y,k/0.5,R0*3,cols[2],0.6,4);stepRing(x,y,(k-0.08)/0.6,R0*4,cols[3],0.4,2);
    burst(x,y,k,22,seed,{spd:R0*7,g:200,up:30,life:0.9,cols:cols.slice(0,4),size:3});smoke(x,y-4,k-0.1,8,seed+3,{rise:R0*1.4,r0:R0*0.25,r1:R0*0.55,life:1.2,cols:SMK,spread:R0*0.6});}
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

  function legion(k,p,t,x,y,tx,ty,ox,oy,dx,dy){
   const pulse=(lo,hi)=>Math.sin(Math.PI*seg(p,lo,hi)), active=(lo,hi)=>p>lo&&p<hi;
   const mask=['00011111000','00123333210','01234443321','12333333321','12211211221','01211311210','00123232100','00021212000'];
   const crown=['10000100001','21001210012','12102320121','01233433210','01222222210','00134343100','00011111000'];
   function icon(rows,cx,cy,sz,cols,a){rows.forEach((row,j)=>{for(let i=0;i<row.length;i++){let n=Number(row[i]);if(n)R(cx+(i-row.length/2)*sz,cy+(j-rows.length/2)*sz,sz,sz,cols[n-1],a)}})}
   function lance(cx,cy,angle,len,w,cols,a){const pt=(u,v)=>[cx+Math.cos(angle)*u-Math.sin(angle)*v,cy+Math.sin(angle)*u+Math.cos(angle)*v];poly([pt(-len*.33,0),pt(0,-w),pt(len,0),pt(0,w)],cols[3],a);poly([pt(-len*.19,0),pt(0,-w*.68),pt(len*.88,0)],cols[1],a);line(...pt(0,0),...pt(len*.72,0),1,cols[0],a)}
   const headY=ty-27,ang=Math.atan2(dy,dx),bone=[OUT,E[2],E[0],G[0]],royal=[OUT,D[3],G[2],G[0]];
   if(k==='lord'){
    const a=pulse(.02,.91),gateX=ox,gateY=oy-4;
    ring(gateX,gateY,11+14*a,2,D[2],a,1.15);icon(crown,gateX,gateY-15,2,royal,a);
    for(let j=0;j<3;j++){let q=seg(p,.12+j*.045,.53+j*.035),an=j*Math.PI*2/3+t*2,r=(1-q)*32+7,cx=gateX+Math.cos(an)*r,cy=gateY+Math.sin(an)*r*.64;icon(mask,cx,cy,1,bone,a*(1-q));}
    if(active(.44,.86)){const u=seg(p,.44,.57),w=pulse(.44,.86),ex=gateX+(tx-gateX)*u,ey=gateY+(headY-gateY)*u;arcBeam(gateX,gateY,ex,ey,12*w,t,.95,[D[3],D[1],G[0]]);jag(gateX,gateY,ex,ey,Math.floor(t*13),6,1,G[1],w)}
    if(p>.71)bigBoom(tx,headY,(p-.71)*3.2,[G[0],D[0],D[1],D[3]],19,97);return
   }
   if(k==='slam'){
    for(let j=-2;j<=2;j++){const u=seg(p,.32+Math.abs(j)*.085,.55+Math.abs(j)*.085),cx=tx+j*19,cy=ty-Math.sin(j)*6;
     const a=pulse(.08,.93);ring(cx,cy,8,1,BL[1],a,.38);if(!u)continue;
     const top=cy-77*(1-u)-20;lance(cx,top,Math.PI/2,23,5,ST,a);line(cx,top-20,cx,top-4,3,E[1],a);line(cx-6,top-4,cx+6,top-4,3,G[2],a);
     burst(cx,cy,(p-.55-Math.abs(j)*.085)*2.7,10,j+55,{cols:E,up:24,spd:42,life:.45});
    }return
   }
   if(k==='wave'){
    for(let n=0;n<3;n++){const u=seg(p,.27+n*.16,.65+n*.16);if(u<=0||u>=1)continue;
     const r=12+u*77;ring(x,y,r,3*(1-u)+1,BL[2],1-u*.7,.49);for(let j=0;j<12;j++){const a=j*Math.PI/6+n*.23,cx=x+Math.cos(a)*r,cy=y+Math.sin(a)*r*.49;lance(cx,cy,a-.7,9,3,BL,1-u)}}return
   }
   if(k==='magic'){
    for(let j=0;j<3;j++){const u=seg(p,.30+j*.085,.62+j*.085),a=pulse(.05+j*.035,.76+j*.08),theta=t*2.1+j*Math.PI*2/3;
     const sx=ox+Math.cos(theta)*20,sy=oy+Math.sin(theta)*11,cx=sx+(tx-sx)*u,cy=sy+(headY-sy)*u-Math.sin(u*Math.PI)*(13+j*3);
     if(a>.01){for(let n=1;n<=3;n++)disc(cx-dx*n*3,cy+n,4-n*.7,D[2+n%2],a);icon(mask,cx,cy,1,[D[4],D[2],D[0],G[0]],a)}
     impactStar(tx,headY,(p-.62-j*.085)*8,D[1],D[0],12,4);
    }return
   }
   if(k==='shield'){
    for(let j=-1;j<=1;j++){const u=seg(p,.33+Math.abs(j)*.045,.57+Math.abs(j)*.045),a=pulse(.03,.78),cx=ox+dx*u*27+j*(dx?4:16),cy=oy+dy*u*18+j*(dx?12:3);
     c.save();c.translate(cx,cy);c.rotate(j*.23);poly([[-9,-13],[0,-16],[9,-13],[9,1],[5,10],[0,16],[-5,10],[-9,1]],G[2],a);poly([[-7,-11],[0,-13],[7,-11],[7,1],[0,12],[-7,1]],ST[4],a);icon(mask,0,-2,1,bone,a);c.restore()}
    for(let j=0;j<3;j++)stepRing(tx,ty,(p-.46-j*.09)*4,18+j*9,j%2?ST[2]:G[2],.5,3);return
   }
   if(k==='arrow'||k==='spear'||k==='assassin'||k==='slash'){
    for(let j=0;j<(k==='spear'?2:3);j++){const u=seg(p,.28+j*.095,.53+j*.095);if(!u||u===1)continue;
     const bend=Math.sin(Math.PI*u)*(j-1)*16,cx=x+(tx-x)*u-dy*bend,cy=y-33+(headY-y+33)*u+dx*bend;
     if(k==='arrow')arrowPx(cx,cy,ang+(1-u)*(j-1)*.4,E[1],ST[0],BL[1],16);
     else lance(cx,cy,k==='assassin'?ang+(j%2?-.65:.65):ang,k==='spear'?24:14,3,k==='assassin'?D:k==='slash'?BL:G,Math.sin(Math.PI*u))
    }return
   }
   if(k==='bomb'){for(let j=-1;j<=1;j++)if(p>.69+Math.abs(j)*.09)bigBoom(tx+j*22,ty-7+j*3,(p-.69-Math.abs(j)*.09)*3.6,F,j?10:16,32+j);return}
   if(k==='heavy'){for(let j=0;j<5;j++){let age=(p-.40-j*.065)*3.4,cx=x+dx*(18+j*12),cy=y+dy*(18+j*12)*.65;
    if(age>0&&age<1){lance(cx,cy-1,-Math.PI/2+dx*.35,24*Math.sin(Math.PI*age),5,E,1-age*.5);burst(cx,cy,age,6,48+j,{cols:E,up:27,spd:43,life:.45})}}return}
   if(k==='ritual'){const a=pulse(.13,.91);for(let j=0;j<5;j++){let an=j*Math.PI*2/5,cx=x+Math.cos(an)*40,cy=y+Math.sin(an)*17;line(cx,cy,x,y-37,1,D[2],a*.8);icon(mask,cx,cy-12-8*a,1,bone,a)}icon(crown,x,y-46,1,royal,a)}
  }

  function bonePrison(p,x,y,tx,ty,dx,dy){
   const between=(a,b)=>seg(p,a,b),breakAt=.70,shatter=between(breakAt,.98);
   const strikeX=x+dx*17,strikeY=y+dy*10;
   if(p<.39){
    const u=between(.12,.37),fade=Math.sin(Math.PI*between(.09,.40));
    for(let j=-1;j<=1;j++){const pts=[];for(let n=0;n<=9;n++){const q=n/9*u;pts.push([strikeX+(tx-strikeX)*q-dy*j*q*12+Math.sin(n*2)*2, strikeY+(ty-strikeY)*q+dx*j*q*8+Math.cos(n*2)*2])}
     for(let n=1;n<pts.length;n++){line(...pts[n-1],...pts[n],3,OUT,fade);line(...pts[n-1],...pts[n],1,BL[1],fade)}}
    impactStar(strikeX,strikeY,(p-.12)/.12,G[2],E[0],7,4)
   }
   if(p>=breakAt){const age=(p-breakAt)*2.2;impactStar(tx,ty-20,age/.24,G[1],ST[0],17,6);burst(tx,ty-19,age,32,112,{spd:72,g:164,up:22,life:.58,cols:[ST[0],E[0],E[1],E[3]],size:3,shape:'dia'});smoke(tx,ty,age-.035,7,64,{rise:12,life:.52,spread:19,cols:SMK})}
  }

  function ribSurface(p,tx,ty,dx,dy){const between=(a,b)=>seg(p,a,b),shatter=between(.70,.98);
   // Hand-shaped horizontal pixel runs, from the curved lip to the double-lobed root.
   const spans=[[1,4],[0,7],[2,10],[5,12],[7,14],[9,15],[10,16],[11,17],[12,18],[13,18],[13,19],[14,19],[14,19],[14,20],[14,20],[14,20],[14,20],[13,19],[13,19],[12,18],[12,18],[11,17],[10,17],[10,16],[9,16],[8,15],[8,15],[7,15],[6,15],[5,16],[4,16],[3,16],[3,16],[4,15],[5,10]];
   for(const j of [5,6,4,7,3,0,2,1]){
    const a=j*Math.PI/4-.35,ux=Math.cos(a),uy=Math.sin(a),u=ease(between(.23+j%3*.023,.48+j%3*.023));
    if(!u||shatter>=1)continue;
    const side=ux<0?-1:1,front=uy>0,by=ty+uy*11;
    const bx=tx+ux*24, tall=(front?.88:1.08)+(j%3)*.035;
    const alpha=1-shatter*shatter,cols=front?['#211515','#443230','#705c55','#94766e','#b38e84','#dec1b0','#fcfaee']:['#211515','#443230','#594744','#705c55','#94766e','#a38f87','#dec1b0'];
    for(let row=0;row<spans.length;row++){
     const [lo,hi]=spans[row],section=row<11?2:row<24?1:0;
     const fy=by+(row-spans.length*u)*tall;
     if(fy>by)continue;
     const push=shatter*(16+5*section+j%3*3);
     const py=Math.round(fy+uy*push*.5-13*shatter+24*shatter*shatter-section*shatter*3);
     for(let col=lo;col<=hi;col++){
      const across=side>0?(col-lo)/(hi-lo):(hi-col)/(hi-lo);
      let shade=across<.16?2:across<.38?5:across<.57?4:across<.79?3:2;
      if(row>25&&across>.46)shade--;
      if(row===0||row===34||col===lo||col===hi)shade=across<.5?1:0;
      if(((row>=4&&row<=7)||(row>=15&&row<=17)||(row>=27&&row<=29))&&across>.23&&across<.38)shade=6;
      if((row===10&&col===lo+3)||(row===11&&col===lo+4)||(row===29&&col>=lo+5&&col<=lo+7))shade=2;
      const px=Math.round(bx+side*((col-9)*(.72+.28*Math.abs(ux))+push)+dx*shatter*6);
      R(px,py,1,Math.ceil(tall),cols[shade],alpha)
     }
    }
   }
  }
  const layers=new WeakMap();
  return function paint(ctx,sk,t,x,y,tx,ty,dx,dy,scale,xx,yy,basic){
   const [i, , , k, dur] = sk, p = cl(t / dur), ang = Math.atan2(dy, dx);
   let cv=layers.get(ctx);
   if(!cv){cv=document.createElement('canvas');layers.set(ctx,cv)}
   // Quantize only the cast area, leaving the game canvas and its other art intact.
   const padding = 160;
   const left = Math.floor(Math.min(x, tx, xx)) - padding;
   const top = Math.floor(Math.min(y, ty, yy)) - padding;
   const width = Math.ceil((Math.max(x, tx, xx) + padding - left) / 32) * 32;
   const height = Math.ceil((Math.max(y, ty, yy) + padding - top) / 32) * 32;
   if (cv.width !== width || cv.height !== height) { cv.width = width; cv.height = height; }
   c = cv.getContext('2d', { willReadFrequently: true });
   c.resetTransform();
   c.clearRect(0, 0, width, height);
   c.translate(-left, -top);
   const physical=['slash','spear','arrow','heavy','shield','assassin','slam'].includes(k);
   const palette=k==='bomb'?F:k==='shield'||k==='spear'?G:k==='arrow'||k==='heavy'?ST:k==='slash'||k==='wave'?BL:k==='slam'?E:D;
   const ox=xx+dx*(k==='arrow'?34:21)*scale, oy=yy-(physical?46:65)*scale+dy*9,hy=ty-(k==='wave'||k==='slam'||k==='bomb'?3:26);
   const hit=basic?.58:({bomb:.69,magic:.62,lord:.62,ritual:.40,wave:.50,slam:.50,arrow:.62,spear:.55,assassin:.48}[k]??.47);
   const age=(p-hit)*dur,amp=basic?.58:1;
   if(!basic&&k==="shield"){const effectLayer=c;c=ctx;ribSurface(p,tx,ty,dx,dy);c=effectLayer;bonePrison(p,x,y,tx,ty,dx,dy);quantize(cv);ctx.drawImage(cv, left, top);return}
   if(!basic)vfx(c,k,p,t,x,y,tx,ty,dx,dy,scale,xx,yy);
   if(basic){
    const z=seg(p,.29,hit);
    if(p>=.29&&p<hit){
     const ax=ox+(tx-ox)*z,ay=oy+(hy-oy)*z;
     if(k==='arrow')arrowPx(ax,ay,Math.atan2(hy-oy,tx-ox));
     else if(!physical||k==='bomb'){for(let n=3;n>=0;n--){const u=Math.max(0,z-n*.075);disc(ox+(tx-ox)*u,oy+(hy-oy)*u,Math.max(1,4-n),palette[Math.min(4,n+1)])}twinkle(ax,ay,2,palette[0])}
     else {const tail=[],edge=[];for(let n=0;n<=16;n++){const u=n/16,a=ang-1.9+3*z-1.1*(1-u),r=24+11*z,w=5*Math.sin(Math.PI*u);edge.push([ox+Math.cos(a)*r,oy+Math.sin(a)*r*.8]);tail.push([ox+Math.cos(a)*(r-w),oy+Math.sin(a)*(r-w)*.8])}poly(edge.concat(tail.reverse()),palette[1]);}
    }
   }else if(k==='lord'&&p>.36&&p<.79){
    const u=seg(p,.36,.62),a=Math.sin(Math.PI*seg(p,.36,.79));arcBeam(ox,oy,ox+(tx-ox)*u,oy+(hy-oy)*u,6*a,t,a,[D[3],D[1],D[0]])
   }
   if(age>=0){
    if(k==='bomb'&&!basic)bigBoom(tx,hy-9,age,F,16,27);
    else if(!basic&&k==='ritual'){
     for(let j=0;j<5;j++){const theta=j*Math.PI*2/5,rx=x+Math.cos(theta)*40,ry=y+Math.sin(theta)*16;
      burst(rx,ry,age-j*.055,9,44+j,{spd:24,g:12,up:40,life:.74,cols:[G[0],D[0],D[1],D[3]],shape:'tw',size:2});}
    }else{
     impactStar(tx,hy,age/(basic?.18:.27),palette[1],palette[0],(physical?13:16)*amp,k==='spear'?4:8);
     if(!basic)stepRing(tx,hy,age/.38,k==='wave'?68:k==='shield'?33:23,palette[2],k==='shield'?.85:.48,3);
     burst(tx,hy,age,basic?8:physical?19:26,91+i,{spd:(physical?84:67)*amp,g:physical?150:70,up:14,life:basic?.34:.61,cols:palette,size:basic?2:3,shape:k==='arrow'||k==='spear'?'dia':physical?'sq':'tw',dir:ang,spread:physical?3.7:Math.PI*2});
     if(!basic&&['heavy','slam','wave'].includes(k))smoke(tx,ty,age-.05,6,83,{rise:16,r0:2,r1:5,life:.62,spread:13,cols:SMK});
    }
   }
   if(!basic)legion(k,p,t,x,y,tx,ty,ox,oy,dx,dy);
   quantize(cv);ctx.drawImage(cv, left, top);
  }
  })();

  const byName = new Map(skills.map(skill => [skill[1], skill]));

  function cast(event, stillActive) {
    const skill = event.basic ? skills[event.kind - 1] : byName.get(event.effect || event.name);
    if (!skill) return;
    const { x, y, targetX, targetY, basic } = event;
    const direction = Math.atan2(targetY - y, targetX - x);
    const scale = TLR.DATA.MONSTERS[event.kind].scale;
    TLR.fx.add(event.duration ?? skill[4], (g, progress) => {
      if (!stillActive()) return;
      g.save();
      masterFx(g, skill, progress * skill[4], x, y, targetX, targetY,
        Math.cos(direction), Math.sin(direction), scale, x, y, basic);
      g.restore();
    });
  }

  TLR.monsterEffects = { cast, death, duration: (sk, basic) => basic ? 1 : skills[sk]?.[4] };
})();
