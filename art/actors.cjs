// Enemies: organic dark-fantasy creatures built from smooth-blended forms, each keyed by one glowing accent.
module.exports = ({ bake, material, metal, glow, rotY, rotZ, darkIron, silver, bronze, obsidian, ghost, ember, crimson, bone, enamel, dark }) => {
const ash    = material(0x17191f, 0x2e2f35, 0x4c4a4e, 0x75706d, 0xa39a91, 0xd6ccbc);
const rag    = material(0x07080b, 0x101217, 0x1b1d23, 0x2a2b31, 0x3c3c41, 0x535150);
const rust   = material(0x120c0a, 0x2a1810, 0x4a2a18, 0x6e4022, 0x95602e);
const drown  = material(0x041014, 0x081d22, 0x0f2f32, 0x184440, 0x285c52, 0x427a68);
const kelp   = material(0x060d09, 0x0d1b12, 0x16301b, 0x264823, 0x3e6530);
const coral  = material(0x1d0a14, 0x3f1428, 0x6e2238, 0xa33d47, 0xd8705e, 0xf2a07a);
const veil   = material(0x0b0818, 0x17112e, 0x261d48, 0x3a2e66, 0x52438a, 0x7462b0);
const fur    = material(0x1a1828, 0x34304a, 0x55506e, 0x7d7896, 0xaaa6bf, 0xd6d3e2);
const iron   = metal(0x090b0e, 0x11151a, 0x1b2128, 0x29313a, 0x3d4752, 0x66727e);
const relic  = material(0x0e1a1c, 0x1f3236, 0x3a5054, 0x5c7472, 0x869c92, 0xb4c4b2);
const regal  = metal(0x24180a, 0x553910, 0x93641c, 0xcc9634, 0xf2c95e, 0xfff0b0);
const magma  = glow(0x4a0a06, 0x8a1608, 0xc42a0c, 0xe8441a, 0xff6420);
const cinder = glow(0x5c260a, 0x9c440e, 0xd86c18, 0xf88e28);
const tide   = glow(0x0b4a4e, 0x138a86, 0x2cc4ad, 0x6af0cf);
const lumen  = glow(0x0a3c44, 0x0f6a6c, 0x18998e, 0x26c4a8);
const halo   = glow(0x2a1660, 0x4a2a9c, 0x6c40cc, 0x9058ec);
const ward   = glow(0x0b2350, 0x1a4c9a, 0x3a86d8, 0x86c4ff, 0xd0ecff);
const soul   = glow(0x2d1a5c, 0x5a36a8, 0x9a6ee6, 0xd2b8ff, 0xf4ecff);
const gilt   = glow(0x8a4a1c, 0xd08a34, 0xf5c45e, 0xfff0b8);
const dim = (m, v) => ({ ...m, v });
const hot = dim(ember, 0.6), red = dim(ember, 0.3);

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
const paint = (mat, ramp, test) => ({ ...mat, rf: (x, y, z) => { const t = test(x, y, z); return t ? (t.r || ramp.r) : null; } });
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
// Cape hanging from top centre c: wraps forward by `wrap` at the edges, flows back by `flow` per unit of drop.
const cape = (s, c, w0, w1, len, n, jag, mat, seed, wrap = 2, flow = 0.3, o = {}) =>
  sheet(s, tatter(w0, w1, len, n, jag, rng(seed)), c, 0.03, mat, q => wrap * q[0] * q[0] - flow * (c[1] - q[1]), o);
const eyes = (s, y, z, dx, r, mat) => both(k => s.ball([k * dx, y, z], r, mat, { res: 0.016 }));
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

// ---------------------------------------------------------------- hollow: gaunt hooded ghoul, ember eyes and a coal for a heart
bake('hollow', 0.028, s => {
  const body = s.grp(0.03), cloth = s.grp(0.03), smolder = h => paint(rag, cinder, (x, y) => y < h);
  const skin = paint({ ...ash, b: 0.08 }, cinder, (x, y, z) => z < -0.03 && Math.abs(x) < 0.15 && y > 0.6 && y < 0.92 && crack(0.055, 0.006)(x, y, z));
  const limb = (a, b, r0, r1) => s.tube([a, b], r0, r1, skin, body);
  both(k => {
    limb([k * 0.07, 0.5, -0.06], [k * 0.13, 0.3, 0.06], 0.042, 0.03);
    limb([k * 0.13, 0.3, 0.06], [k * 0.11, 0.09, -0.06], 0.03, 0.02);
    s.tube([[k * 0.11, 0.09, -0.06], [k * 0.115, 0.03, 0.0], [k * 0.12, 0.02, 0.1]], 0.022, 0.013, skin, body);
    s.ball([k * 0.13, 0.3, 0.06], 0.034, skin, body);
    s.tube([[k * 0.125, 0.25, 0.04], [k * 0.115, 0.13, -0.03]], 0.033, 0.026, rag, { bump: [0.008, 30] });
    limb([k * 0.12, 0.84, 0.05], [k * 0.25, 0.68, 0.0], 0.034, 0.025);
    s.ball([k * 0.25, 0.68, 0.0], 0.029, skin, body);
    limb([k * 0.25, 0.68, 0.0], [k * 0.3, 0.52, 0.17], 0.026, 0.019);
    s.ball([k * 0.3, 0.51, 0.18], [0.026, 0.03, 0.034], skin, body);
    for (let i = -1; i <= 2; i++)
      s.tube([[k * (0.3 + i * 0.01), 0.5, 0.2], [k * (0.3 + i * 0.024), 0.44, 0.25], [k * (0.31 + i * 0.03), 0.37, 0.24]], 0.011, 0.003, bone);
    s.ball([k * 0.075, 0.83, -0.07], [0.055, 0.045, 0.03], skin, body);
  });
  // starved hunched torso: a bare bony back burning from within, ribs caging an ember heart
  s.ball([0, 0.5, -0.06], [0.08, 0.06, 0.07], rag, body);
  s.tube([[0, 0.52, -0.07], [0, 0.64, -0.07], [0, 0.76, -0.02], [0, 0.84, 0.06]], t => 0.06 + 0.035 * Math.sin(t * 2.6), 0, skin, body);
  s.ball([0, 0.74, 0.02], [0.095, 0.085, 0.085], skin, body);
  s.ball([0, 0.83, -0.02], [0.12, 0.07, 0.1], skin, body);
  for (let i = 0; i < 7; i++) {
    const a = 0.35 + i * 0.2;
    s.ball([0, 0.5 + Math.sin(a) * 0.36, 0.1 - Math.cos(a) * 0.24 - 0.02], 0.021, bone, { res: 0.018 });
  }
  s.ball([0, 0.71, 0.09], [0.04, 0.05, 0.03], red);
  s.ball([0, 0.71, 0.105], [0.018, 0.026, 0.016], hot, { res: 0.016 });
  for (const y of [0.67, 0.715, 0.76]) s.tube([[-0.075, y, 0.05], [0, y + 0.01, 0.115], [0.075, y, 0.05]], 0.01, 0.01, bone);
  // drooping cowl with a smouldering tip, a ragged mantle at the throat
  hollowed(s, [[0, 0.86, 0.21], [0.1, 0.105, 0.13]], [[0, 0.83, 0.33], [0.07, 0.075, 0.1]], rag, cloth);
  s.tube([[0, 0.93, 0.17], [0, 0.98, 0.05], [0, 0.93, -0.06], [0, 0.83, -0.12]], t => 0.07 * (1 - t) + 0.012, 0, smolder(0.87), cloth);
  s.ball([0, 0.83, 0.24], [0.06, 0.065, 0.06], dark);
  eyes(s, 0.835, 0.295, 0.03, [0.019, 0.013, 0.01], hot);
  for (let i = 0; i < 6; i++) {
    const a = -1.5 + i * 0.6;
    sheet(s, tatter(0.09, 0.11, 0.17 + (i % 2) * 0.05, 2, 0.06, rng(40 + i)), [Math.sin(a) * 0.12, 0.89, Math.cos(a) * 0.09 + 0.08], 0.018, smolder(0.75),
      q => -0.2 * (0.89 - q[1]), cloth, rotY(a));
  }
  both(k => sheet(s, tatter(0.12, 0.14, 0.24, 2, 0.06, rng(5 + k)), [0, 0.52, k * 0.07 - 0.06], 0.02, smolder(0.33), q => k * 0.25 * (0.52 - q[1])));
  // notched rusty cleaver in the right hand
  s.extrude([[[-0.02, 0.012], [0.22, 0.03], [0.3, 0.0], [0.29, -0.05], [0.24, -0.04], [0.21, -0.065], [0.15, -0.045], [0.1, -0.06], [0.04, -0.035], [-0.02, -0.012]]],
    [0.3, 0.47, 0.2], 0.02, paint(iron, rust, (x, y) => y < 0.43), { ax: [[0, -0.5, 0.87], [0, 0.87, 0.5], [1, 0, 0]], rd: 0.005 });
});

// ---------------------------------------------------------------- juggernaut: forge-born plate brute, molten seams, colossal maul
bake('juggernaut', 0.036, s => {
  const body = s.grp(0.06);
  // pauldron: a stepped front profile of three flaring lames, extruded and rounded in plan by an ellipsoid, molten under each lip
  const lames = [[0, 0], [0, 0.1], [0.08, 0.17], [0.2, 0.16], [0.31, 0.08], [0.31, 0.045], [0.27, 0.045], [0.35, -0.01], [0.35, -0.045], [0.31, -0.045],
    [0.39, -0.11], [0.38, -0.14], [0.22, -0.08], [0.08, -0.04]];
  const pauldron = k => {
    const c = [k * 0.2, 0.97, 0.0], mat = paint(iron, magma, (x, y) => [0.035, -0.055].some(h => Math.abs(y - c[1] - h) < 0.017) && Math.abs(x) > 0.27);
    s.join('common', s.extrude([lames.map(([x, y]) => [k * x, y])], c, 0.44, mat, { hold: true, rd: 0.02 }),
      s.ball([k * 0.34, 0.88, 0.0], [0.34, 0.26, 0.2], mat, { hold: true }), { r: 0.01, reach: 0, mat });
  };
  const chest = paint(iron, magma, (x, y, z) => z > 0.05 && Math.abs(x) < 0.02 && y > 0.74 && y < 0.92);
  both(k => {
    s.tube([[k * 0.15, 0.52, 0], [k * 0.19, 0.28, 0.05], [k * 0.18, 0.1, 0]], 0.095, 0.075, darkIron, body);
    s.lathe([k * 0.185, 0.1, 0.02], 0.17, [0.085, 0.1], iron);
    dome(s, [k * 0.19, 0.3, 0.05], [0.085, 0.09, 0.07], iron, { ax: [[1, 0, 0], [0, 0.3, 0.95], [0, -0.95, 0.3]] });
    gem(s, [k * 0.18, 0.05, 0.06], [0.09, 0.05, 0.15], obsidian, {}, D12);
  });
  s.ball([0, 0.6, 0.0], [0.22, 0.16, 0.18], darkIron, body);
  for (let i = 0; i < 3; i++) s.lathe([0, 0.44 + i * 0.075, 0.01], 0.08, [0.25 - i * 0.012, 0.215 - i * 0.012], iron);
  keel(s, [0, 0.82, 0.02], [0.29, 0.23, 0.24], chest);
  s.lathe([0, 0.665, 0.02], 0.02, 0.232, dim(magma, 0.35));
  // hunched back ridge of spikes
  for (let i = 0; i < 3; i++) spike(s, [0, 0.92 - i * 0.12, -0.14 - i * 0.02], [0, 1.08 - i * 0.14, -0.32 - i * 0.03], 0.05 - i * 0.008, obsidian);
  // bucket helm sunk between the shoulders, burning T visor, forward horns
  const helm = paint(obsidian, magma, (x, y, z) => z > 0.18 && ((Math.abs(y - 0.99) < 0.014 && Math.abs(x) < 0.065) || (Math.abs(x) < 0.014 && y > 0.93 && y < 1.0)));
  s.lathe([0, 0.88, 0.12], 0.18, t => 0.102 - 0.012 * t, helm);
  s.lathe([0, 1.06, 0.12], 0.02, [0.09, 0.05], obsidian);
  both(k => s.tube([[k * 0.08, 1.0, 0.12], [k * 0.19, 1.04, 0.15], [k * 0.24, 1.14, 0.25]], 0.034, 0.004, obsidian));
  // towering layered pauldrons with molten rims and spikes
  both(k => {
    s.ball([k * 0.34, 0.92, 0.0], [0.15, 0.12, 0.15], darkIron, body);
    pauldron(k);
    for (let j = 0; j < 3; j++) spike(s, [k * (0.3 + j * 0.06), 1.1 - j * 0.035, -0.04], [k * (0.42 + j * 0.08), 1.22 - j * 0.07, -0.1], 0.034 - j * 0.004, obsidian);
  });
  // arms, flared cuffs and molten fists
  both(k => {
    s.tube([[k * 0.34, 0.86, 0], [k * 0.41, 0.7, 0.0], [k * 0.43, 0.56, 0.12]], 0.08, 0.07, darkIron, body);
    s.lathe([k * 0.43, 0.56, 0.1], 0.1, [0.075, 0.1], obsidian, { ax: [[1, 0, 0], [0, 0.8, 0.6], [0, -0.6, 0.8]] });
    gem(s, [k * 0.44, 0.5, 0.16], [0.075, 0.075, 0.08], paint(obsidian, magma, crack(0.055, 0.006)), {}, D12);
  });
  // colossal maul held low, its head veined with fire
  s.tube([[0.44, 0.74, 0.05], [0.46, 0.22, 0.3]], 0.024, 0.024, darkIron);
  s.box([0.46, 0.16, 0.32], [0.1, 0.1, 0.17], paint(obsidian, magma, crack(0.06, 0.006)), { rd: 0.035, ax: rotY(0.15) });
  both(k => s.box([0.46, 0.16, 0.32 + k * 0.175], [0.105, 0.105, 0.012], iron, { rd: 0.01, ax: rotY(0.15) }));
});

// ---------------------------------------------------------------- warden: hooded ward-knight, cold soul-light face, halo and lantern
bake('warden', 0.032, s => {
  const body = s.grp(0.04), cold = dim(ward, 0.4);
  both(k => {
    s.tube([[k * 0.09, 0.52, 0], [k * 0.1, 0.27, 0.03], [k * 0.1, 0.08, 0]], 0.06, 0.05, silver, body);
    s.tube([[k * 0.1, 0.05, -0.02], [k * 0.1, 0.03, 0.12]], 0.045, 0.03, darkIron);
  });
  // robe: a slit skirt and a long back cape
  cut(s, s.lathe([0, 0.06, 0], 0.56, t => 0.27 - 0.13 * Math.pow(t, 0.8), enamel, { hold: true }), s.box([0, 0.2, 0.3], [0.05, 0.3, 0.2], enamel, { hold: true }));
  s.torus([0, 0.08, 0], 0.255, 0.018, silver);
  s.lathe([0, 0.56, 0.0], 0.38, t => 0.15 + 0.04 * Math.sin(t * 2.6), silver, body);
  s.box([0, 0.62, 0.15], [0.07, 0.25, 0.03], paint(enamel, ward, (x, y, z) => (Math.abs(x) < 0.012 && y > 0.57 && y < 0.75) || (Math.abs(y - 0.69) < 0.012 && Math.abs(x) < 0.045)), { rd: 0.02 });
  s.torus([0, 0.6, 0.0], 0.16, 0.022, bronze);
  cape(s, [0, 0.95, -0.12], 0.36, 0.52, 0.88, 5, 0.06, enamel, 9, 1.8, 0.18);
  both(k => gem(s, [k * 0.17, 0.91, 0.0], [0.12, 0.08, 0.13], silver, { ax: rotZ(-k * 0.35) }));
  // hood and glowing face
  hollowed(s, [[0, 1.04, 0.0], [0.12, 0.135, 0.13]], [[0, 1.02, 0.15], [0.08, 0.1, 0.1]], enamel);
  s.tube([[0, 1.12, -0.02], [0, 1.2, -0.08], [0, 1.22, -0.16]], 0.07, 0.01, enamel);
  s.ball([0, 1.02, 0.06], [0.07, 0.085, 0.07], dim(ward, 0.1));
  eyes(s, 1.03, 0.125, 0.03, [0.02, 0.012, 0.012], dim(ward, 0.7));
  // ward halo
  s.torus([0, 1.03, -0.17], 0.17, 0.016, cold, { ax: [[1, 0, 0], [0, 0, 1], [0, -1, 0]], res: 0.02 });
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4 + Math.PI / 8, c = Math.cos(a), d = Math.sin(a), l = i % 2 ? 0.215 : 0.25;
    spike(s, [c * 0.15, 1.03 + d * 0.15, -0.17], [c * l, 1.03 + d * l, -0.17], 0.02, cold, { res: 0.02 });
  }
  // arms: lantern on a chain (right), sword (left)
  both(k => s.tube([[k * 0.18, 0.9, 0.0], [k * 0.27, 0.72, 0.02], [k * 0.29, 0.58, 0.12]], 0.05, 0.04, enamel, body));
  s.ball([0.29, 0.57, 0.13], 0.04, silver);
  s.tube([[0.29, 0.55, 0.14], [0.3, 0.46, 0.15]], 0.006, 0.006, silver);
  s.lathe([0.3, 0.32, 0.15], 0.14, t => 0.055 - 0.02 * Math.abs(t - 0.5) * 2, dim(ward, 0.75));
  both(k => both(j => s.tube([[0.3 + k * 0.055, 0.31, 0.15 + j * 0.055], [0.3 + k * 0.05, 0.46, 0.15 + j * 0.05]], 0.009, 0.009, silver)));
  s.lathe([0.3, 0.45, 0.15], 0.04, [0.06, 0.02], silver);
  s.lathe([0.3, 0.29, 0.15], 0.03, [0.04, 0.065], silver);
  s.ball([-0.29, 0.57, 0.13], 0.04, silver);
  s.tube([[-0.29, 0.57, 0.13], [-0.3, 0.66, 0.19]], 0.014, 0.014, bronze);
  s.tube([[-0.22, 0.6, 0.14], [-0.36, 0.55, 0.12]], 0.016, 0.016, bronze);
  s.tube([[-0.29, 0.57, 0.13], [-0.31, 0.12, 0.08]], 0.03, 0.006, silver);
});

