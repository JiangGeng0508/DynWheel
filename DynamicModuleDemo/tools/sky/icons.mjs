import {atlas,sprite} from './atlas.mjs'
import {colors,surface} from './ink.mjs'
const [ink,navy,slate,grey,ice,cream,gold,orange,red,wine,glow,mint,jade,deep,purple,pink]=colors
function star(g,x,y,r,c){
    g.poly(c,x,y-r,x+2,y-2,x+r,y,x+2,y+2,x,y+r,x-2,y+2,x-r,y,x-2,y-2)
}
sprite(32,g=>{star(g,16,16,13,orange);star(g,16,15,10,gold);star(g,16,14,6,cream)})
sprite(33,g=>{
    for(let i=0;i<3;i++){
        let x=i*6+5
        g.poly([jade,mint,cream][i],x,7,x+9,16,x,25,x+4,16)
    }
})
sprite(34,g=>{
    g.poly(gold,5,7,16,3,27,7,26,19,16,28,6,19)
    g.poly(slate,7,9,16,5,25,9,24,18,16,25,8,18)
    g.poly(deep,16,5,25,9,24,18,16,25);star(g,16,15,7,cream)
})
sprite(35,g=>{
    for(let i of [-1,0,1]){
        g.line(15,26,15+i*10,9,mint)
        star(g,15+i*10,6+Math.abs(i)*4,4,cream)
    }
})
sprite(36,g=>{
    g.poly(gold,4,5,27,19,23,26,12,24,9,19)
    for(let j=0;j<3;j++)
        g.poly(j===0?ice:cream,3+j,4+j*5,22-j*3,9+j*5,16,18+j*3)
})
sprite(37,g=>{
    for (let x of [2,21]){g.rect(x,10,9,3,gold);g.rect(x+3,13,3,6,grey)}
    for(let [r,c] of [[9,red],[8,gold],[6,slate],[5,navy],[4,jade],[3,mint]])g.ellipse(16,16,r,r,c)
    g.rect(14,13,3,2,cream)
})
sprite(38,g=>{star(g,15,16,14,jade);star(g,15,16,11,mint);star(g,15,16,6,glow);star(g,23,8,5,cream)})
sprite(39,g=>{
    g.ellipse(16,16,11,11,orange);g.ellipse(16,16,10,10,cream);g.ellipse(16,16,9,9,navy)
    g.poly(red,11,21,24,7,18,19);g.poly(ice,8,25,13,13,18,19);g.ellipse(16,16,2,2,gold)
})
sprite(40,g=>g.grid(4,2,`
  ..99................99
  ..98766666666666666789
  ...96777777777777769
   ...9769999999999679
   ..966666666666666669
   ..877777777777777778
   .22234444444444432222
   2233444444444444443322
   2333111114444111113332
   2331100501111005001132
   2331000004554000000132
   .23400005500550000432
   ..334445555555544433
   ....33445555554433
   ..999999966699999999
   .98777776956977777789
   8197777766666777777918
   8129999988888999999218
   8221199919191999911228
   8121111119191111111218
   .22999999666999999922
   ..227777765677777722
   ...2111116661111112
   ....11111...111111
`))
sprite(41,g=>{g.ellipse(16,17,11,10,red);g.ellipse(16,11,10,8,ink);g.rect(6,12,3,14,gold);g.rect(23,12,3,14,gold);g.rect(5,16,22,2,gold);star(g,16,18,5,cream)})
sprite(42,g=>{for(let j=0;j<10;j++)g.line(8,11+j,18,18+j,j%2?gold:orange);g.ellipse(15,10,9,9,gold);g.ellipse(15,10,7,7,red);star(g,15,10,6,cream)})
sprite(43,g=>{g.poly(cream,3,10,14,8,16,10,18,8,29,10,29,25,18,23,16,25,14,23,3,25);g.rect(15,10,2,15,red);for(let i=12;i<22;i+=3){g.rect(5,i,7,1,grey);g.rect(19,i,8,1,grey)}})
sprite(44,g=>{g.poly(orange,5,7,9,5,14,6,16,9,20,5,24,5,28,9,28,15,16,27,4,15);g.poly(red,5,9,12,7,16,11,22,7,26,9,26,15,16,24,5,15);g.rect(8,9,5,3,cream)})
sprite(45,g=>{for(let x=6;x<24;x+=5){g.rect(x,26-(x-6)*.9,3,2+(x-6)*.9,mint)}})
sprite(46,g=>{for(let x of [9,19])g.rect(x,7,5,18,cream)})
sprite(47,g=>{g.poly(gold,9,6,25,16,9,26);g.poly(cream,9,6,25,16,9,16)})

