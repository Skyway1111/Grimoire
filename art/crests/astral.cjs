// Astral crests, one per spell (towers.md).
module.exports = (kit, C) => {
const { crest, forge, shard, fire, gilded, black, bez, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, blade, G, steel, S } = C;
const { TAU, silver, ember, toxic, ghost, material, finish } = kit;
const add = (p, q) => [p[0] + q[0], p[1] + q[1]];
// Faceted crystal over a flat triangle: three facets rising to a peak h over its centroid, a flat back t behind it.
const pyramid = (tri, h, t, m, z = 0) => {
  const cx = (tri[0][0] + tri[1][0] + tri[2][0]) / 3, cy = (tri[0][1] + tri[1][1] + tri[2][1]) / 3, planes = [{ n: [0, 0, -1], d: t }];
  tri.forEach((p, i) => {
    const q = tri[(i + 1) % 3], P = [p[0] - cx, p[1] - cy, 0], u = [q[0] - p[0], q[1] - p[1], 0], v = [-P[0], -P[1], h];
    let n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    const l = Math.hypot(...n) * Math.sign(n[0] * P[0] + n[1] * P[1]);
    n = n.map(x => x / l);
    planes.push({ n, d: n[0] * P[0] + n[1] * P[1] });
  });
  const solid = S().poly([cx, cy, z], planes, m), size = Math.max(...tri.map(([x, y]) => Math.hypot(x - cx, y - cy)));
  for (const f of solid.faces) f.r = size * 1.1;
  solid.br = size + h + t;
  return solid;
};
// A beam of light from a to b, its core white-hot, widening from r0 to r1.
const beam = (a, b, r0, r1, m = G(5), core = G(7)) => {
  S().stroke(at([a, b], 0.04), r0, r1, m);
  S().stroke(at([a, b], 0.06), r0 * 0.4, r1 * 0.35, core);
};
// Dark marble veined with pale quartz.
const marble = finish('marble', material(0x05040c, 0x0b0a17, 0x151327, 0x221f38, 0x35324d, 0x524f69, 0x7d7b93));
marble.mod = (x, y, z) => 0.55 * Math.max(0, 1 - 7 * Math.abs(Math.sin(6 * x + 9 * y + 2.2 * Math.sin(7 * y - 4 * x + z * 3)))) - 0.06;

// ASTRAL: eclipse: black sun in a white-hot corona and diamond-ring flare, a forged bezel, eight burning rays and
// eight iron thorns between them.
crest('solarlens', () => {
  S().ball([0, 0, 0], [0.26, 0.26, 0.08], black);
  ring(0.285, 0.03, G(6));
  S().ball([-0.19, 0.2, 0.03], 0.045, G(7));
  for (const a of [0, Math.PI / 2]) blade([-0.19 - Math.cos(a) * 0.17, 0.2 - Math.sin(a) * 0.17, 0.04], [-0.19 + Math.cos(a) * 0.17, 0.2 + Math.sin(a) * 0.17, 0.04], 0.016, 0.5, G(6.5));
  plate([circ(0, 0, 0.42, 56), circ(0, 0, 0.32, 48).reverse()], 0.08);
  trim(loopOf(circ(0, 0, 0.42, 56)), 0.041, 0.013);
  trim(loopOf(circ(0, 0, 0.32, 48)), 0.041, 0.009);
  for (let i = 0; i < 16; i++) {
    const a = i * TAU / 16 + Math.PI / 2, card = i % 4 === 0, maj = i % 2 === 0, r1 = i === 8 ? 0.66 : card ? 0.94 : maj ? 0.7 : 0.56;
    if (maj) blade(polar(0.36, a), polar(r1, a), card ? 0.064 : 0.046, 0.16, G(4.5), G(6.5));
    else blade(polar(0.38, a, -0.01), polar(r1, a, -0.01), 0.036, 0.2, forge, steel);
    if (maj) gem(polar(0.37, a, 0.04), 0.026, G(6));
  }
});

// CORONA SWEEPER: lighthouse lantern under a forged crown, starlight burning through its slotted cage, one great ray
// swept out to the side, streaks of its turning behind it.
crest('coronasweeper', () => {
  const tower = [[-0.2, -0.68], [0.2, -0.68], [0.13, -0.22], [-0.13, -0.22]];
  plate([tower], 0.12);
  trim(loopOf(tower), 0.061);
  for (const y of [-0.56, -0.4]) line([[-0.19 + (y + 0.68) * 0.15, y, 0.062], [0.19 - (y + 0.68) * 0.15, y, 0.062]], 0.01);
  const deck = [[-0.3, -0.26], [0.3, -0.26], [0.26, -0.18], [-0.26, -0.18]];
  plate([deck], 0.16);
  trim(loopOf(deck), 0.081);
  // The sweeping ray and the streaks it leaves behind as it turns.
  [[0.36, 6], [0.62, 5], [0.88, 4]].forEach(([a, k], i) => {
    const o = [0.12, 0.05];
    S().stroke(at([add(o, polar(0.06, a)), add(o, polar(0.8 - i * 0.08, a))], -0.03), 0.006, 0.024 - i * 0.005, G(k));
  });
  const ray = [[0.1, 0.1], [0.86, 0.22], [0.94, 0.05], [0.86, -0.12], [0.1, -0.02]];
  puff([ray], 0.07, fire(4, 7, x => 1.6 - 2 * Math.max(0, x - 0.1)), 0);
  line([[0.14, 0.04, 0.04], [0.92, 0.05, 0.04]], 0.016, G(7), 0.03);
  // Lantern: white core behind forged mullions.
  puff([[[-0.17, -0.18], [0.17, -0.18], [0.17, 0.2], [-0.17, 0.2]]], 0.1, G(7));
  for (const x of [-0.17, -0.085, 0, 0.085, 0.17]) {
    tube([[x, -0.18, 0.04], [x, 0.2, 0.04]], 0.018, 0.018, forge);
    line([[x, -0.17, 0.062], [x, 0.19, 0.062]], 0.005);
  }
  const crown = [[-0.24, 0.2], [0.24, 0.2], [0.26, 0.44], [0.15, 0.32], [0.08, 0.5], [0, 0.36], [-0.08, 0.5], [-0.15, 0.32], [-0.26, 0.44]];
  plate([crown], 0.12);
  trim(loopOf(crown), 0.061);
  for (const [x, y] of [[-0.26, 0.44], [-0.08, 0.5], [0.08, 0.5], [0.26, 0.44]]) ball([x, y + 0.03, 0], 0.03, G(6));
  const dome = [...circ(0, 0.38, 0.1, 16, 0, Math.PI), [-0.1, 0.38]];
  plate([dome], 0.1, forge, -0.02);
  blade([0, 0.46], [0, 0.72], 0.04, 0.3, gilded);
  gem([0, 0.6, 0.02], 0.045);
});

// HELIOSTAT MIRROR: octagonal silver mirror in a gilt-edged frame, hung on a forged yoke; a beam strikes it and leaves
// split in two.
crest('heliostatmirror', () => {
  const c = [0, 0.14], oct = r => circ(...c, r, 8, Math.PI / 8);
  const yoke = [...circ(...c, 0.6, 24, Math.PI, TAU), add(c, [0.6, 0])];
  puff([ribbon(yoke, t => 0.035 + 0.03 * Math.sin(Math.PI * t))], 0.1, forge);
  line(at(yoke.slice(2, -2), 0.045), 0.009);
  tube([[0, c[1] - 0.6, 0], [0, -0.6, 0]], 0.05, 0.06, forge);
  const foot = [[-0.3, -0.7], [0.3, -0.7], [0.18, -0.6], [-0.18, -0.6]];
  plate([foot], 0.12);
  trim(loopOf(foot), 0.061);
  for (const k of [-1, 1]) {
    tube([[k * 0.44, c[1], 0], [k * 0.6, c[1], 0]], 0.03, 0.03, forge);
    ball([k * 0.6, c[1], 0], 0.05);
  }
  plate([oct(0.46), oct(0.38).reverse()], 0.1);
  trim(loopOf(oct(0.46)), 0.051, 0.014);
  trim(loopOf(oct(0.38)), 0.051, 0.009);
  oct(0.46).forEach(p => ball([...p, 0.03], 0.03));
  plate([oct(0.385)], 0.06, { ...silver, mod: () => 0.12 }, 0.0, { rd: 0.01 });
  for (const [x, y, l] of [[-0.2, 0.16, 0.14], [-0.12, 0.2, 0.1]]) line([[x - l * 0.5, c[1] + y - l * 0.5, 0.04], [x + l * 0.5, c[1] + y + l * 0.5, 0.04]], 0.016, G(7));
  beam([-0.9, c[1]], c, 0.032, 0.024);
  for (const a of [0.5, -0.5]) beam(c, add(c, polar(0.86, a)), 0.022, 0.034);
  gem([...c, 0.07], 0.05, G(7));
});

// ECLIPSE MONOLITH: obelisk of dark marble split down its length by a blazing slit, an eclipse set in its brow.
crest('eclipsemonolith', () => {
  // Each half leans out from the foot of the slit, so the blaze widens toward the brow.
  const g = 0.035, lean = 0.06, y0 = -0.58, side = k => [[k * 0.31, y0], [k * g, y0], [k * g, 0.82], [k * 0.21, 0.54]].map(([x, y]) =>
    [x + k * Math.sin(lean) * (y - y0), y0 + Math.cos(lean) * (y - y0)]);
  for (const k of [-1, 1]) {
    const L = side(k), slit = L[1], brow = L[2];
    plate([k < 0 ? L : L.slice().reverse()], 0.16, marble, 0, { rd: 0.02 });
    trim(loopOf(L), 0.081, 0.012);
    for (const f of [0.17, 0.5]) {
      const y = slit[1] + (brow[1] - slit[1]) * f, x = slit[0] + (brow[0] - slit[0]) * f;
      line([[x + k * 0.03, y, 0.082], [x + k * (0.25 - f * 0.1), y, 0.082]], 0.01);
    }
  }
  const top = side(1)[2][0] + 0.004;
  puff([[[-g, y0], [g, y0], [top, 0.82], [-top, 0.82]]], 0.1, fire(5, 7, x => 1.2 - 24 * Math.abs(x)));
  line([[0, y0 + 0.02, 0.05], [0, 0.82, 0.05]], 0.02, G(7));
  blade([0, 0.8], [0, 0.95], 0.03, 0.2, G(7));
  S().ball([0, 0.34, 0.07], [0.13, 0.13, 0.05], black);
  ring(0.145, 0.022, G(6.5), [0, 0.34, 0.07]);
  ball([-0.09, 0.43, 0.1], 0.028, G(7));
  const base = [[-0.42, -0.72], [0.42, -0.72], [0.38, y0], [-0.38, y0]];
  plate([base], 0.2);
  trim(loopOf(base), 0.101);
});

// CHROMATIC PRISM: faceted crystal pyramid hung in forged caliper arms; white light falls on its apex and leaves its
// base split into three coloured rays.
crest('chromaticprism', () => {
  const hinge = [0, 0.8];
  for (const k of [-1, 1]) {
    const arm = bez([k * 0.05, 0.76], [k * 0.62, 0.68], [k * 0.66, 0.06], [k * 0.4, -0.18], 20);
    S().stroke(at(arm, -0.02), t => 0.045 * (1 - 0.55 * t), 0, forge);
    for (const z of [0.02, -0.06]) line(at(arm, z), 0.016, gilded, 0.008);
    blade([k * 0.42, -0.2, 0], [k * 0.33, -0.14, 0], 0.035, 0.2, gilded);
  }
  ring(0.09, 0.026, gilded, [...hinge, 0]);
  ball([...hinge, 0.02], 0.04, forge);
  blade([0, 0.86], [0, 0.95], 0.03, 0.3, gilded);
  beam([0, 0.7], [0, 0.48], 0.02, 0.026, G(6), G(7));
  const tri = [[0, 0.48], [-0.34, -0.16], [0.34, -0.16]];
  pyramid(tri, 0.14, 0.006, shard(1.5, 7), 0.02);
  for (const z of [0.024, 0.01]) line(at(loopOf(tri), z), 0.012);
  [[-0.4, ember], [0, toxic], [0.4, ghost]].forEach(([a, m]) => {
    const d = a - Math.PI / 2, o = [0, -0.18];
    S().stroke(at([o, add(o, polar(0.52, d))], 0.03), 0.024, 0.064, { ...m, v: 0.45 });
    S().stroke(at([o, add(o, polar(0.49, d))], 0.07), 0.01, 0.022, { ...m, v: 0.7 });
  });
});
};