// ---------------------------------------------------------------- tideborn: drowned thing with a pale angler skull, lure, kelp shroud, anchor
bake('tideborn', 0.032, s => {
  const body = s.grp(0.05), skull = s.grp(0.025), r = rng(21);
  const skin = paint(drown, lumen, (x, y, z) => Math.abs(x) > 0.08 && spots(0.07, 0.014)(x, y, z));
  both(k => {
    s.tube([[k * 0.11, 0.5, -0.1], [k * 0.16, 0.27, 0.02], [k * 0.14, 0.07, -0.05]], 0.07, 0.05, skin, body);
    s.tube([[k * 0.14, 0.04, -0.07], [k * 0.16, 0.025, 0.08]], 0.045, 0.03, drown, body);
  });
  s.ball([0, 0.55, -0.1], [0.16, 0.14, 0.14], skin, body);
  s.ball([0, 0.76, -0.06], [0.23, 0.18, 0.19], { ...skin, bump: [0.012, 14] }, body);
  s.ball([0, 0.66, 0.04], [0.15, 0.13, 0.1], { ...drown, b: 0.22 }, body);
  // angler skull thrust low and forward: crested cranium, lateral eyes, a gaping maw ringed with needle fangs
  gem(s, [0, 0.9, 0.16], [0.13, 0.065, 0.14], relic, { ...skull, rd: 0.02 });
  s.tube([[0, 0.955, 0.25], [0, 0.98, 0.14], [0, 0.96, 0.02]], 0.018, 0.01, relic, skull);
  s.ball([0, 0.8, 0.22], [0.11, 0.065, 0.11], dark);
  const jaw = Array.from({ length: 9 }, (_, i) => { const a = -1.5 + i * 3 / 8; return [Math.sin(a) * 0.13, 0.73 - Math.cos(a) * 0.03, 0.2 + Math.cos(a) * 0.17]; });
  s.tube(jaw, 0.028, 0.028, relic, skull);
  s.ball([0, 0.72, 0.22], [0.11, 0.025, 0.13], relic, skull);
  jaw.forEach(([x, y, z], i) => {
    spike(s, [x * 0.92, y, z - 0.01], [x * 0.9, 0.85 + (i % 2) * 0.035, z + 0.02], 0.012, bone, { res: 0.016 });
    if (i % 2) spike(s, [x * 0.88, 0.86, z * 0.94], [x * 0.86, 0.79, z * 0.96], 0.01, bone, { res: 0.016 });
  });
  both(k => s.ball([k * 0.12, 0.92, 0.23], [0.022, 0.016, 0.02], tide, { ax: rotZ(k * 0.4), res: 0.014 }));
  // lure dangling in front of the maw
  s.tube([[0, 0.97, 0.22], [0, 1.15, 0.27], [0, 1.15, 0.44], [0, 1.0, 0.5]], 0.022, 0.009, relic);
  s.ball([0, 0.95, 0.5], 0.055, dim(tide, 0.6), { res: 0.018 });
  s.ball([0, 0.95, 0.535], 0.028, tide, { res: 0.016 });
  for (const [x, y, z] of [[0.06, 0.68, 0.33], [-0.05, 0.66, 0.3], [0.11, 0.7, 0.22], [0.0, 0.63, 0.36]]) s.ball([x, y, z], [0.01, 0.016, 0.01], tide, { res: 0.012 });
  // spined coral fin down the back
  sheet(s, [[0, -0.05], [0.05, 0.18], [0.1, 0.06], [0.17, 0.2], [0.23, 0.05], [0.3, 0.15], [0.35, 0.03], [0.41, 0.09], [0.44, -0.08]], [0, 0.95, 0.03], 0.024, coral,
    () => 0, {}, [[0, -0.55, -0.83], [0, 0.83, -0.55], [1, 0, 0]]);
  // kelp shroud hanging from the shoulders, coral and barnacles on the back
  for (let i = 0; i < 9; i++) {
    const a = -2.2 + i * 0.55;
    sheet(s, tatter(0.09, 0.1, 0.42 + r() * 0.2, 2, 0.1, rng(60 + i)), [Math.sin(a) * 0.2, 0.92, Math.cos(a) * 0.16 - 0.04], 0.02, kelp,
      q => -0.2 * (0.92 - q[1]), body, rotY(a));
  }
  for (let i = 0; i < 9; i++) {
    const a = r() * 3 - 1.5, y = 0.74 + r() * 0.2, c = Math.cos(a), n = Math.sin(a);
    s.lathe([n * 0.18, y, -c * 0.2 - 0.06], 0.04, [0.032, 0.016], ash, { ax: [[c, 0, n], [n, 0.35, -c], [0, 1, 0]] });
  }
  s.tube([[-0.14, 0.94, -0.08], [-0.22, 1.08, -0.12], [-0.2, 1.18, -0.08]], 0.034, 0.01, coral);
  s.tube([[-0.21, 1.04, -0.11], [-0.3, 1.11, -0.08]], 0.024, 0.006, coral);
  s.tube([[-0.1, 0.96, -0.12], [-0.07, 1.08, -0.2]], 0.026, 0.006, coral);
  // long webbed arms speckled with light
  both(k => {
    s.tube([[k * 0.2, 0.86, -0.02], [k * 0.31, 0.66, -0.04], [k * 0.33, 0.5, 0.12]], 0.06, 0.042, skin, body);
    s.ball([k * 0.34, 0.47, 0.14], [0.05, 0.05, 0.045], drown, body);
    for (let i = -1; i <= 1; i++)
      s.tube([[k * 0.34, 0.46, 0.16], [k * (0.34 + i * 0.03), 0.39, 0.2], [k * (0.35 + i * 0.035), 0.34, 0.19]], 0.012, 0.003, ash);
  });
  // rusted anchor in the right hand
  s.tube([[0.35, 0.56, 0.15], [0.37, 0.1, 0.17]], 0.026, 0.026, rust);
  s.torus([0.35, 0.6, 0.15], 0.035, 0.012, rust, { ax: [[0, 1, 0], [1, 0, 0], [0, 0, 1]] });
  s.tube([[0.37, 0.14, 0.03], [0.37, 0.07, 0.1], [0.37, 0.07, 0.24], [0.37, 0.14, 0.31]], 0.022, 0.012, rust);
  s.tube([[0.31, 0.5, 0.17], [0.43, 0.5, 0.17]], 0.018, 0.018, rust);
});

