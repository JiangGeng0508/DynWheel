export const el = id => document.getElementById(id)
const num = n => String(n).padStart(2,'0')
export const time = ticks => num(Math.floor(ticks/3600))+':'+num(Math.floor(ticks/60)%60)
const icon = (i,size=32) => `<i aria-hidden="true" class="ico" style="--s:${size}px;--x:${-i%8};--y:${-Math.floor(i/8)}"></i>`
const vector = {
  sound:'M4 9h4l5-4v14l-5-4H4z M16 9q3 3 0 6 M19 6q6 6 0 12',
  muted:'M4 9h4l5-4v14l-5-4H4z M16 10l5 5m0-5-5 5',
  screen:'M3 9V4h6m6 0h6v5m0 6v5h-6m-6 0H3v-5',
  settings:'M4 6h9m4 0h3M4 12h3m4 0h9M4 18h9m4 0h3 M13 4v4h4V4z M7 10v4h4v-4z M13 16v4h4v-4z',
  book:'M12 6Q8 3 3 5v14q5-2 9 1 4-3 9-1V5q-5-2-9 1v14',
  back:'M18 6L6 18M6 6l12 12', pause:'M8 5v14m8-14v14',
  exit:'M10 4H4v16h6m-1-8h12m-5-5 5 5-5 5',
  sail:'M3 11 21 3 13 21l-2-8z M11 13 21 3',
  language:'M2 12h20M12 2a10 10 0 1 1 0 20 10 10 0 1 1 0-20M12 2q-10 10 0 20 10-10 0-20'
}
const svg = name => `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${vector[name]}"/></svg>`
function btn(action,label,cls='',disabled=false) {
  return `<button type="button" class="${cls}" data-act="${action}" ${disabled?'disabled':''} ${cls.includes('choice')?'data-choice':''}>${label}</button>`
}
const tags = (values) => '<div class="tags">'+values.map(([k,v])=>`<span>${k} <b>${v}</b></span>`).join('')+'</div>'
const cost = [5,8,15,3]
const amount = v => tags([[icon(29),v.coins],[icon(31),v.feathers],[icon(30),v.potions],[icon(44),v.hp+'/'+v.maxHp]])

const detours = [3,4], itinerary = [0,3,5,1,4,6,2]
const equipped = (v,i) => i===3?v?.tideShield:v?.stormDrive
const routeArt = i => i===5 || i===6
  ? `<i aria-hidden="true" class="ico guardian" style="--s:36px;--x:${i===5?0:-2};--y:-4.5"></i>`
  : icon([26,25,20,48,55][i],36)
const stop = i => ['01','03','05','01 · B','03 · B','02','04'][i]
const briefing = (v,t,i) => i===2 && v?.tideShield && v.stormDrive ? t.finale : t['talk'+i]
function route(v,t,chart=false){
  const current=itinerary.indexOf(v?.stage)
  return '<div class="'+(chart?'chart':'route')+'">'+itinerary.map((i,index)=>{
    const side=detours.includes(i), active=index===current
    const done=side?equipped(v,i):index<current
    const state=[active?'here':done?'sailed':'',side?'branch':''].filter(Boolean).join(' ')
    const name=(done?'✓ ':'')+t['stage'+i]
    if(!chart)return `<span class="${state}">${routeArt(i)}${name}</span>`
    const reward=side?'<div class="received">'+(done?t.received:t.gift)+prize(t,i)+'</div>':''
    return `<details class="${state}" ${active?'open':''}>
      <summary ${active?'aria-current="step"':''}>${routeArt(i)}<small>${side?t.side:stop(i)}</small>
        <b>${name}</b><small class="mission">${t[side?'side'+i:'task'+i]}</small><i class="arrow"></i></summary>
      <p>${briefing(v,t,i)}</p>${reward}</details>`
  }).join('')+'</div>'
}
function prize(t,i){
  return icon(i===3?53:54,34)+'<span><b>'+t['gift'+i]+'</b><small>'+t['effect'+i]+'</small></span>'
}
function cargo(v,t){
  const gifts=detours.filter(i=>equipped(v,i))
  return gifts.length?'<div class="cargo">'+gifts.map(i=>'<div>'+prize(t,i)+'</div>').join('')+'</div>':''
}
function passage(v,t){
  const i=v.sideTrip
  const direct=btn('next',svg('sail')+t.direct+'　'+t['stage'+v.destination],'gold choice')
  if(v.stage>=5)return direct
  if(i==null)return '<div class="received">'+t.received+prize(t,v.stage)+'</div>'+direct
  const extra=btn('detour',icon(i===3?48:55,60)+
    '<span><b>'+t.side+'　·　'+t['stage'+i]+'</b><small>'+t['side'+i]+'</small></span>'+
    '<span class="reward">'+prize(t,i)+'</span><i class="arrow"></i>','passage choice side'+i)
  return '<div class="depart">'+extra+direct+'</div>'
}
const skip = (v,t) => detours.includes(v.stage)?btn('skip',t.skip+'　'+t['stage'+v.destination],'link skip'):''
export const medalCount = 10

