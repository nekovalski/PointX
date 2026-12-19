'use strict';
const $=id=>document.getElementById(id);
const read=key=>{try{return localStorage.getItem('px-'+key)}catch{return null}};
function save(key,value){try{localStorage.setItem('px-'+key,value)}catch{}}
let english=read('language')==='en';
const tr=(ru,en)=>english?en:ru;
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
const initial=[[65,204],[175,76],[302,188],[422,63]];
let points=initial.slice(),running=!reduced,index=0,start=0;
const map=$('map'),nodes=$('nodes'),pointer=$('pointer');
function draw(){
  $('path').setAttribute('d','M'+points.join(' L'));
  $('count').value=points.length;
  nodes.innerHTML=points.map(([x,y],i)=>'<g transform="translate('+x+' '+y+')"><circle r="20"/><text y="6" text-anchor="middle">'+(i+1)+'</text></g>').join('');
  index=0;
  start=performance.now();
  move(start);
}
function move(now){
  now=Math.max(start,now);
  const elapsed=now-start;
  if(elapsed>=1150){index=(index+1)%points.length;start=now}
  const [x,y]=points[index], [nx,ny]=points[(index+1)%points.length];
  const k=reduced?0:(1-Math.cos(Math.PI*Math.max(0,now-start-510)/640))/2;
  const scale=!reduced&&now-start<350?1-.19*Math.sin(Math.PI*(now-start)/350):1;
  pointer.setAttribute('transform','translate('+(x+6+(nx-x)*k)+' '+(y+7+(ny-y)*k)+') scale('+scale+')');
  if(!nodes.children[index].classList.contains('on')){
    for(const n of nodes.children)n.classList.remove('on');
    nodes.children[index].classList.add('on');
  }
}
function frame(now){
  if(!running)return;
  move(now);
  requestAnimationFrame(frame);
}
let pausedAt=performance.now();
$('play').onclick=()=>{
  running=!running;
  if(running){start+=performance.now()-pausedAt;requestAnimationFrame(frame)}
  else pausedAt=performance.now();
  labels();
};
map.onclick=e=>{
  const p=new DOMPoint(e.clientX,e.clientY).matrixTransform(map.getScreenCTM().inverse());
  const x=Math.round(Math.min(457,Math.max(28,p.x))),y=Math.round(Math.min(252,Math.max(28,p.y)));
  if(points.some(([a,b])=>Math.hypot(a-x,b-y)<49))return;
  points.push([x,y]);draw();
  pausedAt=start;
};
$('reset').onclick=()=>{points=initial.slice();draw();pausedAt=start};
const tabs=[...document.querySelectorAll('[data-img]')];
for(const tab of tabs)tab.onclick=()=>{
  tabs.forEach(b=>b.setAttribute('aria-pressed',String(b===tab)));
  const shot=$('shot');
  shot.src='screenshots/'+tab.dataset.img+'.png';
  shot.alt='PointX · '+tab.querySelector('[lang='+document.documentElement.lang+']').textContent;
  if(!reduced)shot.animate([{opacity:.4,transform:'translateY(6px)'},{opacity:1,transform:'none'}],{duration:280});
};
let clicks=0,until=0,best=Number(read('best'))||0;
$('best').value=best;
function tick(){
  const left=Math.max(0,until-performance.now())/1000;
  $('target').querySelector('progress').value=5-left;
  if(left){
    $('hint').textContent=left.toFixed(1)+tr(' с',' s');
    setTimeout(tick,Math.min(32,Math.ceil(left*1000)));
  }else{
    until=0;
    const cps=clicks/5;
    $('score').textContent=cps+' CPS';
    best=Math.max(best,cps);
    $('best').value=best;
    save('best',best);
    labels();
  }
}
$('target').onclick=()=>{
  if(until&&performance.now()>=until)return;
  if(!until){clicks=0;until=performance.now()+5000;tick()}
  $('score').textContent=++clicks;
};
function labels(){
  document.documentElement.lang=tr('ru','en');
  document.title=tr('PointX — бесплатный автокликер для Windows','PointX — Free auto clicker for Windows');
  $('lang').textContent=tr('EN','RU');
  $('play').textContent=running?tr('Ⅱ  Пауза','Ⅱ  Pause'):tr('▶  Старт','▶  Start');
  if(!until)$('hint').textContent=clicks?tr('Ещё раз','Try again'):tr('Жми сюда','Click here');
}
$('lang').onclick=()=>{english=!english;labels();save('language',document.documentElement.lang)};
labels();draw();pausedAt=start;
if(running)requestAnimationFrame(frame);
if(!reduced&&'IntersectionObserver' in window){
  const observer=new IntersectionObserver(entries=>{
    for(const e of entries)if(e.isIntersecting){
      e.target.animate([{opacity:0,transform:'translateY(20px)'},{opacity:1,transform:'none'}],{duration:480,easing:'ease-out'});
      observer.unobserve(e.target);
    }
  });
  document.querySelectorAll('section[id]').forEach(s=>observer.observe(s));
}