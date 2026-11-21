// Landmarks of the Drowned Vale: the sentinel statue, gothic ruins, the portal gate and its astrolabe, the banner standard,
// the player wall, and wayside set pieces (shrine, sarcophagus, obelisk, fallen colossus head).
module.exports = ({ finish, bake: bakeKit, material, metal, glow, TAU, upright, rotY, rotZ, mul3, moss, darkIron, silver, bronze, ghost, ember, crimson, dark }) => {
// Night shows about the lower two thirds of a ramp; the top stops are for lamp and spell light.
const ash    = material(0x0a0a1c, 0x13172e, 0x1e2a45, 0x2e425c, 0x486074, 0x6c8790, 0x9fb6ae, 0xdae5cc);
const tuff   = material(0x0b0b1c, 0x151830, 0x222846, 0x343c5c, 0x4c5672, 0x6c768c, 0x9aa2ae, 0xd2d8d4);
const marble = finish('marble', material(0x0b0d20, 0x151f36, 0x24354e, 0x3a516a, 0x587286, 0x7f99a4, 0xadc2c0, 0xe2ead8));
const patina = finish('steel', metal(0x070c12, 0x0e1820, 0x172630, 0x22363e, 0x30494d, 0x46625f, 0x678680));
const gilt   = finish('gilt', metal(0x180f08, 0x2f1d0d, 0x533317, 0x7e5322, 0xac7b33, 0xd7ab4f, 0xf5d987, 0xfff4c5));
const halo   = glow(0x4a200c, 0x8a4614, 0xc47a24, 0xe8a83c, 0xfcd472);
const rune   = glow(0x3c4c5e, 0x7890a4, 0xb9d0d8, 0xf0fbf6);
const wax    = finish('wax', material(0x2a2224, 0x55443e, 0x8c7663, 0xc4ad8e, 0xeee0c0));
// Lichen and moss grown into stone: darker and cooler than living moss, so a ruin's tops read as weathered, not as lawn.
const lichen = finish('velvet', material(0x080c18, 0x0f1724, 0x18242e, 0x24343a, 0x344642, 0x485c54));
const bloom  = finish('cloth', material(0x1c0b20, 0x381432, 0x5a2248, 0x823860, 0xac5c7c, 0xd896a4));
const LIT = { amb: 0.3, sky: 0.34, aoK: 1.8 };
// Each bake hands its splat builder to the leaf helper below.
let B;
const bake = (name, res, build, opts) => bakeKit(name, res, (s, b) => { B = b; build(s); }, opts);

const rnd = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const sstep = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const hash = (i, j) => { const v = Math.sin(i * 127.1 + j * 311.7) * 43758.5453; return v - Math.floor(v); };
const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]];
const X = [1, 0, 0], Y = [0, 1, 0], Z = [0, 0, 1];
const circle = (r, n = 40, cx = 0, cy = 0) => Array.from({ length: n }, (_, i) => [cx + Math.cos(i * TAU / n) * r, cy + Math.sin(i * TAU / n) * r]);
// Piecewise smooth curve through rows [x, ...values]; returns the values at x.
const curve = pts => x => {
  let i = 0;
  while (i < pts.length - 2 && x > pts[i + 1][0]) i++;
  const [x0, ...a] = pts[i], [x1, ...b] = pts[i + 1], u = sstep(x0, x1, x);
  return a.map((v, k) => lerp(v, b[k], u));
};

// Stone: moss takes the upward faces, chisel wear lightens edges, each block gets its own tone.
const mossy = (m, k = 0.8) => ({ ...m, by: [{ a: 'up', from: 0.7, to: 0.7 + 0.75 * k, ramp: lichen.r, edge: 0.9, t: -0.1 }], wear: { t: 0.2 } });
const ashlar = mossy(ash), course = mossy(tuff), bare = { ...ash, wear: { t: 0.2 } }, scar = { ...tuff, b: -0.12 };
// Painted coursing for big faces: mortar joints and a tone per block, courses ch tall, blocks bl long.
const coursed = (m, ch = 0.17, bl = 0.36) => ({ ...m, mod: (x, y, z, ny) => {
  const j = Math.floor(y / ch), u = (x + z) / bl + (j % 2) * 0.5, i = Math.floor(u);
  return (hash(i, j) - 0.5) * 0.16 - (ny < 0.6 && (y / ch - j < 0.13 || u - i < 0.06) ? 0.2 : 0);
} });
const stone = (s, c, h, mat = ashlar, o = {}) => s.box(c, h, mat, { rd: 0.02, ...o });
const pickStone = R => ({ ...(R() < 0.2 ? course : ashlar), b: (R() - 0.5) * 0.1 });
// Running-bond masonry filling the box (centre c, half h): `rows` courses of `per` stones along x (or z when `turn`), dark core in the joints.
function bond(s, c, h, rows, per, R, o = {}) {
  const { turn, drop = () => false } = o, [hx, hy, hz] = h, L = turn ? hz : hx, D = turn ? hx : hz, ch = 2 * hy / rows;
  s.box(c, [hx - 0.02, hy - 0.01, hz - 0.02], dark, { res: s.res * 1.6 });
  for (let j = 0; j < rows; j++) {
    const n = per + (j % 2), cuts = [-L];
    for (let i = 1; i < n; i++) cuts.push(-L + 2 * L * (j % 2 ? (i - 0.5) / per : i / per) + (R() - 0.5) * 0.12 * L / per);
    cuts.push(L);
    for (let i = 0; i < n; i++) {
      if (drop(j, i, n)) { R(); R(); R(); continue; }
      const a = (cuts[i] + cuts[i + 1]) / 2, l = (cuts[i + 1] - cuts[i]) / 2 - 0.007, d = D + (R() - 0.6) * 0.016, y = c[1] - hy + ch * (j + 0.5);
      stone(s, turn ? [c[0], y, c[2] + a] : [c[0] + a, y, c[2]], turn ? [d, ch / 2 - 0.007, l] : [l, ch / 2 - 0.007, d], pickStone(R));
    }
  }
}

// Sunburst sigil in the plane (U, V) at c: boss, ring and rays alternating long and short. The realm's heraldry; `eye` opens it.
function sunburst(s, c, r, mat, o = {}) {
  const { U = X, V = Y, n = 12, res = Math.max(0.009, r * 0.09), eye } = o, N = cross(U, V);
  const at = (a, q) => c.map((v, k) => v + (U[k] * Math.cos(a) + V[k] * Math.sin(a)) * q * r);
  s.torus(c, r * 0.46, r * 0.06, mat, { ax: [U, N, V], res });
  for (let i = 0; i < n; i++) {
    const a = i * TAU / n + TAU / 4;
    s.tube([at(a, 0.52), at(a, i % 2 ? 0.76 : 1)], r * (i % 2 ? 0.05 : 0.075), r * 0.02, mat, { res });
  }
  if (eye) {
    for (const k of [-1, 1]) s.tube([-1, -0.5, 0, 0.5, 1].map(t => c.map((v, j) => v + U[j] * t * 0.36 * r + V[j] * k * (1 - t * t) * 0.18 * r)), r * 0.04, r * 0.04, mat, { res });
    s.ball(c, r * 0.1, eye, { res, whole: true });
  } else s.ball(c, r * 0.2, mat, { res });
}

// Rune glyphs: stroke figures of height h at frames f(i) = [origin, right, up].
const GLYPHS = [[[0, -1], [0, 1]], [[-0.5, -1], [0, 1], [0.5, -1]], [[-0.45, 1], [0.45, 0], [-0.45, -1]], [[-0.4, -1], [-0.4, 1], [0.4, 0.3], [-0.4, -0.2]],
  [[-0.5, 1], [0.5, 1], [0, 0], [0, -1]], [[0.4, 1], [-0.4, 0.4], [0.4, -0.4], [-0.4, -1]], [[-0.4, 1], [0.4, -1], [0.4, 1], [-0.4, -1]], [[0, 1], [0.5, 0], [0, -1], [-0.5, 0], [0, 1]]];
function runes(s, n, f, h, R, mat = rune, v = 0.6) {
  for (let i = 0; i < n; i++) {
    const [o, u, w] = f(i), g = GLYPHS[Math.floor(R() * GLYPHS.length)];
    s.tube(g.map(([a, b]) => o.map((q, k) => q + (u[k] * a + w[k] * b) * h / 2)), h * 0.055, h * 0.055, { ...mat, v }, { res: Math.max(0.008, h * 0.07), whole: true });
  }
}
const runeRow = (s, a, b, n, h, R, mat, v) => {
  const d = b.map((q, k) => q - a[k]);
  const horizontal = Math.hypot(d[0], d[2]);
  const u = horizontal > 0.001 ? [d[0] / horizontal, 0, d[2] / horizontal] : X;
  runes(s, n, i => [a.map((q, k) => q + d[k] * (i + 0.5) / n), u, Y], h, R, mat, v);
};

// Growth: moss cushions, hanging vines, flowers, mushrooms; candles and rubble.
// One flat leaf: centre p, facing n, long axis e, half-length l, half-width w; tone 0..1 picks the ramp stop.
const STILL = { k: 11, ph: 0, sp: 1.3, rg: 0.012 };
function leaf(s, m, tone, p, n, e, l, w) {
  n = unit(n);
  const d = e[0] * n[0] + e[1] * n[1] + e[2] * n[2];
  e = [e[0] - n[0] * d, e[1] - n[1] * d, e[2] - n[2] * d];
  if (Math.hypot(...e) < 1e-4) e = cross(n, Math.abs(n[1]) < 0.9 ? Y : X);
  const k = clamp(Math.floor(tone * m.r.length), 0, m.r.length - 1);
  s.tap(m.r, tone * 0.6, ...n);
  B.dab(p[0], p[1], p[2], n, unit(e), l, w, Math.min(l, w) * 0.4, B.P[m.r[k]], 3, STILL);
}
// Moss cushion: a low dark mat whose leaves catch the light on top and hang ragged over its rim.
const cushion = (s, c, r) => {
  const R = rnd(Math.round(c[0] * 977 + c[1] * 613 + c[2] * 311) & 0xffff | 1);
  s.ball(c, [r[0] * 0.92, r[1] * 0.8, r[2] * 0.92], { ...moss, b: -0.1 }, { bump: [0.012, 16], res: Math.max(s.res, 0.03) });
  for (let i = 0, n = Math.round(r[0] * r[2] * 1900) + 6; i < n; i++) {
    const a = R() * TAU, u = Math.sqrt(R()), rim = u > 0.8, h = Math.sqrt(Math.max(0, 1 - u * u));
    const p = [c[0] + Math.cos(a) * u * r[0], c[1] + r[1] * (0.75 * h + 0.15) - (rim ? r[1] * 0.5 * R() : 0), c[2] + Math.sin(a) * u * r[2]];
    const out = [Math.cos(a) * u, 1 - u * 0.5, Math.sin(a) * u];
    leaf(s, moss, (rim ? 0.3 : 0.42) + 0.22 * h + (R() - 0.5) * 0.12, p, out, [Math.cos(a) + R() - 0.5, rim ? -0.6 : -0.1, Math.sin(a) + R() - 0.5], 0.022 + R() * 0.01, 0.015);
  }
};
// Ivy: a thin dark stem with leaves stepping side to side, facing out from the model's axis, tips hanging free.
const vine = (s, pts, R, r = 0.013) => {
  s.tube(pts, r * 0.5, r * 0.35, { ...moss, b: -0.12 });
  for (let i = 0; i < pts.length - 1; i++) {
    const a = pts[i], b = pts[i + 1], len = Math.hypot(...a.map((v, k) => b[k] - v)), dir = a.map((v, k) => (b[k] - v) / len);
    for (let q = R() * 0.03; q < len; q += 0.024 + R() * 0.012) {
      const p = a.map((v, k) => v + dir[k] * q), face = unit([p[0] + 1e-3, 0.4, p[2]]), side = unit(cross(dir, face)), sg = R() < 0.5 ? -1 : 1;
      const at = p.map((v, k) => v + side[k] * sg * (0.012 + R() * 0.014) + face[k] * 0.006);
      leaf(s, moss, 0.3 + 0.32 * R() + 0.1 * (i === 0), at, [face[0] + side[0] * sg * 0.4, face[1] + 0.3, face[2] + side[2] * sg * 0.4], [side[0] * sg, -0.7, side[2] * sg], 0.02 + R() * 0.01, 0.014 + R() * 0.006);
    }
  }
};
const flowers = (s, c, n, R, spread = 0.12, mat = bloom) => {
  for (let i = 0; i < n; i++) {
    const x = c[0] + (R() - 0.5) * 2 * spread, z = c[2] + (R() - 0.5) * 2 * spread, h = 0.05 + R() * 0.07;
    s.tube([[x, c[1] - 0.02, z], [x + 0.01, c[1] + h, z]], 0.007, 0.005, moss, { res: 0.018 });
    s.ball([x + 0.01, c[1] + h + 0.01, z], [0.019, 0.013, 0.019], { ...mat, b: 0.25 }, { res: 0.012 });
  }
};
const shrooms = (s, c, n, R, spread = 0.1, cap = { ...ghost, v: 0.55 }) => {
  for (let i = 0; i < n; i++) {
    const x = c[0] + (R() - 0.5) * 2 * spread, z = c[2] + (R() - 0.5) * 2 * spread, h = 0.04 + R() * 0.07;
    s.tube([[x, c[1] - 0.02, z], [x, c[1] + h, z]], 0.01, 0.008, wax, { res: 0.016 });
    s.ball([x, c[1] + h, z], [0.024 + h * 0.2, 0.014 + h * 0.08, 0.024 + h * 0.2], cap, { res: 0.013 });
  }
};
function candles(s, c, n, R, lights, tall = 0.26) {
  s.ball(c, [0.035 + n * 0.012, 0.01, 0.03 + n * 0.012], { ...wax, b: 0.15 }, { res: 0.02 });
  for (let i = 0; i < n; i++) {
    const a = i * 2.4 + R(), q = i ? 0.035 + 0.02 * i * R() : 0, x = c[0] + Math.cos(a) * q, z = c[2] + Math.sin(a) * q, h = i ? tall * (0.25 + 0.6 * R()) : tall, r = 0.009 + 0.005 * R();
    s.tube([[x, c[1], z], [x, c[1] + h, z]], r * 1.2, r, { ...wax, b: 0.45 }, { res: 0.014 });
    s.ball([x, c[1] + h + 0.026, z], [0.011, 0.026, 0.011], ember, { res: 0.01, whole: true });
  }
  lights.push({ p: [c[0], c[1] + tall + 0.1, c[2]], r: 0.55, s: 1.1 });
}
const rubble = (s, list, R) => list.forEach(([x, z, r]) =>
  stone(s, [x, r * 0.55, z], [r * (0.9 + R() * 0.5), r * 0.7, r * (0.8 + R() * 0.4)], pickStone(R), { ax: mul3(rotY(R() * 3), rotZ((R() - 0.5) * 0.7)) }));

