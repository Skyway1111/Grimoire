// Enemies: the Hollow host of the Drowned Vale. Each is keyed by one glow, lit sockets, and the Hollow Sun of their king.
module.exports = ({ finish, bake, material, metal, glow, upright, rotX, rotY, rotZ, mul3, silver, bronze, ghost, ember, dark }) => {
// Under moonlight only the lower ~60% of a ramp is reached; the top stops belong to lamps and spells.
const pall   = finish('cloth', material(0x2b2733, 0x514956, 0x80747a, 0xb0a39b, 0xd8cdbb, 0xf4ecd8));
const soot   = finish('cloth', material(0x15121c, 0x29232f, 0x413845, 0x5d505b, 0x7d6c70, 0xa3928c));
const shroud = finish('cloth', material(0x200c18, 0x421427, 0x6c1f34, 0x983441, 0xc2564e, 0xe58a68));
const rust   = material(0x24120c, 0x4a2414, 0x7a3c1e, 0xa85c2c, 0xd08444, 0xf0b070);
const drown  = finish('wet', material(0x0a2028, 0x11343e, 0x1a4c54, 0x28686a, 0x448c82, 0x76b49e));
const kelp   = finish('wet', material(0x0b1c10, 0x163620, 0x25542a, 0x3c7634, 0x5e9a46, 0x8cbc62));
const coral  = finish('wet', material(0x2a0c1a, 0x55182c, 0x8a283c, 0xc04848, 0xe87a5e, 0xf8ae84));
const veil   = finish('cloth', material(0x1a1042, 0x2e1d6a, 0x483294, 0x684cbc, 0x906ee0, 0xbc9cf6));
const vow    = finish('cloth', material(0x101a3c, 0x1b2f60, 0x284682, 0x3a62a6, 0x5584c4, 0x86b0e0));
const fur    = finish('velvet', material(0x23203a, 0x423d5c, 0x696482, 0x9590aa, 0xbfbbd0, 0xe6e3ee));
const relic  = finish('wax', material(0x15282a, 0x2e4a4a, 0x55726c, 0x86a093, 0xb6c8b0, 0xdde6cc));
const plate  = metal(0x101218, 0x20242e, 0x363d4a, 0x535c6a, 0x7a8591, 0xa9b3b8);
const night  = metal(0x0e0c1a, 0x1b1730, 0x2c2648, 0x423a62, 0x5f5584, 0x8a80ac);
const regal  = finish('gilt', metal(0x3a2408, 0x6e4810, 0xa8741c, 0xdca636, 0xf6d062, 0xfff2b4));
const magma  = glow(0x6a0e06, 0xa81c08, 0xd8360c, 0xf85a1a, 0xff8a30);
const cinder = glow(0x7a300a, 0xb8520e, 0xe87a18, 0xffa430);
const tide   = glow(0x0b5a5c, 0x139a94, 0x2cd4bb, 0x7afadb, 0xd0fff2);
const halo   = glow(0x3a1e80, 0x5a34b8, 0x8050e4, 0xa878ff);
const ward   = glow(0x0e2c66, 0x1e58b0, 0x3e92e6, 0x8accff, 0xd6f0ff);
const soul   = glow(0x3a2074, 0x6a40c0, 0xa67cf0, 0xd8c0ff, 0xf6eeff);
const gilt   = glow(0x9a541c, 0xd89434, 0xf8cc62, 0xfff2bc);
const dim = (m, v) => ({ ...m, v });
const hot = dim(ember, 0.6), red = dim(ember, 0.3);
const lit = { amb: 0.26, sky: 0.3 };

const I3 = [[1, 0, 0], [0, 1, 0], [0, 0, 1]], PHI = (1 + Math.sqrt(5)) / 2;
const cyc = v => [v, [v[2], v[0], v[1]], [v[1], v[2], v[0]]];
const signs = v => [[1, 1, 1], [1, 1, -1], [1, -1, 1], [1, -1, -1]].map(([a, b, c]) => [v[0] * a, v[1] * b, v[2] * c]);
const D12 = signs([0, 1, PHI]).flatMap(cyc);
const D20 = [...signs([1, 1, 1]), ...signs([-1, 1, 1]), ...signs([0, 1 / PHI, PHI]).flatMap(cyc)];
const both = f => { f(-1); f(1); };
const rng = a => () => {
  a = (a + 0x6d2b79f5) | 0;
  let t = Math.imul(a ^ (a >>> 15), 1 | a);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
};
const hash = (i, j, k, n) => { const v = Math.sin(i * 127.1 + j * 311.7 + k * 74.7 + n * 53.3) * 43758.5453; return v - Math.floor(v); };
// Distances to the nearest two jittered cell points: f2 - f1 is small along cell walls (cracks), f1 small at cell hearts (spots).
const cells = (x, y, z, cell) => {
  const X = x / cell, Y = y / cell, Z = z / cell, ix = Math.floor(X), iy = Math.floor(Y), iz = Math.floor(Z);
  let f1 = 9, f2 = 9;
  for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (let c = -1; c <= 1; c++) {
    const i = ix + a, j = iy + b, k = iz + c;
    const d = Math.hypot(i + hash(i, j, k, 0) - X, j + hash(i, j, k, 1) - Y, k + hash(i, j, k, 2) - Z);
    if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
  }
  return [f1 * cell, f2 * cell];
};
const crack = (cell, w) => (x, y, z) => { const [a, b] = cells(x, y, z, cell); return b - a < w; };
const spots = (cell, r) => (x, y, z) => cells(x, y, z, cell)[0] < r;
// Repaint a material onto another ramp (usually a glow) wherever test(x, y, z) holds; test may also return the ramp itself.
// `boost` lifts the painted part's light (a glow painted onto a shaded solid burns at full strength).
const paint = (mat, ramp, test, boost = 0) => {
  let key, hit;
  const at = (x, y, z) => { const q = x + y * 7.13 + z * 53.7; if (q !== key) { key = q; hit = test(x, y, z); } return hit; };
  return { ...mat, rf: (x, y, z) => { const t = at(x, y, z); return t ? (t.r || ramp.r) : null; }, mod: (x, y, z, ...a) => (at(x, y, z) ? boost : 0) + (mat.mod ? mat.mod(x, y, z, ...a) : 0) };
};
const sdPoly = (L, x, y) => {
  let d = 1e9, inside = false;
  for (let a = 0, n = L.length; a < n; a++) {
    const [px, py] = L[a], [qx, qy] = L[(a + 1) % n], ex = qx - px, ey = qy - py, wx = x - px, wy = y - py;
    const t = Math.max(0, Math.min(1, (wx * ex + wy * ey) / (ex * ex + ey * ey)));
    d = Math.min(d, Math.hypot(wx - ex * t, wy - ey * t));
    if ((py <= y) !== (qy <= y) && x < px + ((y - py) / (qy - py)) * ex) inside = !inside;
  }
  return inside ? -d : d;
};
// Hanging cloth outline: top edge w0 wide at y=0, n ragged tatters around y=-len spread w1 wide.
const tatter = (w0, w1, len, n, jag, r) => {
  const pts = [[-w0 / 2, 0], [w0 / 2, 0]];
  for (let i = 0; i <= 2 * n; i++) {
    const u = 1 - i / (2 * n);
    pts.push([(u - 0.5) * w1, i % 2 ? -len + jag * (0.6 + 0.8 * r()) : -len * (0.86 + 0.28 * r())]);
  }
  return pts;
};
// A thin panel: outline puffed th thick in frame ax, then bent along world axis `axis` by f(point) (f must ignore that axis).
const sheet = (s, loop, c, th, mat, f, o = {}, ax, axis = 2) => {
  const p = s.puff([loop], c, th, mat, { ax, width: th, hold: true });
  const mv = sg => q => { const e = q.slice(); e[axis] += sg * f(q); return e; };
  return s.warp(p, { map: { fwd: mv(1), inv: mv(-1), lip: 1.6 } }, o);
};

const spike = (s, a, b, r, mat, o) => s.tube([a, b], r, 0.002, mat, o);
const cut = (s, a, b, o = {}) => s.join('cut', a, b, { r: 0.01, reach: 0, inner: dark.r, ...o });
const hollowed = (s, outer, inner, mat, o = {}) => cut(s, s.ball(...outer, mat, { hold: true }), s.ball(...inner, mat, { hold: true }), o);
// Faceted ellipsoid: a convex gem whose faces (dirs) are tangent to the ellipsoid of radii r turned by ax.
const gem = (s, c, r, mat, o = {}, dirs = D20) => {
  const ax = o.ax || I3;
  return s.poly(c, dirs.map(u => {
    const n = u.map((v, i) => v / r[i]), l = Math.hypot(...n);
    return { n: [0, 1, 2].map(j => (ax[0][j] * n[0] + ax[1][j] * n[1] + ax[2][j] * n[2]) / l), d: Math.hypot(...u) / l };
  }), mat, { rd: 0.008, ...o });
};
// Breastplate: an ellipsoid whose front is struck into two flat faces meeting at a central ridge.
const keel = (s, c, r, mat, o = {}, a = 0.55) => {
  const box = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, -1]].map(n => ({ n, d: Math.abs(n[0] * r[0] + n[1] * r[1] + n[2] * r[2]) }));
  const front = [-1, 1].map(k => ({ n: [k * Math.sin(a), 0, Math.cos(a)], d: r[2] * 0.88 * Math.cos(a) }));
  return s.join('common', s.ball(c, r, mat, { hold: true }), s.poly(c, [...box, ...front], mat, { hold: true }), { r: 0.01, reach: 0, mat, ...o });
};
// Armor plate: the top of an ellipsoid sliced flat underneath (frame ax).
const dome = (s, c, r, mat, o = {}) => {
  const ax = o.ax || I3, V = ax[1];
  return s.join('cut', s.ball(c, r, mat, { hold: true, ax }), s.box(c.map((v, j) => v - V[j] * r[1] * 1.3), [r[0] * 1.3, r[1], r[2] * 1.3], mat, { hold: true, ax }),
    { r: 0.01, reach: 0, mat, ...o });
};

