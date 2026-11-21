// Time crests, one per spell (towers.md): smoked-brass clockwork lit amber from within, every dial a backlit face cut
// by black graduations. Motif: the graduated dial and the toothed wheel. Also the chrono anchor the Rewind Pendulum
// leaves on the field.
module.exports = (kit, C) => {
const { crest, forge, shard, fire, gilded, black, bez, sym, circ, at, loopOf, tube, line, plate, puff, ball, blade, G, S, grow, outline, wire, pyramid } = C;
const { TAU, bake, bronze, gold, finish, metal } = kit;
// Smoked brass for the works, `lit` for its worn bright edges.
const brass = finish('gilt', metal(0x0c0503, 0x220f06, 0x3d1f0b, 0x603414, 0x8a521f, 0xb27a30, 0xdcaa55)), lit = { ...brass, mod: () => 0.22 };
// Glow whose ramp stop is f(x, y) at each splat.
const heat = f => fire(0, 0, f);
// Toothed wheel outline, n teeth between root r and tip R.
const gear = (cx, cy, R, r, n, a0 = 0) => Array.from({ length: n * 4 }, (_, i) => {
  const a = a0 + ((i >> 2) + [0, 0.2, 0.46, 0.66][i & 3]) * TAU / n, q = (i & 3) % 3 ? R : r;
  return [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
});
const turn = (pts, a, [cx, cy]) => pts.map(([x, y]) => [cx + x * Math.cos(a) - y * Math.sin(a), cy + x * Math.sin(a) + y * Math.cos(a)]);
const pt = (c, r, a) => [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r];
const arc = (c, r, a0, a1, n = Math.max(6, Math.ceil(Math.abs(a1 - a0) * r / 0.02))) => Array.from({ length: n + 1 }, (_, i) => pt(c, r, a0 + (a1 - a0) * i / n));
// Faceted crystal over a flat triangle: three facets rising to a peak h over its centroid, a flat back t behind it.
// A backlit band between radii r0 and r1 from a0 to a1 (a whole ring by default), on its keyline.
const band = (c, r0, r1, m, z = 0, a0 = 0, a1 = TAU, h = 0.08) => {
  const full = a1 - a0 >= TAU - 1e-6, n = Math.ceil(Math.abs(a1 - a0) * r1 / 0.02), side = (r, f, t) => full ? arc(c, r, 0, TAU, n).slice(1) : arc(c, r, f, t, n);
  const loops = k => full ? [side(r1 + k), side(Math.max(0.01, r0 - k))] : [[...side(r1 + k, a0 - k / r1, a1 + k / r1), ...side(r0 - k, a1 + k / r0, a0 - k / r0)]];
  plate(loops(0.024), h * 0.66, forge, z - 0.02, { rd: 0.01, res: S().res * 2 });
  puff(loops(0), h, m, z, { width: 0.04, res: S().res * 1.8 });
};
// A backlit disc on a keyline ring.
const disc = (c, r, m, z = 0, h = 0.06) => {
  plate([circ(...c, r + 0.024, 64), circ(...c, r - 0.03, 64)], h * 0.66, forge, z - 0.02, { rd: 0.01, res: S().res * 1.6 });
  puff([circ(...c, r, 72)], h, m, z, { width: 0.05, res: S().res * 2 });
};
// Engraved graduations from r0 out to r1: n + 1 ticks a0..a1, every `major`th reaching twice as far in, bolder.
const ticks = (c, r0, r1, a0, a1, n, z, major = 3, m = black) => {
  for (let i = 0; i <= n; i++) {
    const a = a0 + (a1 - a0) * i / n, big = i % major === 0;
    line(at([pt(c, big ? r0 : (r0 + r1) / 2, a), pt(c, r1, a)], z), big ? 0.014 : 0.008, m);
  }
};
// A smoked-brass wheel: n teeth on a narrow rim, four spokes, its hub alight.
const wheel = (c, R, n, a0 = 0, z = 0, hub = G(6)) => {
  const d = Math.max(0.035, R * 0.2);
  plate([gear(...c, R, R - d, n, a0), circ(...c, R - d - Math.max(0.025, R * 0.12), 28)], 0.07, brass, z);
  for (let i = 0; i < 4; i++) line(at([pt(c, R * 0.15, a0 + i * TAU / 4), pt(c, R - d - 0.01, a0 + i * TAU / 4)], z), Math.max(0.01, R * 0.07), brass);
  ball([...c, z + 0.03], Math.max(0.03, R * 0.24), hub);
};
// `inlay` with a flat-topped glow (it rises over `w` from its edge, so its face holds one tone).
const inset = (P, m, z = 0, w = 0.025, key = 0.022, h = 0.07) => C.inlay(P, m, z, { flat: w, key, h, res: 1.4, ink: forge });
// A leaf from a to b, w at its widest.
const leaf = (a, b, w) => outline([0, 0.12, 0.3, 0.5, 0.7, 0.88, 1].map(t => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]), t => w * Math.sin(Math.PI * t ** 0.85) ** 1.1);
// An arrowhead at p pointing along d (radians).
const head = (p, d, len, w) => [pt(p, len, d), pt(p, w, d + Math.PI / 2), pt(p, len * 0.25, d + Math.PI), pt(p, w, d - Math.PI / 2)];

// HOURGLASS SIGIL: black-glass hourglass of burning amber sand between smoked-brass caps, in a laurel of amber leaves
// rising from a clockwork wheel.
crest('hourglasssigil', () => {
  const N = 0.12, side = [[0.2, 0.64], ...bez([0.25, 0.6], [0.27, 0.34], [0.05, 0.26], [0.036, N], 9)];
  const xAt = y => { const i = Math.max(0, side.findIndex((p, j) => side[j + 1] && side[j + 1][1] <= y)), s = side[i], q = side[i + 1]; return s[0] + (q[0] - s[0]) * (y - s[1]) / ((q[1] - s[1]) || 1); };
  for (const k of [-1, 1]) {
    const stem = bez([k * 0.04, -0.58], [k * 0.72, -0.58], [k * 0.84, 0.06], [k * 0.52, 0.7], 13);
    wire(stem, t => 0.02 * (1 - 0.5 * t), brass, -0.03);
    const sprig = (p, a, len, w) => inset(leaf(p, pt(p, len, a), w), G(5), 0, 0.02, 0.016);
    for (let i = 2; i < 12; i++) {
      const p = stem[i], q = stem[i + 1], d = Math.atan2(q[1] - p[1], q[0] - p[0]);
      sprig(p, d + (i % 2 ? 0.62 : -0.62) * k, 0.2 - 0.005 * i, 0.04 - 0.0012 * i);
    }
    const e = stem[12], d = Math.atan2(e[1] - stem[11][1], e[0] - stem[11][0]);
    sprig(e, d, 0.18, 0.032);
  }
  wheel([0, -0.58], 0.15, 12, 0.13, -0.05);
  const bulb = sym([[0, 0.64], ...side, ...side.slice(0, -1).reverse().map(([x, y]) => [x, 2 * N - y]), [0, 2 * N - 0.64]]);
  plate([grow(bulb, 0.03), grow(bulb, -0.03)], 0.05, forge, -0.03, { rd: 0.01, res: S().res * 1.6 });
  puff([bulb], 0.1, black, 0, { res: S().res * 1.8 });
  const sand = sym([[0, 0.42], [0.1, 0.435], [xAt(0.46) - 0.035, 0.46], ...[0.39, 0.33, 0.27, 0.21].map(y => [xAt(y) - 0.03, y]), [0.012, N + 0.05]]);
  inset(sand, heat((x, y) => y < 0.24 ? 6 : 5), 0.04, 0.03, 0.012);
  line([[0, N + 0.06, 0.08], [0, -0.09, 0.08]], 0.013, G(7));
  const pile = sym([[0, -0.08], [0.05, -0.14], [xAt(0.6) - 0.035, -0.37]]);
  inset(pile, heat((x, y) => y > -0.16 ? 6 : 5), 0.04, 0.03, 0.012);
  for (const s of [1, -1]) {
    const y = N + s * 0.52, cap = [[-0.36, y], [0.36, y], [0.32, y + s * 0.09], [-0.32, y + s * 0.09]];
    plate([cap], 0.14, brass);
    line([[-0.34, y + s * 0.014, 0.072], [0.34, y + s * 0.014, 0.072]], 0.009, lit);
  }
  for (const k of [-1, 1]) {
    tube([[k * 0.29, N - 0.52, 0], [k * 0.29, N + 0.52, 0]], 0.022, 0.022, brass);
    line([[k * 0.29 - 0.008, N - 0.5, 0.022], [k * 0.29 - 0.008, N + 0.5, 0.022]], 0.006, lit);
    ball([k * 0.29, N, 0], 0.042, brass);
  }
  blade([0, N + 0.61, 0], [0, 0.94, 0], 0.045, 0.3, lit);
});

// REWIND PENDULUM: a smoked-brass pendulum swung out over its backlit swing scale, trailing its arc, and an amber
// arrow turning counter-clockwise round its pivot wheel.
crest('rewindpendulum', () => {
  const P = [0, 0.58], sw = (r, a) => [P[0] + Math.sin(a) * r, P[1] - Math.cos(a) * r];
  const R = 1.14, A = 0.7, wide = t => 0.014 + 0.085 * Math.sin(Math.PI * t) ** 0.7;
  inset(outline(Array.from({ length: 41 }, (_, i) => sw(R, -A + 2 * A * i / 40)), wide), heat(x => Math.abs(x) < 0.2 ? 6 : 5), 0, 0.03, 0.024, 0.08);
  for (let i = -12; i <= 12; i++) {
    const a = i * 0.05, w = wide((a + A) / (2 * A)), big = i % 4 === 0;
    line(at([sw(R + w + 0.01, a), sw(R + w - (big ? 0.12 : 0.06), a)], 0.05), big ? 0.014 : 0.008, black);
  }
  const L = 0.9, th = 0.48, rb = 0.16;
  for (const r of [L - 0.08, L + 0.08]) wire(Array.from({ length: 14 }, (_, i) => sw(r, th - 0.5 + 0.32 * i / 13)), t => 0.004 + 0.012 * t, G(5), -0.04);
  tube([[...P, 0], [...sw(L - rb, th), 0]], 0.03, 0.024, brass);
  line(at([sw(0.2, th), sw(L - rb - 0.02, th)].map(p => [p[0] - 0.01, p[1]]), 0.026), 0.007, lit);
  const bob = sw(L, th);
  plate([circ(...bob, rb + 0.04, 44), circ(...bob, rb - 0.005, 44)], 0.11, brass);
  line(at(loopOf(circ(...bob, rb + 0.022, 44)), 0.056), 0.008, lit);
  puff([circ(...bob, rb, 44)], 0.08, heat((x, y) => Math.hypot(x - bob[0], y - bob[1]) < 0.085 ? 6 : 5), 0, { width: 0.05 });
  ball([...bob, 0.05], 0.042, G(7));
  wheel(P, 0.17, 12, 0.1, 0.02);
  const a0 = -0.5, a1 = Math.PI + 0.35;
  inset(outline(arc(P, 0.31, a0, a1), () => 0.028), G(6), 0.01, 0.02, 0.024);
  inset(head(pt(P, 0.31, a1), a1 + Math.PI / 2, 0.13, 0.085), G(6), 0.01, 0.025, 0.024);
});

// METRONOME SPIRE: a tall metronome framed in a graduated amber band, black within, its amber needle swung out past
// the spire with a brass weight, standing on a meshed gear train.
crest('metronomespire', () => {
  wheel([0, -0.47], 0.22, 14, 0, -0.07);
  for (const k of [-1, 1]) wheel([k * 0.34, -0.51], 0.16, 10, k * 0.16, -0.07);
  const shell = [[-0.42, -0.39], [0.42, -0.39], [0.08, 0.72], [-0.08, 0.72]], face = [[-0.31, -0.32], [0.31, -0.32], [0.04, 0.62], [-0.04, 0.62]];
  plate([grow(shell, 0.024), grow(face, -0.024)], 0.06, forge, -0.02, { rd: 0.01, res: S().res * 1.4 });
  puff([shell, face], 0.08, G(5), 0, { width: 0.025, res: S().res * 1.4 });
  plate([face], 0.06, black, -0.01, { res: S().res * 1.8 });
  for (const k of [-1, 1]) {
    const a = [k * 0.42, -0.39], b = [k * 0.08, 0.72], l = Math.hypot(b[0] - a[0], b[1] - a[1]), n = [k * (b[1] - a[1]) / l, -k * (b[0] - a[0]) / l];
    for (let i = 1; i < 12; i++) {
      const t = i / 12, p = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t], len = i % 3 ? 0.05 : 0.095;
      line(at([[p[0] + n[0] * 0.01, p[1] + n[1] * 0.01], [p[0] - n[0] * len, p[1] - n[1] * len]], 0.05), i % 3 ? 0.008 : 0.013, black);
    }
  }
  for (let i = 0; i < 9; i++) {
    const y = -0.13 + i * 0.08, w = 0.08 - i * 0.0055;
    line([[-w, y, 0.045], [w, y, 0.045]], i % 2 ? 0.007 : 0.013, G(i % 2 ? 4 : 5));
  }
  blade([0, 0.72, 0], [0, 0.95, 0], 0.05, 0.3, lit);
  const piv = [0, -0.19], tilt = 0.37, dir = [-Math.sin(tilt), Math.cos(tilt)], on = t => [piv[0] + dir[0] * t, piv[1] + dir[1] * t];
  inset(outline([on(-0.05), on(0.4), on(0.8), on(1.16)], t => 0.04 * (1 - t) + 0.006), G(5), 0.07, 0.015);
  line(at([on(0.05), on(1.02)], 0.11), t => 0.005 * (1 - t) + 0.002, G(6));
  const weight = turn([[-0.085, -0.07], [0.085, -0.07], [0.058, 0.07], [-0.058, 0.07]], tilt, on(0.62));
  plate([weight], 0.08, brass, 0.1);
  line(at(turn([[-0.075, 0.055], [0.075, 0.055]], tilt, on(0.62)), 0.142), 0.008, lit);
  ball([...piv, 0.1], 0.05, brass);
  ball([...piv, 0.14], 0.025, G(7));
});

