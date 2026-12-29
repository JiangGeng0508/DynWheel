import {surface, colors} from './ink.mjs'
const [ink,navy,slate,grey,ice,cream,gold,orange,red,wine,glow,mint,jade,deep,purple,pink]=colors
const atlas=surface(256,192)
export function sprite(n,paint){
    let s=surface(32,32)
    paint(s)
    s.outline(ink)
    atlas.stamp(s,n%8*32,Math.floor(n/8)*32)
    return s
}

// The feet share a ground line. Tail, scarf, ears and boots use different phases.
export function fox(i){
    return sprite(i,({poly,grid,rect,line,dot})=>{
        const step=[0,0,-4,-2,3,5,1,-2][i], h=[0,1,1,0,-1,0,1,0][i]
        const t=[0,-1,-2,-1,0,2,2,1][i]
        poly(red,15,22,9,19+t,2,14+t,3,21+t,6,25,16,26)
        poly(orange,14,22,7,19+t,2,14+t,4,20+t,8,24,14,25)
        poly(cream,2,14+t,7,17+t,6,19+t,8,20+t,4,21+t,3,18+t)
        for (let k of [-1,1]){
            let x=17+k*2+step*k, y=(k*step>0&&Math.abs(step)<4)?26:27
            poly(navy,16,22,21,22,x+2,y,x-1,y)
            rect(x-1,y,5,2,ink);rect(x,y-1,3,2,red);rect(x+1,y,3,1,gold)
        }
        grid(12,16+h,`
            ..9999999
            .788888882
            .8212666122
            312121511222
            412121611166
            .1112111100
            .662266661
            .120121112
            2121212112
        `)
        poly(red,16,17+h,10,15-t,4,15-t,2,12-t,2,16-t,8,18-t,14,19+h)
        line(4,15-t,13,17+h,orange)
        grid(10,2+h,`
            .00.........00
            .080.......080
            .0670.....0860
            .0657888887650
            .07f76666677f0
            .8777788887778
            890000990000990
            896661996666190
            896ab1996ab1190
            .801c10961c108
            .77788777887777
            877766677776667
            .77550057775055
            8555500577750055
            .8555555775555000
            ..85555555555550
            ....8455555555
            ...7888888888
            ....99987788
        `)
        if(i===1)rect(15,15+h,2,1,cream)
        dot(20,22+h,gold)
    })
}
for(let i=0;i<8;i++)fox(i)
for(let i=0;i<4;i++){
    let w=[-4,0,5,0][i]
    sprite(8+i,({poly,ellipse,grid})=>{
        for(let s of [-1,1]){
            let x=15+s*14
            poly(0x47265f,15,14,x,9+w,x-s,19+w,x-s*5,17+w,15,22)
            poly(purple,15,14,x,9+w,x-s*3,15+w,15,19)
            poly(pink,15+s*3,13,15+s*7,7,15+s*6,15)
        }
        ellipse(15,17,7,6,0x392357)
        grid(9,13,`
           ...eeeeeeee
           .ee1111111ee
           e11111111111
           11f1111111f1
           11f5511155f1
           .19991119991
           .11115511111
           ..111111111
        `)
    })
    sprite(12+i,({poly,ellipse,grid,line})=>{
        for(let j=0;j<9;j++){
            let a=(j+i*.25)*Math.PI*2/9
            poly(wine,15,10,15+Math.round(Math.sin(a)*14),15+Math.round(Math.cos(a)*14),20,21,10,21)
        }
        ellipse(15,16,11,10,red)
        ellipse(14,14,9,8,orange)
        grid(6,8,`
              .....6666666
              ...6655555666
              ..665666666
              ..66666666
              .999999....999999
              .0009999..9990000
              .0055009119005500
              ..05660011006650
              ..00000011000000
              .8888888888888888
              .9999559999559999
              ..99055000055009
              ...990500005009
              .....99000009
        `)
        line(11,23,19,23,gold)
    })
    sprite(16+i,({poly,ellipse,rect,grid})=>{
        poly(deep,4,26,9,14,6,10,12,5,23,4,20,8,24,16,21,19,24,25,18,23,16,27,12,24)
        poly(jade,5,23,9,17,7,12,12,6,22,4,18,8,23,14,15,19)
        ellipse(15,14,7,5,ink)
        rect(11,13,2,3,mint);rect(16,13,2,3,mint)
        grid(7,17,`6bbcccccbb6
                   .66bbbbb66
                   ....656
                   .....6`)
        rect(25,12,1,15,gold);ellipse(25,10,3,3,navy);ellipse(25,10,2,2,i%2?mint:ice);rect(25,9,1,2,cream)
    })
    sprite(20+i,({poly,ellipse,rect,grid,line})=>{
        for(let s of [-1,1]){
            for(let j=0;j<4;j++){
                let x=15+s*(14-j), y=8+w+j*4
                poly(0x47265f,15,14,x,y,x-s*3,y+6,15,24)
                line(15,16+j,x,y,purple)
                line(x,y,x-s,y+2,gold)
            }
        }
        ellipse(15,19,8,9,0x422153)
        grid(6,4,`
            ....6....6....6
            ....66..656..66
            ....76666666667
            ....9666fff6669
            .ee.77666666677.ee
            ..ee99999999999ee
            ...fffeeeeeeefff
            ...7666fffff6667
            ...6000666660006
            ...60f5066605f06
            ...60ff00f00ff06
            ...9600096900069
            ....66699699666
            .....999969999
            ....66666966666
            ...677766f667776
            ....7776faf6777
            .....996efe699
            ....19996669991
            ....11999699911
            ...e11e11911e11e
            ..e16ee11e11ee61e
            ...e..1661661..e
            .......16e61
            .........6
        `)
    })
}
sprite(24,({grid})=>grid(4,3,`
    ...22..............22
    ...225...........5522
    ....2555544444455552
    ...455555555555555555
    ..45555555555555555555
    .4555444455555544445555
    .4554000045555400004555
    .4540055004554005500455
    .4540000004554000000455
    .455400004566540000455
    ..4554444577754444555
    ...45555555755555555
    ..1dccccccccccccccccd1
    .41dddddddbbbbdddddd14
    44154555dc59c5555555144
    45144555dcccd5555555154
    4514455555d555555555154
    .414455555555555555514
    ..1d44454544545544551
    ...dd444444444444ddd
    .....6666.....6666
`))
sprite(25,({rect,ellipse,grid})=>{
    rect(3,7,25,18,0x653448);rect(2,9,27,14,red);rect(4,8,22,4,orange)
    rect(3,14,25,3,ink);rect(3,14,25,1,gold)
    for(let x of [5,23]){rect(x,7,3,18,gold);rect(x,8,1,13,cream)}
    grid(12,13,`6666666 6555556 6500056 6500056 6550556 6555556 6666666`)
})
sprite(26,({ellipse,rect,poly})=>{
    ellipse(16,26,11,2,slate);rect(7,23,19,3,grey);rect(9,21,15,3,ice)
    poly(slate,12,12,20,12,23,22,10,22)
    rect(14,13,3,8,gold);rect(9,12,15,3,cream)
    poly(jade,16,1,22,8,16,15,10,8)
    poly(mint,16,1,16,14,10,8);poly(glow,16,1,13,8,10,8)
})
sprite(27,({ellipse,rect})=>{
    for(let [rx,ry,c] of [[12,14,navy],[11,13,gold],[10,12,cream],[9,11,deep],[8,10,jade],[7,9,mint],[6,8,jade],[5,7,deep],[3,5,navy]])
        ellipse(16,15,rx,ry,c)
    rect(3,26,27,3,slate);rect(5,26,23,1,cream)
})
sprite(28,({poly,ellipse,line})=>{
    poly(slate,2,22,4,15,11,8,19,6,26,10,29,23,23,26,8,26)
    poly(grey,4,16,11,8,19,6,26,10,17,17)
    poly(ice,4,16,11,8,19,6,14,12)
    poly(navy,17,17,26,10,29,23,23,26,14,26)
    line(9,24,20,25,slate)
    for(let i=0;i<7;i++)ellipse(7+i*3,11+Math.round(Math.cos(i)*2),2,2,i%2?jade:mint)
})
sprite(29,({ellipse,rect,line})=>{
    for(let [r,c] of [[10,red],[9,gold],[7,orange],[6,gold]]) ellipse(16,16,r,r,c)
    rect(15,11,3,11,orange);line(12,16,16,11,cream);line(16,11,20,16,cream)
})
sprite(30,({ellipse,rect})=>{
    ellipse(16,19,9,9,ice);ellipse(16,20,8,7,red)
    rect(12,6,9,9,ice);rect(13,6,2,10,cream);rect(11,5,11,3,grey);rect(12,3,9,3,gold)
    rect(14,15,5,11,cream);rect(11,18,11,5,cream);rect(11,12,2,3,glow)
})
sprite(31,({poly,line})=>{
    poly(jade,7,23,10,13,18,5,27,3,25,12,20,17,16,17,18,19,12,22)
    poly(mint,7,23,10,13,18,5,27,3)
    line(5,26,22,8,cream)
})
export {atlas}
