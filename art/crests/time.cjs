// Time crests, one per spell (towers.md), and the chrono anchor the Rewind Pendulum leaves on the field.
module.exports = (kit, C) => {
const { crest, forge, shard, hot, jewel, gilded, pitch, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, blade, G, steel, S } = C;
const { TAU, bake, bronze, gold } = kit;
// Toothed wheel outline, n teeth between root r and tip R.
const gear = (cx, cy, R, r, n, a0 = 0) => Array.from({ length: n * 4 }, (_, i) => {
  const a = a0 + ((i >> 2) + [0, 0.2, 0.46, 0.66][i & 3]) * TAU / n, q = (i & 3) % 3 ? R : r;
  return [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
});
const turn = (pts, a, [cx, cy]) => pts.map(([x, y]) => [cx + x * Math.cos(a) - y * Math.sin(a), cy + x * Math.sin(a) + y * Math.cos(a)]);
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

// TIME: forged hourglass of smoked glass and burning sand, cradled in a gilt laurel rising from a clockwork wheel.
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
  const wheel = gear(0, -0.56, 0.15, 0.12, 12, 0.13);
  plate([wheel, circ(0, -0.56, 0.06, 20).reverse()], 0.07, forge, -0.04);
  trim(loopOf(wheel), -0.004, 0.009);
  for (const k of [-1, 1]) {
    const stem = bez([0, -0.58, 0], [k * 0.52, -0.58, 0], [k * 0.64, -0.06, 0], [k * 0.44, 0.48, 0], 16);
    line(stem, 0.014, gilded, 0.008);
    stem.forEach((p, i) => {
      if (i < 2 || i > 14) return;
      const q = stem[i + 1], a = Math.atan2(q[1] - p[1], q[0] - p[0]) + (i % 2 ? 0.75 : -0.75) * k;
      blade(p, [p[0] + Math.cos(a) * 0.16, p[1] + Math.sin(a) * 0.16], 0.032, 0.4, gilded);
    });
  }
  gem([0, -0.57, 0.02], 0.06);
});

// REWIND PENDULUM: tall brass pendulum swung out over a forged crescent dial, ghost rings where it hung before, and an
// arrow swinging it back.
crest('rewindpendulum', () => {
  const P = [0, 0.6], sw = (r, a) => [P[0] + Math.sin(a) * r, P[1] - Math.cos(a) * r];
  const arc = (r, a0, a1, n) => Array.from({ length: n }, (_, i) => sw(r, a0 + (a1 - a0) * i / (n - 1)));
  const wide = t => 0.012 + 0.1 * Math.sin(Math.PI * t) ** 0.8;
  const moon = ribbon(arc(1.0, -0.76, 0.76, 40), wide);
  plate([moon], 0.11);
  trim(loopOf(moon), 0.056);
  for (let i = 0; i <= 10; i++) {
    const a = -0.6 + 1.2 * i / 10, w = wide((a + 0.76) / 1.52), major = i % 5 === 0;
    for (const z of [0.057, -0.057]) line(at([sw(1.0 - w * 0.62, a), sw(1.0 + w * 0.3, a)], z), major ? 0.016 : 0.009, major ? G(6) : gilded);
  }
  for (const k of [-1, 1]) ball([...sw(1.0, k * 0.76), 0], 0.03, G(5));
  const L = 0.74, th = 0.42, rb = 0.15;
  for (const [a, k] of [[-0.42, 3.5], [0, 4.5]]) {
    line(at([sw(0.2, a), sw(L - rb * 0.85, a)], -0.02), 0.008, G(k));
    line(at(loopOf(circ(...sw(L, a), rb * 0.85, 30)), -0.02), 0.012, G(k));
  }
  const bob = sw(L, th);
  tube([[...P, 0.01], [...sw(L - 0.1, th), 0.01]], 0.028, 0.022, bronze);
  line(at([sw(0.2, th), sw(L - 0.15, th)], 0.038), 0.008, G(6));
  puff([circ(...bob, rb, 36)], 0.13, bronze);
  ring(rb, 0.018, gilded, [...bob, 0]);
  gem([...bob, 0.06], 0.065, G(6.5));
  tube([[-0.22, 0.8, 0], [0.22, 0.8, 0]], 0.03, 0.03, forge);
  tube([[0, 0.8, 0], [0, 0.62, 0]], 0.026, 0.026, forge);
  for (const k of [-1, 1]) ball([k * 0.24, 0.8, 0], 0.035);
  blade([0, 0.82], [0, 0.96], 0.04, 0.3, gilded);
  const swing = arc(0.44, 0.26, -0.52, 24), e = swing[swing.length - 1], d = Math.atan2(e[1] - swing[21][1], e[0] - swing[21][0]);
  line(swing, 0.01, G(6), 0.02);
  for (const k of [-1, 1]) line([[e[0] - Math.cos(d + k * 0.6) * 0.1, e[1] - Math.sin(d + k * 0.6) * 0.1], e], 0.022, G(6));
  ball([...P, 0.03], 0.05);
});

