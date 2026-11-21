// Storm crests, one per spell (towers.md): violet discharge on dark iron keylines, bound in copper. Motif: the zigzag.
module.exports = (kit, { crest, forge, sig, tone, at, loopOf, circ, polar, tube, line, plate, ring, ball, gem, blade, G, S, zig, grow, outline, frame, inlay, wire, star }) => {
const { TAU, finish, metal } = kit;
const copper = finish('steel', metal(0x100909, 0x26120e, 0x4a2318, 0x743a24, 0xa05c36, 0xcf9466));
// Glow cut along a spine into two facets: the side facing the upper-left key light at stop hi, the other at lo.
const facets = (sp, lo, hi) => tone(sig, (nx, ny, nz, x, y) => {
  let best = Infinity, side = 0;
  for (let i = 0; i + 1 < sp.length; i++) {
    const [ax, ay] = sp[i], dx = sp[i + 1][0] - ax, dy = sp[i + 1][1] - ay, t = Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)));
    const d = Math.hypot(x - ax - dx * t, y - ay - dy * t);
    if (d < best) { best = d; side = (dx * (y - ay) - dy * (x - ax)) * (-0.6 * -dy + 0.8 * dx) > 0 ? 1 : -1; }
  }
  return side > 0 ? hi : lo;
});
// A bolt along a jagged spine: violet facets tapering to its point on its keyline, a white-hot ridge.
const bolt = (sp, w, lo = 5, hi = 6, z = 0) => {
  inlay(outline(sp, t => w * (1 - 0.92 * t) + 0.004), facets(sp, lo, hi), z);
  S().stroke(at(sp.slice(0, -1), z + 0.04), t => w * 0.22 * (1 - t) + 0.004, 0.004, G(7));
};

// LIGHTNING BOLT: storm-eye. An iron ring studded in copper holds a turning storm; one great bolt splits it top to
// bottom, wide where it leaves the sky, and arcs leap from it to the rim.
crest('lightningbolt', () => {
  const R0 = 0.52, R1 = 0.42;
  plate([circ(0, 0, R0, 56), circ(0, 0, R1, 48).reverse()], 0.1);
  for (const r of [R0, R1]) line(at(loopOf(circ(0, 0, r, 56)), 0.052), 0.012, copper);
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12 + TAU / 24;
    if (Math.abs(Math.sin(a)) < 0.97) ball(polar(R0 + 0.02, a, 0.02), 0.035, copper);
  }
  S().ball([0, 0, -0.04], [R1, R1, 0.03], { ...forge, mod: () => -0.25 });
  // The storm's arms wind in to its eye.
  for (let i = 0; i < 3; i++) {
    const a0 = i * TAU / 3 + 0.5;
    S().stroke(at(Array.from({ length: 18 }, (_, j) => polar(0.4 - 0.3 * j / 17, a0 + 2.4 * j / 17)), 0.0), t => 0.05 * (1 - t) + 0.008, 0, G(4.6));
  }
  ball([0, 0, 0.0], 0.07, G(5.2));
  // The bolt, wide where it leaves the sky, narrowing to its strike; a crown of three sparks where it leaves the ring.
  bolt([[0.03, 0.9], [-0.12, 0.44], [0.11, 0.2], [-0.1, -0.2], [0.07, -0.34], [-0.02, -0.74]], 0.11, 5, 6, 0.03);
  for (const k of [-1, 1]) star([k * 0.2, 0.66, 0.05], 0.09, G(6.5), 0.22);
  for (const [y, k] of [[0.3, 1], [-0.05, -1], [-0.32, 1]]) wire(zig([k * 0.07, y], polar(R1 - 0.01, k > 0 ? 0.2 * (y + 0.6) : Math.PI - 0.3 * y), 3, 0.025, 20 + y * 10), 0.012, G(6.4), 0.05);
});

