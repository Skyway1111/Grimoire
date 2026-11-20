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

};
