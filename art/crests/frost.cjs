// Frost crests, one per spell (towers.md): ice-blue crystal cut in lit and shaded facets on dark keylines, set in
// silver. Motif: six-fold symmetry and the frost seal, a faceted hexagon. Then the ice the school leaves in the world.
module.exports = (kit, C) => {
const { crest, forge, sig, tone, crystal, pitch, black, at, loopOf, circ, line, plate, puff, ball, blade, G, S, use, hash, grow, outline } = C;
const { TAU, bake, silver, ghost, darkIron, dark, material, finish } = kit;
// Clear glacial ice and the white rime that crusts it.
const glacier = finish('crystal', material(0x081228, 0x10264a, 0x1c4470, 0x2c6896, 0x4a92b8, 0x7cbcd4, 0xbfe6f0));
const rime = finish('wax', material(0x14223a, 0x2e4a64, 0x5e7f96, 0x9cb8c8, 0xd6e6ee, 0xf6fbff));

// Facets catch a key light from the upper left: a face turned to it burns at hi, one turned away at lo.
const KEY = [-0.55, 0.835], lit = (n, lo, hi) => lo + (hi - lo) * (0.5 + 0.5 * (n[0] * KEY[0] + n[1] * KEY[1]));
// Glow for an outline cut like a gem: fanned from c into one facet per edge, each lit by the way its edge faces; inside
// `table` of the way out, a flat table at `top`.
const cut = (P0, lo, hi, c, table = 0, top = 6.8) => {
  const n = P0.length, ccw = P0.reduce((s, p, i) => s + p[0] * P0[(i + 1) % n][1] - P0[(i + 1) % n][0] * p[1], 0) > 0, P = ccw ? P0 : P0.slice().reverse();
  const F = P.map((A, i) => {
    const B = P[(i + 1) % n], e = [B[0] - A[0], B[1] - A[1]], l = Math.hypot(...e);
    return { A: [A[0] - c[0], A[1] - c[1]], B: [B[0] - c[0], B[1] - c[1]], k: lit([e[1] / l, -e[0] / l], lo, hi) };
  });
  return tone(sig, (nx, ny, nz, x, y) => {
    // The facet whose triangle holds the point (an outline not star-shaped about c leaves some beyond their edge).
    const p = [x - c[0], y - c[1]];
    let f = lo;
    for (const { A, B, k } of F) {
      const det = A[0] * B[1] - A[1] * B[0], s = (p[0] * B[1] - p[1] * B[0]) / det, t = (A[0] * p[1] - A[1] * p[0]) / det;
      if (s < -1e-9 || t < -1e-9) continue;
      if (s + t <= 1) return s + t < table ? top : k;
      if (f === lo) f = k;
    }
    return f;
  });
};
// Glow split down the line a->b: each side lit as a face of a ridge along it.
const ridge = (a, b, lo, hi, add = () => 0) => {
  const d = [b[0] - a[0], b[1] - a[1]], l = Math.hypot(...d), L = lit([-d[1] / l, d[0] / l], lo, hi), R = lit([d[1] / l, -d[0] / l], lo, hi);
  return tone(sig, (nx, ny, nz, x, y) => (d[0] * (y - a[1]) - d[1] * (x - a[0]) > 0 ? L : R) + add(x, y));
};
// A glowing form on its keyline (the kit's inlay, the line matte so it takes no warm glints); `bevel` flattens its
// cushion to a plateau that far in from the edge, `res` coarsens its sampling (a broad flat face needs fewer splats).
const pane = (P, m, z = 0, { bevel = 0, ...o } = {}) => C.inlay(P, m, z, { flat: bevel, ...o });
// A crystal shard from a to b: a kite widest (w) at `belly`, cut in four facets.
const spike = (a, b, w, belly, lo, hi, z = 0) => {
  const d = [b[0] - a[0], b[1] - a[1]], l = Math.hypot(...d), m = [a[0] + d[0] * belly, a[1] + d[1] * belly];
  const P = [a, [m[0] - d[1] / l * w, m[1] + d[0] / l * w], b, [m[0] + d[1] / l * w, m[1] - d[0] / l * w]];
  pane(P, cut(P, lo, hi, m), z, { res: 1.5 });
};
const R60 = Math.PI / 3, S60 = Math.sqrt(3) / 2;
const hexagon = (c, r, a0 = Math.PI / 2) => Array.from({ length: 6 }, (_, i) => [c[0] + Math.cos(a0 + i * R60) * r, c[1] + Math.sin(a0 + i * R60) * r]);
// The frost seal: a hexagon of ice cut in six facets round a white-hot table, bezelled in silver on a dark iron mount.
const seal = (c, r, a0 = Math.PI / 2, z = 0, lo = 3.6, hi = 5.8) => {
  const P = hexagon(c, r, a0);
  plate([grow(P, 0.05)], 0.07, dark, z - 0.02, { rd: 0.01 });
  line(at(loopOf(grow(P, 0.022)), z + 0.012), 0.012, silver);
  puff([P], 0.09, cut(P, lo, hi, c, 0.4, 6.9), z);
};
// One arm of a stellar dendrite along +x, from r0 to its point at L: a tapering spine with branch pairs at 60 degrees,
// each [where, length, half-width].
const dendrite = (r0, L, w0, branches) => {
  const w = x => w0 * (L - x) / (L - r0), up = [[r0, w(r0)]];
  for (const [xb, l, bw] of branches) {
    const y = w(xb), tb = (y - bw / 2) / S60, tf = (y + bw / 2) / S60;
    up.push([xb + tb / 2 - S60 * bw, y], [xb + l / 2, S60 * l], [xb + tf / 2 + S60 * bw, y]);
  }
  up.push([L, 0]);
  return [...up, ...up.slice(0, -1).reverse().map(([x, y]) => [x, -y])];
};
const place = (P, a, o) => P.map(([x, y]) => [o[0] + x * Math.cos(a) - y * Math.sin(a), o[1] + x * Math.sin(a) + y * Math.cos(a)]);

// RIME NOVA: a stellar snowflake: six branched crystal arms, lit and shaded down their spines, round the frost seal;
// silver-edged iron thorns between them.
crest('rimenova', () => {
  const O = [0, 0.1];
  for (let i = 0; i < 6; i++) {
    const a = i * R60, u = [Math.cos(a), Math.sin(a)], t = a + R60 / 2;
    pane(place(dendrite(0.15, 0.85, 0.075, [[0.4, 0.27, 0.04], [0.62, 0.17, 0.032]]), a, O), ridge(O, [O[0] + u[0], O[1] + u[1]], 4, 5.4), 0, { res: 1.5 });
    S().stroke(at([0.3, 0.78].map(r => [O[0] + u[0] * r, O[1] + u[1] * r]), 0.05), 0.012, 0.003, G(6.8));
    blade([O[0] + Math.cos(t) * 0.2, O[1] + Math.sin(t) * 0.2, -0.01], [O[0] + Math.cos(t) * 0.5, O[1] + Math.sin(t) * 0.5, -0.01], 0.05, 0.25, forge, silver);
  }
  seal(O, 0.2, 0, 0.03);
});

// GLACIER SHELF: a frozen wave of seven crystal shards standing on a sheet of ice, each leaning further forward and
// overlapping the one behind, the front ones toppling; the sheet creeps on far ahead of them.
crest('glaciershelf', () => {
  const sheet = [[-0.92, -0.36], [-0.5, -0.27], [0.3, -0.26], [0.92, -0.4], [0.4, -0.47], [-0.4, -0.47]];
  pane(sheet, ridge([-0.92, -0.36], [0.92, -0.4], 3.4, 4.6), -0.06, { bevel: 0.04, res: 1.6 });
  S().stroke(at([[0.62, -0.35], [0.9, -0.395]], -0.01), 0.004, 0.01, G(6.8));
  [[-0.74, 0.38, 0.1], [-0.52, 0.54, 0.18], [-0.29, 0.7, 0.27], [-0.05, 0.86, 0.37], [0.18, 0.94, 0.5], [0.4, 0.72, 0.74], [0.54, 0.42, 1.02]].forEach(([x, h, lean], i) => {
    const tip = [x + Math.sin(lean) * h, -0.32 + Math.cos(lean) * h];
    spike([x, -0.34], tip, 0.1 + 0.005 * i, 0.3, 3.6 + 0.1 * i, 5.3, 0.012 * i);
    S().stroke(at([[x + (tip[0] - x) * 0.72, -0.34 + (tip[1] + 0.34) * 0.72], tip], 0.05 + 0.012 * i), 0.004, 0.009, G(6.6));
  });
});

// ICICLE EAVES: a lancet arch of ice round a night-dark window, the frost seal its rose; from its sill a
// crust of rime hangs a comb of faceted icicle daggers, longest at the middle, their points burning white.
crest('icicleeaves', () => {
  const s = 0.42, H = 0.76, y0 = 0.07, R = (H * H + s * s) / (2 * s), cx = R - s, th = Math.acos(-cx / R);
  const arc = Array.from({ length: 14 }, (_, i) => { const a = Math.PI - (Math.PI - th) * i / 13; return [cx + Math.cos(a) * R, y0 + Math.sin(a) * R]; });
  const spine = [...arc, ...arc.slice(0, -1).reverse().map(([x, y]) => [-x, y])];
  plate([spine], 0.06, dark, -0.03, { res: S().res * 2 });
  pane(outline(spine, () => 0.05), ridge([0, 0], [0, 1], 4, 5.4), 0, { res: 1.5 });
  line([[0, y0, 0.0], [0, 0.32, 0.0]], 0.022, silver);
  seal([0, 0.45], 0.12);
  // The rime crust and its icicles, one outline.
  const xs = [-0.66, -0.495, -0.33, -0.165, 0, 0.165, 0.33, 0.495, 0.66], lens = [0.24, 0.4, 0.28, 0.48, 0.6, 0.48, 0.28, 0.4, 0.24], rw = 0.052, yb = -0.04;
  const bottom = xs.flatMap((x, i) => [[x - rw, yb], [x - rw * 0.9, yb - lens[i] * 0.2], [x, yb - lens[i]], [x + rw * 0.9, yb - lens[i] * 0.2], [x + rw, yb]]);
  const comb = [[-0.78, y0 + 0.01], [-0.8, yb + 0.02], ...bottom, [0.8, yb + 0.02], [0.78, y0 + 0.01]];
  pane(comb, tone(sig, (nx, ny, nz, x, y) => {
    if (y > yb) return 5;
    const i = xs.reduce((b, v, j) => Math.abs(x - v) < Math.abs(x - xs[b]) ? j : b, 0);
    return (x < xs[i] ? 5 : 4) + 2.4 * ((yb - y) / lens[i]) ** 2;
  }), 0.02, { res: 1.5 });
});

// CRYO-TOMB: a tall hexagonal coffin of ice cut like a gem, a dark figure frozen in its table with cold eyes, the frost
// seal at its feet, two silver bands binding it.
crest('cryotomb', () => {
  const P = [[0, 0.9], [-0.4, 0.5], [-0.3, -0.4], [0, -0.6], [0.3, -0.4], [0.4, 0.5]], c = [0, 0.12];
  pane(P, cut(P, 3.6, 5.4, c, 0.62, 4), 0, { key: 0.03, h: 0.1, bevel: 0.05, res: 1.7 });
  const fig = [[0, 0.64], [0.06, 0.64], [0.09, 0.58], [0.08, 0.49], [0.05, 0.45], [0.15, 0.42], [0.18, 0.32], [0.16, 0.04], [0.12, -0.1], [0.1, -0.32], [0.03, -0.34], [0, -0.18]];
  plate([[...fig, ...fig.slice(1, -1).reverse().map(([x, y]) => [-x, y])]], 0.02, pitch, 0.052, { rd: 0.006 });
  for (const k of [-1, 1]) ball([k * 0.032, 0.56, 0.066], 0.015, G(7));
  for (const [a, b] of [[[-0.24, 0.62], [0.0, 0.8]], [[0.08, -0.12], [0.24, 0.06]]]) S().stroke(at([a, b], 0.07), 0.01, 0.004, G(6.8));
  for (const y of [0.3, -0.24]) {
    const w = 0.35 + (y + 0.4) * 0.1 / 0.9; // the coffin's side, plus overhang
    S().stroke(at([[-w, y], [w, y]], 0.06), 0.03, 0.03, forge);
    S().stroke(at([[-w, y], [w, y]], 0.075), 0.016, 0.016, silver);
    for (const k of [-1, 1]) ball([k * w, y, 0.07], 0.03, silver);
  }
  seal([0, -0.43], 0.072, Math.PI / 2, 0.05);
});

// ABSOLUTE ZERO: an iris of six ice blades closing on a black hexagonal void, each cut lit and shaded and burning white at
// its point, in a silver-studded iron ring.
crest('absolutezero', () => {
  const O = [0, -0.03], R = 0.54, V = hexagon(O, 0.2);
  // Each blade runs between one side of the void, carried on past its corner out to the ring, and the next.
  const out = i => {
    const a = V[i % 6], b = V[(i + 1) % 6], d = [b[0] - a[0], b[1] - a[1]], l = Math.hypot(...d), u = [d[0] / l, d[1] / l], p = [b[0] - O[0], b[1] - O[1]], pd = p[0] * u[0] + p[1] * u[1];
    const t = -pd + Math.sqrt(pd * pd - p[0] * p[0] - p[1] * p[1] + R * R);
    return [b[0] + u[0] * t, b[1] + u[1] * t];
  };
  for (let i = 0; i < 6; i++) {
    const tip = V[(i + 1) % 6], q0 = out(i), q1 = out(i + 1), a0 = Math.atan2(q0[1] - O[1], q0[0] - O[0]);
    let a1 = Math.atan2(q1[1] - O[1], q1[0] - O[0]);
    if (a1 < a0) a1 += TAU;
    const arc = Array.from({ length: 9 }, (_, j) => [O[0] + Math.cos(a0 + (a1 - a0) * j / 8) * R, O[1] + Math.sin(a0 + (a1 - a0) * j / 8) * R]), mid = arc[4];
    pane(grow([tip, ...arc], -0.014), ridge(tip, mid, 3.6, 5.2, (x, y) => 2.2 * Math.max(0, 1 - (Math.hypot(x - O[0], y - O[1]) - 0.2) / 0.22)), 0, { bevel: 0.04, res: 1.7 });
  }
  puff([V], 0.06, black, 0);
  plate([circ(...O, R + 0.08, 64), circ(...O, R - 0.005, 56).reverse()], 0.1, forge, 0.02, { res: S().res * 1.5 });
  line(at(loopOf(circ(...O, R + 0.04, 64)), 0.072), 0.012, silver);
  for (let i = 0; i < 6; i++) { const q = out(i); ball([O[0] + (q[0] - O[0]) * (R + 0.04) / R, O[1] + (q[1] - O[1]) * (R + 0.04) / R, 0.08], 0.03, silver); }
});
// Icicles hung from a lumpy crust of ice dusted with rime, tips down; the origin is the crust.
bake('icicles', 0.02, s => {
  use(s);
  const g = s.grp(0.05);
  [[-0.12, -0.06, 0.18, 0.14, 0.0], [0.12, -0.08, 0.16, 0.13, -0.012], [0.02, 0.1, 0.18, 0.13, 0.01], [-0.2, 0.1, 0.11, 0.09, -0.008], [0.2, 0.09, 0.1, 0.1, -0.016], [0, 0, 0.12, 0.12, 0.022]]
    .forEach(([x, z, rx, rz, y]) => s.ball([x, y - 0.006, z], [rx, 0.03, rz], glacier, { ...g, bump: [0.01, 24] }));
  [[-0.1, 0.0, 0.06], [0.04, 0.12, 0.05], [-0.2, 0.1, 0.04]].forEach(([x, z, r]) => s.ball([x, 0.022, z], [r, 0.014, r * 0.8], rime));
  [[-0.27, -0.04, 0.3, 0.045], [-0.14, -0.18, 0.46, 0.05], [0.06, -0.2, 0.34, 0.045], [0.26, -0.08, 0.5, 0.055], [0.24, 0.16, 0.24, 0.04],
   [0.04, 0.22, 0.42, 0.05], [-0.2, 0.18, 0.32, 0.045], [0.0, 0.0, 0.62, 0.07], [0.14, 0.04, 0.16, 0.04]].forEach(([x, z, h, r], i) =>
    s.lathe([x, -0.024 - h, z], h, t => r * t ** 0.9 * (1 + 0.14 * Math.sin(t * 26 + i * 2.1)), glacier));
  for (let i = 0; i < 5; i++) { const a = i * TAU / 5 + 0.3, x = Math.cos(a) * 0.18, z = Math.sin(a) * 0.13; s.lathe([x, -0.1 - 0.04 * hash(i), z], 0.08 + 0.04 * hash(i), t => 0.03 * t, glacier); }
}, { smooth: 1.2 });

// Ice tomb: a faceted coffin of clear ice, struts of light at its edges and glassy streaks across open faces, so the
// frozen foe shows inside; dark-iron bands with filigree hold it shut, a rime crust at its foot.
bake('ice_tomb', 0.026, s => {
  use(s);
  const hex = [[0.3, 0], [0.16, 0.225], [-0.16, 0.225], [-0.3, 0], [-0.16, -0.225], [0.16, -0.225]];
  const k = y => 0.86 + 0.14 * Math.min(1, y / 0.86) - (y > 0.86 ? (y - 0.86) * 0.9 : 0), P = (i, y) => [hex[i % 6][0] * k(y), y, hex[i % 6][1] * k(y)];
  s.extrude([hex.map(([x, z]) => [x * 0.97, z * 0.97])], [0, 0.11, 0], 0.22, glacier, { ax: [[1, 0, 0], [0, 0, 1], [0, 1, 0]], rd: 0.02 });
  s.ball([0, 0.01, 0], [0.42, 0.04, 0.34], rime, { bump: [0.015, 18], res: 0.036 });
  for (let i = 0; i < 6; i++) {
    const [x, , z] = P(i, 0), o = 1 + 0.5 * hash(i + 3);
    crystal([x * 0.9, 0.02, z * 0.9], [x * (1.25 + 0.25 * hash(i)), 0.2 + 0.16 * hash(i + 1), z * (1.25 + 0.25 * hash(i))], 0.045 * o, 0.04 * o, 0.3, glacier);
  }
  for (let i = 0; i < 6; i++) s.tube([P(i, 0.12), P(i, 0.86), P(i, 1.0)], 0.022, 0.02, glacier);
  const top = [0, 1.15, 0], planes = [];
  for (let i = 0; i < 6; i++) {
    const a = P(i, 1.0), b = P(i + 1, 1.0), u = a.map((v, j) => b[j] - v), w = a.map((v, j) => top[j] - v);
    const n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], l = Math.hypot(...n) * Math.sign(n[0] * a[0] + n[2] * a[2]);
    planes.push({ n: n.map(v => v / l), d: (n[0] * a[0] + n[1] * (a[1] - 1.04) + n[2] * a[2]) / l });
  }
  planes.push({ n: [0, -1, 0], d: 0.04 });
  s.poly([0, 1.04, 0], planes, glacier);
  // Each pane: a pair of glassy glints, and rime flecks thick at the foot thinning upward.
  const pane = (i, u, y) => { const a = P(i, y), b = P(i + 1, y), f = b[0] < a[0] ? 1 - u : u; return a.map((v, q) => v + (b[q] - v) * f); };
  for (let i = 0; i < 6; i++) {
    const y = 0.62 + 0.12 * hash(i);
    s.stroke([pane(i, 0.18, y), pane(i, 0.5, y + 0.2)], 0.012, 0.008, { ...ghost, v: 0.5 });
    s.stroke([pane(i, 0.32, y - 0.06), pane(i, 0.56, y + 0.09)], 0.008, 0.006, { ...ghost, v: 0.4 });
    for (let n = 0; n < 55; n++) {
      const h = i * 97 + n, u = 0.06 + 0.88 * hash(h), yy = 0.13 + 0.8 * hash(h + 0.5) ** 2.4, a = TAU * hash(h + 0.25), l = 0.012 + 0.03 * hash(h + 0.75) * (1.2 - yy);
      const p = pane(i, u, yy), q = pane(i, Math.min(0.97, u + Math.cos(a) * l), yy + Math.sin(a) * l);
      s.stroke([p, q], 0.012 * (1.25 - yy), 0.005, rime);
    }
    for (let n = 0; n < 75; n++) {
      const h = i * 131 + n + 0.37, u = 0.05 + 0.85 * hash(h), yy = 0.24 + 0.7 * hash(h + 0.5), l = 0.025 + 0.035 * hash(h + 0.25);
      s.stroke([pane(i, u, yy), pane(i, Math.min(0.97, u + l * 0.6), yy + l)], 0.009, 0.006, glacier);
    }
  }
  for (const y of [0.3, 0.64, 0.96]) {
    s.tube([...Array.from({ length: 6 }, (_, i) => P(i, y)), P(0, y)].map(([x, yy, z]) => [x * 1.06, yy, z * 1.06]), 0.02, 0.02, darkIron);
    for (const sd of [-1, 1]) {
      const c = [sd * 0.155 * k(y) * 1.1, y, 0.225 * k(y) * 1.08];
      s.stroke(Array.from({ length: 10 }, (_, i) => { const t = i / 9, a = Math.PI * 2.2 * t, r = 0.05 * (1 - 0.7 * t); return [c[0] - sd * (0.02 + Math.cos(a) * r), y + 0.02 + Math.sin(a) * r, c[2]]; }), 0.009, 0.005, darkIron);
    }
  }
}, { smooth: 1.2 });
};
