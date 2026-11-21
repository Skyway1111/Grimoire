// Ground tiles.
module.exports = ({ finish, material, glow, bake, block, TAU, upright, slate, darkStone, road, soil, moss, pine, canopy, vesperLeaf, bark, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, bone, blue, enamel, dark }) => {
// Causeway flagstones, grassy banks, cliff skirts sinking into the marsh.
const flag  = finish('wet', material(0x11151f, 0x1c2230, 0x283041, 0x363f53, 0x475268, 0x5c677d));
const flagB = finish('wet', material(0x14131c, 0x201f2b, 0x2c2b39, 0x3a3848, 0x4b495b, 0x605d70));
const turf  = { ...finish('velvet', material(0x050d12, 0x08171b, 0x0d2524, 0x15362e, 0x204a37, 0x305f41, 0x46784c)), blade: { h: 0.075, w: 0.034 } };
const cliff = finish('wet', material(0x04070d, 0x090f18, 0x101a25, 0x1a2633, 0x263443));
const petal = finish('cloth', material(0x2a0f26, 0x4f1d3e, 0x7a3256, 0xa8516c, 0xd27e86));
const amber = material(0x2b1408, 0x55270d, 0x8a4314, 0xc06a22, 0xe8a04a);

const tuft  = { ...turf, blade: { h: 0.11, w: 0.014 } };
const sprig = { ...turf, blade: { h: 0.045, w: 0.012 } };
const lichen = finish('velvet', material(0x0c1a1e, 0x16302e, 0x24493c, 0x3b6648, 0x5d8757, 0x8aa86c));
const inlay = glow(0x3a2a14, 0x6e5220, 0xa8842e, 0xd8b84c);
const toned = (m, d) => ({ ...m, mod: (x, y, z) => d + 0.05 * Math.sin(31 * x + 17 * z) });

for (let v = 0; v < 5; v++) {
  // Flagstones: a jittered 3x3 of worn slabs, some merged into long stones, each its own tone and tilt; moss in the seams.
  bake('road' + v, 0.036, (s, b) => {
    s.box([0, -0.125, 0], [0.504, 0.085, 0.504], soil, { res: 0.06 });
    const cut = [-0.5, -0.17 + (b.R() - 0.5) * 0.09, 0.17 + (b.R() - 0.5) * 0.09, 0.5];
    for (let j = 0; j < 3; j++) {
      const shift = (b.R() - 0.5) * 0.12, xs = [-0.5, -0.17 + shift, 0.17 + shift, 0.5];
      for (let i = 0; i < 3; i++) {
        const wide = i < 2 && b.R() < 0.28, x0 = xs[i], x1 = xs[wide ? ++i + 1 : i + 1];
        const worn = b.R(), mat = toned(worn < 0.22 ? flagB : flag, (b.R() - 0.5) * 0.24 + 0.05);
        s.box([(x0 + x1) / 2, -0.05 + b.R() * 0.022, (cut[j] + cut[j + 1]) / 2], [(x1 - x0) / 2 - 0.014, 0.05, (cut[j + 1] - cut[j]) / 2 - 0.014], mat,
          { bump: [0.006, 14], rd: 0.028, ax: [[1, 0, (b.R() - 0.5) * 0.05], [0, 1, 0], [0, 0, 1]] });
        if (worn > 0.86) s.ball([x0 + 0.03, -0.004, cut[j] + 0.03], [0.07, 0.012, 0.05], lichen, { res: 0.03 });
      }
    }
    if (v % 2) s.ball([(b.R() - 0.5) * 0.8, -0.03, cut[1 + (v >> 1) % 2]], [0.05 + b.R() * 0.04, 0.012, 0.02], sprig, { res: 0.022 });
    if (v === 3) s.torus([0.02, 0.004, -0.01], 0.09, 0.006, inlay, { res: 0.014 });
    s.pre = (_, y) => y >= -0.15;
  });

  // Marsh lawn: one rolling sod of long grass with worn hollows, a stone or two breaking through.
  bake('bank' + v, 0.036, (s, b) => {
    s.box([0, -0.17, 0], [0.51, 0.09, 0.56], soil, { bump: [0.02, 11], res: 0.07 });
    s.box([0, -0.10, 0], [0.508, 0.03, 0.558], tuft, { bump: [0.022, 5 + v] });
    for (let i = 0; i < 3; i++)
      s.ball([b.R() * 0.7 - 0.35, -0.085, b.R() * 0.76 - 0.38], [0.13 + b.R() * 0.1, 0.03 + b.R() * 0.022, 0.13 + b.R() * 0.1], tuft);
    if (v === 1 || v === 3) {
      const x = b.R() * 0.6 - 0.3, z = b.R() * 0.6 - 0.3;
      s.rock([x, -0.055, z], [0.10, 0.06, 0.08], toned(darkStone, 0.16), { res: 0.03 });
      s.ball([x - 0.02, -0.01, z], [0.06, 0.016, 0.05], lichen, { res: 0.03 });
    }
    s.pre = (_, y) => y >= -0.21;
  });
}

// Split slate edging with a chipped corner and a lichen seam.
bake('kerb', 0.023, (s, b) => {
  const cuts = [-0.50, -0.095, 0.112, 0.50];
  for (let i = 0; i < 3; i++) {
    const a = cuts[i]+0.005, e = cuts[i+1]-0.005, z = 0.063+b.R()*0.014;
    s.extrude([[[a,-0.061],[e-0.019,-0.056],[e,-0.031],[e,z-0.028],[e-0.038,z],[a+0.013,z-0.007],[a,0.011]]],
      [0,-0.029+b.R()*0.015,0], 0.115, toned(i === 1 ? flagB : flag, 0.03+(b.R()-0.5)*0.12), { ax: upright, rd: 0.006, bump: [0.0035,19] });
  }
  s.ball([-0.094,-0.001,0.046], [0.034,0.021,0.041], lichen, { res: 0.014 });
  s.pre = (_, y) => y > -0.08;
});

// Shore: a stepped face of dark basalt columns under an overhanging lip of sod.
bake('shore', 0.05, (s, b) => {
  for (let i = 0; i < 7; i++) {
    const x = (i - 3) * 0.16 + (b.R() - 0.5) * 0.05, z = 0.02 + b.R() * 0.1, h = 0.45 + b.R() * 0.3;
    s.rock([x, -0.12 - h * 0.5, z], [0.1 + b.R() * 0.05, h * 0.55, 0.12 + b.R() * 0.05], toned(cliff, 0.1 + (b.R() - 0.5) * 0.3));
  }
  s.box([0, -0.1, -0.02], [0.5, 0.04, 0.1], tuft, { res: 0.036, bump: [0.02, 7] });
  for (let i = 0; i < 4; i++) {
    const x = b.R() - 0.5;
    s.tube([[x, -0.1, 0.08], [x + 0.02, -0.22 - b.R() * 0.14, 0.15]], 0.016, 0.006, lichen, { res: 0.026 });
  }
});

};
