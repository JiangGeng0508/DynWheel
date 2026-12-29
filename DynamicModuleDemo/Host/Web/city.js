// City models are built once per loaded block. Distant blocks keep only box silhouettes.
const facades = [0x75959f, 0xc6b9a0, 0xb77e64, 0x8caaa9, 0xd6c7af];
export function cityProp(m, p) {
    const tint = facades[Math.abs(Math.round(p.x * 3 + p.z)) % facades.length];
    switch (p.kind) {
        case 'cityMass':
            m.box(0, p.height / 2, 0, 8, p.height, 8, 0x82999f);
            return;
        case 'cityTile':
            for (const x of [-13, 13]) for (const z of [-13, 13]) {
                m.box(x, 0.055, z, 18, 0.11, 18, 0xb5b7ae);
                m.box(x, 0.118, z, 17.5, 0.018, 17.5, 0xc9c9bc);
            }
            for (let t = -21; t <= 21; t += 6) {
                if (Math.abs(t) < 7) continue;
                m.box(0, 0.017, t, 0.13, 0.015, 2.6, 0xffdf86);
                m.box(t, 0.017, 0, 2.6, 0.015, 0.13, 0xffdf86);
            }
            for (const side of [-1, 1]) for (let k = -3; k <= 3; k++) {
                m.box(k * 0.96, 0.022, side * 7, 0.5, 0.016, 2.9, 0xe6e4d5);
                m.box(side * 7, 0.022, k * 0.96, 2.9, 0.016, 0.5, 0xe6e4d5);
            }
            return;
        case 'cityTower':
        case 'cityShop':
        case 'cityHouse': {
            const h = p.height, tower = p.kind === 'cityTower';
            m.box(0, h / 2, 0, 8, h, 8, tint);
            m.box(0, 0.35, 0, 8.25, 0.7, 8.25, 0x55636a);
            m.box(0, h + 0.22, 0, 8.5, 0.44, 8.5, 0xe2d8c2);
            m.box(1, h + 0.85, 1, 3.5, 1.3, 3, 0x77858b);
            for (let y = 2.2; y < h - 0.8; y += 2.7) {
                for (const side of [-1, 1]) for (let k = -1; k <= 1; k++) {
                    const glass = (Math.round(y + p.x + k) % 4 === 0) ? 0xffd79a : 0x365a70;
                    m.box(k * 2.35, y, side * 4.015, tower ? 1.8 : 1.3, 1.5, 0.055, glass, 0.18);
                    m.box(side * 4.015, y, k * 2.35, 0.055, 1.5, tower ? 1.8 : 1.3, glass, 0.18);
                }
                if (tower) m.box(0, y + 1.1, 0, 8.08, 0.13, 8.08, 0xbac8c5);
            }
            // Ground-floor glazing and canvas shop canopies face both streets.
            for (const side of [-1, 1]) {
                m.box(0, 1.15, side * 4.06, 5.6, 1.8, 0.09, 0x335266, 0.1);
                m.box(side * 4.06, 1.15, 0, 0.09, 1.8, 5.6, 0x335266, 0.1);
                const awning = tower ? 0x337f83 : p.kind === 'cityShop' ? 0xd17b46 : 0x678d72;
                m.box(0, 2.7, side * 4.45, 6.1, 0.2, 1.25, awning);
                m.box(side * 4.45, 2.7, 0, 1.25, 0.2, 6.1, awning);
            }
            if (h > 35) {
                m.tube(0, h + 0.5, 0, 0.14, 0.06, 7, 0xd9dfcf, 6);
                m.orb(0, h + 7.5, 0, 0.22, 0.22, 0.22, 0xff6f43, 5, 3, 1);
            }
            return;
        }
        case 'cityGarden':
            m.box(0, 0.16, 0, 15.5, 0.22, 15.5, 0x699774);
            m.box(0, 0.28, 0, 1.65, 0.025, 15.5, 0xd0c6a7);
            m.box(0, 0.28, 0, 15.5, 0.025, 1.65, 0xd0c6a7);
            m.tube(0, 0.29, 0, 1.5, 1.5, 0.25, 0xe1d8be, 12);
            m.tube(0, 0.55, 0, 1.25, 1.25, 0.04, 0x56c6c3, 12, 0.35);
            m.tube(0, 0.56, 0, 0.18, 0.1, 1.3, 0xeee1bd, 8);
            m.orb(0, 1.92, 0, 0.28, 0.28, 0.28, 0xf0c77a, 7, 4);
            return;
        case 'cityTree':
            m.tube(0, 0, 0, 0.24, 0.13, 2.7, 0x79614e, 7);
            m.orb(0, 3.4, 0, 1.6, 2.1, 1.5, 0x418573, 8, 5);
            m.orb(0.5, 4.45, 0.2, 1.2, 1.25, 1.2, 0x69a780, 7, 4);
            return;
        case 'cityBench':
            for (const x of [-0.85, 0.85]) m.box(x, 0.4, 0, 0.11, 0.8, 0.7, 0x33434e);
            m.box(0, 0.65, 0, 2.5, 0.18, 0.8, 0xba8459);
            m.box(0, 1.05, 0.31, 2.5, 0.6, 0.11, 0xc7986a);
            return;
        case 'cityLamp':
            m.tube(0, 0, 0, 0.13, 0.07, 5.3, 0x344b58, 6);
            m.box(0.6, 5.25, 0, 1.35, 0.12, 0.12, 0x344b58);
            m.box(1.1, 5.18, 0, 0.6, 0.12, 0.4, 0xffedbb, 0.8);
            m.box(0.13, 3.4, 0, 0.07, 1.4, 0.65, 0xd48651);
            return;
        case 'citySign':
            m.tube(0, 0, 0, 0.08, 0.065, 3.2, 0x506577, 6);
            m.box(0, 3, 0, 2.1, 0.5, 0.1, 0x337b7b);
            m.box(0, 3.01, 0.06, 1.4, 0.055, 0.015, 0xf7e5bd);
            return;
        case 'cityCar': {
            const color = [0xe3b655, 0xc06c55, 0x427f8b, 0xd6d8c9][Math.abs(Math.round(p.x + p.z)) % 4];
            m.box(0, 0.65, 0, 1.65, 0.7, 3.8, color);
            m.box(0, 1.2, -0.1, 1.43, 0.6, 2.1, 0x314f61);
            m.box(0, 1.55, -0.1, 1.5, 0.1, 2.2, color);
            for (const x of [-0.8, 0.8]) for (const z of [-1.13, 1.13])
                m.orb(x, 0.36, z, 0.16, 0.36, 0.36, 0x283b46, 6, 4);
            for (const x of [-0.53, 0.53]) {
                m.box(x, 0.7, -1.92, 0.38, 0.2, 0.03, 0xffefbc, 0.7);
                m.box(x, 0.7, 1.92, 0.3, 0.17, 0.03, 0xf37957, 0.4);
            }
        }
    }
}

export function cityGround(m, w) {
    const e = w.extent;
    m.quad([-e, 0, -e], [-e, 0, e], [e, 0, e], [e, 0, -e], 0x64727a);
    for (let x = -96; x <= 96; x += 48) {
        for (const side of [-1, 1]) {
            m.box(x + side * 4.6, 0.008, 0, 0.1, 0.012, 240, 0xb9c2b8);
            m.box(0, 0.008, x + side * 4.6, 240, 0.012, 0.1, 0xb9c2b8);
        }
    }
    // An outer green belt defines the edge without adding regional collision bodies.
    for (const side of [-1, 1]) {
        m.box(side * 124, -0.015, 0, 7.7, 0.025, 256, 0x6c987c);
        m.box(0, -0.015, side * 124, 240, 0.025, 7.7, 0x6c987c);
    }
}
