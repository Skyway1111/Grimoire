// Frost crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// FROST: six ice blades with feathered barbs over a forged hex hub, iron thorns between the arms.
crest('rimenova', () => {
  const hex = circ(0, 0, 0.2, 6, Math.PI / 6);
  plate([hex], 0.12);
  trim(loopOf(hex), 0.062);
  gem([0, 0, 0.04], 0.1);
  for (let i = 0; i < 6; i++) {
    const a = Math.PI / 2 + i * Math.PI / 3, major = i % 2 === 0, L = major ? 0.88 : 0.66, c = Math.cos(a), s = Math.sin(a), w = major ? 0.062 : 0.05;
    blade([c * 0.14, s * 0.14], [c * L, s * L], w, 0.3, G(4), G(6.5));
    for (const f of major ? [0.42, 0.6, 0.76] : [0.5, 0.7]) for (const k of [-1, 1]) {
      const b = a + k * 0.7, l = (major ? 0.24 : 0.17) * (1.25 - f), x = c * L * f, y = s * L * f;
      blade([x, y], [x + Math.cos(b) * l, y + Math.sin(b) * l], 0.022, 0.25, G(4.5), G(6.5));
    }
    const t = a + Math.PI / 6;
    blade(polar(0.17, t), polar(0.4, t), 0.034, 0.3, forge, steel);
    ball(polar(0.215, t, 0.03), 0.022);
  }
});
};