// ---------------------------------------------------------------- king: the Hollow King, crowned and haloed, greatsword aflame
bake('king', 0.032, s => {
  const body = s.grp(0.05), aura = dim(gilt, 0.3);
  both(k => {
    s.tube([[k * 0.1, 0.56, 0], [k * 0.12, 0.3, 0.03], [k * 0.12, 0.08, 0]], 0.075, 0.055, darkIron, body);
    gem(s, [k * 0.12, 0.04, 0.05], [0.06, 0.045, 0.12], obsidian, {}, D12);
  });
  // long robe under the armor
  cut(s, s.lathe([0, 0.08, -0.01], 0.56, t => 0.25 - 0.1 * t, crimson, { hold: true }), s.box([0, 0.25, 0.3], [0.06, 0.3, 0.2], crimson, { hold: true }));
  both(k => dome(s, [k * 0.13, 0.52, 0.06], [0.13, 0.12, 0.16], obsidian, { ax: rotZ(k * 0.35) }));
  s.ball([0, 0.68, 0.02], [0.16, 0.13, 0.13], obsidian, body);
  keel(s, [0, 0.88, 0.02], [0.23, 0.2, 0.17], paint(obsidian, magma, (x, y, z) => z > 0.1 && crack(0.045, 0.006)(x, y, z) && Math.hypot(x, (y - 0.86) * 0.8) < 0.08));
  s.torus([0, 0.64, 0.02], 0.155, 0.016, darkIron);
  s.box([0, 0.64, 0.17], [0.03, 0.026, 0.012], regal, { rd: 0.006 });
  // cape and pale fur mantle
  cape(s, [0, 1.06, -0.12], 0.44, 1.1, 0.92, 9, 0.12, crimson, 4, 1.3, 0.42);
  s.torus([0, 1.04, 0.0], 0.15, 0.065, fur, { bump: [0.022, 24] });
  both(k => {
    gem(s, [k * 0.25, 0.99, 0.0], [0.15, 0.09, 0.15], obsidian, { ax: rotZ(-k * 0.4) });
    dome(s, [k * 0.3, 0.91, 0.0], [0.13, 0.08, 0.14], iron, { ax: rotZ(-k * 0.6) });
    spike(s, [k * 0.27, 1.05, -0.02], [k * 0.37, 1.2, -0.06], 0.035, obsidian);
  });
  // head: hollow helm with ember eyes, tall crown, halo
  hollowed(s, [[0, 1.14, 0.04], [0.085, 0.1, 0.09]], [[0, 1.12, 0.14], [0.06, 0.07, 0.06]], obsidian);
  eyes(s, 1.13, 0.1, 0.026, [0.018, 0.013, 0.012], hot);
  s.torus([0, 1.22, 0.04], 0.095, 0.022, regal);
  for (let i = 0; i < 7; i++) {
    const a = i * Math.PI * 2 / 7 + Math.PI / 2, x = Math.cos(a) * 0.095, z = 0.04 + Math.sin(a) * 0.095;
    spike(s, [x, 1.22, z], [x * 1.3, 1.37 + (i === 0 ? 0.06 : 0), 0.04 + (z - 0.04) * 1.3], 0.026, regal, { res: 0.018 });
  }
  s.ball([0, 1.25, 0.14], 0.018, hot, { res: 0.014 });
  s.torus([0, 1.14, -0.2], 0.25, 0.014, aura, { ax: [[1, 0, 0], [0, 0, 1], [0, -1, 0]], res: 0.02 });
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4, c = Math.cos(a), d = Math.sin(a), l = i % 2 ? 0.29 : 0.34;
    spike(s, [c * 0.25, 1.14 + d * 0.25, -0.2], [c * l, 1.14 + d * l, -0.2], 0.016, aura, { res: 0.02 });
  }
  // arms
  both(k => s.tube([[k * 0.25, 0.94, 0], [k * 0.32, 0.76, 0.02], [k * 0.33, 0.64, 0.14]], 0.06, 0.048, darkIron, body));
  s.ball([-0.33, 0.63, 0.15], 0.045, obsidian);
  // greatsword held upright, its fuller a seam of fire
  s.ball([0.33, 0.63, 0.16], 0.045, obsidian);
  s.tube([[0.33, 0.55, 0.17], [0.34, 0.72, 0.18]], 0.02, 0.02, crimson);
  s.tube([[0.24, 0.73, 0.18], [0.44, 0.73, 0.18]], 0.026, 0.016, regal);
  s.extrude([[[-0.065, 0], [0.065, 0], [0.055, 0.62], [0, 0.74], [-0.055, 0.62]]], [0.34, 0.74, 0.18], 0.03,
    paint(iron, magma, (x, y, z) => Math.abs(z - 0.18) < 0.016 && y > 0.78 && y < 1.36), { rd: 0.008, ax: [[0, 0, 1], [0, 1, 0], [1, 0, 0]] });
  s.ball([0.33, 0.53, 0.17], 0.025, regal);
});