// Pointed (ogive) arch outline: half-span w, rise h above the springline, legs down to -leg.
function ogive(w, h, leg, n = 10) {
  const c = (h * h - w * w) / (2 * w), R = w + c, a1 = Math.atan2(h, -c), pts = [[-w, -leg]];
  for (let i = 0; i <= n; i++) { const a = Math.PI + (a1 - Math.PI) * i / n; pts.push([c + R * Math.cos(a), R * Math.sin(a)]); }
  for (let i = n - 1; i >= 0; i--) { const [x, y] = pts[i + 1]; pts.push([-x, y]); }
  pts.push([w, -leg]);
  return pts;
}
const unit = v => v.map(q => q / Math.hypot(...v));
// Frame whose y runs along yv and whose z leans toward zv.
const frame = (yv, zv) => { const y = unit(yv), x = unit(cross(y, zv)); return [x, y, cross(x, y)]; };
// The sculptor seen through a turn F (frame rows) about `o`: for building a piece upright and laying it down.
function turned(s, F, o) {
  const P = v => o.map((q, k) => q + F[0][k] * v[0] + F[1][k] * v[1] + F[2][k] * v[2]);
  const A = opt => ({ ...opt, ax: (opt?.ax || [X, Y, Z]).map(r => [0, 1, 2].map(k => F[0][k] * r[0] + F[1][k] * r[1] + F[2][k] * r[2])) });
  const t = { res: s.res, grp: s.grp };
  t.solid = (c, r, field, sample, m, opt) => s.solid(P(c), r, field, sample, m, A(opt));
  for (const f of ['ball', 'box', 'torus']) t[f] = (c, r, m, opt) => s[f](P(c), r, m, A(opt));
  t.lathe = (c, h, rf, m, opt) => s.lathe(P(c), h, rf, m, A(opt));
  t.extrude = (loops, c, d, m, opt) => s.extrude(loops, P(c), d, m, A(opt));
  t.tube = (pts, r0, r1, m, opt) => s.tube(pts.map(P), r0, r1, m, opt);
  return t;
}

// ============================================================================
// GOTHIC RUINS: clustered piers, voussoir arches, rune bands
// ============================================================================

// Clustered pier: moulded base, coursed shaft with four corner colonnettes and annulets, a rune band, bell capital. Returns the top.
function pier(s, x, z, h, w, R, o = {}) {
  const { cap = true, band = 0.42, glyphs = 2 } = o, y0 = 0.3, n = Math.max(2, Math.round((h - y0) / (w * 1.25))), ch = (h - y0) / n;
  stone(s, [x, 0.07, z], [w * 1.62, 0.075, w * 1.62], course);
  stone(s, [x, 0.185, z], [w * 1.36, 0.045, w * 1.36], ashlar);
  s.lathe([x, 0.22, z], 0.08, t => w * (1.42 - 0.3 * t * t), ashlar, { res: s.res * 0.8 });
  s.box([x, (y0 + h) / 2, z], [w - 0.02, (h - y0) / 2, w - 0.02], dark, { res: s.res * 1.6 });
  for (let j = 0; j < n; j++) {
    const y = y0 + ch * (j + 0.5), hy = ch / 2 - 0.007;
    if (j % 2) for (const k of [-1, 1]) {
      const l = (w + k * (R() - 0.5) * 0.2 * w) / 2 - 0.006, a = k * (w - l - 0.006);
      stone(s, j % 4 === 1 ? [x + a, y, z] : [x, y, z + a], j % 4 === 1 ? [l, hy, w] : [w, hy, l], pickStone(R));
    } else stone(s, [x, y, z], [w + (R() - 0.5) * 0.012, hy, w + (R() - 0.5) * 0.012], pickStone(R));
  }
  for (let k = 0; k < 4; k++) {
    const cx = x + Math.cos(k * TAU / 4 + TAU / 8) * w * 1.36, cz = z + Math.sin(k * TAU / 4 + TAU / 8) * w * 1.36;
    s.lathe([cx, y0, cz], h - y0, t => w * (0.29 + 0.065 * Math.sin(t * Math.PI) - t * 0.045), { ...bare, b: 0.02 }, { res: w * 0.15 });
    for (const t of [0.13, 0.68, 0.95]) s.torus([cx, y0 + (h - y0) * t, cz], w * 0.31, w * 0.06, bare, { res: w * 0.10 });
  }
  const by = y0 + (h - y0) * band;
  if (glyphs) for (let k = 0; k < 4; k++) {
    const n2 = [Math.cos(k * TAU / 4), 0, Math.sin(k * TAU / 4)], u = [n2[2], 0, -n2[0]];
    runes(s, glyphs, i => [[x + n2[0] * (w + 0.008) + u[0] * (i - (glyphs - 1) / 2) * w * 0.6, by, z + n2[2] * (w + 0.008) + u[2] * (i - (glyphs - 1) / 2) * w * 0.6], u, Y], w * 0.8, R);
  }
  if (!cap) return h;
  s.lathe([x, h, z], 0.13, t => w * (1.2 + 0.75 * t * t), ashlar, { res: s.res * 0.8 });
  stone(s, [x, h + 0.16, z], [w * 1.72, 0.04, w * 1.72], { ...course, b: 0.06 });
  return h + 0.2;
}
// Pointed arch of voussoirs springing at (cx, cy): inner half-span w, inner rise h, ring thickness t, a hood mould on the extrados;
// keep(i, side) drops stones for ruins. Returns the extrados rise.
function voussoirs(s, cx, cy, z, w, h, t, depth, n, R, keep = () => true) {
  const c = (h * h - w * w) / (2 * w), r0 = w + c, r1 = r0 + t, a1 = Math.atan2(h, -c), gap = 0.012;
  for (const sx of [-1, 1]) for (let i = 0; i < n; i++) {
    if (!keep(i, sx)) { R(); R(); R(); continue; }
    const u0 = Math.PI + (a1 - Math.PI) * i / n, u1 = Math.PI + (a1 - Math.PI) * (i + 1) / n - (i === n - 1 ? 0 : gap / r0);
    const pt = (r, u) => [sx * -(c + r * Math.cos(u)), r * Math.sin(u)];
    const loop = [pt(r0, u0), pt(r1, u0), pt(r1, u1), pt(r0, u1)];
    s.extrude([sx > 0 ? loop : loop.reverse()], [cx, cy, z], depth + (R() - 0.5) * 0.03, pickStone(R), { rd: 0.018 });
    for (const [r, q] of [[r1 + 0.012, 0.03], [r0 + 0.01, 0.022]]) for (const k of r === r1 + 0.012 ? [0] : [-1, 1])
      s.tube([0, 0.5, 1].map(f => [cx + pt(r, lerp(u0, u1, f))[0], cy + pt(r, lerp(u0, u1, f))[1], z + k * depth * 0.42]), q, q, { ...bare, b: 0.1 }, { res: s.res * 0.7 });
  }
  return Math.sqrt(r1 * r1 - c * c);
}
// Keystone bearing the sunburst on both faces.
function keystone(s, cx, y0, y1, z, depth, r = 0.07) {
  s.extrude([[[-0.085, y0], [0.085, y0], [0.12, y1], [-0.12, y1]]], [cx, 0, z], depth, { ...course, b: 0.05 }, { rd: 0.012 });
  for (const k of [-1, 1]) sunburst(s, [cx, (y0 + y1) / 2 + 0.01, z + k * (depth / 2 + 0.008)], r, { ...gilt, b: 0.2 }, { n: 8 });
}
// Pinnacle: square shaft, crocketed spire, gilt finial.
const pinnacle = (s, x, y, z, h, w) => {
  stone(s, [x, y + 0.09, z], [w, 0.09, w], course);
  stone(s, [x, y + 0.2, z], [w * 1.25, 0.025, w * 1.25], ashlar);
  s.lathe([x, y + 0.22, z], h, t => w * (1 - t) ** 1.15 + 0.008, { ...bare, b: 0.05 }, { res: s.res * 0.7 });
  for (let i = 1; i < 4; i++) for (let k = 0; k < 4; k++) {
    const q = w * (1 - i / 4.4) * 1.05, a = k * TAU / 4;
    s.ball([x + Math.cos(a) * q, y + 0.22 + h * i / 4.4, z + Math.sin(a) * q], 0.026, bare, { res: s.res * 0.6 });
  }
  s.ball([x, y + 0.24 + h, z], 0.035, { ...gilt, b: 0.2 }, { res: 0.014 });
};

