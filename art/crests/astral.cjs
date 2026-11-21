// Astral crests, one per spell (towers.md): gold light on dark iron keylines, black eclipses, dark veined marble and
// crisp steel thorns. Motif: the ray and the eclipse.
module.exports = (kit, C) => {
const { crest, forge, shard, tone, sig, gilded, black, circ, at, loopOf, polar, line, plate, puff, ring, ball, gem, trim, blade, G, steel, S, inlay, wire, outline, grow, rot, star, pyramid } = C;
const { TAU, ember, ghost, material, finish } = kit;
const add = (p, q) => [p[0] + q[0], p[1] + q[1]];
const lerp = (p, q, t) => [p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t];
// Faceted crystal over a flat triangle: three facets rising to a peak h over its centroid, a flat back t behind it.
// Glow whose ramp stop is a function of position.
const glowAt = f => tone(sig, (nx, ny, nz, x, y) => f(x, y));
// Glow cut along the line through c in direction d into a lit facet (hi, the side toward the upper-left) and a shaded one.
const two = (c, d, lo, hi, ramp = sig) => {
  const n = [-d[1], d[0]], s = -0.6 * n[0] + 0.8 * n[1] >= 0 ? 1 : -1;
  return tone(ramp, (nx, ny, nz, x, y) => ((x - c[0]) * n[0] + (y - c[1]) * n[1]) * s > 0 ? hi : lo);
};
// A ray from its root a (half-width w) to its point b: two facets of light on a dark keyline, a white-hot ridge.
const ray = (a, b, w, lo = 4.4, hi = 5.6, z = 0, core = G(6.8), ramp = sig) => {
  inlay(outline([a, b], t => w * (1 - t) + 0.005), two(a, [b[0] - a[0], b[1] - a[1]], lo, hi, ramp), z);
  if (core) S().stroke(at([a, lerp(a, b, 0.8)], z + 0.047), w * 0.18, 0.004, core);
};
// A four-point star of light.
// An eclipse: a black disc in a burning ring, the diamond-ring flare at angle f on its rim.
const eclipse = ([x, y], r, f = 2.33, z = 0) => {
  S().ball([x, y, z], [r, r, r * 0.3], black);
  ring(r * 1.1, r * 0.115, G(6), [x, y, z]);
  const p = [x + Math.cos(f) * r * 1.06, y + Math.sin(f) * r * 1.06, z + 0.03];
  S().ball(p, r * 0.17, G(7));
  star([p[0], p[1], p[2] + 0.01], r * 0.65, G(6.5), 0.1);
};
// Annular sector about c, r0..r1 from angle a0 to a1.
const sector = (c, r0, r1, a0, a1, n = 14) => [
  ...Array.from({ length: n + 1 }, (_, i) => add(c, polar(r1, a0 + (a1 - a0) * i / n))),
  ...Array.from({ length: n + 1 }, (_, i) => add(c, polar(r0, a1 - (a1 - a0) * i / n)))];
// Dark marble veined with pale quartz.
const marble = finish('marble', material(0x05040c, 0x0b0a17, 0x151327, 0x221f38, 0x35324d, 0x524f69, 0x7d7b93));
marble.mod = (x, y, z) => 0.55 * Math.max(0, 1 - 7 * Math.abs(Math.sin(6 * x + 9 * y + 2.2 * Math.sin(7 * y - 4 * x + z * 3)))) - 0.06;

// ASTRAL: eclipse: black sun in a white-hot corona and diamond-ring flare, a forged bezel, eight burning rays and
// eight iron thorns between them.
crest('solarlens', () => {
  S().ball([0, 0, 0], [0.26, 0.26, 0.08], black);
  ring(0.285, 0.03, G(6));
  S().ball([-0.19, 0.2, 0.03], 0.045, G(7));
  for (const a of [0, Math.PI / 2]) blade([-0.19 - Math.cos(a) * 0.17, 0.2 - Math.sin(a) * 0.17, 0.04], [-0.19 + Math.cos(a) * 0.17, 0.2 + Math.sin(a) * 0.17, 0.04], 0.016, 0.5, G(6.5));
  plate([circ(0, 0, 0.42, 56), circ(0, 0, 0.32, 48).reverse()], 0.08);
  trim(loopOf(circ(0, 0, 0.42, 56)), 0.041, 0.013);
  trim(loopOf(circ(0, 0, 0.32, 48)), 0.041, 0.009);
  for (let i = 0; i < 16; i++) {
    const a = i * TAU / 16 + Math.PI / 2, card = i % 4 === 0, maj = i % 2 === 0, r1 = i === 8 ? 0.66 : card ? 0.94 : maj ? 0.7 : 0.56;
    if (maj) blade(polar(0.36, a), polar(r1, a), card ? 0.064 : 0.046, 0.16, G(4.5), G(6.5));
    else blade(polar(0.38, a, -0.01), polar(r1, a, -0.01), 0.036, 0.2, forge, steel);
    if (maj) gem(polar(0.37, a, 0.04), 0.026, G(6));
  }
});

// CORONA SWEEPER: an eclipsed lantern crowned with rays throws one great swallowtail beam to the side; the arcs it has
// swept fade behind it.
crest('coronasweeper', () => {
  const E = [-0.5, 0.14], a = 0.17, P = (r, t, z = 0) => [E[0] + Math.cos(t) * r, E[1] + Math.sin(t) * r, z];
  // Where the beam has been: each after-ray shorter and dimmer.
  [[-0.06, -0.26, 1.2, 5.1], [-0.34, -0.52, 0.98, 4.5], [-0.6, -0.76, 0.78, 3.9]].forEach(([a0, a1, r1, k]) =>
    inlay(sector(E, 0.3, r1, a1, a0), two(E, polar(1, (a0 + a1) / 2), k - 0.5, k + 0.5), -0.01));
  // The beam: wide from the lens, forked at its end.
  const B = [[0.27, -0.075], [1.39, -0.2], [1.24, 0], [1.39, 0.2], [0.27, 0.075]].map(p => add(E, rot(p, a)));
  inlay(B, two(E, polar(1, a), 5, 6.1), 0.02);
  S().stroke(at([add(E, rot([0.3, 0], a)), add(E, rot([1.17, 0], a))], 0.072), 0.026, 0.006, G(7));
  // The lantern: an eclipse in a forged bezel, crowned with rays and thorns, a steel thorn hanging below it.
  plate([circ(...E, 0.26, 40), circ(...E, 0.18, 32).reverse()], 0.08, forge, 0.02);
  for (const r of [0.26, 0.18]) line(at(loopOf(circ(...E, r, 40)), 0.062), 0.01, gilded);
  for (let i = -2; i <= 2; i++) {
    const t = Math.PI / 2 + i * 0.4, j = Math.abs(i);
    blade(P(0.24, t, 0.02), P([0.62, 0.48, 0.38][j], t, 0.02), [0.064, 0.052, 0.042][j], 0.16, G(4.6), G(6.5));
    gem(P(0.25, t, 0.06), 0.024, G(6));
  }
  for (const [t, r] of [[Math.PI / 2 + 0.2, 0.38], [Math.PI / 2 - 0.2, 0.38], [Math.PI / 2 + 0.6, 0.34], [Math.PI / 2 - 0.6, 0.34], [Math.PI, 0.42], [-Math.PI / 2, 0.68]])
    blade(P(0.25, t, 0.0), P(r, t, 0.0), t === -Math.PI / 2 ? 0.05 : 0.034, 0.2, forge, steel);
  eclipse(E, 0.16, a, 0.04);
});

// HELIOSTAT MIRROR: an octagonal speculum of black glass in a burning frame on steel gimbal pins; one ray strikes it,
// its path forks across the glass, and it leaves as two.
crest('heliostatmirror', () => {
  const O = [0, -0.04], R = 0.42, oct = r => circ(...O, r, 8, Math.PI / 8), P = (r, t) => add(O, polar(r, t));
  const tin = Math.PI, outs = [0.66, -0.66];
  for (const k of [-1, 1]) blade([O[0], O[1] + k * (R - 0.02), -0.02], [O[0], O[1] + k * 0.66, -0.02], 0.05, 0.25, forge, steel);
  plate([oct(R + 0.05)], 0.08, forge, -0.03, { rd: 0.01 });
  puff([oct(R), oct(R - 0.075).reverse()], 0.08, two(O, [1, -1], 4.5, 5.6), 0);
  plate([oct(R - 0.09)], 0.05, black, 0.0, { rd: 0.005 });
  oct(R - 0.037).forEach(p => ball([...p, 0.04], 0.022, steel));
  // A glint on the glass.
  for (const [o, l] of [[-0.2, 0.14], [-0.12, 0.08]]) S().stroke(at([P(0.2, 2.2 + o), P(0.2 + l, 1.6 + o)], 0.035), 0.009, 0.009, G(3.6));
  // The path of the light across the glass: in to the strike, forked, out to the rim.
  wire([P(R - 0.06, tin), O], 0.026, G(6.8), 0.05);
  for (const t of outs) wire([O, P(R - 0.06, t)], 0.022, G(6.5), 0.05);
  ray(P(0.9, tin), P(R + 0.03, tin), 0.11, 4.7, 5.8, 0.03);
  for (const t of outs) ray(P(R + 0.03, t), P(0.98, t), 0.095, 4.6, 5.7, 0.03);
  star([...O, 0.09], 0.13, G(7), 0.14);
  ball([...O, 0.09], 0.032, G(7));
});

// ECLIPSE MONOLITH: obelisk of dark veined marble eclipsing a light behind it, its outline burning; split by a blazing
// slit that runs up through the eclipse at its brow to a capstone of pure light.
crest('eclipsemonolith', () => {
  const y0 = -0.72, g0 = 0.045, g1 = 0.1, yb = 0.82, top = 0.98, Q = [0, 0.4], half = k => [[k * g0, y0], [k * 0.32, y0], [k * 0.22, 0.6], [k * g1, yb]];
  // The corona round its outline, on its keyline; the foot stays flat and the tip within bounds.
  const body = [[-0.32, y0], [0.32, y0], [0.22, 0.6], [0, top], [-0.22, 0.6]], rim = (d0, d1) => [d0, d1].map((d, i) => {
    const P = grow(body, d).map(([x, y]) => [x, Math.min(Math.max(y, y0), 0.97)]);
    return i ? P.reverse() : P;
  });
  plate(rim(0.09, 0.01), 0.06, forge, -0.08, { rd: 0.01 });
  puff(rim(0.065, 0.005), 0.07, two([0, 0], [0, 1], 4.9, 5.9), -0.06);
  puff([[[-g0, y0], [g0, y0], [g1, yb], [-g1, yb]]], 0.1, glowAt((x, y) => 4.9 + 0.9 * (y - y0) / 1.5 + 1.9 * Math.max(0, 1 - Math.abs(x) / 0.035)), -0.02);
  for (const k of [-1, 1]) {
    const L = half(k);
    plate([k < 0 ? L : L.slice().reverse()], 0.12, marble, 0, { rd: 0.02 });
  }
  puff([[[-g1, yb - 0.01], [g1, yb - 0.01], [0, top - 0.01]]], 0.1, two([0, yb], [0, 1], 5.6, 6.6), 0.0);
  S().stroke(at([[0, y0 + 0.04], [0, top - 0.08]], 0.06), 0.012, 0.016, G(7));
  for (let i = 0; i < 8; i++) if (i % 4 !== 2) {
    const t = i * TAU / 8, r1 = i % 2 ? 0.28 : 0.31;
    blade([Q[0] + Math.cos(t) * 0.18, Q[1] + Math.sin(t) * 0.18, 0.08], [Q[0] + Math.cos(t) * r1, Q[1] + Math.sin(t) * r1, 0.08], i % 2 ? 0.032 : 0.04, 0.2, G(4.6), G(6.5));
  }
  eclipse(Q, 0.17, 2.33, 0.09);
});

// CHROMATIC PRISM: faceted crystal pyramid struck on its brow by a white ray; from its base the light spreads in two
// wide wings, ember and ice, with a gold drop between them.
crest('chromaticprism', () => {
  const tri = [[0, 0.58], [-0.36, 0.02], [0.36, 0.02]], F = [0, 0], h = 0.2, cy = 0.62 / 3;
  [[ember, 0, 1, 2, -1], [ghost, 0, 1, 2, 1]].forEach(([m, lo, hi, core, k]) => {
    const mid = -Math.PI / 2 + k * 1.3;
    inlay(sector(F, 0.12, 0.9, mid - 0.2, mid + 0.2), two(F, polar(1, mid), lo, hi, m), -0.02);
    S().stroke(at([add(F, polar(0.16, mid)), add(F, polar(0.85, mid))], 0.027), 0.006, 0.02, tone(m, () => core));
  });
  ray(F, [0, -0.5], 0.075, 4.6, 5.8, -0.02, G(7));
  plate([grow(tri, 0.045)], 0.1, forge, -0.03);
  line(at(loopOf(grow(tri, 0.045)), 0.022), 0.011, steel);
  pyramid(tri, h, 0.006, shard(2.2, 6.8), 0.03);
  for (const [x, y] of tri) S().stroke([[x, y, 0.05], [0, cy, 0.03 + h]], 0.008, 0.004, G(6.8));
  ray([-0.6, 0.85], [-0.12, 0.4], 0.05, 6, 6.8, 0.06, G(7));
  star([-0.1, 0.39, 0.12], 0.13, G(7), 0.14);
});
};
