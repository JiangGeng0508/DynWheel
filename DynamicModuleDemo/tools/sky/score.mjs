/** Four original seamless arrangements. Run with Node and ffmpeg to rebuild. */
import {spawnSync} from 'node:child_process'
import {fileURLToPath} from 'node:url'
import {rand} from './ink.mjs'

const pieces=[
    // bpm, tonal center, eight bass degrees, eight four-beat melodic phrases
    ['theme',86,50,[0,4,5,3,0,2,3,4],
        ['4..2.103','5.46..2.','7..645.2','3...1.2.','4..274.5','6.4..2.1','0.3.52.1','2..1..6.']],
    ['meadow',109,55,[0,1,5,3,2,3,0,4],
        ['024.35.4','1..3.65.','42.075.2','31..5.4.','2.46..8.','75.32.1.','024..72.','14.26.4.']],
    ['harbor',124,48,[5,3,1,4,5,2,3,4],
        ['2.572.45','3.510..3','1.635.31','4.6.421.','5.709.87','64.26..4','5.31.53.','142.6.42']],
    ['zenith',139,46,[5,3,2,1,5,6,3,2],
        ['5.2.57.9','8.53.73.','426.42.1','36.14.3.','5.2.979.','6.81.64.','35.31.53','42.642.4']]
]
const rate=32000, tau=Math.PI*2
for(const [name,bpm,base,bass,melody] of pieces){
    const beat=60/bpm,total=Math.round(64*beat*rate)
    const track=new Float32Array(total*2)
    const energy=pieces.findIndex(v=>v[0]===name)
    const scale=[0,2,4,5,7,9,11]
    const hz=n=>440*2**((base+scale[(n+70)%7]+12*Math.floor(n/7)-69)/12)
    function note(time,n,len,gain,kind,pan=0){
        const start=Math.round(time*beat*rate),duration=len*beat
        let l=gain*Math.sqrt(.5-pan*.5),r=gain*Math.sqrt(.5+pan*.5)
        let freq=tau*hz(n), prev=0
        for(let i=0;i<duration*rate;i++){
            let t=i/rate,p=freq*t,v=0,env=Math.min(1,t*100,(duration-t)*14)
            switch(kind){
                case 'bells':
                    v=(Math.sin(p)+.27*Math.sin(p*2.002)+.13*Math.sin(p*3.994)*Math.exp(-8*t))*Math.exp(-3*t)
                    break
                case 'harp':
                    v=(Math.sin(p)+Math.sin(p*2)*.34+Math.sin(p*3)*.23+Math.sin(p*5)*.055)*Math.exp(-6*t)
                    break
                case 'bow':
                    v=(Math.sin(p)+Math.sin(p*.995)+Math.sin(p*2.004)*.31)*.47*Math.min(1,t*3,(duration-t)*2)
                    break
                case 'pipe':
                    v=Math.sin(p+.12*Math.sin(32*t)+.22*Math.sin(p))*Math.min(t*14,1)*Math.exp(-1.85*t)
                    break
                case 'bass':
                    v=(Math.sin(p)*.9+Math.sin(2*p)*.29)*Math.exp(-2*t)
                    break
                case 'kick':
                    v=Math.sin(306*t+20*(1-Math.exp(-30*t)))*Math.exp(-11*t)
                    break
                case 'hat':{
                    let s=rand(2000)/1000-1
                    v=(s-prev)*Math.exp(-48*t);prev=s;break
                }
                case 'rim':
                    prev+=.42*(rand(2000)/1000-1-prev)
                    v=(prev+Math.sin(1088*t)*.42)*Math.exp(-21*t)
                    break
            }
            let j=(i+start)%total*2
            track[j]+=v*l*env;track[j+1]+=v*r*env
        }
    }
    for(let bar=0;bar<16;bar++){
        let t=bar*4,b=bass[bar%8]
        for(let j of [0,2,4,8])note(t,b+j,4.62,.053,'bow',.2-j*.09)
        for(let j=0;j<8;j++){
            let pos=t+j*.5
            let key=melody[bar%8][j]
            if(key!=='.'){
                let n=Number(key)+7
                if(bar>=8 && j===6)n+=2
                note(pos,n,1.75,.105,energy<2?'bells':'pipe',.13)
                if(bar>=8)note(pos,n-7,1.4,.07,'harp',-.25)
            }
            if(energy || j%2===0)note(pos,b+[0,4,7,9,4,7,2,4][j],.97,.065,'harp',-.42)
            if(j===0||j===4||energy>1&&j===7)note(pos,b-7,j===7?.48:1.85,.135,'bass')
            if(!energy)continue
            if(j===0||j===4||energy>1&&j===3||energy===3&&j===6)note(pos,0,.72,.21,'kick')
            if(j===2||j===6)note(pos,0,.5,.104,'rim',.08)
            if(j%2||energy>1)note(pos,0,.27,.019,'hat',.34)
        }
    }
    const wet=track.slice()
    for(let i=0;i<total*2;i++){
        for(let [delay,amount] of [[.75,.148],[1.5,.072],[.29,.051]]){
            let j=(i+2*total-2*Math.round(delay*rate*beat))%(total*2)
            wet[i]+=track[j^1]*amount
        }
    }
    const output=fileURLToPath(new URL('../../Host/modules/sky/'+name+'.mp3',import.meta.url))
    const proc=spawnSync('ffmpeg',['-loglevel','error','-y','-f','f32le','-ar',String(rate),'-ac','2','-i','pipe:0',
        '-map_metadata','-1','-b:a','112k','-write_xing','1',output],{input:Buffer.from(wet.buffer)})
    if(proc.status!==0)throw Error(proc.stderr?.toString()||'ffmpeg unavailable')
    let peak=0,sq=0
    for(let s of wet){peak=Math.max(peak,Math.abs(s));sq+=s*s}
    console.log(name, (total/rate).toFixed(2)+'s, peak '+peak.toFixed(2)+', RMS '+(10*Math.log10(sq/wet.length)).toFixed(1)+' dB')
}