// STASIS DIAL: a smoked-brass wheel round a graduated amber dial; within it a golden face holds a white spark still at
// the pivot of its stopped hands.
crest('stasisdial', () => {
  const c = [0, 0.12], r = (x, y) => Math.hypot(x - c[0], y - c[1]) / 0.46;
  plate([gear(...c, 0.8, 0.725, 32, 0), circ(...c, 0.69, 72)], 0.06, brass, 0, { res: S().res * 1.3 });
  line(at(loopOf(circ(...c, 0.7, 72)), 0.032), 0.009, lit);
  band(c, 0.53, 0.665, G(5));
  ticks(c, 0.555, 0.67, Math.PI / 2, Math.PI / 2 - TAU * 23 / 24, 23, 0.05, 2);
  disc(c, 0.46, heat((x, y) => 6.6 - 2.9 * r(x, y)));
  for (const [a, len, w] of [[Math.PI / 2, 0.6, 0.05], [-Math.PI / 6 + 0.06, 0.36, 0.07]]) {
    blade([...c, 0.07], [...pt(c, len, a), 0.07], w + 0.018, 0.2, black);
    blade([...c, 0.08], [...pt(c, len * 0.85, a), 0.08], w * 0.35, 0.2, lit);
  }
  S().ball([...c, 0.09], [0.1, 0.1, 0.03], black);
  for (let i = 0; i < 4; i++) {
    const a = Math.PI / 4 + i * Math.PI / 2, tip = pt(c, 0.26, a);
    blade([...c, 0.1], [...tip, 0.1], 0.06, 0, black);
    blade([...c, 0.12], [...tip, 0.12], 0.036, 0, G(7));
  }
  ball([...c, 0.14], 0.055, G(7));
});

