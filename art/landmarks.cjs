// Landmarks: portal gates, the astrolabe ring, ruins and arches, the banner standard, the player wall, the sentinel statue.
module.exports = ({ K, bake, material, metal, glow, TAU, upright, rotZ, slate, darkStone, road, moss, darkIron, bronze, gold, ghost, ember, crimson, dark }) => {
const statue = material(0x090d16, 0x121a26, 0x1d2836, 0x2b3a48, 0x3f525c, 0x5a6f74, 0x7f948f, 0xb2c1b3);
const patina = metal(0x070c12, 0x0e1820, 0x172630, 0x22363e, 0x30494d, 0x46625f, 0x678680);
const halo = glow(0x4a200c, 0x8a4614, 0xc47a24, 0xe8a83c, 0xfcd472);
const wax = material(0x2a2224, 0x55443e, 0x8c7663, 0xc4ad8e, 0xeee0c0);
const mossy = (m, k = 1) => ({ ...m, by: [{ a: 'up', from: 0.5, to: 1 + k, ramp: moss.r, edge: 1.5 }] });
const ashlar = { ...mossy(slate, 0.8), wear: { t: 0.22 } };
const course = { ...mossy(road, 0.8), wear: { t: 0.22 } };
const plinth = { ...mossy(darkStone, 0.6), wear: { t: 0.25 } };
const rnd = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const stone = (s, c, h, mat, o = {}) => s.box(c, h, mat, { rd: 0.03, bump: [0.008, 9], ...o });
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const sstep = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;
// Piecewise smooth curve through rows [x, ...values]; returns the values at x.
const curve = pts => x => {
  let i = 0;
  while (i < pts.length - 2 && x > pts[i + 1][0]) i++;
  const [x0, ...a] = pts[i], [x1, ...b] = pts[i + 1], u = sstep(x0, x1, x);
  return a.map((v, k) => lerp(v, b[k], u));
};
const ell = (a, rx, rz) => rx * rz / Math.hypot(rz * Math.cos(a), rx * Math.sin(a));
const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]];

// Fluted solid of revolution: radius r(t, angle) at height fraction t, centre drifting by off(t) = [dx, dz].
function drape(s, c, h, r, mat, o = {}) {
  const off = o.off || (() => [0, 0]);
  let rm = 0;
  for (let i = 0; i <= 12; i++) for (let k = 0; k < 24; k++) { const [dx, dz] = off(i / 12); rm = Math.max(rm, r(i / 12, k * TAU / 24) + Math.hypot(dx, dz)); }
  const ring = (t, res, f, scale = 1) => {
    const [dx, dz] = off(t);
    let per = 0;
    for (let k = 0; k < 48; k++) per += Math.abs(r(t, k * TAU / 48) - r(t, (k + 1) * TAU / 48)) + r(t, k * TAU / 48) * TAU / 48;
    const n = Math.max(6, Math.ceil(per * scale / res * 1.1));
    for (let k = 0; k < n; k++) { const a = k * TAU / n, rr = r(t, a) * scale; f(c[0] + dx + Math.cos(a) * rr, c[1] + t * h, c[2] + dz + Math.sin(a) * rr); }
  };
  return s.solid([c[0], c[1] + h / 2, c[2]], Math.hypot(rm, h / 2), (x, y, z) => {
    const t = clamp(y / h + 0.5, 0, 1), [dx, dz] = off(t), qx = x - dx, qz = z - dz,
      dr = (Math.hypot(qx, qz) - r(t, Math.atan2(qz, qx))) * 0.6, dy = Math.abs(y) - h / 2;
    return Math.min(Math.max(dr, dy), 0) + Math.hypot(Math.max(dr, 0), Math.max(dy, 0));
  }, (res, f) => {
    const rows = Math.ceil(h / res * 1.25);
    for (let j = 0; j <= rows; j++) ring(j / rows, res, (x, y, z) => f(x - c[0], y - c[1] - h / 2, z - c[2]));
    for (const t of [0, 1]) for (let q = 0.85; q > 0.05; q -= res / Math.max(0.05, r(t, 0))) ring(t, res, (x, y, z) => f(x - c[0], y - c[1] - h / 2, z - c[2]), q);
  }, mat, o);
}
// Chiselled cloth folds: flat faces meeting in sharp ridges and creases, uneven widths and depths.
const folds = (a, n, ph = 0) => {
  const x = n * a / TAU + ph + 0.18 * Math.sin(a * 3 + ph), k = Math.floor(x);
  return (Math.abs(x - k - 0.5) * 2 - 0.5) * (0.75 + 0.25 * Math.sin(k * 2.3 + ph));
};

