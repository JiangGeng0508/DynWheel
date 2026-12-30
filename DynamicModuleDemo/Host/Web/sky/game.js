import { Painter } from './paint.js'
import { Sound } from './sound.js'
import { Input } from './input.js'
import { UI, el, medalCount } from './ui.js'

const paint = new Painter(), audio = new Sound()
const run = {paint, menu:'', tab:'guide', frames:[]}
const ui = new UI(run)
const active = () => !run.menu && run.data?.state?.phase==='play' && !document.hidden
let busy=false, elapsed=0, prev=0, fps=60, replayAt=0, replayIndex=0, live=false
const stack=[]
const queued=[]
const input = new Input(active,dispatch,()=>{ if(live)audio.unlock() })

function overlay(name) {
  if(name)stack.push(run.menu)
  run.menu=name||stack.pop()||''
  input.reset()
  elapsed=0
  ui.draw()
}

function dispatch(action) {
  if(!live||run.menu==='quit')return
  const [act,arg]=action.split(':')
  const phase=run.data.state?.phase
  if(act!=='mute')audio.cue('click')
  switch(act){
    case 'back':
      if(run.menu==='error')location.reload()
      else if(run.menu)overlay()
      else if(phase==='play')overlay('pause')
      break
    case 'book':case 'bag':
      run.tab=act==='bag'?'bag':'guide'
      overlay('book')
      break
    case 'tab': run.tab=arg;ui.draw();break
    case 'settings':case 'pause':case 'restart':case 'leave':case 'exit':overlay(act);break
    case 'debug':
      paint.debug=!paint.debug
      if(run.menu==='book')ui.draw()
      break
    case 'listen':audio.cue('level');break
    case 'screen':
      if(document.fullscreenElement)document.exitFullscreen().catch(()=>{})
      else document.documentElement.requestFullscreen?.().catch(()=>{})
      break
    case 'mute':
      run.settings.quiet=!run.settings.quiet
      configure()
      ui.draw()
      break
    case 'new': if(arg===undefined){overlay('new');break}
      send(act,{index:Number(arg)});break
    case 'replay':
      if(!run.frames.length)return
      replayAt=0
      replayIndex=0
      paint.sparks.length=0
      paint.cam={x:run.frames[0].x,y:run.frames[0].y}
      overlay('replay')
      break
    case 'reload':location.reload();break
    case 'quit':send('quit');break
    default:send(act,{index:Number(arg)||0})
  }
}

function configure() {
  audio.configure(run.settings)
  send('settings',{settings:{...run.settings}})
}

document.addEventListener('click',e=>{
  const b=e.target.closest('button')
  if(!b)return
  if(b.dataset.act)dispatch(b.dataset.act)
  if(b.dataset.skill && e.detail===0 && active())input.taps[b.dataset.skill]=true
})
document.addEventListener('input',e=>{
  if(e.target.type!=='range')return
  run.settings[e.target.dataset.opt]=Number(e.target.value)
  e.target.nextElementSibling.value=e.target.value
  audio.configure(run.settings)
})
document.addEventListener('change',e=>{
  const node=e.target, key=node.dataset.opt
  if(!key)return
  run.settings[key]=node.type==='range'?Number(node.value):node.type==='checkbox'?node.checked:node.value
  configure()
  if(key==='language')ui.translate(node.value).catch(failure)
  else if(key==='sfx')audio.cue('buy')
  document.body.classList.toggle('contrast',run.settings.contrast)
  document.body.classList.toggle('still',!run.settings.motion)
})
document.addEventListener('visibilitychange',()=>{
  if(document.hidden && !run.menu && run.data?.state?.phase==='play')overlay('pause')
  audio.visibility(document.hidden)
  prev=0
})

function failure(error) {
  console.error(error)
  live=false
  if(ui.t) {
    run.menu='error'
    ui.draw()
    live=true
  } else el('ui').innerHTML='<button class="retry" onclick="location.reload()">重新连接　/　Reconnect</button>'
}