// METRONOME SPIRE: forged pyramid metronome, its glowing needle swung out with a brass weight, over two floating wheels.
crest('metronomespire', () => {
  for (const [x, y, R, n, a] of [[-0.42, -0.26, 0.27, 12, 0.1], [0.44, -0.02, 0.19, 9, 0.3]]) {
    const g = gear(x, y, R, R - 0.06, n, a);
    plate([g, circ(x, y, R - 0.13, 28).reverse()], 0.06, forge, -0.05);
    line(at(loopOf(g), -0.018), 0.008);
    line(at(loopOf(circ(x, y, R - 0.095, 32)), -0.016), 0.014, G(5));
  }
  const shell = [[-0.36, -0.52], [0.36, -0.52], [0.1, 0.64], [-0.1, 0.64]];
  plate([shell], 0.12);
  trim(loopOf(shell), 0.061, 0.014);
  const face = [[-0.22, -0.42], [0.22, -0.42], [0.06, 0.5], [-0.06, 0.5]];
  plate([face], 0.13, pitch);
  for (let i = 0; i < 8; i++) {
    const y = -0.16 + i * 0.085, w = 0.055 - i * 0.004;
    line([[-w, y, 0.067], [w, y, 0.067]], i % 2 ? 0.006 : 0.01, G(i % 2 ? 3.5 : 5));
  }
  const base = [[-0.48, -0.68], [0.48, -0.68], [0.42, -0.52], [-0.42, -0.52]];
  plate([base], 0.15);
  trim(loopOf(base), 0.076);
  blade([0, 0.6], [0, 0.92], 0.05, 0.3, gilded);
  const piv = [0, -0.3], tilt = -0.36, dir = [-Math.sin(tilt), Math.cos(tilt)], on = t => add(piv, [dir[0] * t, dir[1] * t]);
  blade([...piv, 0.085], [...on(1.0), 0.085], 0.034, 0.06, G(5.5), G(7));
  const weight = turn([[-0.08, -0.07], [0.08, -0.07], [0.055, 0.07], [-0.055, 0.07]], tilt, on(0.56));
  plate([weight], 0.07, bronze, 0.09);
  trim(loopOf(weight), 0.126, 0.008);
  ball([...piv, 0.09], 0.05);
  gem([...piv, 0.12], 0.035, jewel);
});

// STASIS DIAL: forged pocket-watch dial whose brass armillary cage has snapped shut round a still white spark.
crest('stasisdial', () => {
  const c = [0, -0.1], R0 = 0.6, R1 = 0.48, top = c[1] + R0;
  plate([circ(...c, R0, 64), circ(...c, R1, 56).reverse()], 0.12);
  trim(loopOf(circ(...c, R0, 64)), 0.061, 0.014);
  trim(loopOf(circ(...c, R1, 56)), 0.061, 0.01);
  for (let i = 0; i < 12; i++) {
    const a = Math.PI / 2 - i * TAU / 12, major = i % 3 === 0;
    for (const z of [0.062, -0.062]) line([add(c, polar(0.5, a)), add(c, polar(major ? 0.585 : 0.55, a))].map(([x, y]) => [x, y, z]), major ? 0.018 : 0.01, major ? G(6) : gilded);
  }
  tube([[0, top - 0.02, 0], [0, top + 0.1, 0]], 0.045, 0.04, forge);
  S().box([0, top + 0.14, 0], [0.08, 0.045, 0.055], forge, { rd: 0.02 });
  for (let i = -3; i <= 3; i++) line([[i * 0.022, top + 0.1, 0.058], [i * 0.022, top + 0.18, 0.058]], 0.006);
  ring(0.11, 0.024, gilded, [0, top + 0.29, 0]);
  const rho = 0.42, zs = 0.3, cage = (m, r = 0.012, mat = bronze) => S().stroke(m, r, r, mat);
  cage(at(loopOf(circ(...c, rho, 48))), 0.016, gilded);
  for (const f of [-0.85, 0, 0.85]) cage(Array.from({ length: 41 }, (_, i) => { const t = i / 40 * TAU; return [c[0] + rho * Math.sin(t) * Math.sin(f), c[1] + rho * Math.cos(t), rho * Math.sin(t) * Math.cos(f) * zs]; }));
  for (const th of [Math.PI / 2, 0.8, Math.PI - 0.8]) cage(Array.from({ length: 41 }, (_, i) => { const t = i / 40 * TAU, r = rho * Math.sin(th); return [c[0] + r * Math.cos(t), c[1] + rho * Math.cos(th), r * Math.sin(t) * zs]; }));
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2;
    blade([...c, 0.04], [...add(c, polar(i % 2 ? 0.3 : 0.38, a)), 0.04], 0.07, 0, hot);
    blade([...c, 0.05], [...add(c, polar(0.16, a + Math.PI / 4)), 0.05], 0.04, 0, G(6));
  }
  ball([...c, 0.05], 0.07, G(7));
});

