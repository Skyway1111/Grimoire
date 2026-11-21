// Tide crests, one per spell (towers.md): aquamarine water on dark iron keylines, bound in bronze, a pearl of nacre.
// Motif: the woodblock wave, a crest curling over with foam fingers clawing off its lip, and the droplets it throws.
module.exports = (kit, { crest, forge, nacre, sig, tone, shard, black, at, circ, line, plate, puff, ring, ball, blade, G, S, grow, outline, inlay, wire, sym, bez }) => {
const { TAU, bronze } = kit;
const pearly = { ...nacre, mod: (x, y, z) => 0.09 * Math.sin(y * 45 + x * 23 + 1.8 * Math.sin(14 * z)) };
const deep = { ...forge, mod: () => -0.25 }, swell = shard(4, 5.5);
// Water across a wave's spine sp (half-width w, outer side s): deep in the barrel of the curl, light toward its lip.
const water = (sp, w, s, lo = 3.9, hi = 5.3) => tone(sig, (nx, ny, nz, x, y) => {
  let d = 1e9, i = 0;
  sp.forEach(([px, py], j) => { const e = (x - px) ** 2 + (y - py) ** 2; if (e < d) { d = e; i = j; } });
  const a = sp[Math.max(0, i - 1)], b = sp[Math.min(sp.length - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1];
  const o = s * ((y - sp[i][1]) * dx - (x - sp[i][0]) * dy) / Math.hypot(dx, dy) / w(i / (sp.length - 1));
  return lo + (hi - lo) * Math.max(0, Math.min(1, 0.5 + 0.5 * o));
});

// An inlay sampled coarser, for broad forms.
const slab = (P, m, z = 0, key = 0.026, h = 0.09, res = 0.027) => inlay(P, m, z, { key, h, res: res / S().res, ink: forge });
// A curve from p heading a, len long, turning k(t) radians per unit length as it goes (negative: clockwise).
const sweep = (p, a, len, k, n = 48) => {
  const pts = [p], ds = len / (n - 1);
  for (let i = 1, [x, y] = p; i < n; i++) { a += k((i - 0.5) / (n - 1)) * ds; x += Math.cos(a) * ds; y += Math.sin(a) * ds; pts.push([x, y]); }
  return pts;
};
// The curve sp moved d(t) to its side s (1: left of travel, -1: right).
const side = (sp, d, s = 1) => sp.map((p, i) => {
  const a = sp[Math.max(0, i - 1)], b = sp[Math.min(sp.length - 1, i + 1)], k = s * d(i / (sp.length - 1)) / Math.hypot(b[0] - a[0], b[1] - a[1]);
  return [p[0] - (b[1] - a[1]) * k, p[1] + (b[0] - a[0]) * k];
});
// Teardrop of radius r about c, its point d radii out at angle a.
const tear = (c, r, a = Math.PI / 2, d = 2.3, n = 22) => {
  const al = Math.acos(1 / d);
  return [[c[0] + Math.cos(a) * r * d, c[1] + Math.sin(a) * r * d], ...Array.from({ length: n }, (_, i) => { const b = a - al - (TAU - 2 * al) * i / (n - 1); return [c[0] + Math.cos(b) * r, c[1] + Math.sin(b) * r]; })];
};
const drop = (c, r, a = Math.PI / 2, m = pearly, z = 0.02) => inlay(tear(c, r, a), m, z, { key: 0.018, h: r * 1.2, ink: forge });
// A woodblock wave along spine sp: a body of half-width w(t) on its keyline, a white lip down its outer side s, foam fingers
// clawing forward off the lip at fractions f.
const wave = (sp, w, s, f, { body = water(sp, w, s), z = 0, len = 0.13, fw = 0.026, lip = [0.2, 0.9], key = 0.026 } = {}) => {
  slab(outline(sp, w), body, z, key);
  const n = sp.length - 1, i0 = Math.round(lip[0] * n), i1 = Math.round(lip[1] * n), rim = side(sp, t => w(t) * 0.8, s);
  S().stroke(at(side(sp, t => w(t) * 0.55, s).slice(i0, i1 + 1), z + 0.05), t => 0.014 * Math.sin(Math.PI * t) + 0.003, 0, G(6.8));
  for (const u of f) {
    const i = Math.round(u * n), a0 = sp[Math.max(0, i - 1)], b0 = sp[Math.min(n, i + 1)];
    let a = Math.atan2(b0[1] - a0[1], b0[0] - a0[0]) + s * (Math.PI / 2 - 0.35), p = rim[i];
    const pts = [p];
    for (let j = 0; j < 5; j++) { p = [p[0] + Math.cos(a) * len / 5, p[1] + Math.sin(a) * len / 5]; pts.push(p); a -= s * 0.4; }
    wire(pts, t => fw * (1 - t) + 0.004, G(6.3), z + 0.015);
  }
};

// TIDE BASIN: a crescent of water whose upper horn rears into a breaking curl, foam clawing off its lip over the pearl
// it cradles; a bronze rim rides its back.
crest('tidebasin', () => {
  const tc = 0.66, sp = sweep([0.537, -0.343], -2.25, 3.9, t => t < tc ? -1.5625 : -(1.5625 + 10 * ((t - tc) / (1 - tc)) ** 1.3), 84);
  const w = t => t < 0.4 ? 0.145 * Math.sin(Math.PI / 2 * t / 0.4) ** 0.85 + 0.003 : 0.145 - 0.141 * ((t - 0.4) / 0.6) ** 1.1;
  wave(sp, w, 1, [0.59, 0.65, 0.71, 0.77, 0.83], { len: 0.2, fw: 0.034, lip: [0.4, 0.93], key: 0.036 });
  const back = side(sp, t => w(t) + 0.022);
  line(at(back.slice(6, 52), 0.012), 0.013, bronze);
  for (const i of [14, 30, 46]) ball([...back[i], 0.02], 0.028, bronze);
  S().stroke(at(side(sp, t => w(t) * 0.35, -1).slice(10, 54), 0.05), t => 0.01 * Math.sin(Math.PI * t) + 0.003, 0, G(6.2));
  const P = [0.2, -0.06, 0];
  S().ball(P, [0.2, 0.2, 0.16], pearly, { res: 0.016 });
  ring(0.215, 0.016, bronze, P);
  for (const a of [0, Math.PI / 2]) blade([P[0] - 0.07 - Math.cos(a) * 0.08, P[1] + 0.07 - Math.sin(a) * 0.08, 0.15], [P[0] - 0.07 + Math.cos(a) * 0.08, P[1] + 0.07 + Math.sin(a) * 0.08, 0.15], 0.014, 0.5, G(7));
  for (const [x, y, r, a] of [[0.6, 0.2, 0.04, 2.0], [0.68, 0.0, 0.032, 1.9], [0.64, -0.52, 0.036, 1.8]]) drop([x, y], r, a);
});

// SLUICE GATE: a raised gate in a bronze-bound arch; the torrent it looses bursts out at the threshold into two waves
// breaking outward, an omega of water.
crest('sluicegate', () => {
  const arch = (w, s, y0) => [[w, y0], [w, s], ...circ(0, s, w, 28, 0, Math.PI).slice(1), [-w, s], [-w, y0]];
  const O = arch(0.47, 0.32, -0.3), I = arch(0.39, 0.32, -0.3);
  plate([[...O, ...I.slice().reverse()]], 0.1, forge, 0, { res: 0.03 });
  for (const L of [O, I]) line(at(L, 0.052), 0.011, bronze);
  // The raised gate fills the arch: a dark panel latticed in bronze, its iron teeth bared over the torrent.
  plate([[...circ(0, 0.32, 0.39, 28, 0, Math.PI), [-0.39, 0.22], [0.39, 0.22]]], 0.05, black, -0.03, { res: 0.03 });
  for (const x of [-0.2, 0, 0.2]) line([[x, 0.24, 0.0], [x, 0.32 + Math.sqrt(0.39 ** 2 - x * x) - 0.02, 0.0]], 0.009, bronze);
  for (const y of [0.34, 0.5]) line([[-Math.sqrt(0.39 ** 2 - Math.max(0, y - 0.32) ** 2) + 0.02, y, 0.0], [Math.sqrt(0.39 ** 2 - Math.max(0, y - 0.32) ** 2) - 0.02, y, 0.0]], 0.009, bronze);
  drop([0, 0.6], 0.05, -Math.PI / 2, pearly, 0.03);
  line([[-0.39, 0.23, 0.03], [0.39, 0.23, 0.03]], 0.02, forge);
  for (let i = 0; i < 4; i++) blade([-0.255 + i * 0.17, 0.24, 0.04], [-0.255 + i * 0.17, 0.04, 0.04], 0.05, 0.15, black);
  // The torrent, woodblock streaks down its fall.
  slab([[-0.37, 0.21], [0.37, 0.21], [0.41, -0.38], [-0.41, -0.38]], tone(sig, (nx, ny, nz, x, y) => 4 + 1.3 * (y + 0.38) / 0.6), -0.02);
  for (const [x, y0, y1] of [[-0.27, 0.0, -0.3], [-0.13, 0.12, -0.34], [0.0, 0.03, -0.36], [0.13, 0.12, -0.34], [0.27, 0.0, -0.3]]) S().stroke(at([[x, y0], [x * 1.1, y1]], 0.03), t => 0.01 * Math.sin(Math.PI * t) + 0.003, 0, G(6.6));
  for (const k of [-1, 1]) {
    const sp = sweep([k * 0.1, -0.5], Math.PI / 2 - k * 0.55, 1.2, t => -k * (1.5 + 13 * t * t), 56);
    wave(sp, t => 0.11 * Math.sin(Math.PI / 2 * Math.min(1, 0.3 + t * 3)) * (1 - 0.9 * t) + 0.004, k, [0.3, 0.38, 0.46, 0.54, 0.62], { len: 0.14, lip: [0.15, 0.8], z: 0.05 });
  }
});

// MONSOON SPIRE: a crown of scrolling cloud on a bronze band, a squall of rain spears driven slant out of it.
crest('monsoonspire', () => {
  for (let i = 0; i < 6; i++) {
    const x = -0.46 + i * 0.19, len = i % 2 ? 0.92 : 0.72, a = -Math.PI / 2 - 0.36, e = [x + Math.cos(a) * len, 0.22 + Math.sin(a) * len];
    wire([[x, 0.22], e], t => 0.004 + 0.03 * Math.sin(Math.PI * Math.min(1, t * 0.62 / 0.5)) * (t < 0.75 ? 1 : (1 - t) / 0.25), G(5.4), -0.08);
    S().stroke(at([[x + Math.cos(a) * len * 0.3, 0.22 + Math.sin(a) * len * 0.3], [x + Math.cos(a) * len * 0.92, 0.22 + Math.sin(a) * len * 0.92]], -0.04), t => 0.008 * Math.sin(Math.PI * t) + 0.002, 0, G(7));
  }
  const lobes = [[0, 0.56, 0.26, -0.08, 1], [-0.4, 0.46, 0.2, -0.03, -1], [0.4, 0.46, 0.2, -0.03, 1], [-0.68, 0.32, 0.15, 0.02, -1], [0.68, 0.32, 0.15, 0.02, 1], [-0.2, 0.3, 0.18, 0.02, -1], [0.2, 0.3, 0.18, 0.02, 1]];
  for (const [cx, cy, r, z, s] of lobes) {
    slab(circ(cx, cy, r, 36), swell, z);
    wire(Array.from({ length: 30 }, (_, i) => { const t = i / 29, a = Math.PI / 2 + s * (0.6 + t * 7.5), q = r * (0.72 - 0.6 * t); return [cx + Math.cos(a) * q, cy + Math.sin(a) * q * 0.9]; }), t => 0.014 * (1 - 0.6 * t), G(6.6), z + 0.05);
  }
  line([[-0.62, 0.16, 0.04], [0.62, 0.16, 0.04]], 0.016, bronze);
  for (const x of [-0.62, 0, 0.62]) ball([x, 0.16, 0.05], 0.03, bronze);
});

// DEW BELL: a great droplet of water holding a pierced bell of light that hangs from two curling crests; its ring
// spreads as ripples beneath.
crest('dewbell', () => {
  const C = [0, -0.16], O = tear(C, 0.52, Math.PI / 2, 2.0, 56), I = grow(O, -0.085);
  plate([grow(O, 0.026)], 0.06, deep, -0.03, { rd: 0.01, res: 0.03 });
  puff([O, I.slice().reverse()], 0.1, swell, 0, { res: 0.027 });
  line(at([...O, O[0]], 0.012), 0.012, bronze);
  const bell = sym([[0, 0.36], [0.09, 0.36], ...bez([0.15, 0.34], [0.2, 0.3], [0.19, 0.1], [0.2, -0.02], 8), ...bez([0.21, -0.06], [0.24, -0.15], [0.33, -0.18], [0.37, -0.24], 8), [0.36, -0.28], [0.3, -0.29], [0, -0.27]]);
  slab(bell, shard(4, 6.1), 0.02, 0.022, 0.16, 0.024);
  for (const [y, h] of [[0.27, 0.17], [-0.21, 0.32]]) line([[-h, y, 0.09], [h, y, 0.09]], 0.014, bronze);
  for (let i = -1; i <= 1; i++) drop([i * 0.1, 0.05], 0.036, Math.PI / 2, deep, 0.07);
  for (const k of [-1, 1]) {
    const sp = sweep([k * 0.02, 0.36], Math.PI / 2 + k * 0.25, 0.46, t => -k * (4.5 + 20 * t), 32);
    wave(sp, t => 0.045 * (1 - 0.8 * t) + 0.004, k, [0.35, 0.55], { len: 0.07, lip: [0.2, 0.8], z: 0.03 });
  }
  ball([0, -0.33, 0.05], 0.045, G(7));
  for (const [rx, ry, k] of [[0.17, 0.045, 6.5], [0.31, 0.085, 5.8]]) wire(Array.from({ length: 41 }, (_, i) => [Math.cos(i * TAU / 40) * rx, -0.45 + Math.sin(i * TAU / 40) * ry]), () => 0.008, G(k), 0.03);
  ring(0.04, 0.012, bronze, [0, 0.62, 0.03]);
});

// MAELSTROM SIPHON: a whirlpool of water wound in to its white-hot eye, foam clawing off its outer lip, and the razor
// jet it fires back out.
crest('maelstromsiphon', () => {
  const E = [0, -0.06], turns = 2.3, r0 = 0.62, r1 = 0.07, a0 = 2.5;
  const sp = Array.from({ length: 120 }, (_, i) => { const t = i / 119, a = a0 - turns * TAU * t, r = r0 - (r0 - r1) * t; return [E[0] + Math.cos(a) * r, E[1] + Math.sin(a) * r]; });
  const w = t => (0.08 - 0.05 * t) * Math.min(1, t / 0.06) ** 0.5 + 0.004;
  wave(sp, w, 1, [0.06, 0.11, 0.16, 0.21, 0.26, 0.31], { len: 0.13, lip: [0.04, 0.7], key: 0.03 });
  line(at(side(sp, t => w(t) + 0.02).slice(40, 115), 0.01), 0.01, bronze);
  ring(0.055, 0.016, bronze, [...E, 0]);
  ball([...E, 0.02], 0.04, G(7));
  const T = [0.62, 0.9], d = Math.atan2(T[1] - E[1], T[0] - E[0]);
  S().stroke([[...E, 0.05], [...T, 0.05]], t => 0.06 * (1 - t) + 0.012, 0, forge);
  blade([...E, 0.07], [...T, 0.07], 0.045, 0.05, G(5.6));
  S().stroke([[E[0] + Math.cos(d) * 0.05, E[1] + Math.sin(d) * 0.05, 0.1], [T[0] - Math.cos(d) * 0.1, T[1] - Math.sin(d) * 0.1, 0.1]], t => 0.014 * (1 - t) + 0.003, 0, G(7));
  drop([-0.62, 0.52], 0.036, -0.9);
});
};
