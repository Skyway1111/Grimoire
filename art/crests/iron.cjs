// Iron crests, one per spell (towers.md): honed steel that flashes in the crest's key light, on black forged iron set
// with polished rivets; white-hot only on edges and where the metal is fresh from the fire. Motif: the blade and the rivet.
module.exports = (kit, C) => {
const { crest, gilded, tone, sig, circ, at, loopOf, plate, ball, ring, line, G, S, outline, grow, wire, bez, sym } = C;
// The kit's crystal has no side axis for an axis straight along Z: lean such a one a hair off it.
const crystal = (a, b, ...o) => C.crystal(a, Math.hypot(b[0] - a[0], b[1] - a[1]) < 1e-6 ? [b[0] + 1e-3, b[1], b[2]] : b, ...o);
const { TAU, bake, darkIron, darkStone, silver, bronze, finish, metal } = kit;
const add = (a, b, k = 1) => a.map((v, i) => v + (b[i] ?? 0) * k);
const polar = (c, r, a) => [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r];

// Iron's own metal: a neutral mirror steel (the kit's silver runs teal), for rivets and rings.
const chrome = finish('steel', metal(0x06080c, 0x131820, 0x2a323e, 0x525c6a, 0x8a94a2, 0xc6ced8, 0xf4f7fa));
const stud = { ...chrome, mod: () => 0.2 };
// Black forged iron burns at the bottom of the glow ramp: neither moon nor lantern can warm it, and the aura outlines it.
const jet = G(0.5), coarse = () => ({ res: S().res * 2 }); // flat black needs few splats
// Honed steel: each facet takes the stop its slant to the key light (upper left) gives, or the heat at (x, y) if hotter.
const key = (nx, ny, nz) => Math.max(0, 0.5 * ny - 0.42 * nx + 0.76 * Math.abs(nz)) ** 1.6;
const honed = heat => tone(sig, (nx, ny, nz, x, y) => Math.max(2.5 + 4.5 * key(nx, ny, nz), heat ? heat(x, y) : 0));
const steel = honed();
// Steel turned on a lathe and cut into flutes n to the half turn: the key light reads each flute flat.
const fluted = (n, lo = 1.5, hi = 7) => tone(sig, (nx, ny, nz) => {
  const r = Math.hypot(nx, nz), a = Math.round(Math.atan2(nx, nz) / (Math.PI / n)) * Math.PI / n;
  return lo + (hi - lo) * key(Math.sin(a) * r, ny, Math.cos(a) * r);
});
// A convex outline raised to a ridge: each edge's face climbs inward at slope s; edges flagged in `open` stand upright
// (where the pieces of a longer blade meet).
const facet = (P, m, z = 0, s = 0.9, open = []) => {
  const n = P.length, cx = P.reduce((a, p) => a + p[0], 0) / n, cy = P.reduce((a, p) => a + p[1], 0) / n;
  const o = Math.sign(P.reduce((a, p, i) => a + p[0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * p[1], 0));
  const planes = [{ n: [0, 0, -1], d: 0.02 }];
  let size = 0;
  P.forEach((p, i) => {
    const q = P[(i + 1) % n], dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy);
    size = Math.max(size, Math.hypot(p[0] - cx, p[1] - cy));
    if (l < 1e-6) return;
    const ox = dy / l * o, oy = -dx / l * o, e = ox * (p[0] - cx) + oy * (p[1] - cy), k = open[i] ? 0 : s, L = Math.hypot(k, 1);
    planes.push(k ? { n: [k * ox / L, k * oy / L, 1 / L], d: k * e / L } : { n: [ox, oy, 0], d: e });
  });
  const solid = S().poly([cx, cy, z], planes, m);
  for (const f of solid.faces) f.r = size * 1.2;
  solid.br = size + 0.4;
};
// A blade along a spine at half-width w(t): quads that each ridge like `facet`, so the ridge follows the spine; on its
// black keyline unless kl is 0.
const strip = (sp, w, m, z = 0, s = 0.9, kl = 0.024) => {
  const O = outline(sp, w), n = sp.length;
  if (kl) plate([grow(O, kl)], 0.05, jet, z - 0.04, { rd: 0.008 });
  for (let i = 0; i < n - 1; i++) facet([O[i], O[i + 1], O[2 * n - 2 - i], O[2 * n - 1 - i]], m, z, s, [false, true, false, true]);
};
// A convex blade on its black keyline.
const edged = (P, m = steel, z = 0, s = 0.9, open) => {
  plate([grow(P, 0.026)], 0.05, jet, z - 0.04, { rd: 0.008 });
  facet(P, m, z, s, open);
};
const rivet = (p, r = 0.028) => ball([p[0], p[1], p[2] ?? 0.07], r, stud);
// A cold bright edge round black iron (lit chrome would take a lantern's warmth).
const edge = G(5), rim = (P, z, r = 0.01) => line(at(loopOf(P), z), r, edge);

// CRUCIBLE SPIKE: a crown of five honed lances, the middle one tallest, thrust up through a pointed collar of black
// iron; white-hot where they break through.
crest('cruciblespike', () => {
  const top = x => -0.15 + 0.05 * (1 - (x / 0.54) ** 2), heat = (x, y) => 7.6 - 20 * (y - top(x) - 0.03);
  [-2, -1, 0, 1, 2].forEach(k => {
    const a = k * 0.13, L = [1.12, 0.98, 0.8][Math.abs(k)], hw = [0.1, 0.08, 0.07][Math.abs(k)], b = [k * 0.18, -0.25];
    const P = (r, w = 0) => [b[0] + Math.sin(a) * r - Math.cos(a) * w, b[1] + Math.cos(a) * r + Math.sin(a) * w];
    edged([P(0, -0.04), P(L - 0.3, -hw), P(L), P(L - 0.3, hw), P(0, 0.04)], honed(heat), 0, 1.1);
  });
  const collar = [...Array.from({ length: 13 }, (_, i) => { const x = -0.54 + 1.08 * i / 12; return [x, top(x)]; }), [0.46, -0.35], [0, -0.59], [-0.46, -0.35]];
  plate([collar], 0.16, jet, 0.06, coarse());
  line(at(collar.slice(0, 13).map(([x, y]) => [x * 0.97, y - 0.012]), 0.146), 0.014, G(7));
  rim(collar, 0.146);
  for (const x of [-0.36, -0.18, 0, 0.18, 0.36]) rivet([x, -0.26 - 0.08 * (1 - Math.abs(x) / 0.36), 0.15], 0.032);
});

// CALTROP FORGE: a great four-point caltrop of honed steel riveted at its heart, set across a toothed black gear with a
// white-hot seam.
crest('caltropforge', () => {
  const O = [0, 0.1], n = 12, Ri = 0.42, Ro = 0.52, Rt = 0.64, step = TAU / n, gear = [];
  for (let i = 0; i < n; i++) {
    const a = Math.PI / 2 + i * step;
    gear.push(polar(O, Ro, a - 0.5 * step), polar(O, Ro, a - 0.3 * step), polar(O, Rt, a - 0.17 * step), polar(O, Rt, a + 0.17 * step), polar(O, Ro, a + 0.3 * step));
  }
  plate([gear], 0.12, jet, 0, coarse());
  rim(gear, 0.062);
  line(at(loopOf(circ(...O, Ri - 0.004, 56)), 0.065), 0.011, edge);
  wire(loopOf(circ(...O, Ri - 0.05, 56)), 0.012, G(6), 0.0);
  for (let i = 0; i < n; i++) rivet([...polar(O, (Ro + Rt) / 2 + 0.005, Math.PI / 2 + i * step), 0.07], 0.024);
  for (let i = 0; i < 4; i++) {
    const a = Math.PI / 4 + i * Math.PI / 2;
    edged([polar(O, 0.19, a - Math.PI / 2), polar(O, 0.93, a), polar(O, 0.19, a + Math.PI / 2)], steel, 0.06, 1.0, [false, false, true]);
  }
  ball([...O, 0.22], 0.07, stud);
  ball([...O, 0.29], 0.022, G(7));
});

// CHAIN HARPOON: a barbed harpoon of honed steel flung corner to corner through a hoop of heavy chain round a black heart.
crest('chainharpoon', () => {
  const A = [-0.7, -0.6], B = [0.76, 0.88], L = Math.hypot(B[0] - A[0], B[1] - A[1]), u = [(B[0] - A[0]) / L, (B[1] - A[1]) / L], nn = [-u[1], u[0]];
  const on = (s, k = 0) => [A[0] + u[0] * s * L + nn[0] * k, A[1] + u[1] * s * L + nn[1] * k];
  // the shaft and its butt ring
  strip([on(0.02), on(0.72)], () => 0.032, steel, 0, 1.0);
  for (const s of [0.1, 0.6]) S().stroke(at([on(s - 0.012), on(s + 0.012)], 0.03), 0.045, 0.045, stud);
  ring(0.06, 0.02, stud, [...on(-0.03), 0]);
  // the head: a leaf blade and two barbs swept back
  edged([on(0.68, -0.03), on(0.8, -0.13), on(1), on(0.8, 0.13), on(0.68, 0.03)], steel, 0.03, 1.0);
  for (const k of [-1, 1]) edged([on(0.8, k * 0.13), on(0.71, k * 0.05), on(0.62, k * 0.22)], steel, 0.02, 1.0);
  line(at([on(0.8, 0), on(0.985, 0)], 0.1), 0.01, G(7));
  rivet([...on(0.69), 0.06], 0.036);
  // the hoop of chain, passing over the shaft above and under it below
  const M = on(0.36), R = 0.36, al = Math.atan2(u[1], u[0]), N = 14;
  plate([circ(...M, R + 0.03, 40)], 0.04, jet, -0.09, coarse());
  for (let i = 0; i < N; i++) {
    const p = (i + 0.5) * TAU / N + al, c = [...polar(M, R, p), 0.07 * Math.cos(p - al)], t = [-Math.sin(p), Math.cos(p), 0];
    const e = i % 2 ? [0, 0, 1] : [Math.cos(p), Math.sin(p), 0];
    link(add(c, [0, 0, -0.05]), t, e, 0.22, 0.13, 0.04, jet);
    link(c, t, e, 0.22, 0.13, 0.026, steel);
  }
});

// GUILLOTINE PENDULUM: a pointed gallows arch of black iron, a crescent blade of honed steel swinging from its peak, its
// edge white-hot.
crest('guillotinependulum', () => {
  const y0 = 0.1, c = 0.24, X = 0.56, foot = -0.54;
  const arc = (R, k, N = 14) => { const a0 = Math.acos(-(c) / R); return Array.from({ length: N }, (_, i) => { const a = Math.PI + (a0 - Math.PI) * i / (N - 1); return [k * (c + R * Math.cos(a)), y0 + R * Math.sin(a)]; }); };
  const Ro = c + X + 0.065, Ri = c + X - 0.065;
  // the arch, filled black: a void the blade swings in
  const outer = [[-(X + 0.065), foot], ...arc(Ro, 1), ...arc(Ro, -1).reverse().slice(1), [X + 0.065, foot], [X, foot - 0.1]];
  const slab = [...outer, [X - 0.065, foot], [-(X - 0.065), foot], [-X, foot - 0.1]];
  plate([slab], 0.14, jet, 0, coarse());
  rim(slab, 0.072);
  line(at([[X - 0.065, foot + 0.02], ...arc(Ri, -1), ...arc(Ri, 1).reverse(), [-(X - 0.065), foot + 0.02]], 0.072), 0.011, edge);
  for (const k of [-1, 1]) for (const y of [-0.38, -0.12]) rivet([k * X, y, 0.075], 0.03);
  arc(c + X, 1, 7).slice(1, 6).forEach(([x, y]) => { rivet([x, y, 0.075], 0.03); rivet([-x, y, 0.075], 0.03); });
  // the pendulum: a rod from the peak, the crescent swung a little off true
  const P0 = [0, 0.74], b = 0.08, d = [Math.sin(b), -Math.cos(b)], H = [P0[0] + d[0] * 0.78, P0[1] + d[1] * 0.78], R1 = 0.46, t0 = 0.24, ad = Math.atan2(d[1], d[0]) + 0.22, C0 = polar(H, R1 - t0, ad + Math.PI);
  strip([P0, H], () => 0.036, steel, 0.07, 1.0, 0);
  rivet([...P0, 0.13], 0.045);
  const N = 18, ph = 1.05;
  const outerB = Array.from({ length: N + 1 }, (_, i) => polar(C0, R1, ad - ph + 2 * ph * i / N));
  const innerB = Array.from({ length: N + 1 }, (_, i) => { const f = (i / N) * 2 - 1, t = t0 * Math.max(0, 1 - f * f) ** 0.7; return polar(C0, R1 - t, ad - ph + 2 * ph * i / N); });
  for (let i = 0; i < N; i++) facet([innerB[i], outerB[i], outerB[i + 1], innerB[i + 1]], steel, 0.08, 1.0, [true, false, true, false]);
  line(at(outerB, 0.094), 0.02, G(7));
  rivet([...H, 0.17], 0.036);
});

// ANVIL BELL: a fluted bell of honed steel hung under a black anvil, horn to the left, heel to the right; white-hot at
// its lip, its note rolling off both sides in white arcs.
crest('anvilbell', () => {
  const bell = [[0, 0.38], [0.12, 0.37], [0.19, 0.31], [0.21, 0.16], [0.23, -0.04], [0.28, -0.21], [0.36, -0.32], [0.45, -0.4], [0.45, -0.45], [0, -0.45]];
  S().revolve([bell], [0, 0, 0], fluted(5, 1.5, 7));
  plate([grow(sym(bell.slice(1, -1)), 0.028)], 0.06, jet, -0.05, { rd: 0.008, ...coarse() });
  line([[-0.44, -0.425, 0.46], [0.44, -0.425, 0.46]], 0.014, G(7));
  ball([0, -0.56, 0.1], 0.06, steel);
  // the anvil: horn to the left, heel to the right, its struck face a white-hot line
  const anvil = [[-0.66, 0.6], ...bez([-0.66, 0.6], [-0.48, 0.5], [-0.3, 0.5], [-0.22, 0.48], 6).slice(1), [-0.12, 0.44], [-0.2, 0.36], [0.2, 0.36], [0.12, 0.44], [0.3, 0.48], [0.42, 0.5], [0.44, 0.64], [-0.3, 0.64]];
  plate([anvil], 0.16, jet, 0.06);
  rim(anvil, 0.142);
  line([[-0.62, 0.62, 0.145], [-0.3, 0.645, 0.145], [0.42, 0.645, 0.145]], 0.016, G(7));
  for (const x of [-0.1, 0.1]) rivet([x, 0.4, 0.15], 0.026);
  for (const x of [0.06, 0.26]) rivet([x, 0.56, 0.15], 0.028);
  for (const k of [-1, 1]) [[0.6, 6.5], [0.74, 6], [0.88, 5.5]].forEach(([r, g]) =>
    wire(Array.from({ length: 13 }, (_, i) => polar([0, -0.05], r, (k < 0 ? Math.PI : 0) + (i / 12 - 0.5) * 0.95)), 0.02, G(g), 0.02));
});

// Stadium chain link centred at c: long axis d, short axis e (unit 3-vectors), wire radius r.
function link(c, d, e, L, W, r, m) {
  const half = (L - W) / 2, pts = [];
  for (const s of [1, -1]) for (let i = 0; i <= 8; i++) {
    const a = -Math.PI / 2 + Math.PI * i / 8;
    pts.push(add(add(c, d, s * (half + W / 2 * Math.cos(a))), e, s * W / 2 * Math.sin(a)));
  }
  S().stroke([...pts, pts[0]], r, r, m);
}

// Props, in real materials. 1 unit is a map tile; +Z is forward.
const prop = (name, res, draw, o) => bake(name, res, s => { C.use(s); draw(s); }, o);
const flat = [[1, 0, 0], [0, 0, 1], [0, -1, 0]], alongZ = [[0, 1, 0], [1, 0, 0], [0, 0, 1]];
// A barbed gilt-and-iron harpoon bolt on its axis (y = y0), tip at +Z, the eye for the chain at -Z.
const harpoon = (s, y0 = 0) => {
  s.tube([[0, y0, -0.31], [0, y0, 0.19]], 0.02, 0.017, darkIron);
  s.torus([0, y0, -0.345], 0.034, 0.011, bronze, { ax: alongZ });
  for (const z of [-0.29, -0.1, 0.12]) s.torus([0, y0, z], 0.022, 0.008, bronze, { ax: flat });
  crystal([0, y0, 0.15], [0, y0, 0.35], 0.05, 0.05, 0.3, bronze);
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2 + Math.PI / 4, c = Math.cos(a), sn = Math.sin(a);
    crystal([c * 0.014, y0 + sn * 0.014, 0.25], [c * 0.085, y0 + sn * 0.085, 0.13], 0.02, 0.009, 0.25, gilded);
  }
  for (let i = 0; i < 3; i++) {
    const a = i * TAU / 3, c = Math.cos(a), sn = Math.sin(a);
    s.box([c * 0.036, y0 + sn * 0.036, -0.24], [0.004, 0.024, 0.05], silver, { ax: [[sn, -c, 0], [c, sn, 0], [0, 0, 1]] });
  }
};
prop('harpoon', 0.014, s => harpoon(s));
// The gallows over one road tile: iron posts at x = ±0.45, a beam at 1.8, a crank wheel; the gap between the posts is clear.
const gallows = s => {
  for (const k of [-1, 1]) {
    s.box([k * 0.47, 0.07, 0], [0.12, 0.07, 0.14], darkStone, { rd: 0.02 });
    s.box([k * 0.47, 0.92, 0], [0.05, 0.86, 0.06], darkIron, { rd: 0.012 });
    s.box([k * 0.415, 0.92, 0], [0.008, 0.78, 0.022], silver);
    for (const z of [-1, 1]) {
      s.tube([[k * 0.47, 0.12, z * 0.34], [k * 0.47, 0.86, z * 0.05]], 0.026, 0.02, darkIron);
      s.box([k * 0.47, 0.05, z * 0.34], [0.05, 0.05, 0.06], darkStone, { rd: 0.015 });
    }
    s.box([k * 0.47, 1.8, 0], [0.075, 0.04, 0.085], darkIron, { rd: 0.01 });
    crystal([k * 0.6, 1.83, 0], [k * 0.68, 2.0, 0], 0.035, 0.035, 0.3, darkIron);
    for (const y of [0.3, 1.55]) s.box([k * 0.47, y, 0], [0.058, 0.02, 0.068], bronze, { rd: 0.006 });
  }
  s.box([0, 1.82, 0], [0.6, 0.06, 0.07], darkIron, { rd: 0.015 });
  s.box([0, 1.89, 0], [0.5, 0.015, 0.05], bronze, { rd: 0.006 });
  s.torus([0, 1.72, 0], 0.05, 0.014, silver, { ax: flat });
  // the crank wheel on the right post, turning in the YZ plane
  s.torus([0.56, 1.05, 0], 0.2, 0.018, darkIron, { ax: alongZ });
  for (let i = 0; i < 6; i++) { const a = i * TAU / 6; s.tube([[0.56, 1.05, 0], [0.56, 1.05 + Math.cos(a) * 0.2, Math.sin(a) * 0.2]], 0.01, 0.01, darkIron); }
  s.ball([0.57, 1.05, 0], 0.035, bronze);
  s.tube([[0.56, 1.25, 0], [0.62, 1.25, 0]], 0.014, 0.014, bronze);
};
prop('guillotine', 0.028, gallows);
// The cleaver alone, hung from its top centre: a weighted head, a slanted edge at the bottom.
const cleaver = (s, y0 = 0) => {
  const X = (loop) => loop.map(([x, y]) => [x, y + y0]);
  s.box([0, y0 - 0.045, 0], [0.4, 0.045, 0.03], darkIron, { rd: 0.01 });
  for (const x of [-0.3, -0.1, 0.1, 0.3]) s.ball([x, y0 - 0.045, 0.028], 0.011, bronze);
  s.box([0, y0 - 0.003, 0], [0.06, 0.012, 0.012], bronze);
  s.extrude([X([[-0.38, -0.09], [0.38, -0.09], [0.38, -0.25], [-0.38, -0.39]])], [0, 0, 0], 0.024, darkIron, { rd: 0.004 });
  s.extrude([X([[-0.38, -0.385], [0.38, -0.245], [0.38, -0.205], [-0.38, -0.345]])], [0, 0, 0], 0.03, silver, { rd: 0.004 });
  s.extrude([X([[-0.38, -0.39], [0.38, -0.25], [0.38, -0.27], [-0.38, -0.44]])], [0, 0, 0], 0.012, { ...silver, mod: () => 0.15 }, { rd: 0.003 });
};
prop('guillotine_blade', 0.014, s => cleaver(s));
// A scatter of four-spiked caltrops over most of a floor tile, each resting on three spikes with the fourth up.
prop('caltrops', 0.012, s => {
  let seed = 7;
  const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const spots = [];
  while (spots.length < 18) {
    const p = [(rnd() - 0.5) * 0.78, (rnd() - 0.5) * 0.78];
    if (spots.every(q => Math.hypot(p[0] - q[0], p[1] - q[1]) > 0.13)) spots.push(p);
  }
  for (const [x, z] of spots) {
    const L = 0.054 + 0.008 * rnd(), yaw = rnd() * TAU, c = [x, L * 0.27, z];
    const legs = [[0, 1, 0], ...[0, 1, 2].map(i => { const a = yaw + i * TAU / 3; return [Math.cos(a) * 0.96, -0.27, Math.sin(a) * 0.96]; })];
    for (const d of legs) {
      s.tube([c, add(c, d, L * 0.62)], 0.013, 0.008, darkIron);
      s.tube([add(c, d, L * 0.58), add(c, d, L)], 0.008, 0.0025, silver);
    }
  }
});
};
