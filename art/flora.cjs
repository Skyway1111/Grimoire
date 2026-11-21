// Drowned Vale flora: trees, undergrowth, fungi, stones and wayside props.
module.exports = ({ finish, bake, material, glow, TAU, upright, rotX, rotY, rotZ, mul3, slate, moss, darkIron, bronze, gold, ghost, moon, ember, bone, blue }) => {
const teal   = finish('leaf', material(0x050d1c, 0x081f2a, 0x0d3439, 0x164e4a, 0x256c5e, 0x419074, 0x78bf98));
const fir    = finish('leaf', material(0x040b16, 0x071c1e, 0x0c302b, 0x14483a, 0x21644a, 0x3c885e, 0x72b47e));
const spruce = finish('leaf', material(0x040a1a, 0x07192a, 0x0c2c40, 0x144457, 0x21606e, 0x3d878c, 0x74b9b4));
const violet = finish('leaf', material(0x0a0918, 0x14122a, 0x211e40, 0x332e5a, 0x4c4478, 0x7166a0, 0xa697c8));
const rust   = finish('leaf', material(0x10060e, 0x220a14, 0x3a111a, 0x581a1e, 0x7e2c22, 0xaa5030, 0xd68c54));
const wood   = material(0x0b0a16, 0x171420, 0x28202c, 0x3e3238, 0x5c4b4a, 0x857062);
const birch  = material(0x0e0e1e, 0x1b1c34, 0x2e304e, 0x494c70, 0x727698, 0xa6aac6);
const herb   = finish('leaf', material(0x040b14, 0x081c1b, 0x0f3027, 0x1a4835, 0x2b6644, 0x4a8856, 0x80b474));
const rose   = finish('cloth', material(0x1c0b20, 0x381432, 0x5a2248, 0x823860, 0xac5c7c, 0xd896a4));
const butter = finish('cloth', material(0x241a0e, 0x463418, 0x6e5426, 0x9a7c3c, 0xc4a862, 0xe8d69c));
const pearl  = finish('cloth', material(0x141e38, 0x2c4266, 0x54769c, 0x8cb0c8, 0xc8e0e8, 0xf4fffa));
const cap    = finish('wax', material(0x16080f, 0x2a0c18, 0x431523, 0x5e2130, 0x7c3640, 0xa05a5a));
const ochre  = finish('wax', material(0x18110e, 0x2f2116, 0x4a3520, 0x6a4f2e, 0x8e7046, 0xb49a70));
const stem   = finish('wax', material(0x1a1a2c, 0x3a3a50, 0x666878, 0x9a9c9e, 0xcccabc, 0xf2eede));
const granite = material(0x0b0a1a, 0x16172e, 0x262a46, 0x3e4864, 0x627086, 0x94a4b0);
const spore  = glow(0x5a2a7a, 0xa050c0, 0xe09af0, 0xffe0ff);

const norm = v => { const l = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / l, v[1] / l, v[2] / l]; };
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
const SUN = norm([-0.5, 0.8, 0.45]), GROUND = -0.08;
const WIND = { k: 11, ph: 0, sp: 1.3, rg: 0.04 };
const soft = m => ({ ...m, fl: WIND });

let S, B, R;
const flora = (name, res, build, opts) => bake(name, res, (s, b) => { S = s; B = b; R = b.R; build(); }, opts);

