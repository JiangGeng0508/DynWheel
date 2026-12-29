/** Tiny deterministic pixel-art drawing surface. Only used to author the PNGs. */
import { deflateSync, crc32 } from 'node:zlib'
import { writeFileSync } from 'node:fs'

let seed = 17
export const rand = n => (seed = seed * 16807 % 2147483647) % n
export const pal = str => str.split(' ').map(h => parseInt(h, 16))
export const mix = (a,b,t) => [16,8,0].reduce((c,s) => c | Math.round(((a>>s)&255)*(1-t)+((b>>s)&255)*t)<<s,0)
export const colors = pal('13192e 243455 38557b 5c86a0 9fcede fff4d9 ffb23b ff6b29 bb3727 651f37 d4fff7 61efde 2294a2 18516b 8a60bd f69fb2')
export function surface(w,h) {
    const data = Buffer.alloc((1 + w*4)*h)
    const at = (x,y) => (1+w*4)*y+1+4*x
    function dot(x,y,c) {
        x=Math.round(x); y=Math.round(y)
        if (c==null || x<0 || x>=w || y<0 || y>=h) return
        data.writeUInt32BE(c*256+255,at(x,y))
    }
    function read(x,y) {return x<0 || x>=w || y<0 || y>=h || !data[at(x,y)+3] ? null : data.readUIntBE(at(x,y),3)}
    function rect(x,y,l,d,c) {
        for(let j=0;j<Math.round(d);j++) for(let i=0;i<Math.round(l);i++) dot(x+i,y+j,c)
    }
    function line(x,y,u,v,c) {
        let n=Math.ceil(Math.max(Math.abs(u-x),Math.abs(v-y)))||1
        for(let i=0;i<=n;i++) dot(x+(u-x)*i/n,y+(v-y)*i/n,c)
    }
    function ellipse(x,y,rx,ry,c) {
        for(let j=-ry;j<=ry;j++){
            let s=Math.round(rx*Math.sqrt(1-j*j/(ry*ry||1)))
            rect(x-s,y+j,2*s+1,1,c)
        }
    }
    function poly(c,...xy) {
        const yy=xy.filter((_,i)=>i%2)
        for(let y=Math.min(...yy);y<=Math.max(...yy);y++){
            const list=[]
            for(let j=0;j<xy.length;j+=2){
                let k=(j+2)%xy.length
                let x1=xy[j], y1=xy[j+1], x2=xy[k], y2=xy[k+1]
                if ((y1<=y && y<y2)||(y2<=y && y<y1)) list.push(Math.round(x1+(x2-x1)*(y-y1)/(y2-y1)))
            }
            list.sort((a,b)=>a-b)
            for(let k=0;k<list.length;k+=2) rect(list[k],y,list[k+1]-list[k]+1,1,c)
        }
        for(let j=0;j<xy.length;j+=2) line(xy[j],xy[j+1],xy[(j+2)%xy.length],xy[(j+3)%xy.length],c)
    }
    function stamp(src,x,y,s=1,flip=false) {
        for(let j=0;j<src.h;j++) for(let i=0;i<src.w;i++){
            let c=src.read(flip?src.w-1-i:i,j)
            if(c!=null) rect(x+i*s,y+j*s,s,s,c)
        }
    }
    function grid(x,y,lines,inks=colors) {
        lines.trim().split(/\s+/).forEach((row,j)=>[...row].forEach((k,i)=>dot(x+i,y+j,inks[parseInt(k,16)])))
    }
    function outline(c) {
        let pixels=[]
        for(let y=0;y<h;y++) for(let x=0;x<w;x++)
            if(read(x,y)==null && [read(x-1,y),read(x+1,y),read(x,y-1),read(x,y+1)].some(p=>p!=null)) pixels.push([x,y])
        for(let xy of pixels) dot(...xy,c)
    }
    function save(name) {
        function int(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
        function part(id,buf){let a=Buffer.concat([Buffer.from(id),buf]); return Buffer.concat([int(buf.length),a,int(crc32(a))])}
        writeFileSync(new URL('../../Host/modules/sky/'+name+'.png',import.meta.url),Buffer.concat([
            Buffer.from('89504E470D0A1A0A','hex'),
            part('IHDR',Buffer.concat([int(w),int(h),Buffer.from([8,6,0,0,0])])),
            part('IDAT',deflateSync(data,{level:9})),part('IEND',Buffer.alloc(0))]))
    }
    return {w,h,dot,read,rect,line,ellipse,poly,stamp,grid,outline,save}
}
