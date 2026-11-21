// Flame crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// FLAME: forged brazier crowned by a five-tongued flame, white at the coals and red at the tips, gilt scrolls tracing its heat.
crest('dragonsbreath', () => {
  const bowl = [...circ(0, -0.3, 0.44, 22, Math.PI, TAU).map(([x, y]) => [x, -0.3 + (y + 0.3) * 0.62]), [0.44, -0.3], [0.22, -0.335], [0, -0.35], [-0.22, -0.335]];
  plate([bowl], 0.13);
  trim(bowl.slice(0, 23), 0.066);
  line([[-0.47, -0.29, 0.05], [0, -0.355, 0.075], [0.47, -0.29, 0.05]], 0.02);
  for (const x of [-0.22, 0, 0.22]) blade([x, -0.38, 0.05], [x * 0.8, -0.53, 0.05], 0.026, 0.3, G(6));
  blade([0, -0.47], [0, -0.63], 0.04, 0.3, gilded);
  const heat = (x, y) => 2.4 - (y + 0.3) * 2.9, g = S().grp(0.05), m = S().grp(0.04);
  const tongue = (c, w0) => {
    const sp = bez(...c, 18);
    puff([ribbon(sp, t => w0 * 1.28 * (1 - t) ** 0.7 + 0.014)], 0.07, pitch, -0.04, { ...g, res: S().res * 2 });
    puff([ribbon(sp, t => w0 * (1 - t) ** 0.75)], 0.15, fire(3, 5, heat), 0, { ...m, res: S().res * 1.4 });
  };
  tongue([[0, -0.32], [-0.2, 0.06], [0.18, 0.42], [0.0, 0.88]], 0.17);
  for (const k of [-1, 1]) {
    tongue([[k * 0.1, -0.32], [k * 0.34, -0.04], [k * 0.4, 0.36], [k * 0.2, 0.64]], 0.13);
    tongue([[k * 0.22, -0.3], [k * 0.54, -0.2], [k * 0.66, 0.12], [k * 0.46, 0.38]], 0.095);
    line(bez([k * 0.47, -0.28, -0.05], [k * 0.8, -0.08, -0.05], [k * 0.72, 0.5, -0.05], [k * 0.42, 0.64, -0.05], 16), 0.016, gilded, 0.007);
    line(bez([k * 0.42, 0.64, -0.05], [k * 0.3, 0.68, -0.05], [k * 0.3, 0.56, -0.05], [k * 0.36, 0.56, -0.05], 6), 0.007);
    ball([k * 0.24, 0.82, 0], 0.022, G(5));
  }
  ball([0.09, 0.95, 0], 0.016, G(4));
});
};
