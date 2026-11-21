// Iron crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// IRON: forged escutcheon bearing a glowing sword, a crown of three blades fanned behind it.
crest('cruciblespike', () => {
  for (const a of [-0.44, 0, 0.44]) {
    const len = a ? 0.84 : 1.0;
    blade([Math.sin(a) * 0.2, -0.1 + Math.cos(a) * 0.2, -0.06], [Math.sin(a) * len, -0.1 + Math.cos(a) * len, -0.06], 0.07, 0.78, forge, G(5.5));
  }
  const half = [[0, 0.36], [0.2, 0.42], [0.39, 0.36], [0.39, 0.06], ...bez([0.39, 0.06], [0.38, -0.22], [0.2, -0.38], [0, -0.54], 8).slice(1)];
  const shield = sym(half);
  plate([shield], 0.11);
  trim(loopOf(shield), 0.058, 0.014);
  plate([sym(half.map(([x, y]) => [x * 0.74, y * 0.76 - 0.01]))], 0.12, pitch);
  trim(loopOf(sym(half.map(([x, y]) => [x * 0.74, y * 0.76 - 0.01]))), 0.062, 0.006, steel);
  for (const z of [0.068, -0.068]) {
    blade([0, 0.2, z], [0, -0.4, z], 0.034, 0.12, G(5.5));
    line([[-0.16, 0.12, z], [0.16, 0.12, z]], 0.022, G(5.5));
    line([[0, 0.2, z], [0, 0.29, z]], 0.016, G(5));
  }
  gem([0, 0.3, 0.07], 0.045, jewel);
  for (const [x, y] of [[-0.3, 0.3], [0.3, 0.3], [-0.26, -0.12], [0.26, -0.12]]) ball([x, y, 0.06], 0.022);
});
};