// Pointed (ogive) arch outline: half-span w, rise h above the springline, legs down to -leg.
function ogive(w, h, leg, n = 10) {
  const c = (h * h - w * w) / (2 * w), R = w + c, a1 = Math.atan2(h, -c), pts = [[-w, -leg]];
  for (let i = 0; i <= n; i++) { const a = Math.PI + (a1 - Math.PI) * i / n; pts.push([c + R * Math.cos(a), R * Math.sin(a)]); }
  for (let i = n - 1; i >= 0; i--) { const [x, y] = pts[i + 1]; pts.push([-x, y]); }
  pts.push([w, -leg]);
  return pts;
}

// ============================================================================
// THE HOLLOW WARDEN: a hooded colossus enthroned under a gothic arch, greatsword planted ('reliquary' title, 'drake' map)
// ============================================================================
function sentinel(s, d, full) {
  s.wob = 0;
  const cloth = statue;
  const throne = { ...mossy(darkStone, 0.9), wear: { t: 0.3 } };
  const step = { ...mossy(slate, 0.7), wear: { t: 0.25 } };
  const inr = r => r * Math.cos(Math.PI / 8);
  const tier = (x, z) => { const q = Math.max(...[0, 1, 2, 3].map(k => Math.abs(x * Math.cos(k * Math.PI / 4) + z * Math.sin(k * Math.PI / 4)))); return q < inr(1.52) ? 0.4 : q < inr(1.76) ? 0.22 : 0.04; };

  // Stepped octagonal dais with an inlaid ward circle
  [[2.0, -0.18, 0.04], [1.76, 0.04, 0.22], [1.52, 0.22, 0.40]].forEach(([r, y0, y1]) =>
    s.extrude(K.poly2.ngon(8, r, Math.PI / 8), [0, (y0 + y1) / 2, 0], y1 - y0, step, { ax: flat, rd: 0.03, res: d * 1.6 }));
  s.torus([0, 0.4, 0], 1.3, 0.014, { ...ghost, v: 0.4 }, { res: d * 0.6 });

  // Throne: plinth, seat, armrests with finials, back panel, gothic arch frame with pinnacles
  stone(s, [0, 0.47, -0.4], [1.06, 0.07, 0.74], throne, { res: d * 1.2 });
  stone(s, [0, 0.78, -0.45], [0.84, 0.3, 0.52], throne, { res: d * 1.2 });
  for (const sx of [-1, 1]) {
    stone(s, [sx * 0.95, 0.86, -0.42], [0.12, 0.4, 0.58], throne, { res: d * 1.2 });
    stone(s, [sx * 0.95, 1.3, -0.38], [0.16, 0.05, 0.64], throne, { res: d });
    s.lathe([sx * 0.95, 1.35, 0.18], 0.3, t => 0.1 * (1 - t) ** 0.8 + 0.025 * Math.sin(t * Math.PI), throne, { res: d * 0.7 });
    stone(s, [sx * 0.99, 1.62, -0.97], [0.15, 1.16, 0.16], throne, { res: d * 1.2 });
    stone(s, [sx * 0.99, 2.82, -0.97], [0.19, 0.06, 0.2], throne, { res: d });
    s.lathe([sx * 0.99, 2.88, -0.97], 0.86, t => 0.14 * (1 - t) ** 1.3, throne, { res: d * 0.8 });
    s.ball([sx * 0.99, 3.76, -0.97], 0.045, { ...halo, v: 0.9 }, { res: d * 0.5 });
  }
  stone(s, [0, 1.7, -1.03], [0.84, 0.66, 0.07], throne, { res: d * 1.2 });
  s.extrude([ogive(1.0, 1.22, 0.05), ogive(0.8, 1.02, 0.06)], [0, 2.76, -0.97], 0.22, throne, { rd: 0.02, res: d });

  // Cloak: one bell of stone cloth from the hood to the dais, parted in front over the knees, deep folds flaring to the hem
  // Profile by height: half-width, front depth, back depth; then the front opening's half-angle and depth.
  const prof = curve([[0.4, 1.0, 1.1, 0.72], [0.55, 0.92, 1.02, 0.66], [0.9, 0.86, 0.98, 0.6], [1.3, 0.8, 0.92, 0.55], [1.7, 0.78, 0.84, 0.52],
    [2.05, 0.78, 0.64, 0.48], [2.24, 0.72, 0.46, 0.44], [2.38, 0.52, 0.34, 0.36], [2.52, 0.3, 0.24, 0.3]]);
  const opening = curve([[0.4, 0.42], [1.3, 0.6], [1.9, 0.62], [2.3, 0.42], [2.42, 0]]), depth = curve([[0.4, 0.14], [0.9, 0.2], [1.6, 0.46]]);
  const front = a => Math.abs(Math.atan2(Math.cos(a), Math.sin(a))), cloak = s.grp(0.1);
  drape(s, [0, 0.4, -0.25], 2.12, (t, a) => {
    const y = 0.4 + 2.12 * t, [w, f, bk] = prof(y), [gap] = opening(y);
    const recess = depth(y)[0] * sstep(gap + 0.06, gap - 0.04, front(a));
    return ell(a, w, Math.sin(a) > 0 ? f : bk) - recess + lerp(0.22, 0.03, sstep(0.45, 2.1, y)) * folds(a + 0.08 * y, 12, 0.5);
  }, cloth, { ...cloak, res: d });
  // Under the cloak: dark patinated cuirass with a keel, cloak clasp, knees, bell sleeves over ringed vambraces, gauntlets on the grip
  s.ball([0, 1.72, -0.22], [0.48, 0.6, 0.34], cloth, { res: d });
  drape(s, [0, 1.6, -0.18], 0.84, (t, a) => {
    const w = t < 0.8 ? lerp(0.36, 0.45, sstep(0, 0.8, t)) : lerp(0.45, 0.2, sstep(0.8, 1, t));
    return ell(a, w, w * 0.78) + 0.05 * sstep(0.35, 0, front(a));
  }, patina, { res: d * 0.7 });
  s.tube([[-0.3, 2.25, 0.18], [0, 2.22, 0.27], [0.3, 2.25, 0.18]], 0.013, 0.013, bronze, { res: d * 0.35 });
  for (const sx of [-1, 1]) s.lathe([sx * 0.31, 2.25, 0.15], 0.05, 0.045, bronze, { ax: [[1, 0, 0], [0, 0, 1], [0, -1, 0]], res: d * 0.4 });
  for (const sx of [-1, 1]) {
    const arm = s.grp(0.06), el = [sx * 0.74, 1.66, 0.04];
    s.ball([sx * 0.3, 1.26, 0.36], [0.26, 0.15, 0.42], cloth, { ...cloak, res: d });
    s.tube([[sx * 0.56, 2.2, -0.15], el, [sx * 0.5, 1.76, 0.46]], t => 0.15 + 0.07 * t * t, 0, cloth, { ...arm, res: d });
    s.ball([sx * 0.48, 1.765, 0.5], [0.17, 0.17, 0.07], dark, { neg: true, ax: [[0.6, 0, sx * -0.8], [0, 1, 0], [sx * 0.8, 0, 0.6]], res: d * 0.6 });
    s.tube([[sx * 0.56, 1.74, 0.36], [sx * 0.21, 1.87, 0.95]], 0.11, 0.095, patina, { res: d * 0.7 });
    const fa = [sx * -0.35, 0.13, 0.59], V = fa.map(v => v / Math.hypot(...fa)), U = [V[2], 0, -V[0]].map(v => v / Math.hypot(V[2], V[0]));
    for (const u of [0.45, 0.86]) s.torus([sx * 0.56 + fa[0] * u, 1.74 + fa[1] * u, 0.36 + fa[2] * u], 0.115, 0.022, patina, { ax: [U, V, [U[1] * V[2] - U[2] * V[1], U[2] * V[0] - U[0] * V[2], U[0] * V[1] - U[1] * V[0]]], res: d * 0.5 });
    s.box([sx * 0.09, 1.88, 1.15], [0.085, 0.1, 0.1], patina, { rd: 0.05, res: d * 0.6 });
  }

  // Greatsword planted before the throne: blade, glowing fuller, guard, pommel
  s.extrude([[[0, 0.3], [0.12, 0.56], [0.12, 1.62], [-0.12, 1.62], [-0.12, 0.56]]], [0, 0, 1.15], 0.06, darkIron, { rd: 0.012, res: d * 0.55 });
  s.tube([[0, 0.62, 1.185], [0, 1.56, 1.185]], 0.017, 0.017, { ...ghost, v: 0.75 }, { res: d * 0.4 });
  s.tube([[-0.4, 1.58, 1.15], [0, 1.65, 1.15], [0.4, 1.58, 1.15]], t => 0.05 - 0.02 * Math.abs(2 * t - 1), 0, darkIron, { res: d * 0.5 });
  s.tube([[0, 1.65, 1.15], [0, 2.04, 1.15]], 0.035, 0.035, darkIron, { res: d * 0.5 });
  s.ball([0, 2.08, 1.15], [0.06, 0.065, 0.05], { ...gold, v: 0.55 }, { res: d * 0.4 });
  for (const sx of [-1, 1]) s.ball([sx * 0.42, 1.58, 1.15], 0.04, { ...gold, v: 0.55 }, { res: d * 0.4 });

  // Cowl: pointed hood, a deep void under a bronze-rimmed gothic opening, chin fold, two cold eyes
  const hood = s.grp(0.09), H = [0.33, 0.41, 0.39], hy = 2.76, hz = -0.13;
  s.ball([0, hy, hz], H, cloth, { ...hood, res: d * 0.8 });
  s.tube([[0, hy + 0.2, hz - 0.09], [0, hy + 0.46, hz - 0.22], [0, hy + 0.66, hz - 0.4]], 0.25, 0.02, cloth, { ...hood, res: d * 0.8 });
  s.ball([0, 2.44, -0.28], [0.42, 0.24, 0.34], cloth, { ...hood, res: d * 0.8 });
  s.extrude([ogive(0.2, 0.3, 0.24, 8)], [0, hy - 0.01, 0.34], 0.72, dark, { neg: true, res: d * 0.6 });
  s.ball([0, hy - 0.12, -0.04], [0.19, 0.16, 0.12], dark, { res: d * 0.6 });
  s.tube([[-0.24, 2.53, 0.08], [0, 2.47, 0.2], [0.24, 2.53, 0.08]], 0.075, 0.075, cloth, { ...hood, res: d * 0.7 });
  const rim = ogive(0.245, 0.35, 0.27, 10).slice(0, -1).map(([x, y]) => [x, hy - 0.01 + y, hz - 0.02 + H[2] * Math.sqrt(Math.max(0.05, 1 - (x / H[0]) ** 2 - (y / H[1]) ** 2))]);
  s.tube(rim, 0.045, 0.045, bronze, { res: d * 0.5 });
  for (const sx of [-1, 1]) s.ball([sx * 0.07, hy + 0.03, 0.01], [0.042, 0.016, 0.02], ghost, { ax: rotZ(sx * 0.22), res: d * 0.3, whole: true });

  // Halo: gilt ring with tapered rays on an iron ring, hung inside the arch behind the head
  const hc = [0, 2.86, -0.7];
  s.torus(hc, 0.62, 0.03, { ...halo, v: 0.62 }, { ax: upright, res: d * 0.5 });
  s.torus(hc, 0.53, 0.016, darkIron, { ax: upright, res: d * 0.5 });
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12 + TAU / 24, l = i % 2 ? 0.84 : 1.0, c = Math.cos(a), sn = Math.sin(a);
    s.tube([[hc[0] + c * 0.62, hc[1] + sn * 0.62, hc[2] - 0.01], [hc[0] + c * l, hc[1] + sn * l, hc[2] - 0.01]], i % 2 ? 0.022 : 0.03, 0.006, { ...halo, v: 0.62 }, { res: d * 0.45 });
  }

  // Votive candles in melted clusters on the front steps, their warmth baked into the stone
  const lights = [], R = rnd(3);
  if (full) for (const [cx, cz, n] of [[-1.0, 0.95, 6], [1.18, 0.86, 5], [-0.6, 1.7, 3], [0.68, 1.64, 4]]) {
    const base = tier(cx, cz);
    s.ball([cx, base, cz], [0.13, 0.012, 0.11], { ...wax, b: 0.2 }, { res: d * 0.5 });
    for (let i = 0; i < n; i++) {
      const a = i * 2.4 + R(), rr = i ? 0.06 + 0.1 * R() : 0, x = cx + Math.cos(a) * rr, z = cz + Math.sin(a) * rr, h = i ? 0.06 + 0.22 * R() : 0.34, r = 0.018 + 0.012 * R();
      s.tube([[x, base, z], [x, base + h, z]], r * 1.15, r, { ...wax, b: 0.5 }, { res: d * 0.4 });
      s.ball([x, base + h + 0.045, z], [0.02, 0.048, 0.02], ember, { res: d * 0.3, whole: true });
    }
    lights.push({ p: [cx, base + 0.3, cz], r: 0.6, s: 1.4 });
  }
  s.lights = lights;
}
const drama = { amb: 0.08, sky: 0.2, sunK: 0.95, aoK: 2.2, smooth: 2.6 };
bake('drake', 0.08, s => sentinel(s, 0.075, false), drama);
bake('reliquary', 0.045, s => sentinel(s, 0.045, true), drama);

