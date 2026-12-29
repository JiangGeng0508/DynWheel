import { add, mul, mix, cross, unit, rgb, clamp, ground } from './geometry.js';
import { landscape, actors, regionMesh } from './world.js';

const view = `
uniform vec3 eye, right, up, forward;
uniform vec2 lens;
vec4 project(vec3 p) {
    vec3 v = p-eye;
    float d = dot(v,forward);
    return vec4(dot(v,right)/lens.x,dot(v,up)/lens.y,d*1.00035-.140025,d);
}`;

const skyVertex = `
out vec2 uv;
void main(){
    uv = vec2((gl_VertexID<<1)&2,gl_VertexID&2)*2.-1.;
    gl_Position = vec4(uv,.99999,1.);
}`;

const skyFragment =
    view +
    `
in vec2 uv;
out vec4 color;
uniform vec3 zenith, horizon;
uniform float clock, period;

float hash(vec2 v){
    vec3 p=fract(v.xyx*.1031);
    p+=dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
void main() {
    vec3 ray=normalize(forward+uv.x*lens.x*right+uv.y*lens.y*up);
    float h=max(ray.y,0.);
    vec3 c=mix(horizon,zenith,pow(smoothstep(-.04,.62,h),.44));
    vec3 sun=normalize(vec3(-.41,period==0.?.37:.273,-1.));
    float d=distance(ray,sun);
    if(period==2.) {
        vec2 p=ray.xz/(.11+h);
        vec2 cell=p*107.;
        float seed=hash(floor(cell));
        float star=(1.-smoothstep(.02,.24,length(fract(cell)-.5)))*step(.965,seed);
        c+=star*(.52+.4*cos(clock*1.3+seed*3281.))*smoothstep(.035,.25,h);
        float a=atan(ray.x,-ray.z);
        for(int i=0;i<2;i++) {
            float k=float(i)*2.;
            float line=.22+.059*k+.072*sin(4.*a+k+clock*.13)+.039*sin(a*10.+k);
            float y=h-line;
            float f=smoothstep(-.04,.023,y)*exp(-abs(y)*7.)*(.67+.15*sin(74.*a+k+clock)+.1*cos(158.*a));
            c+=mix(vec3(.04,.97,.66),vec3(.39,.08,.71),clamp(y*3.+.2*k,0.,1.))*f;
        }
    }
    float disc=period==1.?.084:.045;
    vec3 glow=period==2.?vec3(.4,.76,.95):vec3(1.,.83,.43);
    c+=glow*(.29*exp(-d*5.)+.4*exp(-d*24.));
    c=mix(c,period==2.?vec3(.87,.98,1.):vec3(1.,.99,.78),1.-smoothstep(disc,disc+.002,d));
    color=vec4(c,1.);
}`;

const lightProjection = `
uniform vec3 light, lightRight, lightUp;
uniform vec3 shadowOrigin;
uniform float shadowSpan;
vec3 shadowCoord(vec3 p) {
    p-=shadowOrigin;
    return vec3(dot(p,lightRight)/shadowSpan,dot(p,lightUp)/shadowSpan,-dot(p,light)/(shadowSpan*2.1));
}`;
const depthVertex =
    lightProjection +
    `
layout(location=0) in vec3 pos;
void main() { gl_Position=vec4(shadowCoord(pos),1.); }`;

