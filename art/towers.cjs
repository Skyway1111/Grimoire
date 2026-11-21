// Pedestals, build pads and spell props. Crests live in crests/, their kit in crest.cjs.
module.exports = ({ finish, bake, glow, material, metal, TAU, upright, rotY, mul3, slate, darkStone, road, moss, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, toxic, dark, C }) => {
const { crystal, tone, sig, gilded, black, circ, loopOf, sym } = C;
let S;
// Stone of the reliquary: octagonal slabs lying flat, gilt bands, amber runes.
const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]];
const oct = r => circ(0, 0, r, 8, Math.PI / 8);
const slab = (loops, y0, y1, m, o = {}) => S.extrude(loops, [0, (y0 + y1) / 2, 0], y1 - y0, m, { ax: flat, rd: 0.016, ...o });
const band = (r, y, rr = 0.01, m = bronze) => S.tube(loopOf(oct(r)).map(([x, z]) => [x, y, z]), rr, rr, m, { res: 0.018 });
const rune = { ...gold, v: 0.1 };

// Empty build socket: sunken octagonal ring, a faint amber rune circle and four gilt corner marks.
bake('pad', 0.036, s => {
  S = s; C.use(s);
  slab([oct(0.46), oct(0.33).reverse()], -0.1, 0.07, darkStone);
  slab([oct(0.34)], -0.1, 0.03, { ...slate, mod: () => -0.12 });
  band(0.335, 0.07);
  s.torus([0, 0.035, 0], 0.22, 0.008, rune, { res: 0.016 });
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4 + Math.PI / 8, c = Math.cos(a), sn = Math.sin(a);
    s.tube([[c * 0.25, 0.035, sn * 0.25], [c * (i % 2 ? 0.28 : 0.3), 0.035, sn * (i % 2 ? 0.28 : 0.3)]], 0.007, 0.007, rune, { res: 0.016 });
    if (i % 2) crystal([c * 0.36, 0.075, sn * 0.36], [c * 0.45, 0.075, sn * 0.45], 0.035, 0.02, 0.35, gilded);
  }
}, { smooth: 1.2 });

// Gothic reliquary altar: stepped octagonal base, niched shaft between four pinnacled buttresses, flared capital
// and an obsidian dish the crest hovers over.
bake('plinth', 0.032, s => {
  S = s; C.use(s);
  const big = { res: 0.04 };
  slab([oct(0.45)], -0.02, 0.09, darkStone, big);
  slab([oct(0.4)], 0.09, 0.16, slate, big);
  band(0.403, 0.16);
  slab([oct(0.22)], 0.16, 0.6, darkStone, big);
  const ap = 0.22 * Math.cos(Math.PI / 8);
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2, c = Math.cos(a), sn = Math.sin(a), b = a + Math.PI / 4, bc = Math.cos(b), bs = Math.sin(b);
    s.extrude([sym([[0, 0.12], [0.035, 0.08], [0.055, 0.03], [0.055, -0.12]])], [c * ap, 0.38, sn * ap], 0.07, dark, { neg: true, ax: [[-sn, 0, c], [0, 1, 0], [c, 0, sn]] });
    s.tube([[c * (ap - 0.03), 0.29, sn * (ap - 0.03)], [c * (ap - 0.03), 0.47, sn * (ap - 0.03)]], 0.012, 0.008, rune, { res: 0.018 });
    s.box([bc * 0.31, 0.4, bs * 0.31], [0.045, 0.24, 0.045], slate, { ax: rotY(-b), rd: 0.008 });
    s.box([bc * 0.31, 0.655, bs * 0.31], [0.055, 0.015, 0.055], darkStone, { ax: rotY(-b), rd: 0.006 });
    crystal([bc * 0.31, 0.66, bs * 0.31], [bc * 0.31, 0.86, bs * 0.31], 0.05, 0.05, 0.1, slate);
    s.ball([bc * 0.31, 0.87, bs * 0.31], 0.018, gilded, { res: 0.018 });
    s.tube([[bc * 0.27, 0.5, bs * 0.27], [bc * 0.2, 0.6, bs * 0.2]], 0.024, 0.02, darkStone);
  }
  s.lathe([0, 0.56, 0], 0.1, t => 0.21 + 0.09 * t * t, slate);
  slab([oct(0.3)], 0.66, 0.74, road);
  band(0.303, 0.74);
  s.torus([0, 0.752, 0], 0.15, 0.014, bronze, { res: 0.018 });
  s.ball([0, 0.745, 0], [0.14, 0.026, 0.14], black);
  s.ball([0.3, 0.1, 0.24], [0.1, 0.05, 0.08], moss, { res: 0.04 });
  s.ball([-0.34, 0.08, -0.14], [0.07, 0.04, 0.06], moss, { res: 0.04 });
}, { smooth: 1.2 });