// SPARK: a diamond chamber of iron walls; a spark ricochets wall to wall up through it and bursts out the top.
crest('spark', () => {
  const D = s => [[0, 0.74 * s], [0.56 * s, -0.02 * s], [0, -0.8 * s], [-0.56 * s, -0.02 * s]], inner = D(0.8);
  plate([D(1), inner.slice().reverse()], 0.1);
  for (const [L, z] of [[D(1), 0.052], [inner, 0.052]]) line(at(loopOf(L), z), 0.013, copper);
  for (const p of D(1)) ball([p[0], p[1], 0.03], 0.045, copper);
  // Bounce points on the inner walls, alternating sides, climbing.
  const wall = (y, side) => { const top = inner[0][1], mid = inner[1][1], bot = inner[2][1], half = inner[1][0];
    return [side * half * (y > mid ? (top - y) / (top - mid) : (y - bot) / (mid - bot)), y]; };
  const hits = [[0, -0.6], wall(-0.36, 1), wall(-0.12, -1), wall(0.1, 1), wall(0.3, -1), [0, 0.74]];
  hits.slice(1).forEach((b, i) => wire(zig(hits[i], b, 3, 0.02, i * 5), 0.02 + 0.004 * i, G(5.4 + 0.3 * i), 0.03));
  hits.slice(1, 5).forEach(([x, y]) => { star([x, y, 0.06], 0.07, G(7)); ball([x, y, 0.06], 0.02, G(7)); });
  star([0, 0.8, 0.07], 0.2, G(6.5), 0.2);
  star([0, 0.8, 0.06], 0.13, G(4.5), 0.32);
  for (const a of [Math.PI / 4, -Math.PI / 4]) blade([-Math.cos(a) * 0.1, 0.8 - Math.sin(a) * 0.1, 0.065], [Math.cos(a) * 0.1, 0.8 + Math.sin(a) * 0.1, 0.065], 0.016, 0.5, G(6));
  ball([0, 0.8, 0.08], 0.04, G(7));
});

// BALL LIGHTNING: a plasma orb threaded with filaments, girdled in copper, gliding up and out of a crackling wake.
crest('balllightning', () => {
  const O = [0.2, 0.24], R = 0.3, back = [-0.78, -0.62], d = Math.atan2(back[1] - O[1], back[0] - O[0]);
  const wake = [polar(R * 0.95, d + Math.PI / 2), polar(R * 0.95, d - Math.PI / 2)].map(p => [O[0] + p[0], O[1] + p[1]]);
  plate([grow([wake[0], ...circ(...O, R, 24, d + Math.PI / 2, d + 3 * Math.PI / 2), wake[1], back], 0.03)], 0.07, forge, -0.05, { rd: 0.01 });
  for (let i = 0; i < 5; i++) {
    const s = (i - 2) / 2, a = d + s * 0.32, from = [O[0] + Math.cos(a) * R * 0.8, O[1] + Math.sin(a) * R * 0.8], len = 0.86 - 0.24 * Math.abs(s);
    wire(zig(from, [from[0] + Math.cos(d + s * 0.12) * len, from[1] + Math.sin(d + s * 0.12) * len], 6, 0.035 * (1 - 0.4 * Math.abs(s)), 0, 0), 0.026 - 0.007 * Math.abs(s), G(5.9 - 0.5 * Math.abs(s)), 0.02);
  }
  S().ball([...O, 0], R, tone(sig, (nx, ny, nz) => 1.5 + 2.6 * Math.max(0, nz) ** 3));
  for (let i = 0; i < 9; i++) {
    const a = i * TAU / 9 + 0.3, pts = Array.from({ length: 8 }, (_, j) => {
      const r = 0.03 + 0.25 * j / 7, w = a + 0.5 * Math.sin(j * 1.9 + i) * j / 7, x = Math.cos(w) * r, y = Math.sin(w) * r;
      return [O[0] + x, O[1] + y, Math.sqrt(Math.max(0, R * R - x * x - y * y)) + 0.01];
    });
    S().stroke(pts, 0.016, 0.005, G(6.5));
  }
  S().ball([...O, R - 0.03], 0.08, G(7));
  ring(R + 0.012, 0.022, G(5), [...O, 0]);
  const girdle = frame([0.35, 0.94, 0.5]);
  ring(R + 0.07, 0.024, copper, [...O, 0], girdle);
  for (const t of [0.4, 2.0, 3.6, 5.2]) ball([O[0] + (R + 0.07) * (Math.cos(t) * girdle[0][0] + Math.sin(t) * girdle[2][0]), O[1] + (R + 0.07) * (Math.cos(t) * girdle[0][1] + Math.sin(t) * girdle[2][1]),
    (R + 0.07) * (Math.cos(t) * girdle[0][2] + Math.sin(t) * girdle[2][2])], 0.032, G(6));
});

