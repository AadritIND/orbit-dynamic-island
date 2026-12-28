const $ = selector => document.querySelector(selector);
const motion = matchMedia('(prefers-reduced-motion: reduce)');
const island = $('.island');
const hero = $('.hero');
const menu = $('.menu');
const theme = $('.theme');
const dialog = $('dialog');
const viewer = $('.viewer');

function toggleMenu(open) {
  menu.setAttribute('aria-expanded', String(open));
  $('nav').classList.toggle('open', open);
}
menu.onclick = () => toggleMenu(!$('.open'));
document.addEventListener('click', event => {
  if (!menu.contains(event.target)) toggleMenu(false);
});
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && $('nav.open')) {
    toggleMenu(false);
    menu.focus();
  }
});
theme.onclick = () => {
  const night = document.documentElement.classList.toggle('night');
  theme.setAttribute('aria-pressed', String(night));
};

function updateClock() {
  $('time').textContent = new Date().toLocaleTimeString('en-GB', {hour:'2-digit', minute:'2-digit'});
}
updateClock();
setInterval(updateClock, 5000);
hero.addEventListener('pointermove', event => {
  if (motion.matches || event.pointerType === 'touch') return;
  const rect = island.getBoundingClientRect();
  const x = event.clientX - rect.x - rect.width/2;
  const y = event.clientY - rect.y - rect.height/2;
  const distance = Math.max(90, Math.hypot(x,y));
  island.style.setProperty('--x', x/distance*39 + '%');
  island.style.setProperty('--y', y/distance*25 + '%');
});
hero.addEventListener('pointerleave', () => {
  island.style.removeProperty('--x');
  island.style.removeProperty('--y');
});
island.onclick = () => {
  const show = island.getAttribute('aria-pressed') !== 'true';
  island.setAttribute('aria-pressed', String(show));
  if (motion.matches) return;
  island.classList.remove('wink');
  const rect = island.getBoundingClientRect();
  island.classList.add('wink');
  for (let i=0; i<20; i++) {
    const particle = document.createElement('i');
    particle.className = 'burst';
    const a = Math.PI*2*i/20;
    const d = 100 + Math.random()*125;
    const x = Math.cos(a)*d;
    const y = Math.sin(a)*d*.72;
    particle.style.left = rect.x+rect.width/2+'px';
    particle.style.top = rect.y+rect.height/2+'px';
    particle.style.background = ['#ff7940','#ffd142','#fff','#7a57ff'][i%4];
    document.body.append(particle);
    particle.animate([
      {transform:'scale(0)'},
      {transform:'translate('+x+'px,'+y+'px) rotate(220deg)',opacity:1,offset:.55},
      {transform:'translate('+x*1.2+'px,'+(y+55)+'px) scale(.5) rotate(460deg)',opacity:0}
    ], {duration:700+Math.random()*350,easing:'ease-out'}).onfinish = () => particle.remove();
  }
};
for(let i=0; i<40; i++) {
  const speck = document.createElement('i');
  const n = 1+Math.random()*3;
  speck.style.cssText = 'top:'+Math.random()*100+'%;left:'+Math.random()*100+'%;width:'+n+'px;height:'+n+'px;--speed:'+(5+Math.random()*6)+'s;--offset:-'+Math.random()*10+'s';
  $('.dust').append(speck);
}

