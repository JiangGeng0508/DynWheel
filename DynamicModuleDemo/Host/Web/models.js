import { add, mul, mix, rgb, tau } from './geometry.js';
import { cityProp } from './city.js';

const ink = 0x243046,
    rim = 0x375069,
    red = 0xd83c21,
    darkRed = 0x902524,
    gold = 0xffbf46,
    light = 0xfff0a2;
const timber = 0x723c35,
    ivory = 0xffeac4,
    jade = 0x207775,
    glow = 0xffc657;
const { sin, cos } = Math;

function roof(m, x, y, z, w, d, h, color) {
    const base = [
        [-w, 0, d],
        [w, 0, d],
        [w, 0, -d],
        [-w, 0, -d],
    ];
    const top = [
        [-w * 0.6, h, d * 0.56],
        [w * 0.6, h, d * 0.56],
        [w * 0.6, h, -d * 0.56],
        [-w * 0.6, h, -d * 0.56],
    ];
    m.at(x, y, z, 0, 1, () => {
        m.box(0, 0, 0, 2 * w, 0.22, 2 * d, ink);
        for (let i = 0; i < 4; i++) {
            const j = (i + 1) % 4;
            m.quad(base[i], base[j], top[j], top[i], color);
            m.beam([0, 0.06, 0], add(base[i], [0, 0.38, 0]), 0.12, 0.06, ink);
            m.beam(add(top[i], [0, 0.05, 0]), add(base[i], [0, 0.38, 0]), 0.16, 0.1, ink);
            m.orb(...add(base[i], [0, 0.38, 0]), 0.11, 0.15, 0.11, gold, 5, 3);
        }
        m.box(0, h, 0, 1.2 * w, 0.15, 1.12 * d, color);
    });
}

function paper(m, x, y, z, s) {
    m.at(x, y, z, 0, s, () => {
        m.orb(0, 0, 0, 0.33, 0.51, 0.33, 0xff5121, 10, 6, 0.55);
        for (const h of [-0.43, 0.43]) m.tube(0, h - 0.04, 0, 0.21, 0.21, 0.09, ink);
        for (const h of [-0.26, -0.17, 0.17, 0.26]) m.tube(0, h, 0, 0.315, 0.315, 0.023, gold);
        m.tube(0, -0.76, 0, 0.045, 0.077, 0.3, gold);
    });
}

function gate(m) {
    for (const s of [-1, 1]) {
        m.box(3.5 * s, 5.67, 0, 1.05, 0.3, 1.12, ink);
        m.box(3.5 * s, 5.93, 0, 1.18, 0.23, 1.18, gold);
        m.box(s * 2.25, 4.44, 0, 0.035, 1.6, 0.035, timber);
        paper(m, s * 2.25, 3.53, 0, 1.3);
        for (let i = 0; i < 3; i++) {
            const a = [s * (3.2 + i * 0.8), 6.6 + 0.085 * i * i, 0],
                b = [s * (4 + i * 0.8), 6.6 + 0.085 * (i + 1) ** 2, 0];
            m.beam(a, b, 0.55, 0.54, ink, 8);
            m.beam(add(a, [0, -0.33, 0]), add(b, [0, -0.33, 0]), 0.26, 0.22, red, 8);
        }
    }
    m.box(0, 4.93, 0, 9.9, 0.37, 0.43, red);
    m.box(0, 6.15, 0, 9.7, 0.46, 0.9, red);
    m.box(0, 6.59, 0, 6.6, 0.94, 1.05, ink);
    m.box(0, 6.28, 0.48, 7, 0.08, 0.12, gold);
    for (let i = -8; i < 8; i++) {
        const pos = (j) => [j * 0.414, 4.14 + j * j * 0.009, 0.18];
        m.beam(pos(i), pos(i + 1), 0.067, 0.067, 0xe5b96c, 5);
        if (i % 2 === 0 && i !== -8) {
            const [x, y, z] = pos(i);
            m.quad([x - 0.08, y, z], [x + 0.08, y, z], [x + 0.14, y - 0.25, z], [x - 0.03, y - 0.25, z], ivory);
            m.box(x - 0.05, y - 0.34, z, 0.15, 0.23, 0.01, ivory);
        }
    }
    m.box(0, 5.53, 0, 1.15, 1.62, 0.55, gold);
    m.box(0, 5.53, 0, 1, 1.47, 0.59, ink);
    for (const side of [-1, 1]) star(m, 0, 5.53, side * 0.32, 0.39, gold);
}