// ============================================================================
// GOTHIC RUINS: clustered piers, voussoir arches, moss; the portal gate, astrolabe, banner standard and the player wall
// ============================================================================

// Clustered pier: stepped base, coursed shaft with an engaged colonnette front and back, capital. Returns the capital top.
function pier(s, x, z, h, w, R, broken = 0) {
  stone(s, [x, 0.08, z], [w + 0.08, 0.1, w + 0.08], plinth);
  stone(s, [x, 0.22, z], [w + 0.04, 0.04, w + 0.04], ashlar);
  const n = Math.max(1, Math.round((h - 0.26) / 0.32)), ch = (h - 0.26) / n;
  for (let j = 0; j < n; j++) {
    const top = j === n - 1 && broken, jit = (R() - 0.5) * 0.03;
    stone(s, [x + jit, 0.26 + ch * (j + 0.5), z], [w - (top ? 0.03 : 0), ch / 2 - 0.016, w], j % 2 ? course : ashlar, top ? { ax: rotZ(broken * (R() - 0.5)) } : {});
  }
  for (const sz of [-1, 1]) s.tube([[x, 0.26, z + sz * w], [x, h - (broken ? 0.2 : 0), z + sz * w]], w * 0.42, w * 0.42, ashlar, { res: s.res * 0.8 });
  if (broken) return h;
  stone(s, [x, h + 0.04, z], [w + 0.06, 0.045, w + 0.06], plinth);
  stone(s, [x, h + 0.11, z], [w + 0.1, 0.03, w + 0.1], ashlar);
  return h + 0.14;
}
// Pointed arch of voussoirs springing at (cx, cy): inner half-span w, inner rise h, ring thickness t; keep(i) drops stones for ruins.
function voussoirs(s, cx, cy, z, w, h, t, depth, n, R, keep = () => true, keyMat = plinth) {
  const c = (h * h - w * w) / (2 * w), r0 = w + c, r1 = r0 + t, a1 = Math.atan2(h, -c), gap = s.res * 0.7;
  for (const sx of [-1, 1]) for (let i = 0; i < n; i++) {
    if (!keep(i, sx)) continue;
    const u0 = Math.PI + (a1 - Math.PI) * i / n, u1 = Math.PI + (a1 - Math.PI) * (i + 1) / n - (i === n - 1 ? 0 : gap / r0);
    const pt = (r, u) => [sx * -(c + r * Math.cos(u)), r * Math.sin(u)];
    const loop = [pt(r0, u0), pt(r1, u0), pt(r1, u1), pt(r0, u1)];
    s.extrude([sx > 0 ? loop : loop.reverse()], [cx, cy, z], depth, i % 2 ? course : ashlar, { rd: 0.02 });
  }
  const top = Math.sqrt(r1 * r1 - c * c);
  if (keep(n, 0)) s.extrude([[[-0.09, h - 0.06], [0.09, h - 0.06], [0.12, top + 0.08], [-0.12, top + 0.08]]], [cx, cy, z], depth + 0.06, keyMat, { rd: 0.012 });
  return top;
}
const pinnacle = (s, x, y, z, h, w, mat = ashlar) => {
  stone(s, [x, y + 0.05, z], [w, 0.05, w], plinth);
  s.lathe([x, y + 0.1, z], h, t => w * 0.9 * (1 - t) ** 1.2, mat, { res: s.res * 0.7 });
  for (let i = 1; i < 4; i++) s.ball([x, y + 0.1 + h * i / 4.4, z + w * (1 - i / 4.4) * 0.9], 0.03, mat, { res: s.res * 0.6 });
};
const vine = (s, pts, r = 0.035) => s.tube(pts, r, r * 0.4, moss, { res: s.res * 0.7, bump: [0.012, 22] });