const worldVertex =
    view +
    lightProjection +
    `
layout(location=0) in vec3 pos;
layout(location=1) in vec3 normal;
layout(location=2) in vec3 albedo;
layout(location=3) in float material;
out vec3 vColor,coord,world;
out float emissive,distanceToEye,ndotl;
void main(){
    gl_Position=project(pos);
    world=pos;
    vColor=albedo;
    ndotl=dot(normal,light);
    emissive=material;
    coord=shadowCoord(pos)*.5+.5;
    distanceToEye=length(pos-eye);
}`;
const worldFragment = `
in vec3 vColor,coord,world;
in float emissive,distanceToEye,ndotl;
uniform highp sampler2DShadow shadow;
uniform vec3 mist, fill, key, foot, aim;
uniform float cutaway;
uniform float fogDensity;
uniform float clock, period;
out vec4 color;
void main() {
    // Dither obstructions in front of the traveler, keeping the ground and avatar opaque.
    if(cutaway>0. && distanceToEye<cutaway && world.y>foot.y+.09) {
        float edge=smoothstep(.17,.42,length((gl_FragCoord.xy-aim.xy)/aim.z));
        if(fract(dot(floor(gl_FragCoord.xy),vec2(.25,.625)))>=edge) discard;
    }
    float lit=1.;
    if(min(coord.x,coord.y)>0. && max(coord.x,coord.y)<1. && coord.z>0. && coord.z<1.) {
        lit=texture(shadow,vec3(coord.xy,coord.z-.00052));
    }
    vec3 c=vColor*(fill+key*(.18+max(0.,ndotl)*.82)*(.16+lit*.84));
    if(emissive< -1.5) {
        float shore=world.z+2.4+1.45*sin(world.x*.34)+.012*world.x*world.x;
        float ripples=sin(world.x*2.1+sin(world.z*7.+clock)*.74+clock*.6);
        float swell=sin(world.z*4.7+sin(world.x*.95+clock*.8)*.87-clock*1.6);
        float depth=smoothstep(0.,22.,-shore);
        c=mix(vec3(.25,.93,.84),vec3(.025,.44,.81),depth);
        c+=.029*(swell+ripples)+.38*smoothstep(1.6,1.98,ripples+swell);
        float foam=1.-smoothstep(.09,.39,abs(shore+.51+.31*sin(clock*1.8)+.12*ripples));
        c=mix(c,vec3(.9,1.,1.),foam*.94);
        c*=.82+.18*lit;
    } else if(emissive<0.) {
        float wave=sin(world.x*6.+sin(world.z*17.+clock*1.53)*2.+clock*1.7);
        c=mix(vec3(.064,.52,.61),vec3(.25,.82,.79),.49+.21*wave+.21*sin(world.x*.64+clock));
        c+=smoothstep(.97,1.,wave)*.31*max(0.,sin(world.z*38.+clock));
    }
    c=mix(c,vColor,clamp(emissive,0.,1.));
    vec3 r=world-foot;
    c*=1.-.44*(1.-smoothstep(0.,.43,dot(r.xz,r.xz)))*(1.-smoothstep(.04,.29,abs(r.y)));
    float fog=1.-exp(-pow(max(0.,distanceToEye-10.)*fogDensity,1.57));
    if(world.y>9.) fog*=.73;
    c=mix(c,mist,min(.94,fog));
    color=vec4(c,1.);
}`;

const glowVertex =
    view +
    `
layout(location=0) in vec4 pos;
layout(location=1) in vec3 tint;
out vec3 c;
uniform float height;
void main(){
    gl_Position=project(pos.xyz);
    gl_PointSize=clamp(pos.w*height/(lens.y*2.*gl_Position.w),1.,420.);
    gl_Position.z-=.15/max(1.,gl_Position.w);
    c=tint;
}`;

function program(gl, vs, fs) {
    const output = gl.createProgram();
    for (const [kind, source] of [
        [gl.VERTEX_SHADER, vs],
        [gl.FRAGMENT_SHADER, fs],
    ]) {
        const s = gl.createShader(kind);
        gl.shaderSource(s, '#version 300 es\nprecision highp float;\n' + source);
        gl.compileShader(s);
        if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw Error(gl.getShaderInfoLog(s));
        gl.attachShader(output, s);
        gl.deleteShader(s);
    }
    gl.linkProgram(output);
    if (!gl.getProgramParameter(output, gl.LINK_STATUS)) throw Error(gl.getProgramInfoLog(output));
    const uniforms = {};
    for (let i = 0; i < gl.getProgramParameter(output, gl.ACTIVE_UNIFORMS); i++) {
        const { name } = gl.getActiveUniform(output, i);
        uniforms[name] = gl.getUniformLocation(output, name);
    }
    return (values) => {
        gl.useProgram(output);
        for (const [name, location] of Object.entries(uniforms)) {
            const v = values[name];
            if (name === 'shadow') gl.uniform1i(location, 0);
            else if (typeof v === 'number') gl.uniform1f(location, v);
            else if (v.length === 3) gl.uniform3fv(location, v);
            else gl.uniform2fv(location, v);
        }
    };
}

