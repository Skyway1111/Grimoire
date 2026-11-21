// Link crests, one per spell (towers.md), and the props Link's spells stand on the battlefield.
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, crimson, moss, dark, material, metal, glow, finish, bake } = kit;
const arc = (cx, cy, r, a0, a1, n = 24) => Array.from({ length: n }, (_, i) => [cx + Math.cos(a0 + (a1 - a0) * i / (n - 1)) * r, cy + Math.sin(a0 + (a1 - a0) * i / (n - 1)) * r]);
const blood = { ...glow(0x2a0408, 0x6a0a16, 0xb3162a, 0xe8384a, 0xff9a90), v: 0.62 };
const stone = { ...slate, b: 0.34 }, marble = { ...nacre, b: -0.12 };
const pow = (v, e) => Math.sign(v) * Math.abs(v) ** e;
// Wire wrapped round a slab: a rounded rectangle hw wide and hd deep about (cx, cy), tilted by `slope`.
const wrap = (cx, cy, hw, hd, slope, r, m) => S().stroke(Array.from({ length: 49 }, (_, i) => { const t = i / 48 * TAU, x = hw * pow(Math.cos(t), 0.3); return [cx + x, cy + slope * x, hd * pow(Math.sin(t), 0.3)]; }), r, r, m);

// LINK: endless knot of flat forged ribbon, bronze-edged with a glowing inlay, one strand passing over the other,
// golden threads radiating from it to six bound beads.
crest('fatetether', () => {
  const knot = (t0, t1, n = 30) => Array.from({ length: n }, (_, i) => {
    const t = t0 + (t1 - t0) * i / (n - 1), d = 1 + Math.sin(t) ** 2;
    return [0.62 * Math.cos(t) / d, 0.62 * Math.sin(t) * Math.cos(t) / d * 1.65];
  });
  const band = (sp, z) => {
    plate([ribbon(sp, () => 0.075)], 0.08, forge, z, { rd: 0.016 });
    for (const f of [0.044, -0.044]) {
      line(at(sp, z + f), 0.02, G(6));
      for (const k of [-1, 1]) line(at(ribbon(sp, () => 0.064 * k).slice(0, sp.length), z + f * 0.95), 0.009, bronze);
    }
  };
  const h = Math.PI / 2;
  for (const [a, b] of [[[0, 0.12], [0, 0.66]], [[0, -0.12], [0, -0.66]], [[0.5, 0.18], [0.66, 0.62]], [[0.5, -0.18], [0.66, -0.62]], [[-0.5, 0.18], [-0.66, 0.62]], [[-0.5, -0.18], [-0.66, -0.62]]]) {
    const m = [(a[0] + b[0]) / 2 + 0.03 * Math.sign(b[1]), (a[1] + b[1]) / 2];
    line(at(bez(a, m, m, b, 8), -0.05), 0.013, gilded, 0.008);
    S().ball([b[0], b[1], -0.04], 0.042, G(6));
    line(loopOf(circ(b[0], b[1], 0.06, 16)).map(([x, y]) => [x, y, -0.04]), 0.009);
  }
  band(knot(-h - 0.06, h - 0.38), -0.02);
  band(knot(h + 0.38, 3 * h + 0.06), -0.02);
  band(knot(h - 0.5, h + 0.5, 12), 0.04);
  gem([0, 0, 0.1], 0.08);
  line(loopOf(circ(0, 0, 0.1, 24)).map(([x, y]) => [x, y, 0.09]), 0.010);
});

