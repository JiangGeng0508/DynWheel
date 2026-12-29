const tau = Math.PI * 2
const { abs, sin, cos, min, max, round, random } = Math
const clamp = (n,l,h) => max(l, min(h,n))
const ice = '#7dfff0', sun = '#ffdd79', rose = '#ff5370', shade = '#101629'
export const loadImage = async name => {
  const image = new Image()
  image.src = '/media/' + name + '.png'
  await image.decode()
  return image
}

export class Painter {
  canvas = document.querySelector('#sky')
  ctx = this.canvas.getContext('2d', {alpha: false})
  sparks = []
  shake = 0
  player = {x:0, y:0}
  cam = {x:640, y:360}
  debug = false
  timer = 0

  async setup() {
    [this.cover,this.atlas] = await Promise.all(['cover','atlas'].map(loadImage))
    this.resize()
    addEventListener('resize', () => this.resize())
  }

  async stage(name,map) {
    if (this.name !== name) this.ground = name ? await loadImage(name) : null
    this.name = name
    this.map = map
    this.sparks.length = 0
    this.shake = 0
    if (map) this.cam = {...map.spawn}
  }

  resize() {
    this.w = innerWidth
    this.h = innerHeight
    this.dpr = min(2, devicePixelRatio, 2240 / max(this.w,this.h))
    this.canvas.width = round(this.w*this.dpr)
    this.canvas.height = round(this.h*this.dpr)
    this.ctx.imageSmoothingEnabled = false
  }

  sprite(id,x,y,size,flip=false,angle=0) {
    const c = this.ctx
    c.save()
    c.translate(round(x),round(y))
    if (flip) c.scale(-1,1)
    if (angle) c.rotate(angle)
    c.drawImage(this.atlas,(id%8)*32,Math.floor(id/8)*32,32,32,-size/2,-size/2,size,size)
    c.restore()
  }

  shadow(x,y,r) {
    const c = this.ctx
    c.fillStyle = '#131a3d59'
    c.beginPath(); c.ellipse(x,y,r,r*.38,0,0,tau); c.fill()
  }

  ring(x,y,r,color,width=2,percent=1,fill=null) {
    const c = this.ctx
    c.strokeStyle = color
    c.lineWidth = width
    c.beginPath(); c.arc(x,y,r,-tau/4,tau*(percent-.25))
    if (fill) { c.fillStyle = fill; c.fill() }
    c.stroke()
  }

  halo(x,y,r,color) {
    const c = this.ctx
    const grad = c.createRadialGradient(x,y,0,x,y,r)
    grad.addColorStop(0,color)
    grad.addColorStop(1,color.slice(0,7)+'00')
    c.fillStyle = grad
    c.fillRect(x-r,y-r,r*2,r*2)
  }

  emit(cue,o) {
    let {kind:k,x,y,value} = cue
    const damage = ['crit','hurt','hit'].includes(k)
    if (o.numbers && damage) this.sparks.push({x,y:y-42,life:0,duration:.7,text:(k==='hurt'?'−':'')+value,
      color:k==='crit'?sun:k==='hurt'?rose:'#fff',size:k==='hit'?18:26})
    if (k==='nova' || k==='storm') this.sparks.push({x,y,life:0,duration:.42,radius:k==='nova'?240:95,color:k==='nova'?ice:rose})
    if (!o.motion) return
    if (k==='hurt'||k==='nova'||k==='storm'||k==='rage') this.shake = k==='hurt'?10:6
    let count = damage?4:['coin','shot'].includes(k)?3:['kill','dash','heal','level','node','nova','storm','gate'].includes(k)?24:0
    while (count-- && this.sparks.length<300) {
      let dir = random()*tau,r = 40+random()*(k==='nova'?600:150)
      this.sparks.push({x,y:y-12,life:0,duration:.16+random()*.42,vx:cos(dir)*r,vy:sin(dir)*r,
        color:k==='hurt'||k==='storm'?rose:['heal','dash','nova'].includes(k)?ice:count%2?sun:'#fff8da',size:2+random()*6})
    }
  }

  background(pic,cover=true) {
    const {ctx:c,w,h} = this
    let scale = max(w/640,h/360)
    let offset = cover && w/h<1 ? .78 : .5
    c.drawImage(pic,round((w-640*scale)*offset),round((h-360*scale)*.5),Math.ceil(640*scale),Math.ceil(360*scale))
  }

