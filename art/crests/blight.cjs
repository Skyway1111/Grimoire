// Blight crests, one per spell (towers.md): acid-green rot on dark iron keylines, trimmed in bone. Motif: the drip and
// the thorned tendril.
module.exports = (kit, C) => {
const { crest: crest0, forge, sig, tone, bez, circ, at, puff, ball, G, S, outline, grow, wire } = C;
const { TAU, bake, bark, toxic, material, finish } = kit;
const crest = (name, draw) => crest0(name, draw, 0.02);
// Bone holds its own light, lit from the upper left (a glow ramp whose top is not grey keeps its colour on a tinted crest).
const ivory = tone(kit.glow(0x1a1612, 0x3a332b, 0x655a4b, 0x948670, 0xbfb196, 0xddd2b8, 0xf2ead6), (nx, ny, nz) => 2.6 + 1.7 * Math.max(0, 0.4 * ny - 0.3 * nx + 0.8 * Math.abs(nz)));
const P2 = (r, a, c = [0, 0]) => [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r];
// Forms on keylines traced in charred iron; a list of forms flows into one.
const inlay = (P, m, z = 0, key = 0.022, h = 0.09) => C.inlay(P, m, z, { key, h, traced: true, ink: forge });
// A drop: round at c, drawn up to its point L above.
const tear = (c, r, L = 2.4 * r, n = 24) => { const a = Math.acos(r / L); return [[c[0], c[1] + L], ...Array.from({ length: n + 1 }, (_, i) => P2(r, Math.PI / 2 + a + (TAU - 2 * a) * i / n, c))]; };
// A glowing drop on its keyline, a white-hot glint in its belly.
const drip = (c, r, k = 5.8, z = 0.02) => { inlay(tear(c, r), G(k), z, 0.02, 0.07 + r); ball([c[0] - r * 0.3, c[1] + r * 0.05, z + 0.03 + r * 0.4], r * 0.28, G(7)); };
// A thorned tendril: spine sp at half-width w(t), thorns [t, side (1 left of its way, -1 right), length, base in steps] raked toward its tip.
const tendril = (sp, w, thorns = []) => {
  const n = sp.length, P = outline(sp, w), sides = [P.slice(0, n), P.slice(n).reverse()];
  const edge = sides.map((E, s) => {
    const out = [];
    for (let i = 0; i < n; i++) {
      out.push(E[i]);
      const th = thorns.find(([t, k]) => (k > 0) === (s === 0) && Math.round(t * (n - 1)) === i);
      if (!th || i + 2 >= n) continue;
      const [, k, len, b = 2] = th, q = E[i + b], dx = q[0] - E[i][0], dy = q[1] - E[i][1], l = Math.hypot(dx, dy);
      out.push([(E[i][0] + q[0]) / 2 - dy / l * k * len + dx / l * len * 0.6, (E[i][1] + q[1]) / 2 + dx / l * k * len + dy / l * len * 0.6]);
      i += b - 1;
    }
    return out;
  });
  return [...edge[0], ...edge[1].reverse()];
};
const taper = (w, end = 0.1) => t => w * (1 - (1 - end) * t) + 0.004;
const cat = (...segs) => segs.reduce((a, s) => [...a, ...s.slice(a.length ? 1 : 0)], []);
// An arc about c from angle a0 through `turn` radians, its radius r0 shrinking by `shrink` on the way.
const curl = (c, r0, a0, turn, shrink, n) => Array.from({ length: n }, (_, i) => { const t = i / (n - 1), a = a0 + turn * t, r = r0 * (1 - shrink * t); return [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r]; });
// Outline of a billow: the union of discs [x, y, r], traced by rays from c (which must see all of its edge).
const billow = (c, discs, n = 200) => Array.from({ length: n }, (_, i) => {
  const d = [Math.cos(i * TAU / n), Math.sin(i * TAU / n)], t = Math.max(...discs.map(([x, y, r]) => {
    const px = c[0] - x, py = c[1] - y, b = px * d[0] + py * d[1], q = b * b - px * px - py * py + r * r;
    return q < 0 ? 0 : Math.sqrt(q) - b;
  }));
  return [c[0] + d[0] * t, c[1] + d[1] * t];
});

// OOZE TRENCH: a gnarled bough of glowing rot arching over like a crook, bone thorns along its back, weeping strands of
// ooze from its underside that bead into drops and fall.
crest('oozetrench', () => {
  const sp = cat(bez([-0.5, -0.66], [-0.8, 0.02], [-0.52, 0.8], [-0.02, 0.8], 16), bez([-0.02, 0.8], [0.42, 0.8], [0.78, 0.62], [0.8, 0.14], 14))
    .map(([x, y], i) => [x + 0.01 * Math.sin(i * 2.3), y + 0.01 * Math.cos(i * 1.7)]);
  const n = sp.length, knot = t => 1 + [0.16, 0.4, 0.66].reduce((s, k) => s + 0.3 * Math.exp(-(((t - k) / 0.035) ** 2)), 0);
  const w = t => (0.07 * (1 - 0.72 * t) + 0.014) * knot(t), on = u => sp[Math.round(u * (n - 1))];
  // bone thorns along its back, raked toward its tip, their roots under it
  for (const u of [0.1, 0.24, 0.4, 0.56, 0.72, 0.86]) {
    const i = Math.round(u * (n - 1)), p = sp[i], q = sp[i + 1], dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy), o = [-dy / l, dx / l], h = w(u) + 0.13 * (1 - 0.4 * u), b = 0.055;
    inlay([[p[0] - dx / l * b, p[1] - dy / l * b], [p[0] + o[0] * h + dx / l * 0.05, p[1] + o[1] * h + dy / l * 0.05], [p[0] + dx / l * b, p[1] + dy / l * b]], ivory, -0.03, 0.02, 0.07);
  }
  const strands = [[0.3, 0.3], [0.42, 0.5], [0.54, 0.66], [0.67, 0.44], [0.8, 0.2]].map(([u, len]) => {
    const p = on(u), m = 12;
    return Array.from({ length: m }, (_, i) => [p[0] + 0.012 * Math.sin(i * 0.9 + u * 9), p[1] - 0.02 - len * i / (m - 1)]);
  });
  inlay([tendril(sp, w), ...strands.map(s => outline(s, t => 0.05 * (1 - t) ** 1.3 + 0.016))], [G(4.9), ...strands.map(() => G(5.4))], 0);
  wire(sp.slice(1, -2), t => 0.013 * (1 - 0.5 * t), G(6.4), 0.05);
  strands.forEach((s, i) => drip([s[s.length - 1][0], s[s.length - 1][1] - 0.035], [0.045, 0.055, 0.062, 0.055, 0.048][i]));
  drip([0.8, -0.2], 0.07, 6);
  drip([on(0.54)[0], -0.48], 0.05);
});

