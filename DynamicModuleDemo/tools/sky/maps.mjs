import {surface, rand, pal, mix} from './ink.mjs'

const names=['meadow','harbor','zenith','reef','belfry']
const W=640,H=360
const sin=Math.sin,cos=Math.cos,pi=Math.PI
for(let zone=0;zone<5;zone++){
    const {dot,read,rect,ellipse,poly,line,save}=surface(W,H)
    const [sky,mist,dark,edge,light,floor,shade,shine,accent,bright]=pal([
        '56a8ca ffe5b8 193047 577281 e3d39a 6eae75 367665 aacd75 fdf3b5 f5a346',
        '974971 ffd08c 39253a 643444 f7bd58 b86643 7a3f3c dc8a50 ffb84f fdf1b3',
        '191938 6c4390 141732 3c3a74 a589ce 39376a 242754 55508a 5fd6ed efbb65',
        '28698d a6f6e4 112442 176078 99dbdc 318394 175771 54b6bc a9ffe8 f9aa99',
        '493456 f19861 271e30 76503b ffc66d 735046 452d36 a67555 ffd68a ff9a58'
    ][zone])
    function star(x,y,s,c){rect(x-s,y,2*s+1,1,c);rect(x,y-s,1,2*s+1,c)}
    function ring(x,y,r,c,step=1){
        for(let j=0;j<r*8;j+=step)dot(x+sin(pi*j/(r*4))*r,y+cos(pi*j/(r*4))*r,c)
    }
    // Clouds below the crumbled ledge.
    for(let y=0;y<H;y++)rect(0,y,W,1,mix(sky,mist,y/H))
    for(let j=0;j<280;j++){
        let x=rand(W),y=rand(H),r=rand(26)+7
        ellipse(x,y,r,Math.floor(r*.56),mix(sky,mist,rand(6)/10+.25))
        if(zone===2)star(x,y,rand(2),light)
    }
    for(let x=30;x<610;x+=16){
        let h=20+rand(22)
        rect(x,305,16,h,dark);rect(x,305,rand(6)+4,h,edge)
        rect(x,320,15,5,edge)
        if(zone===0 && rand(5)===1)rect(x+4,323,rand(5)+3,40,sky)
    }
    rect(29,40,582,282,dark)
    rect(32,40,576,278,edge)
    rect(36,44,568,271,shade)
    for(let y=45;y<315;y++)for(let x=37;x<604;x++){
        let n=sin(x*.043+sin(y*.08))*cos(y*.051)+sin((x+y)*.025)+sin(y*.114-x*.089)*.35
        let c=zone===0?(n>1.12?mix(floor,shine,.46):n<-.96?mix(floor,shade,.27):floor):floor
        if(zone===1){
            let a=(x+Math.floor(y/11)*53)%96,b=y%11
            c=mix(floor,(Math.floor(x/96)+Math.floor(y/11))%2?shine:shade,(a%13)*.008+Math.sin(a*.1)*.05+.095)
            if(a===0||b===0)c=shade
            else if(b===1)c=mix(shine,floor,.5)
            else if((a===3||a===93)&&b===5)c=dark
        }
        if(zone===2){
            let a=(x+Math.floor(y/27)*23)%46,b=y%27
            c=mix(floor,shine,(a+b)/230)
            if(a===0||b===0)c=shade
            else if(b===1)c=shine
        }
        if(rand(13)===0)c=mix(c,rand(2)?shade:shine,.18)
        if(x<46||y<53||x>595||y>306)c=mix(c,shade,.44)
        dot(x,y,c)
    }
    if(zone===0){
        // Broken tiles embedded in moss, grass tufts, paired flowers.
        for(let j=0;j<580;j++){
            let x=48+rand(33)*16, y=60+rand(19)*13
            if(sin(x*.05)+cos(y*.073)<.85)continue
            rect(x,y,15,11,mix(floor,light,.48));rect(x+1,y,12,1,mix(floor,accent,.48))
            rect(x+1,y+11,13,1,mix(floor,shade,.58))
        }
        for(let j=0;j<930;j++){
            let x=45+rand(548),y=55+rand(251)
            for(let i=0;i<4;i++){
                let a=x+rand(7),b=y+rand(3)
                line(a,b,a+1,b-rand(3),rand(2)?shine:mix(shade,floor,.47))
            }
            if(rand(6)===0){dot(x,y-1,accent);dot(x+1,y,bright);dot(x+3,y-2,accent)}
        }
    }
    let metal=mix(floor,bright,zone===2?.55:.48)
    for(let r of [51,53,75,88,90])ring(320,180,r,metal)
    for(let i=0;i<48;i++){
        let a=i*pi/24, u=cos(a),v=sin(a)
        line(320+76*u,180+76*v,320+82*u,180+82*v,metal)
        if(i%6)continue
        let points=[[0,i%12?47:68],[.46,16],[-.46,16]].map(([offset,r])=>[Math.round(320+r*cos(a+offset)),Math.round(180+r*sin(a+offset))])
        poly(mix(floor,shade,.48),...points.flat())
        poly(metal,...points[0],...points[1],320,180)
    }
    ellipse(320,180,14,14,shade);ring(320,180,14,metal);star(320,180,10,accent)
    if(zone===3){
        for(let j=0;j<460;j++){
            const x=rand(518)+57,y=rand(234)+58
            for(let i=0;i<18;i++)dot(x+i,y+2*sin(i*.25),mix(floor,accent,.22))
            if(j%10===0)ring(x,y,rand(5)+2,shine)
        }
    }
    if(zone===4){
        for(let x of [135,505])for(let y of [103,257]){
            for(let r of [32,36,41])ring(x,y,r,shine)
            for(let j=0;j<12;j++){
                let a=j*pi/6
                line(x+cos(a)*25,y+sin(a)*25,x+cos(a)*31,y+sin(a)*31,light)
            }
            line(x,y,x-12,y-16,metal);line(x,y,x+12,y-2,metal)
            star(x,y,4,accent)
        }
    }
    // Diagonal shafts across the deck.
    for(let x=38;x<604;x++)for(let y=45;y<315;y++){
        let k=(x+y*.45)%220
        let t=k<56?.076:k>64&&k<77?.05:0
        if(t)dot(x,y,mix(read(x,y),zone===2?accent:light,t))
    }
    function block(x,y){
        rect(x,y,15,10,dark);rect(x,y,14,7,edge);rect(x,y,2,7,light)
        rect(x,y,14,2,light);dot(x+11,y+5,dark)
        if(zone===1)rect(x+6,y+3,2,2,bright)
    }
    for(let i=0;i<36;i++){
        block(33+16*i,38-rand(3));block(33+16*i,312+rand(3))
    }
    function shrub(x,y,r){
        let palette=pal(['113942 145650 237957 41945b 85be58 cce26a','50223c 832d3e a94537 d86533 f3933a ffc357','1c1640 312259 543580 803ea0 b554b8 ed91d8','112d54 286579 338f94 62c6b3 f97e87 ffb08e','2b1e38 56314c 8b4354 ad6243 dc8849 ffca6d'][zone])
        for(let k=0;k<14;k++){
            let a=x+rand(2*r)-r,b=y+rand(r)-r/2,d=3+rand(8)
            ellipse(a,b,d,d,palette[0])
            ellipse(a,b-3,d,d,palette[1+rand(2)])
            for(let q=0;q<22;q++){
                let t=rand(2*d)-d
                rect(a+t,b-Math.sqrt(d*d-t*t)-rand(5),rand(4)+1,rand(2)+1,palette[2+rand(4)])
            }
        }
    }
    function tower(x,y){
        let h=24+rand(11)
        rect(x-6,y-h,13,h,dark);rect(x-5,y-h,9,h,edge);rect(x-4,y-h,3,h,light)
        for(let k of [0,-4,-h+4,-h])block(x-7,y+k)
        rect(x-1,y-19,4,10,dark);rect(x,y-18,2,6,accent)
        if(zone===2)poly(accent,x-5,y-h,x,y-h-16,x+4,y-h,x,y-h+4)
        else{
            line(x,y-h,x,y-h-20,dark)
            poly(0xb53839,x,y-h-19,x+22,y-h-16,x+15,y-h-12,x+18,y-h-7,x,y-h-9)
            line(x,y-h-18,x+18,y-h-16,bright)
        }
    }
    for(let i=0;i<18;i++){
        block(23,40+i*16);block(604,40+i*16)
        if(i%3===0)for(let x of [18,622])shrub(x,50+i*16,13)
    }
    for(let j=0;j<28;j++){
        let x=rand(600)+19
        if(Math.abs(x-320)>64)shrub(x,rand(2)?334:30,19)
    }
    for(let x of [34,604]) for(let y of [66,190,310])tower(x,y)
    for(let x of [98,216,424,542]){tower(x,37);tower(x,349)}
    for(let x of [22,596])for(let y of [56,321])shrub(x,y,24)
    save(names[zone])
}