function pagoda(m) {
    m.box(0, 0, 0, 8, 1.9, 7, 0x6e777c);
    for (let i = 0; i < 4; i++) {
        const y = i * 2.65 + 0.83,
            w = 3.15 - i * 0.46;
        m.box(0, y + 1.1, 0, w * 2, 2.65, w * 2, ivory);
        for (let j = 0; j < 4; j++)
            m.at(0, y, 0, (j * tau) / 4, 1, () => {
                m.box(0, 0.17, w, w * 2 + 0.44, 0.36, 0.32, darkRed);
                m.box(0, 1.3, w, w * 1.7, 1.18, 0.04, glow, 0.7);
                for (let k = -4; k <= 4; k++) m.box((k * w) / 4, 1.15, w, 0.11, 2.4, 0.19, red);
                m.box(0, 1.9, w, w * 2, 0.18, 0.23, red);
                if (i === 0) paper(m, w * 0.8, 1.38, w + 0.55, 0.92);
            });
        roof(m, 0, y + 2.13, 0, w + 1.35, w + 1.35, 1.13, 0x385b68);
    }
    m.tube(0, 11.65, 0, 1.8, 0.08, 1.8, ink);
    m.tube(0, 13, 0, 0.12, 0.06, 2.4, gold);
    for (let i = 0; i < 6; i++) m.tube(0, 13 + i * 0.29, 0, 0.47 - i * 0.052, 0.14, 0.17, gold);
}

function sakura(m, rand) {
    m.tube(0, -0.5, 0, 0.68, 0.31, 4.8, 0x523346);
    const pink = [0xffc0c8, 0xff96b1, 0xf8739e, 0xffacc2, 0xffd2ce];
    for (let i = 0; i < 10; i++) {
        const angle = i * 2.4,
            d = i < 7 ? 3 + rand() * 1.3 : rand() * 1.8;
        const end = [cos(angle) * d, 8 - d * 0.82 + rand(), sin(angle) * d];
        const elbow = [end[0] * 0.57, end[1] * 0.58 + rand(), end[2] * 0.58];
        m.beam([0, 1.15 + rand() * 2, 0], elbow, 0.32, 0.23, 0x5d3445);
        m.beam(elbow, end, 0.22, 0.06, 0x623648);
        m.beam(elbow, add(end, [0.4, -0.4, 0.65]), 0.13, 0.06, 0x623648);
        m.orb(...end, 2.65, 1.3, 2.25, pink[i % 4], 8, 5);
        for (let k = 0; k < 6; k++) {
            const a = k * 2.4;
            m.orb(
                ...add(end, [cos(a) * 1.9, rand() * 1.65 - 0.68, sin(a) * 1.83]),
                1 + rand() * 0.6,
                0.68 + rand() * 0.66,
                1.35,
                pink[(i + k) % 5],
                6,
                3
            );
        }
    }
}

function conifer(m, snow) {
    m.tube(0, -0.55, 0, 0.34, 0.1, 4.2, 0x553b36, 6);
    for (let i = 0; i < 4; i++) {
        const y = 1.05 + i * 1.1,
            r = 1.82 - i * 0.29;
        m.tube(0, y, 0, r, 0, 2.69, snow ? 0x0a4359 : [0x245c58, 0x287c62, 0x419565, 0x64aa65][i], 8);
        if (snow) m.tube(0, y + 0.46, 0, r * 0.91, 0, 2.35, 0xc7eaff, 8);
    }
}