function effects(cues,a) {
  let best=0
  const rank={hit:1,crit:2,kill:3}
  for(const cue of cues)best=Math.max(best,rank[cue.kind]||0)
  for(const cue of cues){
    if(!rank[cue.kind] || rank[cue.kind]===best)audio.cue(cue.kind,(cue.x-a.x)/620)
    paint.emit(cue,run.settings)
    if(cue.kind==='medal'){
      const awards=[]
      for(let i=0;i<medalCount;i++)if(cue.value&(1<<i))awards.push(ui.t['medal'+i])
      ui.toast(ui.t.unlocked+'　'+awards.join(' / '))
    }
    if(['rage','exposed','eclipse','unbound'].includes(cue.kind))ui.toast(ui.t[cue.kind])
    if(cue.kind==='seal' && a.rifts)ui.toast(ui.t.sealed)
    if(cue.kind==='breach' && a.phase==='play')ui.toast(ui.t.breach+'　'+a.ship.hull+'/4')
  }
}

// One outstanding request. Queue menu choices behind the last in-flight tick.
async function send(action,body={}) {
  if(busy){
    if(action!=='tick' && !queued.some(q=>q[0]===action&&action!=='settings'))queued.push([action,body])
    return
  }
  busy=true
  try {
    const res=await fetch(action==='quit'?'/quit':'/command',{
      method:'POST',headers:{'Content-Type':'application/json'},
      body:JSON.stringify({action,revision:run.data.revision,...body})
    })
    if(!res.ok)throw Error(action+' '+res.status)
    if(action==='quit'){
      live=false
      audio.stop()
      run.menu='quit'
      ui.draw()
      return
    }
    const d=await res.json(),a=d.state, last=run.data
    d.book??=last.book
    if(d.name && !d.map)d.map=last.map
    const changed = d.revision !== last.revision
    if(changed || action==='continue' || action==='new'){
      await paint.stage(d.name,d.map)
      audio.tune(d.name)
      run.frames=[]
    }
    run.data=d
    if(action==='tick' && a && !changed){
      if(a.tick<(run.frames.at(-1)?.tick??0))run.frames=[]
      run.frames.push(a)
      while(run.frames[0].tick<a.tick-480)run.frames.shift()
    }
    if(changed || (action!=='settings' && (action!=='tick'||a?.phase!==last.state?.phase))){
      stack.length=0
      run.menu=''
      input.reset()
      elapsed=0
      ui.draw()
    }
    if(a)effects(d.cues,a)
  }catch(e){queued.length=0;failure(e)}
  finally {
    busy=false
    if(queued.length)send(...queued.shift())
  }
}

function loop(ms) {
  const dt=prev?Math.min(.135,(ms-prev)/1000):0
  prev=ms
  if(!live)return
  input.gamepad()
  fps+=.05*(1/Math.max(.004,dt)-fps)
  let a=run.data.state
  if(active()) {
    elapsed=Math.min(8,elapsed+dt*60)
    const steps=Math.floor(elapsed)
    if(steps>=1&&!busy) {
      elapsed-=steps
      send('tick',{steps,input:input.read(paint.player)})
    }
    ui.hud(a)
  }
  if(run.menu==='replay'){
    const frames=run.frames
    replayAt+=dt*60
    const end=frames.at(-1).tick-frames[0].tick
    while(replayIndex+1<frames.length && frames[replayIndex+1].tick-frames[0].tick<=replayAt)replayIndex++
    a=frames[replayIndex]
    ui.hud(a)
    el('progress').value=replayAt/Math.max(1,end)
    if(replayAt>end+28)overlay()
  }
  paint.draw(a,dt,run.settings)
  el('stats').hidden=!paint.debug
  if(paint.debug)el('stats').textContent=`${Math.round(fps)} FPS  ·  ${a?.tick||0} ticks  ·  ${a?.foes.length||0} AI  ·  ${a?.bolts.length||0} shots  ·  ${run.data.assets} assets`
  requestAnimationFrame(loop)
}

async function start() {
  const [d]=await Promise.all([fetch('/state').then(r=>r.json()),paint.setup()])
  run.data=d
  run.settings={...d.book.settings}
  if(matchMedia('(prefers-reduced-motion: reduce)').matches)run.settings.motion=false
  if(matchMedia('(pointer: coarse)').matches)document.body.classList.add('touch')
  if(d.state?.phase==='play')run.menu='pause'
  audio.configure(run.settings)
  audio.tune(d.name)
  await Promise.all([paint.stage(d.name,d.map),ui.translate(run.settings.language)])
  live=true
  requestAnimationFrame(loop)
}
start().catch(failure)
