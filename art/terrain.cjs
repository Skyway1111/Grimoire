// Ground tiles.
module.exports = ({ finish, material, glow, bake, TAU, upright, rotX, rotZ, mul3, slate, darkStone, soil, moss }) => {
// Causeway flagstones, grassy banks, basalt skirts sinking into the marsh.
const flag  = finish('wet', material(0x0d0f22, 0x19213a, 0x2c3a57, 0x475876, 0x6b7e9a, 0x9cabc0));
const flagB = finish('wet', material(0x110f24, 0x1e1c3a, 0x333154, 0x4d4b70, 0x716f92, 0xa09eb8));
const turf  = { ...finish('velvet', material(0x030814, 0x05111a, 0x091d23, 0x0f2c2f, 0x17413d, 0x23594b, 0x3a785e)), blade: { h: 0.075, w: 0.034 } };

const tuft  = { ...turf, blade: { h: 0.05, w: 0.011 } };
const sprig = { ...turf, blade: { h: 0.045, w: 0.012 } };
const lichen = finish('velvet', material(0x08121c, 0x10262a, 0x1b3d3a, 0x2d594a, 0x4a785a, 0x74a074));
const inlay = glow(0x3a2a14, 0x6e5220, 0xa8842e, 0xd8b84c);
const toned = (m, d) => ({ ...m, mod: () => d });

for (let v = 0; v < 5; v++) {
  // Flagstones in random ashlar: the tile split across its longer side into slabs of a few sizes, each with its own tone
  // and tilt, edges worn pale; the joints are soil gone to moss in places.
  bake('road' + v, 0.034, (s, b) => {
    s.box([0, -0.125, 0], [0.504, 0.07, 0.504], { ...soil, rf: (x, y, z) => Math.sin(8 * x + v) * Math.sin(7 * z - 2 * v) > 0.15 ? moss.r : null }, { res: 0.065 });
    const slabs = [], split = (x0, z0, x1, z1) => {
      const w = x1 - x0, h = z1 - z0, t = 0.36 + 0.28 * b.R();
      if (Math.max(w, h) < 0.3 || Math.max(w, h) < 0.56 && b.R() < 0.42) return slabs.push([x0, z0, x1, z1]);
      if (w >= h) { split(x0, z0, x0 + w * t, z1); split(x0 + w * t, z0, x1, z1); }
      else { split(x0, z0, x1, z0 + h * t); split(x0, z0 + h * t, x1, z1); }
    };
    // The waymark tile is a pinwheel round a square middle slab; the rest split freely.
    if (v === 3) [[-0.18, -0.18, 0.18, 0.18], [-0.5, -0.5, 0.18, -0.18], [0.18, -0.5, 0.5, 0.18], [-0.18, 0.18, 0.5, 0.5], [-0.5, -0.18, -0.18, 0.5]].forEach((r, i) => i ? split(...r) : slabs.push(r));
    else split(-0.5, -0.5, 0.5, 0.5);
    for (const [x0, z0, x1, z1] of slabs) {
      const mid = x0 < 0 && x1 > 0 && z0 < 0 && z1 > 0, worn = b.R(), lilac = worn < 0.13;
      const mat = { ...toned(lilac ? flagB : flag, (b.R() - 0.5) * 0.12 + 0.04), wear: { t: 0.22 } };
      const tilt = mid && v === 3 ? rotX(0) : mul3(rotX((b.R() - 0.5) * 0.05), rotZ((b.R() - 0.5) * 0.05));
      s.box([(x0 + x1) / 2, -0.035 + (mid && v === 3 ? 0 : (b.R() - 0.5) * 0.012), (z0 + z1) / 2], [(x1 - x0) / 2 - 0.008, 0.035, (z1 - z0) / 2 - 0.008], mat,
        { rd: 0.014, ax: tilt });
      if (worn > 0.84) s.ball([x0 + 0.04, -0.002, z0 + 0.04], [0.06, 0.008, 0.045], lichen, { res: 0.03 });
    }
    if (v % 2) s.ball([(b.R() - 0.5) * 0.8, -0.03, slabs[1][3]], [0.05 + b.R() * 0.04, 0.012, 0.02], sprig, { res: 0.022 });
    // The causeway's waymark: a gilt ring set in the middle slab.
    if (v === 3) {
      s.stroke(Array.from({ length: 25 }, (_, i) => [0.085 * Math.cos(i * TAU / 24), 0.002, 0.085 * Math.sin(i * TAU / 24)]), 0.006, 0.006, inlay, [0, 1, 0]);
      for (let i = 0; i < 4; i++) s.stroke([0.05, 0.12].map(r => [r * Math.cos(i * TAU / 4 + 0.785), 0.002, r * Math.sin(i * TAU / 4 + 0.785)]), 0.005, 0.002, inlay, [0, 1, 0]);
    }
    s.pre = (_, y) => y >= -0.15;
  });

  // Marsh lawn: one rolling sod of long grass with worn hollows, a stone or two breaking through.
  bake('bank' + v, 0.045, (s, b) => {
    s.box([0, -0.17, 0], [0.51, 0.09, 0.56], soil, { bump: [0.02, 11], res: 0.07 });
    s.box([0, -0.10, 0], [0.508, 0.03, 0.558], tuft, { bump: [0.022, 5 + v] });
    for (let i = 0; i < 3; i++)
      s.ball([b.R() * 0.7 - 0.35, -0.085, b.R() * 0.76 - 0.38], [0.13 + b.R() * 0.1, 0.03 + b.R() * 0.022, 0.13 + b.R() * 0.1], tuft);
    // A hummock of moss where the grass gives out.
    if (v !== 2) s.ball([b.R() * 0.6 - 0.3, -0.075, b.R() * 0.6 - 0.3], [0.1 + b.R() * 0.06, 0.028, 0.08 + b.R() * 0.05], { ...moss, mod: () => -0.08 }, { res: 0.035 });
    if (v === 1 || v === 3) {
      const x = b.R() * 0.6 - 0.3, z = b.R() * 0.6 - 0.3;
      s.rock([x, -0.055, z], [0.10, 0.06, 0.08], toned(darkStone, 0.16), { res: 0.03 });
      s.ball([x - 0.02, -0.01, z], [0.06, 0.016, 0.05], lichen, { res: 0.03 });
    }
    s.pre = (_, y) => y >= -0.21;
  });
}

// Split slate edging with a chipped corner and a lichen seam, its arrises worn pale.
bake('kerb', 0.023, (s, b) => {
  const cuts = [-0.50, -0.095, 0.112, 0.50];
  for (let i = 0; i < 3; i++) {
    const a = cuts[i]+0.005, e = cuts[i+1]-0.005, z = 0.063+b.R()*0.014;
    s.extrude([[[a,-0.061],[e-0.019,-0.056],[e,-0.031],[e,z-0.028],[e-0.038,z],[a+0.013,z-0.007],[a,0.011]]],
      [0,-0.029+b.R()*0.015,0], 0.115, { ...toned(i === 1 ? flagB : flag, 0.03+(b.R()-0.5)*0.12), wear: { t: 0.25 } }, { ax: upright, rd: 0.006, bump: [0.0035,19] });
  }
  s.ball([-0.094,-0.001,0.046], [0.034,0.021,0.041], lichen, { res: 0.014 });
  s.pre = (_, y) => y > -0.08;
});

// Shore: columnar basalt stepping down into the marsh under an overhanging lip of sod, the column heads worn pale and wet.
bake('shore', 0.045, (s, b) => {
  const basalt = { ...darkStone, wear: { t: 0.35 }, top: { min: 0.7, ...toned(slate, 0.1) } }, flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]];
  const hex = r => Array.from({ length: 6 }, (_, i) => [Math.cos(i * TAU / 6 + 0.5) * r, Math.sin(i * TAU / 6 + 0.5) * r]);
  const column = (x, z, r, top) => s.extrude([hex(r)], [x, (top - 0.75) / 2, z], top + 0.75, toned(basalt, 0.08 + (b.R() - 0.5) * 0.2), { ax: flat, rd: 0.012 });
  for (let row = 0; row < 3; row++)
    for (let i = 0; i < 7; i++) {
      if (row === 2 && b.R() < 0.55) continue;
      const r = 0.07 + b.R() * 0.016, x = (i - 3) * 0.148 + (row % 2) * 0.074 - 0.037 + (b.R() - 0.5) * 0.02;
      column(x, 0.06 + row * 0.115 + (b.R() - 0.5) * 0.02, r, [-0.13 - b.R() * 0.06, -0.22 - b.R() * 0.1, -0.33 - b.R() * 0.08][row]);
    }
  s.box([0, -0.1, -0.05], [0.5, 0.04, 0.1], tuft, { res: 0.036, bump: [0.02, 7] });
  for (let i = 0; i < 4; i++) {
    const x = b.R() - 0.5;
    s.tube([[x, -0.1, 0.06], [x + 0.02, -0.2 - b.R() * 0.12, 0.1]], 0.014, 0.005, lichen, { res: 0.026 });
  }
  s.pre = (_, y) => y > -0.6;
});

};