function lantern(m, tall) {
    const h = tall ? 2.53 : 1.27,
        c = tall ? ink : 0x676775;
    m.tube(0, -0.34, 0, 0.56, 0.4, 0.62, c);
    m.tube(0, 0.22, 0, tall ? 0.11 : 0.26, tall ? 0.09 : 0.22, h - 0.24, c);
    m.tube(0, h - 0.19, 0, 0.37, 0.52, 0.19, c, 6);
    m.tube(0, h, 0, 0.35, 0.35, 0.59, glow, 6, 1);
    for (let i = 0; i < 6; i++)
        m.box(0.35 * cos((i * tau) / 6), h + 0.3, 0.35 * sin((i * tau) / 6), 0.06, 0.64, 0.06, c);
    m.tube(0, h + 0.59, 0, 0.62, 0.15, 0.33, c, 6);
    m.orb(0, h + 0.99, 0, 0.13, 0.17, 0.13, tall ? gold : c, 6, 3);
    if (tall) m.tube(0, h + 0.64, 0, 0.58, 0, 0.39, 0xfbefff, 6);
}

function palm(m, rand) {
    for (let i = 0; i < 11; i++)
        m.tube(i * 0.048, i * 0.48 - 0.36, 0, 0.25, 0.21, 0.55, i % 2 === 0 ? 0x8f4b32 : 0xad5a39);
    for (let i = 0; i < 12; i++)
        m.at(0.51, 4.93, 0, i * 2.4, 1, () => {
            const h = rand() * 2.1 + 0.35;
            let a = [0, 0, 0];
            for (let j = 1; j <= 5; j++) {
                const k = j / 5,
                    b = [k * 3, h * k * (3 - 3 * k) - k * k * 0.5, 0];
                const d = sin(k * 3.14) * 0.67 + 0.08;
                for (const s of [-1, 1]) m.tri(a, add(a, [0.46, -0.24, d * s]), b, i % 2 ? 0x639546 : 0x367955);
                a = b;
            }
        });
    for (let i = -1; i < 2; i++) m.orb(0.48 + i * 0.24, 4.71, 0.18, 0.22, 0.32, 0.24, 0x77371d);
}

function pyramid(m) {
    for (let i = 0; i < 22; i++) {
        const w = 24 - i;
        m.box(0, i * 0.645, 0, w, 0.68, w, i % 4 ? 0xd38342 : 0xb9663c);
        m.box(0, i * 0.645 + 0.3, 0, w + 0.12, 0.086, w + 0.12, 0xffb157);
    }
    m.at(0, 13.9, 0, Math.PI / 4, 1, () => m.tube(0, 0, 0, 2.7, 0, 2.7, gold, 4, 0.48));
    m.box(0, 1.7, 11.75, 5.5, 5, 1.26, 0x854738);
    m.box(0, 1.52, 12.4, 3.85, 4, 0.13, ink);
    m.box(0, 4.18, 12, 6.3, 0.53, 1.54, gold);
    m.ring(0, 6.54, 10.7, 1.62, 0.26, gold, 0, 32, 1);
    m.orb(0, 6.54, 10.8, 1.05, 1.05, 0.34, 0xffe380, 16, 7, 1);
    for (let i = -1; i <= 1; i += 2) {
        m.box(2.37 * i, 1.86, 12.49, 0.44, 4.25, 0.32, jade);
        for (let j = 0; j < 4; j++) m.box(2.37 * i, 0.56 + j, 12.55, 0.48, 0.13, 0.3, gold);
    }
}

