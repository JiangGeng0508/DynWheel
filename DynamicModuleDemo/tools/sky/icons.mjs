import {atlas,sprite} from './atlas.mjs'
import {colors} from './ink.mjs'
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
atlas.save('atlas')