const pages = [
  ['Home','home','Dashboard',$('.caption p').textContent],
  ['Calendar','page6','Calendar','Pick a day and add a task right there. Dots on the calendar mark days with unfinished work.'],
  ['Tasks','page8','Tasks','See today’s tasks alongside anything overdue. Check off a task or jump to its date in the calendar.'],
  ['Focus','page1','Focus timer','Set a work session or a break from 1 to 120 minutes. The countdown stays visible even when Orbit folds away.'],
  ['Clipboard','page7','Clipboard','Save a snippet or enable temporary history for up to 20 text clips. History starts off and clips disappear when you quit.'],
  ['Files','page2','File shelf','Drop a file or folder on Orbit, switch windows and drag it out to copy it. The original stays where it was.'],
  ['Notes','page3','Quick note','Jot down an idea in the middle of a call. Orbit saves your note as a plain text file on your PC.'],
  ['Calculator','page9','Calculator','Type an expression, including parentheses and percentages, then copy the result into your work.'],
  ['System','page4','System monitor','Check CPU, memory, storage and uptime. Jump straight to Task Manager or Bluetooth settings.'],
  ['Settings','page5','Settings','Choose your display, accent colour and clock format. Hide the idle pill or use the whole top edge to open Orbit.']
];
let selected = 0;
function selectPage(index) {
  if (index === selected) return;
  selected = index;
  const [name,file,title,description] = pages[index];
  $('#preview').src = file+'.png';
  $('#preview').alt = 'Orbit for Windows — '+title;
  $('.caption h3').textContent = title;
  $('.caption p').textContent = description;
  document.querySelectorAll('.choices button').forEach((btn,i) => btn.setAttribute('aria-pressed',String(i===index)));
  if (motion.matches) return;
  $('#preview').animate([{opacity:.55,scale:'.97'},{opacity:1,scale:'1'}],{duration:350,easing:'ease-out'});
  $('.caption').animate([{opacity:.3,translate:'0 10px'},{opacity:1,translate:'0 0'}],{duration:400,easing:'ease-out'});
}
pages.forEach(([name],index) => {
  const button = document.createElement('button');
  button.textContent = name;
  button.setAttribute('aria-pressed',String(index===0));
  button.onclick = () => selectPage(index);
  $('.choices').append(button);
  const hotspot = document.createElement('button');
  if (name==='Settings') hotspot.className = 'gear';
  hotspot.tabIndex = -1;
  hotspot.setAttribute('aria-label','Preview '+name);
  hotspot.onclick = button.onclick;
  $('.hotspots').append(hotspot);
});
viewer.addEventListener('pointermove',event => {
  if (motion.matches || event.pointerType==='touch') return;
  const rect = viewer.getBoundingClientRect();
  viewer.style.setProperty('--rx', (0.5-(event.clientY-rect.top)/rect.height)*8+'deg');
  viewer.style.setProperty('--ry', ((event.clientX-rect.left)/rect.width-0.5)*10+'deg');
});
viewer.onpointerleave = () => {
  viewer.style.removeProperty('--rx');
  viewer.style.removeProperty('--ry');
};
$('.show-tour').onclick = () => {
  $('#tour').src = 'tour.gif';
  dialog.showModal();
};
$('.close').onclick = () => dialog.close();
dialog.onclick = e => { if (e.target===dialog) dialog.close(); };
dialog.onclose = () => $('#tour').removeAttribute('src');
let timer;
document.querySelectorAll('[download]').forEach(link => link.addEventListener('click', () => {
  const toast = $('#status');
  toast.textContent = 'Extract the ZIP, then open Orbit.exe on Windows. This build is unsigned.';
  toast.classList.add('on');
  clearTimeout(timer);
  timer = setTimeout(() => toast.classList.remove('on'), 6500);
}));

const reveal = new IntersectionObserver(entries => {
  entries.forEach(entry => {
    if (!entry.isIntersecting) return;
    if (!motion.matches) entry.target.animate([{opacity:0,translate:'0 48px'},{opacity:1,translate:'none'}],
       {duration:820,easing:'cubic-bezier(.2,.8,.25,1)'});
    reveal.unobserve(entry.target);
  });
},{threshold:.12});
document.querySelectorAll('.reveal').forEach(el => reveal.observe(el));
let frame;
function onScroll(){
  if (frame) return;
  frame = requestAnimationFrame(() => {
    frame = null;
    hero.style.setProperty('--progress', Math.min(1,Math.max(0,scrollY/hero.offsetHeight)).toFixed(4));
  });
}
window.addEventListener('scroll',onScroll,{passive:true});
window.addEventListener('resize',onScroll);
onScroll();
