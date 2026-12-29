import {surface,rand,mix,pal} from './ink.mjs'
import {fox} from './atlas.mjs'
const g=surface(640,360)
const {dot,rect,line,poly,ellipse,read}=g
const [navy,blue,azure,peach,sun,glow,dark,violet,slate]=pal('10132f 223c6b 3c7d9d fda674 fff4b0 ffda80 11182d 544576 43718b')
const sky=pal('0c1335 163165 346198 5e9bb7 f7a37d ffbe7a ffda99 e59a90 795480')
const {sin,cos,abs,hypot,floor,sqrt}=Math
for(let y=0;y<360;y++)for(let x=0;x<640;x++){
    let a=(y+rand(4))*7.94/364,k=floor(a)
    let c=mix(sky[k],sky[k+1],floor((a-k)*9)/9)
    let d=hypot(x-382,y-180)
    c=mix(c,glow,Math.max(0,1-d/168)**2*.8)
    if(d<45)c=d<39?sun:mix(sun,c,.62)
    dot(x,y,c)
}
for(let i=0;i<385;i++){
    let x=rand(640),y=rand(113),s=rand(15)===0?2:0
    let c=mix(sun,read(x,y),rand(7)/10)
    rect(x,y-s,1,1+2*s,c);rect(x-s,y,1+2*s,1,c)
}
for(let i=0;i<9;i++){
    let x=rand(640),y=rand(105)
    for(let j=0;j<58;j++){if(y-.4*j<1||x+j>=640)break;dot(x+j,y-.4*j,mix(read(x+j,Math.round(y-.4*j)),sun,(58-j)*.009))}
}
function cloud(x,y,w,h,colors) {
    const [base,shade,top,frost]=colors
    for(let i=0;i<23;i++){
        let dx=rand(w)-w/2,r=Math.round((w/2-abs(dx))*.28)+rand(9)+3
        let px=x+dx,py=Math.round(y-h*Math.sqrt(1-(2*dx/w)**2)*rand(10)*.1)
        ellipse(px,py-r*.19,r,r,frost)
        ellipse(px,py,r+1,r,top)
        ellipse(px+4,py+4,r,r,shade)
        ellipse(px+6,py+9,r,r,base)
        rect(px-r,py+1,2*r,y-py+1,base)
        for(let j=0;j<3;j++)rect(px+r-6,py+rand(r),rand(23),1,shade)
    }
    for(let i=0;i<12;i++)rect(x+rand(w)-w*.6,y+rand(14),rand(w*.7)+3,rand(2)+1,base)
}
const far=pal('cd8690 e59c91 ffb481 ffe3a8'),mid=pal('726099 966f98 e99b95 ffd397'),near=pal('29436a 494e85 736698 dc8f98')
for(let [x,y,w,h] of [[266,174,120,23],[467,172,74,9],[566,148,95,11],[621,144,102,46],[389,213,125,14]])cloud(x,y,w,h,far)
for(let x=36;x<680;x+=63)cloud(x,229+rand(28),97,rand(15)+10,mid)
for(let x=0;x<665;x+=47)cloud(x,296+rand(22),99,rand(36)+19,near)
function flag(x,y,w,c){
    line(x,y,x,y+w*2,dark)
    poly(c,x,y,x+w,y+2,x+w*2,y-1,x+w*2-3,y+3,x+w*2,y+5,x+w,y+8,x,y+6)
    line(x,y,x+w,y+2,glow)
}
function island(x,y,w,c,land,roof){
    for(let i=-w;i<=w;i+=2){
        let h=4+Math.round((1-abs(i)/w)*w*.84)+rand(7)
        rect(x+i,y,2,h,c)
        if(rand(4)===0)rect(x+i,y+1,2,Math.round(h*.78),land)
        rect(x+i,y-rand(5),2,5,land)
        if(rand(5)===0)rect(x+i,y-rand(10),2,9,c)
    }
    for(let i=0;i<6;i++){
        let u=x+rand(w)-w/2,h=rand(w)+6
        rect(u,y-h,7,h,c);rect(u,y-h,2,h,land)
        poly(roof,u-2,y-h,u+3,y-h-rand(16)-4,u+8,y-h)
        for(let j=5;j<h;j+=8)rect(u+4,y-h+j,1,3,glow)
    }
    if(w>22){
        for(let k of [-1,1]){
            let a=x+k*Math.round(w*.68)
            for(let i=0;i<6;i++){
                let h=30+rand(73)
                for(let j=0;j<h;j++)dot(a+i,y+j,mix(i%2?0x87d4db:0xbdf4df,slate,j/h))
            }
        }
        flag(x+2,y-w-20,6,0xba423c)
    }
}
island(397,228,19,0xae7280,0xc88782,0x9d6476)
island(593,208,39,0x39385e,0x755071,0x4a395e)
island(287,210,35,0x324265,0x5b567a,0x333562)
island(319,254,11,0x494565,0x5e5873,violet)
for(let i=0;i<9;i++){
    let x=322+rand(108),y=145+rand(53)
    line(x,y,x+3,y+2,violet);line(x+3,y+2,x+6,y-1,violet)
}
// The flagship. Gold seams, a gimballed keel, gas cells, pennants and nacelles.
function ship(x,y) {
    const [brass,bronze,hull,ruby,maroon,teal]=pal('f5ab45 a54c30 252036 d54132 782037 207583')
    for(let i of [-52,-25,4,38,52]){
        line(x+i,y,x+i*.72,y+60,hull)
        line(x+i,y,x-i*.57,y+51,hull)
    }
    poly(maroon,x+45,y-9,x+85,y-25,x+79,y-7,x+66,y+1,x+81,y+12,x+78,y+18,x+35,y+10)
    line(x+45,y-10,x+85,y-25,brass)
    for(let i=-66;i<=66;i++){
        let t=sqrt(1-(i/66)**2),r=Math.round(t*29)
        for(let j=-r;j<=r;j++){
            let k=j/(r||1)
            const stripe=abs(i)>52||abs(i+26)<6||abs(i-35)<5
            let c=stripe?[maroon,ruby,bronze,maroon,hull]:[glow,0xffeda9,0xf5bb6e,0xc76d42,0x673348]
            dot(x+i,y+j,c[k<-.92?0:k<-.31?1:k<.2?2:k<.64?3:4])
        }
    }
    for(let k of [-.98,-.78,-.52,-.16,.23,.59,.79,.97]){
        let r=sqrt(1-k*k)
        for(let j=-28;j<=28;j++)dot(x+66*k+sin((j+28)*.056)*3,y+j*r,j<0?bronze:hull)
    }
    for(let j of [-10,7,18])for(let i=-65;i<=65;i++)
        dot(x+i,y+sqrt(1-(i/66)**2)*j,j<0?brass:bronze)
    ellipse(x-67,y,4,7,hull);rect(x-70,y-4,2,8,brass);line(x-79,y,x-66,y,brass)
    rect(x-12,y-36,17,7,hull);rect(x-10,y-36,10,2,brass);flag(x-3,y-51,11,ruby)
    ellipse(x+4,y,15,15,hull);ellipse(x+4,y,14,14,brass);ellipse(x+4,y,12,12,teal)
    poly(sun,x+4,y-12,x+7,y-3,x+15,y,x+7,y+3,x+4,y+12,x+1,y+3,x-7,y,x+1,y-3)
    poly(hull,x-55,y+41,x-27,y+45,x+39,y+45,x+44,y+39,x+36,y+55,x+19,y+62,x-24,y+61)
    line(x-55,y+41,x-24,y+61,brass);line(x-24,y+61,x+19,y+62,brass)
    rect(x-32,y+47,70,3,bronze);rect(x-32,y+46,70,1,glow)
    rect(x+8,y+33,21,13,hull);rect(x+4,y+33,28,2,ruby)
    for(let i=0;i<4;i++)rect(x+10+i*5,y+37,3,4,glow)
    for(let i=0;i<8;i++)rect(x-23+i*7,y+52,3,3,sun)
    for(let k of [-1,1]){
        let q=x+k*39
        ellipse(q,y+49,8,5,hull);rect(q-5,y+46,10,2,brass)
        line(q+k*8,y+39,q+k*8,y+59,hull)
    }
    flag(x+45,y+20,10,ruby)
}
ship(477,85)
// Foreground promontory and lookout
poly(dark,328,360,371,311,412,292,460,274,512,275,578,250,640,215,640,360)
for(let j=0;j<500;j++){
    let x=354+rand(288), y=303-(x-391)*.29+rand(68)
    rect(x,y,rand(20),rand(14),[0x272541,0x17223b,0x343052][rand(3)])
}
for(let i=0;i<9;i++){
    let x=411+24*i,y=279-(i>5?i*3:0)
    rect(x,y,23,24,dark);rect(x,y,22,17,0x423857);rect(x,y,4,17,0x805067)
    poly(0xb3736d,x,y,x+9,y-6,x+29,y-6,x+22,y)
    line(x,y,x+9,y-6,glow)
}
g.stamp(fox(0),417,187,3,true)
for(let i=0;i<200;i++){
    let x=340+rand(305),y=323-.27*(x-340)+rand(41)
    if(x>408&&x<520&&y<285)continue
    line(x,y,x+rand(11)-4,y-12-rand(14),rand(2)?0x14243e:0x1d4051)
    if(rand(4)===0){ellipse(x,y-13,2,2,0xe2603a);dot(x,y-14,glow)}
}
for(let i=0;i<50;i++){
    let x=rand(640),y=rand(360)
    if(x<315||x>615)ellipse(x,y,rand(3),1,glow)
}
for(let y=0;y<360;y++)for(let x=0;x<640;x++){
    let t=Math.min(.87,Math.max(0,(345-x)/194)*.69+Math.max(0,(y-278)/83)*.38)
    dot(x,y,mix(read(x,y),0x09152f,t))
}
g.save('cover')
