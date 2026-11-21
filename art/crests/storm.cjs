// Storm crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// STORM: forged trident on a horned collar, each tine split by a lightning bolt and tipped with a charged crystal.
crest('lightningbolt', () => {
  tube([[0, -0.56], [0, 0.06]], 0.04, 0.034, forge);
  for (const y of [-0.46, -0.28]) line(loopOf(circ(0, y, 0.05, 12)).map(([x, q]) => [x, y, q - y]), 0.012);
  blade([0, -0.5], [0, -0.64], 0.04, 0.3, gilded);
  const collar = bez([-0.4, 0.3], [-0.24, 0.02], [0.24, 0.02], [0.4, 0.3], 18);
  puff([ribbon(collar, t => 0.02 + 0.05 * Math.sin(Math.PI * t))], 0.12, forge);
  line(at(collar.slice(2, -2), 0.055), 0.010);
  const arch = sym([[0, 0.86], ...bez([0.12, 0.7], [0.3, 0.56], [0.3, 0.3], [0.2, 0.14], 8), [0.08, 0.1], [0, 0.12]]);
  plate([arch], 0.06, pitch, -0.05);
  trim(loopOf(arch), -0.02, 0.010);
  const bolt = (pts, r0) => { for (const z of [0.065, -0.065]) line(at(pts, z), r0, G(5.5), 0.008); };
  blade([0, 0.06], [0, 0.74], 0.085, 0.25, forge, steel);
  blade([0, 0.62], [0, 0.96], 0.045, 0.35, G(4), G(6.5));
  bolt([[0, 0.62], [0.035, 0.48], [-0.03, 0.4], [0.03, 0.26], [-0.02, 0.1], [0.015, -0.1], [-0.015, -0.4]], 0.02);
  for (const k of [-1, 1]) {
    const sp = bez([k * 0.3, 0.2], [k * 0.4, 0.34], [k * 0.4, 0.5], [k * 0.38, 0.62], 10);
    puff([ribbon(sp, t => 0.07 * (1 - 0.35 * t))], 0.12, forge);
    blade([k * 0.38, 0.58], [k * 0.4, 0.84], 0.036, 0.35, G(4), G(6.5));
    bolt([[k * 0.385, 0.6], [k * 0.36, 0.5], [k * 0.41, 0.44], [k * 0.37, 0.32], [k * 0.28, 0.24], [k * 0.16, 0.2], [k * 0.08, 0.12]], 0.015);
    blade([k * 0.39, 0.32], [k * 0.6, 0.45], 0.028, 0.3, forge, steel);
    ball([k * 0.4, 0.3, 0.04], 0.024);
  }
  gem([0, 0.1, 0.06], 0.05, jewel);
});
};