export class UI {
  constructor(run) {
    this.run=run
    el('pilot').innerHTML=icon(0,52)
    this.locales={}
  }

  async translate(lang) {
    if(!this.locales[lang]) {
      const res=await fetch('/media/'+lang+'.json')
      if(!res.ok)throw Error(lang)
      this.locales[lang]=await res.json()
    }
    this.t=this.locales[lang]
    document.documentElement.lang=lang==='zh'?'zh-CN':lang
    document.title=this.t.title+' · STARWIND'
    this.draw()
  }

  draw() {
    const r=this.run,t=this.t,settings=r.settings,d=r.data,a=d.state,v=a?.trip,b=d.book
    const screen=r.menu||a?.phase||'title'
    const round=(act,label=act,art=act)=>`<button class="round" data-act="${act}" aria-label="${t[label]}" title="${t[label]}">${svg(art)}</button>`
    const speaker=round('mute','mute',settings.quiet?'muted':'sound')
    const languages=`<label class="language">${svg('language')}<select aria-label="${t.language}" data-opt="language">${[['zh','简体中文'],['en','English'],['ja','日本語']].map(([key,name])=>`<option value="${key}" ${settings.language===key?'selected':''}>${name}</option>`).join('')}</select></label>`
    const back=round('back')
    const next=(act,text)=>btn(act,text,'gold choice')
    const panel=(heading,content,close=true,cls='')=>`<div class="shade"><section class="window ${cls}" aria-label="${heading}"><header><h2>${heading}</h2>${close?back:''}</header>${content}</section></div>`
    let out=''
    const playing=screen==='play' || screen==='replay'
    el('hud').hidden=!playing
    if(!playing)el('actions').replaceChildren()
    document.body.dataset.screen=screen
    document.body.classList.toggle('contrast',settings.contrast)
    document.body.classList.toggle('still',!settings.motion)
    el('warning').textContent=d.saveError?t.error:''
    switch(screen){
      case 'title': {
        const cp=b.checkpoint
        out=`<nav class="corner">${speaker}${languages}${round('screen')}</nav>
          <div class="title">
            <div class="crest"><i></i>${icon(39,64)}<i></i></div>
            <h1>${t.title}</h1><div class="sub">${settings.language==='en'?'THE SKYBOUND COURIER':'S T A R W I N D'}</div>
            <div class="start">
              ${next(cp?'continue':'new',svg('sail')+(cp?t.continue:t.sail)+'<i class="arrow"></i>')}
              ${cp?'<small>'+t['stage'+cp.stage]+'　/　'+t['mode'+cp.mode]+'</small>'+btn('new',svg('sail')+t.new,'link'):''}
              ${btn('book',svg('book')+t.book,'link')}
              ${btn('settings',svg('settings')+t.settings,'link')}
            </div>
          </div>
          <footer>${btn('exit',svg('exit')+t.exit,'link')}${b.best?'<span>'+t.best+'　'+b.best+'</span>':''}</footer>`
        break
      }
      case 'new':
        out=panel(t.select,`<div class="cards">${[0,2,1].map(i=>btn('new:'+i,icon([39,20,24][i],68)+'<b>'+t['mode'+i]+'</b><small>'+t['modeInfo'+i]+'</small>', 'card choice')).join('')}</div>
          <p>${b.checkpoint?t.overwrite:t.saved}</p>`)
        break
      case 'talk':
        out=panel(t['stage'+v.stage],`
          ${route(v,t)}
          <div class="dialog">${icon(v.stage===1||v.stage===4||v.stage===6?40:24,100)}<div><b>${t['intro'+v.stage]}</b><p>${briefing(v,t,v.stage)}</p></div></div>
          ${detours.includes(v.stage)?'<div class="received">'+t.gift+prize(t,v.stage)+'</div>':v.stage<2?'<div class="tip routeTip">'+routeArt(v.sideTrip)+t['tip'+v.stage]+'</div>':cargo(v,t)}
          <div class="answers">${[0,1].map(i=>btn('answer:'+i,icon(i?29:30,42)+'<span>'+t['answer'+i]+'<small>'+t[i?'bounty':'supply']+'</small></span>','choice')).join('')}</div>
          ${skip(v,t)||'<p class="tip">'+(document.body.classList.contains('touch')?t.touch:t.hint)+'</p>'}`,false)
        break
      case 'replay':
      case 'play':
        el('actions').innerHTML=round('book')+round('pause')
        el('skills').innerHTML=['heal','nova','dash'].map((id,i)=>`<button data-skill="${id}" aria-label="${t[id]}" title="${t[id]}">${icon([30,38,33][i],38)}<span></span><kbd>${['Q','E','SPACE'][i]}</kbd></button>`).join('')
        this.lastTask=''
        this.lastGear=null
        this.hud(a)
        if(screen==='replay')out=`<div class="replay">${t.replay} ${back}<progress max="1" id="progress"></progress></div>`
        break
      case 'perk':
        out=panel(t.level,`<div class="cards">${a.choices.map((k,i)=>btn('pick:'+i,
          icon(32+k,66)+'<b>'+t['perk'+k]+'</b><small>'+t['desc'+k]+'</small><kbd>'+(i+1)+'</kbd>','choice card')).join('')}</div>`,false)
        break
      case 'market':
        out=panel(t.market,amount(v)+`<div class="store">${['repair','tonic','upgrade','craft'].map((label,i)=>
          btn('buy:'+i,icon([44,30,32,37][i],46)+'<div>'+t[label]+'<small>'+(i>=2?t[i===2?'desc0':'desc5']:'')+'</small></div><b>'+icon(i===3?31:29,26)+cost[i]+'</b>','item',
            (i===3?v.feathers:v.coins)<cost[i]||i===0&&v.hp===v.maxHp||i===1&&v.potions>=5)).join('')}</div>`+passage(v,t),false)
        break
      case 'lost':
      case 'won':
        out=panel(t[screen],`<div class="ending">${icon(screen==='won'?42:0,85)}<p>${screen==='won'?(v.tideShield&&v.stormDrive?t.endingBoth:t.ending):a.ship?.hull===0?t.sunk:t.defeat}</p></div>`+
          cargo(v,t)+tags([[t.score,v.score],[t.kills,v.kills],[t.combo,v.bestCombo],[t.time,time(v.ticks)]])+
          '<div class="row">'+(screen==='won'?next('home',t.home):next('continue',t.restart)+btn('home',t.home))+btn('replay',t.replay,'',!r.frames.length)+'</div>'+(screen==='lost'?skip(v,t):''),false)
        break
      case 'pause':
        out=panel(t.pause,`<p>${t['stage'+v.stage]}　/　${time(v.ticks)}</p><div class="stack">
          ${next('back',t.resume)}${btn('book',t.book)}${btn('settings',t.settings)}
          ${btn('replay',t.replay,'',!r.frames.length)}${btn('restart',t.restart)}${btn('leave',t.home)}</div>
          <p class="tip">${t.saved}</p>`,true,'slim')
        break
      case 'restart':case 'leave':
        out=panel(t[screen==='restart'?'restart':'home'],'<p>'+t.discard+'</p>'+next(screen==='restart'?'continue':'home',t.confirm),true,'slim')
        break
      case 'settings':
        out=panel(t.settings,`<div class="options">${languages}${speaker}${round('screen')}</div>
          ${['music','sfx'].map(key=>`<label class="slider">${t[key]}<input data-opt="${key}" type="range" value="${settings[key]}" min="0" max="100"><output>${settings[key]}</output></label>`).join('')}
          ${['motion','numbers','contrast'].map(key=>`<label class="check">${t[key]}<input data-opt="${key}" type="checkbox" ${settings[key]?'checked':''}></label>`).join('')}
          <div class="row">${btn('listen',t.listen)}${next('back',t.back)}</div>`,true,'slim')
        break
      case 'book': {
        let tab=r.tab
        let content=''
        if(tab==='guide')content=`<p>${t.how}</p>`+
          [['WASD',t.move],['Mouse',t.aim],['Space',t.useDash],['E',t.useNova],['Q',t.useHeal],['Esc / H',t.pause+' / '+t.book]].map(([key,description])=>`<div class="detail"><kbd>${key}</kbd>${description}</div>`).join('')+'<p class="tip">'+t.pad+'</p>'
        if(tab==='routes')content='<p class="tip">'+t.chart+'</p>'+route(v||b.checkpoint,t,true)
        if(tab==='bag')content=(v?amount(v)+cargo(v,t):'<p>'+t.empty+'</p>')+'<div class="store">'+Array.from({length:6},(_,k)=>`<div class="item">${icon(32+k,42)}<div>${t['perk'+k]} × ${v?.perks[k]||0}<small>${t['desc'+k]}</small></div></div>`).join('')+'</div>'
        if(tab==='trophies')content=Array.from({length:medalCount},(_,i)=>`<div class="detail ${d.medals&(1<<i)?'':'locked'}">${icon(42,34)}${t['medal'+i]}</div>`).join('')
        if(tab==='lab')content=tags([[t.assets,d.assets],[t.subscriptions,d.subscriptions],[t.unloaded,d.unloaded]])+
          `<div class="detail">${t.modules}<b>skypilot${d.name?' + '+d.name:''}</b></div>
          <figure><img alt="${t.atlas}" src="/media/atlas.png"><figcaption>${t.atlas} · 8 × 11 · 32 px</figcaption></figure>
          ${btn('debug',t.debug+'　F3　'+(r.paint.debug?'ON':'OFF'))}`
        out=panel(t.book,'<div class="tabs">'+['guide','routes','bag','trophies','lab'].map(key=>btn('tab:'+key,t[key],tab===key?'active':'')).join('')+'</div>'+content)
        break
      }
      case 'exit':out=panel(t.exit,'<p>'+t.saved+'</p>'+next('quit',t.confirm),true,'slim');break
      case 'quit':out=panel(t.title,'<p>'+t.quit+'</p>',false,'slim');break
      case 'error':out=panel(t.sync,next('reload',t.retry),false,'slim');break
    }
    el('ui').innerHTML=out
    if(!playing)el('toast').textContent=''
  }