bake('pillar', 0.038, s => {
  const R = rnd(11), w = 0.17, top = pier(s, 0, 0, 1.96, w, R, { cap: false });
  // Fractured crown: the last drum sheared and tipped, bitten by the break
  stone(s, [0.04, top + 0.06, 0.01], [w * 1.05, 0.1, w * 1.05], pickStone(R), { ax: rotZ(0.3) });
  s.ball([-0.2, top + 0.12, 0.12], 0.17, scar, { neg: true, bump: [0.02, 20] });
  s.ball([0.22, top - 0.02, -0.16], 0.13, scar, { neg: true, bump: [0.02, 20] });
  cushion(s, [0.05, top + 0.13, 0.0], [0.2, 0.06, 0.18]);
  flowers(s, [0.06, top + 0.19, 0.02], 3, R, 0.1);
  vine(s, [[0.14, top + 0.08, 0.17], [0.2, top - 0.35, 0.23], [0.1, top - 0.8, 0.25], [0.17, top - 1.2, 0.22]], R);
  vine(s, [[-0.2, top - 0.02, 0.02], [-0.25, top - 0.4, -0.06], [-0.22, top - 0.7, -0.14]], R);
  vine(s, [[0.02, top + 0.05, -0.2], [-0.04, top - 0.3, -0.25], [0.05, top - 0.52, -0.24]], R);
  for (const k of [-1, 1]) sunburst(s, [0, 1.52, k * (w + 0.012)], 0.085, { ...gilt, b: 0.2 }, { n: 8 });
  // Fallen drum and rubble, foxfire at the foot
  s.tube([[0.34, 0.07, 0.3], [0.5, 0.09, 0.14]], 0.075, 0.075, { ...bare, b: 0.06 });
  rubble(s, [[-0.36, 0.26, 0.05], [0.4, -0.28, 0.06], [-0.3, -0.34, 0.04]], R);
  shrooms(s, [-0.3, 0.02, 0.36], 3, R, 0.06);
  flowers(s, [0.3, 0.02, -0.36], 2, R, 0.06);
}, LIT);

bake('ruin', 0.043, s => {
  const R = rnd(23), h = 1.36, w = 0.62, px = w + 0.15, lights = [];
  const top = pier(s, -px, 0, h, 0.15, R);
  const stub = pier(s, px, 0, h * 0.5, 0.15, R, { cap: false, glyphs: 0 });
  stone(s, [px - 0.03, stub + 0.05, 0.02], [0.15, 0.08, 0.15], pickStone(R), { ax: rotZ(-0.35) });
  s.ball([px + 0.16, stub + 0.1, 0.14], 0.14, scar, { neg: true, bump: [0.02, 20] });
  cushion(s, [px - 0.02, stub + 0.13, -0.02], [0.15, 0.05, 0.14]);
  // Half an arch still springs from the standing pier; the rest lies in the grass
  voussoirs(s, 0, top, 0, w, w * 1.2, 0.2, 0.3, 7, R, (i, sx) => sx < 0 && i < 6);
  cushion(s, [-0.52, top + 0.72, 0.02], [0.2, 0.05, 0.15]);
  flowers(s, [-0.52, top + 0.77, 0.02], 3, R, 0.1);
  vine(s, [[-0.2, top + 0.78, 0.1], [-0.16, top + 0.3, 0.14], [-0.2, top - 0.2, 0.12], [-0.15, top - 0.55, 0.13]], R);
  vine(s, [[-0.3, top + 0.72, -0.12], [-0.33, top + 0.3, -0.15], [-0.28, top - 0.05, -0.14]], R);
  vine(s, [[-px + 0.16, top - 0.1, 0.16], [-px + 0.2, top - 0.6, 0.2], [-px + 0.15, top - 0.95, 0.19]], R);
  rubble(s, [[0.3, 0.4, 0.09], [0.52, -0.38, 0.08], [0.02, 0.32, 0.07], [-0.2, -0.4, 0.06], [0.2, -0.1, 0.05]], R);
  candles(s, [-px + 0.08, 0.02, 0.36], 3, R, lights, 0.2);
  shrooms(s, [px - 0.1, 0.02, -0.34], 3, R, 0.07);
  flowers(s, [0.1, 0.02, 0.44], 3, R, 0.12);
  s.lights = lights;
}, LIT);

// Great west arch of the drowned abbey: moulded portal under a crocketed gable, a rose of the sun hanging in its head.
// The opening stays clear below y = 2.9 (the title screen hangs a portal there).
bake('abbey', 0.051, s => {
  const R = rnd(5), w = 1.05, h = 2.24, z = -0.15, px = w + 0.22;
  for (const sx of [-1, 1]) {
    const top = pier(s, sx * px, z, h, 0.22, R, { glyphs: 3 });
    pinnacle(s, sx * px, top, z, sx < 0 ? 1.0 : 0.72, 0.15);
    // Stepped buttress to the outside
    bond(s, [sx * (px + 0.38), 0.75, z], [0.14, 0.75, 0.2], 6, 1, R, { turn: true });
    stone(s, [sx * (px + 0.36), 1.56, z], [0.2, 0.05, 0.25], { ...course, b: 0.05 }, { ax: rotZ(sx * -0.5) });
    bond(s, [sx * (px + 0.62), 0.36, z], [0.1, 0.36, 0.17], 3, 1, R, { turn: true });
    stone(s, [sx * (px + 0.6), 0.78, z], [0.15, 0.04, 0.21], { ...course, b: 0.05 }, { ax: rotZ(sx * -0.5) });
  }
  const sy = h + 0.2, ext = voussoirs(s, 0, sy, z, w, w * 1.42, 0.3, 0.42, 9, R);
  keystone(s, 0, sy + w * 1.42 - 0.07, sy + ext + 0.1, z, 0.5, 0.1);
  // Gable wall with a broken shoulder, coping and crockets
  const peak = sy + ext + 0.6, gw = px + 0.2, wall = coursed({ ...ashlar, b: -0.04 }, 0.2, 0.42);
  s.extrude([[[-gw, sy], [0, peak], [gw, sy], ...ogive(w + 0.27, ext - 0.03, 0).reverse().map(([x, y]) => [x, y + sy])]], [0, 0, z], 0.26, wall, { rd: 0.015 });
  for (const sx of [-1, 1]) {
    s.tube([[sx * (gw + 0.04), sy + 0.03, z], [0, peak + 0.05, z]], 0.06, 0.06, { ...bare, b: 0.1 }, { res: s.res * 0.8 });
    for (let i = 1; i < 6; i++) s.ball([sx * (gw + 0.04) * (1 - i / 6.3), lerp(sy + 0.03, peak + 0.05, i / 6.3) + 0.07, z], 0.05, bare, { res: s.res * 0.7 });
  }
  s.ball([1.02, sy + 1.42, z], 0.42, scar, { neg: true, bump: [0.04, 9] });
  s.ball([0.62, sy + 1.9, z + 0.1], 0.2, scar, { neg: true, bump: [0.03, 12] });
  s.lathe([0, peak, z], 0.34, t => 0.075 * (1 - t) + 0.012, bare, { res: s.res * 0.7 });
  for (const k of [-1, 1]) sunburst(s, [0, peak + 0.4, z], 0.2, { ...gilt, b: 0.2 }, { U: [k, 0, 0], n: 8 });
  // Rose window in the arch head: moulded rim, eight mullions from an oculus holding the eyed sun, a foil between each pair,
  // leaded verdigris glass behind, tied to the arch by two transoms.
  const rc = [0, sy + 0.98, z], rr = 0.4, tr = { ...bare, b: 0.08 }, at = (a, q) => [Math.cos(a) * q, rc[1] + Math.sin(a) * q, z];
  s.extrude([circle(rr, 32)], rc, 0.012, { ...patina, b: 0.08 }, { res: s.res * 0.6 });
  s.torus(rc, rr, 0.05, tr, { ax: upright, res: s.res * 0.7 });
  s.torus(rc, 0.13, 0.03, tr, { ax: upright, res: s.res * 0.6 });
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8 + TAU / 16;
    s.tube([at(a, 0.15), at(a, rr - 0.03)], 0.03, 0.03, tr, { res: s.res * 0.5 });
    s.torus(at(a + TAU / 16, 0.29), 0.062, 0.022, tr, { ax: upright, res: s.res * 0.4 });
  }
  for (const k of [-1, 1]) s.tube([at(k > 0 ? 0 : Math.PI, rr + 0.03), at(k > 0 ? 0 : Math.PI, 0.74)], 0.05, 0.05, tr, { res: s.res * 0.7 });
  for (const k of [-1, 1]) sunburst(s, [0, rc[1], z + k * 0.03], 0.13, { ...gilt, b: 0.2 }, { U: [k, 0, 0], n: 8, eye: { ...rune, v: 0.7 } });
  // Overgrowth
  cushion(s, [-px - 0.36, 1.66, z], [0.2, 0.05, 0.2]);
  cushion(s, [-0.7, sy + 1.6, z], [0.3, 0.05, 0.14]);
  cushion(s, [px + 0.02, sy + 0.04, z + 0.1], [0.22, 0.05, 0.2]);
  vine(s, [[-w - 0.1, sy + 0.4, z + 0.26], [-w + 0.06, sy, z + 0.28], [-w - 0.02, sy - 0.6, z + 0.27], [-w + 0.04, sy - 1.3, z + 0.26]], R, 0.018);
  vine(s, [[-0.4, rc[1] - 0.06, z + 0.06], [-0.35, rc[1] - 0.22, z + 0.07], [-0.26, rc[1] - 0.33, z + 0.07], [-0.16, rc[1] - 0.39, z + 0.06]], R, 0.016);
  vine(s, [[w + 0.3, sy + 0.5, z + 0.22], [w + 0.4, sy, z + 0.27], [w + 0.34, sy - 0.7, z + 0.27]], R, 0.018);
  vine(s, [[w - 0.1, sy + 0.5, z - 0.24], [w - 0.02, sy - 0.1, z - 0.28], [w + 0.06, sy - 0.8, z - 0.27]], R, 0.018);
  rubble(s, [[0.7, 0.42, 0.1], [1.0, 0.5, 0.07], [-0.9, -0.62, 0.09], [0.5, -0.6, 0.06]], R);
  flowers(s, [-0.8, 0.02, 0.4], 4, R, 0.16);
}, LIT);

// ============================================================================
// THE GATE: a moon ring of voussoirs on a stepped threshold, four lantern posts. The portal iris and the astrolabe turn at
// its centre (0, 1, 0); glow accents stay pale so the game can tint the spawn violet and the goal warm.
// ============================================================================
const sector = (r0, r1, a0, a1, n = 4) => [...Array.from({ length: n + 1 }, (_, i) => [Math.cos(lerp(a0, a1, i / n)) * r1, Math.sin(lerp(a0, a1, i / n)) * r1]),
  ...Array.from({ length: n + 1 }, (_, i) => [Math.cos(lerp(a1, a0, i / n)) * r0, Math.sin(lerp(a1, a0, i / n)) * r0])];