function obelisk(m) {
    m.box(0, 0.03, 0, 1.89, 1, 1.89, timber);
    m.box(0, 0.58, 0, 1.7, 0.17, 1.7, gold);
    m.at(0, 0.64, 0, Math.PI / 4, 1, () => {
        m.tube(0, 0, 0, 0.94, 0.53, 5.7, ink, 4);
        m.tube(0, 5.7, 0, 0.6, 0, 1.22, gold, 4, 0.45);
    });
    for (let j = 0; j < 4; j++)
        m.at(0, 0, 0, (j * tau) / 4, 1, () => {
            for (let i = 0; i < 5; i++) {
                const h = 1.63 + 0.81 * i;
                m.ring(0, h, 0.715 - h * 0.05, 0.19, 0.055, gold, 0, 4, 0.52);
                m.box(0, h + 0.33, 0.715 - h * 0.05, 0.045, 0.24, 0.038, gold, 0.52);
            }
        });
    for (const y of [0.89, 1.12, 5.62, 5.96]) {
        const d = 1.5 - y * 0.096;
        m.box(0, y, 0, d, 0.1, d, gold);
    }
}

function tent(m) {
    m.tube(0, -0.41, 0, 2.45, 2.42, 2.44, ivory, 10);
    for (let i = 0; i < 10; i++) {
        const a = (i * tau) / 10,
            b = a + tau / 10;
        m.tri(
            [2.8 * cos(b), 1.97, 2.8 * sin(b)],
            [2.8 * cos(a), 1.97, 2.8 * sin(a)],
            [0, 3.89, 0],
            i % 2 ? red : ivory
        );
    }
    m.box(0, 0.8, 2.33, 1.42, 2.25, 0.08, darkRed);
    m.tube(0, 3.6, 0, 0.065, 0.055, 1.52, timber);
    m.tri([0, 5, 0], [1.5, 4.62, 0], [0, 4.23, 0], red);
}

function parasol(m, color) {
    const white = 0xfff7dc;
    m.tube(0, -0.23, 0, 0.061, 0.052, 3.03, white);
    m.orb(0, 2.87, 0, 0.11, 0.1, 0.11, gold);
    for (let i = 0; i < 12; i++) {
        const a = (i * tau) / 12,
            b = ((i + 1) * tau) / 12;
        const point = (angle, r, y) => [r * cos(angle), y, r * sin(angle)];
        const c = i % 2 ? white : color;
        const v = point(a, 1.22, 2.57),
            w = point(b, 1.22, 2.57);
        const x = point(a, 2.05, 2.11),
            z = point(b, 2.05, 2.11);
        m.tri([0, 2.85, 0], w, v, c, 0.17);
        m.quad(v, w, z, x, c, 0.17);
        m.tri(x, z, point((a + b) / 2, 2, 1.83), c, 0.17);
        m.beam([0, 2.45, 0], x, 0.018, 0.016, white, 4);
    }
    for (const s of [-1, 1]) {
        m.at(s * 0.82, 0.13, 0.15, s * 0.18, 1, () => {
            m.box(0, 0, 0, 0.87, 0.065, 2.1, white);
            for (let j = -2; j <= 2; j++) m.box(0, 0.041, j * 0.34, 0.86, 0.021, 0.145, color);
            m.orb(0, 0.1, 0.79, 0.38, 0.105, 0.16, white);
        });
    }
}

