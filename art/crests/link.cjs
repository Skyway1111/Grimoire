// Link crests, one per spell (towers.md): the crimson cord of fate carries the mass, tan thread-light on dark iron
// keylines, aged bronze for pins. Motif: the knot. And the props Link's spells stand on the battlefield.
module.exports = (kit, { crest, forge, sig, tone, black, sym, circ, at, loopOf, polar, ribbon, tube, plate, puff, ring, ball, G, S, grow, frame, inlay: kitInlay }) => {
const { TAU, upright, gold, darkStone, slate, moss, glow, metal, material, finish, bake } = kit;
const arc = (cx, cy, r, a0, a1, n = 24) => Array.from({ length: n }, (_, i) => [cx + Math.cos(a0 + (a1 - a0) * i / (n - 1)) * r, cy + Math.sin(a0 + (a1 - a0) * i / (n - 1)) * r]);
const pow = (v, e) => Math.sign(v) * Math.abs(v) ** e;
const add = (p, q) => [p[0] + q[0], p[1] + q[1]];
// The cord's red holds against the tan wash; aged bronze stays brown, never gold.
const fate = finish('cloth', material(0x1c0408, 0x45080f, 0x7c1019, 0xb31d24, 0xe0413a, 0xff7a62)), groove = { ...fate, b: -0.24 };
const bronze = finish('steel', metal(0x120c08, 0x2a1d12, 0x4a3420, 0x6e4f30, 0x957046, 0xb89564));
const blood = { ...glow(0x2a0408, 0x6a0a16, 0xb3162a, 0xe8384a, 0xff9a90), v: 0.62 };
// Glow that burns brighter where a cushion faces out: a lamp, not a slab.
const lamp = (lo, hi) => tone(sig, (nx, ny, nz) => lo + (hi - lo) * Math.max(0, nz) ** 1.5);
// A polyline lifted to 3D (z added to its own) and resampled to points about `step` apart.
const dense = (sp, step, z = 0) => {
  const P = sp.map(p => [p[0], p[1], (p[2] ?? 0) + z]), out = [P[0]];
  for (let i = 1; i < P.length; i++) {
    const a = P[i - 1], b = P[i], n = Math.max(1, Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) / step));
    for (let k = 1; k <= n; k++) out.push(a.map((v, j) => v + (b[j] - v) * k / n));
  }
  return out;
};
// The cord of fate: a crimson rope of radius r along sp on its keyline, two plies twisting round it. Where the path dips
// in z its keyline cuts the strand beneath, so a knot reads over and under.
const cord = (sp, r = 0.04, z = 0) => {
  const P = dense(sp, r * 0.5, z);
  S().stroke(P.map(([x, y, w]) => [x, y, w - 0.035]), r + 0.024, r + 0.024, forge);
  tube(P, r, r, fate);
  for (const ph of [0, Math.PI]) {
    let s = 0, run = [];
    const flush = () => { if (run.length > 1) S().stroke(run, 0.007, 0.007, groove); run = []; };
    P.forEach((p, i) => {
      const a = P[Math.max(0, i - 1)], b = P[Math.min(P.length - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1;
      if (i) s += Math.hypot(p[0] - P[i - 1][0], p[1] - P[i - 1][1], p[2] - P[i - 1][2]);
      const f = s / (r * 3.4) * TAU + ph, c = Math.cos(f) * r * 1.1, d = Math.sin(f) * r * 1.1;
      if (d > 0.2 * r) run.push([p[0] - (b[1] - a[1]) / l * c, p[1] + (b[0] - a[0]) / l * c, p[2] + d]); else flush();
    });
    flush();
  }
};
// Turns of cord round a shaft through c along direction d (a whipping), n turns `step` apart.
const whip = (c, d, R, n, step, r = 0.02) => {
  const l = Math.hypot(...d), u = d.map(v => v / l), F = frame([u[0], u[1], 0.25]);
  for (let i = 0; i < n; i++) {
    const o = (i - (n - 1) / 2) * step, p = [c[0] + u[0] * o, c[1] + u[1] * o, 0];
    S().torus([p[0], p[1], -0.03], R, r + 0.012, forge, { ax: F });
    S().torus(p, R, r, fate, { ax: F });
  }
};
// A torus knot seen down its axis: p lobes (tips at R + A) winding q times round c; z weaves it over and under.
const torusKnot = (p, q, R, A, c, a0 = Math.PI / 2, h = 0.06, n = 320) => Array.from({ length: n + 1 }, (_, i) => {
  const t = i / n * TAU, r = R + A * Math.cos(p * t), w = q * t + a0;
  return [c[0] + r * Math.cos(w), c[1] + r * Math.sin(w), h * Math.sin(p * t)];
});
// A glowing form on its keyline (the kit's inlay, its smooth glow sampled q times coarser than the crest).
const inlay = (P, m, z = 0, key = 0.028, h = 0.1, q = 2) => kitInlay(P, m, z, { key, h, res: q, ink: forge });
// A thread of light at glow stop k on a slim keyline: radius r, or a function of 0..1 along it.
const thread = (sp, r = 0.014, k = 5.6, z = 0) => {
  const w = typeof r === 'function' ? r : () => r, P = dense(sp, 0.02, z);
  S().stroke(P.map(([x, y, v]) => [x, y, v - 0.02]), t => w(t) + 0.014, 0, forge);
  S().stroke(P, w, 0, G(k));
};
// A pin driven in at `tip`: aged bronze shaft out to a glowing head.
const pin = (tip, head, r = 0.05) => {
  S().stroke([[tip[0], tip[1], tip[2] - 0.02], [head[0], head[1], head[2] - 0.03]], 0.028, 0.034, forge);
  S().stroke([tip, head], 0.005, 0.015, bronze);
  ball([head[0], head[1], head[2] - 0.03], r + 0.02, forge);
  ball(head, r, lamp(5.4, 6.8));
};

// FATE TETHER: a cinquefoil knot of crimson cord over five glowing petals and a black heart; from each lobe a taut
// thread runs out to a bound bead.
crest('fatetether', () => {
  const c = [0, 0.03], R = 0.37, A = 0.2;
  inlay(Array.from({ length: 150 }, (_, j) => { const a = j / 150 * TAU; return add(c, polar(R + A * Math.abs(Math.cos(5 * (a - Math.PI / 2) / 2)) - 0.02, a)); }), lamp(4.9, 6), -0.08, 0, 0.06);
  S().ball([...c, -0.03], [0.17, 0.17, 0.03], black);
  ball([...c, 0.02], 0.045, G(7));
  cord(torusKnot(5, 2, R, A, c), 0.045);
  for (let k = 0; k < 5; k++) {
    const a = Math.PI / 2 + k * TAU / 5, n = add(c, polar(0.81, a));
    thread([add(c, polar(0.6, a)), add(c, polar(0.76, a))], 0.018, 5.8);
    ring(0.058, 0.036, forge, [...n, -0.03]);
    ring(0.058, 0.021, fate, [...n, 0]);
    ball([...n, 0.01], 0.038, G(6.2));
  }
}, 0.022);

// QUARRY EFFIGY: a faceless poppet knotted from crimson cord, its head a monkey's fist, its limbs ending in stopper
// knots, a heart of light sewn on its breast; three bronze pins, one through the heart, white-hot where it enters.
crest('quarryeffigy', () => {
  for (const dy of [-0.036, 0.036]) cord([[-0.42, 0.27 + dy * 0.6], [-0.2, 0.27 + dy], [0.2, 0.27 + dy], [0.42, 0.27 + dy * 0.6]], 0.04, -0.04);
  for (const k of [-1, 1]) for (const dx of [-0.034, 0.034]) cord([[k * 0.07 + dx * 0.6, -0.05], [k * 0.14 + dx, -0.25], [k * 0.22 + dx * 0.6, -0.54]], 0.042, -0.01);
  for (const dx of [-0.075, 0, 0.075]) cord([[dx * 0.45, 0.42], [dx * 1.5, 0.3], [dx * 1.6, 0.12], [dx * 1.0, -0.07]], 0.045, 0.03 - Math.abs(dx) * 0.4);
  // Head: a monkey's fist, three sets of turns round a ball; stopper knots at the cord ends.
  const fist = (c, R) => {
    S().ball([c[0], c[1], -0.04], [R + 0.03, R + 0.03, 0.04], forge);
    S().ball([...c, 0], [R, R, R * 0.62], fate);
    for (const [a, s] of [[0, 1], [Math.PI / 2, 1], [0.8, 0.45]]) for (const o of [-R / 3, 0, R / 3]) {
      const pts = Array.from({ length: 13 }, (_, i) => { const t = -1.3 + 2.6 * i / 12, x = Math.sin(t) * Math.sqrt(Math.max(0, R * R - o * o)), y = o; return [x * Math.cos(a) - y * Math.sin(a) * s, x * Math.sin(a) + y * Math.cos(a) * s]; });
      S().stroke(pts.map(([x, y]) => [c[0] + x, c[1] + y, R * 0.62 * Math.sqrt(Math.max(0, 1 - (x * x + y * y) / (R * R))) + 0.006]), R * 0.05, R * 0.05, groove);
    }
  };
  fist([0, 0.58], 0.17);
  for (const k of [-1, 1]) { fist([k * 0.47, 0.27], 0.07); fist([k * 0.23, -0.6], 0.075); }
  thread(Array.from({ length: 11 }, (_, i) => { const u = -1.2 + 2.4 * i / 10; return [u * 0.08, 0.405 - u * 0.012, Math.abs(u) < 1 ? 0.05 * Math.sqrt(1 - u * u) + 0.05 : -0.02]; }), 0.013, 6.3);
  const heart = Array.from({ length: 40 }, (_, i) => { const t = i / 40 * TAU; return [0.045 + 0.0085 * 16 * Math.sin(t) ** 3, 0.17 + 0.0085 * (13 * Math.cos(t) - 5 * Math.cos(2 * t) - 2 * Math.cos(3 * t) - Math.cos(4 * t))]; });
  inlay(heart, lamp(5.2, 6.5), 0.1, 0.024, 0.07);
  pin([0.05, 0.17, 0.13], [0.4, 0.62, 0.19], 0.05);
  pin([-0.04, 0.6, 0.1], [-0.3, 0.84, 0.15], 0.04);
  pin([-0.07, -0.02, 0.08], [-0.42, -0.2, 0.14], 0.04);
  ball([0.05, 0.17, 0.14], 0.04, G(7));
}, 0.02);

// TWIN WAYSTONE: two crimson cord loops linked through each other on a slant, each binding a lozenge stone of light;
// the stones are mirror images flung apart, and a spark leaps between them where the loops cross.
crest('twinwaystone', () => {
  const c = [0, 0.08], a = 0.95, u = [Math.cos(a), Math.sin(a)], n = [-u[1], u[0]], P = (o, x, y) => [c[0] + u[0] * (o + x) + n[0] * y, c[1] + u[1] * (o + x) + n[1] * y];
  for (const k of [1, -1]) {
    const o = k * 0.33;
    inlay([P(o, k * 0.4, 0), P(o, k * 0.08, 0.15), P(o, -k * 0.2, 0), P(o, k * 0.08, -0.15)], lamp(5.1, 6.4), -0.07, 0.026, 0.09, 1.3);
    cord(Array.from({ length: 61 }, (_, i) => { const t = i / 60 * TAU, y = 0.27 * Math.sin(t) * (1 - 0.45 * Math.cos(t) ** 2); return [...P(o, 0.49 * Math.cos(t), y), 0.065 * k * y / 0.27]; }), 0.046);
  }
  ball([...c, 0.03], 0.04, G(7));
});

// SYMPATHETIC CHIME: a glowing tuning fork with a dark channel down its prongs, strung like a lyre from a crimson yoke
// lashed across its horned tips; its stem whipped in cord, its note rippling out from both prongs.
crest('sympatheticchime', () => {
  const Ro = 0.33, Ri = 0.2, cy = -0.06, top = 0.64, body = lamp(4.9, 6);
  const prong = k => [[k * Ro, cy], [k * Ro, top - 0.1], [k * (Ro + 0.06), top + 0.06], [k * (Ro + 0.1), top + 0.16], [k * (Ri + 0.08), top + 0.1], [k * Ri, top - 0.04], [k * Ri, cy]];
  inlay([...arc(0, cy, Ro, Math.PI, TAU, 20), ...prong(1).slice(1, -1), ...arc(0, cy, Ri, TAU, Math.PI, 16), ...prong(-1).slice(1, -1).reverse()], body, 0, 0.03, 0.1);
  inlay([[-0.055, cy - Ro + 0.03], [0.055, cy - Ro + 0.03], [0.045, -0.6], [0, -0.7], [-0.045, -0.6]], body, 0, 0.03, 0.1);
  whip([0, -0.5], [0, 1], 0.055, 4, 0.036, 0.02);
  const mid = (Ro + Ri) / 2;
  S().stroke(at([[-mid, top - 0.06], ...arc(0, cy, mid, Math.PI, TAU, 20), [mid, top - 0.06]], 0.052), 0.008, 0.008, forge);
  cord([[-Ro - 0.06, top + 0.04, 0.0], [-Ri, top + 0.02, 0.06], [Ri, top + 0.02, 0.06], [Ro + 0.06, top + 0.04, 0.0]], 0.036);
  for (const k of [-1, 1]) whip([k * mid, top + 0.03], [0.25 * k, 1], 0.1, 2, 0.05, 0.024);
  for (const x of [-0.12, -0.04, 0.04, 0.12]) thread([[x, top - 0.01], [x, cy - Math.sqrt(Ri * Ri - x * x) + 0.03]], 0.011, 6.2, 0.02);
  for (const k of [-1, 1]) {
    ball([k * (Ro + 0.1), top + 0.17, 0.02], 0.042, G(6.5));
    [[0.5, 0.36, 6], [0.62, 0.3, 5.5], [0.74, 0.24, 5]].forEach(([r, s, g]) =>
      thread(arc(0, 0.3, r, k > 0 ? -s : Math.PI - s, k > 0 ? s : Math.PI + s, 16), t => 0.006 + 0.022 * Math.sin(Math.PI * t), g));
  }
});

// MARTYR'S KNOT: a crimson hangman's noose drops from above and its loop takes the beam of a balance by the middle;
// glowing beam and pans hang level, and beneath them a cord sags pan to pan through a trefoil knot.
crest('martyrsknot', () => {
  const body = lamp(4.9, 6);
  cord([[0, 0.92, -0.02], [0, 0.6, -0.02]], 0.03);
  whip([0, 0.92], [0, 1], 0.04, 2, 0.026, 0.014);
  S().torus([0, 0.92, 0], 0.042, 0.016, bronze, { ax: frame([0, 1, 0.25]) });
  whip([0, 0.71], [0, 1], 0.056, 5, 0.05, 0.022);
  cord(Array.from({ length: 41 }, (_, i) => { const a = Math.PI / 2 + 0.2 + (TAU - 0.4) * i / 40; return [0.14 * Math.cos(a), 0.38 + 0.22 * Math.sin(a), 0.075 * Math.cos(a)]; }), 0.032);
  inlay([[-0.74, 0.2], [-0.1, 0.19], [0, 0.16], [0.1, 0.19], [0.74, 0.2], [0.74, 0.25], [0.1, 0.27], [0, 0.31], [-0.1, 0.27], [-0.74, 0.25]], body, 0, 0.03, 0.1);
  for (const k of [-1, 1]) {
    ball([k * 0.77, 0.225, 0.02], 0.045, bronze);
    const x = k * 0.6, pan = [...arc(x, -0.3, 1, Math.PI, TAU, 16).map(([u, v]) => [x + (u - x) * 0.23, -0.3 + (v + 0.3) * 0.12]), [x + 0.25, -0.28], [x - 0.25, -0.28]];
    for (const dx of [-0.2, 0, 0.2]) thread([[k * 0.66, 0.2], [x + dx, -0.28]], 0.011, 5.8, dx ? -0.02 : 0.03);
    inlay(pan, body, 0, 0.03, 0.1);
  }
  S().ball([-0.6, -0.25, 0.03], [0.04, 0.055, 0.04], blood);
  S().ball([0.6, -0.23, 0.03], [0.07, 0.07, 0.05], blood);
  for (const k of [-1, 1]) cord([[k * 0.6, -0.42], [k * 0.4, -0.5], [k * 0.2, -0.52], [k * 0.08, -0.51]], 0.026);
  cord(torusKnot(3, 2, 0.065, 0.045, [0, -0.51], -Math.PI / 2, 0.04, 120).map(([x, y, z]) => [x, y, z + 0.03]), 0.024);
});

// ---------------------------------------------------------------- props (untinted; origin on the ground, facing +Z)
// Rounded-rectangle loop hw wide and hd deep about height cy, tilted by `slope`: a band of wire round a slab.
const band = (s, cy, hw, hd, slope, r, m, cx = 0) => s.tube(Array.from({ length: 41 }, (_, i) => { const t = i / 40 * TAU, x = hw * pow(Math.cos(t), 0.3); return [cx + x, cy + slope * x, hd * pow(Math.sin(t), 0.3)]; }), r, r, m, { res: 0.012 });

// The Quarry Effigy's doll: a crude, faceless idol of flat-cut quarry stone, blindfolded and bound in glowing gold wire.
bake('effigy', 0.022, s => {
  const rough = { ...slate, b: 0.1 }, o = { rd: 0.03, bump: [0.01, 24] }, slab = (P, z, d, m = rough) => s.extrude([P], [0, 0, z], d, m, o);
  s.rock([0, 0.05, 0], [0.24, 0.06, 0.2], { ...darkStone, b: 0.04 });
  slab([[-0.15, 0.04], [-0.02, 0.04], [0, 0.14], [0.02, 0.04], [0.15, 0.04], [0.16, 0.32], [-0.16, 0.32]], 0, 0.2);
  slab(sym([[0, 0.3], [0.16, 0.3], [0.2, 0.5], [0.21, 0.6], [0.15, 0.66], [0.05, 0.68], [0, 0.68]]), 0, 0.22);
  for (const k of [-1, 1]) slab([[k * 0.2, 0.64], [k * 0.28, 0.6], [k * 0.29, 0.33], [k * 0.21, 0.34]], 0.01, 0.13);
  slab([[-0.05, 0.66], [0.05, 0.66], [0.05, 0.72], [-0.05, 0.72]], 0, 0.12);
  const head = Array.from({ length: 32 }, (_, i) => { const a = i * TAU / 32, c = pow(Math.cos(a), 0.6), q = pow(Math.sin(a), 0.6); return [0.1 * c * (q < 0 ? 1 + 0.22 * q : 1), 0.82 + 0.12 * q]; });
  slab(head, 0.005, 0.18);
  s.box([0, 0.8, 0.095], [0.012, 0.045, 0.012], rough, { rd: 0.008 });
  s.box([0, 0.86, 0.093], [0.07, 0.01, 0.01], rough, { rd: 0.006 });
  const wire = { ...gold, v: 0.62 };
  band(s, 0.835, 0.104, 0.098, 0, 0.011, wire);
  band(s, 0.77, 0.096, 0.098, -0.4, 0.009, wire);
  band(s, 0.69, 0.055, 0.065, 0, 0.009, wire);
  band(s, 0.52, 0.2, 0.116, 0.6, 0.01, wire);
  band(s, 0.52, 0.2, 0.116, -0.6, 0.01, wire);
  band(s, 0.36, 0.17, 0.116, 0, 0.01, wire);
  for (const k of [-1, 1]) for (const y of [0.56, 0.47, 0.38]) band(s, y, 0.045, 0.07, 0.25 * k, 0.008, wire, k * 0.25);
  s.torus([0, 0.52, 0.115], 0.03, 0.009, { ...gold, v: 0.9 }, { ax: upright, res: 0.012 });
}, { smooth: 1.2 });

// The Twin Waystone's far marker: a standing stone split down a zigzag seam that glows amber, a tile rune on each half.
bake('waystone', 0.026, s => {
  const rough = { ...slate, b: 0.04 }, bump = [0.01, 16];
  const L = [[-0.25, 0], [-0.26, 0.4], [-0.24, 0.7], [-0.17, 0.9], [-0.08, 1.0], [0, 1.03]];
  const R = [[0.25, 0], [0.27, 0.36], [0.25, 0.68], [0.19, 0.88], [0.1, 0.99], [0, 1.03]];
  const crack = [[0.02, 0], [-0.03, 0.18], [0.04, 0.36], [-0.03, 0.55], [0.04, 0.74], [-0.03, 0.9], [0, 1.03]];
  // Each half leans out from the seam; its rune is set in its own front face.
  const half = (P, dx, a) => {
    const U = [Math.cos(a), Math.sin(a), 0], V = [-Math.sin(a), Math.cos(a), 0], to = ([u, v], z) => [dx + U[0] * u + V[0] * v, U[1] * u + V[1] * v, z];
    s.extrude([P], [dx, 0, 0], 0.2, rough, { ax: [U, V, [0, 0, 1]], rd: 0.035, bump });
    const x = Math.sign(dx) * 0.14, y = 0.56;
    for (const z of [0.11, -0.11]) s.tube(loopOf([[x, y + 0.1], [x + 0.055, y], [x, y - 0.1], [x - 0.055, y]]).map(p => to(p, z)), 0.012, 0.012, { ...gold, v: 0.3 }, { res: 0.012 });
  };
  half([...L, ...crack.slice().reverse()], -0.035, 0.025);
  half([...crack, ...R.slice().reverse()], 0.035, -0.025);
  s.extrude([ribbon(crack, () => 0.07)], [0, 0, 0], 0.12, { ...gold, v: 0.3 });
  for (const z of [-0.1, 0.1]) s.tube(crack.map(([x, y]) => [x, y, z * 0.9]), 0.013, 0.013, { ...gold, v: 0.45 }, { res: 0.012 });
  s.rock([0.22, 0.04, 0.16], [0.08, 0.05, 0.07], darkStone);
  s.rock([-0.24, 0.03, -0.14], [0.07, 0.04, 0.06], darkStone);
  s.ball([-0.12, 0.02, 0.14], [0.12, 0.03, 0.08], moss, { res: 0.03 });
}, { smooth: 1.2 });
};