// PLAGUE CENSER: a pierced bone orb hung on a thorned bone stem before the billowing bank of plague it breathes, the
// cloud raining drops.
crest('plaguecenser', () => {
  const O = [0, -0.1], R = 0.27;
  const discs = [[0, 0.3, 0.17], [0.25, 0.25, 0.16], [0.47, 0.16, 0.14], [0.64, 0.04, 0.1], [0, -0.02, 0.22], [0.3, -0.06, 0.18], [0.53, -0.12, 0.12]];
  inlay(billow([0, 0.04], [...discs, ...discs.map(([x, y, r]) => [-x, y, r])]), tone(sig, (nx, ny) => 5 + 0.9 * ny), -0.06, 0.022, 0.14);
  for (const [x, y, r] of [[0.4, -0.36, 0.042], [0.6, -0.3, 0.032]]) for (const k of [-1, 1]) drip([k * x, y], r, 5.6, -0.04);
  // the orb: bone, pierced in a rosette, the light burning through
  inlay(circ(...O, R, 56), ivory, 0.04, 0.024, 0.24);
  for (const [r, a, s] of [[0, 0, 0.07], ...Array.from({ length: 6 }, (_, i) => [0.18, Math.PI / 2 + i * TAU / 6, 0.045])]) {
    const p = P2(r, a, O), f = Math.sqrt(1 - (r / R) ** 2);
    S().ball([...p, 0.04 + 0.12 * f], [s * (0.6 + 0.4 * f) + 0.018, s + 0.018, 0.02], forge);
    S().ball([...p, 0.06 + 0.12 * f], [s * (0.6 + 0.4 * f), s, 0.02], G(r ? 6 : 6.6));
  }
  // the bone stem it hangs from, thorned, a ring at its head; a bone point beneath, dripping
  C.ring(0.06, 0.036, forge, [0, 0.84, -0.02]);
  C.ring(0.06, 0.022, ivory, [0, 0.84, 0]);
  inlay(tendril([[0, 0.78], [0.015, 0.6], [-0.01, 0.4], [0, O[1] + R - 0.02]], t => 0.026 + 0.01 * t, [[0.25, 1, 0.06, 1], [0.55, -1, 0.06, 1]]), ivory, 0.02, 0.02, 0.08);
  inlay(tendril([[0, O[1] - R + 0.02], [0, O[1] - R - 0.1]], t => 0.04 * (1 - t) + 0.002), ivory, 0.02, 0.02, 0.08);
  drip([0, -0.54], 0.05);
});

