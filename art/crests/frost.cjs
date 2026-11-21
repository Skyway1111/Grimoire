// Frost crests, one per spell (towers.md), and the ice the school leaves in the world.
module.exports = (kit, C) => {
const { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S, use } = C;
const { TAU, bake, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// Clear glacial ice and the white rime that crusts it.
const glacier = finish('crystal', material(0x081228, 0x10264a, 0x1c4470, 0x2c6896, 0x4a92b8, 0x7cbcd4, 0xbfe6f0));
const rime = finish('wax', material(0x14223a, 0x2e4a64, 0x5e7f96, 0x9cb8c8, 0xd6e6ee, 0xf6fbff));
const hash = i => { const s = Math.sin(i * 12.9898 + 78.233) * 43758.5453; return s - Math.floor(s); };
// A polygon grown outward by d (mitred).
const grow = (P0, d) => {
  const P = P0.filter((p, i) => Math.hypot(p[0] - P0[(i + 1) % P0.length][0], p[1] - P0[(i + 1) % P0.length][1]) > 1e-6), n = P.length, o = Math.sign(P.reduce((s, p, i) => s + p[0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * p[1], 0));
  const out = (p, q) => { const l = Math.hypot(q[0] - p[0], q[1] - p[1]); return [(q[1] - p[1]) / l * o, -(q[0] - p[0]) / l * o]; };
  return P.map((p, i) => {
    const a = out(P[(i + n - 1) % n], p), b = out(p, P[(i + 1) % n]), k = d / Math.max(0.3, 1 + a[0] * b[0] + a[1] * b[1]);
    return [p[0] + (a[0] + b[0]) * k, p[1] + (a[1] + b[1]) * k];
  });
};
// Glow cut into flat triangular facets (each its own tilt of light), brighter where the surface faces out and toward the top.
const facets = (lo, hi, cell = 0.2) => tone(sig, (nx, ny, nz, x, y) => {
  const u = (x - 0.45 * y) / cell, v = (0.4 * x + y) / (cell * 1.8), i = Math.floor(u), j = Math.floor(v), h = hash(i * 7 + j * 131 + (u - i + v - j > 1 ? 17 : 0));
  return lo + (hi - lo) * Math.min(1, 0.3 * Math.round(h * 3) / 3 + 0.3 * Math.max(0, nz) + 0.4 * (y + 0.45));
});
const hw = (P, y) => { // half-width of a symmetric outline at height y
  let w = 0;
  P.forEach((p, i) => { const q = P[(i + 1) % P.length]; if ((p[1] - y) * (q[1] - y) <= 0 && p[1] !== q[1]) w = Math.max(w, Math.abs(p[0] + (q[0] - p[0]) * (y - p[1]) / (q[1] - p[1]))); });
  return w;
};

// RIME NOVA: six glowing ice blades with barbed branches, each on a forged spine, round a forged hex hub and an ice
// octahedron; a gilt ring set with ice beads for the pulse, iron thorns between the arms.
crest('rimenova', () => {
  line(loopOf(circ(0, 0, 0.5, 72)).map(([x, y]) => [x, y, -0.03]), 0.016);
  const hex = circ(0, 0, 0.22, 6, Math.PI / 6);
  plate([hex], 0.13);
  trim(loopOf(hex), 0.066, 0.012);
  gem([0, 0, 0.06], 0.13, ice);
  for (let i = 0; i < 6; i++) {
    const a = Math.PI / 2 + i * Math.PI / 3, major = i % 2 === 0, L = major ? 0.9 : 0.64, c = Math.cos(a), s = Math.sin(a), w = major ? 0.07 : 0.058;
    blade([c * 0.14, s * 0.14, -0.035], [c * (L + 0.04), s * (L + 0.04), -0.035], w * 1.7, 0.3, forge);
    blade([c * 0.14, s * 0.14], [c * L, s * L], w, 0.3, G(4), G(6.5));
    for (const f of major ? [0.42, 0.62, 0.8] : [0.5, 0.74]) for (const k of [-1, 1]) {
      const b = a + k * 0.75, l = (major ? 0.26 : 0.19) * (1.3 - f), x = c * L * f, y = s * L * f;
      blade([x, y, -0.03], [x + Math.cos(b) * (l + 0.03), y + Math.sin(b) * (l + 0.03), -0.03], 0.04, 0.25, forge);
      blade([x, y], [x + Math.cos(b) * l, y + Math.sin(b) * l], 0.024, 0.25, G(4.5), G(6.5));
    }
    const t = a + Math.PI / 6;
    blade(polar(0.17, t), polar(0.4, t), 0.036, 0.3, forge, steel);
    gem(polar(0.5, t, -0.01), 0.032, G(6));
    ball(polar(0.215, t, 0.05), 0.022);
  }
});

// GLACIER SHELF: a faceted glacier rising rank on rank to a prow that curls forward like a frozen wave, fanged beneath its
// lip; an ice sheet creeps on ahead of it over a forged ground slab whose tiles freeze one by one.
crest('glaciershelf', () => {
  const ground = [[-0.8, -0.5], [0.81, -0.5], [0.81, -0.63], [-0.8, -0.63]];
  plate([ground], 0.14);
  trim(loopOf(ground), 0.071, 0.012);
  [6.5, 5, 3.5, 2].forEach((k, i) => {
    const x = -0.5 + i * 0.33;
    puff([[[x - 0.07, -0.595], [x + 0.07, -0.595], [x + 0.07, -0.535], [x - 0.07, -0.535]]], 0.17, G(k));
  });
  const wave = [[-0.86, -0.5], [-0.78, -0.34], [-0.68, -0.36], [-0.56, -0.16], [-0.46, -0.2], [-0.32, 0.06], [-0.22, 0.02], [-0.08, 0.3], [0.02, 0.26],
    [0.14, 0.52], [0.3, 0.68], [0.48, 0.72], [0.64, 0.64], [0.76, 0.5], [0.77, 0.34], [0.69, 0.42], [0.65, 0.26], [0.59, 0.4], [0.54, 0.22], [0.48, 0.36],
    [0.42, 0.26], [0.39, 0.06], [0.45, -0.18], [0.56, -0.4], [0.88, -0.44], [0.88, -0.5]].map(([x, y]) => [x * 0.92, y]);
  plate([grow(wave, 0.035)], 0.08, forge, -0.04);
  for (const z of [0.0, -0.08]) line(at(loopOf(grow(wave, 0.035)).slice(1, -3), z), 0.011);
  puff([wave], 0.22, facets(2, 6.3), 0, { res: S().res * 1.9 });
  for (const [x, h, w] of [[0.59, 0.12, 0.04], [0.69, 0.08, 0.032], [0.77, 0.05, 0.024]]) crystal([x, -0.46, 0.02], [x + 0.03, -0.46 + h, 0.02], w, w * 0.7, 0.3, ice);
});

// ICICLE EAVES: a forged gothic gable with gargoyle corbels, crystal daggers hanging from its eave and one falling free.
crest('icicleeaves', () => {
  const side = bez([0.68, 0.24], [0.42, 0.28], [0.12, 0.5], [0, 0.84], 10);
  const gable = [[-0.8, 0.1], [0.8, 0.1], [0.8, 0.25], ...side, ...side.slice(0, -1).reverse().map(([x, y]) => [-x, y]), [-0.8, 0.25]];
  plate([gable], 0.12);
  trim(loopOf(gable), 0.061, 0.012);
  line([[-0.8, 0.25, 0.062], [0.8, 0.25, 0.062]], 0.01);
  const lancet = sym([[0, 0.66], ...bez([0.02, 0.62], [0.09, 0.56], [0.11, 0.48], [0.11, 0.4], 5), [0.11, 0.3], [0, 0.3]]);
  puff([lancet], 0.15, G(5));
  line([[0, 0.3, 0.07], [0, 0.6, 0.07]], 0.012, steel);
  line([[-0.11, 0.42, 0.07], [0.11, 0.42, 0.07]], 0.01, steel);
  blade([0, 0.8], [0, 0.96], 0.05, 0.3, gilded);
  for (const t of [0.3, 0.6]) for (const k of [-1, 1]) { const [x, y] = side[Math.round(t * 9)]; ball([k * (x + 0.02), y + 0.04, 0.02], 0.026); }
  for (const k of [-1, 1]) {
    const head = [[0.74, 0.07], [0.88, 0.05], [0.95, 0.12], [0.9, 0.18], [0.94, 0.32], [0.84, 0.24], [0.74, 0.28]].map(([x, y]) => [k * x, y]);
    puff([head], 0.14, forge);
    gem([k * 0.86, 0.15, 0.05], 0.028, G(6.5));
  }
  [[-0.66, 0.26], [-0.46, 0.42], [-0.25, 0.52], [0.25, 0.52], [0.46, 0.42], [0.66, 0.26]].forEach(([x, l]) => {
    crystal([x, 0.12, 0.0], [x, 0.12 - l, 0.0], 0.065, 0.045, 0.1, ice);
    ball([x, 0.1, 0.03], 0.03, G(5));
  });
  crystal([0, -0.06], [0, -0.64], 0.075, 0.05, 0.12, ice);
  for (const x of [-0.05, 0.05]) line([[x, 0.06, 0.02], [x, -0.04, 0.02]], 0.01, G(4), 0.004);
});

// CRYO-TOMB: a gem-cut ice coffin with a frozen figure dark inside it, bound by forged iron bands with gilt rims.
crest('cryotomb', () => {
  const P = [[-0.2, 0.9], [-0.4, 0.5], [-0.22, -0.62], [0.22, -0.62], [0.4, 0.5], [0.2, 0.9]];
  const planes = [];
  P.forEach((p, i) => {
    const q = P[(i + 1) % P.length], l = Math.hypot(q[0] - p[0], q[1] - p[1]), n = [(q[1] - p[1]) / l, -(q[0] - p[0]) / l], d = n[0] * p[0] + n[1] * p[1];
    planes.push({ n: [n[0], n[1], 0], d });
    for (const s of [1, -1]) { const m = Math.hypot(0.45 * n[0], 0.45 * n[1], 1); planes.push({ n: [0.45 * n[0] / m, 0.45 * n[1] / m, s / m], d: (0.025 + 0.45 * d) / m }); }
  });
  for (const s of [1, -1]) planes.push({ n: [0, 0, s], d: 0.075 });
  const tomb = S().poly([0, 0, 0], planes, shard(2.6, 6.8), { res: S().res * 1.3 });
  for (const f of tomb.faces) f.r = Math.abs(f.n[2]) > 0.5 ? 0.8 : 0.45;
  const body = sym([[0, 0.7], ...bez([0.06, 0.7], [0.12, 0.68], [0.12, 0.54], [0.05, 0.5], 5), [0.05, 0.46], [0.2, 0.42], [0.24, 0.3], [0.17, 0.06], [0.16, -0.3], [0.11, -0.5], [0.02, -0.5], [0, -0.32]]);
  plate([body], 0.02, G(1.3), 0.076, { rd: 0.006 });
  for (const k of [-1, 1]) ball([k * 0.035, 0.6, 0.088], 0.014, G(7));
  for (const [a, b] of [[[-0.26, 0.62], [0.06, 0.82]], [[-0.3, 0.1], [0.3, 0.5]], [[-0.18, -0.46], [0.22, -0.12]]]) line([[...a, 0.09], [...b, 0.09]], 0.012, G(7), 0.004);
  for (const y of [0.8, 0.22, -0.36]) {
    const w = hw(P, y) + 0.03, band = [[-w, y - 0.04], [w, y - 0.04], [w, y + 0.04], [-w, y + 0.04]];
    plate([band], 0.17);
    for (const dy of [-0.04, 0.04]) line([[-w, y + dy, 0.086], [w, y + dy, 0.086]], 0.009);
    for (const k of [-1, 1]) {
      ball([k * (w - 0.04), y, 0.09], 0.02);
      line(at(Array.from({ length: 9 }, (_, i) => { const t = i / 8, a = Math.PI * (0.5 + 1.6 * t) * k, r = 0.055 * (1 - 0.6 * t); return [k * (w + 0.02) + Math.cos(a) * r * k, y + Math.sin(a) * r]; }), 0.04), 0.012, forge, 0.006);
    }
  }
  gem([0, 0.9, 0.0], 0.06, jewel);
  blade([0, -0.62], [0, -0.7], 0.05, 0.3, gilded);
});

// ABSOLUTE ZERO: a hollow obsidian chalice rimed with frost; above it a gilt ring holds a vortex of dark mist spiralling in
// to a white-cold star.
crest('absolutezero', () => {
  const half = [[0, 0.14], [0.42, 0.14], ...bez([0.42, 0.14], [0.42, -0.1], [0.22, -0.2], [0.06, -0.24], 8).slice(1), [0.05, -0.34], [0.1, -0.38], [0.1, -0.43], [0.05, -0.46],
    ...bez([0.05, -0.47], [0.08, -0.55], [0.24, -0.57], [0.3, -0.62], 6), [0, -0.62]];
  const cup = sym(half);
  plate([cup], 0.14, obsidian);
  trim(loopOf(cup), 0.071, 0.011);
  S().ball([0, 0.14, 0], [0.38, 0.03, 0.065], black);
  line(loopOf(circ(0, 0, 1, 40)).map(([x, z]) => [x * 0.42, 0.15, z * 0.075]), 0.014);
  for (const k of [-1, 1]) for (const [x, y, ex, ey] of [[0.36, 0.06, 0.26, -0.08], [0.2, 0.08, 0.1, -0.14]])
    line([[k * x, y, 0.075], [k * ex, ey, 0.075]], 0.011, G(5), 0.004);
  for (const x of [-0.32, -0.16, 0, 0.16, 0.32]) crystal([x, 0.13, 0.04], [x * 0.85, 0.24 + 0.04 * (1 - Math.abs(x) * 2), 0.04], 0.03, 0.022, 0.3, ice);
  const O = [0, 0.56], R = 0.36;
  line(loopOf(circ(O[0], O[1], R + 0.04, 64)).map(([x, y]) => [x, y, 0]), 0.022, gilded, 0.022);
  for (let j = 0; j < 4; j++) {
    const arm = Array.from({ length: 22 }, (_, i) => { const t = i / 21, r = R * (1 - t) ** 0.9 + 0.02, a = j * Math.PI / 2 + 3.4 * t; return [O[0] + Math.cos(a) * r, O[1] + Math.sin(a) * r]; });
    puff([ribbon(arm, t => 0.07 * (1 - t) + 0.008)], 0.06, G(2.2), -0.01);
    line(at(arm.slice(0, -2), 0.03), t => 0.006 + 0.012 * t, G(6));
  }
  const spoke = (r, a) => [O[0] + Math.cos(a) * r, O[1] + Math.sin(a) * r, 0.04];
  for (let i = 0; i < 3; i++) blade(spoke(0.13, i * Math.PI / 3), spoke(0.13, i * Math.PI / 3 + Math.PI), 0.026, 0.5, G(7));
  ball([O[0], O[1], 0.04], 0.04, G(7));
});

// Icicles hung from a lumpy crust of ice dusted with rime, tips down; the origin is the crust.
bake('icicles', 0.02, s => {
  use(s);
  const g = s.grp(0.05);
  [[-0.12, -0.06, 0.18, 0.14, 0.0], [0.12, -0.08, 0.16, 0.13, -0.012], [0.02, 0.1, 0.18, 0.13, 0.01], [-0.2, 0.1, 0.11, 0.09, -0.008], [0.2, 0.09, 0.1, 0.1, -0.016], [0, 0, 0.12, 0.12, 0.022]]
    .forEach(([x, z, rx, rz, y]) => s.ball([x, y - 0.006, z], [rx, 0.03, rz], glacier, { ...g, bump: [0.01, 24] }));
  [[-0.1, 0.0, 0.06], [0.04, 0.12, 0.05], [-0.2, 0.1, 0.04]].forEach(([x, z, r]) => s.ball([x, 0.022, z], [r, 0.014, r * 0.8], rime));
  [[-0.27, -0.04, 0.3, 0.045], [-0.14, -0.18, 0.46, 0.05], [0.06, -0.2, 0.34, 0.045], [0.26, -0.08, 0.5, 0.055], [0.24, 0.16, 0.24, 0.04],
   [0.04, 0.22, 0.42, 0.05], [-0.2, 0.18, 0.32, 0.045], [0.0, 0.0, 0.62, 0.07], [0.14, 0.04, 0.16, 0.04]].forEach(([x, z, h, r], i) =>
    s.lathe([x, -0.024 - h, z], h, t => r * t ** 0.9 * (1 + 0.14 * Math.sin(t * 26 + i * 2.1)), glacier));
  for (let i = 0; i < 5; i++) { const a = i * TAU / 5 + 0.3, x = Math.cos(a) * 0.18, z = Math.sin(a) * 0.13; s.lathe([x, -0.1 - 0.04 * hash(i), z], 0.08 + 0.04 * hash(i), t => 0.03 * t, glacier); }
}, { smooth: 1.2 });

// Ice tomb: a faceted coffin of clear ice, struts of light at its edges and glassy streaks across open faces, so the
// frozen foe shows inside; dark-iron bands with filigree hold it shut, a rime crust at its foot.
bake('ice_tomb', 0.026, s => {
  use(s);
  const hex = [[0.3, 0], [0.16, 0.225], [-0.16, 0.225], [-0.3, 0], [-0.16, -0.225], [0.16, -0.225]];
  const k = y => 0.86 + 0.14 * Math.min(1, y / 0.86) - (y > 0.86 ? (y - 0.86) * 0.9 : 0), P = (i, y) => [hex[i % 6][0] * k(y), y, hex[i % 6][1] * k(y)];
  s.extrude([hex.map(([x, z]) => [x * 0.97, z * 0.97])], [0, 0.11, 0], 0.22, glacier, { ax: [[1, 0, 0], [0, 0, 1], [0, 1, 0]], rd: 0.02 });
  s.ball([0, 0.01, 0], [0.42, 0.04, 0.34], rime, { bump: [0.015, 18], res: 0.036 });
  for (let i = 0; i < 6; i++) {
    const [x, , z] = P(i, 0), o = 1 + 0.5 * hash(i + 3);
    crystal([x * 0.9, 0.02, z * 0.9], [x * (1.25 + 0.25 * hash(i)), 0.2 + 0.16 * hash(i + 1), z * (1.25 + 0.25 * hash(i))], 0.045 * o, 0.04 * o, 0.3, glacier);
  }
  for (let i = 0; i < 6; i++) s.tube([P(i, 0.12), P(i, 0.86), P(i, 1.0)], 0.022, 0.02, glacier);
  const top = [0, 1.15, 0], planes = [];
  for (let i = 0; i < 6; i++) {
    const a = P(i, 1.0), b = P(i + 1, 1.0), u = a.map((v, j) => b[j] - v), w = a.map((v, j) => top[j] - v);
    const n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], l = Math.hypot(...n) * Math.sign(n[0] * a[0] + n[2] * a[2]);
    planes.push({ n: n.map(v => v / l), d: (n[0] * a[0] + n[1] * (a[1] - 1.04) + n[2] * a[2]) / l });
  }
  planes.push({ n: [0, -1, 0], d: 0.04 });
  s.poly([0, 1.04, 0], planes, glacier);
  // Each pane: a pair of glassy glints, and rime flecks thick at the foot thinning upward.
  const pane = (i, u, y) => { const a = P(i, y), b = P(i + 1, y), f = b[0] < a[0] ? 1 - u : u; return a.map((v, q) => v + (b[q] - v) * f); };
  for (let i = 0; i < 6; i++) {
    const y = 0.62 + 0.12 * hash(i);
    s.stroke([pane(i, 0.18, y), pane(i, 0.5, y + 0.2)], 0.012, 0.008, { ...ghost, v: 0.5 });
    s.stroke([pane(i, 0.32, y - 0.06), pane(i, 0.56, y + 0.09)], 0.008, 0.006, { ...ghost, v: 0.4 });
    for (let n = 0; n < 55; n++) {
      const h = i * 97 + n, u = 0.06 + 0.88 * hash(h), yy = 0.13 + 0.8 * hash(h + 0.5) ** 2.4, a = TAU * hash(h + 0.25), l = 0.012 + 0.03 * hash(h + 0.75) * (1.2 - yy);
      const p = pane(i, u, yy), q = pane(i, Math.min(0.97, u + Math.cos(a) * l), yy + Math.sin(a) * l);
      s.stroke([p, q], 0.012 * (1.25 - yy), 0.005, rime);
    }
    for (let n = 0; n < 75; n++) {
      const h = i * 131 + n + 0.37, u = 0.05 + 0.85 * hash(h), yy = 0.24 + 0.7 * hash(h + 0.5), l = 0.025 + 0.035 * hash(h + 0.25);
      s.stroke([pane(i, u, yy), pane(i, Math.min(0.97, u + l * 0.6), yy + l)], 0.009, 0.006, glacier);
    }
  }
  for (const y of [0.3, 0.64, 0.96]) {
    s.tube([...Array.from({ length: 6 }, (_, i) => P(i, y)), P(0, y)].map(([x, yy, z]) => [x * 1.06, yy, z * 1.06]), 0.02, 0.02, darkIron);
    for (const sd of [-1, 1]) {
      const c = [sd * 0.155 * k(y) * 1.1, y, 0.225 * k(y) * 1.08];
      s.stroke(Array.from({ length: 10 }, (_, i) => { const t = i / 9, a = Math.PI * 2.2 * t, r = 0.05 * (1 - 0.7 * t); return [c[0] - sd * (0.02 + Math.cos(a) * r), y + 0.02 + Math.sin(a) * r, c[2]]; }), 0.009, 0.005, darkIron);
    }
  }
}, { smooth: 1.2 });
};
