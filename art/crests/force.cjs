// Force crests, one per spell (towers.md): magenta mass on dark iron keylines over black void, trimmed in obsidian
// steel. Motif: the orbit and the vector (rings, orbit ellipses, heavy arrowheads).
module.exports = (kit, { crest, forge, sig, tone, shard, crystal, at, loopOf, circ, plate, puff, ring, ball, black, G, S, outline, grow, frame, inlay, wire }) => {
const { TAU, obsidian } = kit;
// Arc of radius r about (cx, cy) from angle a0 to a1, n points inclusive.
const arc = (cx, cy, r, a0, a1, n = 24) => Array.from({ length: n }, (_, i) => [cx + Math.cos(a0 + (a1 - a0) * i / (n - 1)) * r, cy + Math.sin(a0 + (a1 - a0) * i / (n - 1)) * r]);
const p2 = (r, a, c = [0, 0]) => [c[0] + Math.cos(a) * r, c[1] + Math.sin(a) * r];
const go = (p, a, d) => [p[0] + Math.cos(a) * d, p[1] + Math.sin(a) * d];
// Notched arrowhead, tip at p pointing along angle a, length l, half-width w.
const arrow = (p, a, l, w, notch = 0.4) => {
  const b = go(p, a + Math.PI, l);
  return [p, go(b, a - Math.PI / 2, w), go(p, a + Math.PI, l * (1 - notch)), go(b, a + Math.PI / 2, w)];
};
// A heavy arrowhead on its keyline, a white-hot spine down its middle.
const head = (p, a, l, w, k = 5.4, z = 0) => {
  inlay(arrow(p, a, l, w), G(k), z);
  S().stroke(at([go(p, a + Math.PI, l * 0.62), go(p, a + Math.PI, l * 0.12)], z + 0.08), t => 0.014 * (1 - 0.6 * t), 0.004, G(6.9));
};
// Lens-shaped band along an arc: thickest mid-way, pointed at both ends.
const crescent = (c, r, a0, a1, w, n = 28) => outline(arc(c[0], c[1], r, a0, a1, n), t => 0.004 + w * Math.sin(Math.PI * t) ** 0.7);
// A white-hot thread along the middle of a form.
const core = (sp, w, z = 0.08) => S().stroke(at(sp, z), t => 0.003 + w * Math.sin(Math.PI * t) ** 0.8, 0, G(6.9));
// A void eye: black heart in a burning rim, bound in obsidian.
const eye = (c, r, rim = G(6.5)) => {
  S().ball([c[0], c[1], 0], [r, r, r * 0.5], black);
  ring(r + 0.012, r * 0.16 + 0.006, rim, [c[0], c[1], 0]);
  ring(r + 0.045, r * 0.14 + 0.008, obsidian, [c[0], c[1], -0.01]);
};

// SINGULARITY WELL: a black well whose arms of magenta light wind into a white-hot horizon, twin halos crossing
// round it, an orbit ring bezelled in obsidian and four heavy arrowheads driving in from the corners.
crest('singularitywell', () => {
  const C = [0, 0.16];
  S().ball([...C, -0.05], [0.6, 0.6, 0.03], black, { res: 0.03 });
  const disc = tone(sig, (nx, ny, nz, x, y) => 6.9 - 5 * Math.max(0, Math.hypot(x - C[0], y - C[1]) - 0.2));
  for (let i = 0; i < 5; i++) {
    const a0 = i * TAU / 5 + 0.3;
    S().stroke(at(Array.from({ length: 22 }, (_, j) => { const t = j / 21; return p2(0.56 - 0.36 * t, a0 + 2.3 * t, C); }), 0), t => 0.005 + 0.05 * t ** 1.3, 0.004, disc);
  }
  eye(C, 0.19, G(6.8));
  wire(loopOf(circ(...C, 0.6, 72)), () => 0.017, G(5.4), 0.01);
  ring(0.645, 0.022, obsidian, [...C, 0]);
  for (let i = 0; i < 4; i++) head(p2(0.63, i * TAU / 4 + TAU / 8, C), i * TAU / 4 + TAU / 8 + Math.PI, 0.3, 0.21, 5.4, 0.02);
  for (const k of [-1, 1]) {
    const u = [Math.SQRT1_2, k * Math.SQRT1_2, 0], v = [-k * 0.42, 0.42, 0.8], lv = Math.hypot(...v);
    const orbit = Array.from({ length: 61 }, (_, i) => { const t = i / 60 * TAU; return u.map((_, j) => [C[0], C[1], 0][j] + 0.44 * (Math.cos(t) * u[j] + Math.sin(t) * v[j] / lv)); });
    S().stroke(orbit, 0.013, 0.013, G(6.2));
    S().ball(orbit[k > 0 ? 12 : 42], 0.034, G(7));
  }
});

// GALE BELLOWS: a void vent fletched with obsidian vanes fires a fan of pressure fronts downrange, two arrows flaring
// at its edges.
crest('galebellows', () => {
  const O = [-0.5, 0.1], A = 0.5;
  for (const a of [Math.PI - 0.8, Math.PI, Math.PI + 0.8]) {
    const fin = outline([p2(0.17, a, O), p2(0.44, a, O)], t => 0.06 * (1 - t) ** 0.8 + 0.006);
    plate([grow(fin, 0.022)], 0.06, forge, -0.03, { rd: 0.01 });
    puff([fin], 0.1, obsidian);
    S().stroke(at([p2(0.2, a, O), p2(0.38, a, O)], 0.055), t => 0.012 * (1 - t) + 0.003, 0, G(4.8));
  }
  for (const k of [-1, 1]) {
    const a = k * A, end = p2(1.2, a, O);
    const wall = [p2(0.24, a, O), go(end, a, 0.06)];
    inlay(outline(wall, t => 0.012 + 0.014 * t), G(5), -0.01, { key: 0.02, h: 0.07 });
    core(wall, 0.008, 0.07);
    head(go(end, a, 0.22), a, 0.25, 0.13, 5.2);
  }
  [[0.36, 0.04, 6.1], [0.64, 0.052, 5.6], [0.95, 0.062, 5.1], [1.28, 0.072, 4.7]].forEach(([r, w, k]) => {
    const s = A - 0.08 - 0.03 * r;
    inlay(crescent(O, r, -s, s, w), G(k), 0.01);
    core(arc(...O, r, -s * 0.7, s * 0.7, 12), w * 0.22, 0.09);
  });
  eye(O, 0.16, G(6.6));
});

// GRAVITY ANCHOR: a void eye at its head, an obsidian stock, a shank of force bearing chevrons down through two dragged
// rune rings to heavy barbed flukes and a downward arrowhead.
crest('gravityanchor', () => {
  eye([0, 0.77], 0.1, G(6.5));
  const shank = outline([[0, 0.64], [0, -0.4]], t => 0.04 + 0.03 * t);
  inlay(shank, G(5.1));
  for (const y of [0.32, 0.04, -0.24]) S().stroke(at([[-0.045, y + 0.05], [0, y], [0.045, y + 0.05]], 0.09), 0.013, 0.013, G(6.9));
  const stock = outline([[-0.28, 0.54], [0.28, 0.54]], () => 0.028);
  puff([stock], 0.1, obsidian, 0.02);
  for (const k of [-1, 1]) ball([k * 0.3, 0.54, 0.03], 0.045, G(6.4));
  const flukes = arc(0, 0.12, 0.58, -Math.PI + 0.6, -0.6, 30);
  inlay(outline(flukes, t => 0.016 + 0.07 * Math.sin(Math.PI * t) ** 0.8), G(5.1), 0.01);
  core(flukes.slice(5, -5), 0.018, 0.09);
  for (const k of [-1, 1]) { const a = Math.PI / 2 - k * 0.6; head(go(flukes[k < 0 ? 0 : 29], a, 0.14), a - k * 0.02, 0.24, 0.13, 5.4, 0.02); }
  head([0, -0.66], -Math.PI / 2, 0.3, 0.18, 5.5, 0.03);
  for (const [y, R] of [[0.34, 0.22], [0.08, 0.32]]) {
    S().torus([0, y - 0.022, -0.03], R, 0.03, forge, { ax: frame([0, 0.95, 0.3]), res: 0.024 });
    ring(R, 0.02, G(6.1), [0, y, 0], frame([0, 0.95, 0.3]));
  }
});

// ORBITAL SLING: three sickle arms spun out from an amethyst hub, orbit lines trailing their points; one has just
// slung a white-hot foe off its point.
crest('orbitalsling', () => {
  const c = [0, 0.1];
  for (let i = 0; i < 3; i++) {
    const a0 = i * TAU / 3 + 1.6, P = t => p2(0.12 + 0.56 * t, a0 - 1.8 * t ** 0.85, c);
    const sp = Array.from({ length: 26 }, (_, j) => P(j / 25));
    inlay(outline(sp, t => 0.008 + 0.1 * Math.sin(Math.PI * (0.12 + 0.88 * t)) ** 0.8), G(5.3));
    core(sp.slice(5, -5), 0.018, 0.09);
    const e = P(1), ea = Math.atan2(e[1] - c[1], e[0] - c[0]);
    wire(arc(...c, 0.7, ea - 0.2, ea - 0.85, 12), t => 0.004 + 0.016 * (1 - t) ** 0.7, G(4.6), -0.01);
    if (i === 0) {
      const d = ea + Math.PI / 2 + 0.15, o = go(e, d, 0.26);
      inlay(outline([go(e, d, 0.05), o], t => 0.004 + 0.045 * t ** 1.2), G(5.9), 0.02, { key: 0.02, h: 0.06 });
      ball([...o, 0.06], 0.085, G(6.3));
      ball([...o, 0.12], 0.042, G(7));
    }
  }
  ring(0.13, 0.02, obsidian, [...c, 0]);
  crystal([c[0], c[1] - 0.22], [c[0], c[1] + 0.26], 0.13, 0.1, 0.47, shard(4, 6.8, sig));
});

// AETHER TROUGH: a V channel of force whose rims curl into cloud scrolls; mist is drawn down it in tightening orbit
// rings into a white-hot knot.
crest('aethertrough', () => {
  const knot = [0, -0.34];
  for (const k of [-1, 1]) {
    const scroll = Array.from({ length: 16 }, (_, i) => { const t = i / 15, a = -Math.PI / 2 - 1.6 * Math.PI * (1 - t), r = 0.04 + 0.15 * t; return [k * (0.68 + Math.cos(a) * r), 0.62 + Math.sin(a) * r]; });
    const s = scroll[15], sp = [...scroll, ...Array.from({ length: 10 }, (_, i) => { const t = (i + 1) / 10; return [s[0] + (k * 0.1 - s[0]) * t, s[1] + (knot[1] + 0.02 - s[1]) * t]; })];
    inlay(outline(sp, t => t < 0.6 ? 0.012 + 0.05 * (t / 0.6) ** 0.7 : 0.062 - 0.03 * (t - 0.6) / 0.4), G(5.2));
    core(sp.slice(15, -1), 0.016, 0.09);
  }
  [[0.46, 0.5], [0.2, 0.35], [-0.04, 0.2]].forEach(([y, R], i) => {
    S().torus([0, y - 0.025, -0.03], R, 0.028, forge, { ax: frame([0, 0.95, 0.3]), res: 0.024 });
    S().torus([0, y, 0], R, 0.02 - 0.003 * i, G(5.6 + 0.4 * i), { ax: frame([0, 0.95, 0.3]) });
  });
  ring(0.15, 0.018, G(6.2), [...knot, 0.04], frame([0, 0.94, 0.34]));
  ring(0.085, 0.02, obsidian, [...knot, -0.02]);
  ball([...knot, 0.06], 0.06, G(7));
  ball([0, -0.54, 0.03], [0.035, 0.05, 0.035], G(6.8));
});
};