bake('gate', 0.026, s => {
  const R = rnd(7), r0 = 0.81, r1 = 1.0, n = 24, cy = 1, d = 0.32;
  // Threshold steps
  for (const [hx, y, hz] of [[1.02, 0.03, 0.52], [0.9, 0.1, 0.42]]) bond(s, [0, y, 0], [hx, 0.045, hz], 1, 5, R);
  stone(s, [0, 0.165, 0], [0.56, 0.02, 0.3], { ...course, b: 0.08 });
  // Ring: alternating voussoirs, eight proud rune stones, gilt liner and hood
  for (let i = 0; i < n; i++) {
    const joint = j => (j - 0.5) * TAU / n - TAU / 4 + (hash(j % n, 73) - 0.5) * 0.045;
    const a0 = joint(i), a1 = joint(i+1) - 0.012, key = i % 3 === 0, am = (a0 + a1) / 2;
    s.extrude([sector(r0 - (key ? 0.025 : 0), r1 + (key ? 0.045 : R() * 0.018), a0, a1)], [0, cy, 0], d + (key ? 0.07 : (R() - 0.5) * 0.04), key ? bare : pickStone(R), { rd: 0.008, bump: [0.003, 24] });
    if (key) for (const k of [-1, 1]) {
      const radial = [Math.cos(am), Math.sin(am), 0], along = [k * radial[1], -k * radial[0], 0];
      const seat = [radial[0] * 0.917, cy + radial[1] * 0.917, k * 0.199];
      const shield = [[0, 0.111], [0.068, 0.054], [0.052, -0.038], [0, -0.112], [-0.052, -0.038], [-0.068, 0.054]];
      s.extrude([shield], seat, 0.014, patina, { ax: [along, radial, [0, 0, k]], rd: 0.004, res: 0.011 });
      const face = (a,b) => seat.map((v,j) => v + a * along[j] + b * radial[j] + (j === 2 ? k * 0.014 : 0));
      s.tube([...shield, shield[0]].map(([a,b]) => face(a,b)), 0.004, 0.004, gilt, { res: 0.007 });
      const rune = pts => s.tube(pts.map(([a,b]) => face(a,b)), 0.0038, 0.0025, silver, { res: 0.0055, whole: true });
      const lean = (i % 2 ? 1 : -1) * 0.027;
      rune([[0,-0.069],[0,0.060],[lean,0.024],[0,0.002]]);
      rune([[-lean,0.015],[0,-0.018],[lean,-0.032]]);
      s.ball(face(0,0.077), 0.005, { ...halo, v: 0.7 }, { res: 0.005, whole: true });
    }
  }
  for (const k of [-1, 1]) {
    s.torus([0, cy, k * (d / 2 - 0.01)], r0 + 0.012, 0.018, { ...gilt, b: 0.15 }, { ax: upright, res: 0.022 });
    s.torus([0, cy, k * (d / 2 - 0.02)], r1 + 0.01, 0.026, { ...bare, b: 0.1 }, { ax: upright, res: 0.03 });
  }
  // Crown stone with the eyed sunburst, horned finial
  s.extrude([[[-0.13, 1.97], [0.13, 1.97], [0.18, 2.16], [0.08, 2.25], [0, 2.4], [-0.08, 2.25], [-0.18, 2.16]]], [0, 0, 0], d + 0.12, { ...course, b: 0.05 }, { rd: 0.02 });
  for (const k of [-1, 1]) sunburst(s, [0, 2.11, k * (d / 2 + 0.07)], 0.105, { ...gilt, b: 0.2 }, { U: [k, 0, 0], n: 8, eye: { ...rune, v: 0.8 } });
  s.ball([0, 2.43, 0], 0.035, { ...gilt, b: 0.2 }, { res: 0.014 });
  // Cradle blocks and four lantern posts at the corners of the threshold
  for (const sx of [-1, 1]) {
    bond(s, [sx * 0.86, 0.33, 0], [0.15, 0.2, 0.26], 2, 1, R, { turn: true });
    stone(s, [sx * 0.9, 0.56, 0], [0.13, 0.035, 0.29], { ...course, b: 0.06 }, { ax: rotZ(sx * -0.35) });
    for (const sz of [-1, 1]) {
      const x = sx * 0.8, z = sz * 0.36;
      stone(s, [x, 0.2, z], [0.1, 0.07, 0.1], course);
      const post = turned(s, [X,Y,Z], [x, 0, z]);
      post.extrude([circle(0.081, 6)], [0, 0.49, 0], 0.44, bare, { ax: flat, rd: 0.007, res: 0.017 });
      post.lathe([0, 0.70, 0], 0.085, t => 0.058 + 0.046 * t * t, patina, { res: 0.012 });
      post.torus([0, 0.78, 0], 0.092, 0.008, gilt, { res: 0.009 });
      for (let j = 0; j < 4; j++) {
        const a = (j + 0.5) * TAU/4, c = Math.cos(a), q = Math.sin(a);
        post.tube([[0.081*c,0.78,0.081*q],[0.079*c,0.88,0.079*q],[0.057*c,0.964,0.057*q],[0,1.03,0]], 0.009, 0.004, patina, { res: 0.008 });
      }
      post.lathe([0,0.789,0], 0.15, t => 0.032 * Math.sin(Math.PI * t ** 0.75) * (1 - t * 0.65) + 0.002, { ...ember, v: 0.76 }, { res: 0.009, whole: true });
      post.ball([0,0.825,0], [0.013,0.032,0.013], { ...halo, v: 0.96 }, { res: 0.007, whole: true });
      post.lathe([0,0.962,0], 0.145, t => 0.088 * (1 - t) ** 2 + 0.004, patina, { res: 0.013 });
      post.torus([0,0.964,0], 0.081, 0.005, gilt, { res: 0.008 });
    }
  }
  // Overgrowth
  cushion(s, [-0.62, 1.84, 0], [0.2, 0.05, 0.15]);
  cushion(s, [0.93, 0.62, 0.04], [0.13, 0.04, 0.2]);
  vine(s, [[-0.74, 1.74, 0.17], [-0.9, 1.4, 0.2], [-0.99, 0.95, 0.19], [-0.94, 0.6, 0.2]], R);
  vine(s, [[-0.5, 1.9, -0.17], [-0.42, 1.62, -0.2], [-0.48, 1.4, -0.19]], R);
  vine(s, [[0.66, 1.78, -0.17], [0.86, 1.5, -0.2], [0.97, 1.1, -0.2]], R);
  flowers(s, [-0.62, 1.89, 0], 3, R, 0.1);
  shrooms(s, [0.96, 0.08, 0.44], 3, R, 0.05, { ...rune, v: 0.5 });
}, { ...LIT, amb: 0.17, sky: 0.24 });

// Astrolabe: graduated iron limb with gilt edges and rune hours, four gilt spear points and four iron thorns, an inner
// orbit carrying the moon. Lies in XY facing +Z; the game spins it about Z.
bake('astrolabe', 0.016, s => {
  const R = rnd(9), gold = { ...gilt, b: 0.18 }, ring = (r, t, m, zz = 0) => s.torus([0, 0, zz], r, t, m, { ax: upright });
  s.extrude([circle(0.9, 56), circle(0.8, 48)], [0, 0, 0], 0.05, darkIron, { rd: 0.01 });
  for (const zz of [0.028, -0.028]) { ring(0.9, 0.016, gold, zz); ring(0.8, 0.014, gold, zz); }
  ring(0.655, 0.022, darkIron);
  for (const zz of [0.02, -0.02]) ring(0.655, 0.01, gold, zz);
  for (let i = 0; i < 48; i++) {
    const a = i * TAU / 48, l = i % 4 ? 0.775 : 0.74;
    if (i % 4) for (const zz of [0.022, -0.022]) s.tube([[Math.cos(a) * l, Math.sin(a) * l, zz], [Math.cos(a) * 0.8, Math.sin(a) * 0.8, zz]], 0.007, 0.007, gold, { res: 0.018 });
  }
  for (const k of [-1, 1]) runes(s, 12, i => { const a = (i + 0.5) * TAU / 12; return [[Math.cos(a) * 0.85, Math.sin(a) * 0.85, k * 0.03], [Math.sin(a) * k, -Math.cos(a) * k, 0], [Math.cos(a), Math.sin(a), 0]]; }, 0.06, R, rune, 0.55);
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8, c = Math.cos(a), sn = Math.sin(a), major = i % 2 === 0, l = major ? 1.02 : 0.96, wd = major ? 0.065 : 0.04;
    const blade = [[c * 0.88 - sn * wd, sn * 0.88 + c * wd], [c * l, sn * l], [c * 0.88 + sn * wd, sn * 0.88 - c * wd], [c * 0.8, sn * 0.8]];
    s.extrude([blade], [0, 0, 0], major ? 0.06 : 0.045, major ? gold : darkIron, { res: 0.022 });
    s.tube([[c * 0.665, sn * 0.665, 0], [c * 0.8, sn * 0.8, 0]], major ? 0.018 : 0.012, major ? 0.026 : 0.012, darkIron, { res: 0.02 });
    if (major) for (const zz of [0.036, -0.036]) s.ball([c * 0.9, sn * 0.9, zz], 0.026, { ...rune, v: 0.8 }, { res: 0.014, whole: true });
  }
  // The moon and two wandering stars on the inner orbit
  s.ball([Math.cos(0.9) * 0.655, Math.sin(0.9) * 0.655, 0], 0.05, { ...rune, v: 0.75 }, { res: 0.016, whole: true });
  for (const a of [2.9, 4.6]) s.ball([Math.cos(a) * 0.655, Math.sin(a) * 0.655, 0], 0.03, gold, { res: 0.014 });
}, { ...LIT, aoK: 1.2 });

// Thin cloth: an outline extruded th thick, bent along z by f(x, y).
const sheet = (s, loop, f, th, mat, o) => s.warp(s.extrude([loop], [0, 0, 0], th, mat, { hold: true }),
  { map: { fwd: ([x, y, z]) => [x, y, z + f(x, y)], inv: ([x, y, z]) => [x, y, z - f(x, y)], lip: 1.3 } }, o);

// War standard of the drowned crown: swallow-tailed crimson with gilt orphreys, the crowned eye-sun on both faces.
bake('standard', 0.037, s => {
  const R = rnd(31), gold = { ...gilt, b: 0.22 }, lights = [];
  for (const [r, y0, y1] of [[0.34, 0, 0.12], [0.26, 0.12, 0.26], [0.18, 0.26, 0.36]])
    s.extrude([circle(r, 8).map(([x, y]) => [x * Math.cos(TAU / 16) - y * Math.sin(TAU / 16), x * Math.sin(TAU / 16) + y * Math.cos(TAU / 16)])], [0, (y0 + y1) / 2, 0], y1 - y0, coursed(ashlar, 0.14, 0.2), { ax: flat, rd: 0.02 });
  s.lathe([0, 0.36, 0], 0.12, [0.1, 0.06], gold, { res: 0.022 });
  s.tube([[0, 0.45, 0], [0, 3.02, 0]], 0.042, 0.034, darkIron, { res: 0.026 });
  for (const y of [1.0, 1.9, 2.74]) s.torus([0, y, 0], 0.04, 0.014, gold, { res: 0.018 });
  s.tube([[-0.52, 2.86, 0], [0.52, 2.86, 0]], 0.028, 0.028, darkIron, { res: 0.026 });
  for (const sx of [-1, 1]) {
    s.lathe([sx * 0.52, 2.86, 0], 0.1, t => 0.04 * Math.sin(t * Math.PI) + 0.012, gold, { ax: [[0, 1, 0], [sx, 0, 0], [0, 0, 1]], res: 0.018 });
    s.tube([[sx * 0.5, 2.88, 0], [sx * 0.24, 2.9, 0], [0, 3.0, 0]], 0.009, 0.009, gold, { res: 0.016 });
  }
  // Finial: the sun on a spear point
  s.lathe([0, 3.0, 0], 0.12, t => 0.05 * Math.sin(Math.min(1, t * 2) * Math.PI / 2) * (1 - t) + 0.014, gold, { res: 0.018 });
  for (const k of [-1, 1]) sunburst(s, [0, 3.3, 0], 0.2, gold, { U: [k, 0, 0], n: 12, eye: { ...halo, v: 0.8 } });
  // Cloth
  const wave = (x, y) => 0.055 * Math.sin(x * 5.5 + 0.6) * (0.4 + 0.6 * (2.8 - y)) + 0.03 * Math.sin(y * 4.2 + x * 2) * (2.8 - y) * 0.5 + 0.05;
  const hem = [[0.44, 1.02], [0.36, 1.1], [0.3, 1.0], [0.2, 1.22], [0.1, 1.32], [0, 1.5], [-0.1, 1.36], [-0.18, 1.3], [-0.24, 1.14], [-0.33, 1.2], [-0.44, 0.96]];
  sheet(s, [[-0.44, 2.82], [0.44, 2.82], ...hem], wave, 0.034, { ...crimson, b: 0.12 }, { res: 0.03 });
  sheet(s, [[-0.46, 2.84], [0.46, 2.84], [0.46, 2.7], [-0.46, 2.7]], wave, 0.05, gold, { res: 0.026 });
  for (const k of [-1, 1]) {
    const on = (x, y) => [x, y, wave(x, y) + k * 0.024];
    for (const sx of [-1, 1]) s.tube([2.68, 2.3, 1.9, 1.5, 1.14].map(y => on(sx * 0.4, y)), 0.014, 0.014, gold, { res: 0.016 });
    for (const sx of [-1, 1]) s.tube([[sx * 0.4, 1.14], [sx * 0.21, 1.32], [sx * 0.03, 1.56]].map(p => on(...p)), 0.012, 0.012, gold, { res: 0.016 });
    // Crowned eye-sun
    const ec = [0, 2.14], er = 0.3, pol = (a, q) => on(ec[0] + Math.cos(a) * q * er, ec[1] + Math.sin(a) * q * er);
    s.tube(Array.from({ length: 25 }, (_, i) => pol(i * TAU / 24, 0.5)), 0.016, 0.016, gold, { res: 0.014 });
    for (let i = 0; i < 12; i++) s.tube([pol(i * TAU / 12 + TAU / 4, 0.6), pol(i * TAU / 12 + TAU / 4, i % 2 ? 0.8 : 1.04)], i % 2 ? 0.013 : 0.02, 0.006, gold, { res: 0.014 });
    for (const q of [-1, 1]) s.tube([-1, -0.5, 0, 0.5, 1].map(t => on(ec[0] + t * 0.115, ec[1] + q * (1 - t * t) * 0.06)), 0.011, 0.011, gold, { res: 0.012 });
    s.ball(on(...ec), 0.03, { ...halo, v: 0.75 }, { res: 0.012, whole: true });
    s.tube([[-0.15, 2.52], [-0.15, 2.62], [-0.075, 2.55], [0, 2.66], [0.075, 2.55], [0.15, 2.62], [0.15, 2.52], [-0.15, 2.52]].map(p => on(...p)), 0.012, 0.012, gold, { res: 0.013 });
    for (const [x, y] of [[-0.2, 1.62], [0.2, 1.62], [0, 1.72]]) s.ball(on(x, y), 0.022, gold, { res: 0.013 });
  }
  for (const [x, y] of [[0.44, 1.0], [-0.44, 0.94], [0, 1.48]]) {
    s.tube([[x, y, wave(x, y)], [x, y - 0.12, wave(x, y)]], 0.008, 0.02, gold, { res: 0.014 });
  }
  // Offerings at the foot
  candles(s, [0.2, 0.12, 0.2], 3, R, lights, 0.18);
  candles(s, [-0.24, 0.12, -0.14], 2, R, lights, 0.14);
  cushion(s, [-0.2, 0.13, 0.22], [0.12, 0.035, 0.09]);
  flowers(s, [-0.3, 0.02, 0.36], 3, R, 0.08);
  s.lights = lights;
}, LIT);