// SUNDIAL PRISM: a black half-dial in a graduated amber rim, a faceted amber gnomon, and the shadow it threw replayed
// in light three times, fading.
crest('sundialprism', () => {
  const O = [0, -0.44], R = 0.92, Ri = R - 0.14;
  plate([arc(O, Ri, 0, Math.PI)], 0.06, black, -0.02, { res: S().res * 2 });
  band(O, Ri, R, G(5), 0, 0, Math.PI);
  ticks(O, Ri + 0.02, R + 0.005, 0, Math.PI, 24, 0.05, 2);
  for (let i = 1; i < 12; i++) line(at([pt(O, 0.16, i * Math.PI / 12), pt(O, Ri - 0.04, i * Math.PI / 12)], 0.0), 0.005, G(3));
  [[0.6, 5], [0.72, 4], [0.84, 3]].forEach(([f, k], i) => {
    const a = f * Math.PI, w = 0.1 - i * 0.015, r = Ri - 0.06;
    inset([pt(O, 0.04, a), pt(O, r, a - w), pt(O, r + 0.05, a), pt(O, r, a + w)], G(k), 0.02, 0.02, 0.02, 0.05);
  });
  line(at([[-R - 0.01, O[1] - 0.01], [R + 0.01, O[1] - 0.01]], 0.0), 0.024, brass);
  line(at([[-R, O[1] + 0.004], [R, O[1] + 0.004]], 0.02), 0.007, lit);
  const tri = [[-0.03, O[1]], [0.36, O[1]], [-0.03, 0.84]];
  plate([grow(tri, 0.03)], 0.04, forge, 0.02, { rd: 0.01, res: S().res * 1.6 });
  pyramid(tri, 0.1, 0.006, shard(1, 7), 0.06, { res: S().res * 1.5 });
  line(at([tri[2], tri[1]], 0.07), 0.014, lit);
  line(at([tri[0], tri[2]], 0.07), 0.014, lit);
  for (const a of [0, Math.PI / 2]) blade([tri[2][0] - Math.cos(a) * 0.09, tri[2][1] - Math.sin(a) * 0.09, 0.1], [tri[2][0] + Math.cos(a) * 0.09, tri[2][1] + Math.sin(a) * 0.09, 0.1], 0.02, 0.5, G(7));
  ball([...tri[2], 0.11], 0.03, G(7));
});

