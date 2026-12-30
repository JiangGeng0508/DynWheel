import { Mesh, tau, clamp, add, mul, mix, rgb, random, ground } from './geometry.js';
import { prop, star, traveler } from './models.js';
import { cityGround } from './city.js';

const { abs, cos, sin, hypot } = Math;
function pathDistance(w, x, z) {
    let distance = Infinity;
    for (let i = 1; i < w.path.length; i++) {
        const a = w.path[i - 1],
            b = w.path[i],
            dx = b.x - a.x,
            dz = b.z - a.z;
        const u = clamp(((x - a.x) * dx + (z - a.z) * dz) / (dx * dx + dz * dz));
        distance = Math.min(distance, hypot(x - a.x - dx * u, z - a.z - dz * u));
    }
    return distance;
}

// The running host keeps the original third module ID. The old sky preset
// is optional, so use the water and daylight data to distinguish this coast.
const beach = (w) => w.id === 'aurora' && w.style.sky === 'day' && w.water !== null;
function horizon(m, w, rng) {
    if (w.id === 'city') return;
    if (beach(w)) {
        for (let j = 0; j < 16; j++) {
            const a = j * 2.4,
                x = 67 * cos(a),
                z = 67 * sin(a);
            for (let i = 0; i < 7; i++)
                m.orb(
                    x + i * 2.3,
                    9 + 6 * (j % 3) + rng() * 2,
                    z,
                    5 + rng() * 4,
                    1 + rng() * 2.3,
                    5,
                    0xffffff,
                    8,
                    5,
                    0.98
                );
            if (z < 0 && Math.abs(x) < 21) continue;
            m.orb(x, -1, z, 14, 3.6 + rng() * 3, 11, 0x398d80, 12, 6);
            m.orb(x + 6, 0, z - 1, 8, 5 + rng() * 5, 6, 0x327675, 9, 5);
        }
        return;
    }
    const night = w.style.sky === 'night',
        sunset = w.style.sky === 'sunset';
    const stone = rgb(night ? 0x30518c : sunset ? 0xba4d38 : 0x517692);
    for (let i = 0; i < 43; i++) {
        const a = i * 2.4,
            r = 44 + rng() * 28,
            x = r * cos(a),
            z = r * sin(a);
        const height = (sunset ? 5 : 6) + rng() * (sunset ? 8 : night ? 9 : 15),
            s = 7 + rng() * 11;
        const rock = mul(stone, 0.79 + rng() * 0.5);
        if (sunset) {
            m.tube(x, -6, z, s, s * 0.38, height, rock, 8);
            m.tube(x, height - 6, z, s * 0.42, s * 0.28, height * 0.24, mul(rock, 1.15), 8);
        } else {
            const peak = [x + 3, height, z],
                ring = [],
                mid = [];
            for (let j = 0; j < 10; j++) {
                const b = (j * tau) / 10;
                const p = [x + s * cos(b), -6, z + s * sin(b)];
                ring.push(p);
                mid.push(mix(p, peak, night ? 0.52 + rng() * 0.25 : 0.72 + rng() * 0.21));
            }
            for (let j = 0; j < 10; j++) {
                const k = (j + 1) % 10;
                m.quad(ring[k], ring[j], mid[j], mid[k], rock);
                m.tri(mid[k], mid[j], peak, 0xfffcfb);
            }
        }
    }
    if (!night)
        for (let i = 0; i < 24; i++) {
            const a = i * 2.4,
                h = 11 + rng() * 17;
            for (let j = 0; j < 6; j++)
                m.orb(
                    79 * cos(a) + j * 3,
                    h + rng() * 3,
                    79 * sin(a),
                    6 + rng() * 7,
                    1 + rng() * 2,
                    6,
                    sunset ? 0xffb585 : 0xfffcf3,
                    7,
                    4,
                    0.78
                );
        }
}