// STATIC CAGE: three copper insulator knobs in iron rings, strung into a live triangle; chevrons drive inward to its heart.
crest('staticcage', () => {
  const V = [[0, 0.8], [0.72, -0.5], [-0.72, -0.5]];
  V.forEach((p, i) => {
    const q = V[(i + 1) % 3], dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy), a = [p[0] + dx / l * 0.13, p[1] + dy / l * 0.13], b = [q[0] - dx / l * 0.13, q[1] - dy / l * 0.13];
    wire(zig(a, b, 10, 0.04, 0, 0), 0.02, G(5.6), 0.01);
    wire(zig(a, b, 10, 0.04, 0, 0), 0.007, G(7), 0.035);
  });
  for (const [x, y] of V) {
    ring(0.12, 0.034, forge, [x, y, 0]);
    line(at(loopOf(circ(x, y, 0.12, 24)), 0.034), 0.01, copper);
    ball([x, y, 0], 0.075, copper);
    ball([x, y, 0.06], 0.035, G(7));
    for (let j = 0; j < 4; j++) { const a = j * TAU / 4 + 0.4 + x; line(at(zig([x + Math.cos(a) * 0.15, y + Math.sin(a) * 0.15], [x + Math.cos(a) * 0.24, y + Math.sin(a) * 0.24], 2, 0.015, j)), 0.007, G(6.5), 0.003); }
  }
  const c = [0, -0.07];
  V.forEach(([x, y]) => {
    const dx = x - c[0], dy = y - c[1], l = Math.hypot(dx, dy), u = [dx / l, dy / l], p = [c[0] + u[0] * 0.34, c[1] + u[1] * 0.34], n = [-u[1], u[0]];
    const chev = [[p[0] + u[0] * 0.1 + n[0] * 0.09, p[1] + u[1] * 0.1 + n[1] * 0.09], [p[0], p[1]], [p[0] + u[0] * 0.1 - n[0] * 0.09, p[1] + u[1] * 0.1 - n[1] * 0.09]];
    bolt(chev, 0.03, 5, 6);
  });
  const tri = V.map(([x, y]) => [c[0] + (x - c[0]) * 0.2, c[1] + (y - c[1]) * 0.2]);
  plate([grow(tri, 0.02)], 0.1);
  line(at(loopOf(grow(tri, 0.02)), 0.052), 0.01, copper);
  gem([...c, 0.06], 0.05, G(6.5));
});

// TESLA CAPACITOR: a copper-wound coil whose charge bands climb from dim to white-hot, under an iron toroid crown
// throwing forked streamers.
crest('teslacapacitor', () => {
  const y0 = -0.74, y1 = 0.2, R = 0.1;
  tube([[0, y0], [0, y1]], R, R * 0.85, forge);
  S().stroke(Array.from({ length: 220 }, (_, i) => { const t = i / 219, a = t * TAU * 11, r = R * (1 - 0.15 * t) + 0.012; return [Math.cos(a) * r, y0 + 0.08 + (y1 - y0 - 0.16) * t, Math.sin(a) * r]; }), 0.012, 0.012, copper);
  [2.5, 3.6, 4.7, 5.8, 7].forEach((k, i) => { const y = y0 + 0.16 + i * 0.17; line(loopOf(circ(0, 0, R * (1 - 0.15 * (y - y0) / (y1 - y0)) + 0.03, 20)).map(([x, z]) => [x, y, z]), 0.02, G(k)); });
  ring(0.24, 0.026, copper, [0, y0 + 0.04, 0], frame([0, 0.92, 0.38]));
  ring(0.17, 0.02, copper, [0, y0 + 0.04, 0], frame([0, 0.92, 0.38]));
  const tilt = frame([0, 0.88, 0.48]), C0 = [0, 0.4, 0];
  ring(0.3, 0.085, forge, C0, tilt);
  for (const s of [-1, 1]) S().torus(C0.map((v, i) => v + tilt[1][i] * 0.05 * s), 0.3, 0.012, copper, { ax: tilt });
  tube([[0, y1], [0, 0.4]], 0.05, 0.04, forge);
  ball([0, 0.42, 0.02], 0.07, G(7));
  // The stored charge leaves as one bolt straight up off the crown; sparks stand on the toroid's rim.
  bolt([[0, 0.46], [-0.08, 0.66], [0.07, 0.72], [-0.01, 0.95]], 0.075, 5, 6, 0.05);
  for (const x of [-0.3, 0.3]) star([x, 0.44, 0.1], 0.09, G(6.5));
});
};
