// Time crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// TIME: forged hourglass of smoked glass and burning sand, cradled in a gilt laurel.
crest('hourglasssigil', () => {
  for (const y of [0.44, -0.44]) {
    const o = Math.sign(y) * 0.045;
    plate([[[-0.27, y - o], [0.27, y - o], [0.32, y + o], [-0.32, y + o]]], 0.13);
    line([[-0.29, y, 0.068], [0.29, y, 0.068]], 0.012);
  }
  blade([0, 0.48], [0, 0.68], 0.04, 0.3, gilded);
  for (const k of [-1, 1]) {
    tube([[k * 0.25, 0.4, 0], [k * 0.25, -0.4, 0]], 0.024, 0.024, forge);
    ball([k * 0.25, 0, 0], 0.034);
  }
  const top = [[0, 0.4], [0.17, 0.39], ...bez([0.2, 0.3], [0.2, 0.12], [0.04, 0.08], [0.03, 0], 6)];
  const bulb = sym([...top, ...top.slice(0, -1).reverse().map(([x, y]) => [x, -y])]);
  puff([bulb], 0.15, pitch);
  trim(loopOf(bulb), 0.03, 0.008, steel);
  puff([[[0, 0.16], [0.13, 0.24], [0.17, 0.33], [-0.17, 0.33], [-0.13, 0.24]]], 0.19, G(5.5));
  line([[0, 0.18, 0.03], [0, -0.28, 0.03]], 0.011, G(5.5));
  puff([[[0, -0.18], [0.17, -0.37], [-0.17, -0.37]]], 0.2, G(5.5));
  for (const k of [-1, 1]) {
    const stem = bez([0, -0.58, 0], [k * 0.52, -0.58, 0], [k * 0.64, -0.06, 0], [k * 0.44, 0.48, 0], 16);
    line(stem, 0.014, gilded, 0.008);
    stem.forEach((p, i) => {
      if (i < 2 || i > 14) return;
      const q = stem[i + 1], a = Math.atan2(q[1] - p[1], q[0] - p[0]) + (i % 2 ? 0.75 : -0.75) * k;
      blade(p, [p[0] + Math.cos(a) * 0.16, p[1] + Math.sin(a) * 0.16], 0.032, 0.4, gilded);
    });
  }
  gem([0, -0.58, 0.02], 0.055);
});
};
