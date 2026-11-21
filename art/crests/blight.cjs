// Blight crests, one per spell (towers.md), and the props its spells leave in the world.
module.exports = (kit, C) => {
const { crest, forge, gilded, pitch, jewel, bez, sym, circ, at, loopOf, ribbon, plate, puff, ring, ball, gem, trim, line, blade, G, steel, S } = C;
const { TAU, bake, bark, bronze, obsidian, toxic, material, finish } = kit;
// Bone that keeps its colour on a tinted crest: a solid's tint is lifted by its finish's metal, so ivory takes a polished one.
const ivory = finish('steel', material(0x16141f, 0x34303a, 0x625a58, 0x9a8f7f, 0xd3c7ab, 0xf3ecd6));
const P2 = (r, a, cx = 0, cy = 0) => [cx + Math.cos(a) * r, cy + Math.sin(a) * r];
// The kit's crystal has no side axis for an axis straight along Z: lean such a one a hair off it.
const crystal = (a, b, ...o) => C.crystal(a, Math.hypot(b[0] - a[0], b[1] - a[1]) < 1e-6 ? [b[0] + 1e-3, b[1], b[2]] : b, ...o);
// A limb in the crest plane: a cushioned ribbon along a spine, half-width w(t).
const limb = (sp, w, m = pitch, h = 0.12) => { puff([ribbon(sp, w)], h, m); return sp; };
// A drop of glowing ichor hanging from (x, y): a teardrop drawn out to its bead `len` below.
const drop = (x, y, len, r) => [...Array.from({ length: 13 }, (_, i) => P2(r, -Math.PI / 6 - i * Math.PI * 4 / 36, x, y - len + r)).reverse(), [x, y]];
const drip = (x, y, len, r = 0.034) => puff([drop(x, y, len, r)], 0.09, G(6.5), 0, { res: S().res * 0.9 });
// Deadwood: a spine made knotty, a little off its line at every step.
const gnarl = (sp, a = 0.014, k = 0) => sp.map(([x, y], i) => [x + a * Math.sin(i * 1.9 + k), y + a * Math.cos(i * 2.7 + k)]);

// OOZE TRENCH: a gnarled deadwood bough rising from a forged trench, weeping glowing ichor from every limb into the brimming trough.
crest('oozetrench', () => {
  line(loopOf(circ(0, 0.36, 0.5, 56)).map(([x, y]) => [x, y, -0.07]), 0.016);
  const trunk = limb(gnarl(bez([0.02, -0.52], [-0.18, -0.3], [0.16, -0.08], [0, 0.14], 16), 0.01), t => (0.075 + 0.08 * (1 - t) ** 3) * (1 + 0.12 * Math.sin(t * 37)), pitch, 0.18);
  const boughs = [
    [bez([0, 0.12], [-0.08, 0.42], [-0.4, 0.62], [-0.64, 0.52], 14), bez([-0.64, 0.52], [-0.8, 0.45], [-0.85, 0.32], [-0.8, 0.16], 8)],
    [bez([0, 0.12], [0.14, 0.46], [0.42, 0.68], [0.62, 0.58], 14), bez([0.62, 0.58], [0.77, 0.5], [0.8, 0.38], [0.75, 0.24], 8)],
  ].map(([a, b], i) => limb(gnarl([...a, ...b.slice(1)], 0.012, i * 2), t => (0.075 * (1 - 0.6 * t) + 0.01) * (1 + 0.14 * Math.sin(t * 41 + i)), pitch, 0.13));
  const stub = limb(gnarl(bez([0, 0.1], [0.04, 0.4], [-0.08, 0.6], [0.02, 0.8], 12), 0.012, 5), t => 0.055 * (1 - 0.45 * t) * (1 + 0.12 * Math.sin(t * 29)));
  for (const [x, y] of [[-0.05, 0.84], [0.02, 0.88], [0.08, 0.83]]) crystal([0.02, 0.78], [x, y], 0.022, 0.02, 0.3, pitch);
  const twigs = [[[-0.36, 0.58], [-0.42, 0.76], [-0.36, 0.84]], [[0.36, 0.63], [0.42, 0.8], [0.5, 0.85]], [[-0.18, 0.44], [-0.28, 0.36], [-0.3, 0.24]], [[0.2, 0.48], [0.3, 0.4], [0.32, 0.28]]];
  for (const tw of twigs) limb(bez(tw[0], tw[1], tw[1], tw[2], 8), t => 0.032 * (1 - t) + 0.003, pitch, 0.08);
  for (const sp of [stub, ...boughs]) for (const z of [0.066, -0.066]) line(at(sp.slice(1, -2), z), 0.018, G(6), 0.007);
  for (const z of [0.092, -0.092]) line(at(trunk.slice(2).reverse(), z), 0.016, G(6), 0.036);
  for (const [x, y] of [[-0.26, -0.56], [0.26, -0.57], [-0.06, -0.6]]) S().tube(at([[0.02, -0.46], [x * 0.6, -0.52], [x, y]]), 0.045, 0.022, pitch);
  // ichor: drips at every hanging tip and under each bough, a drop falling from each
  drip(-0.8, 0.2, 0.26, 0.058); drip(0.75, 0.28, 0.24, 0.058); drip(-0.31, 0.27, 0.18, 0.042); drip(0.33, 0.31, 0.18, 0.042);
  drip(-0.52, 0.56, 0.19, 0.044); drip(0.5, 0.62, 0.18, 0.044);
  for (const [x, y, r] of [[-0.8, -0.2, 0.042], [0.75, -0.12, 0.042], [-0.31, -0.04, 0.032], [0.33, 0.02, 0.032]]) drip(x, y + 2.6 * r, 2.6 * r, r);
  // the trench: a forged trough brimming with ichor
  const trough = [[-0.62, -0.5], [0.62, -0.5], [0.52, -0.65], [-0.52, -0.65]];
  plate([trough], 0.18, forge);
  trim(loopOf(trough), 0.092, 0.015);
  puff([[[-0.58, -0.5], [0.58, -0.5], [0.56, -0.54], [-0.56, -0.54]]], 0.2, G(6), 0, { res: S().res });
  puff([circ(0, -0.5, 1, 40).map(([x, y]) => [x * 0.56, -0.5 + (y + 0.5) * 0.06])], 0.2, G(5));
  gem([0, -0.585, 0.09], 0.045, jewel);
  drip(0.6, -0.52, 0.12, 0.03);
});

// PLAGUE CENSER: a pierced bone-and-brass censer hung on gilt chains, curling plumes billowing up and out of it.
crest('plaguecenser', () => {
  ring(0.07, 0.022, gilded, [0, 0.86, 0]);
  for (const [x, y] of [[-0.3, 0.06], [0, 0.46], [0.3, 0.06]]) {
    const top = [0, 0.79], n = Math.round(Math.hypot(x, y - top[1]) / 0.06);
    line(at([top, [x, y]], -0.01), 0.008);
    for (let i = 1; i < n; i++) ball([top[0] + (x - top[0]) * i / n, top[1] + (y - top[1]) * i / n, 0], 0.017);
  }
  // lid: a pierced brass dome with a finial
  const lid = sym([[0, 0.34], ...bez([0.06, 0.33], [0.2, 0.3], [0.3, 0.2], [0.3, 0.08], 8), [0.34, 0.06], [0.34, 0.02], [0, 0.02]]);
  puff([lid], 0.3, bronze);
  crystal([0, 0.32], [0, 0.46], 0.04, 0.04, 0.4, gilded);
  // bowl: bone, banded in brass, pierced with glowing holes
  const bowl = sym([[0, 0.02], [0.32, 0.02], ...bez([0.32, 0.02], [0.32, -0.18], [0.2, -0.34], [0, -0.36], 8).slice(1)]);
  puff([bowl], 0.4, ivory);
  for (const [y, w] of [[0.0, 0.35], [-0.14, 0.29]]) puff([[[-w, y + 0.022], [w, y + 0.022], [w, y - 0.022], [-w, y - 0.022]]], 0.42, bronze);
  for (const [x, y, r] of [[0, -0.25, 0.04], [-0.15, -0.22, 0.03], [0.15, -0.22, 0.03], [-0.22, -0.07, 0.026], [-0.075, -0.07, 0.026], [0.075, -0.07, 0.026], [0.22, -0.07, 0.026], [-0.13, 0.17, 0.024], [0.13, 0.17, 0.024], [0, 0.2, 0.026]])
    S().ball([x, y, 0.17 * Math.sqrt(Math.max(0.1, 1 - (x / 0.34) ** 2))], r, G(6.5));
  blade([0, -0.34], [0, -0.5], 0.04, 0.3, bronze);
  ball([0, -0.54, 0], 0.03, jewel);
  // the miasma: a cloud of melted lobes pouring from each side, its scalloped rim burning bright, wisps rolling into curls
  const curl = (x, y, r, a0, spin) => line(Array.from({ length: 16 }, (_, i) => { const t = i / 15, f = a0 + spin * t * 4.6; return [x + Math.cos(f) * r * (1 - 0.6 * t), y + Math.sin(f) * r * (1 - 0.6 * t), 0.05]; }), 0.026, G(6.5), 0.008);
  const lobes = [[0.36, -0.08, 0.08], [0.48, -0.02, 0.1], [0.62, 0.08, 0.12], [0.5, 0.22, 0.11], [0.7, 0.3, 0.11], [0.56, 0.42, 0.12], [0.4, 0.56, 0.09], [0.66, 0.58, 0.09], [0.44, -0.2, 0.07]];
  for (const k of [-1, 1]) {
    const L = lobes.map(([x, y, r]) => [k * x, y, r]), g = S().grp(0.04);
    for (const [x, y, r] of L) puff([circ(x, y, r, 28)], 0.12, G(3.5), -0.02, { ...g, res: S().res * 1.3 });
    for (const [x, y, r] of L) {
      const rim = circ(x, y, r, 40).filter(([u, v]) => L.every(([x2, y2, r2]) => (x2 === x && y2 === y) || Math.hypot(u - x2, v - y2) > r2 * 0.97));
      let run = [];
      for (const p of [...rim, null]) {
        if (p && (!run.length || Math.hypot(p[0] - run[run.length - 1][0], p[1] - run[run.length - 1][1]) < r * 0.2)) { run.push(p); continue; }
        if (run.length > 1) line(run.map(([u, v]) => [u, v, 0.03]), 0.018, G(6.5));
        run = p ? [p] : [];
      }
    }
    curl(k * 0.84, 0.1, 0.08, k > 0 ? Math.PI : 0, -k);
    curl(k * 0.36, 0.72, 0.07, -Math.PI / 2, k);
  }
});

// SPORE POD: a ribbed bulb glowing at its seams, rising from a knot of roots and loosing spores from its crown.
crest('sporepod', () => {
  const w = y => y < -0.3 || y > 0.66 ? 0 : 0.4 * Math.sin(Math.PI * ((y + 0.3) / 0.96) ** 0.8) ** 1.1;
  const ys = Array.from({ length: 25 }, (_, i) => -0.3 + 0.96 * i / 24), seams = [-1, -0.68, -0.24, 0.24, 0.68, 1];
  const glowAt = (x, y) => { const u = w(y) > 1e-3 ? x / w(y) : 0; let d = 9; for (const s of seams) d = Math.min(d, Math.abs(u - s)); return d; };
  for (let i = 0; i < 5; i++) {
    const s0 = seams[i] + 0.03, s1 = seams[i + 1] - 0.03;
    const gore = [...ys.map(y => [s0 * w(y), y]), ...ys.slice().reverse().map(y => [s1 * w(y), y])];
    puff([gore], [0.2, 0.36, 0.44, 0.36, 0.2][i], C.tone(C.sig, (nx, ny, nz, x, y) => 1.2 + 4.6 * Math.max(0, 1 - glowAt(x, y) / 0.2) ** 2), 0, { res: S().res * 1.1 });
  }
  for (const s of seams.slice(1, -1)) for (const z of [0.1, -0.1]) line(ys.slice(1, -1).map(y => [s * w(y), y, z * Math.sqrt(1 - s * s)]), 0.014, G(6.5), 0.014);
  trim(ys.map(y => [w(y), y]), 0.0, 0.014);
  trim(ys.map(y => [-w(y), y]), 0.0, 0.014);
  // crown: a pore and the spores it looses
  S().ball([0, 0.66, 0], [0.05, 0.04, 0.05], G(7));
  for (const [x, y, r] of [[0, 0.82, 0.032], [-0.14, 0.78, 0.022], [0.15, 0.86, 0.024], [-0.08, 0.93, 0.018], [0.27, 0.76, 0.016], [-0.26, 0.86, 0.015]]) S().ball([x, y, 0], r, G(6));
  // collar and roots
  ring(0.13, 0.022, gilded, [0, -0.3, 0], [[1, 0, 0], [0, 1, 0], [0, 0, 1]]);
  // a knot of roots under the collar, thin gnarled feelers fanning down from it, glowing at the veins
  const g = S().grp(0.03);
  for (const [x, y, r] of [[-0.08, -0.37, 0.06], [0.08, -0.38, 0.055], [0, -0.43, 0.05], [-0.13, -0.44, 0.035], [0.12, -0.45, 0.035]]) puff([circ(x, y, r, 20)], 0.12, pitch, 0, g);
  [[-0.1, -0.4, -2.5, 0.3], [-0.06, -0.44, -2.0, 0.26], [0, -0.46, -1.6, 0.2], [0.06, -0.44, -1.15, 0.26], [0.1, -0.4, -0.65, 0.3], [-0.14, -0.38, -2.9, 0.22], [0.14, -0.38, -0.25, 0.22]].forEach(([x, y, a, L], i) => {
    const pts = Array.from({ length: 10 }, (_, j) => { const t = j / 9, b = a + 0.5 * Math.sin(t * 3 + i) * t; return [x + Math.cos(a) * L * t + 0.02 * Math.sin(j * 2.1 + i), y + Math.sin(b) * L * t - 0.04 * t * t]; });
    limb(pts, t => 0.03 * (1 - t) + 0.004, pitch, 0.07);
    line(at(pts.slice(0, -2), 0.036), 0.007, G(5.5), 0.003);
  });
});

// VITRIOL VAT: a tilted obsidian alembic in a forged cradle, its acid lying level as it leans, incandescent drops falling from the beak.
crest('vitriolvat', () => {
  const tilt = -0.36, O = [-0.2, -0.1], Rb = 0.36, face = (x, y) => 0.17 * Math.sqrt(Math.max(0, 1 - (x * x + y * y) / (Rb * Rb))) + 0.008;
  const T = ([x, y, z]) => [O[0] + x * Math.cos(tilt) - y * Math.sin(tilt), O[1] + x * Math.sin(tilt) + y * Math.cos(tilt), z ?? 0];
  // the cradle
  const cradle = circ(...O, Rb + 0.035, 16, Math.PI * 1.15, Math.PI * 1.85);
  limb(cradle, t => 0.022 + 0.018 * Math.sin(Math.PI * t), forge, 0.1);
  S().tube(at([[O[0], O[1] - Rb - 0.05], [O[0], -0.6]]), 0.032, 0.026, forge);
  const foot = [[O[0] - 0.2, -0.58], [O[0] + 0.2, -0.58], [O[0] + 0.24, -0.65], [O[0] - 0.24, -0.65]];
  plate([foot], 0.12, forge);
  trim(loopOf(foot), 0.062, 0.011);
  ball([O[0], O[1] - Rb - 0.06, 0.03], 0.03);
  // the vessel, drawn upright then leaned: cucurbit, neck, helm and a long beak
  const body = circ(0, 0, Rb, 48).map(T);
  puff([body], 0.34, obsidian);
  trim(loopOf(body), 0.0, 0.016);
  for (const sx of [-0.55, 0.55]) line(Array.from({ length: 15 }, (_, i) => { const y = Rb * 0.94 * (i / 7 - 1), x = sx * Math.sqrt(Rb * Rb - y * y); return T([x, y, face(x, y)]); }), 0.009);
  line(Array.from({ length: 9 }, (_, i) => { const a = Math.PI * (0.58 + 0.3 * i / 8), x = Math.cos(a) * Rb * 0.74, y = Math.sin(a) * Rb * 0.74; return T([x, y, face(x, y) + 0.004]); }), 0.02, steel, 0.008);
  const neck = [[-0.09, 0.3], [0.09, 0.3], [0.08, 0.5], [-0.08, 0.5]].map(T);
  plate([neck], 0.16, obsidian);
  const helm = circ(0, 0.58, 1, 32).map(([x, y]) => [x * 0.24, 0.6 + (y - 0.58) * 0.15]).map(T);
  puff([helm], 0.24, obsidian);
  trim(loopOf(helm), 0.0, 0.013);
  for (const z of [0.085, -0.085]) line([T([-0.1, 0.33, z]), T([0.1, 0.33, z])], 0.016);
  const beak = bez(T([0.16, 0.6]), T([0.36, 0.56]), T([0.6, 0.49]), T([0.88, 0.4]), 12);
  puff([ribbon(beak, t => 0.042 * (1 - 0.6 * t) + 0.01)], 0.1, obsidian);
  for (const z of [0.045, -0.045]) line(at([beak[2], beak[9]], z), 0.007, gilded, 0.004);
  const lip = beak[beak.length - 1];
  // the acid, level whatever the tilt, glowing hottest at its surface
  const surf = O[1] + 0.03, acid = circ(...O, Rb * 0.86, 48).filter(([, y]) => y < surf);
  const L0 = acid[0], L1 = acid[acid.length - 1];
  puff([[...acid, [L1[0], surf], [L0[0], surf]]], 0.4, C.tone(C.sig, (nx, ny, nz, x, y) => 3 + 3.5 * Math.max(0, 1 + (y - surf) / 0.2)), 0, { res: S().res * 1.1 });
  for (const [x, y, r] of [[O[0] - 0.12, O[1] - 0.18, 0.03], [O[0] + 0.1, O[1] - 0.24, 0.022], [O[0] + 0.02, O[1] - 0.08, 0.018]]) S().ball([x, y, 0.2], r, G(7));
  // drops falling from the beak
  drip(lip[0], lip[1] - 0.01, 0.11, 0.032);
  for (const [y, r] of [[-0.12, 0.034], [-0.32, 0.038], [-0.54, 0.042]]) drip(lip[0], y + 2.8 * r, 2.8 * r, r);
});

// PUTREFACTION NEEDLE: a thorned emerald stiletto hanging point-down inside a twisted bone rib-cage.
crest('putrefactionneedle', () => {
  // ribs: four twisted pairs off a spine, widest at the heart
  S().tube(at([[0, 0.7], [0, -0.5]], -0.08), 0.03, 0.02, ivory);
  for (let i = 0; i < 9; i++) S().ball([0, 0.66 - i * 0.14, -0.08], [0.045, 0.03, 0.04], ivory);
  [[0.58, 0.36, 0.3], [0.38, 0.52, 0.38], [0.18, 0.6, 0.38], [-0.04, 0.54, 0.34], [-0.24, 0.4, 0.26]].forEach(([y, wd, dr]) => {
    for (const k of [-1, 1]) {
      const sp = bez([k * 0.03, y, -0.08], [k * wd * 0.8, y + 0.08, -0.04], [k * wd * 1.1, y - dr * 0.4, 0.06], [k * wd * 0.82, y - dr, 0.1], 14);
      S().tube(sp, t => 0.036 * (1 - 0.75 * t) + 0.008, 0, ivory);
      S().stroke(sp.slice(2, -1).map(([x, yy, z]) => [x, yy, z + 0.04 * (1 - 0.3)]), 0.008, 0.004, gilded);
    }
  });
  // the stiletto: gem pommel, gilt grip, thorned guard, an emerald blade with thorns up both edges
  gem([0, 0.86, 0.06], 0.06, jewel);
  S().tube(at([[0, 0.8], [0, 0.56]], 0.06), 0.032, 0.026, forge);
  for (const y of [0.76, 0.7, 0.64, 0.58]) line([[-0.034, y, 0.09], [0.034, y - 0.02, 0.09]], 0.009);
  for (const k of [-1, 1]) {
    const q = bez([0, 0.52], [k * 0.12, 0.56], [k * 0.22, 0.5], [k * 0.24, 0.38], 10);
    S().tube(at(q, 0.08), t => 0.03 * (1 - 0.7 * t) + 0.006, 0, gilded);
  }
  crystal([0, 0.52, 0.08], [0, -0.66, 0.08], 0.075, 0.04, 0.04, jewel);
  for (const [y, s] of [[0.38, 1], [0.24, -1], [0.1, 1], [-0.04, -1], [-0.18, 1], [-0.32, -1]]) {
    const hw = 0.075 * (y + 0.66) / 1.18;
    for (const k of [-1, 1]) blade([k * hw * 0.9, y, 0.08], [k * (hw + 0.07), y + 0.06, 0.08], 0.018, 0.25, k === s ? G(5.5) : G(4.5));
  }
  S().ball([0, -0.7, 0.08], [0.026, 0.034, 0.026], G(7));
});

// SPORE POD prop: a ribbed, glowing bulb on a knot of roots, origin at the ground. Grows from 0.35 to full size in game.
const flesh = finish('wax', material(0x140a1e, 0x2a1232, 0x461d46, 0x66305a, 0x8a4c6c, 0xb3767e));
bake('spore_pod', 0.02, s => {
  C.use(s);
  const H = 0.55, base = 0.06, w = t => 0.19 * Math.sin(Math.PI * Math.min(1, t) ** 0.75) ** 0.9 + 0.012;
  s.lathe([0, base, 0], H - base - 0.03, w, flesh);
  const rib = C.tone(toxic, (nx, ny, nz, x, y) => 0.6 + 2.2 * ((y - base) / (H - base)) ** 1.5);
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8, pts = Array.from({ length: 14 }, (_, j) => { const t = 0.05 + 0.88 * j / 13, r = w(t) + 0.006; return [Math.cos(a) * r, base + t * (H - base - 0.03), Math.sin(a) * r]; });
    s.tube(pts, t => 0.014 + 0.012 * Math.sin(Math.PI * t), 0.008, rib);
  }
  s.ball([0, H - 0.03, 0], [0.04, 0.03, 0.04], { ...toxic, v: 0.9 });
  for (let i = 0; i < 7; i++) {
    const a = i * TAU / 7 + 0.4, c = Math.cos(a), sn = Math.sin(a), r = 0.22 + 0.06 * (i % 2);
    s.tube([[c * 0.05, base + 0.02, sn * 0.05], [c * 0.13, 0.05, sn * 0.13], [c * (r - 0.05), 0.02, sn * (r - 0.05)], [c * r + sn * 0.03, 0.0, sn * r - c * 0.03]], 0.03, 0.01, bark);
  }
  s.ball([0, base, 0], [0.12, 0.055, 0.12], bark);
});
};