// The Hollow Sun, heraldry of the host: a ring of radius R around an empty heart, eight rays, every other one long.
const sun2 = (u, v, R) => {
  const r = Math.hypot(u, v) / R;
  if (Math.abs(r - 1) < 0.24) return true;
  if (r < 1.5 || r > 2.6) return false;
  const a = Math.atan2(v, u) / (Math.PI / 4), i = Math.round(a), len = i % 2 ? 2.05 : 2.6;
  return r < len && Math.abs(a - i) * r * 0.785 < 0.3 * (len - r) / (len - 1.5) + 0.06;
};
const sun3 = (s, c, R, th, mat, ax = upright, o = {}) => {
  s.torus(c, R, th, mat, { ax, ...o });
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4, d = [0, 1, 2].map(j => Math.cos(a) * ax[0][j] + Math.sin(a) * ax[2][j]), l = R * (i % 2 ? 1.28 : 1.5);
    spike(s, c.map((v, j) => v + d[j] * R * 0.95), c.map((v, j) => v + d[j] * l), th * 1.5, mat, o);
  }
};
// Swallowtail cloth: like tatter, but split from `notch` below the top edge into two ragged tails, one per leg.
const tails = (w0, w1, len, notch, n, jag, r) => {
  const pts = [[-w0 / 2, 0], [w0 / 2, 0]], hem = i => (i % 2 ? -len + jag * (0.6 + 0.8 * r()) : -len * (0.86 + 0.28 * r()));
  for (let i = 0; i <= 2 * n; i++) pts.push([0.025 + (1 - i / (2 * n)) * (w1 / 2 - 0.025), hem(i)]);
  pts.push([0, -notch]);
  for (let i = 0; i <= 2 * n; i++) pts.push([-0.025 - (i / (2 * n)) * (w1 / 2 - 0.025), hem(i)]);
  return pts;
};
const mantle = (s, c, w0, w1, len, notch, n, jag, mat, seed, wrap, flow) =>
  sheet(s, tails(w0, w1, len, notch, n, jag, rng(seed)), c, 0.032, mat, q => wrap * q[0] * q[0] - flow * (c[1] - q[1]));
// A robe skirt in two halves split at x = 0, so each half strides with its own leg.
const skirt = (s, y, h, r0, r1, mat) =>
  cut(s, s.lathe([0, y, 0], h, [r0, r1], mat, { hold: true }), s.box([0, y + h * 0.42, 0], [0.012, h * 0.5, r0 * 1.3], mat, { hold: true }), { inner: null });
// Two sockets with a light inside.
const sockets = (s, y, z, dx, r, mat, void_ = dark) => both(k => {
  s.ball([k * dx, y, z - r * 0.5], [r * 1.18, r * 1.12, r], void_, { res: 0.016 });
  s.ball([k * dx, y, z], [r, r * 0.9, r * 0.6], mat, { res: 0.014 });
});

