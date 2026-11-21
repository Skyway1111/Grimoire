// Pedestals, build pads and spell props. Crests live in crests/, their kit in crest.cjs.
module.exports = ({ finish, bake, material, TAU, rotY, mul3, slate, darkStone, road, moss, darkIron, silver, bronze, obsidian, ghost, moon, ember, toxic, dark, C }) => {
let S;
const { crystal, tone, sig, gilded, circ, loopOf } = C;
// Stone of the reliquary: moonstone and ink, gilt bands, candle-lit lancets.
const moonstone = finish('marble', material(0x0c0f24, 0x18223c, 0x2b3d58, 0x4a627a, 0x7590a2, 0xaec3c6, 0xdfe8e0));
// A lancet's light: candle-gold at the sill, dying to umber in the arch.
const candle = tone(C.lumen, (nx, ny, nz, x, y) => 4.6 - 2.6 * Math.min(1, Math.max(0, (y - 0.4) / 0.13)));
// Octagonal solid of revolution: profile [[apothem, y], ...] bottom to top, a face toward each axis and diagonal.
const facet = (x, z) => { const q = Math.PI / 4, a = Math.atan2(z, x) + q / 2; return Math.cos(a - q * Math.floor(a / q) - q / 2); };
// (o.ring: the profile is already a closed outline clear of the axis.)
const turn = (prof, m, o = {}) => S.warp(S.revolve([o.ring ? prof : [[0, prof[0][1]], ...prof, [0, prof.at(-1)[1]]]], [0, 0, 0], m, { hold: true }), { map: {
  fwd: ([x, y, z]) => { const k = 1 / facet(x, z); return [x * k, y, z * k]; },
  inv: ([x, y, z]) => { const k = facet(x, z); return [x * k, y, z * k]; }, lip: 1.09 } }, o);
// Gilt band round an octagon of apothem r at height y.
const edge = (r, y, rr = 0.01) => S.tube(loopOf(circ(0, 0, r / Math.cos(Math.PI / 8), 8, Math.PI / 8)).map(([x, z]) => [x, y, z]), rr, rr, gilded, { res: 0.018 });
// Pointed arch outline in (across, up): jambs from y0, springing at ys, apex at ya.
const lancet = (w, y0, ys, ya, n = 7) => {
  const h = ya - ys, c = (h * h - w * w) / (2 * w), R = w + c, top = Math.atan2(h, c);
  const side = Array.from({ length: n }, (_, i) => [R * Math.cos(top * i / (n - 1)) - c, ys + R * Math.sin(top * i / (n - 1))]);
  return [[-w, y0], ...side.map(([u, y]) => [-u, y]), ...side.slice(0, -1).reverse(), [w, y0]];
};

// Empty build socket: a sunken octagonal kerb of eight dressed stones, an amber rune circle inlaid in its floor and
// gilt studs at four corners.
bake('pad', 0.032, s => {
  S = s; C.use(s);
  const Q = Math.PI / 4, stone = (x, z) => Math.floor(Math.atan2(z, x) / Q + 8.5);
  const kerb = { ...moonstone, mod: (x, y, z) => (facet(x, z) < 0.929 ? -0.3 : 0) + 0.08 * Math.sin(stone(x, z) * 2.7) - 0.06 };
  turn([[0.335, -0.1], [0.425, -0.1], [0.425, 0.04], [0.4, 0.078], [0.36, 0.082], [0.338, 0.066], [0.335, 0.04]], kerb, { ring: true });
  turn([[0.34, -0.1], [0.34, 0.03]], { ...darkStone, mod: (x, y, z) => 0.05 * Math.sin(9 * x + 4 * z) * Math.sin(7 * z - 3 * x) }, { res: 0.04 });
  const y = 0.034, up = [0, 1, 0], P = (r, a) => [Math.cos(a) * r, y, Math.sin(a) * r];
  const lit = { ...C.lumen, v: 0.5 }, dim = { ...C.lumen, v: 0.36 };
  for (const r of [0.205, 0.275]) s.stroke(loopOf(circ(0, 0, r, 40)).map(([x, z]) => [x, y, z]), 0.0065, 0.0065, lit, up);
  // Sixteen glyphs between the rings, each a stem and one or two strokes off it.
  for (let i = 0; i < 16; i++) {
    const a = i * Q / 2 + Q / 4, k = (i * 5 + 3) % 7;
    s.stroke([P(0.218, a), P(0.262, a)], 0.005, 0.005, dim, up);
    s.stroke([P(k & 1 ? 0.25 : 0.23, a), P(0.24, a + (k & 2 ? 0.06 : -0.06))], 0.0045, 0.0045, dim, up);
    if (k & 4) s.stroke([P(0.222, a + 0.05), P(0.222, a - 0.05)], 0.0045, 0.0045, dim, up);
  }
  for (let i = 0; i < 4; i++) {
    const a = i * 2 * Q;
    s.stroke([P(0.19, a), P(0.15, a)], 0.006, 0.003, dim, up);
    const v = a + Q, c = Math.cos(v), sn = Math.sin(v);
    crystal([c * 0.36, 0.084, sn * 0.36], [c * 0.415, 0.084, sn * 0.415], 0.026, 0.014, 0.4, gilded).res = 0.014;
  }
  s.stroke(loopOf(circ(0, 0, 0.045, 4)).map(([x, z]) => [x, y, z]), 0.006, 0.006, lit, up);
  s.ball([0.35, 0.075, 0.12], [0.03, 0.012, 0.05], moss, { res: 0.02 });
  s.ball([-0.1, 0.075, -0.37], [0.045, 0.012, 0.025], moss, { res: 0.02 });
}, { smooth: 1.2 });

// Gothic reliquary altar: a stepped octagonal foot, a dark shaft pierced by four candle-lit lancets between four
// pinnacled buttresses, a moonstone capital and the obsidian dish the crest hovers over.
bake('plinth', 0.03, s => {
  S = s; C.use(s);
  const Q = Math.PI / 4;
  const foot = { ...slate, by: [{ a: 'up', from: 0.75, to: 1.3, ramp: moss.r, edge: 1.6 }], wear: { t: 0.25 } };
  turn([[0.42, -0.02], [0.42, 0.045], [0.395, 0.072], [0.37, 0.076], [0.37, 0.135], [0.35, 0.15], [0.25, 0.2]], foot, { res: 0.04 });
  turn([[0.25, 0.18], [0.25, 0.205], [0.215, 0.215], [0.2, 0.235], [0.185, 0.245], [0.185, 0.56]], darkStone);
  turn([[0.205, 0.545], [0.205, 0.565], ...Array.from({ length: 6 }, (_, i) => [0.19 + 0.115 * (i / 5) ** 1.7, 0.575 + 0.08 * i / 5]),
    [0.315, 0.66], [0.315, 0.708], [0.29, 0.725]], moonstone, { res: 0.023 });
  edge(0.37, 0.078);
  edge(0.205, 0.555, 0.009);
  s.torus([0, 0.728, 0], 0.215, 0.012, gilded, { res: 0.018 });
  s.ball([0, 0.722, 0], [0.205, 0.028, 0.205], { ...obsidian, mod: () => -0.2 });
  // The seat of the crest, inlaid in the dish: a gilt ring and eight rays.
  s.stroke(loopOf(circ(0, 0, 0.115, 24)).map(([x, z]) => [x, 0.747, z]), 0.006, 0.006, gilded, [0, 1, 0]);
  for (let i = 0; i < 8; i++) s.stroke([0.125, 0.165].map(r => [Math.cos(i * Q) * r, 0.745, Math.sin(i * Q) * r]), 0.006, 0.003, gilded, [0, 1, 0]);
  for (let i = 0; i < 4; i++) {
    // Buttress at a diagonal: a deep lower stage, a sloped set-off, a slimmer upper stage, then a spired pinnacle.
    const b = i * 2 * Q + Q, bc = Math.cos(b), bs = Math.sin(b), U = [bc, 0, bs], W = [-bs, 0, bc];
    s.extrude([[[0.15, 0.13], [0.385, 0.13], [0.385, 0.33], [0.345, 0.39], [0.345, 0.62], [0.15, 0.62]]], [0, 0, 0], 0.085, moonstone,
      { ax: [U, [0, 1, 0], W], rd: 0.008, wear: { t: 0.3 } });
    s.box([bc * 0.335, 0.66, bs * 0.335], [0.042, 0.05, 0.042], moonstone, { ax: rotY(-b), rd: 0.006 });
    crystal([bc * 0.335, 0.68, bs * 0.335], [bc * 0.335, 0.97, bs * 0.335], 0.036, 0.036, 0.1, moonstone).res = 0.016;
    s.ball([bc * 0.335, 0.975, bs * 0.335], 0.014, gilded, { res: 0.014 });
    // Lancet on the face between: a pointed niche lit from its sill, in a moonstone frame under a gilt hood.
    const a = b + Q, ac = Math.cos(a), as = Math.sin(a), N = [ac, 0, as], T = [-as, 0, ac], at = (u, y, d) => [ac * d + T[0] * u, y, as * d + T[2] * u];
    const arch = lancet(0.06, 0.26, 0.43, 0.54);
    s.extrude([arch], [ac * 0.185, 0, as * 0.185], 0.08, candle, { neg: true, ax: [T, [0, 1, 0], N], res: 0.018 });
    s.tube(lancet(0.058, 0.25, 0.43, 0.548).map(([u, y]) => at(u, y, 0.186)), 0.014, 0.014, moonstone, { res: 0.016 });
    s.box(at(0, 0.252, 0.19), [0.022, 0.01, 0.075], moonstone, { ax: rotY(-a), rd: 0.004, res: 0.016 });
    s.stroke(lancet(0.078, 0.33, 0.43, 0.575).slice(1, -1).map(([u, y]) => at(u, y, 0.19)), 0.007, 0.007, gilded, N);
  }
  s.ball([0.28, 0.1, 0.22], [0.08, 0.04, 0.06], moss, { res: 0.04 });
  s.ball([-0.33, 0.08, -0.15], [0.07, 0.035, 0.06], moss, { res: 0.04 });
}, { smooth: 1.2 });

// Lobbed tide orb: a sphere of sea, abyss-dark beneath and lit aqua above, a breaking crest of foam curling round it,
// a current drawn across its face and spray trailing behind.
bake('proj_tide', 0.022, s => {
  S = s; C.use(s);
  s.ball([0, 0, 0], 0.12, tone(ghost, (nx, ny, nz) => 0.3 + 0.9 * (ny + 1) + 1.6 * Math.max(0, 0.6 * ny + 0.5 * nz) ** 2));
  const curl = Array.from({ length: 26 }, (_, i) => { const t = i / 25, a = t * 4.6, r = 0.13 + 0.03 * Math.sin(t * Math.PI); return [Math.cos(a) * r, 0.05 * Math.sin(t * 7) - 0.02 + t * 0.06, Math.sin(a) * r]; });
  s.tube(curl, t => 0.012 + 0.03 * Math.sin(Math.PI * t), 0.004, tone(moon, () => 2));
  for (const k of [6, 11, 16, 20]) {
    const [x, y, z] = curl[k], r = Math.hypot(x, z);
    s.stroke([[x, y, z], [x * (1 + 0.32 / r * 0.13), y + 0.035, z * (1 + 0.32 / r * 0.13)]], 0.012, 0.003, tone(moon, () => 2));
  }
  s.stroke(Array.from({ length: 12 }, (_, i) => { const a = 2.2 + i * 0.32, h = -0.06 + i * 0.012, r = Math.sqrt(0.123 ** 2 - h * h); return [Math.cos(a) * r, h, Math.sin(a) * r]; }), 0.006, 0.006, tone(ghost, () => 3));
  for (const [x, y, z, r] of [[-0.17, 0.02, -0.06, 0.03], [-0.22, -0.02, -0.02, 0.02], [-0.26, 0.03, 0.03, 0.013], [0.05, -0.17, 0.08, 0.022]]) s.ball([x, y, z], r, tone(moon, () => 1));
});

// Lobbed blight vial: glowing rot in a glass bulb caged in gilt, bubbles rising in it, a bronze neck and an
// ember-sealed stopper.
bake('proj_vial', 0.02, s => {
  S = s; C.use(s);
  s.ball([0, -0.04, 0], 0.11, tone(toxic, (nx, ny, nz) => 0.5 + 0.6 * (ny + 1) + 1.4 * Math.max(0, 0.5 * ny + 0.5 * nz) ** 2));
  for (const [x, y, z, r] of [[0.05, 0.0, 0.085, 0.016], [-0.06, -0.06, 0.08, 0.011], [0.08, -0.08, 0.04, 0.009], [-0.02, 0.03, -0.1, 0.012]]) s.ball([x, y, z], r, tone(toxic, () => 3));
  for (const a of [0, Math.PI / 2]) s.torus([0, -0.04, 0], 0.112, 0.008, gilded, { ax: mul3(rotY(a), [[1, 0, 0], [0, 0, 1], [0, -1, 0]]) });
  s.torus([0, -0.04, 0], 0.114, 0.01, gilded);
  s.lathe([0, 0.05, 0], 0.09, t => 0.04 - 0.012 * Math.sin(Math.PI * t), bronze);
  s.torus([0, 0.13, 0], 0.042, 0.012, gilded);
  s.lathe([0, 0.13, 0], 0.05, [0.034, 0.03], darkIron);
  s.ball([0, 0.19, 0], 0.022, ember);
  s.ball([0, -0.155, 0], 0.012, tone(toxic, () => 2));
});

// Iron spears erupting through the paving: a tall lance and four lesser blades burst from a breach of heaved flagstones.
bake('iron_spike', 0.026, s => {
  S = s; C.use(s);
  const blade = { ...silver, mod: () => -0.06 }, haft = { ...darkIron, mod: () => 0.08 };
  // Haft from base along dir, a bronze collar, then a leaf blade to the tip.
  const spear = (base, dir, len, w) => {
    const at = t => base.map((v, i) => v + dir[i] * len * t);
    s.tube([at(0), at(0.5)], w * 0.4, w * 0.32, haft);
    const side = Math.hypot(dir[0], dir[2]) > 0.1 ? [-dir[2], 0, dir[0]] : [1, 0, 0], l = Math.hypot(...side), U = side.map(v => v / l);
    s.torus(at(0.49), w * 0.36, 0.009, bronze, { ax: [U, dir, [U[1] * dir[2] - U[2] * dir[1], U[2] * dir[0] - U[0] * dir[2], U[0] * dir[1] - U[1] * dir[0]]], res: 0.012 });
    crystal(at(0.5), at(1), w, w * 0.3, 0.2, blade).res = 0.018;
  };
  spear([0, -0.15, 0], [0, 1, 0], 1.08, 0.085);
  for (let i = 0; i < 4; i++) {
    const a = i * TAU / 4 + 0.6, lean = 0.36 + 0.2 * (i % 2), dir = [Math.cos(a) * Math.sin(lean), Math.cos(lean), Math.sin(a) * Math.sin(lean)];
    spear([Math.cos(a) * 0.05, -0.12, Math.sin(a) * 0.05], dir, 0.58 + 0.1 * (i % 2), 0.062);
  }
  s.ball([0, 0.0, 0], [0.15, 0.04, 0.15], dark, { res: 0.04 });
  // Flagstones heaved up round the breach, inner edges raised.
  for (let i = 0; i < 7; i++) {
    const a = i * TAU / 7 + 0.25, c = Math.cos(a), sn = Math.sin(a), up = 0.28 + 0.16 * Math.sin(i * 2.3), cu = Math.cos(up), su = Math.sin(up);
    s.box([c * 0.27, 0.02 + 0.03 * su, sn * 0.27], [0.1, 0.024, 0.075 + 0.015 * Math.sin(i * 1.7)], { ...road, mod: () => 0.06 * Math.sin(i * 3.1) },
      { ax: [[c * cu, -su, sn * cu], [c * su, cu, sn * su], [-sn, 0, c]], rd: 0.008, res: 0.03 });
  }
});

// Ice cluster: long faceted shards splaying from one root, deep blue at the root and bright toward the tips, rime at the
// foot (frost nova shards, and the prison of a frozen enemy).
bake('ice_shard', 0.024, s => {
  S = s; C.use(s);
  const rime = tone(ghost, (nx, ny, nz, x, y) => 0.1 + 0.9 * Math.min(1, y / 0.6) + 2.4 * Math.max(0, 0.55 * ny - 0.45 * nx + 0.5 * nz + 0.1) ** 1.4);
  crystal([0, -0.04, 0], [0.02, 0.72, 0], 0.09, 0.09, 0.24, rime);
  [[0.24, 0.44, 0.05, 0.07], [-0.2, 0.52, 0.1, 0.075], [0.06, 0.38, -0.24, 0.065], [-0.08, 0.3, 0.24, 0.055], [0.2, 0.27, 0.2, 0.05],
    [-0.22, 0.25, -0.16, 0.05], [0.3, 0.16, -0.12, 0.035], [-0.3, 0.12, 0.05, 0.03], [0.1, 0.14, 0.3, 0.03]]
    .forEach(([x, y, z, w]) => crystal([x * 0.15, -0.02, z * 0.15], [x, y, z], w, w * 0.85, 0.28, rime));
  for (let i = 0; i < 6; i++) {
    const a = i * TAU / 6 + 0.4;
    s.ball([Math.cos(a) * 0.13, 0.0, Math.sin(a) * 0.13], [0.06, 0.025, 0.05], tone(ghost, () => 2), { res: 0.02 });
  }
});

// Engraved sigil ring (flat in XZ): rune glyphs between bright rails, a compass of flat diamond nodes and outward
// spines. Grey glow, so it takes the tint.
bake('rune_ring', 0.026, s => {
  S = s; C.use(s);
  const L = k => ({ ...sig, v: (k + 0.65) / 8 }), fine = { res: 0.018 }, up = [0, 1, 0];
  // Flat lozenge from radius r0 to r1 at angle a, widest (w) at `belly`.
  const lozenge = (a, r0, r1, w, belly, m) => {
    const U = [Math.cos(a), 0, Math.sin(a)], V = [-Math.sin(a), 0, Math.cos(a)], l = r1 - r0, b = r0 + l * belly;
    s.extrude([[[r0, 0], [b, w / 2], [r1, 0], [b, -w / 2]]], [0, 0, 0], 0.018, m, { ax: [U, V, up], res: 0.014 });
  };
  s.torus([0, 0, 0], 0.995, 0.012, L(6), fine);
  s.torus([0, 0, 0], 0.86, 0.02, L(7));
  s.torus([0, 0, 0], 0.75, 0.01, L(5), fine);
  const P = (r, a) => [Math.cos(a) * r, 0, Math.sin(a) * r];
  for (let i = 0; i < 32; i++) {
    const a = i * TAU / 32;
    if (i % 4 === 0) {
      lozenge(a, 0.87, 0.99, 0.07, 0.5, L(7));
      lozenge(a, 0.995, i % 8 ? 1.035 : 1.06, 0.035, 0.2, L(6));
    } else if (i % 2) lozenge(a, 0.9, 0.96, 0.03, 0.5, L(5));
    else s.stroke([P(0.9, a - 0.03), P(0.96, a + 0.03)], 0.007, 0.007, L(5), up);
    // A glyph in the inner band: a stem and one or two strokes off it.
    const g = a + TAU / 64, k = (i * 5 + 3) % 7;
    s.stroke([P(0.765, g), P(0.845, g)], 0.006, 0.006, L(4), up);
    s.stroke([P(k & 1 ? 0.825 : 0.785, g), P(0.805, g + (k & 2 ? 0.035 : -0.035))], 0.005, 0.005, L(4), up);
    if (k & 4) s.stroke([P(0.775, g + 0.03), P(0.775, g - 0.03)], 0.005, 0.005, L(4), up);
  }
}, { smooth: 0 });
};
