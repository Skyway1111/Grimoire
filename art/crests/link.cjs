// Link crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// LINK: endless knot of flat forged ribbon, steel-edged with a glowing inlay, one strand passing over the other.
crest('fatetether', () => {
  const knot = (t0, t1, n = 30) => Array.from({ length: n }, (_, i) => {
    const t = t0 + (t1 - t0) * i / (n - 1), d = 1 + Math.sin(t) ** 2;
    return [0.66 * Math.cos(t) / d, 0.66 * Math.sin(t) * Math.cos(t) / d * 1.65];
  });
  const band = (sp, z) => {
    plate([ribbon(sp, () => 0.075)], 0.08, forge, z, { rd: 0.016 });
    for (const f of [0.044, -0.044]) {
      line(at(sp, z + f), 0.02, G(6));
      for (const k of [-1, 1]) line(at(ribbon(sp, () => 0.064 * k).slice(0, sp.length), z + f * 0.95), 0.008, steel);
    }
  };
  const h = Math.PI / 2;
  band(knot(-h - 0.06, h - 0.38), -0.02);
  band(knot(h + 0.38, 3 * h + 0.06), -0.02);
  band(knot(h - 0.5, h + 0.5, 12), 0.04);
  gem([0, 0, 0.1], 0.08);
  line(loopOf(circ(0, 0, 0.1, 24)).map(([x, y]) => [x, y, 0.09]), 0.010);
  for (const k of [-1, 1]) {
    blade([k * 0.7, 0], [k * 0.9, 0], 0.04, 0.3, steel);
    line(loopOf(circ(0, 0, 0.05, 12)).map(([y, z]) => [k * 0.7, y, z]), 0.012);
  }
});
};