// ---------------------------------------------------------------- hollow: gaunt hooded ghoul, ember sockets and a coal for a heart
bake('hollow', 0.029, s => {
  const body = s.grp(0.035), cowl = s.grp(0.03), char = { ...soot, b: 0.1 }, claw = { ...pall, b: 0.3 }, smolder = h => paint({ ...shroud, b: 0.08 }, cinder, (x, y) => y < h);
  const skin = paint({ ...pall, b: 0.08 }, cinder, (x, y, z) => z < 0.0 && Math.abs(x) < 0.15 && y > 0.5 && y < 0.84 && crack(0.085, 0.005)(x, y, z));
  const limb = (a, b, r0, r1) => s.tube([a, b], r0, r1, skin, body);
  both(k => {
    limb([k * 0.08, 0.5, -0.04], [k * 0.14, 0.3, 0.07], 0.055, 0.04);
    limb([k * 0.14, 0.3, 0.07], [k * 0.12, 0.08, -0.04], 0.04, 0.028);
    s.ball([k * 0.14, 0.3, 0.07], 0.046, skin, body);
    s.ball([k * 0.12, 0.035, 0.02], [0.045, 0.035, 0.085], skin, body);
    s.tube([[k * 0.135, 0.24, 0.045], [k * 0.125, 0.12, -0.02]], 0.045, 0.036, char, { bump: [0.008, 30] });
    s.ball([k * 0.14, 0.83, 0.0], [0.08, 0.065, 0.07], skin, body);
    limb([k * 0.15, 0.82, 0.03], [k * 0.3, 0.63, -0.03], 0.042, 0.03);
    s.ball([k * 0.3, 0.63, -0.03], 0.036, skin, body);
    limb([k * 0.3, 0.63, -0.03], [k * 0.35, 0.43, 0.15], 0.03, 0.026);
    s.ball([k * 0.355, 0.4, 0.18], [0.052, 0.055, 0.062], skin, body);
    for (let i = -1; i <= 2; i++)
      s.tube([[k * (0.355 + i * 0.018), 0.39, 0.21], [k * (0.36 + i * 0.034), 0.31, 0.3], [k * (0.37 + i * 0.04), 0.22, 0.29]], 0.017, 0.004, claw);
    // loincloth, one ragged panel per leg front and back
    for (const j of [-1, 1])
      sheet(s, tatter(0.14, 0.15, 0.22, 2, 0.06, rng(5 + k + j * 3)), [k * 0.085, 0.54, j * 0.09 - 0.03], 0.022, smolder(0.37), q => j * 0.25 * (0.54 - q[1]));
  });
  // starved hunched torso: a bare bony back burning from within, ribs caging an ember heart
  s.ball([0, 0.51, -0.04], [0.11, 0.07, 0.09], char, body);
  s.torus([0, 0.54, -0.03], 0.105, 0.018, bronze, { bump: [0.006, 40] });
  s.tube([[0, 0.52, -0.06], [0, 0.65, -0.08], [0, 0.77, -0.02], [0, 0.84, 0.07]], t => 0.07 + 0.045 * Math.sin(t * 2.6), 0, skin, body);
  s.ball([0, 0.74, 0.02], [0.115, 0.1, 0.1], skin, body);
  for (let i = 0; i < 7; i++) {
    const a = 0.3 + i * 0.2;
    s.ball([0, 0.5 + Math.sin(a) * 0.37, 0.09 - Math.cos(a) * 0.27 - 0.02], 0.026, claw, { res: 0.018 });
  }
  s.ball([0, 0.71, 0.1], [0.05, 0.06, 0.035], red);
  s.ball([0, 0.71, 0.12], [0.024, 0.032, 0.02], hot, { res: 0.016 });
  for (const y of [0.66, 0.71, 0.76]) s.tube([[-0.09, y, 0.05], [0, y + 0.012, 0.135], [0.09, y, 0.05]], 0.013, 0.013, claw);
  // great drooping cowl over a skull, a ragged mantle at the throat, a tin sun pinned to the brow
  hollowed(s, [[0, 0.87, 0.17], [0.15, 0.17, 0.17]], [[0, 0.83, 0.32], [0.112, 0.118, 0.13]], char, cowl);
  s.tube([[0, 0.97, 0.08], [0, 1.0, -0.05], [0, 0.92, -0.16], [0, 0.77, -0.2]], t => 0.07 * (1 - t) ** 1.6 + 0.016, 0, paint(char, cinder, (x, y) => y < 0.84, 0.3), cowl);
  s.ball([0, 0.82, 0.25], [0.074, 0.088, 0.075], { ...pall, b: -0.06, mod: (x, y) => (y < 0.77 && Math.sin(x * 150) > 0.2 ? -0.45 : 0) });
  s.ball([0, 0.772, 0.275], [0.05, 0.04, 0.05], { ...pall, b: -0.06, mod: (x, y) => (Math.sin(x * 150) > 0.2 ? -0.45 : 0) });
  sockets(s, 0.84, 0.318, 0.033, 0.02, hot);
  s.ball([0, 0.805, 0.325], [0.01, 0.014, 0.008], dark, { res: 0.012 });
  sun3(s, [0, 0.985, 0.275], 0.026, 0.008, bronze, mul3(upright, rotX(0.7)), { res: 0.014 });
  for (let i = 0; i < 7; i++) {
    const a = -1.8 + i * 0.6;
    sheet(s, tatter(0.12, 0.15, 0.2 + (i % 2) * 0.06, 2, 0.07, rng(40 + i)), [Math.sin(a) * 0.15, 0.9, Math.cos(a) * 0.12 + 0.05], 0.022, smolder(0.72),
      q => -0.25 * (0.9 - q[1]), cowl, rotY(a));
  }
  // a broken shackle still on the left wrist
  s.torus([-0.34, 0.47, 0.12], 0.04, 0.014, plate, { ax: [[1, 0, 0], [0, 0.8, 0.6], [0, -0.6, 0.8]] });
  for (let i = 0; i < 4; i++) s.torus([-0.385, 0.42 - i * 0.045, 0.1], 0.02, 0.007, plate, { ax: i % 2 ? rotX(Math.PI / 2) : rotZ(Math.PI / 2), res: 0.016 });
  // notched rusty cleaver in the right hand
  s.extrude([[[-0.03, 0.016], [0.26, 0.04], [0.36, 0.0], [0.35, -0.07], [0.29, -0.055], [0.25, -0.085], [0.18, -0.06], [0.12, -0.08], [0.05, -0.045], [-0.03, -0.016]]],
    [0.36, 0.37, 0.2], 0.024, paint({ ...plate, b: 0.14 }, rust, spots(0.07, 0.022)), { ax: mul3([[0, -0.5, 0.87], [0, 0.87, 0.5], [1, 0, 0]], rotY(0.8)), rd: 0.005 });
}, { ...lit, amb: 0.33 });

