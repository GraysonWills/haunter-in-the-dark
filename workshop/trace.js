// Contact drawings. All movement comes from the active mechanism's clock.
(() => {
  'use strict';
  const c = document.querySelector('canvas'), g = c.getContext('2d');
  const pale='#b3cfc1',jade='#70978e', gold='#edc585', ivory='#fff0bf',dark='#091615',dim='#37544e';
  const pi=Math.PI, tau=pi*2;
  let seed=27, t, motion;
  const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
  function grad(x,y,w,h,colors){
    let p=g.createLinearGradient(x,y,x+w,y+h);
    colors.forEach((k,i)=>p.addColorStop(i/(colors.length-1),k));return p;
  }
  const metal=(x,w)=>grad(x,0,w,0,['#372f20','#866738','#d5ab63','#6c5530','#413b27','#171f1a','#605135','#a5854e','#373425']);
  function path(d, ink=jade, width=1.2, fill) {
    const p=new Path2D(d);if(fill){g.fillStyle=fill;g.fill(p)}
    if(ink){g.strokeStyle=ink;g.lineWidth=width;g.stroke(p)}
  }
  function ring(x,y,r,h,col=gold,w=1.2,fill) {
    g.beginPath();g.ellipse(x,y,r,h,0,0,tau);
    if(fill){g.fillStyle=fill;g.fill()}if(col){g.lineWidth=w;g.strokeStyle=col;g.stroke()}
  }
  function line(x,y,x1,y1,col=jade,w=1){g.beginPath();g.moveTo(x,y);g.lineTo(x1,y1);g.strokeStyle=col;g.lineWidth=w;g.stroke()}
  function patch(x,y,r,color,a=.25){
    const p=g.createRadialGradient(x,y,0,x,y,r);p.addColorStop(0,color);p.addColorStop(1,color+'00');
    g.save();g.globalAlpha*=a;g.fillStyle=p;g.fillRect(x-r,y-r,r*2,r*2);g.restore()
  }
  function wave(x,y,age,rx=200,h=.55,col=gold) {
    if(age<0||age>2.5)return;
    g.save();g.setLineDash([32,7,90,17,5,10]);
    for(let i=0;i<4;i++){
      let p=(age-i*.09)/2.1;
      if(p<0||p>=1)continue;
      let r=motion?10+rx*(1-(1-p)**3):rx*.6+i*5;
      g.globalAlpha=(1-p)*.7;
      ring(x,y,r,r*h,col,i?1:2);
    }g.restore()
  }
  function ball(x,y,r) {
    const p=g.createRadialGradient(x-r*.38,y-r*.45,0,x,y,r);
    ['#fffdea','#a2b8ae','#526862','#243936','#0b1717','#1a2725','#888052'].forEach((k,i)=>p.addColorStop(i/6,k));
    ring(x,y,r,r,ivory,1.5,p);ring(x-r*.3,y-r*.45,2,2,null,0,ivory);patch(x,y,r*3,gold,.18)
  }
  function bolt(x,y,r=6){
    ring(x,y,r,r,gold,1,dark);line(x-r*.55,y+r*.55,x+r*.55,y-r*.55,gold,1.1);
  }
  function board(x,y,x1,y1,h,ink=jade) {
    g.save();g.translate(x,y);g.rotate(Math.atan2(y1-y,x1-x));
    const l=Math.hypot(y1-y,x1-x);g.fillStyle='#102320';g.fillRect(0,0,l,h);
    for(let j=0;j<h*1.9;j++){
      const a=rnd()*l,b=rnd()*h;
      line(a,b,Math.min(a+rnd()*l*.35,l),b+rnd()*2-1,ink+'52',rnd()*.8+.35)
    }
    line(0,0,l,0,ink,1.6);line(0,h,l,h,ink);line(0,0,0,h,ink);line(l,0,l,h,ink);g.restore()
  }
  function disc(x,y,r,angle){
    g.save();g.translate(x,y);g.rotate(angle);
    ring(0,0,r,r,gold,1.7,dark);ring(0,0,r-4,r-4,gold);ring(0,0,r-9,r-9,'#af9159');
    for(let i=0;i<6;i++){g.rotate(pi/3);line(0,0,0,r-9,'#ad9259',4);line(2,0,2,r-8,ivory)}
    bolt(0,0,8);g.restore();
  }
  function arch(x,y,r,depth) {
    g.save();g.translate(x,y);
    for(let i=0;i<4;i++){
      let a=r+i*10;
      path('M-'+a+' '+depth+'V0 Q-'+a+' '+(-a*.72)+' 0 '+(-a*1.2)+' Q'+a+' '+(-a*.72)+' '+a+' 0 V'+depth,i===0?pale:dim,i===1?3:1.2);
    }
    for(let j=0;j<9;j++){
      let v=j/9*depth;
      for(let sign of [-1,1])line(sign*r,v,sign*(r+30),v+3,dim)
    }g.restore();
  }
  function sill(s,a,age){
    g.save();g.globalAlpha=s.scene==='sill'?.42:.8;
    arch(640,194,153,115);
    for(let i=0;i<12;i++){line(496+26*i,165-100*Math.sin(i/11*pi),496+26*i,307,dim)}
    for(let i=-6;i<=6;i++)line(634+i*67,309,634+i*213,503,dim)
    line(93,310,1175,310,jade);
    for(let i=0;i<40;i++){
      let x=rnd()*1080+100,y=313+rnd()*180;
      line(x,y,x+(x-630)*.09,y+6+rnd()*13,'#58736b67');
    }
    g.restore();
    // Stool, just at cane range.
    for(let i of [-1,1]) {
      board(380+i*47,232,380+i*71,362,10);
      board(372+i*43,212,372+i*58,323,8,dim)
    }
    board(312,307,437,307,9);
    ring(380,226,91,24,jade,2,'#1b302a');ring(380,214,91,23,pale,2,dark);
    for(let i=0;i<16;i++)ring(380,214,5+i*5,1+i*1.2,'#73918356');
    g.save();g.globalAlpha=.52;
    for(let j=0;j<3;j++)board(862+j*138,178,862+j*138,329,17);
    board(803,143,1176,143,31);board(863,181,989,181,38);bolt(924,200);
    g.restore();
    const dir=s.scene==='sill'?-1:1;
    let u=motion?Math.max(0,Math.min(1,age/.8)):1;
    let x=630+dir*(u-.5)*572;
    board(257,410,1003,410,28);
    board(317,401,630,401,13,'#c19d71');board(630,401,943,401,13,gold);
    for(const j of [310,953])bolt(j,424,7);
    ball(x,388,12);
    wave(a==='tap'?368:x,a==='tap'?337:403,age,240,.3,pale)
  }
  function drawer(){
    g.save();g.translate(626,260);g.rotate(-.075);patch(0,0,320,gold,.17);
    board(-461,-147,447,-147,38);board(-389,-107,-455,107,27);board(398,-113,431,118,30);
    g.fillStyle='#0a1514';g.fillRect(-383,-106,762,230);
    for(let i=-355;i<390;i+=46)line(i,-106,i*1.115,120,dim);
    g.save();g.translate(30,6);g.rotate(.14);
    path('M-216 -139H141L193 -95V125H-214L-209 103L-218 72L-210 41L-217 8L-212 -16L-220 -63L-211 -85Z',gold,1.8,grad(-235,0,400,190,['#736244','#343526','#272d21']));
    path('M141 -139L137 -92L193 -95',gold,1,'#564b30');
    for(let i=0;i<19;i++){let y=i*13-123;line(-229,y,-199,y+2,pale);ring(-199,y+2,2,2,gold)}
    for(let j=0;j<6;j++)for(let i=0;i<(j===5?8:15);i++) {
      if(rnd()<.19)continue;
      for(let k=0;k<6;k++)if(rnd()<.57) {
        let x=-169+i*20+(k%2)*6,y=-101+j*32+Math.floor(k/2)*6;
        ring(x+1,y+1,2.5,2.5,null,0,dark);ring(x,y,1.9,1.9,null,0,ivory)
      }
    }
    g.restore();
    board(-453,106,451,106,79);board(-444,114,442,114,61);
    for(let i of [-1,1]){bolt(410*i,143);bolt(92*i,143,12)}
    path('M-91 146Q0 236 91 146',gold,7);path('M-91 143Q0 233 91 143',ivory,1.7);
    g.restore()
  }
  function bell(x,y,scale,age,hand){
    g.save();g.translate(x,y);g.scale(scale,scale);
    const hit=age>=0&&age<3.7, strength=hit?Math.exp(-1.6*age):0;
    let swing=motion?strength*Math.sin(age*19)*.085:0;
    patch(0,160,234,gold,.11+strength*.39);g.rotate(swing);
    ring(0,12,16,21,gold,4,dark);
    const shape='M-120 205 C-63 153 -96 64 -54 44 Q-32 31 0 31 Q32 31 54 44 C96 64 63 153 120 205 Q124 210 120 215 Q0 186 -120 215Z';
    path(shape,gold,2.1,metal(-120,240));
    g.save();g.clip(new Path2D(shape));
    for(let i=0;i<315;i++){let x=rnd()*241-121,y=rnd()*190+30;line(x,y,x+rnd()*13,y-2,rnd()>.5?'#ffe7a048':'#201d156d',1.1)}
    for(let j=0;j<67;j++){let x=rnd()*210-110;line(x,30,x*1.25,204,'#0f1b1548')}
    for(let y of [55,62,76,177,183,195,199])path('M-123 '+y+' Q0 '+(y-31)+' 123 '+y,y===183?ivory:gold,y===177?2:1);
    g.restore();ring(0,214,121,19,gold,2.5,'#191e15');ring(0,216,111,12,'#886737',1.8,dark);
    g.save();g.translate(0,208);g.rotate(-swing*8);line(0,-5,0,41,'#b09a68',8);
    ring(0,40,14,17,gold,1.8,metal(-14,28));line(0,58,0,88,jade,2);
    for(let i=-2;i<3;i++)line(0,80,i*4,95+rnd()*9,'#cfbb89');
    g.restore();g.restore();
    wave(x,y+211*scale,age,270,.61);
    if(hand){patch(x,y+254*scale,64,ivory,.25);ring(x,y+248*scale,28,28,ivory,1.2)}
  }
  function bench(s,a,age) {
    const roll=a==='fail'||a==='success', success=a==='success', hand=s.scene==='reply';
    let beat=a==='reply'?age-.22:a==='near'?age:success?age-1.85:-1;
    if(hand||a==='reply'){bell(630,46,1.27,beat,hand);return}
    board(117,367,1157,367,22);
    for(let x of [167,1108])board(x,390,x,512,37,dim);
    board(817,66,817,366,19);board(1086,64,1086,368,19);
    board(753,53,1121,53,20);bolt(807,63);bolt(1076,63);
    bell(949,78,.86,beat,false);
    const fall=success?Math.min(1,Math.max(0,(age-1.49)/.32)**2):0;
    let y=164+fall*86;
    line(725,y,725,80,gold);line(726,80,941,80,gold);disc(741,96,17,fall*4);
    board(706,y,745,y,53,gold);bolt(726,y+18);
    path('M141 166L504 232L645 258L758 279L759 290L145 181Z',jade,1.5,dark);
    line(147,166,758,278,pale,2.8);
    path('M151 125V167Q177 222 210 175L178 168L173 125Z',gold,2,metal(151,60));
    const jump=s.pivot-2, cx=549+jump*12;
    // The bend travels across a short rack. Two fixed cheeks flank it.
    patch(cx,247,130,gold,s.scene==='hinge'?.26:.09);
    board(456,213,486,221,37,'#a47c58');board(607,241,640,247,34,'#a47c58');
    path('M482 230L'+cx+' '+(240+jump*6)+'L613 254V266L'+cx+' '+(252+jump*6)+'L482 242Z',gold,2.6,'#594f31');
    line(cx,251,cx,308,gold,5);board(493,300,596,300,19);bolt(cx,308,9);
    for(let j=0;j<5;j++)line(525+j*12,327,525+j*12,334,jade,1.6);
    let x=163,b=149;
    if(roll&&age<1.36){x=163+401*age;b=148+(x-163)*.182}
    else if(roll&&age<1.92){x=674-(age-1.36)*905;b=242+(age-1.36)*167}
    if(!motion){x=163;b=149}
    for(let i=0;i<3;i++){
      const px=[347,528,688][i],py=199+(px-347)*.182,dt=roll?age-[.46,.91,1.31][i]:-1;
      const trips=i!==2||success;g.save();g.translate(px,py+10);
      if(trips&&motion&&dt>=0)g.rotate(1.04*Math.exp(-dt*5));
      line(0,-36,0,38,gold,6);line(2,-36,2,38,ivory);bolt(0,0,7);g.restore();
      if(trips)wave(px,py,dt,75,.88);
    }
    board(155,342,752,334,9,dim);ball(x,b,15);
    if(a==='fail')wave(jump<0?475:630,249,age-1.31,130,.69,'#e7b99b');
    if(a==='far'||success)wave(792,156,a==='far'?age:age-5.60,286,.93,pale);
    if(a==='seat'||a==='adjust'||a==='feel')wave(cx,289,age,150,.57)
  }
  function gate(s,a,age){
    patch(632,227,226,pale,.12);arch(630,211,149,194);
    for(let i=0;i<3;i++)board(267,402+i*18,993,402+i*18,14,dim);
    for(let i=0;i<9;i++)line(511+31*i,402,282+93*i,506,dim);
    for(let sign of [-1,1]){
      let x=630+sign*229;board(x,38,x,403,33,dim);
      line(x+sign*35,40,x+sign*35,357,jade);
      disc(x+sign*35,208,45,(motion?Math.min(age,1.85):0)*2);
      board(x-28,354,x+26,354,34);
    }
    line(477,402,782,402,gold,1.6);
    wave(630,211,age-1.77,225,.6,pale)
  }
  const grain=document.createElement('canvas');
  grain.width=c.width;grain.height=c.height;
  const fg=grain.getContext('2d');
  for(let i=0;i<67000;i++){fg.fillStyle=i%5===0?'#cceacd20':'#cceacd0a';fg.fillRect(rnd()*c.width,rnd()*c.height,1.2,1.15)}
  window.drawTrace=(s,action,age,clock,animate,side)=>{
    seed=277;t=clock;motion=animate;
    g.setTransform(4/3,0,0,4/3,0,0);g.clearRect(0,0,1260,510);g.lineJoin='round';
    patch(630,234,445,'#478176',.12);
    if(['sill','floor'].includes(s.scene))sill(s,action,age);
    else if(s.scene==='drawer')drawer();
    else if(['door','end'].includes(s.scene))gate(s,action,age);
    else bench(s,action,age);
    g.drawImage(grain,0,0,1260,510);
    seed=1002;
    for(let i=0;i<145;i++){
      let x=90+rnd()*1080,y=(rnd()*510+(motion?t*(2+rnd()*5):0))%510;
      g.fillStyle=i%3?'#94bda348':'#f5d59470';g.fillRect(x,y,rnd()*2.5,1.6)
    }
  }
})();