bake('pillar', 0.05, s => {
  const R = rnd(11), top = pier(s, 0, 0, 2.1, 0.2, R, 0.7);
  s.box([0.03, top - 0.02, 0.0], [0.2, 0.09, 0.2], ashlar, { ax: rotZ(0.32), rd: 0.015 });
  s.ball([0.02, top + 0.06, 0.02], [0.24, 0.08, 0.22], moss, { bump: [0.03, 14], res: 0.04 });
  vine(s, [[0.12, top, 0.2], [0.18, top - 0.4, 0.23], [0.06, top - 0.9, 0.24], [0.14, top - 1.3, 0.23]]);
  vine(s, [[-0.2, top - 0.1, 0.1], [-0.24, top - 0.5, 0.04], [-0.23, top - 0.75, -0.06]], 0.03);
  stone(s, [0.42, 0.06, 0.24], [0.13, 0.08, 0.11], ashlar, { ax: rotZ(0.2) });
});

bake('ruin', 0.05, s => {
  const R = rnd(23), h = 1.5, w = 0.62;
  pier(s, -w - 0.14, 0, h, 0.14, R);
  pier(s, w + 0.14, 0, h * 0.62, 0.14, R, 0.8);
  voussoirs(s, 0, h + 0.14, 0, w, w * 1.15, 0.22, 0.3, 6, R, (i, sx) => sx < 0 && i < 5);
  for (const [x, z, a] of [[0.35, 0.42, 0.5], [0.6, -0.36, -0.3], [0.1, 0.3, 1.2]]) stone(s, [x, 0.08, z], [0.13, 0.08, 0.1], R() < 0.5 ? course : ashlar, { ax: rotZ(a * 0.3) });
  s.ball([-0.7, h + 0.62, 0.05], [0.2, 0.08, 0.18], moss, { bump: [0.03, 14], res: 0.04 });
  vine(s, [[-0.62, h + 0.5, 0.16], [-0.6, h, 0.2], [-0.66, h - 0.6, 0.18]]);
});