// Lobbed tide orb: water sphere lit from within, a breaking crest of foam wrapped round it, droplets trailing.
bake('proj_tide', 0.024, s => {
  S = s; C.use(s);
  s.ball([0, 0, 0], 0.12, tone(ghost, (nx, ny, nz) => 0.7 + 1.9 * Math.max(0, 0.6 * ny + 0.5 * nz) ** 2));
  const curl = Array.from({ length: 26 }, (_, i) => { const t = i / 25, a = t * 4.6, r = 0.13 + 0.03 * Math.sin(t * Math.PI); return [Math.cos(a) * r, 0.05 * Math.sin(t * 7) - 0.02 + t * 0.06, Math.sin(a) * r]; });
  s.tube(curl, t => 0.012 + 0.03 * Math.sin(Math.PI * t), 0.004, tone(moon, () => 2));
  for (const [x, y, z, r] of [[-0.17, 0.02, -0.06, 0.03], [-0.22, -0.02, -0.02, 0.02], [0.05, -0.17, 0.08, 0.022]]) s.ball([x, y, z], r, tone(moon, () => 1));
});

// Lobbed blight vial: glowing rot in a glass bulb caged in gilt, bronze neck and an ember-sealed stopper.
bake('proj_vial', 0.022, s => {
  S = s; C.use(s);
  s.ball([0, -0.04, 0], 0.11, tone(toxic, (nx, ny, nz) => 0.8 + 2 * Math.max(0, 0.5 * ny + 0.5 * nz) ** 2));
  for (const a of [0, Math.PI / 2]) s.torus([0, -0.04, 0], 0.112, 0.008, gilded, { ax: mul3(rotY(a), [[1, 0, 0], [0, 0, 1], [0, -1, 0]]) });
  s.torus([0, -0.04, 0], 0.114, 0.01, gilded);
  s.lathe([0, 0.05, 0], 0.09, t => 0.04 - 0.012 * Math.sin(Math.PI * t), bronze);
  s.torus([0, 0.13, 0], 0.042, 0.012, gilded);
  s.lathe([0, 0.13, 0], 0.05, [0.034, 0.03], darkIron);
  s.ball([0, 0.19, 0], 0.022, ember);
});

// Iron spears erupting through shattered paving.
bake('iron_spike', 0.03, s => {
  S = s; C.use(s);
  for (let i = 0; i < 6; i++) {
    const a = i * TAU / 6 + 0.3;
    s.rock([Math.cos(a) * 0.2, 0.03, Math.sin(a) * 0.2], [0.09, 0.06, 0.08], darkStone);
  }
  const steel = { ...darkIron, mod: () => 0.1 };
  crystal([0, -0.1, 0], [0, 0.92, 0], 0.09, 0.09, 0.22, steel);
  s.torus([0, 0.12, 0], 0.075, 0.016, gilded);
  for (let i = 0; i < 4; i++) {
    const a = i * TAU / 4 + 0.6, c = Math.cos(a), sn = Math.sin(a), h = 0.46 + 0.14 * (i % 2);
    crystal([c * 0.06, -0.05, sn * 0.06], [c * 0.3, h, sn * 0.3], 0.06, 0.06, 0.25, i % 2 ? steel : silver);
  }
});

// Ice cluster: faceted crystals splaying from one root (frost nova shards, and the prison of a frozen enemy).
bake('ice_shard', 0.026, s => {
  S = s; C.use(s);
  const rime = tone(ghost, (nx, ny, nz) => 3.4 * Math.max(0, 0.55 * ny - 0.45 * nx + 0.5 * nz + 0.15) ** 1.4);
  crystal([0, -0.04, 0], [0.02, 0.7, 0], 0.11, 0.11, 0.3, rime);
  [[0.24, 0.42, 0.05, 0.075], [-0.2, 0.5, 0.1, 0.08], [0.06, 0.36, -0.24, 0.07], [-0.08, 0.3, 0.24, 0.06], [0.2, 0.26, 0.2, 0.05], [-0.22, 0.24, -0.16, 0.05]]
    .forEach(([x, y, z, w]) => crystal([x * 0.15, -0.02, z * 0.15], [x, y, z], w, w, 0.3, rime));
});

// Engraved sigil ring (flat in XZ): a band of rune marks between bright rails, diamond nodes and outward spines. Takes the tint.
bake('rune_ring', 0.026, s => {
  S = s; C.use(s);
  const L = k => ({ ...sig, v: (k + 0.65) / 8 }), fine = { res: 0.018 };
  s.torus([0, 0, 0], 0.995, 0.012, L(6), fine);
  s.torus([0, 0, 0], 0.86, 0.02, L(7));
  s.torus([0, 0, 0], 0.75, 0.01, L(5), fine);
  for (let i = 0; i < 32; i++) {
    const a = i * TAU / 32, at = (r, da = 0) => [Math.cos(a + da) * r, 0, Math.sin(a + da) * r];
    if (i % 4 === 0) {
      crystal(at(0.87), at(0.99), 0.035, 0.012, 0.5, L(7));
      crystal(at(0.995), at(i % 8 ? 1.03 : 1.05), 0.02, 0.01, 0.2, L(6));
    } else if (i % 2) crystal(at(0.9), at(0.96), 0.02, 0.008, 0.5, L(5));
    else s.tube([at(0.9, -0.03), at(0.96, 0.03)], 0.007, 0.007, L(5), fine);
    if (i % 2) s.tube([at(0.76), at(0.845, 0.05)], 0.006, 0.006, L(4), fine);
  }
}, { smooth: 0 });
};