// SPORE POD: an onion bulb of glowing gores split by dark seams, its tip crowned in bone thorns and flinging an arc of
// spores, a tuft of bone roots beneath.
crest('sporepod', () => {
  const y0 = -0.32, y1 = 0.56, w = y => { const t = Math.min(1, Math.max(0, (y - y0) / (y1 - y0))); return 0.5 * Math.sin(Math.PI * t ** 0.78) ** 0.9; };
  const ys = Array.from({ length: 31 }, (_, i) => y0 + (y1 - y0) * i / 30), seams = [-1, -0.6, -0.2, 0.2, 0.6, 1];
  for (let i = 0; i < 5; i++) {
    const s0 = seams[i] + 0.035, s1 = seams[i + 1] - 0.035;
    inlay([...ys.map(y => [s0 * w(y), y]), ...ys.slice().reverse().map(y => [s1 * w(y), y])], tone(sig, (nx, ny, nz) => 4.8 + 1.4 * Math.max(0, nz) ** 3), 0, 0.016, [0.16, 0.26, 0.3, 0.26, 0.16][i]);
  }
  // the crowned tip, and the spores flung from it
  inlay([0.45, 1.0, 1.57, 2.14, 2.69].map((a, i) => { const c = [0, y1 - 0.08], L = i % 2 ? 0.2 : 0.15; return [P2(0.06, a - 0.3, c), P2(L, a, c), P2(0.06, a + 0.3, c)]; }), ivory, 0.02, 0.02, 0.06);
  for (const [a, r, s] of [[1.57, 0.3, 0.036], [1.12, 0.24, 0.03], [2.02, 0.24, 0.03], [0.74, 0.3, 0.022], [2.4, 0.3, 0.022], [1.3, 0.37, 0.018], [1.84, 0.37, 0.018]])
    inlay(circ(...P2(r, a, [0, y1]), s, 18), G(6), 0.02, 0.018, 0.06);
  ball([0, y1 - 0.02, 0.07], 0.04, G(7));
  // the root fan
  for (let i = 0; i < 9; i++) {
    const a = -Math.PI / 2 + (i - 4) * 0.33, L = 0.38 - 0.008 * Math.abs(i - 4), s = Array.from({ length: 14 }, (_, j) => {
      const t = j / 13, o = 0.022 * Math.sin(t * 8 + i * 1.7) * t;
      return [(i - 4) * 0.022 + Math.cos(a) * L * t - Math.sin(a) * o, y0 - 0.02 + Math.sin(a) * L * t * 0.85 + Math.cos(a) * o];
    });
    inlay(outline(s, taper(0.016, 0)), ivory, -0.03, 0.018, 0.05);
  }
  puff([[[-0.15, y0 + 0.05], [0.15, y0 + 0.05], [0.1, y0 - 0.04], [-0.1, y0 - 0.04]]], 0.08, forge, 0.03);
});