// ---------------------------------------------------------------- juggernaut: forge-born plate brute, a furnace in its belly, colossal maul
bake('juggernaut', 0.034, s => {
  const body = s.grp(0.06), steel = plate, under = { ...plate, b: -0.14 }, horn = { ...pall, b: 0.15 };
  // pauldron: a stepped front profile of three flaring lames, extruded and rounded in plan by an ellipsoid, molten under each lip
  const lames = [[0, 0], [0, 0.1], [0.08, 0.17], [0.2, 0.16], [0.31, 0.08], [0.31, 0.045], [0.27, 0.045], [0.35, -0.01], [0.35, -0.045], [0.31, -0.045],
    [0.39, -0.11], [0.38, -0.14], [0.22, -0.08], [0.08, -0.04]];
  const pauldron = k => {
    const c = [k * 0.2, 0.97, 0.0];
    const mat = paint(steel, magma, (x, y) => ([0.035, -0.055].some(h => Math.abs(y - c[1] - h) < 0.018) && Math.abs(x) > 0.27) || (y < 0.87 && bronze), 0.1);
    s.join('common', s.extrude([lames.map(([x, y]) => [k * x, y])], c, 0.46, mat, { hold: true, rd: 0.02 }),
      s.ball([k * 0.34, 0.88, 0.0], [0.34, 0.26, 0.21], mat, { hold: true }), { r: 0.01, reach: 0, mat });
  };
  both(k => {
    s.tube([[k * 0.15, 0.52, 0], [k * 0.19, 0.28, 0.05], [k * 0.18, 0.1, 0]], 0.095, 0.075, under, body);
    s.lathe([k * 0.185, 0.1, 0.02], 0.17, [0.088, 0.105], steel);
    s.torus([k * 0.185, 0.265, 0.02], 0.1, 0.016, bronze);
    dome(s, [k * 0.19, 0.3, 0.05], [0.09, 0.095, 0.075], bronze, { ax: [[1, 0, 0], [0, 0.3, 0.95], [0, -0.95, 0.3]] });
    gem(s, [k * 0.18, 0.05, 0.06], [0.095, 0.055, 0.155], steel, {}, D12);
  });
  // gut: a banded furnace with a barred mouth
  s.ball([0, 0.6, 0.0], [0.23, 0.16, 0.19], under, body);
  for (let i = 0; i < 3; i++) s.lathe([0, 0.44 + i * 0.075, 0.01], 0.08, [0.255 - i * 0.012, 0.22 - i * 0.012], i === 1 ? bronze : steel);
  s.ball([0, 0.55, 0.19], [0.12, 0.09, 0.06], dim(magma, 0.5));
  s.ball([0, 0.55, 0.225], [0.07, 0.05, 0.035], dim(magma, 0.95), { res: 0.02 });
  s.torus([0, 0.55, 0.2], 0.115, 0.016, bronze, { ax: [[1, 0, 0], [0, 0, 1], [0, -0.78, 0]] });
  for (const x of [-0.05, 0.05]) s.tube([[x, 0.46, 0.225], [x, 0.55, 0.265], [x, 0.64, 0.225]], 0.011, 0.011, under);
  // breastplate branded with the hollow sun
  keel(s, [0, 0.82, 0.02], [0.29, 0.23, 0.24], steel);
  sun3(s, [0, 0.85, 0.232], 0.058, 0.014, bronze, upright, { res: 0.018 });
  s.ball([0, 0.85, 0.235], [0.034, 0.034, 0.022], dim(magma, 0.9), { res: 0.016 });
  s.lathe([0, 0.665, 0.02], 0.024, 0.236, bronze);
  // riveted back plate bearing the sun in brass, trophy skulls at the belt
  sun3(s, [0, 0.74, -0.2], 0.07, 0.016, bronze, upright);
  for (const [x, z] of [[-0.21, 0.13], [0.23, 0.08]]) {
    s.tube([[x, 0.6, z], [x * 1.1, 0.5, z + 0.03]], 0.007, 0.007, bronze);
    s.ball([x * 1.12, 0.47, z + 0.04], [0.042, 0.046, 0.046], { ...pall, b: 0.1 });
    both(k => s.ball([x * 1.12 + k * 0.018, 0.475, z + 0.078], [0.012, 0.014, 0.01], dark, { res: 0.014 }));
  }
  // twin chimneys on the hunched back, breathing fire
  both(k => {
    const ax = mul3(rotZ(-k * 0.45), rotX(-0.35)), c = [k * 0.13, 0.84, -0.16], top = c.map((v, j) => v + ax[1][j] * 0.36);
    s.lathe(c, 0.36, [0.05, 0.058], steel, { ax });
    s.torus(top, 0.058, 0.016, bronze, { ax });
    s.torus(c.map((v, j) => v + ax[1][j] * 0.2), 0.058, 0.012, bronze, { ax });
    s.ball(top, [0.046, 0.02, 0.046], dim(magma, 0.9), { ax, res: 0.02 });
  });
  // bucket helm sunk between the shoulders, burning sockets and breath slits, great pale horns
  const helm = paint(steel, magma, (x, y, z) => z > 0.2 && Math.abs(Math.abs(x) - 0.022) < 0.009 && y > 0.9 && y < 0.96, 0.4);
  s.lathe([0, 0.88, 0.12], 0.19, t => 0.115 - 0.012 * t, helm);
  sockets(s, 1.0, 0.228, 0.048, 0.026, dim(magma, 0.9));
  s.lathe([0, 1.07, 0.12], 0.025, [0.1, 0.055], steel);
  s.torus([0, 1.055, 0.12], 0.108, 0.014, bronze);
  both(k => s.tube([[k * 0.09, 1.02, 0.12], [k * 0.2, 1.03, 0.16], [k * 0.27, 1.1, 0.24], [k * 0.26, 1.2, 0.3]], t => 0.045 * (1 - t) + 0.006, 0, horn));
  // towering layered pauldrons with molten rims and spikes
  both(k => {
    s.ball([k * 0.34, 0.92, 0.0], [0.15, 0.12, 0.15], under, body);
    pauldron(k);
    for (let j = 0; j < 5; j++) s.ball([k * (0.3 + 0.28 * Math.cos(j * 0.7 - 1.4) * 0.8), 0.875, 0.2 * Math.sin(j * 0.7 - 1.4) + 0.005], 0.017, bronze, { res: 0.018 });
    s.tube([[k * 0.32, 1.06, -0.02], [k * 0.45, 1.13, -0.04], [k * 0.5, 1.25, -0.02]], t => 0.055 * (1 - t) + 0.006, 0, horn);
  });
  // arms, flared cuffs and molten fists
  both(k => {
    s.tube([[k * 0.34, 0.86, 0], [k * 0.41, 0.7, 0.0], [k * 0.43, 0.56, 0.12]], 0.08, 0.07, under, body);
    s.lathe([k * 0.43, 0.56, 0.1], 0.1, [0.078, 0.105], steel, { ax: [[1, 0, 0], [0, 0.8, 0.6], [0, -0.6, 0.8]] });
    s.torus([k * 0.43, 0.64, 0.16], 0.105, 0.014, bronze, { ax: [[1, 0, 0], [0, 0.8, 0.6], [0, -0.6, 0.8]] });
    gem(s, [k * 0.44, 0.5, 0.16], [0.08, 0.08, 0.085], paint(under, magma, crack(0.06, 0.009), 0.4), {}, D12);
  });
  // colossal maul held low, its head veined with fire
  s.tube([[0.44, 0.74, 0.05], [0.46, 0.22, 0.3]], 0.026, 0.026, bronze);
  s.box([0.46, 0.16, 0.32], [0.1, 0.1, 0.17], paint(under, magma, crack(0.07, 0.009), 0.4), { rd: 0.035, ax: rotY(0.15) });
  both(k => s.box([0.46, 0.16, 0.32 + k * 0.175], [0.108, 0.108, 0.014], bronze, { rd: 0.01, ax: rotY(0.15) }));
}, lit);