// The anchor a Rewind Pendulum drives where its foe will be snapped back: a brass stake through a dial ring, a clock
// hand lying across it and a pendulum bob for a finial, over a faint rune circle.
bake('chrono_anchor', 0.014, s => {
  C.use(s);
  const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]], upright = [[1, 0, 0], [0, 0, 1], [0, -1, 0]], at = (r, a, y) => [Math.cos(a) * r, y, Math.sin(a) * r];
  const rune = { ...gold, v: 0.3 }, bright = { ...gold, v: 0.55 }, fine = { res: 0.01 };
  s.torus([0, 0.014, 0], 0.21, 0.008, rune, fine);
  for (let i = 0; i < 4; i++) s.tube([at(0.21, i * Math.PI / 2, 0.014), at(0.27, i * Math.PI / 2, 0.014)], 0.009, 0.003, rune, fine);
  s.lathe([0, -0.04, 0], 0.34, t => t < 0.2 ? 0.006 + 0.02 * t / 0.2 : 0.026 - 0.008 * (t - 0.2) / 0.8, bronze);
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2 + Math.PI / 4;
    s.tube([at(0.02, a, 0.09), at(0.065, a, 0)], 0.01, 0.005, bronze);
  }
  s.torus([0, 0.05, 0], 0.03, 0.009, gilded);
  // Dial: a thin gilt-lined ring on four bronze spokes, hour marks, and the hand lying across it, its tip alight.
  const y = 0.22;
  s.torus([0, y, 0], 0.17, 0.011, bronze, fine);
  s.torus([0, y + 0.008, 0], 0.17, 0.006, gilded, fine);
  s.torus([0, y, 0], 0.03, 0.01, bronze);
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12, major = i % 3 === 0;
    s.tube([at(major ? 0.11 : 0.135, a, y + 0.006), at(0.165, a, y + 0.006)], major ? 0.01 : 0.006, major ? 0.01 : 0.006, gilded, fine);
    if (major) s.tube([at(0.03, a, y), at(0.12, a, y)], 0.006, 0.006, bronze, fine);
  }
  s.extrude([[[-0.024, -0.05], [0.024, -0.05], [0.032, 0.08], [0, 0.15], [-0.032, 0.08]]], [0, y + 0.012, 0], 0.016, gilded, { ax: flat });
  s.ball([0, y + 0.024, 0.1], [0.018, 0.01, 0.026], bright);
  // Pendulum bob finial.
  s.tube([[0, 0.3, 0], [0, 0.34, 0]], 0.009, 0.009, bronze);
  s.ball([0, 0.385, 0], [0.05, 0.05, 0.022], bronze);
  s.torus([0, 0.385, 0], 0.05, 0.008, gilded, { ax: upright });
  for (const z of [0.022, -0.022]) s.ball([0, 0.385, z], 0.016, bright);
}, { smooth: 1.2 });
};