// VITRIOL VAT: a glass retort brimming with acid, clasped in thorned bone, leaning its long neck over to let fall one
// fat burning drop.
crest('vitriolvat', () => {
  const O = [-0.3, -0.24], R = 0.38, nw = t => 0.1 * (1 - 0.68 * t) + 0.018;
  const neck = bez([-0.16, 0.04], [-0.02, 0.72], [0.44, 0.9], [0.74, 0.4], 20);
  // dark glass, lit along its rims, a glint high on its shoulder
  inlay([outline(neck, nw), circ(...O, R, 56)], G(1.6), 0, 0.022, 0.2);
  const rim = outline(neck, t => nw(t) - 0.016);
  for (const L of [rim.slice(0, 20), rim.slice(20)]) S().stroke(at(L.filter(([x, y]) => Math.hypot(x - O[0], y - O[1]) > R - 0.01), 0.1), 0.009, 0.009, G(5));
  S().stroke(at(circ(...O, R - 0.016, 56, 1.45, TAU + 0.75), 0.1), 0.01, 0.01, G(5));
  S().stroke(at(circ(...O, R * 0.8, 12, 1.9, 2.7), 0.12), 0.02, 0.008, G(6.8));
  const surf = O[1] + 0.06, acid = circ(...O, R * 0.84, 56).filter(([, y]) => y < surf);
  inlay([...acid, [acid[acid.length - 1][0], surf], [acid[0][0], surf]], tone(sig, (nx, ny, nz, x, y) => 4.8 + 1.8 * Math.max(0, 1 + (y - surf) / 0.1)), 0.08, 0.014, 0.12);
  for (const [x, y, r] of [[-0.12, -0.14, 0.03], [0.07, -0.3, 0.022], [-0.04, -0.02, 0.018]]) ball([O[0] + x, O[1] + y, 0.15], r, G(7));
  ball([...P2(R * 0.72, 2.2, O), 0.12], 0.026, G(7));
  // the bone clasp: a collar where the neck leaves the bulb, thorned tendrils gripping the bulb from it; a bone lip
  const band = (p, q, w) => { const dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy), n = [-dy / l * w, dx / l * w]; return [[p[0] + n[0], p[1] + n[1]], [q[0] + n[0], q[1] + n[1]], [q[0] - n[0], q[1] - n[1]], [p[0] - n[0], p[1] - n[1]]]; };
  inlay([band(neck[1], neck[3], 0.14),
    tendril(curl(O, R + 0.02, 1.25, 2.3, 0.08, 20), taper(0.036, 0), [[0.35, 1, 0.07, 2], [0.7, 1, 0.06, 2]]),
    tendril(curl(O, R + 0.02, 0.95, -1.9, 0.08, 16), taper(0.034, 0), [[0.45, -1, 0.07, 2]])], ivory, 0.1, 0.02, 0.09);
  inlay(band(neck[17], neck[19], 0.06), ivory, 0.06, 0.02, 0.08);
  // the drop, and the bead forming behind it
  drip([0.76, 0.28], 0.035);
  drip([0.76, -0.2], 0.12, 6);
});