function terrain(m, w, rng) {
    if (w.id === 'city') { cityGround(m, w); return; }
    const coast = beach(w);
    const e = w.extent,
        land = rgb(w.style.ground),
        trail = rgb(w.style.trail);
    const sunset = w.style.sky === 'sunset',
        night = w.style.sky === 'night';
    const pt = (x, z) => [x, ground(w, x, z), z];
    for (let z = -e; z < e; z++)
        for (let x = -e; x < e; x++) {
            const a = pt(x, z),
                b = pt(x + 1, z),
                c = pt(x, z + 1),
                d = pt(x + 1, z + 1);
            const path = pathDistance(w, x + 0.5, z + 0.5);
            let color = mix(land, trail, clamp(2.65 - path + rng() * 0.58));
            if (w.water !== null && a[1] < w.water + 0.18)
                color = mix(color, rgb(coast ? 0xe4b370 : 0xa8875d), 0.54);
            const shade = 0.938 + 0.058 * sin(x * 0.59) * cos(z * 0.51) + rng() * 0.12;
            m.tri(a, c, b, mul(color, shade));
            m.tri(b, c, d, mul(color, shade + 0.021 * (rng() - 0.5)));
        }
    if (w.water !== null) {
        const h = w.water;
        if (coast) {
            const r = 105;
            m.quad([-r, h, -r], [-r, h, r], [r, h, r], [r, h, -r], 0x28b4bb, -2);
        } else m.quad([-e, h, -e], [-e, h, e], [e, h, e], [e, h, -e], 0x28b4bb, -1);
    }

    // Paths, pebbles, clustered wildflowers and tufts.
    for (let i = 0; i < 5400; i++) {
        const x = rng() * 56 - 28,
            z = rng() * 56 - 28,
            y = ground(w, x, z);
        if (w.water !== null && y < w.water) continue;
        if (coast && (Math.abs(x) < 16 || z < 6)) {
            if (i % 17 === 0)
                m.orb(
                    x,
                    y + 0.014,
                    z,
                    0.067 + rng() * 0.086,
                    0.044,
                    0.081,
                    [0xfff8df, 0xf1977c, 0xe7ac68][i % 3],
                    6,
                    3
                );
            if (i % 173 === 0)
                for (let j = 0; j < 5; j++) {
                    const a = (tau * j) / 5;
                    m.beam(
                        [x, y + 0.04, z],
                        [x + 0.27 * cos(a), y + 0.043, z + 0.27 * sin(a)],
                        0.082,
                        0.015,
                        0xfa7449,
                        5
                    );
                }
            continue;
        }
        const path = pathDistance(w, x, z);
        if (path < 2.22) {
            if (rng() < 0.39)
                m.orb(
                    x,
                    y,
                    z,
                    0.05 + rng() * 0.18,
                    0.025 + rng() * 0.035,
                    0.084,
                    mul(trail, 0.75 + rng() * 0.46),
                    5,
                    2
                );
            continue;
        }
        if (i % 11 === 0) {
            const r = 0.08 + rng() ** 3 * 0.54;
            m.orb(x, y - 0.07, z, r, r * 0.72, r * 0.89, night ? 0x93b5e3 : sunset ? 0xc7774b : 0x8e9885, 6, 3);
            if (night && r > 0.28) m.orb(x, y + r * 0.32, z, r * 0.94, r * 0.34, r * 0.78, 0xe0faff, 6, 3);
        }
        if (sunset && i % 107 === 0) {
            const h = 0.78 + rng() * 1.43;
            m.tube(x, y - 0.12, z, 0.19, 0.14, h, 0x408361);
            for (const s of [-1, 1]) {
                m.beam([x, y + 0.27 * h, z], [x + s * 0.37, y + 0.44 * h, z], 0.106, 0.1, 0x529658);
                m.tube(x + s * 0.37, y + 0.44 * h, z, 0.1, 0.061, 0.4, 0x529658);
            }
        }
        if ((night || sunset) && rng() < 0.79) continue;
        const height = 0.085 + rng() ** 2 * 0.35;
        for (let j = -1; j <= 1; j++) {
            const k = rng() * 0.144;
            m.tri(
                [x + k - 0.039, y - 0.044, z],
                [x + k + 0.048, y - 0.044, z - 0.025],
                [x + k + j * 0.113, y + height * (1 + rng() * 0.7), z + 0.062],
                mul(rgb(w.style.tuft), 0.71 + rng() * 0.69)
            );
        }
        if (!sunset && !night && rng() < 0.102) {
            const c = [0xfff8cf, 0xffba25, 0xff7b9d, 0xeae3ff][i % 4];
            for (let j = 0; j < 3; j++)
                m.orb(
                    x + 0.18 * cos(j * 2.1),
                    y + height + rng() * 0.17,
                    z + 0.18 * sin(j * 2.1),
                    0.09,
                    0.081,
                    0.09,
                    c,
                    5,
                    2,
                    0.24
                );
        }
    }
}

export function regionMesh(w, props) {
    const mesh = new Mesh(),
        rng = random(w.style.seed);
    for (const p of props) prop(mesh, p, ground(w, p.x, p.z), rng);
    return new Float32Array(mesh.data);
}

export function landscape(w) {
    const mesh = new Mesh(),
        rng = random(w.style.seed);
    horizon(mesh, w, rng);
    terrain(mesh, w, rng);
    for (const p of w.props) prop(mesh, p, ground(w, p.x, p.z), rng);
    for (const s of w.stars) {
        const y = ground(w, s.x, s.z);
        mesh.tube(s.x, y - 0.165, s.z, 0.72, 0.64, 0.26, 0x536373);
        mesh.tube(s.x, y + 0.084, s.z, 0.65, 0.58, 0.064, 0xf7bc58, 12, 0.6);
        mesh.tube(s.x, y + 0.146, s.z, 0.54, 0.54, 0.013, 0x344351, 12);
    }
    for (const { spot } of w.seals) {
        const y = ground(w, spot.x, spot.z);
        mesh.tube(spot.x, y - 0.12, spot.z, 0.6, 0.52, 0.2, 0x41606e, 8);
        mesh.tube(spot.x, y + 0.08, spot.z, 0.36, 0.31, 1.02, 0x5f8b8e, 6);
        mesh.ring(spot.x, y + 1.1, spot.z, 0.42, 0.025, 0x7eddd1, 0, 16, 0.8);
    }
    return new Float32Array(mesh.data);
}