  hud(a) {
    const {trip:v}=a, t=this.t
    const put=(id,text)=>{if(el(id).textContent!==text)el(id).textContent=text}
    put('lv','LV. '+num(v.level))
    put('hp',v.hp+' / '+v.maxHp)
    el('health').style.width=v.hp/v.maxHp*100+'%'
    el('xp').style.width=v.xp/v.next*100+'%'
    el('health').classList.toggle('low',v.hp/v.maxHp<.32)
    const boss=a.foes.find(f=>[3,4,7,8].includes(f.kind))
    const pylons=a.tick?a.foes.reduce((total,f)=>total+(f.kind===6),0):3
    let task=t['task'+v.stage]
    if(a.ready)task=t.gate
    else if(a.rifts)task=t.breakRifts+'　'+(a.rifts===3?0:1)+'/2'
    else if(a.ship)task=(a.ship.moving||!a.tick?t.task3:t.returnShip)+'　'+a.ship.waypoint+'/3'
    else if(v.stage===4)task=pylons?t.task4+'　'+(3-pylons)+'/3':t.duel
    else if(v.stage<2)task+='　'+a.charge.filter(n=>n>=180).length+'/3'
    if(this.lastTask!==task) {
      el('target').innerHTML='<small>'+stop(v.stage)+'　'+t['stage'+v.stage]+'</small><b>'+task+'</b>'
      this.lastTask=task
    }
    el('boss').hidden=!boss
    if(boss){
      el('boss').firstElementChild.textContent=v.stage>=5?t['boss'+v.stage]:boss.kind===4?t.warden:a.enraged?t.rage:t.boss
      el('boss').querySelector('i').style.width=boss.hp/boss.max*100+'%'
    }
    let stats=icon(29,26)+v.coins+icon(31,26)+v.feathers+(a.combo>=2?'　×'+a.combo:'')
    if(a.ship)stats+=icon(48,28)+a.ship.hull+'/4'
    const equipment=(v.tideShield?icon(53,25)+(a.shieldCd?Math.ceil(a.shieldCd/60)+'s':''):'')+(v.stormDrive?icon(54,25):'')
    if(this.lastGear!==equipment){
      el('gear').innerHTML=equipment
      el('gear').title=detours.filter(i=>equipped(v,i)).map(i=>t['effect'+i]).join(' · ')
      this.lastGear=equipment
    }
    if(this.lastStats!==stats){el('score').innerHTML=stats;this.lastStats=stats}
    put('hint',a.tick<220&&v.stage===0?(document.body.classList.contains('touch')?t.touch:t.hint):'')
    for(const [i,val] of [v.potions,a.novaCd,a.dashCd].entries()){
      const b=el('skills').children[i]
      b.classList.toggle('cd',i===0?val===0:val>0)
      let str=i===0?'×'+val:val>0?(val/60).toFixed(1):''
      const label=b.querySelector('span')
      if(label.textContent!==str)label.textContent=str
    }
  }

  toast(message) {
    clearTimeout(this.toastId)
    el('toast').textContent=message
    this.toastId=setTimeout(()=>{el('toast').textContent=''},2200)
  }
}