// One static buffer for the current world. Replacing its storage retires the previous mesh.
function batch(gl, layout, usage) {
    const buffer = gl.createBuffer(),
        vao = gl.createVertexArray();
    const stride = layout.reduce((a, b) => a + b);
    gl.bindVertexArray(vao);
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    let offset = 0,
        count = 0;
    layout.forEach((size, i) => {
        gl.enableVertexAttribArray(i);
        gl.vertexAttribPointer(i, size, gl.FLOAT, false, stride * 4, offset * 4);
        offset += size;
    });
    gl.bindVertexArray(null);
    return {
        dispose() {
            gl.deleteVertexArray(vao);
            gl.deleteBuffer(buffer);
        },
        upload(data) {
            gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
            gl.bufferData(gl.ARRAY_BUFFER, data, usage);
            count = data.length / stride;
        },
        draw(type = gl.TRIANGLES) {
            gl.bindVertexArray(vao);
            gl.drawArrays(type, 0, count);
            gl.bindVertexArray(null);
        },
    };
}

function camera(w, p, ratio) {
    const { sin, cos } = Math,
        a = p.yaw,
        b = p.pitch;
    const forward = [sin(a) * cos(b), -sin(b), -cos(a) * cos(b)],
        right = [cos(a), 0, sin(a)];
    const up = cross(right, forward);
    const target = [p.x, p.y + 2.62, p.z],
        far = 6.65;
    let distance = far;
    for (const o of w.props) {
        if (!o.radius) continue;
        const dx = o.x - p.x,
            dz = o.z - p.z,
            ahead = -(dx * forward[0] + dz * forward[2]);
        if (
            ahead < 0 ||
            ahead > distance + o.radius ||
            target[1] - ahead * forward[1] > ground(w, o.x, o.z) + o.height + 0.55
        )
            continue;
        const side = dx * right[0] + dz * right[2];
        const r = o.radius + 0.47;
        if (Math.abs(side) < r) distance = Math.max(2.6, Math.min(distance, ahead - Math.sqrt(r * r - side * side)));
    }
    target[1] = p.y + 1.16 + 1.46 * clamp((distance - 2.6) / (far - 2.6));
    const eye = add(target, mul(forward, -distance));
    eye[1] = Math.max(eye[1], ground(w, eye[0], eye[2]) + 0.48);
    const fov = Math.max(0.564, 0.439 / ratio) * (1 + 0.35 * (1 - distance / far));
    return { eye, right, up, forward, lens: [fov * ratio, fov] };
}