function abbeyArch(s, R, glyph) {
  const w = 1.05, h = 2.3, z = -0.15;
  for (const sx of [-1, 1]) {
    pier(s, sx * (w + 0.22), z, h, 0.22, R);
    pinnacle(s, sx * (w + 0.22), h + 0.14, z, 1.0, 0.16);
  }
  const top = voussoirs(s, 0, h + 0.14, z, w, w * 1.42, 0.3, 0.4, 9, R);
  s.lathe([0, h + 0.14 + top + 0.08, z], 0.36, t => 0.1 * (1 - t), ashlar, { res: s.res * 0.7 });
  if (glyph) s.torus([0, h + 0.14 + w * 1.42 + 0.12, z + 0.24], 0.06, 0.014, { ...ghost, v: 0.6 }, { ax: upright, res: 0.02 });
  vine(s, [[-w - 0.1, h + 0.5, z + 0.24], [-w + 0.05, h + 0.1, z + 0.26], [-w - 0.02, h - 0.5, z + 0.25], [-w + 0.04, h - 1.1, z + 0.24]]);
  vine(s, [[w + 0.3, h + 0.9, z + 0.2], [w + 0.4, h + 0.4, z + 0.25], [w + 0.34, h - 0.2, z + 0.25]], 0.03);
  s.ball([-w - 0.2, h + 0.24, z], [0.3, 0.08, 0.28], moss, { bump: [0.03, 14], res: 0.04 });
}
bake('abbey', 0.077, s => abbeyArch(s, rnd(5), true));

