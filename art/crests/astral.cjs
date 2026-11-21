// Astral crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// ASTRAL: eclipse: black sun in a white-hot corona and diamond-ring flare, rays in three ranks.
crest('solarlens', () => {
  S().ball([0, 0, 0], [0.26, 0.26, 0.08], black);
  ring(0.285, 0.03, G(6));
  S().ball([-0.19, 0.2, 0.03], 0.045, G(7));
  for (const a of [0, Math.PI / 2]) blade([-0.19 - Math.cos(a) * 0.17, 0.2 - Math.sin(a) * 0.17, 0.04], [-0.19 + Math.cos(a) * 0.17, 0.2 + Math.sin(a) * 0.17, 0.04], 0.016, 0.5, G(6.5));
  line(loopOf(circ(0, 0, 0.42, 56)), 0.013);
  for (let i = 0; i < 16; i++) {
    const a = i * TAU / 16 + Math.PI / 2, card = i % 4 === 0, maj = i % 2 === 0, r1 = i === 8 ? 0.64 : card ? 0.94 : maj ? 0.68 : 0.54;
    blade(polar(0.33, a), polar(r1, a), card ? 0.058 : maj ? 0.042 : 0.02, 0.16, maj ? G(4) : G(4.5), maj ? G(6.5) : null);
    if (maj) ball(polar(0.42, a, 0.02), 0.022);
  }
});
};