  draw(a,dt,o) {
    const {ctx:c,w,h,dpr} = this
    this.timer += dt
    c.setTransform(dpr,0,0,dpr,0,0)
    c.globalAlpha=1
    this.background(this.cover)
    if (!a) {
      if (!o.motion) return
      for(let i=0;i<66;i++){
        const t=this.timer, x=(i*129.13+sin(i)*28+t*(4+i%6))%w, y=(i*139.67+h-(t*8)%h+15*cos(t+i)+h)%h
        const size = i%5===1?2:1
        c.globalAlpha=.5+.42*sin(i+t*1.7)
        c.fillStyle = '#ffecad'
        c.fillRect(x-size,y,3*size,size); c.fillRect(x,y-size,size,3*size)
      }
      c.globalAlpha=1
      return
    }
    c.fillStyle = '#0e1837d9'; c.fillRect(0,0,w,h)
    const scale = min(h/720, max(w/1280, min(h/780,w/480)))
    const halfX = w/scale/2
    const follow = min(1,dt*10)
    this.cam.x += (a.x-this.cam.x)*follow
    this.cam.y += (a.y-this.cam.y)*follow
    let ox=halfX>=640?640:clamp(this.cam.x,halfX,1280-halfX)
    let oy=360
    const offsetX = round(w/2-ox*scale), offsetY = round(h/2-oy*scale)
    this.player = {x:offsetX+a.x*scale,y:offsetY+a.y*scale}
    c.save()
    this.shake = max(0,this.shake-dt*35)
    c.translate(offsetX + round(this.shake*(random()-.5)),offsetY + round(this.shake*(random()-.5)))
    c.scale(scale,scale)
    c.drawImage(this.ground,0,0,1280,720)
    const t = a.tick/60, p = this.map, stage = a.trip.stage
    if (o.motion) for(let i=0;i<60;i++){
      let x=(i*153.2+t*(stage===2?88:17)+18*cos(i+t))%1280,y=(i*99.1+t*(stage===2?170:12))%720
      c.fillStyle = ['#fff8b7ad','#ffc776af','#a8e6fa99'][stage]
      c.fillRect(x,y,stage===2?2:5,stage===2?8:3)
    }
    const pointers=[]
    const objectiveColor=o.contrast?'#fff':sun
    if(stage!==2)p.nodes.forEach(({x,y},i)=>{
      const q=a.charge[i]/180,done=q>=1
      const color=done?ice:objectiveColor
      this.ring(x,y,81,shade,5,1,done?'#54ffee22':'#ffed6925')
      this.ring(x,y,81,color,2)
      if(q)this.ring(x,y,75,ice,7,q)
      this.shadow(x,y+12,31)
      this.sprite(stage===0?26:done?41:25,x,y-17,78)
      if(done) this.halo(x,y-37,48,'#49ffddc8')
      else {
        this.sprite(32,x,y-71+5*sin(t*4+i),32)
        pointers.push({x,y,id:stage?25:26})
      }
    })
    if (a.ready) {
      let {x,y} = p.gate
      this.ring(x,y,65,ice,3,1,'#51ffee2d')
      this.halo(x,y,102,'#2effffa0')
      this.sprite(27,x,y-22+4*sin(3*t),112)
      pointers.push({x,y,id:27})
    }
    for(let s of a.storms) {
      this.ring(s.x,s.y,95,rose,4,1,'#e52d5255')
      this.ring(s.x,s.y,max(1,95*(1-s.delay/78)),'#ffc0c2',3,1,'#ee262b67')
    }
    for(const l of a.loot){
      this.shadow(l.x,l.y+3,12)
      this.sprite(l.kind?31:29,l.x,l.y-10+4*sin(t*6+l.x),34)
    }
    const depth = p.rocks.map(r=>({...r,rock:true}))
    depth.push(...a.foes,a)
    depth.sort((l,r)=>l.y-r.y)
    for(const obj of depth){
      const {x,y}=obj
      if(obj.rock){
        this.shadow(x,y+12,43); this.sprite(28,x,y-13,90)
        if(this.debug)this.ring(x,y,32,ice)
      } else if(obj===a) this.hero(a,t)
      else this.monster(obj,t,a)
    }
    for(const b of a.bolts){
      const color=b.hostile?rose:ice
      c.strokeStyle=b.hostile?'#650d41':'#13628f';c.lineWidth=9;c.lineCap='round'
      c.beginPath();c.moveTo(b.x,b.y-15);c.lineTo(b.x-b.vx*1.15,b.y-15-b.vy*1.15);c.stroke()
      c.lineWidth=5;c.strokeStyle=color;c.stroke()
      this.ring(b.x,b.y-15,b.hostile?8:5,shade,2,1,color)
      c.fillStyle='#fff';c.fillRect(b.x-2,b.y-18,4,4)
    }
    this.particles(dt)
    if(this.debug){
      c.strokeStyle=ice;c.lineWidth=1
      c.strokeRect(85,104,1110,521)
      for(let f of a.foes)this.ring(f.x,f.y,f.kind===3?57:26,rose)
      this.ring(a.x,a.y,17,ice)
    }
    if(!a.ready && stage===2) {
      const boss=a.foes.find(f=>f.kind===3)
      if(boss)pointers.push({...boss,id:20})
    }
    if(halfX<640)for(let obj of pointers){
      const edge=halfX-36
      if(abs(obj.x-ox)<edge)continue
      const dir=obj.x<ox?-1:1,x=ox+dir*edge,y=clamp(obj.y,130,560)
      this.ring(x,y,25,sun,2,1,shade)
      this.sprite(obj.id,x,y,42)
      c.fillStyle=sun;c.beginPath();c.moveTo(x+dir*34,y);c.lineTo(x+dir*23,y-7);c.lineTo(x+dir*23,y+7);c.fill()
    }
    c.restore()
  }

