// Blight crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// BLIGHT: petrified rot-tree under a gilt halo, sap burning in its veins and spore buds at every tip.
crest('oozetrench', () => {
  line(loopOf(circ(0, 0.36, 0.36, 48)).map(([x, y]) => [x, y, -0.05]), 0.016);
  for (let i = 0; i < 10; i++) { const a = i * TAU / 10 + 0.31; blade([Math.cos(a) * 0.37, 0.36 + Math.sin(a) * 0.37, -0.05], [Math.cos(a) * 0.48, 0.36 + Math.sin(a) * 0.48, -0.05], 0.018, 0.3, gilded); }
  const buds = [];
  const limb = (p, a, len, w, depth, k, up) => {
    const q = [p[0] + Math.cos(a) * len, p[1] + Math.sin(a) * len], m = [p[0] + Math.cos(a + 0.3 * k * up) * len * 0.55, p[1] + Math.sin(a + 0.3 * k * up) * len * 0.55];
    S().stroke(at([p, m, q]), w, w * 0.72, pitch);
    if (up > 0) for (const z of [w * 0.8, -w * 0.8]) S().stroke(at([p, m, q], z), w * 0.5, w * 0.36, G(5.5));
    if (!depth) return up > 0 && buds.push(q);
    for (const s of [-1, 1]) limb(q, a + s * 0.42 + 0.12 * k * up, len * 0.72, w * 0.68, depth - 1, k, up);
  };
  const trunk = bez([0, -0.42], [0.04, -0.26], [-0.04, -0.12], [0, 0.04], 8);
  S().stroke(at(trunk), 0.072, 0.05, pitch);
  for (const z of [0.058, -0.058]) S().stroke(at(trunk, z), 0.036, 0.026, G(5.5));
  limb([0, 0.02], Math.PI / 2, 0.26, 0.04, 2, 1, 1);
  for (const k of [-1, 1]) {
    limb([0, 0.02], Math.PI / 2 - k * 0.72, 0.29, 0.046, 2, -k, 1);
    limb([0, -0.36], -Math.PI / 2 + k * 0.85, 0.18, 0.036, 1, k, -1);
  }
  buds.forEach((q, i) => S().ball([q[0], q[1], 0], i % 3 ? 0.03 : 0.044, i % 3 ? G(5.5) : jewel));
});
};