// Portal gate: a pointed frame set behind the portal plane (the iris and astrolabe spin at z = 0 around y = 1)
bake('gate', 0.062, s => {
  const R = rnd(7), z = -0.32, w = 0.62;
  stone(s, [0, 0.05, -0.05], [0.98, 0.07, 0.52], plinth);
  stone(s, [0, 0.13, -0.12], [0.86, 0.03, 0.42], ashlar);
  for (const sx of [-1, 1]) {
    pier(s, sx * (w + 0.13), z, 1.05, 0.13, R);
    pinnacle(s, sx * (w + 0.13), 1.19, z, 0.62, 0.12);
    s.ball([sx * (w + 0.13), 1.24, z + 0.17], 0.035, { ...ghost, v: 0.7 }, { res: 0.02 });
  }
  voussoirs(s, 0, 1.19, z, w, 0.95, 0.2, 0.28, 5, R, () => true, { ...plinth, b: 0.05 });
  s.torus([0, 1.19 + 1.01, z + 0.17], 0.05, 0.012, { ...ghost, v: 0.7 }, { ax: upright, res: 0.02 });
  vine(s, [[-w - 0.2, 1.5, z + 0.15], [-w - 0.24, 1.1, z + 0.17], [-w - 0.18, 0.7, z + 0.16]], 0.03);
});

