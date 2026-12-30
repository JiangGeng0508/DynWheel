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
    if (k==='guard'||k==='exposed'||k==='breach'||k==='seal'||k==='unbound') this.sparks.push({x,y,life:0,duration:.46,radius:k==='exposed'?125:65,color:k==='guard'||k==='seal'||k==='unbound'?ice:rose})
    if (k==='nova' || k==='storm') this.sparks.push({x,y,life:0,duration:.42,radius:k==='nova'?240:95,color:k==='nova'?ice:rose})
    if (!o.motion) return
    if (k==='hurt'||k==='nova'||k==='storm'||k==='rage') this.shake = k==='hurt'?10:6
    let count = damage?4:['coin','shot'].includes(k)?3:['kill','dash','heal','level','node','nova','storm','gate','guard','arc','exposed'].includes(k)?24:0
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
      let x=(i*153.2+t*(stage===2?88:stage===4?-21:17)+18*cos(i+t))%1280,y=(i*99.1+t*(stage===2?170:stage===4?-64:12))%720
      c.fillStyle = ['#fff8b7ad','#ffc776af','#a8e6fa99','#aefff5bc','#ffb350cb','#b8ffefbc','#ffe295cc'][stage]
      c.fillRect(x,y,stage===2?2:5,stage===2?8:3)
    }
    const pointers=[]
    const objectiveColor=o.contrast?'#fff':sun
    if(a.ship) this.sailing(a,p,pointers,o)
    if(stage===4) this.foundry(a,pointers,o)
    if(a.rifts){
      const boss=a.foes.find(f=>f.kind===3)
      for(let i=0;i<2;i++)if(a.rifts&(1<<i)){
        const {x,y}=p.nodes[i]
        const color=o.contrast?'#fff':sun
        c.save()
        c.beginPath();c.moveTo(x,y);c.lineTo(boss.x,boss.y-15)
        c.setLineDash([8,10]);c.strokeStyle='#cc8fff';c.lineWidth=3;c.stroke();c.restore()
        this.ring(x,y,68,shade,7,1,'#161336b8')
        this.ring(x,y,68,color,4)
        this.ring(x,y,58,'#aa7dfd',2)
        for(let j=0;j<6;j++){
          let angle=j*tau/6+(o.motion?t*.72:0)
          this.sprite(38,x+68*cos(angle),y+68*sin(angle),22)
        }
        this.sprite(33,x,y,72,i===0)
        pointers.push({x,y,id:33})
      }
    }
    if(stage<2)p.nodes.forEach(({x,y},i)=>{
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
    if(stage>=5){
      const f=a.foes.find(e=>e.kind===7||e.kind===8)
      if(f&&!f.delay){
        pointers.push({...f,id:stage===5?31:39})
        const beat=f.age%(stage===5?172:220)
        if(stage===5&&beat>=48&&beat<98){
          c.save();c.translate(f.x,f.y);c.rotate(f.heading)
          c.fillStyle='#ae163863';c.fillRect(0,-62,432,124)
          c.fillStyle='#ffd49a'
          for(const sign of [-1,1])c.fillRect(0,sign*60*(98-beat)/50,432,3)
          c.restore()
        }
        if(stage===6){
          if(beat<54)this.ring(f.x,f.y,86,sun,6,beat/54)
          for(let i=0;i<f.pattern;i++){
            const radius=(beat-54-i*48)*6
            if(radius<=0)continue
            this.ring(f.x,f.y,radius,'#af392eb0',32)
            this.ring(f.x,f.y,radius,sun,6)
          }
        }
      }
    }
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
    if(a.ship && !a.ready)depth.push(a.ship)
    depth.push(...a.foes,a)
    depth.sort((l,r)=>l.y-r.y)
    for(const obj of depth){
      const {x,y}=obj
      if(obj.rock){
        this.shadow(x,y+12,43); this.sprite(28,x,y-13,90)
        if(this.debug)this.ring(x,y,32,ice)
      } else if(obj===a) this.hero(a,t)
      else if(obj===a.ship){
        if(obj.y>=a.y && Math.hypot(obj.x-a.x,obj.y-a.y)<68)c.globalAlpha=.55
        this.skiff(obj,t)
        c.globalAlpha=1
      }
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
    for(const arc of a.arcs) {
      c.globalAlpha = min(1,arc.life/9)
      const dx=arc.endX-arc.x,dy=arc.endY-arc.y
      c.beginPath()
      c.moveTo(arc.x,arc.y-16)
      for(let i=1;i<=10;i++){
        const bend=i===10?0:sin(i*18.4+arc.life*.16)*.058
        c.lineTo(arc.x+i*dx/10+dy*bend,arc.y-16+i*dy/10-dx*bend)
      }
      c.lineWidth=11;c.strokeStyle='#2c4fda';c.stroke()
      c.lineWidth=6;c.strokeStyle=ice;c.stroke()
      c.lineWidth=2;c.strokeStyle='#fff';c.stroke()
      c.globalAlpha=1
    }
    this.particles(dt)
    if(this.debug){
      c.strokeStyle=ice;c.lineWidth=1
      c.strokeRect(85,104,1110,521)
      for(let f of a.foes)this.ring(f.x,f.y,[3,4,7,8].includes(f.kind)?57:26,rose)
      this.ring(a.x,a.y,17,ice)
    }
    if(!a.ready && stage===2 && !a.rifts) {
      const boss=a.foes.find(f=>f.kind===3)
      if(boss)pointers.push({...boss,id:20})
    }
    const occupied=[]
    if(halfX<640)for(let obj of pointers){
      const edge=halfX-36
      if(abs(obj.x-ox)<edge)continue
      const dir=obj.x<ox?-1:1,x=ox+dir*edge
      let y=clamp(obj.y,130,560)
      for(let slot=0;slot<9&&occupied.some(pos=>pos.dir===dir&&abs(pos.y-y)<54);slot++)y=y>505?130:y+55
      occupied.push({dir,y})
      this.ring(x,y,25,obj.color||sun,2,1,shade)
      this.sprite(obj.id,x,y,42)
      c.fillStyle=sun;c.beginPath();c.moveTo(x+dir*34,y);c.lineTo(x+dir*23,y-7);c.lineTo(x+dir*23,y+7);c.fill()
    }
    c.restore()
  }

  sailing(a,map,pointers,o) {
    if(a.ready)return
    const c=this.ctx,ship=a.ship, way=[...map.nodes,map.gate], next=way[ship.waypoint]
    const line=o.contrast?'#fff':sun
    c.save()
    c.beginPath()
    c.moveTo(ship.x,ship.y)
    for(let i=ship.waypoint;i<way.length;i++) c.lineTo(way[i].x,way[i].y)
    c.lineWidth=6;c.strokeStyle='#0c283782';c.stroke()
    c.setLineDash([9,12]);c.lineDashOffset=o.motion?-a.tick*.32:0
    c.lineWidth=3;c.strokeStyle=line;c.stroke()
    c.restore()
    for(let i=0;i<way.length;i++){
      const {x,y}=way[i],active=next===way[i]
      this.ring(x,y,active?22:14,shade,5,1,'#103f55')
      this.ring(x,y,active?22:14,i<ship.waypoint?ice:line)
      this.sprite(i===3?27:i<ship.waypoint?38:39,x,y,active?40:25)
    }
    const color=ship.moving?ice:line
    this.ring(ship.x,ship.y,152,'#132d40b5',5,1,ship.moving?'#5bfffa19':'#ffc34a1c')
    this.ring(ship.x,ship.y,152,color,2)
    for(let i=0;i<12;i++) {
      const z=i*tau/12
      c.fillStyle=color;c.fillRect(ship.x+152*cos(z)-3,ship.y+152*sin(z)-3,6,6)
    }
    pointers.push({...ship,id:48,color})
    for(const f of a.foes)if(f.kind===5){
      pointers.push({...f,id:50,color:rose})
      if(f.pattern>0){
        this.ring(f.x,f.y,95,rose,4,1,'#df203c44')
        this.ring(f.x,f.y,95*f.pattern/60,'#ffcd89',3,1,'#ff29404d')
      }else{
        c.save();c.setLineDash([6,7])
        c.strokeStyle='#fd6e62e0';c.lineWidth=3;c.beginPath()
        c.moveTo(f.x,f.y);c.lineTo(ship.x,ship.y);c.stroke();c.restore()
      }
    }
  }

  skiff(s,t) {
    const c=this.ctx,{x,y}=s
    this.shadow(x,y+10,46)
    if(s.moving){
      for(let i=0;i<5;i++){
        const q=(t*2+i/5)%1
        this.ring(x-36-q*42,y+q*5,3+q*5,'#bcfff7a1',2)
      }
    }
    if(s.flash%8>=4)c.filter='brightness(2.4)'
    this.sprite(48+Math.floor(t*7)%2,x,y-25+sin(t*4)*3,102)
    c.filter='none'
    c.fillStyle=shade;c.fillRect(x-30,y-85,60,12)
    for(let i=0;i<4;i++){
      c.fillStyle=i<s.hull?(s.hull===1?rose:ice):'#405270'
      c.fillRect(x-27+i*14,y-82,12,6)
    }
  }

  foundry(a,pointers,o) {
    const c=this.ctx, boss=a.foes.find(f=>f.kind===4)
    if(!boss)return
    if(boss.shielded){
      for(const f of a.foes)if(f.kind===6){
        c.save()
        c.beginPath();c.moveTo(f.x,f.y-12);c.lineTo(boss.x,boss.y-14)
        c.lineWidth=7;c.strokeStyle='#59243a99';c.stroke()
        c.setLineDash([15,11]);c.lineDashOffset=o.motion?-a.tick*.7:0
        c.lineWidth=3;c.strokeStyle=sun;c.stroke();c.restore()
        pointers.push({...f,id:52})
      }
    }else pointers.push({...boss,id:55})
    for(const beam of a.beams){
      c.save()
      if(beam.vertical) { c.translate(beam.position,0);c.rotate(tau/4) }
      else c.translate(0,beam.position)
      const len=beam.vertical?720:1280
      const active=beam.delay<=0
      c.fillStyle=active?'#ff4336d9':'#da14394f';c.fillRect(0,-42,len,84)
      c.fillStyle=o.contrast?'#fff':'#ff9959'
      for(const dir of [-1,1]){
        c.fillRect(0,dir*41-1,len,3)
        for(let x=0;x<len;x+=48){
          c.beginPath();c.moveTo(x,dir*38);c.lineTo(x+8,dir*30);c.lineTo(x+16,dir*38);c.fill()
        }
      }
      const inset=active?0:beam.delay/72*42
      c.fillStyle=active?'#fffecf':sun
      if(active)c.fillRect(0,-13,len,26)
      else for(const dir of [-1,1])c.fillRect(0,dir*inset-1,len,2)
      c.restore()
    }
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
    if(a.trip.tideShield && !a.shieldCd){
      this.ring(x,y-22,45,'#9cfff4c7',2,1,'#57e2ff17')
      this.sprite(53,x-31,y-50,26)
    }
    const ax=x+cos(a.aim)*43,ay=y-15+sin(a.aim)*43
    this.halo(ax,ay,19,'#59fffea9')
    this.sprite(38,ax,ay,24,false,t*1.4)
    if(a.trip.perks[5])this.sprite(37,x+60*cos(a.tick*.043),y-15+42*sin(a.tick*.043),46)
  }

  monster(f,t,a) {
    const {x,y,kind:k} = f, c=this.ctx, boss=[3,4,7,8].includes(k)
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
    const size=[63,72,74,166,154,66,84,172,156][k], z=y-(boss?34:19)+sin(t*5+f.id)*4
    if(boss) this.halo(x,z,113,a.enraged?'#ff265b98':'#9745fd88')
    if(f.flash>0)c.filter='brightness(2.6)'
    if(k>=7){
      const frame=2*(k-7)+Math.floor(f.age/11)%2
      c.drawImage(this.atlas,frame*64,288,64,64,round(x-size/2),round(z-size/2),size,size)
    }else if(k===4){
      c.drawImage(this.atlas,Math.floor(f.age/8)%4*64,224,64,64,round(x-size/2),round(z-size/2),size,size)
      if(f.shielded){
        this.ring(x,z,85,sun,3,1,'#ffba3023')
        this.sprite(34,x,z+52,42)
      }
    }else if(k===5){
      this.sprite(50+Math.floor(f.age/6)%2,x,z,size,cos(f.heading)<0)
      if(f.pattern>0)this.sprite(54,x,z-50,29)
    }else if(k===6){
      this.halo(x,z,51,'#ffab3380')
      this.sprite(52,x,y-23,size)
    }else this.sprite(8+k*4+Math.floor(f.age/(k===0?5:8))%4,x,z,size,x<a.x,k===1?f.age*.025:0)
    if(f.flash>0)c.filter='none'
    if(k===3&&f.shielded){
      this.ring(x,z,85,'#ba99ff',4,1,'#774cff45')
      this.sprite(34,x,z+48,51)
    }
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