// ---------------------------------------------------------------- warden: ward-knight of the host, sugarloaf helm, sun halo, shield and crozier
bake('warden', 0.03, s => {
  const body = s.grp(0.04), cold = dim(ward, 0.5), steel = { ...silver, b: 0.04 }, cloth = { ...vow, b: 0.06 };
  both(k => {
    s.tube([[k * 0.1, 0.52, 0], [k * 0.11, 0.28, 0.03], [k * 0.11, 0.08, 0]], 0.065, 0.05, steel, body);
    s.ball([k * 0.11, 0.04, 0.05], [0.055, 0.04, 0.1], steel, body);
    dome(s, [k * 0.11, 0.3, 0.06], [0.055, 0.05, 0.045], bronze, { ax: [[1, 0, 0], [0, 0.3, 0.95], [0, -0.95, 0.3]] });
  });
  skirt(s, 0.3, 0.3, 0.25, 0.16, paint(cloth, silver, (x, y) => y < 0.34));
  // cuirass, tabard bearing the sun, belt
  s.lathe([0, 0.54, 0.0], 0.36, t => 0.15 + 0.05 * Math.sin(t * 2.6), steel, body);
  keel(s, [0, 0.8, 0.02], [0.2, 0.17, 0.165], steel);
  s.box([0, 0.69, 0.17], [0.08, 0.17, 0.022], cloth, { rd: 0.015 });
  sun3(s, [0, 0.72, 0.196], 0.036, 0.009, steel, upright, { res: 0.014 });
  s.ball([0, 0.72, 0.198], [0.02, 0.02, 0.014], dim(ward, 0.85), { res: 0.012 });
  s.torus([0, 0.585, 0.0], 0.17, 0.022, bronze);
  mantle(s, [0, 0.95, -0.13], 0.36, 0.62, 0.8, 0.42, 3, 0.07, paint({ ...vow, b: 0.14 }, silver, (x, y) => sun2(x, y - 0.7, 0.075), 0.3), 9, 1.6, 0.2);
  both(k => {
    gem(s, [k * 0.21, 0.94, 0.0], [0.14, 0.09, 0.15], steel, { ax: rotZ(-k * 0.35) });
    s.ball([k * 0.25, 0.99, 0.0], [0.045, 0.03, 0.045], cold, { res: 0.018 });
    // purity seals: a wax ward and a strip of scripture
    s.ball([k * 0.3, 0.9, 0.11], [0.022, 0.022, 0.014], cold, { res: 0.014 });
    sheet(s, tatter(0.045, 0.05, 0.16, 1, 0.03, rng(70 + k)), [k * 0.3, 0.89, 0.115], 0.014,
      { ...pall, b: 0.2, mod: (x, y) => (Math.sin(y * 260) > 0.3 ? -0.3 : 0) }, q => 0.25 * (0.89 - q[1]), { res: 0.018 });
    s.tube([[k * 0.2, 0.9, 0.0], [k * 0.3, 0.72, 0.02], [k * 0.34, 0.58, 0.12]], 0.055, 0.045, cloth, body);
    s.ball([k * 0.34, 0.57, 0.13], 0.05, steel);
  });
  // sugarloaf helm with lit sockets over a blue cowl, the hollow sun as a halo
  s.torus([0, 0.925, 0.0], 0.115, 0.045, { ...cloth, bump: [0.012, 22] });
  const helm = paint(steel, ward, (x, y, z) => z > 0.06 && Math.abs(x) < 0.009 && y > 0.96 && y < 1.01, 0.5);
  s.lathe([0, 0.93, 0.03], 0.27, t => 0.108 * (t < 0.55 ? 1 : Math.cos((t - 0.55) * 2.9)), helm);
  sockets(s, 1.04, 0.133, 0.042, 0.022, dim(ward, 0.85));
  s.torus([0, 1.085, 0.03], 0.108, 0.012, bronze);
  sun3(s, [0, 1.05, -0.15], 0.15, 0.015, cold, upright, { res: 0.02 });
  // kite shield on the left arm: enamel field, silver rim, the ward itself burning at its heart
  const kite = [[-0.14, 0.2], [0, 0.25], [0.14, 0.2], [0.14, -0.02], [0, -0.28], [-0.14, -0.02]], sc = [-0.38, 0.56, 0.2], sa = rotY(-0.5);
  sheet(s, kite, sc, 0.05, paint({ ...vow, b: -0.08 }, silver, (x, y, z) => {
    const u = (x - sc[0]) * sa[0][0] + (z - sc[2]) * sa[0][2], v = y - sc[1];
    return sun2(u, v - 0.03, 0.048) ? ward : sdPoly(kite, u, v) > -0.028;
  }, 0.35), q => -1.6 * (q[0] - sc[0]) ** 2, { res: 0.022 }, sa);
  // crozier in the right hand, a ward lantern hung in its crook
  s.tube([[0.37, 0.04, 0.17], [0.38, 1.1, 0.1]], 0.017, 0.017, bronze);
  s.tube([[0.38, 1.1, 0.1], [0.37, 1.2, 0.1], [0.29, 1.24, 0.11], [0.22, 1.18, 0.12], [0.24, 1.1, 0.12]], 0.02, 0.012, bronze);
  s.tube([[0.24, 1.1, 0.12], [0.24, 1.04, 0.12]], 0.006, 0.006, steel);
  s.lathe([0.24, 0.92, 0.12], 0.12, t => 0.052 - 0.02 * Math.abs(t - 0.5) * 2, dim(ward, 0.8));
  s.lathe([0.24, 1.03, 0.12], 0.03, [0.055, 0.015], steel);
  s.lathe([0.24, 0.9, 0.12], 0.025, [0.03, 0.058], steel);
}, lit);