// Faceless quarry-stone bust, a Cycladic idol of flat-cut planes on a forged dais, blindfolded and bound in glowing
// wire and pierced through the heart by a jewelled pin.
crest('quarryeffigy', () => {
  const torso = sym([[0, -0.08], [0.1, -0.08], [0.12, -0.17], [0.34, -0.2], [0.46, -0.3], [0.45, -0.6], [0, -0.6]]);
  const head = Array.from({ length: 40 }, (_, i) => { const a = i * TAU / 40, c = pow(Math.cos(a), 0.6), q = pow(Math.sin(a), 0.6); return [0.2 * c * (q < 0 ? 1 + 0.25 * q : 1), 0.31 + 0.26 * q]; });
  plate([torso], 0.2, marble, 0, { rd: 0.045 });
  plate([head], 0.22, marble, 0, { rd: 0.05 });
  plate([[[-0.08, 0.1], [0.08, 0.1], [0.08, -0.12], [-0.08, -0.12]]], 0.16, marble, 0, { rd: 0.03 });
  line([[0, 0.38, 0.115], [0, 0.22, 0.13]], 0.026, marble, 0.034);
  line([[-0.12, 0.39, 0.112], [0, 0.41, 0.118], [0.12, 0.39, 0.112]], 0.018, stone);
  const dais = [[-0.52, -0.72], [0.52, -0.72], [0.47, -0.6], [-0.47, -0.6]];
  plate([dais], 0.16);
  trim(loopOf(dais), 0.082, 0.012);
  const wire = G(6.5);
  wrap(0, 0.32, 0.205, 0.122, 0, 0.02, wire);
  wrap(0, 0.17, 0.19, 0.122, -0.38, 0.016, wire);
  wrap(0, -0.04, 0.085, 0.092, 0, 0.016, wire);
  wrap(0, -0.38, 0.44, 0.112, 0.5, 0.018, wire);
  wrap(0, -0.38, 0.44, 0.112, -0.5, 0.018, wire);
  wrap(0, -0.54, 0.455, 0.112, 0, 0.016, wire);
  line([[0.5, 0.06, 0.22], [0.08, -0.34, 0.06]], 0.014, steel, 0.006);
  gem([0.5, 0.06, 0.22], 0.05);
  ring(0.07, 0.014, G(6), [0.08, -0.32, 0.112]);
});

// Standing stone split by a zigzag fissure of light, the same rune graven on both halves, on a dais set with two gems.
crest('twinwaystone', () => {
  const L = [[-0.27, -0.6], [-0.27, -0.1], [-0.27, 0.4], [-0.21, 0.67], [-0.11, 0.81], [0, 0.86]];
  const R = [[0.27, -0.6], [0.28, -0.2], [0.26, 0.36], [0.22, 0.63], [0.13, 0.8], [0, 0.86]];
  const crack = [[0.01, -0.6], [-0.04, -0.38], [0.05, -0.17], [-0.03, 0.04], [0.05, 0.24], [-0.05, 0.44], [0.03, 0.65], [0, 0.86]];
  const shift = (P, dx, a) => P.map(([x, y]) => { const c = Math.cos(a), s = Math.sin(a), u = x, v = y + 0.6; return [u * c - v * s + dx, u * s + v * c - 0.6]; });
  const left = shift([...L, ...crack.slice().reverse()], -0.05, 0.035), right = shift([...crack, ...R.slice().reverse()], 0.05, -0.035);
  for (const half of [left, right]) {
    plate([half], 0.18, stone);
    trim(loopOf(half), 0.092, 0.014);
  }
  plate([ribbon(crack, () => 0.07)], 0.08, hot);
  line(at(crack, 0.05), 0.016, G(7));
  for (const k of [-1, 1]) for (const z of [0.095, -0.095]) {
    const x = k * 0.165, y = 0.12;
    line(loopOf([[x, y + 0.13], [x + 0.08, y], [x, y - 0.13], [x - 0.08, y]]).map(([a, b]) => [a, b, z]), 0.016, G(5.5));
    S().ball([x, y, z], 0.026, G(6.5));
  }
  const dais = [[-0.58, -0.74], [0.58, -0.74], [0.5, -0.6], [-0.5, -0.6]];
  plate([dais], 0.18);
  trim(loopOf(dais), 0.092, 0.012);
  for (const k of [-1, 1]) gem([k * 0.43, -0.67, 0.09], 0.045);
});

// Tuning fork strung like a lyre with copper strings, sound rippling from both prongs.
crest('sympatheticchime', () => {
  const Ro = 0.3, Ri = 0.16, top = 0.66;
  const fork = [...arc(0, 0, Ro, Math.PI, TAU, 18), [Ro, top], ...arc((Ro + Ri) / 2, top, (Ro - Ri) / 2, 0, Math.PI, 8).slice(1, -1), [Ri, top], ...arc(0, 0, Ri, TAU, Math.PI, 14), [-Ri, top], ...arc(-(Ro + Ri) / 2, top, (Ro - Ri) / 2, 0, Math.PI, 8).slice(1, -1), [-Ro, top]];
  plate([fork], 0.1);
  trim(loopOf(fork), 0.052, 0.016);
  const stem = [[-0.045, -0.29], [0.045, -0.29], [0.035, -0.7], [-0.035, -0.7]];
  plate([stem], 0.08);
  trim(loopOf(stem), 0.042, 0.01);
  gem([0, -0.76, 0], 0.07);
  for (const z of [0.052, -0.052]) line(at(arc(0, 0, (Ro + Ri) / 2, Math.PI + 0.25, TAU - 0.25, 16), z), 0.016, G(5.5));
  line([[-Ri, 0.56, 0], [Ri, 0.56, 0]], 0.018, forge);
  for (const x of [-0.08, 0, 0.08]) line([[x, 0.56, 0], [x, -0.12, 0]], 0.008, { ...bronze, b: 0.25 });
  for (const k of [-1, 1]) {
    ball([k * (Ro + Ri) / 2, top + 0.08, 0], 0.03);
    for (const [r, s, g] of [[0.42, 0.42, 6.5], [0.56, 0.38, 5.5], [0.7, 0.32, 4.5]])
      S().stroke(at(arc(0, 0.36, r, k > 0 ? -s : Math.PI - s, k > 0 ? s : Math.PI + s, 16)), t => 0.004 + 0.022 * Math.sin(Math.PI * t), 0, G(g));
  }
});