function lifeguard(m) {
    const wood = 0xb1673b,
        coral = 0xff493e,
        white = 0xfff8e4;
    for (const x of [-1.5, 1.5]) for (const z of [-1.17, 1.17]) m.box(x, 0.91, z, 0.21, 2.52, 0.21, wood);
    for (const s of [-1, 1]) m.beam([s * 1.5, 0.1, 1.2], [-s * 1.5, 1.96, 1.2], 0.09, 0.09, wood, 4);
    m.box(0, 2.03, 0, 4.48, 0.24, 3.74, wood);
    m.box(0, 2.84, -0.3, 3.55, 1.45, 2.48, coral);
    m.box(0, 3.95, -0.3, 3.48, 0.86, 2.41, 0x18516c);
    for (const s of [-1, 1]) {
        m.box(1.73 * s, 3.34, 0.928, 0.13, 2.34, 0.14, white);
        m.box(0.62 * s, 3.91, 0.92, 0.091, 0.98, 0.09, white);
        m.box(1.73 * s, 3.94, -1.49, 0.16, 0.92, 0.16, white);
        m.box(1.77 * s, 3.96, -0.21, 0.12, 1, 0.12, white);
        m.beam([0.51 * s, 0, 2.36], [0.51 * s, 2.22, 1.72], 0.064, 0.064, white);
        m.box(s * 1.43, 2.73, 1.76, 1.56, 0.11, 0.1, white);
        for (let j = 0; j <= 3; j++) m.box(s * (0.66 + j * 0.5), 2.47, 1.76, 0.084, 0.7, 0.079, white);
    }
    for (let i = 0; i < 6; i++) m.box(0, 0.3 + i * 0.32, 2.26 - i * 0.094, 1.08, 0.081, 0.28, wood);
    m.box(0, 3.53, -0.3, 3.75, 0.11, 2.6, white);
    m.box(0, 4.45, -0.3, 4.28, 0.21, 3.24, white);
    m.box(0, 4.59, -0.3, 4.33, 0.15, 3.31, coral);
    m.box(0, 2.93, 0.989, 0.77, 0.212, 0.069, white);
    m.box(0, 2.93, 0.989, 0.212, 0.77, 0.069, white);
    m.tube(1.29, 4.62, 0, 0.04, 0.04, 1.87, wood);
    m.tri([1.29, 6.47, 0], [2.8, 6.07, 0.25], [1.29, 5.75, 0], 0xffbb12);
    m.ring(1.42, 2.61, 1.92, 0.425, 0.163, white, 0, 24);
    for (let i = 0; i < 4; i++) {
        const a = (i * tau) / 4;
        m.box(1.42 + 0.342 * cos(a), 2.61 + 0.342 * sin(a), 1.93, 0.17, 0.17, 0.04, coral);
    }
}

function sail(m) {
    const white = 0xfffadc,
        stripe = 0xff5835;
    m.orb(0, 0.14, 0, 2.84, 0.49, 0.95, 0x175e88, 13, 5);
    m.orb(0, 0.33, 0, 2.87, 0.25, 0.97, white, 13, 5);
    m.tube(0, 0.36, 0, 0.064, 0.048, 6.17, 0x905b38);
    for (const side of [-1, 1]) {
        const top = [side * 0.13, side < 0 ? 6.37 : 5.34, 0],
            left = [side * 0.13, 1, 0.01],
            right = [side * 2.47, 1, 0];
        for (let i = 0; i < 5; i++) {
            const t = i / 5,
                u = t + 0.2;
            m.quad(
                mix(left, top, t),
                mix(right, top, t),
                mix(right, top, u),
                mix(left, top, u),
                side < 0 ? (i % 2 ? white : stripe) : i === 1 ? 0xffbc25 : white,
                0.32
            );
        }
    }
    m.tri([0, 6.5, 0], [1.16, 6.26, 0.09], [0, 6.03, 0], stripe);
}

function beachBall(m) {
    const v = (lat, a) => [0.41 * sin(lat) * cos(a), 0.39 + 0.41 * cos(lat), 0.41 * sin(lat) * sin(a)];
    for (let i = 0; i < 8; i++)
        for (let j = 0; j < 8; j++) {
            const a = (i * tau) / 8,
                b = a + tau / 8,
                u = (j * tau) / 16,
                k = u + tau / 16;
            m.quad(v(u, a), v(k, a), v(k, b), v(u, b), [0xff513f, 0xfff8d4, 0x1abdd1, 0xffd849][i % 4]);
        }
}

function boards(m) {
    for (const s of [-1, 1]) {
        m.orb(s * 0.43, 1.03, 0, 0.39, 1.47, 0.125, s > 0 ? 0xff553d : 0x10c5b7, 10, 9);
        m.box(s * 0.43, 1.21, 0.114, 0.081, 2.16, 0.031, ivory);
        m.box(s * 0.43, 1.35, 0.121, 0.73, 0.15, 0.031, gold);
    }
}

