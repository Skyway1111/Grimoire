// Tide crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// TIDE: forged crescent moon carrying a breaking wave whose crest curls over a pearl.
crest('tidebasin', () => {
  const outer = circ(-0.04, 0.06, 0.6, 72), C = [0.2, 0.15], R = 0.46, inside = ([x, y]) => Math.hypot(x - C[0], y - C[1]) < R;
  const k0 = outer.findIndex((p, i) => !inside(p) && inside(outer[(i + 71) % 72]));
  const arcO = Array.from({ length: 72 }, (_, i) => outer[(k0 + i) % 72]).filter(p => !inside(p));
  const ang = p => Math.atan2(p[1] - C[1], p[0] - C[0]), a0 = ang(arcO[arcO.length - 1]), a1 = ang(arcO[0]);
  const arcI = Array.from({ length: 30 }, (_, i) => { const a = a0 - ((a0 - a1 + TAU) % TAU) * i / 29; return [C[0] + Math.cos(a) * R, C[1] + Math.sin(a) * R]; });
  plate([[...arcO, ...arcI.slice(1, -1)]], 0.1);
  trim(arcO, 0.052);
  const T = arcO[0], cc = [T[0] - 0.04, T[1] - 0.16], s0 = Math.atan2(T[1] - cc[1], T[0] - cc[0]);
  const curl = Array.from({ length: 24 }, (_, i) => { const t = i / 23, a = s0 - t * 5.4, r = 0.17 * (1 - 0.75 * t); return [cc[0] + Math.cos(a) * r, cc[1] + Math.sin(a) * r]; });
  tube(at(curl, 0), t => 0.05 * (1 - t) + 0.01, 0, forge);
  const crest_ = [...arcI.map(([x, y]) => [C[0] + (x - C[0]) * 1.06, C[1] + (y - C[1]) * 1.06]).slice(2, -2), ...curl];
  for (const z of [0.05, -0.05]) tube(at(crest_, z), t => 0.014 + 0.03 * Math.sin(Math.PI * Math.min(1, t * 1.6)), 0.006, G(5.5));
  for (let i = 0; i < 5; i++) {
    const a = 2.0 + i * 0.5, o = [-0.04 + Math.cos(a) * 0.6, 0.06 + Math.sin(a) * 0.6], c = [o[0] + Math.cos(a) * 0.075, o[1] + Math.sin(a) * 0.075];
    line(Array.from({ length: 14 }, (_, j) => { const t = j / 13, f = a + Math.PI - t * 4.6, r = 0.075 * (1 - 0.6 * t); return [c[0] + Math.cos(f) * r, c[1] + Math.sin(f) * r]; }), 0.018, gilded, 0.005);
  }
  const pearl = [0.249, -0.042, 0];
  S().ball(pearl, [0.116,0.134,0.098], { ...nacre, mod: (x,y,z) => 0.09 * Math.sin(y*45 + x*23 + 1.8*Math.sin(14*z)) }, { res: 0.009 });
  for (let j = 0; j < 3; j++) {
    const a = -Math.PI/2 + j*TAU/3;
    const tip = [pearl[0]+0.092*Math.cos(a), pearl[1]+0.119*Math.sin(a), 0.043];
    line([[pearl[0]+0.153*Math.cos(a),pearl[1]+0.174*Math.sin(a),-0.012],tip,[tip[0]-0.012*Math.cos(a),tip[1]-0.012*Math.sin(a),0.062]], 0.011, gilded, 0.003);
  }
  line(loopOf(circ(pearl[0], pearl[1], 0.167, 36)), 0.008);
  for (const z of [-0.06,0.06]) {
    line(bez([-0.51,0.25,z],[-0.62,-0.11,z],[-0.35,-0.42,z],[0.03,-0.45,z],22), 0.010, gilded, 0.003);
    line(bez([-0.44,-0.25,z],[-0.35,-0.22,z],[-0.28,-0.30,z],[-0.26,-0.36,z]), 0.007, silver, 0.002);
  }
  for (const [x, y, r] of [[0.18, -0.36, 0.035], [0.32, -0.46, 0.025]]) S().ball([x, y, 0], [r, r * 1.35, r], G(5.5));
});
};
