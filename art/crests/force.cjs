// Force crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// FORCE: gravity well: black singularity in a burning accretion ring, crossed orbits, forged annulus with four lances.
crest('singularitywell', () => {
  const R0 = 0.6, R1 = 0.47;
  plate([circ(0, 0, R0, 56), circ(0, 0, R1, 48).reverse()], 0.1);
  trim(loopOf(circ(0, 0, R0, 56)), 0.052);
  trim(loopOf(circ(0, 0, R1, 48)), 0.052, 0.010);
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12 + TAU / 24;
    for (const z of [0.052, -0.052]) line([polar(0.505, a, z), polar(0.565, a, z)], 0.013, G(4.5));
  }
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2;
    blade(polar(0.56, a), polar([0.84, 0.94, 0.84, 0.72][i], a), 0.06, 0.2, forge, steel);
    gem(polar(0.66, a, 0.04), 0.03, G(5.5));
  }
  S().ball([0, 0, 0], 0.17, black);
  ring(0.21, 0.026, G(5.5));
  for (const k of [-1, 1]) {
    const u = [Math.SQRT1_2, k * Math.SQRT1_2, 0], v = [-k * 0.42, 0.42, 0.8];
    const orbit = Array.from({ length: 49 }, (_, i) => { const t = i / 48 * TAU; return u.map((_, j) => 0.4 * (Math.cos(t) * u[j] + Math.sin(t) * v[j] / Math.hypot(...v))); });
    S().stroke(orbit, 0.012, 0.012, G(5.5));
    S().ball(orbit[k > 0 ? 10 : 34], 0.03, jewel);
  }
});
};