export function renderer(canvas) {
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: true, powerPreference: 'high-performance' });
    if (!gl) throw Error('需要支持 WebGL 2 的浏览器。请开启硬件加速后重新载入。');
    const sky = program(gl, skyVertex, skyFragment),
        world = program(gl, worldVertex, worldFragment);
    const depth = program(gl, depthVertex, 'void main(){}');
    const glow = program(
        gl,
        glowVertex,
        `
        in vec3 c;
        out vec4 color;
        void main(){
            float d=length(gl_PointCoord-.5)*2.;
            color=vec4(c*pow(max(0.,1.-d),2.9)*.81,1.);
        }`
    );
    const land = batch(gl, [3, 3, 3, 1], gl.STATIC_DRAW),
        moving = batch(gl, [3, 3, 3, 1], gl.STREAM_DRAW);
    const lights = batch(gl, [4, 3], gl.STREAM_DRAW);
    const size = Math.min(gl.getParameter(gl.MAX_TEXTURE_SIZE), 2048);
    const map = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, map);
    gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, size, size);
    for (const param of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER])
        gl.texParameteri(gl.TEXTURE_2D, param, gl.LINEAR);
    for (const param of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T])
        gl.texParameteri(gl.TEXTURE_2D, param, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE);
    const frame = gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, frame);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, map, 0);
    gl.drawBuffers([gl.NONE]);
    gl.readBuffer(gl.NONE);
    if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) throw Error('无法创建阴影贴图');
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    let scene,
        lighting,
        phase = 0,
        bursts = [],
        mask = 0,
        speed = 0;
    const regions = new Map();
    let distant;
    function drawStatic() {
        land.draw();
        distant?.draw();
        for (const part of regions.values()) part.draw();
    }
    function refreshShadow() {
        gl.enable(gl.DEPTH_TEST);
        gl.bindFramebuffer(gl.FRAMEBUFFER, frame);
        gl.viewport(0, 0, size, size);
        gl.clear(gl.DEPTH_BUFFER_BIT);
        depth(lighting);
        drawStatic();
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    }

    function updateRegions(w, content, reset = false) {
        for (const [id, part] of regions) {
            if (!reset && Object.hasOwn(content, id)) continue;
            part.dispose();
            regions.delete(id);
        }
        for (const [id, props] of Object.entries(content)) {
            if (regions.has(id)) continue;
            const part = batch(gl, [3, 3, 3, 1], gl.STATIC_DRAW);
            part.upload(regionMesh(w, props));
            regions.set(id, part);
        }
        // 镜头遮挡和阴影必须与宿主当前生效的碰撞体同步。
        scene = { ...w, props: w.props.concat(...Object.values(content)) };
        const previews = w.regions.filter((r) => !Object.hasOwn(content, r.id)).flatMap((r) => r.preview ?? []);
        if (previews.length) {
            distant ??= batch(gl, [3, 3, 3, 1], gl.STATIC_DRAW);
            distant.upload(regionMesh(w, previews));
        } else if (distant) { distant.dispose(); distant = null; }
        refreshShadow();
    }

    function load(w, p, content) {
        scene = w;
        mask = p.mask;
        bursts = [];
        speed = 0;
        const period = ['day', 'sunset', 'night'].indexOf(w.style.sky);
        const light = unit([0.68, period === 1 ? 0.71 : 1.22, 0.41]);
        const lightRight = unit(cross([0, 1, 0], light));
        lighting = {
            shadowOrigin: w.id === 'city' ? [p.x, 0, p.z] : [0, 0, 0],
            shadowSpan: w.id === 'city' ? 68 : 42,
            fogDensity: w.id === 'city' ? 0.008 : 0.017,
            light,
            lightRight,
            lightUp: cross(light, lightRight),
            period,
            zenith: rgb(w.style.zenith),
            horizon: rgb(w.style.horizon),
            mist: rgb(w.style.fog),
            fill: [
                [0.68, 0.69, 0.78],
                [0.66, 0.53, 0.62],
                [0.43, 0.54, 0.71],
            ][period],
            key: [
                [0.57, 0.54, 0.39],
                [0.68, 0.59, 0.36],
                [0.36, 0.42, 0.48],
            ][period],
        };
        land.upload(landscape(w));
        updateRegions(w, content, true);
    }
    function draw(p, t, dt) {
        if (scene.id === 'city' && Math.hypot(p.x - lighting.shadowOrigin[0], p.z - lighting.shadowOrigin[2]) > 14) {
            lighting.shadowOrigin = [p.x, 0, p.z];
            refreshShadow();
        }
        const scale = Math.min(devicePixelRatio, 1.7, Math.sqrt(2220000 / (innerWidth * innerHeight)));
        const width = Math.floor(innerWidth * scale),
            height = Math.floor(innerHeight * scale);
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }
        gl.viewport(0, 0, width, height);
        speed += (p.speed - speed) * (1 - Math.exp(-dt * 15));
        phase += speed * dt * 2.36;
        if (p.mask !== mask) {
            scene.stars.forEach(({ x, z }, i) => {
                if (p.mask & ~mask & (1 << i)) bursts.push({ pos: [x, ground(scene, x, z) + 1.1, z], start: t });
            });
            mask = p.mask;
        }
        bursts = bursts.filter((b) => t - b.start < 1.3);
        const data = actors(scene, p, t, phase, speed, bursts);
        moving.upload(data.mesh);
        lights.upload(data.lights);
        const cam = camera(scene, p, width / height);
        const delta = [p.x - cam.eye[0], p.y + 1.15 - cam.eye[1], p.z - cam.eye[2]];
        const dot = (v) => v[0] * delta[0] + v[1] * delta[1] + v[2] * delta[2];
        const distance = dot(cam.forward);
        const values = {
            ...lighting,
            ...cam,
            height,
            clock: t,
            aim: [width / 2, height * 0.5 * (1 + dot(cam.up) / (cam.lens[1] * distance)), height],
            cutaway: Math.min(2.8, distance - 0.82),
            foot: [p.x, ground(scene, p.x, p.z), p.z],
        };
        gl.clear(gl.DEPTH_BUFFER_BIT);
        gl.disable(gl.DEPTH_TEST);
        sky(values);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        gl.enable(gl.DEPTH_TEST);
        world(values);
        drawStatic();
        values.cutaway = 0;
        world(values);
        moving.draw();
        gl.enable(gl.BLEND);
        gl.blendFunc(gl.ONE, gl.ONE);
        gl.depthMask(false);
        glow(values);
        lights.draw(gl.POINTS);
        gl.disable(gl.BLEND);
        gl.depthMask(true);
    }
    return { load, draw, updateRegions };
}