// ---------------------------------------------------------------- wisp: spectral luna moth, velvet wings ringed and eyed with soul-light
bake('wisp', 0.026, s => {
  const body = s.grp(0.03), pale = { ...fur, bump: [0.014, 34] };
  const frame = (u, w0 = [0, 0, 1]) => {
    const n = v => { const l = Math.hypot(...v); return v.map(x => x / l); }, x = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
    const U = n(u), W = n(x(U, w0)); return [U, x(W, U), W];
  };
  s.ball([0, 0.55, 0.02], [0.075, 0.08, 0.09], pale, body);
  s.ball([0, 0.58, 0.12], 0.05, pale, body);
  s.tube([[0, 0.52, -0.06], [0, 0.45, -0.14], [0, 0.36, -0.19]], 0.066, 0.02, paint(veil, halo, (x, y) => (y * 30) % 1 < 0.5), body);
  eyes(s, 0.6, 0.155, 0.033, 0.022, dim(ghost, 0.6));
  both(k => {
    s.puff([[[0, 0], [0.06, 0.03], [0.17, 0.012], [0.19, 0], [0.17, -0.012], [0.06, -0.03]]], [k * 0.025, 0.62, 0.15], 0.014, fur, { ax: frame([k * 0.45, 0.8, 0.4], [0, 1, 0]), width: 0.01 });
    const wing = (loop, U, V, c, spot, sr) => {
      const W = [U[1] * V[2] - U[2] * V[1], U[2] * V[0] - U[0] * V[2], U[0] * V[1] - U[1] * V[0]];
      const uv = (x, y, z) => { const d = [x - c[0], y - c[1], z - c[2]]; return [d[0] * U[0] + d[1] * U[1] + d[2] * U[2], d[0] * V[0] + d[1] * V[1] + d[2] * V[2]]; };
      const mat = paint(veil, halo, (x, y, z) => {
        const [u, v] = uv(x, y, z), e = Math.hypot(u - spot[0], v - spot[1]);
        return e < sr * 0.45 ? lumen : Math.abs(e - sr) < 0.014 || sdPoly(loop, u, v) > -0.016;
      });
      s.puff([loop], c, 0.026, mat, { ax: [U, V, W], width: 0.02 });
    };
    const lift = (a, v) => [k * Math.cos(a), Math.sin(a), 0];
    wing([[0, 0.05], [0.18, 0.14], [0.4, 0.17], [0.55, 0.14], [0.5, 0.06], [0.42, -0.02], [0.3, -0.08], [0.12, -0.08], [0.02, -0.03]],
      lift(0.45), [0, 0, 1], [k * 0.04, 0.58, 0.03], [0.3, 0.05], 0.05);
    wing([[0, 0.0], [0.16, 0.02], [0.3, -0.04], [0.34, -0.14], [0.3, -0.24], [0.26, -0.36], [0.24, -0.54], [0.2, -0.38], [0.15, -0.27], [0.06, -0.16], [0.0, -0.06]],
      lift(0.25), [0, 0.5, 0.866], [k * 0.04, 0.53, -0.04], [0.2, -0.12], 0.04);
  });
  for (let i = -1; i <= 1; i += 2)
    s.tube([[i * 0.02, 0.34, -0.17], [i * 0.06, 0.2, -0.22], [i * 0.04, 0.06, -0.3]], 0.016, 0.003, dim(soul, 0.3));
});
};