// PUTREFACTION NEEDLE: a long green needle driven down through a bone ribcage, the rot glowing within, its point dripping.
crest('putrefactionneedle', () => {
  inlay([...bez([0, 0.6], [0.5, 0.56], [0.5, -0.2], [0, -0.52], 18), ...bez([0, -0.52], [-0.5, -0.2], [-0.5, 0.56], [0, 0.6], 18).slice(1, -1)], tone(sig, (nx, ny, nz, x, y) => 5.4 - 1.2 * Math.hypot(x, y - 0.06) / 0.5), -0.08, 0.02, 0.08);
  [[0.5, 0.36, 0.2], [0.32, 0.5, 0.26], [0.12, 0.56, 0.3], [-0.08, 0.5, 0.28], [-0.26, 0.38, 0.22]].forEach(([y, wd, dr]) => {
    for (const k of [-1, 1]) {
      const s = cat(bez([k * 0.03, y], [k * wd * 0.7, y + 0.1], [k * wd * 1.12, y - dr * 0.25], [k * wd, y - dr], 12), bez([k * wd, y - dr], [k * wd * 0.95, y - dr - 0.05], [k * wd * 0.8, y - dr - 0.05], [k * wd * 0.76, y - dr + 0.02], 5));
      inlay(tendril(s, taper(0.03, 0.3), [[0.5, -k, 0.05, 2]]), ivory, 0, 0.02, 0.08);
    }
  });
  // the needle: an eye at its head, a white-hot core down its length
  inlay([[0, 0.94], [0.05, 0.86], [0.044, 0.6], [0, -0.56], [-0.044, 0.6], [-0.05, 0.86]], G(5.6), 0.06, 0.024, 0.1);
  puff([[[0, 0.88], [0.016, 0.84], [0.016, 0.72], [0, 0.68], [-0.016, 0.72], [-0.016, 0.84]]], 0.12, forge, 0.1);
  S().stroke(at([[0, 0.62], [0, -0.44]], 0.12), 0.012, 0.003, G(7));
  drip([0, -0.63], 0.045);
});

// SPORE POD prop: a ribbed, glowing bulb on a knot of roots, origin at the ground. Grows from 0.35 to full size in game.
const flesh = finish('wax', material(0x140a1e, 0x2a1232, 0x461d46, 0x66305a, 0x8a4c6c, 0xb3767e));
bake('spore_pod', 0.02, s => {
  C.use(s);
  const H = 0.55, base = 0.06, w = t => 0.19 * Math.sin(Math.PI * Math.min(1, t) ** 0.75) ** 0.9 + 0.012;
  s.lathe([0, base, 0], H - base - 0.03, w, flesh);
  const rib = C.tone(toxic, (nx, ny, nz, x, y) => 0.6 + 2.2 * ((y - base) / (H - base)) ** 1.5);
  for (let i = 0; i < 8; i++) {
    const a = i * TAU / 8, pts = Array.from({ length: 14 }, (_, j) => { const t = 0.05 + 0.88 * j / 13, r = w(t) + 0.006; return [Math.cos(a) * r, base + t * (H - base - 0.03), Math.sin(a) * r]; });
    s.tube(pts, t => 0.014 + 0.012 * Math.sin(Math.PI * t), 0.008, rib);
  }
  s.ball([0, H - 0.03, 0], [0.04, 0.03, 0.04], { ...toxic, v: 0.9 });
  for (let i = 0; i < 7; i++) {
    const a = i * TAU / 7 + 0.4, c = Math.cos(a), sn = Math.sin(a), r = 0.22 + 0.06 * (i % 2);
    s.tube([[c * 0.05, base + 0.02, sn * 0.05], [c * 0.13, 0.05, sn * 0.13], [c * (r - 0.05), 0.02, sn * (r - 0.05)], [c * r + sn * 0.03, 0.0, sn * r - c * 0.03]], 0.03, 0.01, bark);
  }
  s.ball([0, base, 0], [0.12, 0.055, 0.12], bark);
});
};