export function prop(m, p, y, rand) {
    if (p.kind.startsWith('city')) {
        m.at(p.x, y, p.z, p.yaw, p.scale, () => cityProp(m, p));
        return;
    }
    if (p.kind === 'sail' || p.kind === 'buoy') y = 0;
    m.at(p.x, y, p.z, p.yaw, p.scale, () => {
        switch (p.kind) {
            case 'sakura':
                sakura(m, rand);
                break;
            case 'torii':
                gate(m);
                break;
            case 'gatePost':
                m.tube(0, -0.65, 0, 0.5, 0.39, 6.58, red, 12);
                m.tube(0, -0.5, 0, 0.56, 0.54, 1.43, ink, 12);
                m.tube(0, 0.89, 0, 0.55, 0.55, 0.14, gold, 12);
                break;
            case 'bridge':
                for (let i = -8; i <= 8; i++) m.box(0, 0.04, i * 0.47, 3.7, 0.13, 0.46, timber);
                break;
            case 'rail':
                m.box(0, 0.5, 0, 0.15, 1, 0.15, red);
                m.box(0, 0.89, 0, 0.17, 0.15, 1.02, red);
                m.box(0, 0.52, 0, 0.09, 0.12, 1.02, red);
                m.orb(0, 1.06, 0, 0.12, 0.16, 0.12, gold);
                break;
            case 'pagoda':
                pagoda(m);
                break;
            case 'lantern':
            case 'lamp':
                lantern(m, p.kind === 'lamp');
                break;
            case 'cedar':
            case 'fir':
                conifer(m, p.kind === 'fir');
                break;
            case 'palm':
                palm(m, rand);
                break;
            case 'pyramid':
                pyramid(m);
                break;
            case 'obelisk':
                obelisk(m);
                break;
            case 'tent':
                tent(m);
                break;
            case 'mesa':
                for (let i = 0; i < 9; i++) {
                    const r = 4.6 - 0.28 * i + rand() * 0.28;
                    m.tube(0, i * 1.28 - 1, 0, r, r - 0.27, 1.34, [0xab4840, 0xc25a3e, 0xdb7343][i % 3], 9);
                }
                break;
            case 'parasol':
            case 'parasolBlue':
                parasol(m, p.kind === 'parasol' ? 0xff4c39 : 0x11b3d5);
                break;
            case 'boards':
                boards(m);
                break;
            case 'lifeguard':
                lifeguard(m);
                break;
            case 'ball':
                beachBall(m);
                break;
            case 'sail':
                sail(m);
                break;
            case 'buoy':
                m.orb(0, 0.08, 0, 0.24, 0.33, 0.24, 0xff5835);
                m.tube(0, 0.05, 0, 0.243, 0.243, 0.109, 0xfff8dd);
                break;
        }
    });
}

// Faceted four-point star, visible from either side.
export function star(m, x, y, z, size, color) {
    const pt = (i) => [
        x + cos((i * tau) / 8) * size * (i % 2 ? 0.29 : 0.79),
        y + sin((i * tau) / 8) * size * (i % 2 ? 0.29 : 1),
        z,
    ];
    for (let i = 0; i < 8; i++)
        for (const s of [-1, 1])
            m.tri(pt(i), pt(i + 1), [x, y, z + size * 0.25 * s], i % 2 ? color : 0xfff8ba, 0.93);
}