  hero(a,t) {
    const {ctx:c} = this, {x,y} = a
    const flip = cos(a.aim)<0
    const running = Math.hypot(a.vx,a.vy)>.7
    let id=running?2+Math.floor(a.walk/17)%6:(t%3<.14?1:0)
    this.shadow(x,y+6,26)
    this.ring(x,y,25,'#1423359e',5)
    this.ring(x,y,25,ice,2)
    if(a.dash) for(let i=3;i>0;i--){
      c.globalAlpha=(4-i)*.16
      this.sprite(id,x-i*16*a.dashX,y-26-i*16*a.dashY,80,flip)
    }
    c.globalAlpha=a.iFrames>0&&a.iFrames%8<4?.6:1
    this.sprite(id,x,y-26,80,flip)
    c.globalAlpha=1
    const ax=x+cos(a.aim)*43,ay=y-15+sin(a.aim)*43
    this.halo(ax,ay,19,'#59fffea9')
    this.sprite(38,ax,ay,24,false,t*1.4)
    if(a.trip.perks[5])this.sprite(37,x+60*cos(a.tick*.043),y-15+42*sin(a.tick*.043),46)
  }

  monster(f,t,a) {
    const {x,y,kind:k} = f, c=this.ctx, boss=k===3
    if(f.delay>0) {
      this.ring(x,y,16+f.delay*.46,rose,3,1,'#c039604d')
      this.ring(x,y,14,shade)
      return
    }
    if(k===1 && f.age%164>=88 && f.age%164<125){
      c.save()
      c.translate(x,y); c.rotate(f.heading)
      c.fillStyle='#bc19354e'; c.fillRect(0,-18,265,36)
      c.fillStyle='#ffb582'; c.fillRect(0,-1,265,2)
      c.restore()
    }
    this.shadow(x,y+7,boss?59:23)
    const size=[63,72,74,166][k], z=y-(boss?34:19)+sin(t*5+f.id)*4
    if(boss) this.halo(x,z,113,a.enraged?'#ff265b98':'#9745fd88')
    if(f.flash>0)c.filter='brightness(2.6)'
    this.sprite(8+k*4+Math.floor(f.age/(k===0?5:8))%4,x,z,size,x<a.x,k===1?f.age*.025:0)
    if(f.flash>0)c.filter='none'
    if(f.hp<f.max&&!boss) {
      c.fillStyle=shade;c.fillRect(x-20,z-39,40,6)
      c.fillStyle=rose;c.fillRect(x-19,z-38,38*f.hp/f.max,4)
    }
  }

  particles(dt) {
    const c=this.ctx
    for(let s of this.sparks){
      s.life+=dt
      const q=min(1,s.life/s.duration)
      c.globalAlpha=min(1,(1-q)*2)
      if(s.radius)this.ring(s.x,s.y,s.radius*(1-(1-q)**3),s.color,9-7*q,1,s.color+'28')
      else if(s.text) {
        c.font='bold '+s.size+'px Bahnschrift, sans-serif'
        c.textAlign='center'
        c.lineWidth=4;c.strokeStyle=shade;c.fillStyle=s.color
        c.strokeText(s.text,s.x,s.y-54*q)
        c.fillText(s.text,s.x,s.y-54*q)
      } else {
        c.fillStyle=s.color
        c.fillRect(s.x+s.vx*s.life,s.y+s.vy*s.life+88*s.life*s.life,s.size,s.size)
      }
    }
    c.globalAlpha=1
    this.sparks=this.sparks.filter(s=>s.life<s.duration)
  }
}
