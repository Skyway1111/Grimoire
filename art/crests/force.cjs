// Force crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// Arc of radius r about (cx, cy) from angle a0 to a1, n points inclusive.
const arc = (cx, cy, r, a0, a1, n = 24) => Array.from({ length: n }, (_, i) => [cx + Math.cos(a0 + (a1 - a0) * i / (n - 1)) * r, cy + Math.sin(a0 + (a1 - a0) * i / (n - 1)) * r]);
const p2 = (r, a, c = [0, 0]) => [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r];
// Tapered glowing streak: thick in the middle, pointed at both ends.
const streak = (pts, w, m, z = 0) => S().stroke(at(pts, z), t => 0.004 + w * Math.sin(Math.PI * t) ** 0.7, 0, m);
// Chain of n stadium links from a to b, alternately face-on and edge-on.
const chain = (a, b, n, r = 0.034, m = steel, w = 0.013) => {
  const d = [b[0] - a[0], b[1] - a[1]], L = Math.hypot(...d), u = [d[0] / L, d[1] / L], v = [-u[1], u[0]], h = L / n * 0.66 - r;
  const loop = loopOf([...arc(h, 0, r, -Math.PI / 2, Math.PI / 2, 7), ...arc(-h, 0, r, Math.PI / 2, 1.5 * Math.PI, 7)]);
  for (let i = 0; i < n; i++) {
    const c = [a[0] + d[0] * (i + 0.5) / n, a[1] + d[1] * (i + 0.5) / n];
    line(loop.map(([s, t]) => i % 2 ? [c[0] + u[0] * s + v[0] * t, c[1] + u[1] * s + v[1] * t, 0] : [c[0] + u[0] * s, c[1] + u[1] * s, t]), w, m);
  }
};

// FORCE: gravity well: black singularity swallowing a spiral of light inside twin tilted halos, a forged annulus
// whose four arrowheads all point inward.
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
    const a = i * Math.PI / 2, head = [p2(0.585, a), p2(0.92, a + 0.17), p2(0.84, a), p2(0.92, a - 0.17)];
    plate([head], 0.08, forge, -0.01);
    trim(loopOf(head), 0.035, 0.011);
    line([polar(0.83, a, 0.045), polar(0.65, a, 0.045)], 0.018, G(5.5), 0.006);
  }
  for (let i = 0; i < 3; i++) {
    const a0 = i * TAU / 3;
    streak(Array.from({ length: 16 }, (_, j) => { const t = j / 15, r = 0.44 - 0.24 * t; return polar(r, a0 - 2.2 * t); }), 0.03, G(5), 0.03);
  }
  S().ball([0, 0, 0], 0.17, black);
  ring(0.2, 0.026, G(6.5));
  for (const k of [-1, 1]) {
    const u = [Math.SQRT1_2, k * Math.SQRT1_2, 0], v = [-k * 0.42, 0.42, 0.8];
    const orbit = Array.from({ length: 49 }, (_, i) => { const t = i / 48 * TAU; return u.map((_, j) => 0.4 * (Math.cos(t) * u[j] + Math.sin(t) * v[j] / Math.hypot(...v))); });
    S().stroke(orbit, 0.012, 0.012, G(5.5));
    S().ball(orbit[k > 0 ? 10 : 34], 0.03, jewel);
  }
});

// Bellows of forged boards with a turbine rose on its face, a bronze nozzle blasting three widening rings of gale.
crest('galebellows', () => {
  const half = [...bez([0.04, 0.07], [-0.12, 0.12], [-0.24, 0.34], [-0.46, 0.33], 10), ...bez([-0.46, 0.33], [-0.68, 0.32], [-0.76, 0.14], [-0.76, 0], 8).slice(1)];
  const body = [...half, ...half.slice(0, -1).reverse().map(([x, y]) => [x, -y])].map(([x, y]) => [x - 0.02, y]);
  plate([body], 0.12);
  trim(loopOf(body), 0.062, 0.014);
  const c = [-0.42, 0];
  plate([circ(c[0], c[1], 0.2, 40)], 0.15, pitch);
  for (const z of [0.076, -0.076]) line(loopOf(circ(c[0], c[1], 0.2, 40)).map(([x, y]) => [x, y, z]), 0.015);
  for (let i = 0; i < 6; i++) {
    const a = i * TAU / 6;
    for (const z of [0.08, -0.08]) streak(Array.from({ length: 8 }, (_, j) => { const t = j / 7; return p2(0.04 + 0.14 * t, a + 1.1 * t, c); }), 0.03, G(5.5), z);
  }
  gem([c[0], c[1], 0.07], 0.05);
  tube([[-0.78, 0, 0], [-0.84, 0, 0]], 0.03, 0.03, forge);
  ring(0.05, 0.018, gilded, [-0.87, 0, 0]);
  tube([[0.02, 0, 0], [0.3, 0, 0]], 0.065, 0.035, bronze);
  for (const x of [0.06, 0.26]) line(loopOf(circ(0, 0, x > 0.1 ? 0.042 : 0.062, 14)).map(([y, z]) => [x, y, z]), 0.012);
  for (const [r, s, k] of [[0.16, 0.6, 6.5], [0.32, 0.68, 5.5], [0.5, 0.74, 4.5]]) streak(arc(0.3, 0, r, -s, s, 20), 0.036, G(k));
});

