// Y-up, metres. Batches contain position, face normal, colour and material per vertex.
export const tau = 2 * Math.PI;
export const clamp = (n, a = 0, b = 1) => Math.min(b, Math.max(a, n));
export const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
export const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
export const mul = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
export const mix = (a, b, t) => add(mul(a, 1 - t), mul(b, t));
export const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const unit = (a) => mul(a, 1 / (Math.hypot(...a) || 1));
export const rgb = (hex) => {
    if (Array.isArray(hex)) return hex;
    const n = typeof hex === 'string' ? parseInt(hex.slice(1), 16) : hex;
    return [(n >> 16) / 255, ((n >> 8) & 255) / 255, (n & 255) / 255];
};
export function random(seed) {
    return () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
}

export function ground(w, x, z) {
    const e = w.extent,
        n = e * 2 + 1,
        h = w.heights;
    const u = clamp(x + e, 0, 2 * e),
        v = clamp(z + e, 0, 2 * e);
    const i = Math.min(n - 2, Math.floor(u)),
        j = Math.min(n - 2, Math.floor(v));
    const a = u - i,
        b = v - j,
        k = j * n + i;
    return a + b <= 1
        ? h[k] * (1 - a - b) + h[k + 1] * a + h[k + n] * b
        : h[k + n + 1] * (a + b - 1) + h[k + 1] * (1 - b) + h[k + n] * (1 - a);
}

export class Mesh {
    constructor() {
        this.data = [];
        this.origin = [0, 0, 0];
        this.cos = 1;
        this.sin = 0;
        this.scale = 1;
    }
    point(p) {
        const o = this.origin;
        return [
            o[0] + p[0] * this.cos + p[2] * this.sin,
            o[1] + p[1] * this.scale,
            o[2] - p[0] * this.sin + p[2] * this.cos,
        ];
    }
    at(x, y, z, yaw, scale, build) {
        const { origin, cos, sin, scale: old } = this;
        this.origin = this.point([x, y, z]);
        this.cos = (cos * Math.cos(yaw) - sin * Math.sin(yaw)) * scale;
        this.sin = (cos * Math.sin(yaw) + sin * Math.cos(yaw)) * scale;
        this.scale *= scale;
        build();
        this.origin = origin;
        this.cos = cos;
        this.sin = sin;
        this.scale = old;
    }
    tri(a, b, c, col, material = 0) {
        a = this.point(a);
        b = this.point(b);
        c = this.point(c);
        const normal = unit(cross(sub(b, a), sub(c, a)));
        const color = rgb(col);
        for (const p of [a, b, c]) this.data.push(...p, ...normal, ...color, material);
    }
    quad(a, b, c, d, col, material = 0) {
        this.tri(a, b, c, col, material);
        this.tri(a, c, d, col, material);
    }
    box(x, y, z, w, h, d, col, material = 0) {
        const l = x - w / 2,
            r = x + w / 2,
            b = y - h / 2,
            t = y + h / 2,
            f = z + d / 2,
            k = z - d / 2;
        this.quad([l, b, f], [r, b, f], [r, t, f], [l, t, f], col, material);
        this.quad([r, b, k], [l, b, k], [l, t, k], [r, t, k], col, material);
        this.quad([r, b, f], [r, b, k], [r, t, k], [r, t, f], col, material);
        this.quad([l, b, k], [l, b, f], [l, t, f], [l, t, k], col, material);
        this.quad([l, t, f], [r, t, f], [r, t, k], [l, t, k], col, material);
        this.quad([l, b, k], [r, b, k], [r, b, f], [l, b, f], col, material);
    }
    beam(a, b, r, s, col, n = 7, material = 0) {
        const axis = unit(sub(b, a));
        const u = unit(cross(axis, Math.abs(axis[1]) > 0.9 ? [0, 0, 1] : [0, 1, 0]));
        const v = cross(axis, u);
        let lo = add(a, mul(u, r)),
            hi = add(b, mul(u, s));
        for (let i = 1; i <= n; i++) {
            const dir = add(mul(u, Math.cos((tau * i) / n)), mul(v, Math.sin((tau * i) / n)));
            const x = add(a, mul(dir, r)),
                y = add(b, mul(dir, s));
            this.tri(lo, x, y, col, material);
            if (s) {
                this.tri(lo, y, hi, col, material);
                this.tri(b, hi, y, col, material);
            }
            this.tri(a, x, lo, col, material);
            lo = x;
            hi = y;
        }
    }
    tube(x, y, z, r, s, h, col, n = 8, material = 0) {
        this.beam([x, y, z], [x, y + h, z], r, s, col, n, material);
    }
    orb(x, y, z, rx, ry, rz, col, n = 7, bands = 4, material = 0) {
        let bottom;
        for (let j = 0; j <= bands; j++) {
            const lat = Math.PI * (j / bands - 0.5);
            const row = [];
            for (let i = 0; i < n; i++) {
                const lon = ((i + 0.38 * (j % 2)) * tau) / n;
                row.push([
                    x + rx * Math.cos(lat) * Math.cos(lon),
                    y + ry * Math.sin(lat),
                    z - rz * Math.cos(lat) * Math.sin(lon),
                ]);
            }
            if (bottom)
                for (let i = 0; i < n; i++) {
                    const k = (i + 1) % n;
                    if (j > 1) this.tri(bottom[i], bottom[k], row[k], col, material);
                    if (j < bands) this.tri(bottom[i], row[k], row[i], col, material);
                }
            bottom = row;
        }
    }
    ring(x, y, z, r, width, col, tilt = 0, n = 32, material = 0) {
        function pt(i, radius) {
            const h = radius * Math.sin((i * tau) / n);
            return [x + radius * Math.cos((i * tau) / n), y + h * Math.cos(tilt), z + h * Math.sin(tilt)];
        }
        for (let i = 0; i < n; i++)
            this.quad(pt(i, r), pt(i + 1, r), pt(i + 1, r - width), pt(i, r - width), col, material);
    }
}