// ---------------------------------------------------------------- tideborn: drowned water-bearer, angler skull and lure, a cracked urn of tide-light on its back
bake('tideborn', 0.032, s => {
  const body = s.grp(0.05), skull = s.grp(0.025), r = rng(21), pale = { ...relic, b: 0.1 }, tooth = { ...pall, b: 0.3 };
  const skin = paint({ ...drown, b: 0.06 }, tide, (x, y, z) => Math.abs(x) > 0.1 && spots(0.08, 0.017)(x, y, z));
  both(k => {
    s.tube([[k * 0.12, 0.5, -0.08], [k * 0.18, 0.27, 0.03], [k * 0.16, 0.07, -0.04]], 0.085, 0.06, skin, body);
    s.ball([k * 0.17, 0.04, 0.03], [0.07, 0.045, 0.11], { ...drown, b: 0.06 }, body);
  });
  s.ball([0, 0.55, -0.08], [0.19, 0.15, 0.16], skin, body);
  s.ball([0, 0.76, -0.04], [0.26, 0.2, 0.21], { ...skin, bump: [0.012, 14] }, body);
  s.ball([0, 0.66, 0.07], [0.17, 0.14, 0.1], { ...drown, b: 0.3 }, body);
  // angler skull thrust low and forward: crested cranium, lit sockets, a gaping maw ringed with needle fangs
  gem(s, [0, 0.92, 0.18], [0.16, 0.085, 0.17], pale, { ...skull, rd: 0.02 });
  s.tube([[0, 0.99, 0.3], [0, 1.02, 0.16], [0, 0.99, 0.02]], 0.024, 0.012, pale, skull);
  s.ball([0, 0.8, 0.25], [0.135, 0.08, 0.135], dark);
  const jaw = Array.from({ length: 9 }, (_, i) => { const a = -1.5 + i * 3 / 8; return [Math.sin(a) * 0.16, 0.71 - Math.cos(a) * 0.035, 0.22 + Math.cos(a) * 0.2]; });
  s.tube(jaw, 0.034, 0.034, pale, skull);
  s.ball([0, 0.7, 0.24], [0.135, 0.03, 0.16], pale, skull);
  jaw.forEach(([x, y, z], i) => {
    if (i % 2) spike(s, [x * 0.92, y, z - 0.01], [x * 0.88, 0.87, z + 0.03], 0.019, tooth, { res: 0.016 });
    else spike(s, [x * 0.9, 0.88, z * 0.94], [x * 0.86, 0.8, z * 0.97], 0.015, tooth, { res: 0.016 });
  });
  both(k => {
    s.ball([k * 0.13, 0.935, 0.262], [0.05, 0.028, 0.03], dark, { ax: rotZ(k * 0.45), res: 0.018 });
    s.ball([k * 0.136, 0.933, 0.28], [0.03, 0.014, 0.016], dim(tide, 0.6), { ax: rotZ(k * 0.45), res: 0.014 });
  });
  // lure dangling in front of the maw
  s.tube([[0, 1.0, 0.24], [0, 1.19, 0.3], [0, 1.2, 0.48], [0, 1.05, 0.55]], 0.024, 0.01, pale);
  s.ball([0, 0.99, 0.55], 0.062, dim(tide, 0.55), { res: 0.018 });
  s.ball([0, 0.99, 0.585], 0.032, dim(tide, 0.95), { res: 0.016 });
  for (const [x, y, z] of [[0.07, 0.66, 0.38], [-0.06, 0.64, 0.35], [0.13, 0.68, 0.26], [0.0, 0.61, 0.42]]) s.ball([x, y, z], [0.012, 0.02, 0.012], tide, { res: 0.012 });
  // the urn it bears: cracked terracotta roped to the back, brimming with tide-light
  const ua = rotX(-0.3), uc = [0, 0.74, -0.27], up = h => uc.map((v, j) => v + ua[1][j] * h);
  const belly = t => (t < 0.72 ? 0.075 + 0.11 * Math.sin(Math.PI * t / 0.72) ** 0.7 : t < 0.9 ? 0.07 : 0.1);
  s.lathe(uc, 0.46, belly,
    paint({ ...rust, b: 0.06 }, tide, (x, y, z) => crack(0.11, 0.009)(x, y, z) || (y > 1.02 && Math.sin(Math.atan2(z + 0.4, x) * 4) > 0.75)), { ax: ua });
  s.ball(up(0.46), [0.085, 0.022, 0.085], dim(tide, 0.6), { ax: ua, res: 0.02 });
  s.ball(up(0.47), [0.045, 0.02, 0.045], dim(tide, 0.98), { ax: ua, res: 0.018 });
  for (const h of [0.1, 0.25]) s.torus(up(h), h < 0.2 ? 0.165 : 0.185, 0.018, { ...bronze, bump: [0.006, 40] }, { ax: ua });
  both(k => s.tube([up(0.25).map((v, j) => v + (j ? 0 : k * 0.17)), [k * 0.2, 0.95, -0.02], [k * 0.14, 0.8, 0.17]], 0.016, 0.016, bronze));
  // tide-light running down the urn and dripping behind, a starfish clinging to it
  for (const [a, l] of [[0.6, 0.2], [2.3, 0.28], [3.9, 0.16], [5.2, 0.24]]) {
    const p = h => up(h).map((v, j) => v + (j === 0 ? Math.cos(a) : j === 2 ? Math.sin(a) : 0) * (belly(h / 0.46) + 0.008));
    s.tube([p(0.45), p(0.4), p(0.36), p(0.36 - l * 0.5), p(0.36 - l)], 0.016, 0.008, dim(tide, 0.7), { res: 0.018 });
  }
  for (const [x, y, z] of [[0.05, 0.6, -0.36], [-0.08, 0.45, -0.38], [0.02, 0.3, -0.4]]) s.ball([x, y, z], [0.012, 0.022, 0.012], dim(tide, 0.8), { res: 0.012 });
  for (let i = 0; i < 5; i++) {
    const a = i * Math.PI * 0.4 + 0.3;
    s.tube([[0.17, 0.92, -0.25], [0.19 + 0.01 * Math.cos(a), 0.92 + 0.075 * Math.sin(a), -0.25 + 0.075 * Math.cos(a)]], 0.022, 0.008, coral, { res: 0.018 });
  }
  // kelp shroud hanging from the shoulders, barnacles and coral on the back
  for (let i = 0; i < 9; i++) {
    const a = -2.2 + i * 0.55;
    sheet(s, tatter(0.11, 0.12, 0.28 + r() * 0.12, 2, 0.08, rng(60 + i)), [Math.sin(a) * 0.23, 0.93, Math.cos(a) * 0.18 - 0.02], 0.022, { ...kelp, b: 0.08 },
      q => -0.2 * (0.93 - q[1]), body, rotY(a));
  }
  for (let i = 0; i < 9; i++) {
    const a = r() * 3 - 1.5, y = 0.6 + r() * 0.3, c = Math.cos(a), n = Math.sin(a);
    s.lathe([n * 0.25, y, -c * 0.1 - 0.04], 0.045, [0.036, 0.018], pale, { ax: [[c, 0, n], [n, 0.35, -c * 0.4], [0, 1, 0]] });
  }
  both(k => {
    s.tube([[k * 0.2, 0.94, -0.04], [k * 0.3, 1.06, -0.08], [k * 0.29, 1.17, -0.04]], 0.038, 0.012, coral);
    s.tube([[k * 0.28, 1.03, -0.07], [k * 0.38, 1.09, -0.04]], 0.028, 0.008, coral);
  });
  // long webbed arms speckled with light
  both(k => {
    s.tube([[k * 0.22, 0.86, 0.0], [k * 0.34, 0.66, -0.02], [k * 0.37, 0.5, 0.14]], 0.075, 0.05, skin, body);
    s.ball([k * 0.38, 0.47, 0.16], [0.06, 0.06, 0.055], skin, body);
    for (let i = -1; i <= 1; i++)
      s.tube([[k * 0.38, 0.46, 0.18], [k * (0.38 + i * 0.035), 0.38, 0.23], [k * (0.39 + i * 0.04), 0.32, 0.22]], 0.014, 0.004, pale);
  });
  // rusted anchor in the right hand
  s.tube([[0.39, 0.62, 0.17], [0.41, 0.1, 0.2]], 0.03, 0.03, rust);
  s.torus([0.39, 0.67, 0.17], 0.04, 0.014, rust, { ax: [[0, 1, 0], [1, 0, 0], [0, 0, 1]] });
  s.tube([[0.41, 0.2, 0.03], [0.41, 0.08, 0.1], [0.41, 0.06, 0.2], [0.41, 0.08, 0.3], [0.41, 0.2, 0.37]], t => 0.014 + 0.03 * Math.sin(Math.PI * t), 0, rust);
  s.tube([[0.33, 0.55, 0.18], [0.47, 0.55, 0.18]], 0.02, 0.02, rust);
}, lit);