export function traveler(m, p, t, phase, speed) {
    const stride = Math.min(1, speed / 4.7),
        lift = p.airborne ? 0.1 : Math.abs(sin(phase)) * 0.085 * stride;
    const orange = 0xf17625,
        fur = 0xffaf3f,
        cream = 0xffedc7,
        coat = 0x158083,
        scarf = 0x23cec2;
    const swing = p.airborne ? 0.7 : sin(phase) * stride;
    m.at(p.x, p.y + lift, p.z, -p.heading, 1, () => {
        for (const s of [-1, 1]) {
            const foot = [0.151 * s, 0.155 + Math.max(0, cos(phase) * s) * 0.12 * stride, s * 0.29 * swing];
            m.beam([0.135 * s, 0.65, 0], foot, 0.14, 0.104, ink);
            m.orb(...add(foot, [0, 0, -0.031]), 0.138, 0.152, 0.193, 0x523132);
            m.tube(...add(foot, [0, 0.079, 0]), 0.135, 0.141, 0.084, 0x98532a);
        }
        // Tail, tunic, sleeves and mittens.
        const tail = [-0.43 - 0.11 * sin(t * 3), 0.51 + 0.09 * sin(phase), 0.62];
        m.beam([-0.09, 0.55, 0.11], tail, 0.082, 0.197, orange, 9);
        m.beam(tail, add(tail, [-0.2, 0.29, 0.16]), 0.197, 0.025, cream, 9);
        m.tube(0, 0.42, 0, 0.43, 0.28, 0.62, coat, 10);
        m.tube(0, 0.433, 0, 0.432, 0.418, 0.059, gold, 10);
        for (const s of [-1, 1]) {
            const hand = [s * (p.airborne ? 0.72 : 0.458), p.airborne ? 0.97 : 0.644, -s * swing * 0.35];
            m.beam([s * 0.257, 0.951, 0], hand, 0.164, 0.121, coat);
            m.orb(...hand, 0.122, 0.134, 0.122, ink);
        }
        // Fox ears, mask, muzzle.
        m.orb(0, 1.406, 0, 0.527, 0.49, 0.445, orange, 11, 7);
        for (const s of [-1, 1]) {
            const ear = [s * 0.436, 2.097, 0.018];
            m.beam([s * 0.283, 1.612, 0], ear, 0.232, 0.019, orange, 6);
            m.beam([s * 0.389, 1.949, 0.011], ear, 0.088, 0.021, ink, 6);
            m.tri([s * 0.388, 1.96, -0.085], [s * 0.164, 1.683, -0.193], [s * 0.439, 1.716, -0.172], 0xffcd9c);
            m.orb(s * 0.255, 1.265, -0.292, 0.22, 0.158, 0.145, cream);
            m.orb(s * 0.181, 1.44, -0.404, 0.039, 0.082, 0.041, ink);
            m.orb(s * 0.177, 1.474, -0.44, 0.016, 0.018, 0.01, 0xffffff);
            m.beam([s * 0.33, 1.36, 0], [s * 0.565, 1.276, 0.094], 0.167, 0, fur);
        }
        m.orb(0, 1.285, -0.405, 0.167, 0.123, 0.155, cream);
        m.orb(0, 1.326, -0.548, 0.065, 0.049, 0.05, ink);
        m.tube(0, 0.995, 0, 0.349, 0.416, 0.157, scarf, 11);
        m.tube(0, 1, 0, 0.359, 0.36, 0.034, gold, 11);
        // A fluttering scarf and a leather pack with a rolled bed mat.
        let edge = [0.216, 1.093, 0.3];
        for (let i = 1; i <= 6; i++) {
            const next = [
                0.216 + i * 0.111,
                1.093 - 0.055 * i + 0.066 * sin(t * 6 - i),
                0.3 + i * (0.063 + 0.047 * stride),
            ];
            m.quad(edge, next, add(next, [0, -0.137, 0]), add(edge, [0, -0.137, 0]), i === 5 ? gold : scarf);
            edge = next;
        }
        m.box(0, 0.763, 0.341, 0.497, 0.502, 0.243, 0x66372a);
        m.box(0, 0.766, 0.46, 0.434, 0.419, 0.092, 0xbd6431);
        m.box(0, 0.885, 0.504, 0.48, 0.204, 0.051, 0xe89a48);
        m.box(0, 0.777, 0.545, 0.098, 0.098, 0.035, gold);
        m.beam([-0.337, 1.009, 0.391], [0.337, 1.009, 0.391], 0.105, 0.105, cream, 10);
        for (const s of [-1, 1])
            m.beam([s * 0.155, 1.009, 0.391], [s * 0.212, 1.009, 0.391], 0.113, 0.113, timber, 10);
    });
}