// Mail skiff with a flying pennant, folding outriggers and brass propeller.
for(let i=0;i<2;i++)sprite(48+i,({ellipse,line,rect,poly})=>{
    line(14,3,14,23,wine);line(15,3,15,23,gold)
    poly(red,14,3,3,2+i*2,7,5,3,7-i,14,6)
    rect(9,4,5,1,orange)
    poly(cream,16,6,25,14,26,18,16,17)
    poly(ice,16,6,19,14,26,18,16,17)
    poly(cream,13,8,7,11,5,16,13,15)
    poly(slate,1,17,18,19,30,14,25,23,20,26,8,26,4,22)
    poly(wine,3,19,20,20,29,16,25,21,7,24)
    line(2,17,19,19,gold);line(19,19,29,15,cream)
    line(8,25,20,25,orange);line(20,25,25,22,gold)
    for(let x of [9,14,19]){ellipse(x,22,2,2,ink);rect(x-1,21,2,2,mint)}
    line(2,18-i*2,2,24+i*2,ice);rect(1,20,4,3,jade);rect(1,20,3,1,glow)
    rect(25,17,2,3,gold);rect(12,12,6,5,red);rect(13,12,4,4,cream);rect(14,13,2,2,orange)
})
for(let i=0;i<2;i++)sprite(50+i,({ellipse,line,rect,poly})=>{
    for(let side of [-1,1]){
        let x=16+side*11
        poly(wine,16,18,x,6+i*4,x+side*3,10+i*3,x,21)
        line(x,8+i*3,x,16,orange)
        rect(x-2,11+i,5,7,red);rect(x-1,12+i,2,5,gold)
        rect(x-4,9+i,9,1,cream)
        poly(grey,16,14,x,23,x,27,16,22)
    }
    ellipse(16,16,9,9,ink);ellipse(16,15,8,8,wine)
    ellipse(16,13,7,6,red);ellipse(16,12,5,5,orange)
    rect(9,12,15,5,ink);rect(12,13,9,3,red);rect(14+i,13,4,2,cream)
    for(let x of [13,16,19])rect(x,19,1,3,gold)
    line(16,7,20,3,cream);ellipse(20,3,2,2,pink)
})
sprite(52,g=>{
    g.ellipse(16,26,12,3,navy)
    for(let y of [26,22,17]){
        g.rect(7,y-2,18,3,wine);g.rect(8,y-2,16,1,gold);g.rect(11,y-1,4,2,orange)
    }
    for(let x of [6,23]){
        g.rect(x,8,3,15,slate);g.rect(x,9,1,11,ice);g.rect(x-1,9,4,3,gold)
    }
    g.poly(red,16,1,22,10,16,19,10,10)
    g.poly(orange,16,1,16,18,10,10)
    g.poly(cream,16,4,18,10,16,14,13,10)
})
sprite(53,g=>{
    for(let [inset,c] of [[0,cream],[2,jade],[4,deep]]){
        let l=4+inset,r=28-inset
        g.poly(c,l,8+inset,16,3+inset,r,8+inset,r,18,16,29-inset,l,18)
    }
    for(let [y,c] of [[13,mint],[17,ice]])g.poly(c,9,y,16,y+2,23,y-1,16,y+6)
    star(g,16,11,4,cream)
})
sprite(54,g=>{
    g.ellipse(16,16,11,11,wine);g.ellipse(16,16,10,10,red);g.ellipse(16,16,8,8,navy)
    g.poly(orange,22,2,6,18,14,18,10,30,26,13,18,13)
    g.poly(cream,22,2,8,16,17,16,10,30,24,14,16,14)
})
sprite(55,g=>{
    for(let x of [3,24]){
        g.rect(x,9,5,14,wine);g.rect(x,9,5,6,orange);g.rect(x,6,5,3,gold)
    }
    g.ellipse(16,16,10,10,ink);g.ellipse(16,16,9,9,slate);g.ellipse(16,16,6,6,wine)
    star(g,16,16,9,orange);star(g,16,16,5,cream)
})
// Each warden frame spans four cells at the bottom of the atlas.
for(let i=0;i<4;i++){
    const g=surface(64,64), {poly,line,rect,ellipse}=g
    let lift=[0,-2,0,2][i]
    for(let s of [-1,1]){
        let x=32+s*22,y=26+s*lift
        poly(ink,x-7,y-5,x+7,y-5,x+7,y+16,x,y+28,x-7,y+16)
        rect(x-6,y-5,13,19,wine);rect(x-5,y+5,10,10,slate)
        for(let l of [7,11,15]){
            rect(x-5,y+l,11,2,ink);rect(x-4,y+l,9,1,orange)
        }
        poly(slate,x-s*6,y-6,x+s*7,y-14,x+s*6,y+2,x-s*6,y+5)
        line(x-s*5,y-6,x+s*7,y-14,ice)
        ellipse(x,y,7,7,wine);ellipse(x,y,6,6,gold);ellipse(x,y,5,5,navy);ellipse(x,y,3,3,orange)
        for(let dx of [-3,2])poly(gold,x+dx-2,y+20,x+dx+2,y+19,x+dx,y+29)
        poly(slate,32,22,32+s*12,10,32+s*16,37,32+s*9,52,32,60)
        poly(grey,32,28,32+s*14,19,32+s*14,32,32,43)
        poly(orange,32+s*6,22,32+s*23,4,32+s*19,19,32+s*5,31)
        line(32+s*22,6,32+s*10,19,cream)
        for(let k of [0,4,8])line(32+s*12,38+k,32+s*6,42+k,gold)
    }
    ellipse(32,23,11,12,ink);ellipse(32,22,10,11,wine)
    poly(gold,22,19,32,4,42,19,32,23)
    poly(cream,22,19,32,4,32,20)
    poly(red,27,16,32,9,37,16,32,21)
    rect(23,22,19,6,ink)
    for(let s of [-1,1]){
        for(let k of [0,1,2])line(32+s*8,22+k,32+s*2,25+k,orange)
        line(32+s*7,23,32+s*2,25,cream)
    }
    for(let [r,c] of [[11,ink],[10,gold],[9,red],[8,navy],[6,wine]])ellipse(32,40,r,r,c)
    star(g,32,40,8,orange);star(g,32,40,5+lift/2,cream)
    g.outline(ink);atlas.stamp(g,i*64,224)
}
// Reef mantas and the brass bell automaton. Each pose occupies a 64-pixel square.
for(let frame=0;frame<4;frame++){
    const g=surface(64,64),{ellipse,rect,poly,line}=g
    const rise=frame%2*7
    if(frame<2){
        for(let s of [-1,1]){
            let tip=32+s*30
            poly(deep,32,27,tip,6+rise,32+s*26,35+rise,32+s*14,45,32,41)
            poly(jade,32,27,tip,6+rise,32+s*24,28+rise,32+s*12,37)
            poly(mint,32,27,tip,6+rise,32+s*16,25+rise)
            for(let j=0;j<4;j++)line(32+s*(14+j*3),29+j,32+s*(12+j*3),33+j,cream)
            poly(gold,32+s*10,33,32+s*18,51,32+s*7,44)
        }
        for(let r of [0,1,2])line(31+r,34,24+rise*2,60,gold)
        ellipse(32,31,12,14,navy);ellipse(32,29,10,12,deep)
        star(g,32,23,10,mint);star(g,32,23,6,glow)
        for(let x of [25,36]){rect(x,33,5,4,ink);rect(x,33,4,2,gold)}
    }else{
        for(let s of [-1,1]){
            let x=32+s*24,y=26+s*rise
            rect(x-4,y-10,9,24,wine);rect(x-2,y-10,5,23,gold)
            for(let h of [-10,9])rect(x-6,y+h,13,4,orange)
            ellipse(x,y,6,6,navy);star(g,x,y,5,cream)
        }
        const bob=frame===2?22:42
        for(let j=-1;j<=1;j++)line(32+j,39,bob+j,55,gold)
        ellipse(bob,55,6,6,orange);ellipse(bob,54,4,4,cream)
        poly(gold,14,22,32,2,50,22,53,46,11,46)
        rect(10,44,44,4,wine);rect(11,44,42,2,cream)
        for(let [r,c] of [[20,ink],[19,orange],[17,cream],[16,navy],[14,deep]])ellipse(32,26,r,r,c)
        for(let j=0;j<12;j++)ellipse(32+Math.cos(j*Math.PI/6)*13,26+Math.sin(j*Math.PI/6)*13,1,1,gold)
        line(32,26,32,16,cream);line(32,26,bob,29,cream);star(g,32,26,5,orange)
    }
    g.outline(ink);atlas.stamp(g,frame*64,288)
}
atlas.save('atlas')