bake('astrolabe', 0.03, s => {
  const ring = (r, t, m, zz = 0) => s.torus([0, 0, zz], r, t, m, { ax: upright });
  ring(0.86, 0.045, darkIron);
  ring(0.9, 0.016, bronze, 0.02);
  ring(0.8, 0.016, bronze, 0.02);
  ring(0.64, 0.026, darkIron);
  ring(0.68, 0.01, { ...halo, v: 0.5 }, 0.03);
  for (let i = 0; i < 48; i++) {
    const a = i * TAU / 48, l = i % 4 ? 0.74 : 0.7;
    s.tube([[Math.cos(a) * l, Math.sin(a) * l, 0.01], [Math.cos(a) * 0.78, Math.sin(a) * 0.78, 0.01]], 0.008, 0.008, bronze, { res: 0.02 });
  }
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8, c = Math.cos(a), sn = Math.sin(a), major = i % 2 === 0, l = major ? 1.02 : 0.96;
    const blade = [[c * 0.86 - sn * 0.06, sn * 0.86 + c * 0.06], [c * l, sn * l], [c * 0.86 + sn * 0.06, sn * 0.86 - c * 0.06], [c * 0.8, sn * 0.8]];
    s.extrude([blade], [0, 0, 0], 0.05, major ? bronze : darkIron, { res: 0.025 });
    if (major) s.ball([c * 0.86, sn * 0.86, 0.04], 0.03, { ...ghost, v: 0.7 }, { res: 0.018 });
  }
});

// Thin cloth: an outline extruded th thick, bent along z by f(x, y).
const sheet = (s, loop, f, th, mat, o) => s.warp(s.extrude([loop], [0, 0, 0], th, mat, { hold: true }),
  { map: { fwd: ([x, y, z]) => [x, y, z + f(x, y)], inv: ([x, y, z]) => [x, y, z - f(x, y)], lip: 1.3 } }, o);