// ---------------------------------------------------------------- king: the Hollow King, a soul burning in his empty crown, sun halo and greatsword
bake('king', 0.03, s => {
  const body = s.grp(0.05), aura = dim(gilt, 0.35), mail = night, robe = { ...shroud, b: 0.06 };
  both(k => {
    s.tube([[k * 0.1, 0.56, 0], [k * 0.12, 0.3, 0.03], [k * 0.12, 0.08, 0]], 0.08, 0.06, mail, body);
    gem(s, [k * 0.12, 0.045, 0.06], [0.065, 0.048, 0.13], mail, {}, D12);
    dome(s, [k * 0.12, 0.31, 0.07], [0.062, 0.06, 0.05], regal, { ax: [[1, 0, 0], [0, 0.3, 0.95], [0, -0.95, 0.3]] });
  });
  skirt(s, 0.3, 0.3, 0.27, 0.17, paint(robe, regal, (x, y) => y < 0.34));
  both(k => dome(s, [k * 0.14, 0.54, 0.06], [0.13, 0.11, 0.16], paint(mail, regal, (x, y) => y < 0.555), { ax: rotZ(k * 0.35) }));
  s.ball([0, 0.68, 0.02], [0.17, 0.13, 0.14], mail, body);
  // breastplate with the sun in gold around a soul gem
  keel(s, [0, 0.9, 0.02], [0.25, 0.21, 0.18], mail);
  sun3(s, [0, 0.9, 0.178], 0.05, 0.012, regal, upright, { res: 0.016 });
  s.ball([0, 0.9, 0.18], [0.026, 0.026, 0.018], dim(soul, 0.8), { res: 0.014 });
  s.torus([0, 0.64, 0.02], 0.168, 0.02, regal);
  s.box([0, 0.64, 0.185], [0.036, 0.03, 0.014], regal, { rd: 0.006 });
  // swallowtail cape blazoned with the sun, pale fur mantle
  mantle(s, [0, 1.08, -0.13], 0.46, 1.04, 0.95, 0.5, 4, 0.12, paint(robe, regal, (x, y) => sun2(x, y - 0.74, 0.085)), 4, 1.2, 0.4);
  s.torus([0, 1.03, -0.01], 0.165, 0.06, paint({ ...pall, b: 0.22, bump: [0.02, 24] }, soot, spots(0.07, 0.011)));
  both(k => {
    gem(s, [k * 0.28, 1.0, 0.0], [0.16, 0.095, 0.16], mail, { ax: rotZ(-k * 0.4) });
    dome(s, [k * 0.33, 0.92, 0.0], [0.14, 0.085, 0.15], paint(mail, regal, (x, y) => y < 0.935), { ax: rotZ(-k * 0.6) });
    spike(s, [k * 0.28, 1.06, -0.02], [k * 0.42, 1.27, -0.08], 0.04, regal);
    s.ball([k * 0.3, 1.075, 0.09], 0.028, dim(soul, 0.6), { res: 0.016 });
  });
  // hollow helm with soul-lit sockets, tall crown with a soul-fire burning where the skull should be, halo
  s.ball([0, 1.17, 0.015], [0.105, 0.11, 0.1], mail);
  s.ball([0, 1.135, 0.07], [0.072, 0.085, 0.07], { ...pall, mod: (x, y) => (y < 1.085 && Math.sin(x * 160) > 0.2 ? -0.45 : 0) });
  sockets(s, 1.15, 0.134, 0.03, 0.02, dim(soul, 0.5));
  s.torus([0, 1.25, 0.04], 0.105, 0.026, regal);
  for (let i = 0; i < 7; i++) {
    const a = i * Math.PI * 2 / 7 + Math.PI / 2, x = Math.cos(a) * 0.105, z = Math.sin(a) * 0.105;
    spike(s, [x, 1.25, 0.04 + z], [x * 1.35, 1.41 + (i === 0 ? 0.06 : 0), 0.04 + z * 1.35], 0.03, regal, { res: 0.018 });
    s.ball([x * 1.22, 1.25, 0.04 + z * 1.22], 0.014, dim(soul, 0.9), { res: 0.012 });
  }
  s.tube([[0, 1.25, 0.04], [0.012, 1.34, 0.03], [-0.01, 1.43, 0.02]], t => 0.065 * (1 - t) + 0.008, 0, dim(soul, 0.45), { res: 0.02 });
  s.tube([[0, 1.25, 0.04], [0.006, 1.33, 0.035]], 0.035, 0.008, dim(soul, 0.95), { res: 0.018 });
  sun3(s, [0, 1.15, -0.21], 0.24, 0.015, aura, upright, { res: 0.02 });
  // arms, gold-cuffed gauntlets; a captive soul turning over the open left hand
  both(k => {
    s.tube([[k * 0.27, 0.95, 0], [k * 0.34, 0.77, 0.02], [k * 0.35, 0.65, 0.14]], 0.065, 0.05, mail, body);
    s.ball([k * 0.35, 0.63, 0.16], 0.05, mail);
    s.torus([k * 0.35, 0.69, 0.1], 0.055, 0.014, regal, { ax: [[1, 0, 0], [0, 0.8, 0.6], [0, -0.6, 0.8]] });
  });
  s.ball([-0.36, 0.78, 0.2], 0.05, dim(soul, 0.5), { res: 0.018 });
  s.ball([-0.36, 0.78, 0.2], 0.026, dim(soul, 0.98), { res: 0.016 });
  s.torus([-0.36, 0.78, 0.2], 0.075, 0.008, aura, { ax: rotZ(0.5), res: 0.016 });
  // greatsword held upright, its fuller a seam of soul-light
  s.tube([[0.35, 0.53, 0.17], [0.35, 0.74, 0.18]], 0.022, 0.022, robe);
  s.tube([[0.23, 0.76, 0.18], [0.35, 0.73, 0.18], [0.47, 0.76, 0.18]], 0.03, 0.03, regal);
  s.extrude([[[-0.07, 0], [0.07, 0], [0.06, 0.6], [0, 0.74], [-0.06, 0.6]]], [0.35, 0.74, 0.18], 0.032,
    paint({ ...plate, b: 0.14 }, soul, (x, y) => Math.abs(x - 0.35) < 0.016 && y > 0.8 && y < 1.36), { rd: 0.008 });
  s.ball([0.35, 0.51, 0.17], 0.03, regal);
}, lit);