// SUNDIAL PRISM: forged half-dial with gilt hour lines, a faceted crystal gnomon, its shadow of light cast three times and fading.
crest('sundialprism', () => {
  const O = [0, -0.34], R = 0.76, half = (r, n) => [...circ(...O, r, n, 0, Math.PI), [O[0] - r, O[1]]];
  const fan = half(R, 48);
  plate([fan], 0.1, forge, 0, { res: S().res * 1.8 });
  trim(loopOf(fan), 0.051, 0.014);
  for (const z of [0.052, -0.052]) line(at(half(0.61, 32), z), 0.008);
  for (let i = 1; i < 12; i++) {
    const a = i * Math.PI / 12;
    for (const z of [0.052, -0.052]) {
      line([[...add(O, polar(0.12, a)), z], [...add(O, polar(0.59, a)), z]], 0.005);
      line([[...add(O, polar(0.64, a)), z], [...add(O, polar(i % 3 ? 0.69 : 0.73, a)), z]], i % 3 ? 0.008 : 0.014, G(i % 3 ? 4 : 5.5));
    }
  }
  [[0.6, 7], [0.73, 5.5], [0.86, 4.5]].forEach(([f, k], i) => {
    const a = f * Math.PI, w = 0.1 - i * 0.02, wedge = [O, add(O, polar(0.57, a - w)), add(O, polar(0.63, a)), add(O, polar(0.57, a + w))];
    puff([wedge], 0.04, G(k - 1), 0.05);
    line(at(loopOf(wedge), 0.06), 0.008, G(k));
  });
  const base = [[-0.82, -0.48], [0.82, -0.48], [0.78, -0.34], [-0.78, -0.34]];
  plate([base], 0.13);
  trim(loopOf(base), 0.066);
  const tri = [[-0.04, -0.34], [0.44, -0.34], [-0.04, 0.78]];
  pyramid(tri, 0.1, 0.006, shard(2.5, 7), 0.04);
  line(at(loopOf(tri), 0.055), 0.012);
  line([[-0.04, 0.78, 0.03], [0.44, -0.34, 0.03]], 0.022);
  gem([-0.04, 0.8, 0.02], 0.045);
});

// The anchor a Rewind Pendulum drives where its foe will be snapped back: a brass stake through a dial ring, a clock
// hand lying across it and a pendulum bob for a finial, over a faint rune circle.
bake('chrono_anchor', 0.014, s => {
  C.use(s);
  const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]], upright = [[1, 0, 0], [0, 0, 1], [0, -1, 0]], at = (r, a, y) => [Math.cos(a) * r, y, Math.sin(a) * r];
  const rune = { ...gold, v: 0.3 }, bright = { ...gold, v: 0.55 }, fine = { res: 0.01 };
  s.torus([0, 0.014, 0], 0.21, 0.008, rune, fine);
  for (let i = 0; i < 4; i++) s.tube([at(0.21, i * Math.PI / 2, 0.014), at(0.27, i * Math.PI / 2, 0.014)], 0.009, 0.003, rune, fine);
  s.lathe([0, -0.04, 0], 0.34, t => t < 0.2 ? 0.006 + 0.02 * t / 0.2 : 0.026 - 0.008 * (t - 0.2) / 0.8, bronze);
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2 + Math.PI / 4;
    s.tube([at(0.02, a, 0.09), at(0.065, a, 0)], 0.01, 0.005, bronze);
  }
  s.torus([0, 0.05, 0], 0.03, 0.009, gilded);
  // Dial: a thin gilt-lined ring on four bronze spokes, hour marks, and the hand lying across it, its tip alight.
  const y = 0.22;
  s.torus([0, y, 0], 0.17, 0.011, bronze, fine);
  s.torus([0, y + 0.008, 0], 0.17, 0.006, gilded, fine);
  s.torus([0, y, 0], 0.03, 0.01, bronze);
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12, major = i % 3 === 0;
    s.tube([at(major ? 0.11 : 0.135, a, y + 0.006), at(0.165, a, y + 0.006)], major ? 0.01 : 0.006, major ? 0.01 : 0.006, gilded, fine);
    if (major) s.tube([at(0.03, a, y), at(0.12, a, y)], 0.006, 0.006, bronze, fine);
  }
  s.extrude([[[-0.024, -0.05], [0.024, -0.05], [0.032, 0.08], [0, 0.15], [-0.032, 0.08]]], [0, y + 0.012, 0], 0.016, gilded, { ax: flat });
  s.ball([0, y + 0.024, 0.1], [0.018, 0.01, 0.026], bright);
  // Pendulum bob finial.
  s.tube([[0, 0.3, 0], [0, 0.34, 0]], 0.009, 0.009, bronze);
  s.ball([0, 0.385, 0], [0.05, 0.05, 0.022], bronze);
  s.torus([0, 0.385, 0], 0.05, 0.008, gilded, { ax: upright });
  for (const z of [0.022, -0.022]) s.ball([0, 0.385, z], 0.016, bright);
}, { smooth: 1.2 });
};