export function actors(w, p, t, phase, speed, bursts) {
    const m = new Mesh(),
        lights = [];
    traveler(m, p, t, phase, speed);
    for (let i = 0; i < w.stars.length; i++) {
        const { x, z } = w.stars[i],
            y = ground(w, x, z) + 1.8 + 0.13 * sin(t * 2 + i);
        if (p.mask & (1 << i)) {
            m.ring(x, y - 1.57, z, 0.48, 0.04, 0xafffdd, Math.PI / 2, 16, 1);
            continue;
        }
        lights.push(x, y, z, 3.5, 1, 0.6, 0.12);
        m.at(x, y, z, -p.yaw + 0.43 * sin(t * 1.83 + i), 1, () => {
            star(m, 0, 0, 0, 0.69, 0xffb31d);
            m.ring(0, 0, 0, 0.811, 0.038, 0xffe277, 0.25, 32, 1);
            m.ring(0, 0, 0, 0.85, 0.022, 0xffce3a, -1.16, 32, 1);
        });
        for (let k = 0; k < 12; k++) {
            const a = t * 1.4 + k * 2.4;
            m.orb(
                x + cos(a) * 0.74,
                y + ((k * 0.25 + t * 0.52) % 2.8) - 1.49,
                z + sin(a) * 0.74,
                0.034,
                0.061,
                0.034,
                0xfff1ac,
                4,
                2,
                1
            );
        }
    }
    for (let i = 0; i < w.seals.length; i++) {
        const { spot } = w.seals[i],
            y = ground(w, spot.x, spot.z) + 1.12 + 0.08 * sin(t * 1.7 + i);
        if (p.sealMask & (1 << i)) {
            m.ring(spot.x, y, spot.z, 0.46, 0.035, 0x7dffe4, 0, 18, 1);
            continue;
        }
        lights.push(spot.x, y, spot.z, 2.4, 0.35, 0.7, 0.12);
        m.ring(spot.x, y, spot.z, 0.48, 0.034, 0x8ef4df, t * 0.6 + i, 20, 1);
        m.ring(spot.x, y, spot.z, 0.68, 0.018, 0x4cc9d4, -t * 0.45 - i, 20, 0.85);
        m.orb(spot.x, y, spot.z, 0.13, 0.18, 0.13, 0xbaffec, 5, 2, 1);
    }
    for (const b of bursts) {
        const age = t - b.start;
        for (let i = 0; i < 48; i++) {
            const a = i * 2.4,
                r = (0.6 + (i % 5)) * age;
            const loc = add(b.pos, [r * cos(a), age * (i % 8) - age * age * 6, r * sin(a)]);
            m.orb(...loc, 0.061, 0.11, 0.061, [0xffe377, 0xff8355, 0x8afffd][i % 3], 4, 2, 1);
        }
    }
    for (const o of w.props) {
        if (o.kind === 'lamp' || o.kind === 'lantern') {
            lights.push(o.x, ground(w, o.x, o.z) + (o.kind === 'lamp' ? 2.81 : 1.57), o.z, 2.31, 1, 0.49, 0.09);
        }
    }
    if (beach(w)) {
        for (let i = 0; i < 9; i++) {
            const x = 32 * sin(0.12 * t + i * 0.63),
                y = 6 + 0.8 * sin(0.51 * t + i) + (i % 4),
                z = -23 - 5 * cos(0.1 * t + i);
            for (const side of [-1, 1]) {
                const tip = [x + side * 0.88, y + 0.22 + 0.23 * sin(3 * t + i), z];
                m.tri([x, y, z], [x + side * 0.32, y + 0.17, z + 0.25], tip, 0xfffef0, 0.9);
                m.tri([x, y, z], [x + side * 0.32, y + 0.17, z + 0.25], [x, y, z + 0.28], 0xfffef0, 0.9);
            }
        }
        return { mesh: new Float32Array(m.data), lights: new Float32Array(lights) };
    }
    if (w.id === 'city') return { mesh: new Float32Array(m.data), lights: new Float32Array(lights) };
    const rng = random(w.style.seed);
    const night = w.style.sky === 'night',
        desert = w.style.sky === 'sunset';
    for (let i = 0; i < (night ? 675 : 365); i++) {
        const x = rng() * 52 - 26 + sin(i + t * 0.85) * 1.4,
            z = rng() * 52 - 26 + cos(i + t * 0.91);
        const y = 12 - ((rng() * 12 + t * (0.49 + rng())) % 12),
            r = night ? 0.032 : 0.063;
        const c = night ? 0xf5ffff : desert ? 0xffebb1 : 0xffc1d1;
        m.tri([x - r, y, z], [x + r, y + 0.02, z], [x + r * cos(t + i), y + 0.075, z + 0.065], c, 0.91);
    }
    return { mesh: new Float32Array(m.data), lights: new Float32Array(lights) };
}