bake('standard', 0.04, s => {
  const R = rnd(31);
  stone(s, [0, 0.08, 0], [0.3, 0.1, 0.3], plinth);
  stone(s, [0, 0.25, 0], [0.22, 0.08, 0.22], ashlar);
  s.lathe([0, 0.33, 0], 0.16, [0.16, 0.08], plinth, { res: 0.03 });
  s.tube([[0, 0.45, 0], [0, 3.1, 0]], 0.045, 0.035, darkIron, { res: 0.03 });
  s.tube([[-0.5, 2.86, 0], [0.5, 2.86, 0]], 0.03, 0.03, darkIron, { res: 0.03 });
  for (const sx of [-1, 1]) s.lathe([sx * 0.53, 2.82, 0], 0.08, t => 0.035 * Math.sin(t * Math.PI) + 0.01, bronze, { ax: [[0, 1, 0], [sx, 0, 0], [0, 0, 1]], res: 0.02 });
  s.lathe([0, 3.08, 0], 0.3, t => 0.07 * Math.sin(Math.min(1, t * 3) * Math.PI / 2) * (1 - t) ** 0.8, darkIron, { res: 0.02 });
  s.ball([0, 3.1, 0], 0.045, { ...halo, v: 0.6 }, { res: 0.016 });
  const wave = (x, y) => 0.06 * Math.sin(x * 5.5 + 0.6) * (0.5 + 0.5 * (2.8 - y)) + 0.05;
  const hem = [];
  for (let i = 0; i <= 10; i++) { const x = 0.44 - i * 0.088; hem.push([x, 1.18 + (i % 2 ? 0.16 : 0) + Math.abs(x) * 0.25 + (R() - 0.5) * 0.06]); }
  sheet(s, [[-0.44, 2.82], [0.44, 2.82], ...hem], wave, 0.036, crimson, { res: 0.035 });
  sheet(s, [[-0.46, 2.84], [0.46, 2.84], [0.46, 2.72], [-0.46, 2.72]], (x, y) => wave(x, y) + 0.012, 0.04, bronze, { res: 0.03 });
  const ec = [0, 2.2];
  for (let i = 0; i < 24; i++) {
    const a = i * TAU / 24, x = ec[0] + Math.cos(a) * 0.17, y = ec[1] + Math.sin(a) * 0.17;
    s.ball([x, y, wave(x, y) + 0.03], 0.022, { ...halo, v: 0.55 }, { res: 0.016 });
  }
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8 + TAU / 16, l = i % 2 ? 0.27 : 0.32;
    s.tube([0.2, l].map(r => [ec[0] + Math.cos(a) * r, ec[1] + Math.sin(a) * r, wave(ec[0] + Math.cos(a) * r, ec[1] + Math.sin(a) * r) + 0.03]), 0.018, 0.008, { ...halo, v: 0.55 }, { res: 0.016 });
  }
  s.ball([ec[0], ec[1], wave(...ec) + 0.03], 0.06, { ...halo, v: 0.55 }, { res: 0.016 });
});

// Player wall: ashlar courses across a 1-tile road (x), coping and merlons on top, moss at the foot
bake('wall', 0.042, s => {
  const R = rnd(41);
  for (let i = 0; i < 3; i++) {
    const n = i % 2 ? 4 : 3, bw = 1 / n;
    for (let j = 0; j < n; j++)
      stone(s, [-0.5 + bw * (j + 0.5) + (R() - 0.5) * 0.02, 0.09 + 0.17 * i, (R() - 0.5) * 0.02], [bw / 2 - 0.014, 0.078, 0.2 - i * 0.012], (i + j) % 2 ? course : ashlar);
  }
  stone(s, [0, 0.555, 0], [0.52, 0.04, 0.22], plinth);
  for (const x of [-0.36, 0, 0.36]) stone(s, [x, 0.66, 0], [0.11, 0.07, 0.17], ashlar);
  s.ball([-0.32, 0.03, 0.22], [0.18, 0.06, 0.1], moss, { bump: [0.02, 18], res: 0.035 });
  s.ball([0.38, 0.6, 0.1], [0.12, 0.04, 0.12], moss, { bump: [0.02, 18], res: 0.035 });
});
};
