// Iron crests, one per spell (towers.md), and the props its spells leave in the world.
module.exports = (kit, C) => {
const { crest, forge, gilded, pitch, jewel, ice, bez, sym, circ, at, loopOf, plate, puff, ring, ball, gem, trim, line, blade, G, steel, S } = C;
// The kit's crystal has no side axis for an axis straight along Z: lean such a one a hair off it.
const crystal = (a, b, ...o) => C.crystal(a, Math.hypot(b[0] - a[0], b[1] - a[1]) < 1e-6 ? [b[0] + 1e-3, b[1], b[2]] : b, ...o);
const { TAU, bake, darkIron, darkStone, silver, bronze } = kit;
const P2 = (r, a, cx = 0, cy = 0) => [cx + Math.cos(a) * r, cy + Math.sin(a) * r];
const add = (a, b, k = 1) => a.map((v, i) => v + (b[i] ?? 0) * k);
const unit = v => { const l = Math.hypot(...v); return v.map(x => x / l); };
// Stadium chain link centred at c: long axis d, short axis e (unit 3-vectors), wire radius r.
const link = (c, d, e, L, W, r, m) => {
  const half = (L - W) / 2, pts = [];
  for (const s of [1, -1]) for (let i = 0; i <= 8; i++) {
    const a = -Math.PI / 2 + Math.PI * i / 8;
    pts.push(add(add(c, d, s * (half + W / 2 * Math.cos(a))), e, s * W / 2 * Math.sin(a)));
  }
  S().tube([...pts, pts[0]], r, r, m);
};
// Chain along a polyline in the crest plane: links alternate flat and edge-on.
const chain = (pts, L, W, r, m) => {
  const segs = pts.slice(1).map((p, i) => [pts[i], p, Math.hypot(p[0] - pts[i][0], p[1] - pts[i][1])]);
  const total = segs.reduce((a, s) => a + s[2], 0), n = Math.max(1, Math.round(total / (L * 0.72)));
  for (let k = 0; k < n; k++) {
    let d = (k + 0.5) * total / n, i = 0;
    while (i < segs.length - 1 && d > segs[i][2]) d -= segs[i++][2];
    const [a, b, l] = segs[i], u = [(b[0] - a[0]) / l, (b[1] - a[1]) / l, 0], c = [a[0] + u[0] * d, a[1] + u[1] * d, a[2] ?? 0];
    link(c, u, k % 2 ? [0, 0, 1] : [-u[1], u[0], 0], L, W, r, m);
  }
};
// Caltrop: three spikes splayed in the plane at angle a and one at the viewer.
const caltrop = (c, L, a, m, w = 0.045) => {
  for (let i = 0; i < 3; i++) crystal(c, add(c, [...P2(L, a + i * TAU / 3), -0.25 * L]), w, w * 0.8, 0.18, m);
  crystal(c, add(c, [0, 0, L]), w, w, 0.18, m);
};

// CRUCIBLE SPIKE: five forged lances erupting as a crown from a double-horned anvil, white-hot where they break through.
crest('cruciblespike', () => {
  const half = [[0, -0.12], [0.4, -0.12], ...bez([0.4, -0.12], [0.6, -0.12], [0.76, -0.15], [0.88, -0.22], 7).slice(1),
    ...bez([0.88, -0.22], [0.68, -0.26], [0.42, -0.27], [0.24, -0.34], 7).slice(1), [0.19, -0.45], [0.3, -0.53], [0.4, -0.64], [0, -0.64]];
  const anvil = sym(half);
  plate([anvil], 0.18);
  trim(loopOf(anvil), 0.092, 0.015);
  for (const z of [0.092, -0.092]) line([[-0.44, -0.165, z], [0.44, -0.165, z]], 0.02, G(6));
  gem([0, -0.45, 0.09], 0.06, jewel);
  [[-2, 0.56], [-1, 0.76], [0, 0.95], [1, 0.76], [2, 0.56]].forEach(([k, h]) => {
    const b = [k * 0.13, -0.16], t = [k * 0.31, h], u = unit([t[0] - b[0], t[1] - b[1]]), n = [-u[1], u[0]], neck = add(b, u, Math.hypot(t[0] - b[0], t[1] - b[1]) * 0.56);
    S().tube(at([b, neck]), 0.034, 0.028, forge);
    crystal(add(neck, u, -0.04), t, k ? 0.07 : 0.09, 0.05, 0.28, ice);
    for (const z of [0.04, -0.04]) line([[...add(neck, n, -0.06), z], [...add(neck, n, 0.06), z]], 0.016);
    ball([...add(b, u, 0.07), 0.035], 0.022);
  });
});

// CALTROP FORGE: a ratchet ring of raked iron teeth round a squat hopper of molten iron, spilling glowing caltrops.
crest('caltropforge', () => {
  const n = 11, Ro = 0.62, Ri = 0.47, Rt = 0.84, step = TAU / n, outer = [];
  for (let i = 0; i < n; i++) {
    const a = Math.PI / 2 + i * step;
    for (let j = 0; j <= 3; j++) outer.push(P2(Ro, a + step * 0.22 * j / 3));
    outer.push(P2((Ro + Rt) / 2 + 0.03, a + step * 0.62), P2(Rt, a + step * 0.98), P2(Ro, a + step * 0.98));
  }
  plate([outer, circ(0, 0, Ri, 56).reverse()], 0.12, forge, 0, { res: S().res * 1.5 });
  trim(loopOf(outer), 0.062, 0.009, steel);
  trim(loopOf(circ(0, 0, Ri, 56)), 0.062, 0.014);
  trim(loopOf(circ(0, 0, Ro - 0.035, 56)), 0.062, 0.01);
  const hop = sym([[0, 0.36], [0.36, 0.36], [0.36, 0.28], [0.11, 0.0], [0.09, -0.12], [0, -0.12]]);
  plate([hop], 0.16);
  trim(loopOf(hop), 0.082, 0.012);
  puff([sym([[0, 0.27], [0.26, 0.27], [0.07, 0.03], [0, 0.03]])], 0.22, C.fire(3, 6, (x, y) => 1.6 - y * 8));
  caltrop([0, -0.27, 0.03], 0.17, Math.PI / 2, ice, 0.07);
  caltrop([-0.28, -0.12, 0.0], 0.1, 0.5, G(6), 0.05);
  caltrop([0.28, -0.12, 0.0], 0.1, -0.5 + Math.PI / 3, G(6), 0.05);
});

// CHAIN HARPOON: a barbed gilt harpoon flung across the crest, its glowing chain swinging back to a cranked winch drum.
crest('chainharpoon', () => {
  const T = [-0.64, -0.42], P = [0.64, 0.8], u = unit([P[0] - T[0], P[1] - T[1]]), n = [-u[1], u[0]], len = Math.hypot(P[0] - T[0], P[1] - T[1]);
  const on = (s, k = 0) => add(add(T, u, s * len), n, k);
  // the winch: a chained drum on a forged yoke, its crank thrown back
  const D = [0.42, -0.36], R = 0.22;
  const yoke = [[D[0] - 0.08, D[1]], [D[0] + 0.08, D[1]], [D[0] + 0.2, -0.64], [D[0] - 0.2, -0.64]];
  plate([yoke], 0.12, pitch, -0.08);
  trim(loopOf(yoke), -0.02, 0.01);
  plate([circ(...D, R, 40)], 0.18);
  trim(loopOf(circ(...D, R - 0.05, 32)), 0.092, 0.012);
  chain(at([...circ(...D, R + 0.02, 18, Math.PI * 0.9, Math.PI * 2.75), P2(R + 0.02, Math.PI * 0.75, ...D)], 0.02), 0.1, 0.06, 0.016, G(5.5));
  S().tube(at([D, [0.66, -0.2], [0.66, -0.2, 0.1]], 0.1), 0.026, 0.022, forge);
  ball([0.66, -0.2, 0.14], 0.045);
  gem([...D, 0.1], 0.06, jewel);
  // the chain paying out to the harpoon's eye
  chain(at([P2(R + 0.02, Math.PI * 0.75, ...D), [0.0, -0.5], [-0.3, -0.56], on(-0.04)], 0.03), 0.1, 0.06, 0.016, G(5.5));
  // the harpoon
  S().tube(at([on(0), on(0.72)]), 0.036, 0.03, forge);
  for (const s of [0.12, 0.36, 0.58]) for (const z of [0.036, -0.036]) line([[...on(s, -0.05), z], [...on(s, 0.05), z]], 0.016);
  ring(0.055, 0.018, gilded, [...on(-0.04), 0]);
  crystal(on(0.64), P, 0.13, 0.07, 0.3, gilded);
  for (const z of [0.04, -0.04]) line([[...on(0.72), z], [...on(0.93), z]], 0.016, G(6.5), 0.004);
  for (const k of [-1, 1]) blade(on(0.72, k * 0.06), on(0.5, k * 0.24), 0.06, 0.25, gilded, G(6));
});

// GUILLOTINE PENDULUM: a towering gallows-arch, the slanted cleaver hung beneath its beam above the headsman's block.
crest('guillotinependulum', () => {
  const frame = sym([[0, 0.95], ...bez([0, 0.95], [0.22, 0.86], [0.46, 0.74], [0.46, 0.52], 8).slice(1), [0.46, -0.54], [0.54, -0.64], [0.24, -0.64], [0.32, -0.54],
    [0.32, 0.44], ...bez([0.32, 0.44], [0.32, 0.6], [0.18, 0.7], [0, 0.76], 7).slice(1)]);
  plate([frame], 0.16);
  trim(loopOf(frame), 0.082, 0.014);
  for (const k of [-1, 1]) for (const z of [0.082, -0.082]) line([[k * 0.39, 0.4, z], [k * 0.39, -0.5, z]], 0.016, G(5));
  const beam = [[-0.33, 0.52], [0.33, 0.52], [0.33, 0.42], [-0.33, 0.42]];
  plate([beam], 0.18, pitch);
  gem([0, 0.82, 0.07], 0.055, jewel);
  // the cleaver: a weighted head and a slanted edge that gleams
  plate([[[-0.24, 0.42], [0.24, 0.42], [0.24, 0.32], [-0.24, 0.32]]], 0.12, pitch);
  for (const x of [-0.16, 0, 0.16]) ball([x, 0.37, 0.065], 0.02);
  const cleaver = [[-0.27, 0.32], [0.27, 0.32], [0.27, 0.12], [-0.27, -0.06]];
  plate([cleaver], 0.06, forge);
  trim([[-0.27, -0.06], [-0.27, 0.32], [0.27, 0.32], [0.27, 0.12]], 0.032, 0.01, steel);
  plate([[[-0.27, -0.06], [0.27, 0.12], [0.27, 0.06], [-0.27, -0.12]]], 0.03, steel);
  S().stroke([[-0.29, -0.115, 0], [0.29, 0.075, 0]], 0.022, 0.022, G(6.5));
  // the block, its lunette notch, and the crank wheel on the right post
  plate([[[-0.32, -0.3], [-0.1, -0.3], ...circ(0, -0.3, 0.1, 12, Math.PI, TAU).slice(1), [0.1, -0.3], [0.32, -0.3], [0.32, -0.46], [-0.32, -0.46]]], 0.14, pitch);
  trim([[-0.32, -0.3], [-0.1, -0.3], ...circ(0, -0.3, 0.1, 12, Math.PI, TAU).slice(1), [0.1, -0.3], [0.32, -0.3]], 0.072, 0.01);
  ring(0.15, 0.024, forge, [0.6, 0.04, 0]);
  for (let i = 0; i < 6; i++) S().stroke([[0.6, 0.04, 0], [...P2(0.15, i * TAU / 6, 0.6, 0.04), 0]], 0.012, 0.012, steel);
  ball([0.6, 0.04, 0.03], 0.034);
  S().tube([[...P2(0.15, 0.6, 0.6, 0.04), 0.02], [...P2(0.15, 0.6, 0.6, 0.04), 0.1]], 0.016, 0.016, forge);
});

// ANVIL BELL: a cracked iron bell with bronze bands hung in a horned yoke, the ring rolling off it in arcs.
crest('anvilbell', () => {
  const side = [...bez([0, 0.36], [0.16, 0.36], [0.22, 0.3], [0.22, 0.18], 7), ...bez([0.22, 0.18], [0.22, -0.12], [0.36, -0.3], [0.5, -0.45], 9).slice(1)];
  const w = y => { for (let i = 1; i < side.length; i++) { const [x0, y0] = side[i - 1], [x1, y1] = side[i]; if ((y - y0) * (y - y1) <= 0) return x0 + (x1 - x0) * (y - y0) / ((y1 - y0) || 1); } return 0; };
  const bell = sym([...side, [0.47, -0.5], [0.24, -0.47], [0, -0.46]]);
  plate([bell], 0.2, forge, 0, { rd: 0.04 });
  trim(side.slice(1), 0.101, 0.014);
  trim(side.slice(1).map(([x, y]) => [-x, y]), 0.101, 0.014);
  const band = (y0, y1) => { const pts = []; for (let i = 0; i <= 6; i++) { const y = y0 + (y1 - y0) * i / 6; pts.push([w(y) + 0.01, y]); } return sym([[0, y1], ...pts.reverse(), [0, y0]]); };
  plate([band(-0.47, -0.37)], 0.23, bronze, 0, { rd: 0.02 });
  plate([band(0.12, 0.18)], 0.23, bronze, 0, { rd: 0.02 });
  for (const z of [0.104, -0.104]) line([[0.13, -0.36, z], [0.04, -0.24, z], [0.09, -0.14, z], [-0.02, 0.0, z], [0.03, 0.08, z]], 0.022, G(6.5), 0.008);
  ball([0, -0.52, 0], 0.055, forge);
  ring(0.05, 0.018, gilded, [0, 0.42, 0]);
  // horned yoke
  plate([[[-0.5, 0.56], [0.5, 0.56], [0.46, 0.46], [-0.46, 0.46]]], 0.16, pitch);
  for (const k of [-1, 1]) {
    const sp = bez([k * 0.42, 0.51], [k * 0.72, 0.5], [k * 0.82, 0.7], [k * 0.6, 0.92], 14);
    puff([C.ribbon(sp, t => 0.06 * (1 - t) + 0.008)], 0.13, forge);
    line(at(sp.slice(1, -1), 0.04), 0.009, gilded, 0.004);
    S().tube(at([[k * 0.3, 0.46], [k * 0.2, 0.3]]), 0.02, 0.016, forge);
    // the ring rolling off the bell
    for (const [r, g] of [[0.62, 5.5], [0.74, 4.8], [0.86, 4]])
      line(Array.from({ length: 9 }, (_, i) => P2(r, (k < 0 ? Math.PI : 0) + (i / 8 - 0.5) * 0.7 * (0.62 / r) * 1.4, 0, -0.08)), 0.018, G(g), 0.008);
  }
});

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
