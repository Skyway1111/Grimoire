// Ground tiles, flora, trees and small props.
module.exports = ({ material, bake, block, TAU, upright, slate, darkStone, road, soil, moss, pine, canopy, vesperLeaf, bark, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, bone, blue, enamel, dark }) => {
// Causeway flagstones, grassy banks, cliff skirts sinking into the marsh.
const flag  = material(0x11151f, 0x1c2230, 0x283041, 0x363f53, 0x475268, 0x5c677d);
const flagB = material(0x14131c, 0x201f2b, 0x2c2b39, 0x3a3848, 0x4b495b, 0x605d70);
const turf  = { ...material(0x050d12, 0x08171b, 0x0d2524, 0x15362e, 0x204a37, 0x305f41, 0x46784c), blade: { h: 0.075, w: 0.034 } };
const cliff = material(0x04070d, 0x090f18, 0x101a25, 0x1a2633, 0x263443);
const petal = material(0x2a0f26, 0x4f1d3e, 0x7a3256, 0xa8516c, 0xd27e86);
const amber = material(0x2b1408, 0x55270d, 0x8a4314, 0xc06a22, 0xe8a04a);

for (let v = 0; v < 5; v++) {
  bake('road' + v, 0.058, (s, b) => {
    s.box([0, -0.125, 0], [0.504, 0.095, 0.504], soil);
    const sx = (b.R() - 0.5) * 0.18, sz = (b.R() - 0.5) * 0.18;
    for (const [x0, x1] of [[-0.5, sx], [sx, 0.5]])
      for (const [z0, z1] of [[-0.5, sz], [sz, 0.5]]) {
        const split = b.R() < 0.3, cut = x0 + (x1 - x0) * (0.4 + b.R() * 0.2);
        for (const [a, c] of split ? [[x0, cut], [cut, x1]] : [[x0, x1]])
          s.box([(a + c) / 2, -0.052 + b.R() * 0.018, (z0 + z1) / 2], [(c - a) / 2 - 0.02, 0.05, (z1 - z0) / 2 - 0.02],
            b.R() < 0.25 ? flagB : flag, { bump: [0.007, 9], rd: 0.035 });
      }
    if (v % 2 === 0) s.ball([sx + (b.R() - 0.5) * 0.5, -0.012, sz], [0.09, 0.02, 0.05], turf, { res: 0.05 });
    s.pre = (_, y) => y >= -0.15;
  });

  bake('bank' + v, 0.07, (s, b) => {
    s.box([0, -0.17, 0], [0.51, 0.10, 0.56], soil, { bump: [0.02, 11] });
    for (let i = 0; i < 6; i++)
      s.ball([b.R() * 0.8 - 0.4, -0.085 + b.R() * 0.02, b.R() * 0.84 - 0.42],
        [0.16 + b.R() * 0.12, 0.035 + b.R() * 0.03, 0.16 + b.R() * 0.12], turf, { res: 0.06 });
    if (v === 1 || v === 3) s.rock([b.R() * 0.6 - 0.3, -0.06, b.R() * 0.6 - 0.3], [0.09, 0.06, 0.08], darkStone);
    const bloom = v === 2 ? amber : petal;
    for (let i = 0; i < (v % 3 === 0 ? 5 : 1); i++) {
      const x = b.R() * 0.7 - 0.35, z = b.R() * 0.7 - 0.35, h = 0.06 + b.R() * 0.06;
      s.tube([[x, -0.05, z], [x, h, z]], 0.008, 0.006, turf, { res: 0.02 });
      s.ball([x, h + 0.012, z], [0.03, 0.018, 0.03], bloom, { res: 0.018 });
    }
    s.pre = (_, y) => y >= -0.21;
  });
}

bake('kerb', 0.07, (s, b) => {
  for (let i = 0; i < 3; i++)
    s.box([(i - 1) * 0.333, -0.035 + b.R() * 0.02, (b.R() - 0.5) * 0.03], [0.158, 0.06, 0.066], i === 1 ? flagB : flag, { bump: [0.008, 12], rd: 0.03 });
  s.pre = (_, y) => y > -0.08;
});

bake('shore', 0.075, (s, b) => {
  for (let i = 0; i < 7; i++) {
    const x = (i - 3) * 0.16 + (b.R() - 0.5) * 0.05, z = 0.02 + b.R() * 0.1, h = 0.45 + b.R() * 0.3;
    s.rock([x, -0.12 - h * 0.5, z], [0.1 + b.R() * 0.05, h * 0.55, 0.12 + b.R() * 0.05], cliff);
  }
  s.box([0, -0.1, -0.02], [0.5, 0.05, 0.1], turf, { res: 0.07 });
});

bake('reeds', 0.034, (s, b) => {
  for (let i = 0; i < 16; i++) {
    const a = b.R() * TAU, r = 0.06 + b.R() * 0.28;
    const x = r * Math.cos(a), z = r * Math.sin(a), h = 0.15 + b.R() * 0.42;
    s.tube([[x * 0.35, -0.02, z * 0.35], [x * 0.9, h * 0.72, z * 0.9], [x * 1.28, h, z * 1.28]], 0.020, 0.005, i % 3 ? turf : blue);
    if (i % 5 === 0) s.ball([x * 1.22, h * 0.95, z * 1.22], [0.024, 0.055, 0.022], amber);
  }
});

bake('lilies', 0.04, (s, b) => {
  for (let i = 0; i < 7; i++) {
    const x = (b.R() - 0.5) * 0.82, z = (b.R() - 0.5) * 0.76, r = 0.06 + b.R() * 0.085;
    s.ball([x, 0.008, z], [r, 0.014, r * 0.85], i % 2 ? turf : pine);
    if (i === 3) {
      for (let j = 0; j < 5; j++) {
        const a = j * TAU / 5;
        s.ball([x + Math.cos(a) * 0.035, 0.036, z + Math.sin(a) * 0.035], [0.026, 0.014, 0.026], petal);
      }
      s.ball([x, 0.05, z], 0.016, gold);
    }
  }
});

// ============================================================================
// TREES & BIOME FLORA: Crisp layered dark-fantasy pixel foliage (no marshmallow blobs!)
// ============================================================================
function cypress(s, b, height, spread) {
  s.tube([[0, -0.10, 0], [0.02, height * 0.96, 0]], 0.095, 0.010, bark);
  for (let tier = 0; tier < 6; tier++) {
    const y = height * (0.14 + tier * 0.142), r = spread * (0.56 - 0.082 * tier);
    for (let i = 0; i < 8; i++) {
      const a = (i / 8 + tier * 0.37) * TAU;
      const x = r * Math.cos(a), z = r * Math.sin(a);
      const droop = 0.06 + b.R() * 0.09;
      s.tube([[x * 0.14, y + 0.22, z * 0.14], [x * 0.72, y + 0.05, z * 0.72], [x * 1.18, y - droop, z * 1.18]],
        r * 0.22, 0.014, (i + tier) % 3 === 0 ? moss : pine);
    }
    s.lathe([0, y - 0.02, 0], height * (0.31 - 0.02 * tier), [r * 0.86, r * 0.45, 0.012], pine, { bump: [0.04, 18] });
  }
}
bake('cypress', 0.072, (s, b) => cypress(s, b, 1.85, 1.02));
bake('spiretree', 0.074, (s, b) => cypress(s, b, 2.55, 0.86));

const emberLeaf = material(0x170a0c, 0x34130f, 0x5e2312, 0x8c3816, 0xb85a1e, 0xdf8a34);
for (const kind of ['alder', 'vesper', 'emberleaf']) {
  const vesper = kind === 'vesper';
  bake(kind, 0.068, (s, b) => {
    const tree = s.tree(0, -0.08, 0, {
      h: vesper ? 2.15 : 1.98, r: 0.115, lean: [0.16, -0.09], nb: 7, spread: 1.15, roots: 5,
      bark: vesper ? darkStone : bark,
      leaf: vesper ? vesperLeaf : kind === 'emberleaf' ? emberLeaf : canopy,
      leaves: 2300,
      ls: 0.125, // Crisp painterly leaves instead of giant cotton-balls!
    });
    if (kind !== 'emberleaf') for (const [x, y, z] of tree.tips.filter((_, i) => i % 2 === 0)) {
      const length = 0.2 + b.R() * 0.4;
      s.tube([[x, y, z], [x + 0.03, y - length, z]], 0.01, 0.005, vesper ? blue : moss, { res: 0.026 });
      s.ball([x + 0.03, y - length, z], [0.022, 0.03, 0.022], vesper ? ghost : moon, { res: 0.02 });
    }
  });
}

bake('foxfire', 0.026, (s, b) => {
  for (let i = 0; i < 7; i++) {
    const x = (b.R() - 0.5) * 0.6, z = (b.R() - 0.5) * 0.5, h = 0.05 + b.R() * 0.14;
    s.tube([[x, -0.05, z], [x + 0.02, h, z]], 0.016, 0.01, bone);
    s.ball([x + 0.02, h, z], [0.03 + h * 0.18, 0.02 + h * 0.06, 0.03 + h * 0.18], i % 3 === 0 ? moon : ghost);
  }
});

bake('masonry', 0.095, (s, b) => {
  for (let row = 0; row < 3; row++) for (let i = 0; i < 3 - row; i++) {
    const x = (i - 1 + row * 0.36) * 0.29, y = 0.09 + row * 0.19;
    block(s, [x, y, b.R() * 0.15 - 0.075], [0.14, 0.092, 0.23], i % 2 ? slate : road);
  }
  s.ball([0.26, 0.13, 0.12], [0.24, 0.14, 0.20], moss);
});

bake('lantern', 0.040, s => {
  s.lathe([0, 0, 0], 0.12, [0.19, 0.13], darkStone);
  s.lathe([0, 0.12, 0], 0.66, [0.072, 0.052], darkIron);
  s.lathe([0, 0.78, 0], 0.07, [0.14, 0.15], bronze);
  for (const x of [-0.09, 0.09]) for (const z of [-0.09, 0.09])
    s.tube([[x, 0.82, z], [x * 0.76, 1.10, z * 0.76]], 0.018, 0.016, darkIron);
  s.ball([0, 0.96, 0], [0.055, 0.115, 0.055], ember, { res: 0.022 });
  s.lathe([0, 1.10, 0], 0.14, [0.16, 0.015], darkIron);
});

};
