// Floating shipyard and foundry. The deck is kept quieter than the cliffs and machinery.
import { surface, rand, pal, mix } from './ink.mjs'
const { sin, cos, PI, round, hypot } = Math
for (const forge of [false,true]) {
    const { dot, read, line, rect, poly, ellipse, save } = surface(640,360)
    const [sky,mist,ink,deep,shade,floor,tile,bright,metal,glow,fire,light] = pal(forge
        ? '311837 d34b41 160f25 31213a 443047 654459 865861 bc7b63 593343 dc4630 ff912e ffdfa3'
        : '356494 b6f8e4 122343 153d57 195a6c 297a83 489296 81c1bd 9e5c52 41dfdb ffaa4d fff4b0')
    function ring(x,y,r,c) {
        for(let a=0;a<PI*2;a+=.67/r)dot(x+r*cos(a),y+r*sin(a),c)
    }
    function cog(x,y,r,body,trim) {
        for(let i=0;i<16;i++){
            const p=i*PI/8
            const tooth=[[r,-.085],[r+5,-.06],[r+5,.06],[r,.085]]
            poly(body,...tooth.flatMap(([d,a])=>[round(x+cos(p+a)*d),round(y+sin(p+a)*d)]))
        }
        ellipse(x,y,r,r,body)
        ring(x,y,r-2,trim);ring(x,y,r-6,ink)
        ellipse(x,y,r-7,r-7,deep)
        for(let i=0;i<8;i++){
            const p=i*PI/4
            for(let j=-2;j<=2;j++)line(x,y+j,x+cos(p)*(r-6),y+sin(p)*(r-6)+j,body)
        }
        ellipse(x,y,7,7,body);ring(x,y,6,trim);ellipse(x,y,3,3,ink)
    }
    for(let y=0;y<360;y++)rect(0,y,640,1,mix(sky,mist,y/385))
    for(let i=0;i<320;i++){
        let x=rand(640),y=rand(360),r=rand(23)+4
        ellipse(x,y,r,round(r*.44),mix(sky,mist,.16+rand(6)/10))
    }
    // Below the island, a chain of dams or furnace chimneys in receding silhouette.
    for(let i=0;i<48;i++){
        let x=rand(640),h=rand(36),w=7+rand(15),c=mix(sky,deep,rand(9)*.1)
        rect(x,h,w,54,c);rect(x-1,h-2,w+2,3,c)
        if(forge)for(let j=0;j<3;j++)rect(x+2,h+6+j*5,w-4,1,glow)
        else poly(c,x,h,x+w/2,h-10,x+w,h)
    }
    for(let x=28;x<610;x+=18) {
        const h=rand(22)+22
        rect(x,310,19,h,ink);rect(x+1,310,12,h-3,deep);rect(x+1,310,4,h-5,shade)
        if(x%3===1){
            rect(x+1,318,13,45,glow)
            for(let k=0;k<4;k++)rect(x+2+3*k,319+rand(7),2,rand(33)+7,k%2?bright:fire)
        }
    }
    rect(24,36,592,289,ink);rect(27,38,586,284,deep);rect(33,40,574,280,metal)
    rect(36,44,568,272,ink)
    for(let y=46;y<315;y++)for(let x=38;x<603;x++){
        let a=(x+Math.floor(y/22)*17)%42,b=y%22
        let k=cos(x*.039+sin(y*.05))+sin((x+y)*.025)+sin(y*.117-x*.067)*.32
        let tone=mix(floor,k>0?tile:shade,Math.abs(k)*.18)
        if(forge){
            if(a===0||b===0)tone=shade
            else if(b===1||a===1)tone=mix(tone,tile,.75)
            else if((a===4||a===38)&&(b===4||b===18))tone=shade
            if(((x+y)%110)<4)tone=mix(tone,bright,.09)
        }else{
            if(a===0||b===0)tone=mix(tone,shade,.35)
            if(b===1)tone=mix(tone,tile,.55)
            if(k>1.18&&rand(24)===0)tone=bright
        }
        if(rand(14)===1)tone=mix(tone,rand(2)?tile:shade,.38)
        if(x<53||x>586||y<55||y>304)tone=mix(tone,deep,.31)
        dot(x,y,tone)
    }
    function channel(x,y,w,h){
        rect(x-3,y-3,w+6,h+6,deep);rect(x-1,y-1,w+2,h+2,metal)
        rect(x,y,w,h,forge?glow:shade)
        for(let i=0;i<w*h/7;i++)rect(x+rand(w-2),y+rand(h),2,1,forge?(rand(3)?fire:light):tile)
    }
    if(forge) {
        for(let y of [63,290])channel(48,y,544,6)
        for(let x of [60,574])channel(x,60,6,240)
        for(let x of [113,320,527]){
            let y=x===320?84:157
            for(let r of [28,31,35])ring(x,y,r,mix(tile,bright,.4))
            for(let j of [-1,1])for(let i=0;i<3;i++)rect(x+j*38-1,y-8+i*7,4,3,bright)
        }
        for(let r of [43,49,67,71,89,91])ring(320,171,r,r%3?tile:bright)
        for(let i=0;i<24;i++){
            let t=i*PI/12,px=cos(t),py=sin(t)
            for(let d of [-.02,0,.02])line(320+cos(t+d)*69,171+sin(t+d)*69,320+px*86,171+py*86,shade)
        }
        for(let i=0;i<3;i++) {
            let a=PI/6+2*i*PI/3
            poly(shade,320+45*cos(a),171+45*sin(a),320+42*cos(a+2.09),171+42*sin(a+2.09),320,171)
        }
        poly(tile,320,133,333,174,320,196,307,174)
        poly(bright,320,133,320,178,307,174)
    }else{
        // Brass mooring rings and two wave mosaics painted into the stone.
        for(let y of [65,295])for(let x=48;x<=590;x++){
            for(let d of [0,4,7]){
                let yy=y+5*sin(x/15)+d-4
                dot(x,yy,d===0?bright:tile)
            }
        }
        for(let x of [52,577])channel(x,61,10,236)
        for(let r of [48,50,65,71])ring(320,180,r,r===50?bright:tile)
        for(let j=0;j<2;j++)for(let i=0;i<8;i++){
            let t=i*PI/4+j*PI/8
            let [x,y]=[320+cos(t)*63,180+sin(t)*63]
            line(320+cos(t)*55,180+sin(t)*55,x,y,bright)
        }
        for(let [x,y] of [[185,88],[324,266],[462,100]])for(let r of [20,23])ring(x,y,r,bright)
        for(let i=0;i<340;i++){
            let x=rand(510)+65,y=rand(212)+75
            if(cos(x*.046+y*.15)<.78)continue
            rect(x,y,rand(7)+2,1,tile)
        }
        poly(tile,278,190,362,190,346,204,294,204)
        poly(bright,321,139,348,183,321,183)
        poly(tile,315,154,315,183,289,183)
    }
    for(let x=38;x<=602;x++)for(let y=46;y<314;y++){
        let k=(x+y*.47)%176
        if(k<41||k>54&&k<63)dot(x,y,mix(read(x,y),light,k<41?.062:.035))
    }
    function bollard(x,y) {
        rect(x-5,y-13,11,20,ink);rect(x-4,y-12,9,17,metal)
        rect(x-4,y-12,3,17,bright);rect(x-4,y-5,9,2,deep)
        for(let h of [-13,0]){
            rect(x-7,y+h,15,4,ink);rect(x-6,y+h,13,2,fire);rect(x-5,y+h,7,1,light)
        }
    }
    function lamp(x,y) {
        for(let [r,c] of [[22,fire],[15,light],[8,fire]])for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++){
            let d=hypot(i,j)
            if(d<r)dot(x+i,y+j,mix(read(x+i,y+j)||deep,c,(1-d/r)*.46))
        }
        rect(x-6,y-7,13,15,ink);rect(x-5,y-5,11,10,fire);rect(x-3,y-4,6,8,light)
        rect(x-7,y-7,15,2,metal);rect(x-6,y-7,9,1,bright);rect(x-7,y+6,15,2,metal)
    }
    for(let y of [44,322]) {
        for(let x=40;x<600;x+=40) {
            if(forge){
                rect(x,y-9,40,9,ink);rect(x,y-8,40,6,metal);rect(x,y-7,40,1,bright)
                for(let k=0;k<5;k++)line(x+4+6*k,y-3,x+7+6*k,y-7,deep)
            }else for(let j=0;j<40;j++){
                let yy=y-10+7*sin(j*PI/40)
                rect(x+j,yy,1,3,ink);dot(x+j,yy,light)
            }
            bollard(x,y)
        }
        bollard(600,y)
        for(let x of [80,200,440,560])lamp(x,y-20)
    }
    for(let x of [30,610])for(let j=0;j<7;j++){
        let y=59+j*40
        rect(x-6,y,13,40,ink);rect(x-5,y,10,40,metal);rect(x-3,y,2,40,bright)
        bollard(x,y)
        if(j%2===1)lamp(x,y+13)
    }
    if(forge){
        for(let x of [31,609])for(let y of [39,169,319]){
            cog(x,y,y===169?19:28,metal,fire);lamp(x,y)
        }
        for(let x of [146,494])for(let y of [26,339])cog(x,y,20,shade,bright)
    }else{
        for(let x of [36,604,144,496])for(let y of [50,332]){
            let dir=x<320?1:-1
            poly(ink,x-8,y,x+8,y,x+5,y-35,x-5,y-35)
            for(let j=0;j<4;j++)rect(x-5,y-33+j*8,11,7,j%2?metal:light)
            rect(x-8,y-32,17,4,deep);lamp(x,y-36)
            line(x,y-43,x,y-56,ink)
            poly(0xe44944,x+dir,y-54,x+dir*22,y-51,x+dir*14,y-48,x+dir*19,y-44,x+dir,y-46)
        }
        for(let j=0;j<130;j++){
            let x=rand(2)?rand(32):rand(32)+608,y=rand(340)+10
            ellipse(x,y,rand(9)+3,7,deep);ellipse(x,y-3,7,6,shade)
            for(let k=0;k<9;k++)rect(x+rand(12)-6,y-rand(7)-3,3,2,rand(4)?tile:glow)
        }
    }
    save(forge?'forge':'docks')
}