// Plumb-bob monolith hung from a shackle, chained down into a glowing rune well, chevrons on its face bearing down.
crest('gravityanchor', () => {
  ring(0.075, 0.024, gilded, [0, 0.83, 0]);
  chain([0, 0.76], [0, 0.42], 3, 0.038, steel, 0.016);
  const top = 0.44, tip = -0.56, yb = 0.18, w = 0.34, d = 0.17;
  crystal([0, top], [0, tip], w, d, (top - yb) / (top - tip), forge);
  S().ball([0, top, 0], [0.11, 0.035, 0.08], gilded);
  line(loopOf([[0, top], [w, yb], [0, tip], [-w, yb]]), 0.016);
  const face = (x, y) => d * (1 - Math.abs(x) / w - (yb - y) / (yb - tip)) + 0.012;
  for (const [y0, a] of [[-0.06, 0.16], [-0.26, 0.11]]) for (const k of [-1, 1])
    line([[-a, y0 + a * 0.8], [0, y0], [a, y0 + a * 0.8]].map(([x, y]) => [x, y, k * face(x, y)]), 0.02, G(6), 0.02);
  for (const k of [-1, 1]) gem([0, yb, k * (d + 0.01)], 0.04, jewel);
  for (const k of [-1, 1]) chain([k * w * 0.8, yb - 0.08], [k * 0.5, -0.6], 4, 0.036, steel, 0.014);
  const ell = (rx, ry, n = 48) => Array.from({ length: n }, (_, i) => [Math.cos(i * TAU / n) * rx, -0.64 + Math.sin(i * TAU / n) * ry]);
  line(loopOf(ell(0.52, 0.13)), 0.026, G(6));
  line(loopOf(ell(0.76, 0.19)).slice(26, 47), 0.016, G(4.5));
  for (let i = 0; i < 8; i++) { const a = i * TAU / 8 + 0.2; gem([Math.cos(a) * 0.52, -0.64 + Math.sin(a) * 0.13, 0.02], 0.028, G(6)); }
});

// Amethyst counterweight with a crescent sling-arm sweeping round it, trailing motion arcs, a foe cradled in the cup at its head.
crest('orbitalsling', () => {
  const c = [-0.1, -0.12], R = 0.56, a0 = 3.7, a1 = 0.55;
  const spine = arc(c[0], c[1], R, a0, a1, 30);
  const arm = ribbon(spine, t => t < 0.75 ? 0.012 + 0.08 * (t / 0.75) ** 0.8 : 0.092 - 0.17 * (t - 0.75));
  plate([arm], 0.1);
  trim(loopOf(arm), 0.052, 0.012);
  for (const z of [0.052, -0.052]) line(at(spine.slice(4, -3), z), t => 0.004 + 0.016 * t, G(5.5));
  const mid = p2(R * 0.92, (a0 + a1) / 2, c);
  tube([c, mid], 0.034, 0.026, forge);
  line([c, mid].map(([x, y]) => [x, y, 0.03]), 0.01);
  for (let k = 1; k <= 2; k++) streak(arc(c[0], c[1], R + k * 0.12, a0 - 0.2 * k, a1 + 0.9 + 0.15 * k, 24), 0.018 / k, G(5.5 - k), -0.02);
  crystal([c[0], c[1] + 0.25], [c[0], c[1] - 0.25], 0.16, 0.12, 0.5, shard(2.5, 6.5));
  ring(0.25, 0.022, gilded, [c[0], c[1], 0]);
  const a = a1 - 0.24, orb = p2(R, a, c), back = a + Math.PI / 2;
  S().ball([orb[0], orb[1], 0], 0.085, hot);
  for (const z of [0.03, -0.03]) line(at(arc(orb[0], orb[1], 0.115, back - 1.9, back + 1.9, 18), z), 0.024, gilded, 0.024);
  for (let k = 0; k < 3; k++) streak(arc(orb[0], orb[1], 0.17 + k * 0.06, a - 0.5 - k * 0.1, a + 0.5 + k * 0.1, 10).map(([x, y]) => [x + Math.cos(a) * 0.02 * k, y + Math.sin(a) * 0.02 * k]), 0.014 - 0.003 * k, G(6 - k));
});