// ---------------------------------------------------------------- wisp: death's-head luna moth, velvet wings eyed with the hollow sun in soul-light
bake('wisp', 0.024, s => {
  const body = s.grp(0.03), ruff = { ...fur, b: 0.1, bump: [0.014, 34] };
  const frame = (u, w0 = [0, 0, 1]) => {
    const n = v => { const l = Math.hypot(...v); return v.map(x => x / l); }, x = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
    const U = n(u), W = n(x(U, w0)); return [U, x(W, U), W];
  };
  s.ball([0, 0.55, 0.02], [0.08, 0.085, 0.095], ruff, body);
  s.ball([0, 0.585, 0.125], [0.058, 0.062, 0.055], { ...pall, b: 0.2 });
  s.tube([[0, 0.52, -0.06], [0, 0.45, -0.14], [0, 0.36, -0.19]], 0.07, 0.022, paint({ ...veil, b: 0.1 }, halo, (x, y) => (y * 30) % 1 < 0.5), body);
  sockets(s, 0.595, 0.168, 0.027, 0.018, dim(ghost, 0.8));
  both(k => {
    s.puff([[[0, 0], [0.06, 0.03], [0.17, 0.012], [0.19, 0], [0.17, -0.012], [0.06, -0.03]]], [k * 0.025, 0.63, 0.15], 0.016, ruff, { ax: frame([k * 0.45, 0.8, 0.4], [0, 1, 0]), width: 0.01 });
    const wing = (loop, U, V, c, spot, sr) => {
      const W = [U[1] * V[2] - U[2] * V[1], U[2] * V[0] - U[0] * V[2], U[0] * V[1] - U[1] * V[0]];
      const uv = (x, y, z) => { const d = [x - c[0], y - c[1], z - c[2]]; return [d[0] * U[0] + d[1] * U[1] + d[2] * U[2], d[0] * V[0] + d[1] * V[1] + d[2] * V[2]]; };
      const mat = paint({ ...vow, b: -0.08 }, veil, (x, y, z) => {
        const [u, v] = uv(x, y, z);
        const e = Math.hypot(u - spot[0], v - spot[1]) / sr;
        return e < 0.34 || (e > 0.99 && e < 1.19) ? ghost : sdPoly(loop, u, v) > -0.025;
      });
      s.puff([loop], c, 0.028, mat, { ax: [U, V, W], width: 0.02 });
    };
    const lift = a => [k * Math.cos(a), Math.sin(a), 0];
    wing([[0, 0.05], [0.18, 0.15], [0.4, 0.18], [0.55, 0.14], [0.5, 0.06], [0.42, -0.03], [0.3, -0.09], [0.12, -0.09], [0.02, -0.03]],
      lift(0.45), [0, 0, 1], [k * 0.04, 0.58, 0.03], [0.31, 0.045], 0.042);
    wing([[0, 0.0], [0.16, 0.02], [0.3, -0.04], [0.34, -0.14], [0.3, -0.24], [0.26, -0.36], [0.24, -0.54], [0.2, -0.38], [0.15, -0.27], [0.06, -0.16], [0.0, -0.06]],
      lift(0.25), [0, 0.5, 0.866], [k * 0.04, 0.53, -0.04], [0.19, -0.13], 0.026);
  });
  for (let i = -1; i <= 1; i += 2)
    s.tube([[i * 0.02, 0.34, -0.17], [i * 0.06, 0.2, -0.22], [i * 0.04, 0.06, -0.3]], 0.018, 0.004, dim(soul, 0.5));
}, lit);
};