// Ward-stone: the wall a caster raises on the road. A square bastion one tile wide: battered coursed faces bearing the sun,
// a string course, and a crenellated parapet ringing a faintly lit ward circle.
bake('wall', 0.034, s => {
  const R = rnd(41), W = 0.44;
  s.box([0, 0.31, 0], [W - 0.04, 0.27, W - 0.04], dark, { res: 0.06 });
  stone(s, [0, 0.05, 0], [W + 0.035, 0.055, W + 0.035], { ...course, b: -0.06 });
  // Four courses, each a little in from the one below
  for (let j = 0; j < 4; j++) {
    const w = W + 0.012 - j * 0.008, n = 2 + (j % 2), cut = () => { const c = [-w]; for (let i = 1; i < n; i++) c.push(-w + 2 * w * i / n + (R() - 0.5) * 0.08); return [...c, w]; }, cx = cut(), cz = cut();
    for (let a = 0; a < n; a++) for (let b = 0; b < n; b++) {
      if (n === 3 && a === 1 && b === 1) continue;
      stone(s, [(cx[a] + cx[a + 1]) / 2, 0.165 + j * 0.112, (cz[b] + cz[b + 1]) / 2], [(cx[a + 1] - cx[a]) / 2 - 0.006, 0.05, (cz[b + 1] - cz[b]) / 2 - 0.006], pickStone(R));
    }
  }
  stone(s, [0, 0.6, 0], [W + 0.03, 0.028, W + 0.03], { ...course, b: 0.04 });
  // Parapet: a low ring wall, square merlons at the corners and one between them on each side
  for (let k = 0; k < 4; k++) {
    const n = [Math.cos(k * TAU / 4), 0, Math.sin(k * TAU / 4)], u = [-n[2], 0, n[0]], o = W - 0.04;
    const at = (x, y) => [n[0] * o + u[0] * x, y, n[2] * o + u[2] * x], half = (l, h) => [Math.abs(u[0]) * l + Math.abs(n[0]) * 0.045, h, Math.abs(u[2]) * l + Math.abs(n[2]) * 0.045];
    stone(s, at(0, 0.66), half(W - 0.02, 0.035), { ...bare, b: 0.02 });
    stone(s, at(0, 0.75), half(0.085, 0.06), pickStone(R));
  }
  for (const sx of [-1, 1]) for (const sz of [-1, 1]) stone(s, [sx * (W - 0.07), 0.76, sz * (W - 0.07)], [0.085, 0.07, 0.085], pickStone(R));
  // Ward ring set in the court
  s.torus([0, 0.632, 0], 0.17, 0.014, { ...rune, v: 0.6 }, { res: 0.014 });
  runes(s, 6, i => { const a = i * TAU / 6; return [[Math.cos(a) * 0.1, 0.634, Math.sin(a) * 0.1], [-Math.sin(a), 0, Math.cos(a)], [Math.cos(a), 0, Math.sin(a)]]; }, 0.07, R, rune, 0.5);
  // The sun on each face
  for (let k = 0; k < 4; k++) {
    const n = [Math.cos(k * TAU / 4), 0, Math.sin(k * TAU / 4)], u = [-n[2], 0, n[0]];
    sunburst(s, [n[0] * (W + 0.004), 0.34, n[2] * (W + 0.004)], 0.12, { ...gilt, b: 0.2 }, { U: u, n: 8 });
  }
  cushion(s, [-0.36, 0.84, 0.36], [0.07, 0.025, 0.07]);
  cushion(s, [0.42, 0.06, -0.44], [0.1, 0.035, 0.07]);
  vine(s, [[-0.38, 0.8, 0.45], [-0.32, 0.55, 0.46], [-0.37, 0.28, 0.46]], R);
  vine(s, [[0.46, 0.66, -0.2], [0.465, 0.42, -0.12]], R);
}, LIT);