// Crimson-and-gold noose holding a balanced scale; a thread of blood ties the light pan to the heavy one.
crest('martyrsknot', () => {
  // Rope: two strands twisting round a path, crimson and gold.
  const rope = (P, r, w = 0.016) => {
    const n = P.length;
    for (const [k, m] of [[0, crimson], [Math.PI, gilded]]) S().stroke(P.map((p, i) => {
      const a = P[Math.max(0, i - 1)], b = P[Math.min(n - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, ph = i * 1.1 + k;
      return [p[0] - (b[1] - a[1]) / l * r * Math.cos(ph), p[1] + (b[0] - a[0]) / l * r * Math.cos(ph), r * Math.sin(ph)];
    }), w, w, m);
  };
  rope(loopOf(circ(0, 0.71, 0.15, 40, -Math.PI / 2).map(([x, y]) => [x, 0.71 + (y - 0.71) * 1.15])), 0.018);
  line([[0, 0.56], [0, 0.32]], 0.022, crimson);
  for (let i = 0; i < 5; i++) S().torus([0, 0.51 - i * 0.04, 0], 0.045, 0.018, i % 2 ? gilded : crimson);
  const beam = [[-0.66, 0.22], [0.66, 0.22], [0.66, 0.28], [0.08, 0.3], [0, 0.34], [-0.08, 0.3], [-0.66, 0.28]];
  plate([beam], 0.1);
  trim(loopOf(beam), 0.052, 0.012);
  gem([0, 0.26, 0.06], 0.06);
  for (const k of [-1, 1]) {
    ball([k * 0.7, 0.25, 0], 0.04);
    const pan = [...arc(k * 0.6, -0.36, 0.21, Math.PI, TAU, 16).map(([x, y]) => [x, -0.36 + (y + 0.36) * 0.45]), [k * 0.6 + 0.21, -0.34], [k * 0.6 - 0.21, -0.34]];
    plate([pan], 0.12);
    trim(loopOf(pan), 0.062, 0.012);
    for (const dx of [-0.19, 0, 0.19]) line([[k * 0.62, 0.22, dx ? -0.02 : 0.02], [k * 0.6 + dx, -0.35, dx ? -0.02 : 0.02]], 0.008, steel);
  }
  S().ball([-0.6, -0.3, 0.02], [0.05, 0.07, 0.05], blood);
  crystal([0.6, -0.18], [0.6, -0.36], 0.08, 0.06, 0.4, blood);
  S().stroke(at(bez([-0.6, -0.44], [-0.5, -0.86], [0.5, -0.86], [0.6, -0.44], 20)), t => 0.006 + 0.012 * Math.sin(Math.PI * t), 0, blood);
  S().ball([0, -0.76, 0.02], [0.05, 0.065, 0.04], blood);
});

// ---------------------------------------------------------------- props (untinted; origin on the ground, facing +Z)
// Rounded-rectangle loop hw wide and hd deep about height cy, tilted by `slope`: a band of wire round a slab.
const band = (s, cy, hw, hd, slope, r, m, cx = 0) => s.tube(Array.from({ length: 41 }, (_, i) => { const t = i / 40 * TAU, x = hw * pow(Math.cos(t), 0.3); return [cx + x, cy + slope * x, hd * pow(Math.sin(t), 0.3)]; }), r, r, m, { res: 0.012 });

// The Quarry Effigy's doll: a crude, faceless idol of flat-cut quarry stone, blindfolded and bound in glowing gold wire.
bake('effigy', 0.022, s => {
  const rough = { ...slate, b: 0.1 }, o = { rd: 0.03, bump: [0.01, 24] }, slab = (P, z, d, m = rough) => s.extrude([P], [0, 0, z], d, m, o);
  s.rock([0, 0.05, 0], [0.24, 0.06, 0.2], { ...darkStone, b: 0.04 });
  slab([[-0.15, 0.04], [-0.02, 0.04], [0, 0.14], [0.02, 0.04], [0.15, 0.04], [0.16, 0.32], [-0.16, 0.32]], 0, 0.2);
  slab(sym([[0, 0.3], [0.16, 0.3], [0.2, 0.5], [0.21, 0.6], [0.15, 0.66], [0.05, 0.68], [0, 0.68]]), 0, 0.22);
  for (const k of [-1, 1]) slab([[k * 0.2, 0.64], [k * 0.28, 0.6], [k * 0.29, 0.33], [k * 0.21, 0.34]], 0.01, 0.13);
  slab([[-0.05, 0.66], [0.05, 0.66], [0.05, 0.72], [-0.05, 0.72]], 0, 0.12);
  const head = Array.from({ length: 32 }, (_, i) => { const a = i * TAU / 32, c = pow(Math.cos(a), 0.6), q = pow(Math.sin(a), 0.6); return [0.1 * c * (q < 0 ? 1 + 0.22 * q : 1), 0.82 + 0.12 * q]; });
  slab(head, 0.005, 0.18);
  s.box([0, 0.8, 0.095], [0.012, 0.045, 0.012], rough, { rd: 0.008 });
  s.box([0, 0.86, 0.093], [0.07, 0.01, 0.01], rough, { rd: 0.006 });
  const wire = { ...gold, v: 0.62 };
  band(s, 0.835, 0.104, 0.098, 0, 0.011, wire);
  band(s, 0.77, 0.096, 0.098, -0.4, 0.009, wire);
  band(s, 0.69, 0.055, 0.065, 0, 0.009, wire);
  band(s, 0.52, 0.2, 0.116, 0.6, 0.01, wire);
  band(s, 0.52, 0.2, 0.116, -0.6, 0.01, wire);
  band(s, 0.36, 0.17, 0.116, 0, 0.01, wire);
  for (const k of [-1, 1]) for (const y of [0.56, 0.47, 0.38]) band(s, y, 0.045, 0.07, 0.25 * k, 0.008, wire, k * 0.25);
  s.torus([0, 0.52, 0.115], 0.03, 0.009, { ...gold, v: 0.9 }, { ax: upright, res: 0.012 });
}, { smooth: 1.2 });

// The Twin Waystone's far marker: a standing stone split down a zigzag seam that glows amber, a tile rune on each half.
bake('waystone', 0.026, s => {
  const rough = { ...slate, b: 0.04 }, bump = [0.01, 16];
  const L = [[-0.25, 0], [-0.26, 0.4], [-0.24, 0.7], [-0.17, 0.9], [-0.08, 1.0], [0, 1.03]];
  const R = [[0.25, 0], [0.27, 0.36], [0.25, 0.68], [0.19, 0.88], [0.1, 0.99], [0, 1.03]];
  const crack = [[0.02, 0], [-0.03, 0.18], [0.04, 0.36], [-0.03, 0.55], [0.04, 0.74], [-0.03, 0.9], [0, 1.03]];
  // Each half leans out from the seam; its rune is set in its own front face.
  const half = (P, dx, a) => {
    const U = [Math.cos(a), Math.sin(a), 0], V = [-Math.sin(a), Math.cos(a), 0], to = ([u, v], z) => [dx + U[0] * u + V[0] * v, U[1] * u + V[1] * v, z];
    s.extrude([P], [dx, 0, 0], 0.2, rough, { ax: [U, V, [0, 0, 1]], rd: 0.035, bump });
    const x = Math.sign(dx) * 0.14, y = 0.56;
    for (const z of [0.11, -0.11]) s.tube(loopOf([[x, y + 0.1], [x + 0.055, y], [x, y - 0.1], [x - 0.055, y]]).map(p => to(p, z)), 0.012, 0.012, { ...gold, v: 0.3 }, { res: 0.012 });
  };
  half([...L, ...crack.slice().reverse()], -0.035, 0.025);
  half([...crack, ...R.slice().reverse()], 0.035, -0.025);
  s.extrude([ribbon(crack, () => 0.07)], [0, 0, 0], 0.12, { ...gold, v: 0.3 });
  for (const z of [-0.1, 0.1]) s.tube(crack.map(([x, y]) => [x, y, z * 0.9]), 0.013, 0.013, { ...gold, v: 0.45 }, { res: 0.012 });
  s.rock([0.22, 0.04, 0.16], [0.08, 0.05, 0.07], darkStone);
  s.rock([-0.24, 0.03, -0.14], [0.07, 0.04, 0.06], darkStone);
  s.ball([-0.12, 0.02, 0.14], [0.12, 0.03, 0.08], moss, { res: 0.03 });
}, { smooth: 1.2 });
};
