(() => {
'use strict';
const $=id=>document.getElementById(id), audio=window.WorkshopAudio({volume:.85});
const storeKey='haunter.half-inch.1.'+'short';
const settingsKey='haunter.contact.options.1';
const fresh=()=>({room:3,scene:'sill',pivot:0,tries:0,felt:false,gate:false,read:[],entries:[],seen:{},news:false});
let s=fresh(), active=false, clock=0, lock=null, signal=null, modal=null, actions=[];
let previous=performance.now(), lastPaint=-1, lastCaption='', storageOK=true;
function load(k){try{return JSON.parse(localStorage.getItem(k))}catch{storageOK=false;return null}}
function put(k,v){try{localStorage.setItem(k,JSON.stringify(v))}catch{storageOK=false}}
function save(){if(active&&!lock&&s.scene!=='door')put(storeKey,s)}
function intro(){
  active=false;lock=null;signal=null;audio.clear();audio.pause();
  $('cover').hidden=false;$('world').hidden=true;
  const saved=load(storeKey);
  $('continue').hidden=!saved;
  $('begin').textContent=saved?'Start again':'Enter the workshop  →';
  $('begin').classList.toggle('bright',!saved);
}
const prefs=['volume','captions','steady','contrast','vibrate','reply'];
const val=id=>$(id).type==='checkbox'?'checked':'value';
function settings(){
  audio.setVolume(+$('volume').value/100);
  $('caption').hidden=!$('captions').checked;
  document.body.classList.toggle('emphasis',$('contrast').checked);
  put(settingsKey,Object.fromEntries(prefs.map(k=>[k,$(k)[val(k)]])));
}
$('steady').checked=matchMedia('(prefers-reduced-motion: reduce)').matches;
for(const id of prefs){
  const v=load(settingsKey)?.[id];if(v!==undefined)$(id)[val(id)]=v;
  $(id).oninput=settings;
}
settings();
function begin(state){
  s=state;active=true;clock=0;lock=null;signal=null;previous=performance.now();
  $('cover').hidden=true;$('world').hidden=false;
  audio.start();lastCaption='';$('caption').textContent='';render();draw();
}
function announce(id,side=0){
  audio.clear();
  const score=WorkshopAudio.score(id,side);
  audio.play(id,{side});
  signal={id,side,start:clock,cues:score.cues,index:0,until:0};
  fireCues();
}
function fireCues(){
  if(!signal)return;
  const p=signal;
  while(p.index<p.cues.length && clock-p.start>=p.cues[p.index].at){
    const c=p.cues[p.index++];
    lastCaption=c.caption;p.until=clock+2.6;
    $('caption').textContent=lastCaption;
    if($('vibrate').checked&&navigator.vibrate)navigator.vibrate(c.haptic);
  }
  if(clock>p.until&&lastCaption){lastCaption='';$('caption').textContent=''}
}
function note(id,words){
  if(s.entries.some(p=>p.id===id))return;
  s.entries.push({id,words});s.news=true;
}
function once(k,words,fallback=''){if(s.seen[k])return fallback;s.seen[k]=true;return words}
function say(voice='',touch=''){
  $('thought').textContent=voice;$('touch').textContent=touch;
  s.voice=voice;s.touch=touch;
}
function showButtons(){
  const returnFocus = document.activeElement === document.body || $('actions').contains(document.activeElement);
  $('actions').replaceChildren();
  if(lock){
    const cue=document.createElement('div');cue.className='listen';cue.textContent=lock.hint;
    $('actions').append(cue);return;
  }
  actions.forEach(([label,fn,id],i)=>{
    const btn=document.createElement('button'),key=document.createElement('kbd');
    key.textContent=id==='reply'?$('reply').value.toUpperCase():String(i+1);
    key.setAttribute('aria-hidden','true');
    btn.append(key,document.createTextNode(label));btn.dataset.action=id||String(i+1);
    if(i===0)btn.className='bright';
    btn.onclick=()=>{if(!lock&&!modal&&active)fn()};$('actions').append(btn);
  })
  if(returnFocus) $('actions').firstElementChild?.focus({preventScroll:true})
}
function page(title,words,clue,choices){
  $('scene').textContent=title;s.title=title;
  say(s.voice??words,s.touch??clue);actions=choices;
}
function render(){
  $('room').textContent='III   /   Half an inch';
  actions=[];
  workshop();
  $('book').classList.toggle('fresh',s.news);
  $('book').setAttribute('aria-label',s.news?'Journal updated. Open journal':'Open journal');
  showButtons();save();draw();
}
function go(scene,sound,words,clue,side){
  s.scene=scene;s.voice=words;s.touch=clue;
  if(sound)announce(sound,side);
  render()
}
function beat(seconds,hint,steps,done){
  lock={start:clock,seconds,hint,steps:[...steps],done};
  showButtons();tick(0)
}
function tick(dt){
  if(!active||modal)return;
  clock+=dt;
  fireCues();
  if(lock){
    let b=lock;const elapsed=clock-b.start;
    while(b.steps.length&&elapsed>=b.steps[0][0])b.steps.shift()[1]();
    if(elapsed+1e-7>=b.seconds){lock=null;b.done()}
  }
}
function draw(){
  if(active)window.drawTrace(s,signal?.id||'',signal?clock-signal.start:5,clock,!$('steady').checked,signal?.side||0);
}
function frame(now){
  const dt=Math.max(0,(now-previous)/1000);previous=now;
  if(active&&!modal){
    tick(dt);
    if(now-lastPaint>=1000/30){draw();lastPaint=now}
  }
  requestAnimationFrame(frame)
}
function suspend(which){
  modal=which;audio.pause();if($('vibrate').checked&&navigator.vibrate)navigator.vibrate(0);
  if(!$(which).open)$(which).showModal()
}
function dismiss(){
  if(!modal)return;
  const d=$(modal);modal=null;d.close();previous=performance.now();
  if(active){audio.resume();showButtons();save();draw()}
}
function options(){
  if(modal)return;
  $('home').hidden=!active;$('resume').textContent=active?'Resume':'Return';
  $('saveNote').textContent=storageOK?'Progress saves here between actions when browser storage is available.':'Storage unavailable. Progress lasts until you close this tab.';
  suspend('options');$('resume').focus()
}
function paper(by,title,paras,buttons,extras=[]){
  suspend('paper');$('byline').textContent=by;$('heading').textContent=title;
  $('body').replaceChildren();$('paperActions').replaceChildren();
  function button([label,fn],dst,bright){
    let b=document.createElement('button');b.textContent=label;b.onclick=fn;
    if(bright)b.className='bright';dst.append(b)
  }
  paras.forEach(words=>{const p=document.createElement('p');p.textContent=words;$('body').append(p)});
  extras.forEach(x=>button(x,$('body'),false));
  buttons.forEach((x,i)=>button(x,$('paperActions'),i===0));
  $('paper').scrollTop=0;$('heading').focus({preventScroll:true});
}
function read(id,fromBook=false,part=0){
  const p=Folio[id],chunks=[[]];
  for(const para of p.body.split('\n\n')){
    if(chunks.at(-1).join('').length+para.length>440)chunks.push([]);
    chunks.at(-1).push(para)
  }
  const done=()=>{
    const isNew=!s.read.includes(id);
    if(isNew)s.read.push(id);
    if(fromBook){journal();return}
    dismiss();
    if(id==='J01'&&isNew){
      go('bench','release','“I’d been down there since breakfast, you liar.”','He was passing me bits of toast through the hole for the string. The little handle moves now.');
    }else{announce('page');render()}
  };
  const buttons=[part===chunks.length-1?['Finish reading',done]:['Next page',()=>read(id,fromBook,part+1)]];
  if(part>0)buttons.push(['Previous page',()=>read(id,fromBook,part-1)]);
  buttons.push(['Close',fromBook?journal:dismiss]);
  paper(p.voice+'   /   '+p.when+'   /   '+(part+1)+' of '+chunks.length,p.title,chunks[part],buttons)
}
function journal(){
  if(!active)return;
  s.news=false;$('book').classList.remove('fresh');$('book').setAttribute('aria-label','Open journal');
  const extras=s.read.map(id=>[Folio[id].title,()=>paper(Folio[id].voice,Folio[id].title,[],
    [['Read again',()=>read(id,true)],['My note',()=>paper('Soniel','In the margin',[Folio[id].reply],[['Journal',journal],['Close',dismiss]])],['Journal',journal]])]);
  const text=s.entries.map(p=>p.words);
  if(!text.length)text.push('The map says Memoria. The guide calls it Black Rock.');
  paper('Soniel   /   December 1922','My journal',text,[['Return',dismiss]],extras);
}
const mm=['At the left edge.','A quarter inch from the edge.','Half an inch from the edge.','Three quarters of an inch from the edge.','The other end. One inch of play.'];
function slide(dir){
  let next=Math.max(0,Math.min(4,s.pivot+dir));
  const stop=next===s.pivot;s.pivot=next;
  go('hinge',next===2?'seat':'adjust',stop?'No farther.':next===2?'A catch under my thumb.':'The bend slides.',mm[next],dir)
}
function launch(){
  const good=s.pivot===2;const side=s.pivot<2?-1:1;
  announce(good?'success':'fail',side);
  say('The ball runs overhead.','Two levers rest against my fingers.');
  const cues=[[.46,()=>say('One click.')],[.91,()=>say('Two clicks.')]];
  if(!good){
    cues.push([1.31,()=>say('Two clicks. A wooden thump.',side<0?'It hit the left cheek.':'It hit the right cheek.')]);
    beat(2.5,'Listening',cues,()=>{
      s.tries++;
      go(s.gate?'free':'bench',null,s.tries===1?'“Oh, you’ve made it big.”':s.tries===2?'“Still hitting wood.”':'The third lever never moved.',
        'Two clicks, then wood on the '+(side<0?'left':'right')+'. The felt trough gives me back the ball.');
    });return
  }
  cues.push([1.31,()=>say('Three clicks.','A weight slips free.')],
    [1.85,()=>say('A bell at my hand.','The note travels up my arm.')],
    [5.6,()=>say('A smaller bell, through the wall.','Different metal. Farther away.')]);
  beat(9,'Listening',cues,()=>go(s.gate?'free':'reply'))
}
function reply(){
  announce('reply');say('My knuckle grazes the brass.','One clear note here.');
  beat(12,'At the bell',[
    [3.98,()=>say('“Ha!”','Nothing follows the note.')],
    [5.25,()=>say('“That meant come and play.”')],
    [8.15,()=>say('“He told them about me.”')],
    [10,()=>{announce('gate');say('“He told them about me.”','The gate takes its own weight.')}]
  ],()=>{
    s.gate=true;
    note('bell','Found the first page of Tad’s journal. It fits the tear in the book he sent me. They asked him at the Institute what we’d made at home, and he told them about our bell. I’d been under there since breakfast. He was feeding me toast through the hole for the string. Same half inch here. His bell answered. I rang back. He told them about me.');
    go('free','pencil')
  })
}
function passage(){
  if(s.entries.some(e=>e.id==='name')){
    go('end','step','The gate is still open.','The loose wheel has stopped.');
    return
  }
  go('door','wheel','A draft at the opening.','I wait for the wheel to stop.');
  beat(8,'At the opening',[
    [1.8,()=>say('','The wheel falls still.')],
    [3.2,()=>say('“Sonny.”','A voice in the distance. A catch of laughter.')],
    [5.7,()=>say('“Tad?”')],
    [7.7,()=>say('','One loose wheel turns again.')]
  ],()=>{
    note('name','I heard him say my name just after I got the bell to ring. I called back.');
    go('end','wheel')
  })
}
function workshop(){
  const travel=['Follow the rail',()=>go('drawer','drawer')];
  const test=['Release ball',launch];
  const feel=['Feel the track',()=>{s.felt=true;go('hinge','feel')}];
  const paperOne=['Read the page',()=>read('J01')];
  const drawer=['Go to the drawer',()=>go('drawer','drawer')];
  const play=['Try the mechanism',()=>go('bench','feel')];
  const back=['Back to the gate',()=>go('free','step')];
  switch(s.scene){
  case 'sill':
    page('The sill','“Find me.”','That was the whole letter. My cane barely reaches a stool. A channel rocks beneath my shoe.',[
      ['Step inside',()=>go('floor','enter')],['Tap the floor',()=>go('sill','tap','A short, dry return.','The stool is just ahead. Something rolls in the sill.')]]);break;
  case 'floor':
    page('The workshop','Wood, then brass.','The rattle swallows the sound of my shoe. A polished rail runs past the stool.',[
      travel,['Step back',()=>go('sill','leave',once('return','“We had one of those on his door.”','Brass, then wood.'),'You could tell if he’d gone in or out. Unless you wanted to know who’d gone in or out.')],
      ['Tap the stool',()=>go('floor','tap','One leg rattles against the boards.','A hand’s width past the seat, I find a rail.')]]);break;
  case 'drawer':
    page('The torn page','“He never learned to write it like this.”','It fits the first torn stub in Tad’s journal. His handwriting lifts into dots under my hand.',
      [...(s.read.includes('J01')?[s.gate?back:play]:[]),paperOne,['Rub the stitching',()=>go('drawer','feel','A perfect fit.','The broken threads meet. The edge of the paper has a soft, worn fold.')],['Step away',()=>go('floor','step')]]);break;
  case 'bench':
    page('Three levers','A steel ball sits in the cup.','My hand finds the little handle.',[test,...(s.tries?[feel]:[]),['Reach under the tray',()=>read('T01')],drawer,...(s.gate?[back]:[])]);break;
  case 'hinge':
    page('The hinged bend','The first cold joint.','A hinge turns across the track. '+mm[s.pivot],[
      ['Slide left',()=>slide(-1)],['Slide right',()=>slide(1)],test,
      ['Feel the joint',()=>go('hinge','feel',s.pivot===2?'The seam runs smooth.':'“There’s play in this joint. Where’s the stop?”',s.pivot===2?'The rails meet under my thumb.':s.pivot<2?'The live rail is to the right.':'The live rail is to the left.')],
      ['Read the carbon copy',()=>read('T01')],...(s.gate?[back]:[])]);break;
  case 'reply':
    page('The other station','The last note dies away.','My hand is under the clapper. I can ring back now.',[['Ring back by hand',reply,'reply']]);break;
  case 'free':
    page('Where the string used to be','Two little handprints under the gate.','One over the release, one keeping the track from sticking. Space for one name.',[
      ['Approach the opening',passage],['Ring this bell',()=>go('free','near','My bell.','The worn lip is warm now.')],
      ['Try the other bell',()=>go('free','far','His bell.','The smaller one, beyond the partition.')],
      ['Draw out the trough',()=>read('D01')],play,
      ['Feel for the string',()=>go('free','feel','“The first night he was gone I got up to take it apart.”','We’d cut it up years before. There I was, in my socks like Dad, looking for a piece of string to cut.')]]);break;
  case 'door':page('Beyond the gate','','',[]);break;
  case 'end':
    page('Beyond the gate','“Tad?”','The wheel turns very slowly. End of the workshop.',[
      ['Open journal',journal],
      ['Return to the bells',()=>go('free','step')],['Title screen',intro]]);break;
  }
}

$('settings').onclick=options;$('pause').onclick=options;$('resume').onclick=dismiss;
$('home').onclick=()=>{dismiss();intro()};
$('book').onclick=journal;
$('begin').onclick=()=>{
  if(load(storeKey)){
    paper('New playthrough','Start again?',['This replaces the checkpoint for this demo on this browser.'],
    [['Begin again',()=>{dismiss();begin(fresh())}],['Keep progress',dismiss]])
  }else begin(fresh())
};
$('continue').onclick=()=>begin(load(storeKey)||fresh());
for(const id of ['paper','options'])$(id).oncancel=e=>{e.preventDefault();dismiss()};
document.addEventListener('visibilitychange',()=>{if(active&&document.hidden&&!modal)options()});
document.addEventListener('keydown',e=>{
  if(e.altKey||e.ctrlKey||e.metaKey)return;
  if(e.repeat){if(['Enter',' '].includes(e.key))e.preventDefault();return}
  if(modal)return;
  let k=e.key.toLowerCase();
  if(k==='f'){if(document.fullscreenElement)document.exitFullscreen?.();else document.documentElement.requestFullscreen?.().catch(()=>{});return}
  if(!active)return;
  if(k==='escape'){e.preventDefault();options();return}
  if(k==='j'){e.preventDefault();journal();return}
  if(lock)return;
  const i=(s.scene==='reply'&&k===$('reply').value)?0:Number(k)-1;
  if(actions[i]){e.preventDefault();actions[i][1]()}
});
window.render_game_to_text=()=>JSON.stringify({
  mode:modal||(!active?'cover':lock?'listening':'play'),room:s.room,scene:s.scene,
  thought:s.voice,touch:s.touch,caption:lastCaption,remaining:lock?+(lock.seconds-clock+lock.start).toFixed(3):0,
  actions:modal?Array.from($(modal).querySelectorAll('button:not([hidden])'),b=>b.textContent):lock?[]:actions.map(([label])=>label),
  gate:s.gate,notch:s.pivot,tries:s.tries,papers:s.read,journal:s.entries.map(p=>p.id),news:s.news,

  coordinates:'Contact drawing 1260 × 510, upper left origin, +x right, +y down. Move between stations by named action.'
});
if(new URLSearchParams(location.search).has('test'))window.advanceTime=ms=>{
  for(let left=ms;left>0;left-=20)tick(Math.min(left,20)/1000);
  previous=performance.now();draw()
};
intro();requestAnimationFrame(frame)
})();