// ============================================================================
// THE HOLLOW WARDEN: a hooded colossus enthroned under a gothic arch, hands on a planted greatsword, weeping light
// ('reliquary' is the title piece, 'drake' the map statue)
// ============================================================================
const ell = (a, rx, rz) => rx * rz / Math.hypot(rz * Math.cos(a), rx * Math.sin(a));
// Fluted solid of revolution: radius r(t, angle) at height fraction t, centre drifting by off(t) = [dx, dz].
function drape(s, c, h, r, mat, o = {}) {
  const off = o.off || (() => [0, 0]);
  let rm = 0;
  for (let i = 0; i <= 12; i++) for (let k = 0; k < 24; k++) { const [dx, dz] = off(i / 12); rm = Math.max(rm, r(i / 12, k * TAU / 24) + Math.hypot(dx, dz)); }
  const ring = (t, res, f, scale = 1) => {
    const [dx, dz] = off(t);
    let per = 0;
    for (let k = 0; k < 48; k++) per += Math.abs(r(t, k * TAU / 48) - r(t, (k + 1) * TAU / 48)) + r(t, k * TAU / 48) * TAU / 48;
    const n = Math.max(6, Math.ceil(per * scale / res * 1.1));
    for (let k = 0; k < n; k++) { const a = k * TAU / n, rr = r(t, a) * scale; f(c[0] + dx + Math.cos(a) * rr, c[1] + t * h, c[2] + dz + Math.sin(a) * rr); }
  };
  return s.solid([c[0], c[1] + h / 2, c[2]], Math.hypot(rm, h / 2), (x, y, z) => {
    const t = clamp(y / h + 0.5, 0, 1), [dx, dz] = off(t), qx = x - dx, qz = z - dz,
      dr = (Math.hypot(qx, qz) - r(t, Math.atan2(qz, qx))) * 0.6, dy = Math.abs(y) - h / 2;
    return Math.min(Math.max(dr, dy), 0) + Math.hypot(Math.max(dr, 0), Math.max(dy, 0));
  }, (res, f) => {
    const rows = Math.ceil(h / res * 1.25);
    for (let j = 0; j <= rows; j++) ring(j / rows, res, (x, y, z) => f(x - c[0], y - c[1] - h / 2, z - c[2]));
    for (const t of [0, 1]) for (let q = 0.85; q > 0.05; q -= res / Math.max(0.05, r(t, 0))) ring(t, res, (x, y, z) => f(x - c[0], y - c[1] - h / 2, z - c[2]), q);
  }, mat, o);
}
// Chiselled cloth folds: flat faces meeting in sharp ridges and creases, uneven widths and depths.
const folds = (a, n, ph = 0) => {
  const x = n * a / TAU + ph + 0.18 * Math.sin(a * 3 + ph), k = Math.floor(x);
  return (Math.abs(x - k - 0.5) * 2 - 0.5) * (0.75 + 0.25 * Math.sin(k * 2.3 + ph));
};
// Hooded head at height hy, depth hz: cowl, void face under a bronze-rimmed opening, cold eyes with tear tracks.
function cowl(s, d, cloth, hy, hz, tears = [-1, 1]) {
  const profile = curve([[0,0.30,0.28],[0.16,0.36,0.34],[0.43,0.33,0.39],[0.63,0.27,0.31],[0.79,0.17,0.205],[1,0.015,0.015]]);
  drape(s, [0,hy-0.34,hz], 0.99, (t,a) => {
    const [w,b] = profile(t);
    return ell(a,w,b) * (1 + 0.09 * folds(a + t*0.7, 7));
  }, cloth, { off: t => [-0.15*t*t*t,-0.38*t*t], res: d*0.72 });
  const opening = [[0.012,0.235],[0.133,0.153],[0.2,0.043],[0.192,-0.084],[0.132,-0.171],[0.025,-0.280],[-0.121,-0.189],[-0.196,-0.111],[-0.202,0.026],[-0.15,0.145]];
  s.extrude([opening], [0,hy,hz+0.46], 0.76, dark, { neg: true, rd: 0.013, res: d*0.55 });
  // Two hammered cheeks meet along a projecting keel. The eye slits sit beneath the brow.
  for (const sx of [-1,1]) {
    const at = (x,y,z) => [sx*x, hy+y, hz+z];
    const cheek = [[0,0.155],[0.12,0.115],[0.15,0.042],[0.127,-0.072],[0.052,-0.203],[0,-0.242]];
    s.extrude([cheek.map(([x,y]) => [sx*x,y])], at(0,0,0.238), 0.024, { ...bronze, b: 0.05 }, { ax: rotY(sx*0.52), res: 0.012, rd: 0.006, whole: true });
    s.tube([at(0.153,0.112,0.19),at(0.105,-0.022,0.233),at(0.034,-0.194,0.254)], 0.012,0.003,patina,{res:0.009,whole:true});
    s.tube([at(0,0.09,0.266),at(0.065,0.067,0.246),at(0.132,0.099,0.196)], 0.014, 0.003, gilt, { res: 0.009, whole: true });
    s.tube([at(0,0.145,0.257),at(0.02,-0.035,0.288),at(0,-0.204,0.252)], 0.009, 0.003, patina, { res: 0.009, whole: true });
  }
  for (const sx of tears) {
    s.tube([[sx*0.032,hy+0.045,hz+0.253],[sx*0.078,hy+0.054,hz+0.232],[sx*0.113,hy+0.069,hz+0.209]], 0.008, 0.002, { ...ghost, v: 0.86 }, { res: 0.007, whole: true });
    s.tube([[sx*0.095,hy+0.057,hz+0.223],[sx*0.103,hy-0.027,hz+0.22],[sx*0.068,hy-(sx < 0 ? 0.157 : 0.109),hz+0.233]], 0.0035, 0.001, { ...ghost, v: 0.47 }, { res: 0.005, whole: true });
  }
}
function sentinel(s, d, full) {
  s.wob = 0;
  const cloth = { ...marble, wear: { t: 0.14 } }, R = rnd(3), lights = [], gold = { ...gilt, b: 0.2 };
  const throne = coursed({ ...mossy(ash, 0.9), b: -0.08 }, 0.2, 0.44), step = coursed(mossy(tuff, 0.7), 0.5, 0.5);
  const inr = r => r * Math.cos(Math.PI / 8);
  const tier = (x, z) => { const q = Math.max(...[0, 1, 2, 3].map(k => Math.abs(x * Math.cos(k * Math.PI / 4) + z * Math.sin(k * Math.PI / 4)))); return q < inr(1.52) ? 0.4 : q < inr(1.76) ? 0.22 : 0.04; };

  // Stepped octagonal dais with an inlaid ward circle
  [[2.0, -0.18, 0.04], [1.76, 0.04, 0.22], [1.52, 0.22, 0.40]].forEach(([r, y0, y1]) =>
    s.extrude([circle(r, 8).map(([x, y]) => [x * Math.cos(Math.PI / 8) - y * Math.sin(Math.PI / 8), x * Math.sin(Math.PI / 8) + y * Math.cos(Math.PI / 8)])], [0, (y0 + y1) / 2, 0], y1 - y0, step, { ax: flat, rd: 0.03, res: d * 1.5 }));
  s.torus([0, 0.4, 0], 1.3, 0.014, { ...ghost, v: 0.4 }, { res: d * 0.5 });
  runes(s, full ? 20 : 10, i => { const a = (i + 0.5) * TAU / (full ? 20 : 10) + 0.3; return [[Math.cos(a) * 1.4, 0.404, Math.sin(a) * 1.4], [-Math.sin(a), 0, Math.cos(a)], [Math.cos(a), 0, Math.sin(a)]]; }, 0.1, R, ghost, 0.25);

  // Throne: plinth, seat, armrests with finials, back panel, gothic arch frame with pinnacles and the sun at its apex
  stone(s, [0, 0.47, -0.4], [1.06, 0.07, 0.74], throne, { res: d * 1.2 });
  stone(s, [0, 0.78, -0.45], [0.84, 0.3, 0.52], throne, { res: d * 1.2 });
  for (const sx of [-1, 1]) {
    stone(s, [sx * 0.95, 0.86, -0.42], [0.12, 0.4, 0.58], throne, { res: d * 1.2 });
    stone(s, [sx * 0.95, 1.3, -0.38], [0.16, 0.05, 0.64], { ...throne, b: 0.04 }, { res: d });
    s.lathe([sx * 0.95, 1.35, 0.18], 0.3, t => 0.1 * (1 - t) ** 0.8 + 0.025 * Math.sin(t * Math.PI), throne, { res: d * 0.7 });
    stone(s, [sx * 0.99, 1.62, -0.97], [0.15, 1.16, 0.16], throne, { res: d * 1.2 });
    stone(s, [sx * 0.99, 2.82, -0.97], [0.19, 0.06, 0.2], { ...throne, b: 0.04 }, { res: d });
    s.lathe([sx * 0.99, 2.88, -0.97], 0.86, t => 0.14 * (1 - t) ** 1.3 + 0.01, throne, { res: d * 0.8 });
    s.ball([sx * 0.99, 3.77, -0.97], 0.05, gold, { res: d * 0.4 });
    runeRow(s, [sx * 0.99, 2.5, -0.8], [sx * 0.99, 1.0, -0.8], full ? 6 : 4, 0.14, R, ghost, 0.45);
  }
  s.extrude([ogive(0.84, 1.06, 1.72)], [0, 2.76, -1.03], 0.12, { ...throne, b: -0.12 }, { rd: 0.02, res: d * 1.2 });
  sunburst(s, [0, 2.3, -1.1], 0.52, gold, { U: [-1, 0, 0], n: 12, eye: { ...halo, v: 0.8 }, res: d * 0.4 });
  s.extrude([ogive(1.0, 1.22, 0.05), ogive(0.8, 1.02, 0.06)], [0, 2.76, -0.97], 0.22, { ...throne, b: 0 }, { rd: 0.02, res: d });
  sunburst(s, [0, 4.02, -0.84], 0.2, gold, { n: 8, eye: { ...halo, v: 0.8 } });

  // Cloak: one bell of stone cloth from the hood to the dais, parted in front over the knees, deep folds flaring to the hem
  // Profile by height: half-width, front depth, back depth; then the front opening's half-angle and depth.
  const prof = curve([[0.4, 1.0, 1.1, 0.72], [0.55, 0.92, 1.02, 0.66], [0.9, 0.86, 0.98, 0.6], [1.3, 0.8, 0.92, 0.55], [1.7, 0.78, 0.84, 0.52],
    [2.05, 0.78, 0.64, 0.48], [2.24, 0.72, 0.46, 0.44], [2.38, 0.52, 0.34, 0.36], [2.52, 0.3, 0.24, 0.3]]);
  const opening = curve([[0.4, 0.42], [1.3, 0.6], [1.9, 0.62], [2.3, 0.42], [2.42, 0]]), depth = curve([[0.4, 0.14], [0.9, 0.2], [1.6, 0.46]]);
  const front = a => Math.abs(Math.atan2(Math.cos(a), Math.sin(a))), cloak = s.grp(0.1);
  drape(s, [0, 0.4, -0.25], 2.12, (t, a) => {
    const y = 0.4 + 2.12 * t, [w, f, bk] = prof(y), [gap] = opening(y);
    const recess = depth(y)[0] * sstep(gap + 0.06, gap - 0.04, front(a));
    const bias = a + 0.15 * y + 0.12 * Math.sin(y * 2.3 + 2 * a);
    return ell(a, w, Math.sin(a) > 0 ? f : bk) - recess + lerp(0.29, 0.08, sstep(0.45, 2.2, y)) * folds(bias, 9, 0.5);
  }, cloth, { ...cloak, res: d });
  // Fold ridges where the eye meets the cloak; those behind the throne are never seen.
  for (const a of [0.2, 0.62, -0.35]) for (const sx of [-1, 1])
    s.tube([0.5, 0.9, 1.3, 1.7, 2.05, 2.3].map(y => { const [w, f, bk] = prof(y), q = ell(a, w, a > 0 ? f : bk) - 0.03; return [sx * Math.cos(a) * q, y, -0.25 + Math.sin(a) * q]; }), 0.085, 0.03, cloth, { ...cloak, res: d });
  // Under the cloak: patinated cuirass with a keel, gilt cloak chain, knees, bell sleeves over ringed vambraces, gauntlets on the grip
  s.ball([0, 1.72, -0.22], [0.48, 0.6, 0.34], cloth, { res: d });
  drape(s, [0, 1.6, -0.18], 0.84, (t, a) => {
    const w = t < 0.8 ? lerp(0.36, 0.45, sstep(0, 0.8, t)) : lerp(0.45, 0.2, sstep(0.8, 1, t));
    return ell(a, w, w * 0.78) + 0.05 * sstep(0.35, 0, front(a));
  }, { ...patina, b: 0.1 }, { res: d * 0.7 });
  s.tube([[-0.3, 2.25, 0.18], [0, 2.2, 0.27], [0.3, 2.25, 0.18]], 0.016, 0.016, gold, { res: d * 0.3 });
  for (const sx of [-1, 1]) sunburst(s, [sx * 0.31, 2.25, 0.2], 0.075, gold, { n: 8, res: d * 0.25 });
  for (const sx of [-1, 1]) {
    const el = [sx * 0.72, 1.70, 0.045], cuff = [sx * 0.48, 1.77, 0.51];
    const sleeve = cuff.map((v,j) => v-el[j]), len = Math.hypot(...sleeve);
    s.tube([[sx*0.56,2.21,-0.15],el],0.155,0.14,cloth,{res:d*0.7});
    drape(s,[(el[0]+cuff[0])/2,(el[1]+cuff[1]-len)/2,(el[2]+cuff[2])/2],len,
      (t,a) => 0.135 + 0.062*t*t + 0.055*folds(a+0.65*t,7),cloth,{ax:frame(sleeve,Y),res:d*0.64});
    s.tube([[sx * 0.56, 1.74, 0.36], [sx * 0.21, 1.87, 0.95]], 0.106, 0.078, { ...bronze, b: -0.03 }, { res: d * 0.63 });
    const fa = [sx * -0.35, 0.13, 0.59], V = fa.map(v => v / Math.hypot(...fa)), U = [V[2], 0, -V[0]].map(v => v / Math.hypot(V[2], V[0]));
    for (const u of [0.48, 0.55]) s.torus([sx * 0.56 + fa[0] * u, 1.74 + fa[1] * u, 0.36 + fa[2] * u], 0.106, u > 0.5 ? 0.006 : 0.014, gold, { ax: [U, V, cross(U, V)], res: d * 0.36 });
    const knuckle = sx > 0 ? 1.954 : 1.819;
    s.tube([[sx*0.25,1.86,0.90],[sx*0.155,knuckle-0.018,1.026],[sx*0.076,knuckle,1.119]], 0.086, 0.067, patina, { res: d * 0.55 });
    for (let j = 0; j < 4; j++) {
      const y = knuckle + 0.052 - j * 0.032, z = 1.13 - Math.abs(j-1) * 0.008;
      s.tube([[sx*0.11,y-0.015,z-0.055],[sx*0.079,y+0.009,z+0.017],[sx*0.025,y,z+0.060],[-sx*0.022,y-0.012,z+0.052]], 0.0195, 0.012, silver, { res: 0.009, whole: true });
      s.ball([sx*0.065,y+0.010,z+0.039], [0.022,0.012,0.018], gilt, { res: 0.009, whole: true });
    }
    s.tube([[sx*0.125,knuckle+0.055,1.07],[sx*0.058,knuckle+0.083,1.098],[-sx*0.009,knuckle+0.065,1.11]], 0.029, 0.016, patina, { res: d * 0.42 });
    // The overlapping plates turn over the shoulder and end in a small point above the upper arm.
    for (let j = 0; j < 3; j++) {
      const cx = sx * (0.599 + 0.031*j), cy = 2.21 - 0.09*j;
      const edge = [[-0.18,0.01],[-0.13,0.096],[0.028,0.12],[0.134,0.059],[0.18,-0.055],[0.089,-0.095],[-0.052,-0.04]];
      s.extrude([edge.map(([x,y]) => [sx*x,y])], [cx,cy,-0.005+j*0.033], 0.23-j*0.023, { ...patina, b: 0.05 }, { ax: rotY(sx*0.38), rd: 0.022, res: d*0.62 });
      s.tube([[cx-sx*0.12,cy-0.005,0.101+j*0.018],[cx+sx*0.04,cy-0.052,0.104+j*0.018],[cx+sx*0.097,cy-0.082,0.083+j*0.018]], 0.008,0.003,gilt,{ res: 0.012 });
    }
  }

  // Greatsword planted before the throne: pale blade, glowing fuller, gilt guard and pommel
  s.extrude([[[0, 0.3], [0.12, 0.56], [0.12, 1.62], [-0.12, 1.62], [-0.12, 0.56]]], [0, 0, 1.15], 0.06, { ...silver, b: -0.12 }, { rd: 0.012, res: d * 0.55 });
  s.tube([[0, 0.62, 1.185], [0, 1.56, 1.185]], 0.017, 0.017, { ...ghost, v: 0.75 }, { res: d * 0.35, whole: true });
  for (const sx of [-1,1]) {
    const quillon = [[0,0.05],[0.12,0.045],[0.30,0.014],[0.39,0.048],[0.43,0.11],[0.415,-0.010],[0.34,-0.045],[0.15,-0.028],[0,-0.09]];
    s.extrude([quillon.map(([x,y]) => [sx*x,y])], [0,1.62,1.15], 0.062, gold, { rd: 0.008, res: 0.012 });
  }
  s.tube([[0, 1.65, 1.15], [0, 2.04, 1.15]], 0.035, 0.035, darkIron, { res: d * 0.5 });
  s.extrude([[[0,0.13],[0.066,0.032],[0.047,-0.037],[0,-0.081],[-0.047,-0.037],[-0.066,0.032]]], [0,2.09,1.15], 0.074, gold, { rd: 0.008, res: 0.011 });
  s.ball([0,2.10,1.189], [0.029,0.046,0.012], patina, { res: 0.007 });

  cowl(s, d, cloth, 2.76, -0.13);
  s.ball([0, 2.44, -0.28], [0.42, 0.24, 0.34], cloth, { g: 0, res: d * 0.8 });
  s.tube([[-0.24, 2.53, 0.08], [0, 2.47, 0.2], [0.24, 2.53, 0.08]], 0.075, 0.075, cloth, { res: d * 0.7 });

  // Halo: gilt sunburst on an iron ring, hung inside the arch behind the head, a thread of light at its heart
  const hc = [0, 2.86, -0.7];
  s.torus(hc, 0.62, 0.034, gold, { ax: upright, res: d * 0.4 });
  s.torus(hc, 0.53, 0.016, darkIron, { ax: upright, res: d * 0.45 });
  s.torus([hc[0], hc[1], hc[2] + 0.03], 0.575, 0.01, { ...halo, v: 0.7 }, { ax: upright, res: d * 0.3 });
  for (let i = 0; i < 16; i++) {
    const a = i * TAU / 16 + TAU / 32, l = i % 2 ? 0.82 : 1.02, c = Math.cos(a), sn = Math.sin(a);
    s.tube([[hc[0] + c * 0.62, hc[1] + sn * 0.62, hc[2]], [hc[0] + c * l, hc[1] + sn * l, hc[2]]], i % 2 ? 0.022 : 0.034, 0.006, gold, { res: d * 0.4 });
  }

  // Moss on the hood, shoulders, lap and armrests; creepers down the arch
  for (const [c, r] of [[[-0.5, 2.36, -0.22], [0.16, 0.04, 0.15]], [[0.46, 2.38, -0.3], [0.14, 0.035, 0.13]], [[-0.3, 1.42, 0.5], [0.16, 0.04, 0.17]],
    [[0.95, 1.37, -0.5], [0.14, 0.04, 0.3]], [[-0.99, 2.9, -0.97], [0.17, 0.04, 0.17]], [[0.5, 3.66, -0.97], [0.2, 0.045, 0.1]]]) cushion(s, c, r);
  vine(s, [[-0.9, 3.3, -0.84], [-0.84, 2.8, -0.82], [-0.92, 2.2, -0.8], [-0.86, 1.7, -0.8]], R, 0.017);
  vine(s, [[0.6, 3.6, -0.85], [0.72, 3.1, -0.83], [0.66, 2.7, -0.83]], R, 0.017);
  vine(s, [[1.07, 1.3, -0.1], [1.1, 0.9, 0.0], [1.07, 0.55, -0.06]], R, 0.017);
  flowers(s, [-0.5, 2.41, -0.22], 3, R, 0.1);

  // Votive candles in melted clusters on the front steps, their warmth baked into the stone
  for (const [cx, cz, n] of full ? [[-1.0, 0.95, 6], [1.18, 0.86, 5], [-0.6, 1.7, 3], [0.68, 1.64, 4], [0.3, 1.22, 3]] : [[-0.92, 1.0, 4], [1.0, 1.12, 3]])
    candles(s, [cx, tier(cx, cz), cz], n, R, lights, full ? 0.34 : 0.4);
  if (full) { shrooms(s, [-1.5, 0.06, 0.9], 4, R, 0.1); flowers(s, [1.3, 0.24, 0.3], 4, R, 0.12); }
  s.lights = lights;
}
const drama = { amb: 0.2, sky: 0.3, aoK: 2.1, smooth: 2.6 };
bake('drake', 0.044, s => sentinel(s, 0.042, false), drama);
bake('reliquary', 0.031, s => sentinel(s, 0.029, true), drama);