// One flat leaf or petal: centre p, facing n, long axis e, half-length l, half-width w; tone 0..1 picks the ramp stop.
function leaf(mat, tone, p, n, e, l, w, sway = WIND, thick = Math.min(l, w) * 0.4) {
  n = norm(n);
  const d = dot(e, n);
  e = [e[0] - n[0] * d, e[1] - n[1] * d, e[2] - n[2] * d];
  if (Math.hypot(e[0], e[1], e[2]) < 1e-4) e = cross(n, Math.abs(n[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0]);
  const r = mat.r, k = Math.max(0, Math.min(r.length - 1, Math.floor(tone * r.length)));
  S.tap(r, tone * 0.6, ...n);
  B.dab(p[0], p[1], p[2], n, norm(e), l, w, thick, B.P[r[k]], 3, sway);
}

// A leaf mass: shingled leaves over a dark core, lit from above and sunward, loose leaves breaking the rim.
// o: l (leaf size), yaw (local +x), droop and tip (sag and lighten toward +x), band (tone offset), rim,
// comb (needles swept along +x instead of leaves fanning from the middle).
function clump(mat, c, r, o = {}) {
  const { l = 0.04, yaw = 0, droop = 0, tip = 0, band = 0, rim = 0.35, comb = false } = o;
  const [rx, ry, rz] = r, ca = Math.cos(yaw), sa = Math.sin(yaw), w = l * (comb ? 0.36 : 0.56);
  const turn = v => [v[0] * ca - v[2] * sa, v[1], v[0] * sa + v[2] * ca];
  const n = Math.round(0.62 * (rx * rz + ry * (rx + rz)) / (l * w));
  for (let i = 0; i < n; i++) {
    let d;
    do d = [R() * 2 - 1, R() * 2 - 1, R() * 2 - 1]; while (dot(d, d) > 1 || dot(d, d) < 0.05 || norm(d)[1] < -0.4);
    d = norm(d);
    const edge = Math.abs(d[1]) < 0.32 && R() < rim, shell = edge ? 1 + 0.16 * R() : 0.84 + 0.18 * R(), big = edge ? 1.2 : 0.85 + 0.35 * R();
    const x = d[0] * rx * shell, out = Math.max(0, x / rx);
    const p = add(c, turn([x, d[1] * ry * shell - droop * out * out, d[2] * rz * shell]));
    const nrm = turn(norm([d[0] * Math.sqrt(ry / rx), d[1] + (edge ? 0.15 : 0.4), d[2] * Math.sqrt(ry / rz)]));
    const a = (R() - 0.5) * 1.7, rad = norm([d[0], 0, d[2]]), side = [-rad[2], 0, rad[0]];
    const e = turn(comb ? [0.8, -0.3 - droop * out, d[2] * 1.5 + (R() - 0.5) * 0.4] : [rad[0] * Math.cos(a) + side[0] * Math.sin(a), -0.22 - droop * out, rad[2] * Math.cos(a) + side[2] * Math.sin(a)]);
    // Tone in broad steps: the lobe's top and sunward flank catch the light, its belly falls to indigo, never to black.
    const lit = dot(turn(d), SUN) * 0.5 + 0.5;
    const tone = 0.12 + 0.36 * (d[1] * 0.5 + 0.5) + 0.36 * lit * lit + tip * out * out + band + (R() - 0.5) * 0.07;
    leaf(mat, d[1] < -0.1 ? 0.1 + tone * 0.45 : tone, p, nrm, e, l * big, w * big);
  }
  S.ball(add(c, turn([0, -droop * 0.25, 0])), [rx * 0.72, ry * 0.64, rz * 0.72], { ...soft(mat), mod: () => -0.24 }, { ax: rotY(-yaw), res: Math.max(S.res * 1.6, 0.05 + rx * 0.12) });
}

// Small bright specks (blossom, fruit, frost) over the top of a mass.
function specks(mat, c, r, sprays, size, tone = 0.95) {
  for (let i = 0; i < sprays; i++) {
    const a0 = R() * TAU, u0 = Math.sqrt(R()) * 0.85;
    for (let j = 0, m = 4 + R() * 4; j < m; j++) {
      const x = Math.cos(a0) * u0 + (R() - 0.5) * 0.16, z = Math.sin(a0) * u0 + (R() - 0.5) * 0.16, h = Math.sqrt(Math.max(0.05, 1 - (x * x + z * z) * 0.9));
      leaf(mat, tone - j * 0.06, [c[0] + x * r[0], c[1] + h * r[1] * 1.08 + size * 0.6, c[2] + z * r[2]], [x, 1.3, z], [R() - 0.5, 0, R() - 0.5], size, size * 0.75);
    }
  }
}

// Bark in raised plates between furrows that wind up the trunk.
const bark = m => ({ ...m, mod: (x, y, z) => { const a = Math.atan2(z, x) * 7 / TAU + y * 0.7 + 0.15 * Math.sin(y * 9); return 0.22 * (Math.abs(a - Math.floor(a) - 0.5) * 2 - 0.55); } });

// Gnarled broadleaf: sinuous flared trunk, clawing roots, elbowed boughs each carrying a domed lobe of leaves, lobes
// filled between so the crown reads as one mass with a broken outline.
function broadleaf({ trunk, leaves, h, r, lean, nb, reach, l, flat = 0.56, droop = 0, shade = 0 }) {
  const ph = R() * TAU, G = { ...S.grp(r * 0.8), res: S.res }, W = bark(trunk);
  const tr = t => [lean[0] * h * t * t + r * 1.2 * Math.sin(t * 5.5 + ph) * t, GROUND + h * t, lean[1] * h * t * t + r * 1.2 * Math.cos(t * 4.3 + ph) * t];
  S.tube(B.path(12, tr), t => r * (1.1 - 0.62 * t + 0.9 * (1 - t) ** 6), 0, W, { bump: [r * 0.22, 1.5 / r], ...G });
  for (let k = 0; k < 6; k++) {
    const a = k / 6 * TAU + R() * 0.7, len = r * (2.8 + R() * 2.2), bend = (R() - 0.5) * 1.4;
    S.tube(B.path(5, t => [Math.cos(a + bend * t) * (r * 0.4 + len * t), GROUND + r * 2.4 * (1 - t) ** 1.6 + 0.02 * Math.sin(Math.PI * t), Math.sin(a + bend * t) * (r * 0.4 + len * t)]), r * 0.62, r * 0.12, W, G);
  }
  for (let k = 0; k < 3; k++)
    S.tube(B.path(9, u => { const t = u * 0.78, p = tr(t), a = ph + k * 2.1 + t * 5.5, w = r * (1.02 - 0.6 * t + 0.8 * (1 - t) ** 6); return [p[0] + Math.cos(a) * w, p[1], p[2] + Math.sin(a) * w]; }), r * 0.34, r * 0.14, W, G);
  for (const t of [0.28, 0.5]) {
    const a = R() * TAU, p = tr(t);
    S.ball([p[0] + Math.cos(a) * r * 0.75, p[1], p[2] + Math.sin(a) * r * 0.75], r * 0.42, W, G);
  }
  const top = tr(1), crown = add(top, [0, reach * 0.16, 0]), pads = [{ c: crown, r: [reach * 0.4, reach * 0.4 * flat * 1.2, reach * 0.4], yaw: 0, fill: true }];
  for (let k = 0; k < nb; k++) {
    const f = k / (nb - 1), a = k * 2.4 + ph + R() * 0.5, from = tr(0.44 + 0.46 * f), out = reach * (1 - 0.5 * f) * (0.84 + 0.3 * R());
    const dir = [Math.cos(a), 0, Math.sin(a)], side = [-dir[2] * (k % 2 ? 1 : -1), 0, dir[0] * (k % 2 ? 1 : -1)];
    const tip = [from[0] + dir[0] * out, GROUND + h * (0.78 + 0.26 * f) + (R() - 0.5) * 0.12, from[2] + dir[2] * out];
    const elbow = add(mix(from, tip, 0.5), [side[0] * out * 0.2, 0.1, side[2] * out * 0.2]);
    S.tube([from, add(mix(from, elbow, 0.5), [0, -0.05, 0]), elbow, tip], r * (0.5 - 0.18 * f), 0.028, W, G);
    const pr = reach * (0.38 + 0.1 * R()) * (1 - 0.2 * f);
    pads.push({ c: add(tip, [0, pr * flat * 0.4, 0]), r: [pr, pr * flat, pr * (0.86 + 0.25 * R())], yaw: a });
    // A lobe between the bough's pad and the crown closes the gap the eye would read as a stack of discs.
    const fill = add(mix(tip, crown, 0.45), [0, pr * flat * 0.15, 0]), fr = pr * 0.66;
    pads.push({ c: fill, r: [fr, fr * flat * 1.1, fr], yaw: a + 0.8, fill: true });
    for (let j = 0, m = f < 0.7 ? 2 : 1; j < m; j++) {
      const sr = pr * (0.66 + 0.14 * R()), sg = j ? -1 : 1;
      const c = add(mix(from, tip, 0.5 + 0.2 * j), [side[0] * sg * pr * 1.05, -0.06 - 0.1 * R(), side[2] * sg * pr * 1.05]);
      S.tube([elbow, add(c, [0, -sr * flat * 0.3, 0])], 0.03, 0.018, W, { res: S.res });
      pads.push({ c, r: [sr, sr * flat, sr], yaw: a + sg });
    }
  }
  const mid = pads.reduce((m, p) => add(m, p.c.map(v => v / pads.length)), [0, 0, 0]);
  for (const p of pads) clump(leaves, p.c, p.r, { l, yaw: p.yaw, droop: droop * p.r[0], band: shade + 0.1 * dot(norm(add(p.c, mid.map(v => -v))), SUN) + 0.16 * (p.c[1] - mid[1]) / h + (R() - 0.5) * 0.06 });
  return pads;
}

// A hanging thread ending in a glowing drop.
function drop(p, len, thread, light, size = 0.022) {
  S.tube([p, [p[0] + 0.015, p[1] - len, p[2]]], 0.007, 0.006, soft(thread), { res: 0.022 });
  S.ball([p[0] + 0.015, p[1] - len - size, p[2]], [size, size * 1.35, size], light, { res: 0.02 });
}

flora('alder', 0.045, () => {
  const pads = broadleaf({ trunk: wood, leaves: teal, h: 1.62, r: 0.105, lean: [0.14, -0.08], nb: 6, reach: 0.98, l: 0.048 });
  pads.forEach((p, i) => {
    specks(pearl, p.c, p.r, 2, 0.014);
    if (i === 4 || i === 13) drop(add(p.c, [p.r[0] * 0.5, -p.r[1] * 0.6, 0]), 0.16 + R() * 0.3, moss, moon);
  });
});

// Vesper: a weeping violet crown, its strands trailing from the outer lobes, a few of them ending in a ghost-light drop.
flora('vesper', 0.045, () => {
  const pads = broadleaf({ trunk: birch, leaves: violet, h: 1.78, r: 0.095, lean: [-0.13, 0.1], nb: 6, reach: 0.94, l: 0.048, flat: 0.62, droop: 0.22, shade: -0.1 });
  let hung = 0;
  pads.forEach(p => {
    specks(rose, p.c, p.r, 2, 0.014);
    if (p.fill) return;
    for (let j = 0; j < 3; j++) {
      const a = R() * TAU, len = 0.18 + R() * 0.3, x = p.c[0] + Math.cos(a) * p.r[0] * 0.85, z = p.c[2] + Math.sin(a) * p.r[2] * 0.85;
      // A strand swings out and down, its leaves stepping side to side so the edge reads ragged, not as a rod.
      for (let y = 0, k = 0; y < len; y += 0.036, k++) {
        const sway = (k % 2 ? 1 : -1) * 0.012, q = y / len;
        leaf(violet, 0.24 + 0.32 * q + (R() - 0.5) * 0.08, [x + Math.cos(a) * (y * 0.25 + sway) - Math.sin(a) * sway, p.c[1] - p.r[1] * 0.4 - y, z + Math.sin(a) * (y * 0.25 + sway) + Math.cos(a) * sway],
          [Math.cos(a), 0.3, Math.sin(a)], [Math.cos(a) * 0.3, -1, Math.sin(a) * 0.3], 0.036 * (1 - 0.45 * q), 0.024 * (1 - 0.5 * q));
        if (k % 3 === 2) leaf(rose, 0.5 + 0.3 * q, [x + Math.cos(a) * (y * 0.25 + 0.012), p.c[1] - p.r[1] * 0.4 - y, z + Math.sin(a) * (y * 0.25 + 0.012)], [Math.cos(a), 0.4, Math.sin(a)], [0, -1, 0], 0.011, 0.009);
      }
      if (j === 0 && hung++ % 2 === 0) drop([x + Math.cos(a) * len * 0.25, p.c[1] - p.r[1] * 0.4 - len, z + Math.sin(a) * len * 0.25], 0.06 + R() * 0.16, violet, ghost, 0.028);
    }
  });
});

flora('emberleaf', 0.045, () => {
  const pads = broadleaf({ trunk: granite, leaves: rust, h: 1.5, r: 0.1, lean: [0.1, 0.13], nb: 7, reach: 1.0, l: 0.048, flat: 0.4 });
  for (const p of pads) specks(butter, p.c, p.r, 2, 0.014, 0.9);
  for (let i = 0; i < 46; i++) {
    const a = R() * TAU, u = 0.2 + R() * 0.75;
    leaf(i % 5 ? rust : butter, 0.45 + R() * 0.45, [Math.cos(a) * u, GROUND + 0.012, Math.sin(a) * u], [0, 1, 0], [R() - 0.5, 0, R() - 0.5], 0.03, 0.02, undefined);
  }
});

// Swamp conifer: fluted buttress and knees, tiers of downswept needle fans that overlap into one jagged spire.
function conifer({ trunk, leaves, h, spread, tiers, per, r, start = 0.22, flutes = 0, l = 0.04 }) {
  const G = { ...S.grp(r * 0.7), res: S.res }, W = bark(trunk);
  S.tube([[0, GROUND, 0], [0.02, GROUND + h * 0.5, -0.015], [0, GROUND + h * 0.98, 0]], t => r * (1 - 0.86 * t + 0.6 * (1 - t) ** 8), 0, W, { bump: [r * 0.2, 1.5 / r], ...G });
  for (let k = 0; k < flutes; k++) {
    const a = k / flutes * TAU + R() * 0.4, len = r * (2.2 + R() * 1.4);
    S.tube(B.path(4, t => [Math.cos(a) * (r * 0.4 + len * t * t), GROUND + h * 0.2 * (1 - t) ** 1.5 - 0.03 * t, Math.sin(a) * (r * 0.4 + len * t * t)]), r * 0.42, r * 0.2, W, G);
    if (k % 2) S.lathe([Math.cos(a + 0.5) * len * 1.5, GROUND - 0.02, Math.sin(a + 0.5) * len * 1.5], 0.07 + R() * 0.08, [0.034, 0.012], W, { res: S.res });
  }
  for (let i = 0; i < tiers; i++) {
    const f = i / (tiers - 1), y = GROUND + h * (start + (0.9 - start) * f), reach = spread * (0.16 + 0.84 * (1 - f) ** 0.9), m = Math.round(per[0] + (per[1] - per[0]) * f);
    for (let j = 0; j < m; j++) {
      const a = (j / m + i * 0.31) * TAU + (R() - 0.5) * 0.3, len = reach * (0.84 + 0.3 * R());
      const c = [Math.cos(a) * len * 0.5, y, Math.sin(a) * len * 0.5];
      if (f < 0.6) S.tube([[0, y + len * 0.2, 0], c], 0.022, 0.014, W, { res: S.res });
      clump(leaves, c, [len * 0.52, len * 0.15 + 0.03 + 0.04 * f * f, len * 0.26 + 0.03], { l, comb: true, yaw: a, droop: len * 0.3, tip: 0.36, band: -0.12 + 0.16 * f + (R() - 0.5) * 0.05, rim: 0.5 });
    }
  }
  clump(leaves, [0, GROUND + h * 0.93, 0], [0.055, 0.2, 0.055], { l: l * 0.75, comb: true, droop: 0.04, band: 0.04, rim: 0.6 });
  S.stroke([[0, GROUND + h * 0.98, 0], [0.004, GROUND + h * 1.06, 0], [0, GROUND + h * 1.1, 0.004]], 0.018, 0.004, { ...leaves, b: 0.1 });
}

flora('cypress', 0.045, () => {
  conifer({ trunk: wood, leaves: fir, h: 1.85, spread: 0.68, tiers: 6, per: [7, 4], r: 0.085, flutes: 7, l: 0.044 });
});

flora('spiretree', 0.045, () => {
  conifer({ trunk: wood, leaves: spruce, h: 2.55, spread: 0.54, tiers: 10, per: [6, 3], r: 0.075, start: 0.26, flutes: 4, l: 0.042 });
});

// Curved blade rising h from `at`, its tip leaning by `lean` [x, z]; dark root to light tip.
function blade(mat, at, lean, h, w, tone = 0.55, n = 3) {
  const ll = Math.hypot(lean[0], lean[1]), side = ll > 1e-3 ? [-lean[1] / ll, 0, lean[0] / ll] : [1, 0, 0];
  let p = at;
  for (let i = 1; i <= n; i++) {
    const t = i / n, q = [at[0] + lean[0] * t * t, at[1] + h * t, at[2] + lean[1] * t * t], e = [q[0] - p[0], q[1] - p[1], q[2] - p[2]];
    const k = w * (1 - 0.55 * (t - 0.5 / n));
    leaf(mat, tone * (0.4 + 0.8 * t), mix(p, q, 0.5), cross(e, side), e, Math.hypot(e[0], e[1], e[2]) * 0.42, k, WIND, k * 0.8);
    p = q;
  }
  return p;
}

function tuft(mat, c, count, h, spread, w = 0.012, tone = 0.55) {
  for (let i = 0; i < count; i++) {
    const a = R() * TAU, u = R(), out = spread * (0.25 + 0.75 * u);
    blade(mat, [c[0] + Math.cos(a) * u * spread * 0.35, c[1] - 0.04, c[2] + Math.sin(a) * u * spread * 0.35], [Math.cos(a) * out, Math.sin(a) * out], h * (0.5 + 0.6 * R()) + 0.04, w, tone + (R() - 0.5) * 0.25);
  }
}

// Fern frond arching out along angle a: paired pinnae tapering to the tip.
function frond(mat, c, a, len, rise, tone) {
  const dir = [Math.cos(a), 0, Math.sin(a)], side = [-dir[2], 0, dir[0]], n = Math.max(5, Math.round(len / 0.028));
  const at = t => [c[0] + dir[0] * len * t, c[1] + rise * Math.sin(t * 2.4), c[2] + dir[2] * len * t];
  for (let i = 0; i < n; i++) {
    const t = (i + 0.5) / n, p = at(t), q = at(t + 0.5 / n), e = norm([q[0] - p[0], q[1] - p[1], q[2] - p[2]]), up = cross(side, e);
    const pl = len * 0.3 * Math.sin(Math.PI * (0.1 + 0.9 * t)) ** 0.7;
    leaf(mat, tone * 0.5, p, up, e, len / n * 0.62, 0.006, WIND, 0.006);
    for (const sg of [-1, 1]) {
      const pd = norm([side[0] * sg + e[0] * 0.55, e[1] * 0.55 - 0.2, side[2] * sg + e[2] * 0.55]);
      leaf(mat, tone + 0.3 * t + 0.07 * sg * dot(side, SUN) + (R() - 0.5) * 0.1, [p[0] + pd[0] * pl * 0.55, p[1] + pd[1] * pl * 0.55, p[2] + pd[2] * pl * 0.55], up, pd, pl * 0.36, 0.011 + pl * 0.1);
    }
  }
}

function fern(mat, c, count, len, tone = 0.42) {
  for (let i = 0; i < count; i++) {
    const k = 0.6 + 0.5 * R();
    frond(mat, c, (i + R() * 0.6) / count * TAU, len * k, len * (0.75 - 0.3 * k) + 0.03, tone + (R() - 0.5) * 0.12);
  }
}

// Petals round a heart, facing `up`; cup > 0 closes the flower, < 0 lets the petals fall.
function bloom(mat, c, r, up = [0, 1, 0], petals = 5, heart = butter, cup = 0.5) {
  const u = norm(up), t1 = norm(cross(u, Math.abs(u[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0])), t2 = cross(u, t1), a0 = R() * TAU;
  for (let k = 0; k < petals; k++) {
    const a = a0 + k / petals * TAU, rad = [0, 1, 2].map(i => t1[i] * Math.cos(a) + t2[i] * Math.sin(a));
    leaf(mat, 0.64 + 0.34 * (dot(rad, SUN) * 0.5 + 0.5), [0, 1, 2].map(i => c[i] + rad[i] * r * 0.55 + u[i] * r * cup * 0.35), [0, 1, 2].map(i => u[i] - rad[i] * cup), rad, r * 0.4, r * 0.3);
  }
  if (heart) leaf(heart, 0.85, c, u, t1, r * 0.24, r * 0.24);
}

// Flowers on leaning stems over a rosette of basal leaves.
function flowers(c, count, spread, h, petal, { r = 0.034, petals = 5, heart = butter, cup = 0.5, green = herb } = {}) {
  tuft(green, c, count * 2 + 4, h * 0.45, spread * 0.8, 0.017, 0.5);
  for (let i = 0; i < count; i++) {
    const a = (i + R() * 0.7) / count * TAU, u = 0.25 + 0.75 * R(), lean = [Math.cos(a) * spread * u * 0.7, Math.sin(a) * spread * u * 0.7];
    const top = blade(green, [c[0] + lean[0] * 0.4, c[1] - 0.03, c[2] + lean[1] * 0.4], lean, h * (0.55 + 0.5 * R()) + 0.03, 0.007, 0.5);
    bloom(petal, top, r * (0.8 + 0.4 * R()), [lean[0] * 2, 1, lean[1] * 2], petals, heart, cup);
  }
}

// Toadstool: bulbous stem, skirt, domed cap with a curled rim, pale gills beneath and warts on top.
function shroom(at, h, cr, capMat, { lean = [0, 0], spots = 7, dome = 0.72, stalk = stem, res = 0.02 } = {}) {
  const top = [at[0] + lean[0], at[1] + h, at[2] + lean[1]], H = cr * dome, y0 = top[1] - H * 0.25;
  const pale = { ...stalk, mod: () => 0.3 };
  S.tube([[at[0], at[1] - 0.04, at[2]], [at[0] + lean[0] * 0.2, at[1] + h * 0.5, at[2] + lean[1] * 0.2], top], t => cr * (0.2 + 0.16 * (1 - t) ** 3), 0, pale, { res });
  if (cr > 0.06) S.lathe([top[0], y0 - cr * 0.3, top[2]], cr * 0.1, [cr * 0.4, cr * 0.24], pale, { res });
  const gills = (x, y, z, ny) => ny < -0.5 ? stalk.r[3 + (Math.floor(Math.atan2(z - top[2], x - top[0]) * 9 / Math.PI + 18) & 1)] : capMat.tex?.(x, y, z, ny);
  S.lathe([top[0], y0, top[2]], H, t => cr * (t < 0.14 ? 0.84 + 0.16 * t / 0.14 : Math.sqrt(Math.max(0, 1 - ((t - 0.14) / 0.86) ** 2))), { ...capMat, tex: gills }, { res });
  for (let i = 0; i < spots; i++) {
    const a = R() * TAU, u = 0.12 + 0.76 * Math.sqrt(R()), v = Math.sqrt(1 - u * u), size = cr * (0.09 + 0.08 * R());
    const n = norm([Math.cos(a) * u / cr, v / (0.86 * H), Math.sin(a) * u / cr]);
    leaf(stalk, 0.8 + 0.2 * R(), [top[0] + Math.cos(a) * u * cr + n[0] * 0.006, y0 + H * (0.14 + 0.86 * v) + n[1] * 0.006, top[2] + Math.sin(a) * u * cr + n[2] * 0.006], n, [n[2], 0, -n[0]], size, size * 0.8, undefined);
  }
}

// Moss on the tops, a step darker than the stone's own light so it sits in the stone rather than glowing on it.
const mossy = (m, min = 0.85) => ({ ...m, mod: (x, y, z, ny, A) => (m.mod ? m.mod(x, y, z, ny, A) : 0) - (ny > min - 0.25 ? 0.16 : 0), top: { r: moss.r, min } });
// Glow that is brightest on top and deepens underneath (r is a stand-in so the bake keeps the picked stop).
const shine = m => ({ r: bone.r, em: true, tex: (x, y, z, ny) => m.r[Math.max(0, Math.min(m.r.length - 1, Math.floor((0.2 + 0.75 * ny) * m.r.length)))] });
// Moss cushion with a few sunlit sprigs.
function cushion(c, r) {
  S.ball(c, r, { ...herb, mod: () => -0.12 }, { bump: [r[1] * 0.3, 2.5 / r[0]], res: 0.026 });
  for (let i = 0; i < 7; i++) {
    const a = R() * TAU, u = Math.sqrt(R()) * 0.8;
    leaf(herb, 0.72 + R() * 0.25, [c[0] + Math.cos(a) * u * r[0], c[1] + r[1] * Math.sqrt(1 - u * u) + 0.004, c[2] + Math.sin(a) * u * r[2]], [Math.cos(a) * u, 1, Math.sin(a) * u], [R() - 0.5, 0, R() - 0.5], 0.012, 0.008, undefined);
  }
}
// Frame whose lathe axis runs along v.
const along = v => { const V = norm(v), U = norm(cross(V, Math.abs(V[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0])); return [U, V, cross(U, V)]; };
// Sawn timber from a to b: bark sides, ringed heartwood on the cut faces.
function timber(a, b, r0, r1, o = {}) {
  const V = norm([b[0] - a[0], b[1] - a[1], b[2] - a[2]]), len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]);
  const rings = (x, y, z, ny, t, nx, nz) => {
    if (Math.abs(nx * V[0] + ny * V[1] + nz * V[2]) < 0.7) return;
    const q = [x - a[0], y - a[1], z - a[2]], d = dot(q, V), rad = Math.hypot(q[0] - V[0] * d, q[1] - V[1] * d, q[2] - V[2] * d);
    return rad < r1 * (o.hollow ?? 0.3) ? wood.r[0] : wood.r[Math.floor(rad / 0.022) & 1 ? 3 : 5];
  };
  S.lathe(a, len, [r0, r1], { ...mossy(bark(wood), o.moss ?? 0.88), tex: rings }, { ax: along(V), bump: [r0 * 0.12, 1.4 / r0], ...o });
}
// Bracket fungi stepping up from p, facing out along angle a.
function shelves(mat, p, a, count, size) {
  for (let i = 0; i < count; i++) {
    const s = size * (1 - 0.22 * i), b = a + (R() - 0.5) * 0.7;
    S.ball([p[0] + Math.cos(b) * s * 0.5, p[1] + i * size * 0.55, p[2] + Math.sin(b) * s * 0.5], [s, s * 0.3, s], mat, { res: 0.016 });
  }
}

flora('mushroom0', 0.02, () => {
  shroom([0.02, 0, -0.04], 0.24, 0.16, cap, { lean: [0.02, -0.02], spots: 15 });
  shroom([-0.16, 0, 0.08], 0.13, 0.1, cap, { lean: [-0.03, 0.02], spots: 10 });
  shroom([0.15, 0, 0.13], 0.08, 0.066, cap, { lean: [0.02, 0.02], spots: 6 });
  shroom([-0.02, 0, 0.19], 0.04, 0.04, cap, { spots: 3, dome: 0.95 });
  tuft(herb, [0, 0, 0], 14, 0.07, 0.22);
});

flora('mushroom1', 0.02, () => {
  for (const [x, z, h, cr] of [[-0.06, 0, 0.22, 0.075], [0.08, -0.05, 0.15, 0.064], [0.03, 0.11, 0.1, 0.052], [-0.15, 0.08, 0.065, 0.038], [0.16, 0.06, 0.05, 0.032]])
    shroom([x, 0, z], h, cr, ochre, { lean: [x * 0.3, z * 0.3], spots: 5, dome: 1.05 });
  tuft(herb, [0, 0, 0], 12, 0.06, 0.2);
});

flora('mushroom2', 0.016, () => {
  for (let i = 0; i < 9; i++) {
    const a = i / 9 * TAU + R() * 0.5, u = 0.1 + R() * 0.1, cr = 0.022 + R() * 0.018;
    shroom([Math.cos(a) * u, 0, Math.sin(a) * u], 0.04 + R() * 0.08, cr, shine(spore), { lean: [Math.cos(a) * 0.015, Math.sin(a) * 0.015], spots: 0, dome: 0.9, stalk: bone, res: 0.012 });
  }
  for (let i = 0; i < 8; i++) leaf(spore, R() * 0.5, [(R() - 0.5) * 0.4, 0.005, (R() - 0.5) * 0.4], [0, 1, 0], [1, 0, 0], 0.008, 0.008, undefined);
  tuft(fir, [0, 0, 0], 8, 0.05, 0.16);
});

flora('flowers0', 0.03, () => flowers([0, 0, 0], 11, 0.21, 0.2, rose, { r: 0.04 }));
flora('flowers1', 0.03, () => flowers([0, 0, 0], 16, 0.21, 0.11, butter, { r: 0.03, petals: 6, heart: ochre, cup: 0.2 }));
flora('flowers2', 0.03, () => flowers([0, 0, 0], 8, 0.17, 0.28, pearl, { r: 0.042, petals: 6, heart: moon, cup: 0.9, green: teal }));

flora('iris', 0.03, () => {
  tuft(teal, [0, 0, 0], 18, 0.34, 0.14, 0.016, 0.6);
  for (let i = 0; i < 4; i++) {
    const a = i * 2.2 + R(), lean = [Math.cos(a) * 0.08, Math.sin(a) * 0.08], top = blade(herb, [lean[0] * 0.5, -0.03, lean[1] * 0.5], lean, 0.3 + i * 0.06, 0.008, 0.5, 4);
    bloom(violet, top, 0.06, [0, 1, 0], 3, butter, -0.7);
    bloom(violet, add(top, [0, 0.026, 0]), 0.042, [0, 1, 0], 3, null, 1.1);
  }
});

flora('grass0', 0.03, () => tuft(herb, [0, 0, 0], 38, 0.26, 0.17, 0.013));
flora('grass1', 0.03, () => {
  tuft(fir, [0, 0, 0], 32, 0.12, 0.24, 0.015);
  for (let i = 0; i < 9; i++) {
    const a = i * 2.4 + R(), lean = [Math.cos(a) * 0.16, Math.sin(a) * 0.16], top = blade(herb, [0, -0.03, 0], lean, 0.2 + R() * 0.14, 0.006, 0.6, 4);
    for (let j = 0; j < 3; j++) leaf(butter, 0.62 + 0.15 * j, add(top, [lean[0] * 0.07 * j, 0.008 - 0.008 * j * j, lean[1] * 0.07 * j]), [0, 1, 0], [lean[0], -0.03 * j, lean[1]], 0.012, 0.007);
  }
});

flora('fern0', 0.03, () => fern(herb, [0, 0, 0], 9, 0.3));
flora('fern1', 0.03, () => {
  fern(fir, [0, 0, 0], 6, 0.2, 0.5);
  for (let i = 0; i < 3; i++) {
    const a = i * 2.1 + 0.4, top = blade(herb, [0, -0.02, 0], [Math.cos(a) * 0.035, Math.sin(a) * 0.035], 0.1 + i * 0.03, 0.008, 0.7);
    leaf(herb, 0.9, add(top, [0, 0.008, 0]), [Math.cos(a), 0, Math.sin(a)], [0, 1, 0], 0.016, 0.016);
  }
});

flora('boulder0', 0.033, () => {
  const G = S.grp(0.03);
  S.rock([0, 0.09, 0], [0.2, 0.17, 0.17], granite, G);
  S.rock([0.13, 0.05, 0.09], [0.12, 0.1, 0.11], granite, G);
  S.rock([-0.19, 0.01, 0.13], [0.07, 0.055, 0.06], granite);
  cushion([-0.07, 0.22, 0.03], [0.1, 0.035, 0.08]);
  cushion([0.15, 0.13, 0.11], [0.06, 0.025, 0.05]);
  tuft(herb, [-0.1, 0, 0.2], 9, 0.09, 0.08);
  tuft(fir, [0.12, 0, -0.17], 7, 0.07, 0.08);
});
flora('boulder1', 0.03, () => {
  S.box([-0.05, 0.11, 0], [0.11, 0.18, 0.09], granite, { ax: mul3(rotZ(0.3), rotY(0.5)), rd: 0.05, bump: [0.022, 9] });
  S.box([0.14, 0.05, 0.04], [0.1, 0.09, 0.08], granite, { ax: mul3(rotZ(-0.5), rotY(-0.3)), rd: 0.04, bump: [0.018, 10] });
  S.rock([-0.02, 0.01, 0.17], [0.06, 0.045, 0.05], granite);
  cushion([-0.12, 0.26, 0.02], [0.07, 0.03, 0.06]);
  cushion([0.17, 0.13, 0.04], [0.05, 0.02, 0.045]);
  fern(fir, [-0.2, 0, 0.1], 5, 0.12, 0.5);
  flowers([0.1, 0, 0.17], 3, 0.06, 0.08, butter, { r: 0.022, heart: ochre });
});
// Half-sunk waystone: the gate ring carved and gilt on its face.
flora('boulder2', 0.026, () => {
  const ax = mul3(rotX(-0.3), rotY(0.25)), face = p => [0, 1, 2].map(i => 0.02 * (i === 0) + 0.12 * (i === 1) + ax[0][i] * p[0] + ax[1][i] * p[1] + ax[2][i] * p[2]);
  S.box(face([0, 0, 0]), [0.15, 0.21, 0.055], granite, { ax, rd: 0.04, bump: [0.012, 11] });
  S.torus(face([0, 0.06, 0.058]), 0.075, 0.014, bronze, { ax: mul3(upright, ax), res: 0.016 });
  S.ball(face([0, 0.06, 0.06]), 0.022, bronze, { res: 0.014 });
  for (const x of [-0.06, 0, 0.06]) S.box(face([x, -0.07, 0.056]), [0.008, 0.03, 0.006], bronze, { ax, res: 0.014 });
  S.rock([0.17, 0.01, 0.12], [0.07, 0.05, 0.06], granite);
  cushion(face([-0.07, 0.21, 0]), [0.07, 0.03, 0.05]);
  tuft(herb, [-0.15, 0, 0.12], 10, 0.1, 0.08);
  flowers([0.08, 0, 0.2], 3, 0.06, 0.09, pearl, { r: 0.024, heart: moon });
});
flora('pebbles', 0.022, () => {
  for (let i = 0; i < 7; i++) {
    const a = i * 2.4, u = 0.04 + 0.032 * i, r = 0.035 + R() * 0.04;
    S.rock([Math.cos(a) * u, r * 0.5, Math.sin(a) * u], [r * 1.2, r * 0.8, r], { ...(i % 3 === 1 ? slate : granite), mod: () => 0.12 });
  }
  cushion([0.03, 0.05, -0.02], [0.04, 0.018, 0.035]);
  tuft(herb, [0.06, 0, 0.08], 7, 0.06, 0.1);
});

flora('stump', 0.031, () => {
  const G = S.grp(0.03);
  timber([0, -0.05, 0], [0.01, 0.2, 0], 0.13, 0.105, { ...G, hollow: 0.25, moss: 2 });
  for (let k = 0; k < 5; k++) {
    const a = k / 5 * TAU + R() * 0.6, len = 0.18 + R() * 0.1;
    S.tube(B.path(4, t => [Math.cos(a) * (0.07 + len * t), 0.1 * (1 - t) ** 2 - 0.03 * t, Math.sin(a) * (0.07 + len * t)]), 0.045, 0.014, bark(wood), G);
  }
  S.tube([[-0.07, 0.14, -0.06], [-0.085, 0.25, -0.07], [-0.08, 0.31, -0.065]], 0.036, 0.006, bark(wood), G);
  cushion([0.1, 0.07, -0.07], [0.07, 0.03, 0.06]);
  shelves(ochre, [0.02, 0.05, 0.12], 1.5, 3, 0.05);
  shroom([-0.18, 0, 0.1], 0.07, 0.045, cap, { spots: 5, res: 0.014 });
  tuft(herb, [0.15, 0, 0.1], 8, 0.08, 0.07);
});

flora('log', 0.027, () => {
  timber([-0.25, 0.065, 0.05], [0.25, 0.08, -0.06], 0.085, 0.07, { hollow: 0.55 });
  S.tube([[0.05, 0.12, -0.02], [0.09, 0.2, -0.07], [0.1, 0.25, -0.1]], 0.026, 0.008, bark(wood));
  cushion([-0.09, 0.14, 0.03], [0.09, 0.03, 0.05]);
  cushion([0.15, 0.14, -0.04], [0.05, 0.022, 0.04]);
  shelves(ochre, [-0.1, 0.05, 0.1], 1.4, 3, 0.045);
  shroom([0.2, 0, 0.11], 0.075, 0.04, cap, { spots: 5, res: 0.014 });
  shroom([0.12, 0, 0.14], 0.04, 0.026, cap, { spots: 3, res: 0.014 });
  fern(fir, [-0.2, 0, -0.1], 5, 0.13, 0.5);
  tuft(herb, [0.02, 0, 0.11], 9, 0.08, 0.1);
});

flora('bush0', 0.036, () => {
  const lobes = [[[0, 0.14, 0], [0.2, 0.16, 0.18]], [[0.14, 0.09, 0.1], [0.13, 0.1, 0.12]], [[-0.15, 0.08, 0.06], [0.11, 0.09, 0.11]]];
  for (const [c, r] of lobes) {
    clump(fir, c, r, { l: 0.024, band: 0.04, rim: 0.5 });
    specks(cap, c, r, 5, 0.017, 0.9);
  }
});

flora('bush1', 0.036, () => {
  const lobes = [[[0, 0.13, 0], [0.19, 0.15, 0.19]], [[-0.13, 0.08, -0.1], [0.12, 0.1, 0.12]], [[0.13, 0.07, -0.08], [0.1, 0.085, 0.1]]];
  for (const [c, r] of lobes) {
    clump(teal, c, r, { l: 0.024, band: -0.05 });
    for (let i = 0, n = Math.round(r[0] * 38); i < n; i++) {
      const a = R() * TAU, u = Math.sqrt(R()) * 0.9, h = Math.sqrt(1 - u * u * 0.9);
      bloom(rose, [c[0] + Math.cos(a) * u * r[0], c[1] + h * r[1] * 1.1 + 0.014, c[2] + Math.sin(a) * u * r[2]], 0.03 + R() * 0.012, [Math.cos(a) * u, 1, Math.sin(a) * u], 5, butter, 0.3);
    }
  }
});

flora('cattail', 0.02, () => {
  tuft(teal, [0, -0.08, 0], 14, 0.5, 0.2, 0.014, 0.6);
  for (let i = 0; i < 6; i++) {
    const a = i * 2.4 + R(), u = 0.03 + R() * 0.1, lean = [Math.cos(a) * 0.07 * R(), Math.sin(a) * 0.07 * R()];
    const top = blade(herb, [Math.cos(a) * u, -0.12, Math.sin(a) * u], lean, 0.52 + R() * 0.36, 0.008, 0.62, 4);
    S.tube([add(top, [0, -0.13, 0]), add(top, [0, -0.03, 0])], 0.022, 0.022, { ...wood, mod: () => 0.12 }, { res: 0.016 });
    leaf(ochre, 0.6, add(top, [0, 0.02, 0]), [1, 0, 0], [0, 1, 0], 0.022, 0.005, WIND, 0.005);
  }
});

flora('reeds', 0.03, () => {
  tuft(fir, [0, 0, 0], 18, 0.2, 0.3, 0.016, 0.5);
  tuft(herb, [0, 0, 0], 26, 0.44, 0.24, 0.013, 0.6);
  for (let i = 0; i < 7; i++) {
    const a = i * 2.4 + R(), lean = [Math.cos(a) * (0.05 + R() * 0.12), Math.sin(a) * (0.05 + R() * 0.12)], top = blade(herb, [lean[0] * 0.5, -0.03, lean[1] * 0.5], lean, 0.4 + R() * 0.18, 0.007, 0.6, 4);
    for (let j = 0; j < 5; j++)
      leaf(stem, 0.5 + 0.1 * j - (i % 3 === 0) * 0.25, add(top, [lean[0] * 0.12 * j + (R() - 0.5) * 0.012, 0.03 - 0.006 * j * j, lean[1] * 0.12 * j + (R() - 0.5) * 0.012]), [lean[1], 0.4, -lean[0]], [lean[0], 0.2 - 0.08 * j, lean[1]], 0.022 - 0.002 * j, 0.011);
  }
});

// Floats with y = 0 on the water.
flora('lilies', 0.03, () => {
  const spots = [[-0.24, -0.16, 0.13], [0.05, -0.22, 0.1], [0.27, -0.05, 0.12], [-0.08, 0.04, 0.15], [0.2, 0.22, 0.1], [-0.28, 0.2, 0.09], [0.0, 0.3, 0.07], [0.36, -0.28, 0.06]];
  spots.forEach(([x, z, r], i) => {
    const mat = i % 3 ? teal : herb, notch = R() * TAU, tone = 0.6 + 0.1 * (i % 2) + 0.08 * (i % 3 === 0);
    for (let k = 1; k < 11; k++) {
      const a = notch + k / 11 * TAU, rad = [Math.cos(a), 0, Math.sin(a)];
      leaf(mat, tone + 0.1 * dot(rad, SUN) + (k % 2) * 0.05, [x + rad[0] * r * 0.5, 0.012 + i * 0.002, z + rad[2] * r * 0.5], [0, 1, 0], rad, r * 0.33, r * 0.22, WIND, 0.006);
    }
    leaf(mat, tone + 0.25, [x, 0.016 + i * 0.002, z], [0, 1, 0], [1, 0, 0], r * 0.16, r * 0.16, WIND, 0.006);
    if (i === 3 || i === 2) {
      bloom(i === 3 ? pearl : rose, [x + 0.02, 0.035, z], r * 0.5, [0, 1, 0], 7, null, 0.1);
      bloom(pearl, [x + 0.02, 0.05, z], r * 0.36, [0, 1, 0], 5, gold, 0.8);
    }
    if (i === 5) bloom(rose, [x, 0.05, z], 0.03, [0.2, 1, 0], 3, null, 1.5);
  });
});

flora('foxfire', 0.03, () => {
  timber([-0.24, 0.04, 0.07], [0.2, 0.065, -0.08], 0.066, 0.052, { hollow: 0.5 });
  S.tube([[-0.02, 0.07, 0], [-0.06, 0.16, -0.07]], 0.022, 0.008, bark(wood));
  cushion([0.05, 0.11, -0.03], [0.06, 0.022, 0.04]);
  shelves(shine(ghost), [-0.12, 0.04, 0.12], 1.3, 3, 0.05);
  shelves(shine(ghost), [0.12, 0.05, 0.02], 1.1, 2, 0.04);
  for (let i = 0; i < 7; i++) {
    const a = i * 2.4 + R(), u = 0.1 + R() * 0.17, cr = 0.024 + R() * 0.02;
    shroom([Math.cos(a) * u + 0.02, 0, Math.sin(a) * u * 0.8 + 0.06], 0.07 + R() * 0.14, cr, shine(moon), { lean: [Math.cos(a) * 0.02, Math.sin(a) * 0.02], spots: 0, dome: 1.1, stalk: bone, res: 0.013 });
  }
  for (let i = 0; i < 10; i++) leaf(ghost, R() * 0.4, [(R() - 0.5) * 0.55, 0.004, (R() - 0.5) * 0.45], [0, 1, 0], [1, 0, 0], 0.009, 0.009, undefined);
  tuft(fir, [0.16, 0, 0.12], 8, 0.08, 0.08);
});

flora('masonry', 0.032, () => {
  const cut = { rd: 0.012, bump: [0.01, 12] };
  S.box([-0.14, 0.09, 0], [0.21, 0.1, 0.17], mossy(slate, 0.93), { ...cut, ax: rotY(0.18) });
  S.box([0.02, 0.27, -0.02], [0.15, 0.075, 0.14], granite, { ...cut, ax: mul3(rotZ(0.22), rotY(-0.3)) });
  S.lathe([0.2, 0.085, 0.12], 0.26, t => 0.085 + 0.012 * (t < 0.12 || t > 0.88), mossy(slate, 0.9), { ax: along([0.9, 0.08, -0.45]) });
  S.box([0.25, 0.04, -0.17], [0.07, 0.055, 0.06], granite, { ...cut, ax: mul3(rotZ(-0.4), rotY(0.7)) });
  const face = (x, y) => [-0.14 + x * Math.cos(0.18) + 0.176 * Math.sin(0.18), y, x * -Math.sin(0.18) + 0.176 * Math.cos(0.18)];
  S.torus(face(-0.04, 0.1), 0.06, 0.012, bronze, { ax: mul3(upright, rotY(0.18)), res: 0.016 });
  S.ball(face(-0.04, 0.1), 0.02, bronze, { res: 0.014 });
  cushion([-0.22, 0.2, -0.05], [0.09, 0.03, 0.08]);
  cushion([0.08, 0.36, -0.05], [0.06, 0.022, 0.05]);
  fern(fir, [-0.33, 0, 0.15], 5, 0.13, 0.5);
  tuft(herb, [0.05, 0, 0.22], 9, 0.1, 0.09);
  for (let i = 0; i < 14; i++) leaf(teal, 0.4 + R() * 0.4, [0.1 + (R() - 0.5) * 0.14, 0.33 - i * 0.012 + R() * 0.02, 0.125 + i * 0.003], [0.2, 0.5, 1], [R() - 0.5, -1, 0], 0.024, 0.017);
});

// Wayside shrine-lantern: mossy plinth, serpent-bound iron post, scroll brackets, caged ember under a verdigris roof.
flora('lantern', 0.03, () => {
  const fine = { res: 0.021 }, verdigris = { ...blue, mod: () => -0.3 };
  S.lathe([0, -0.05, 0], 0.12, [0.21, 0.19], mossy(slate, 0.9), { bump: [0.01, 14], res: 0.04 });
  S.lathe([0, 0.07, 0], 0.06, [0.15, 0.13], granite, { res: 0.034 });
  cushion([0.1, 0.075, 0.1], [0.07, 0.022, 0.05]);
  S.lathe([0, 0.13, 0], 0.62, t => 0.034 + 0.02 * (1 - t) ** 3, darkIron);
  S.tube(B.path(12, t => [Math.cos(t * 12) * 0.044, 0.17 + 0.46 * t, Math.sin(t * 12) * 0.044]), 0.01, 0.01, bronze, { res: 0.026 });
  for (const y of [0.15, 0.66]) S.torus([0, y, 0], 0.048, 0.014, bronze, fine);
  for (let k = 0; k < 4; k++) {
    const a = k * TAU / 4 + TAU / 8, c = Math.cos(a), s = Math.sin(a);
    S.tube([[c * 0.04, 0.54, s * 0.04], [c * 0.1, 0.58, s * 0.1], [c * 0.15, 0.67, s * 0.15], [c * 0.135, 0.75, s * 0.135]], 0.012, 0.01, darkIron, fine);
    S.torus([c * 0.095, 0.66, s * 0.095], 0.03, 0.009, darkIron, { ax: [[c, 0, s], [-s, 0, c], [0, 1, 0]], ...fine });
  }
  S.lathe([0, 0.74, 0], 0.045, [0.06, 0.15], darkIron, { res: 0.026 });
  S.torus([0, 0.79, 0], 0.148, 0.013, bronze, fine);
  for (let k = 0; k < 6; k++) {
    const c = Math.cos(k * TAU / 6), s = Math.sin(k * TAU / 6);
    S.tube([[c * 0.134, 0.79, s * 0.134], [c * 0.15, 0.95, s * 0.15], [c * 0.12, 1.11, s * 0.12]], 0.009, 0.009, darkIron, { res: 0.017 });
  }
  S.lathe([0, 0.8, 0], 0.3, t => 0.095 * Math.sin(Math.PI * t ** 0.6) + 0.004, { ...ember, tex: (x, y) => ember.r[y < 0.9 ? 3 : y < 0.98 ? 2 : y < 1.04 ? 1 : 0] }, { res: 0.018 });
  S.lathe([0, 1.1, 0], 0.14, t => 0.03 + 0.15 * (1 - t) ** 2.2, verdigris, { res: 0.024 });
  S.torus([0, 1.105, 0], 0.178, 0.013, bronze, fine);
  for (let k = 0; k < 6; k++) S.ball([Math.cos(k * TAU / 6) * 0.19, 1.125, Math.sin(k * TAU / 6) * 0.19], 0.021, bronze, { res: 0.016 });
  S.lathe([0, 1.24, 0], 0.1, t => 0.012 + 0.022 * Math.sin(Math.PI * t) ** 2, bronze, { res: 0.016 });
  tuft(herb, [0.17, 0, 0.1], 7, 0.08, 0.06);
});

};
