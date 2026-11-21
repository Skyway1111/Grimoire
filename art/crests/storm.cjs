// Storm crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
const copper = finish('steel', metal(0x100909, 0x26120e, 0x4a2318, 0x743a24, 0xa05c36, 0xcf9466));
// A crackle from a to b: n kinks, alternating sides, deterministic.
const hash = i => { const s = Math.sin(i * 12.9898 + 78.233) * 43758.5453; return s - Math.floor(s); };
const zig = (a, b, n, amp, seed = 0) => Array.from({ length: n + 1 }, (_, i) => {
  const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy), o = i % n ? (i % 2 ? 1 : -1) * amp * (0.5 + hash(i + seed)) : 0;
  return [a[0] + dx * i / n - dy / l * o, a[1] + dy * i / n + dx / l * o];
});
// A polygon grown outward by d (mitred).
const grow = (P0, d) => {
  const P = P0.filter((p, i) => Math.hypot(p[0] - P0[(i + 1) % P0.length][0], p[1] - P0[(i + 1) % P0.length][1]) > 1e-6), n = P.length, o = Math.sign(P.reduce((s, p, i) => s + p[0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * p[1], 0));
  const out = (p, q) => { const l = Math.hypot(q[0] - p[0], q[1] - p[1]); return [(q[1] - p[1]) / l * o, -(q[0] - p[0]) / l * o]; };
  return P.map((p, i) => {
    const a = out(P[(i + n - 1) % n], p), b = out(p, P[(i + 1) % n]), k = d / Math.max(0.3, 1 + a[0] * b[0] + a[1] * b[1]);
    return [p[0] + (a[0] + b[0]) * k, p[1] + (a[1] + b[1]) * k];
  });
};
// Frame whose second axis (a torus's axis) is v.
const frame = v => {
  const l = Math.hypot(...v), n = v.map(x => x / l), t = Math.abs(n[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0];
  const c = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], u0 = c(t, n), lu = Math.hypot(...u0), u = u0.map(x => x / lu);
  return [u, n, c(u, n)];
};
const star = (c, r, m, k = 0.22) => { for (const a of [0, Math.PI / 2]) blade([c[0] - Math.cos(a) * r, c[1] - Math.sin(a) * r, c[2] ?? 0], [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r, c[2] ?? 0], r * k, 0.5, m); };

// LIGHTNING BOLT: forged trident whose middle tine is a burning lightning bolt, barbed glowing spearheads on the side tines.
crest('lightningbolt', () => {
  tube([[0, -0.56], [0, 0.16]], 0.05, 0.042, forge);
  for (const y of [-0.44, -0.27]) line(loopOf(circ(0, 0, 0.056, 14)).map(([x, z]) => [x, y, z]), 0.014);
  blade([0, -0.52], [0, -0.66], 0.05, 0.3, gilded);
  const collar = bez([-0.5, 0.46], [-0.32, 0.0], [0.32, 0.0], [0.5, 0.46], 22);
  puff([ribbon(collar, t => 0.035 + 0.065 * Math.sin(Math.PI * t))], 0.13, forge);
  for (const z of [0.06, -0.06]) line(at(collar.slice(3, -3), z), 0.012);
  for (const k of [-1, 1]) {
    const x = k * 0.5, head = [[0, 0.92], [0.085, 0.75], [0.06, 0.67], [0.13, 0.57], [0.03, 0.62], [0, 0.59]];
    tube([[x, 0.4], [x, 0.62]], 0.044, 0.036, forge);
    for (const z of [0.042, -0.042]) line([[x, 0.44, z], [x, 0.6, z]], 0.012, G(5.5));
    const H = sym(head).map(([u, y]) => [x + u, y]);
    plate([grow(H, 0.022)], 0.09);
    puff([H], 0.13, fire(5, 7, (px, py) => (py - 0.7) * 5));
    trim(loopOf(grow(H, 0.022)), 0.046, 0.009);
    ball([x, 0.47, 0.045], 0.028);
  }
  const B = [[-0.04, 0.98], [0.16, 0.98], [0.05, 0.66], [0.16, 0.66], [-0.1, 0.12], [-0.01, 0.5], [-0.12, 0.5]];
  plate([grow(B, 0.04)], 0.1);
  trim(loopOf(grow(B, 0.04)), 0.051, 0.011);
  puff([B], 0.17, fire(4.5, 7, (x, y) => (y - 0.5) * 2.2));
  for (const z of [0.052, -0.052]) line(at(zig([0, 0.1], [0, -0.5], 7, 0.025, 3), z), 0.016, G(5.5), 0.006);
  gem([0, 0.08, 0.07], 0.05, jewel);
});

// SPARK: jagged twin-pronged copper fork; a spark ricochets wall to wall between the prongs and bursts out the top.
crest('spark', () => {
  tube([[0, -0.6], [0, -0.2]], 0.045, 0.04, forge);
  for (const y of [-0.48, -0.33]) line(loopOf(circ(0, 0, 0.052, 14)).map(([x, z]) => [x, y, z]), 0.013);
  gem([0, -0.62, 0], 0.05, jewel);
  const yoke = bez([-0.37, 0.02], [-0.36, -0.3], [0.36, -0.3], [0.37, 0.02], 18);
  puff([ribbon(yoke, () => 0.06)], 0.13, copper);
  for (const z of [0.06, -0.06]) line(at(yoke.slice(2, -2), z), 0.011);
  for (const k of [-1, 1]) {
    const spine = [[0.37, -0.06], [0.37, 0.16], [0.47, 0.3], [0.37, 0.46], [0.42, 0.66]], w = [0.06, 0.06, 0.06, 0.055, 0.045];
    const P = [...spine.map(([x, y], i) => [x - w[i], y]), [0.46, 0.92], ...spine.slice().reverse().map(([x, y], i) => [x + w[4 - i], y])].map(([x, y]) => [k * x, y]);
    plate([P], 0.11, copper);
    trim(loopOf(P), 0.056, 0.01);
    for (const z of [0.06, -0.06]) line(at(spine.map(([x, y]) => [k * x, y]), z), 0.015, G(5.5), 0.008);
    line(at(zig([k * 0.53, 0.3], [k * 0.72, 0.4], 3, 0.02, k + 9)), 0.009, G(6), 0.004);
    line(at(zig([k * 0.5, 0.8], [k * 0.64, 0.92], 3, 0.02, k + 4)), 0.008, G(6), 0.003);
  }
  const hits = [[0, -0.16], [0.3, 0.06], [-0.36, 0.24], [0.33, 0.42], [-0.34, 0.58], [0, 0.78]];
  hits.slice(1).forEach((b, i) => line(at(zig(hits[i], b, 2, 0.012, i * 7)), 0.016 + 0.004 * i, G(4.5 + 0.6 * i), 0.018 + 0.004 * i));
  hits.slice(1, 5).forEach(([x, y]) => star([x, y, 0.03], 0.075, G(7)));
  star([0, 0.82, 0.04], 0.17, G(7), 0.2);
  star([0, 0.82, 0.02], 0.11, G(5), 0.3);
  ball([0, 0.82, 0.03], 0.04, G(7));
});

// BALL LIGHTNING: plasma orb threaded with white filaments, caged in three brass gyroscope rings on a forged axle.
crest('balllightning', () => {
  const O = [0, 0.14, 0], R = 0.25;
  S().ball(O, R, tone(sig, (nx, ny, nz) => 2 + 3.4 * Math.max(0, nz) ** 2));
  for (let i = 0; i < 7; i++) {
    const a = i * TAU / 7 + 0.4, pts = Array.from({ length: 7 }, (_, j) => {
      const r = 0.02 + 0.21 * j / 6, w = a + 0.35 * Math.sin(j * 1.7 + i) * j / 6, x = Math.cos(w) * r, y = Math.sin(w) * r;
      return [O[0] + x, O[1] + y, Math.sqrt(Math.max(0, R * R - x * x - y * y)) + 0.008];
    });
    S().stroke(pts, 0.013, 0.004, G(7));
  }
  S().ball([O[0], O[1], R - 0.02], 0.055, G(7));
  ring(0.44, 0.032, bronze, O);
  for (const z of [0.03, -0.03]) line(loopOf(circ(O[0], O[1], 0.44, 64)).map(([x, y]) => [x, y, z]), 0.009);
  ring(0.36, 0.024, bronze, O, frame([Math.sin(1.15), 0, Math.cos(1.15)]));
  ring(0.36, 0.024, bronze, O, frame([0, Math.sin(1.2), Math.cos(1.2)]));
  for (const [x, y] of [[0, 0.44], [0, -0.44], [0.44, 0], [-0.44, 0]]) gem([O[0] + x, O[1] + y, 0.03], 0.034, G(5.5));
  tube([[0, O[1] + 0.47], [0, 0.74]], 0.032, 0.024, forge);
  blade([0, 0.72], [0, 0.95], 0.05, 0.3, gilded);
  tube([[0, O[1] - 0.47], [0, -0.42]], 0.032, 0.04, forge);
  const cradle = bez([-0.34, -0.36], [-0.24, -0.6], [0.24, -0.6], [0.34, -0.36], 16);
  puff([ribbon(cradle, t => 0.03 + 0.04 * Math.sin(Math.PI * t))], 0.11, forge);
  for (const z of [0.05, -0.05]) line(at(cradle.slice(2, -2), z), 0.01);
  for (const k of [-1, 1]) ball([k * 0.34, -0.36, 0], 0.03);
});

// STATIC CAGE: copper pylon on a stack of glass insulators, crowned by a crossbar whose electrodes arc to each other and
// trail live wires down to the ground.
crest('staticcage', () => {
  const foot = [[-0.28, -0.66], [0.28, -0.66], [0.17, -0.52], [-0.17, -0.52]];
  plate([foot], 0.12);
  trim(loopOf(foot), 0.061, 0.011);
  tube([[0, -0.54], [0, 0.5]], 0.036, 0.03, copper);
  for (let i = 0; i < 5; i++) {
    const y = -0.42 + i * 0.18, r = 0.18 - i * 0.017;
    S().ball([0, y, 0], [r, 0.05, r * 0.7], nacre);
    line(loopOf(circ(0, 0, r * 0.98, 30)).map(([x, z]) => [x, y - 0.012, z * 0.7]), 0.01, G(5));
  }
  const bar = [[-0.6, 0.48], [0.6, 0.48], [0.54, 0.6], [0.08, 0.62], [0, 0.7], [-0.08, 0.62], [-0.54, 0.6]];
  plate([bar], 0.1);
  trim(loopOf(bar), 0.051, 0.01);
  blade([0, 0.68], [0, 0.94], 0.05, 0.3, gilded);
  gem([0, 0.56, 0.06], 0.04, jewel);
  for (const k of [-1, 1]) {
    ball([k * 0.66, 0.54, 0], 0.075, copper);
    ball([k * 0.66, 0.54, 0.06], 0.03, G(7));
    const sag = Array.from({ length: 14 }, (_, i) => { const t = i / 13; return [k * (0.66 + 0.12 * t - 0.12 * Math.sin(Math.PI * t)), 0.5 - 0.92 * t]; });
    line(at(sag), 0.016, G(5.5), 0.012);
    line(at(zig(sag[3], sag[9], 5, 0.03, k * 5)), 0.008, G(7), 0.004);
    ball([k * 0.78, -0.44, 0], 0.035, copper);
  }
  line(at(zig([-0.6, 0.56], [0.6, 0.56], 10, 0.06, 2).map(([x, y]) => [x, y + 0.16 * (1 - (x / 0.6) ** 2)])), 0.022, G(6.5), 0.022);
});

// TESLA CAPACITOR: copper-wound Leyden jar whose charge bands climb from dim to white-hot, a toroid crown throwing arcs.
crest('teslacapacitor', () => {
  // Glass charged in stacked bands, brighter toward the lid; a copper winding between each band and a foil foot.
  const w = 0.32, d = 0.22, y0 = -0.64, h = 0.92, base = y0 + 0.1, top = y0 + h * 0.72, levels = [2, 3.5, 5, 6.8];
  const body = sym([[0, y0], [w * 0.9, y0], [w, y0 + 0.04], [w, y0 + h * 0.74], ...bez([w, y0 + h * 0.74], [w, y0 + h * 0.92], [w * 0.72, y0 + h], [w * 0.52, y0 + h], 6).slice(1)]);
  plate([body], d, fire(0, 0, (x, y) => levels[Math.max(0, Math.min(3, Math.floor((y - base) / (top - base) * 4)))]));
  trim(loopOf(body), d / 2 + 0.004, 0.011, steel);
  plate([[[-w - 0.006, y0], [w + 0.006, y0], [w + 0.006, base], [-w - 0.006, base]]], d + 0.03, copper, 0, { rd: 0.01 });
  for (let i = 1; i <= 4; i++) {
    const y = base + (top - base) * i / 4, W = w + 0.014, D = d / 2 + 0.014;
    S().stroke([[-W, y, D], [W, y, D], [W, y, -D], [-W, y, -D], [-W, y, D]], 0.022, 0.022, copper);
  }
  plate([[[-0.2, y0 + h - 0.015], [0.2, y0 + h - 0.015], [0.19, y0 + h + 0.05], [-0.19, y0 + h + 0.05]]], d + 0.02);
  line([[-0.2, y0 + h + 0.05, d / 2 + 0.01], [0.2, y0 + h + 0.05, d / 2 + 0.01]], 0.01);
  tube([[0, 0.3], [0, 0.44]], 0.04, 0.034, copper);
  const tilt = 0.6, crown = frame([0, Math.cos(tilt), Math.sin(tilt)]), C0 = [0, 0.5, 0];
  ring(0.27, 0.065, forge, C0, crown);
  S().torus(C0.map((v, i) => v + crown[1][i] * 0.062), 0.27, 0.014, gilded, { ax: crown });
  ball([0, 0.52, 0.02], 0.075, G(7));
  for (const [a, l, s] of [[1.57, 0.36, 1], [1.0, 0.34, 2], [2.14, 0.34, 3], [0.4, 0.32, 4], [2.74, 0.32, 5]])
    line(at(zig([Math.cos(a) * 0.32, 0.5 + Math.sin(a) * 0.14], [Math.cos(a) * (0.32 + l), 0.5 + Math.sin(a) * (0.14 + l)], 5, 0.03, s)), 0.015, G(6.5), 0.004);
});
};