// ============================================================================
// WAYSIDE SET PIECES
// ============================================================================

// Wayside shrine: a gabled niche holding the eyed sun, an offering bowl and votive candles.
bake('shrine', 0.032, s => {
  const R = rnd(53), lights = [], gold = { ...gilt, b: 0.2 };
  bond(s, [0, 0.05, 0.04], [0.46, 0.055, 0.4], 1, 3, R);
  stone(s, [0, 0.14, 0], [0.4, 0.04, 0.3], { ...course, b: 0.06 });
  bond(s, [0, 0.5, -0.2], [0.34, 0.32, 0.07], 4, 2, R);
  s.box([0, 0.5, -0.12], [0.22, 0.3, 0.02], { ...ash, b: -0.3 });
  s.extrude([[[-0.34, 0.18], [-0.34, 0.82], [0.34, 0.82], [0.34, 0.18], ...ogive(0.2, 0.28, 0.3, 8).reverse().map(([x, y]) => [x, y + 0.48])]], [0, 0, 0.02], 0.36, coursed({ ...ashlar, b: 0.02 }, 0.16, 0.3), { rd: 0.015 });
  for (const sx of [-1, 1]) {
    s.tube([[sx * 0.3, 0.18, 0.22], [sx * 0.3, 0.8, 0.22]], 0.05, 0.045, { ...bare, b: 0.08 }, { res: 0.026 });
    for (const y of [0.2, 0.78]) s.torus([sx * 0.3, y, 0.22], 0.05, 0.02, bare, { res: 0.022 });
  }
  s.extrude([[[-0.46, 0.82], [0.46, 0.82], [0.46, 0.9], [0, 1.26], [-0.46, 0.9]]], [0, 0, 0.02], 0.66, { ...course, b: 0.04 }, { rd: 0.02 });
  s.extrude([[[-0.3, 0.92], [0.3, 0.92], [0, 1.15]]], [0, 0, 0.34], 0.06, dark, { neg: true });
  sunburst(s, [0, 1.0, 0.33], 0.075, gold, { n: 8 });
  s.ball([0, 1.3, 0.02], 0.045, gold, { res: 0.014 });
  sunburst(s, [0, 0.56, -0.09], 0.15, gold, { n: 12, eye: { ...halo, v: 0.8 } });
  s.lathe([0, 0.225, 0.06], 0.07, t => 0.03 + 0.06 * t * t, bronze, { res: 0.018 });
  s.ball([0, 0.3, 0.06], [0.05, 0.016, 0.05], { ...rune, v: 0.75 }, { res: 0.014, whole: true });
  candles(s, [-0.13, 0.225, 0.08], 2, R, lights, 0.13);
  candles(s, [0.25, 0.18, 0.36], 4, R, lights, 0.2);
  candles(s, [-0.3, 0.1, 0.38], 3, R, lights, 0.16);
  cushion(s, [-0.2, 1.1, -0.1], [0.17, 0.04, 0.2]);
  cushion(s, [0.3, 0.98, 0.2], [0.11, 0.035, 0.12]);
  vine(s, [[0.4, 0.94, 0.3], [0.44, 0.62, 0.33], [0.4, 0.36, 0.32]], R);
  vine(s, [[-0.36, 0.9, -0.3], [-0.38, 0.6, -0.3]], R);
  flowers(s, [0.44, 0.02, -0.3], 3, R, 0.07);
  shrooms(s, [-0.48, 0.02, -0.2], 3, R, 0.05);
  s.lights = lights;
}, LIT);

// Sarcophagus of a drowned knight: panelled chest, lid slid ajar over a cold light, a sword and the sun carved on it.
bake('sarcophagus', 0.034, s => {
  const R = rnd(67), lights = [], gold = { ...gilt, b: 0.2 }, lid = turned(s, mul3(rotY(0.13), rotZ(0.03)), [0.05, 0.605, 0.14]);
  bond(s, [0, 0.05, 0], [0.76, 0.055, 0.4], 1, 4, R);
  stone(s, [0, 0.14, 0], [0.68, 0.04, 0.33], { ...course, b: 0.05 });
  stone(s, [0, 0.36, 0], [0.62, 0.19, 0.28], coursed({ ...bare, b: -0.03 }, 0.4, 0.31));
  s.box([0, 0.556, 0], [0.58, 0.014, 0.24], { ...ghost, v: 0.6 }, { res: 0.02, whole: true });
  for (const sz of [-1, 1]) {
    for (let i = -2; i <= 2; i++) s.tube([[i * 0.29, 0.2, sz * 0.285], [i * 0.29, 0.52, sz * 0.285]], 0.028, 0.028, { ...bare, b: 0.08 }, { res: 0.024 });
    runeRow(s, [-0.58 * sz, 0.36, sz * 0.29], [0.58 * sz, 0.36, sz * 0.29], 4, 0.1, R, ghost, 0.45);
  }
  lid.extrude([[[-0.33, -0.03], [0.33, -0.03], [0.33, 0.03], [0.2, 0.1], [-0.2, 0.1], [-0.33, 0.03]]], [0, 0, 0], 1.34, { ...course, b: 0.03 }, { ax: [Z, Y, X], rd: 0.02 });
  lid.tube([[-0.42, 0.11, 0], [0.34, 0.11, 0]], 0.03, 0.012, { ...silver, b: -0.1 }, { res: 0.018 });
  lid.tube([[0.34, 0.11, -0.1], [0.34, 0.11, 0.1]], 0.018, 0.018, gold, { res: 0.016 });
  lid.tube([[0.34, 0.11, 0], [0.5, 0.11, 0]], 0.014, 0.014, gold, { res: 0.016 });
  sunburst(s, [0.58, 0.73, 0.16], 0.09, gold, { U: [1, 0, -0.13], V: [0.13, 0, 1], n: 8 });
  candles(s, [-0.6, 0.18, 0.26], 3, R, lights, 0.17);
  cushion(s, [-0.36, 0.69, -0.1], [0.2, 0.035, 0.16]);
  cushion(s, [0.66, 0.12, -0.34], [0.12, 0.04, 0.09]);
  vine(s, [[-0.5, 0.66, -0.26], [-0.56, 0.4, -0.31], [-0.5, 0.2, -0.32]], R);
  flowers(s, [-0.36, 0.73, -0.1], 3, R, 0.1);
  shrooms(s, [0.74, 0.02, 0.4], 3, R, 0.05);
  s.lights = lights;
}, LIT);

// Obelisk of the old kings: stepped foot, tapering needle graven with a column of runes, gilt cap, banded in bronze.
bake('obelisk', 0.034, s => {
  const R = rnd(71), gold = { ...gilt, b: 0.2 }, y0 = 0.3, y1 = 2.25, w0 = 0.2, w1 = 0.11, k = (w0 - w1) / (y1 - y0), wm = (w0 + w1) / 2, l = Math.hypot(1, k);
  bond(s, [0, 0.06, 0], [0.4, 0.065, 0.4], 1, 2, R);
  stone(s, [0, 0.18, 0], [0.3, 0.055, 0.3], { ...course, b: 0.04 });
  stone(s, [0, 0.265, 0], [0.24, 0.035, 0.24], ashlar);
  const side = [[1, 0], [-1, 0], [0, 1], [0, -1]];
  const shaft = s.poly([0, (y0 + y1) / 2, 0], [...side.map(([x, z]) => ({ n: [x / l, k / l, z / l], d: wm / l })), { n: [0, 1, 0], d: (y1 - y0) / 2 }, { n: [0, -1, 0], d: (y1 - y0) / 2 }], coursed({ ...bare, b: 0.02 }, 0.4, 5));
  for (const f of shaft.faces) f.r = 1.05;
  shaft.br = 1.05;
  s.poly([0, y1 + 0.12, 0], [...side.map(([x, z]) => ({ n: [x * 0.74, 0.67, z * 0.74], d: 0.082 })), { n: [0, -1, 0], d: 0.13 }], gold, { res: 0.018 });
  for (const [x, z] of side) {
    const u = [-z, 0, x], n = 6;
    runes(s, n, i => { const y = 1.95 - i * 0.27, w = lerp(w0, w1, (y - y0) / (y1 - y0)) + 0.008; return [[x * w, y, z * w], u, Y]; }, 0.15, R, rune, 0.6);
    sunburst(s, [x * (w0 + 0.006), 0.48, z * (w0 + 0.006)], 0.09, gold, { U: u, n: 8 });
  }
  for (const y of [0.68, 2.12]) { const w = lerp(w0, w1, (y - y0) / (y1 - y0)) + 0.012; stone(s, [0, y, 0], [w, 0.022, w], { ...bronze, b: 0.1 }, { rd: 0.008, res: 0.022 }); }
  s.ball([-0.13, 1.5, 0.14], 0.09, scar, { neg: true, bump: [0.02, 20] });
  cushion(s, [0.2, 0.25, 0.2], [0.12, 0.035, 0.12]);
  vine(s, [[0.15, 1.3, 0.16], [0.2, 0.9, 0.2], [0.16, 0.5, 0.22], [0.22, 0.3, 0.24]], R);
  rubble(s, [[-0.44, 0.34, 0.05], [0.42, -0.4, 0.04]], R);
  shrooms(s, [-0.36, 0.14, -0.36], 3, R, 0.05);
  flowers(s, [0.4, 0.02, 0.42], 3, R, 0.07);
}, LIT);