// Fluted forged trough, open to the sky: pale ribbons of mist stream in from both sides and spiral into one dense
// knot, which drips from the spout as a single bright bead.
crest('aethertrough', () => {
  const c = [0, 0.14], R0 = 0.64, R1 = 0.44;
  const U = [...arc(c[0], c[1], R0, Math.PI, TAU, 32), ...arc(c[0], c[1], R1, TAU, Math.PI, 26)];
  plate([U], 0.14);
  trim(loopOf(U), 0.072, 0.014);
  for (let i = 1; i < 12; i++) {
    const a = Math.PI + i * Math.PI / 12;
    for (const z of [0.074, -0.074]) line([[...p2(R1 + 0.04, a, c), z], [...p2(R0 - 0.04, a, c), z]], 0.018, G(3.5));
  }
  for (const k of [-1, 1]) {
    plate([[[k * (R1 - 0.04), c[1]], [k * (R0 + 0.05), c[1]], [k * (R0 + 0.05), c[1] + 0.07], [k * (R1 - 0.04), c[1] + 0.07]]], 0.17);
    trim([[k * (R1 - 0.04), c[1] + 0.07], [k * (R0 + 0.05), c[1] + 0.07]], 0.086, 0.012);
  }
  plate([[[-0.07, c[1] - R0 + 0.02], [0.07, c[1] - R0 + 0.02], [0.03, -0.62], [-0.03, -0.62]]], 0.1);
  S().ball([0, -0.72, 0], [0.05, 0.065, 0.05], hot);
  // Mist: a cloud scroll that unrolls into a ribbon, faint at the curl and brightening as it is drawn in.
  const mist = tone(sig, (nx, ny, nz, x, y) => 6.8 - 2.4 * Math.min(1, Math.hypot(x, y + 0.04) / 0.85));
  const len = P => P.slice(1).reduce((s, p, i) => s + Math.hypot(p[0] - P[i][0], p[1] - P[i][1]), 0);
  const wisp = (k, cx, cy, size, w, end, z) => {
    const curl = Array.from({ length: 14 }, (_, i) => { const t = i / 13, a = Math.PI / 2 - 1.7 * Math.PI * (1 - t); return [k * (cx + Math.cos(a) * size * (0.2 + 0.8 * t)), cy + Math.sin(a) * size * (0.2 + 0.8 * t)]; });
    const run = bez([k * cx, cy + size], [k * (cx - 0.3), cy + size + 0.06], [k * end[0] * 2.4, end[1] + 0.3], [k * end[0], end[1]], 18);
    const sp = [...curl, ...run.slice(1)], n = len(curl) / len(sp);
    S().stroke(at(sp, z), t => t < n ? 0.005 + w * t / n : 0.005 + w * ((1 - t) / (1 - n)) ** 0.7, 0, mist);
    const side = run.map((p, i) => {
      const a = run[Math.max(0, i - 1)], b = run[Math.min(run.length - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]), o = 0.055 * k * (1 - i / (run.length - 1));
      return [p[0] - (b[1] - a[1]) / l * o, p[1] + (b[0] - a[0]) / l * o];
    });
    streak(side.slice(2), w * 0.5, mist, z - 0.01);
  };
  for (const k of [-1, 1]) {
    wisp(k, 0.64, 0.52, 0.12, 0.036, [0.1, 0.04], 0.1);
    wisp(k, 0.82, 0.1, 0.09, 0.028, [0.16, -0.04], 0.08);
  }
  S().ball([0, -0.04, 0.08], 0.09, hot);
  line(Array.from({ length: 30 }, (_, i) => { const t = i / 29, a = t * 4.8, r = 0.2 * (1 - 0.65 * t); return [Math.cos(a) * r, -0.04 + Math.sin(a) * r * 0.8, 0.14]; }), 0.013, G(6.5));
});
};