// Fallen head of a second colossus, half sunk on its side, one eye still weeping light.
bake('colossus_head', 0.036, s => {
  const R = rnd(83), t = turned(s, frame([0.8, 0.55, -0.1], [-0.15, 0.3, 0.9]), [-0.16, 0.2, 0]);
  cowl(t, 0.036, { ...marble, wear: { t: 0.14 } }, 0, 0, [1]);
  s.ball([0.34, 0.05, -0.3], 0.2, scar, { neg: true, bump: [0.03, 14] });
  s.box([0, -0.5, 0], [2, 0.5, 2], dark, { neg: true });
  cushion(s, [-0.1, 0.62, -0.12], [0.22, 0.05, 0.2]);
  cushion(s, [0.42, 0.3, -0.2], [0.14, 0.04, 0.14]);
  vine(s, [[-0.2, 0.6, 0.2], [-0.3, 0.36, 0.33], [-0.34, 0.1, 0.36]], R);
  rubble(s, [[0.56, 0.3, 0.07], [-0.52, -0.3, 0.06], [0.4, -0.42, 0.05]], R);
  flowers(s, [-0.1, 0.66, -0.12], 4, R, 0.14);
  flowers(s, [0.5, 0.02, 0.44], 3, R, 0.08);
  shrooms(s, [-0.5, 0.02, 0.3], 3, R, 0.06);
}, { ...LIT, aoK: 2 });

// ============================================================================
// THE SUNKEN SANCTUARY: terraces, quays and the arches that stand in the marsh
// ============================================================================

// Retaining wall holding a terrace 0.4 above the ground before it (faces +z): coursed masonry under a coping, one buttress.
bake('terrace', 0.04, s => {
  const R = rnd(71);
  bond(s, [0, 0.17, 0], [0.5, 0.19, 0.075], 3, 2, R);
  for (let i = 0; i < 3; i++) stone(s, [(i - 1) * 0.333 + (R() - 0.5) * 0.02, 0.385, 0.012], [0.16, 0.036, 0.105], { ...course, b: 0.06 });
  stone(s, [-0.38, 0.12, 0.1], [0.07, 0.14, 0.05], pickStone(R));
  stone(s, [-0.38, 0.29, 0.085], [0.06, 0.05, 0.035], pickStone(R));
  cushion(s, [0.2, 0.425, 0.02], [0.2, 0.03, 0.1]);
  vine(s, [[0.3, 0.4, 0.1], [0.33, 0.22, 0.11], [0.28, 0.06, 0.12]], R, 0.011);
  flowers(s, [-0.1, 0.02, 0.16], 2, R, 0.1);
}, LIT);

// Quay: the bank faced in masonry down into the water (faces +z), a footing course at the waterline, a mooring ring.
bake('quay', 0.045, s => {
  const R = rnd(73);
  bond(s, [0, -0.44, 0.03], [0.5, 0.4, 0.08], 5, 2, R);
  for (let i = 0; i < 3; i++) stone(s, [(i - 1) * 0.333, -0.5, 0.14], [0.162, 0.05, 0.06], { ...course, b: -0.05 });
  for (let i = 0; i < 2; i++) stone(s, [(i - 0.5) * 0.5, -0.03, 0.035], [0.245, 0.036, 0.1], { ...course, b: 0.06 });
  s.torus([0.22, -0.22, 0.125], 0.045, 0.011, darkIron, { ax: upright, res: 0.016 });
  s.ball([0.22, -0.17, 0.115], 0.02, darkIron, { res: 0.014 });
  cushion(s, [-0.25, 0.0, 0.07], [0.16, 0.025, 0.07]);
  vine(s, [[-0.3, -0.02, 0.13], [-0.27, -0.2, 0.14], [-0.31, -0.38, 0.13]], R, 0.011);
}, LIT);

// Water stair: worn treads going down from the bank into the marsh (toward +z) between low cheek walls.
bake('steps', 0.04, s => {
  const R = rnd(79);
  for (let i = 0; i < 5; i++) {
    const cut = (R() - 0.5) * 0.3;
    for (const [a, b] of [[-0.36, cut], [cut, 0.36]])
      stone(s, [(a + b) / 2, -0.09 - i * 0.14, 0.07 + i * 0.15], [(b - a) / 2 - 0.006, 0.07, 0.082], { ...pickStone(R), b: 0.04 - i * 0.03 });
  }
  for (const sx of [-1, 1]) {
    bond(s, [sx * 0.44, -0.42, 0.36], [0.065, 0.4, 0.4], 5, 2, R, { turn: true });
    stone(s, [sx * 0.44, 0.02, 0.1], [0.085, 0.06, 0.1], { ...course, b: 0.05 });
  }
  cushion(s, [0.44, 0.0, 0.5], [0.07, 0.03, 0.16]);
  shrooms(s, [-0.3, -0.5, 0.52], 2, R, 0.04);
}, LIT);

// Aqueduct: one bay of the old water bridge, pier to pier 2 apart along x. Each bay owns its left pier, so bays chain;
// `fallen` is the bay where the run breaks off, half its arch still reaching out over the water.
function aqueduct(s, fallen) {
  const R = rnd(fallen ? 89 : 83), spring = 1.25, w = 0.76, rise = 0.6, t = 0.2;
  bond(s, [-1, -0.42, 0], [0.31, 0.42, 0.31], 3, 2, R);
  const top = pier(s, -1, 0, spring, 0.2, R, { glyphs: 0 });
  const crown = top + voussoirs(s, 0, top, 0, w, rise, t, 0.44, 6, R, (i, sx) => !fallen || (sx < 0 && i < 4)), deck = crown + 0.26;
  const hole = ogive(w + t + 0.01, crown - top, 0, 8).reverse().map(([x, y]) => [x, y + top]);
  if (fallen) {
    // What is left of the spandrel steps down toward the break.
    s.extrude([[[-1.22, top], [-1.22, deck], [-0.5, deck], [-0.42, deck - 0.2], [-0.2, deck - 0.3], [-0.12, crown - 0.16], ...hole.filter(([x]) => x < -0.3)]], [0, 0, 0], 0.4, coursed(ashlar, 0.15, 0.34), { rd: 0.016 });
    stone(s, [-0.86, deck + 0.05, 0], [0.38, 0.05, 0.3], { ...course, b: 0.05 });
    cushion(s, [-0.5, deck + 0.02, 0.0], [0.2, 0.05, 0.2]);
    vine(s, [[-0.3, deck - 0.25, 0.22], [-0.24, deck - 0.8, 0.24], [-0.3, deck - 1.3, 0.23], [-0.25, deck - 1.7, 0.24]], R, 0.016);
  } else {
    s.extrude([[[-1.22, top], [-1.22, deck], [1.22, deck], [1.22, top], ...hole]], [0, 0, 0], 0.4, coursed(ashlar, 0.15, 0.34), { rd: 0.016 });
    keystone(s, 0, crown - t - 0.03, crown + 0.05, 0, 0.46);
    // The channel the water ran in: a slab between two low parapets.
    stone(s, [0, deck + 0.04, 0], [1.2, 0.045, 0.3], { ...course, b: 0.04 });
    for (const k of [-1, 1]) for (let i = 0; i < 5; i++)
      if (R() > 0.2) stone(s, [-0.96 + i * 0.48, deck + 0.14, k * 0.25], [0.225, 0.06, 0.05], pickStone(R));
    cushion(s, [0.4, deck + 0.1, 0.02], [0.3, 0.04, 0.18]);
    vine(s, [[0.7, deck, 0.22], [0.76, deck - 0.5, 0.24], [0.7, deck - 1.0, 0.23]], R, 0.016);
    vine(s, [[-0.6, deck, -0.22], [-0.56, deck - 0.4, -0.24]], R, 0.016);
  }
  vine(s, [[-1.16, top - 0.1, 0.2], [-1.2, top - 0.6, 0.24], [-1.14, top - 1.0, 0.23]], R, 0.014);
}
bake('aqueduct', 0.05, s => aqueduct(s, false), LIT);
bake('aqueduct_end', 0.05, s => aqueduct(s, true), LIT);

// Sunken arch: a gateway of the drowned precinct still standing in the water, its crown gone on one side.
// Set at the island's edge between the eye and the field, it frames what lies beyond.
bake('sunken_arch', 0.05, s => {
  const R = rnd(97), h = 2.1, w = 0.74, px = w + 0.2;
  for (const sx of [-1, 1]) bond(s, [sx * px, -0.42, 0], [0.34, 0.42, 0.34], 3, 2, R);
  const top = pier(s, -px, 0, h, 0.2, R);
  pier(s, px, 0, h, 0.2, R, { band: 0.6 });
  const crown = top + voussoirs(s, 0, top, 0, w, w * 1.3, 0.24, 0.44, 8, R, (i, sx) => sx < 0 || i < 5);
  // The gable that rode the arch survives over the whole side.
  s.extrude([[[-px - 0.24, top], [-px - 0.24, crown + 0.1], [-0.5, crown + 0.42], [-0.16, crown + 0.5], [-0.1, crown + 0.2], [-0.3, crown],
    ...ogive(w + 0.25, crown - top, 0, 8).reverse().map(([x, y]) => [x, y + top]).filter(([x]) => x < -0.34)]], [0, 0, 0], 0.4, coursed(ashlar, 0.16, 0.36), { rd: 0.018 });
  pinnacle(s, -px, crown + 0.1, 0, 0.5, 0.11);
  for (const k of [-1, 1]) sunburst(s, [-px, 1.5, k * 0.215], 0.1, { ...gilt, b: 0.2 }, { n: 8 });
  cushion(s, [-0.62, crown + 0.36, 0.02], [0.22, 0.05, 0.18]);
  cushion(s, [px, top + 0.03, 0.0], [0.2, 0.05, 0.2]);
  flowers(s, [px, top + 0.08, 0.0], 3, R, 0.1);
  vine(s, [[-0.3, crown + 0.2, 0.22], [-0.26, crown - 0.4, 0.25], [-0.32, crown - 1.0, 0.24], [-0.26, crown - 1.5, 0.25]], R, 0.018);
  vine(s, [[px + 0.1, top, 0.22], [px + 0.16, top - 0.6, 0.25], [px + 0.1, top - 1.2, 0.24]], R, 0.018);
  vine(s, [[px - 0.2, top, -0.2], [px - 0.24, top - 0.5, -0.24]], R, 0.016);
  vine(s, [[-px - 0.16, top + 0.4, -0.2], [-px - 0.2, top - 0.3, -0.24], [-px - 0.15, top - 0.9, -0.23]], R, 0.016);
}, LIT);
};
