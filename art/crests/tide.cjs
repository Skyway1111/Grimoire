// Tide crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// TIDE BASIN: forged crescent moon carrying a breaking wave whose crest curls over a pearl.
crest('tidebasin', () => {
  const outer = circ(-0.04, 0.06, 0.6, 72), C = [0.2, 0.15], R = 0.46, inside = ([x, y]) => Math.hypot(x - C[0], y - C[1]) < R;
  const k0 = outer.findIndex((p, i) => !inside(p) && inside(outer[(i + 71) % 72]));
  const arcO = Array.from({ length: 72 }, (_, i) => outer[(k0 + i) % 72]).filter(p => !inside(p));
  const ang = p => Math.atan2(p[1] - C[1], p[0] - C[0]), a0 = ang(arcO[arcO.length - 1]), a1 = ang(arcO[0]);
  const arcI = Array.from({ length: 30 }, (_, i) => { const a = a0 - ((a0 - a1 + TAU) % TAU) * i / 29; return [C[0] + Math.cos(a) * R, C[1] + Math.sin(a) * R]; });
  plate([[...arcO, ...arcI.slice(1, -1)]], 0.1);
  trim(arcO, 0.052);
  const T = arcO[0], cc = [T[0] - 0.04, T[1] - 0.16], s0 = Math.atan2(T[1] - cc[1], T[0] - cc[0]);
  const curl = Array.from({ length: 24 }, (_, i) => { const t = i / 23, a = s0 - t * 5.4, r = 0.17 * (1 - 0.75 * t); return [cc[0] + Math.cos(a) * r, cc[1] + Math.sin(a) * r]; });
  tube(at(curl, 0), t => 0.05 * (1 - t) + 0.01, 0, forge);
  const crest_ = [...arcI.map(([x, y]) => [C[0] + (x - C[0]) * 1.06, C[1] + (y - C[1]) * 1.06]).slice(2, -2), ...curl];
  for (const z of [0.05, -0.05]) tube(at(crest_, z), t => 0.014 + 0.03 * Math.sin(Math.PI * Math.min(1, t * 1.6)), 0.006, G(5.5));
  for (const a of [2.25, 3.05, 3.85]) {
    const o = [-0.04 + Math.cos(a) * 0.6, 0.06 + Math.sin(a) * 0.6], c = [o[0] + Math.cos(a) * 0.09, o[1] + Math.sin(a) * 0.09];
    line(Array.from({ length: 16 }, (_, j) => { const t = j / 15, f = a + Math.PI - t * 4.8, r = 0.09 * (1 - 0.6 * t); return [c[0] + Math.cos(f) * r, c[1] + Math.sin(f) * r]; }), 0.024, gilded, 0.008);
  }
  const pearl = [0.249, -0.042, 0];
  S().ball(pearl, [0.116,0.134,0.098], { ...nacre, mod: (x,y,z) => 0.09 * Math.sin(y*45 + x*23 + 1.8*Math.sin(14*z)) }, { res: 0.009 });
  for (let j = 0; j < 3; j++) {
    const a = -Math.PI/2 + j*TAU/3;
    const tip = [pearl[0]+0.092*Math.cos(a), pearl[1]+0.119*Math.sin(a), 0.043];
    line([[pearl[0]+0.153*Math.cos(a),pearl[1]+0.174*Math.sin(a),-0.012],tip,[tip[0]-0.012*Math.cos(a),tip[1]-0.012*Math.sin(a),0.062]], 0.011, gilded, 0.003);
  }
  line(loopOf(circ(pearl[0], pearl[1], 0.167, 36)), 0.012);
  trim(circ(-0.04, 0.06, 0.5, 72).filter(([x, y]) => Math.hypot(x - C[0], y - C[1]) > R + 0.08 && y > -0.38), 0.054, 0.011);
  for (const [x, y, r] of [[0.18, -0.36, 0.035], [0.32, -0.46, 0.025]]) S().ball([x, y, 0], [r, r * 1.35, r], G(5.5));
});

// Heraldic water: a wavy band between y0 (troughs) and y0 + h (crests), n waves across [x0, x1].
const wavy = (x0, x1, y0, h, n, steps = 48) => Array.from({ length: steps }, (_, i) => { const t = i / (steps - 1); return [x0 + (x1 - x0) * t, y0 + h * 0.5 * (1 - Math.cos(t * n * TAU))]; });
// Falling drop: a bead with a tapered tail above it.
const drop = (x, y, r, m, z = 0) => { S().ball([x, y, z], [r, r * 1.1, r * 0.8], m); blade([x, y + r * 0.4, z], [x, y + r * 2.6, z], r * 0.75, 0.05, m); };
// Depth of a solid's front face at (x, y): marched in from z, so trim and inlay can lie on a puffed surface.
const onFace = (solid, x, y, z = 0.4) => { for (let i = 0, d; i < 80 && (d = S().psd(solid, x, y, z)) > 0.002; i++) z -= Math.max(d * 0.8, 0.002); return z; };

// SLUICE GATE: aqueduct of three arches carrying its channel; the middle gate is raised and looses a sheet of water that runs out in heraldic waves.
crest('sluicegate', () => {
  const arch = (cx, w, spring) => [[cx + w, -0.56], [cx + w, spring], ...circ(cx, spring, w, 16, 0, Math.PI).slice(1), [cx - w, spring], [cx - w, -0.56]];
  const arcade = [[-0.74, 0.42], [0.74, 0.42], [0.74, -0.56], ...arch(0.545, 0.115, 0.02), ...arch(0, 0.31, -0.04), ...arch(-0.545, 0.115, 0.02), [-0.74, -0.56]];
  plate([arcade.slice().reverse()], 0.13, pitch, 0, { res: S().res * 1.7 });
  trim(loopOf(arcade), 0.066, 0.014);
  const channel = [[-0.76, 0.4], [0.76, 0.4], [0.72, 0.56], [-0.72, 0.56]];
  plate([channel], 0.16, forge, 0.005, { res: S().res * 1.5 });
  trim(loopOf(channel), 0.085, 0.013);
  puff([wavy(-0.68, 0.68, 0.56, 0.06, 5).concat([[0.68, 0.53], [-0.68, 0.53]])], 0.1, G(5.5), 0.02);
  for (const k of [-1, 1]) gem([k * 0.37, 0.3, 0.07], 0.04);
  // Raised gate: iron bars ending in teeth under the keystone.
  for (const x of [-0.2, -0.07, 0.07, 0.2]) blade([x, 0.3, 0.03], [x, 0.08, 0.03], 0.034, 0.7, forge, steel);
  line([[-0.27, 0.22, 0.05], [0.27, 0.22, 0.05]], 0.022, steel);
  gem([0, 0.34, 0.07], 0.05);
  const sheet = [[-0.26, 0.12], [0.26, 0.12], [0.22, -0.2], [0.28, -0.5], [-0.28, -0.5], [-0.22, -0.2]];
  puff([sheet], 0.1, tone(sig, (nx, ny, nz, x, y) => 4.2 + (y - 0.12) * -1.6), 0.0);
  for (const x of [-0.16, -0.055, 0.055, 0.16]) line([[x, 0.1, 0.05], [x * 0.88, -0.2, 0.05], [x * 1.12, -0.48, 0.05]], 0.014, G(6.5), 0.009);
  for (const [w, y, h, k] of [[0.72, -0.62, 0.08, 6], [0.52, -0.79, 0.07, 4.5]]) puff([ribbon(wavy(-w, w, y, h, w > 0.6 ? 3 : 2), () => 0.032)], 0.09, G(k), 0.08);
});

// MONSOON SPIRE: tall storm-vane haloed by a ring of rain cloud, slanting rain falling from it.
crest('monsoonspire', () => {
  blade([0, -0.7], [0, 0.94], 0.06, 0.22, forge, steel);
  const foot = [[-0.24, -0.68], [0.24, -0.68], [0.16, -0.58], [-0.16, -0.58]];
  plate([foot], 0.14);
  trim(loopOf(foot), 0.07, 0.012);
  // The vane: an arrow riding the wind, gilt head, iron feathers.
  line([[-0.34, 0.68, 0.03], [0.32, 0.68, 0.03]], 0.018);
  plate([[[0.46, 0.68], [0.28, 0.77], [0.31, 0.68], [0.28, 0.59]]], 0.05, gilded, 0.03);
  const tail = [[-0.4, 0.76], [-0.22, 0.76], [-0.18, 0.68], [-0.22, 0.6], [-0.4, 0.6], [-0.34, 0.68]];
  plate([tail], 0.06, forge, 0.03);
  trim(loopOf(tail), 0.06, 0.01);
  ball([0, 0.68, 0.04], 0.03);
  // Cloud ring: the near half passes before the spire, the far half behind it.
  const C = [0, 0.3], rx = 0.6, ry = 0.16;
  for (let i = 0; i < 18; i++) {
    const t = i * TAU / 18 + 0.1, s = Math.sin(t), r = 0.1 + 0.035 * Math.cos(i * 2.3) - 0.025 * s;
    S().ball([C[0] + Math.cos(t) * rx, C[1] + s * ry, -s * 0.1], [r * 1.25, r, r * 0.8], shard(2.5, 6));
  }
  for (let i = 0; i < 7; i++) {
    const x = -0.45 + i * 0.15, y = 0.04 - (i % 2) * 0.12;
    if (Math.abs(x) < 0.05) continue;
    for (const dy of [0, -0.26]) line([[x, y + dy, 0.06], [x - 0.07, y + dy - 0.16, 0.06]], 0.022, G(6), 0.012);
  }
});

// DEW BELL: pierced silver bell under a gilt yoke, iridescent dew dripping from its lip.
crest('dewbell', () => {
  const yoke = bez([-0.5, 0.42], [-0.3, 0.76], [0.3, 0.76], [0.5, 0.42], 20);
  puff([ribbon(yoke, t => 0.035 + 0.025 * Math.sin(Math.PI * t))], 0.12, forge);
  line(at(yoke.slice(1, -1), 0.05), 0.012);
  for (const k of [-1, 1]) ball([k * 0.52, 0.4, 0], 0.045);
  ring(0.055, 0.018, gilded, [0, 0.6, 0]);
  const bell = sym([[0, 0.54], [0.1, 0.54], [0.17, 0.5], ...bez([0.2, 0.42], [0.22, 0.1], [0.26, -0.12], [0.44, -0.28], 10), [0.48, -0.34], [0.44, -0.38], [0.2, -0.36], [0, -0.35]]);
  const body = puff([bell], 0.26, silver);
  const half = y => { let x = 0; while (S().psd(body, x, y, 0) < 0 && x < 1) x += 0.005; return x; };
  const band = (y, inset) => { const w = half(y) - inset; line(Array.from({ length: 17 }, (_, i) => { const x = -w + i * 2 * w / 16; return [x, y, onFace(body, x, y) + 0.003]; }), 0.02); };
  band(0.42, 0.02);
  band(-0.29, 0.04);
  for (let i = -2; i <= 2; i++) { const x = i * 0.085, y = 0.14; S().ball([x, y, onFace(body, x, y) - 0.008], [0.034, 0.044, 0.02], G(6.5)); }
  for (let i = -3; i <= 3; i++) { const x = i * 0.1, y = -0.15; S().ball([x, y, onFace(body, x, y) - 0.006], 0.024, G(5.5)); }
  line([[0, -0.3, 0], [0, -0.46, 0]], 0.018, forge);
  ball([0, -0.48, 0], 0.06);
  for (const [x, y, r, m] of [[-0.34, -0.5, 0.05, nacre], [0.33, -0.56, 0.055, G(6)], [-0.17, -0.72, 0.045, G(6)], [0.17, -0.78, 0.05, nacre], [0, -0.66, 0.035, G(5)]]) drop(x, y, r, m, 0.02);
});

// MAELSTROM SIPHON: coiled bronze nautilus drinking a whirl of water threads up into one razor jet.
crest('maelstromsiphon', () => {
  const b = Math.log(3) / TAU, te = Math.PI / 2 + 0.25, r = t => 0.5 * Math.exp(b * (t - te));
  const P0 = t => [Math.cos(t) * r(t), Math.sin(t) * r(t)];
  // Centre the outer whorl's bounding box on (0, -0.3).
  const box = Array.from({ length: 90 }, (_, i) => P0(te - TAU * i / 89)), O = [0, 1].map(k => -0.3 * k - (Math.min(...box.map(p => p[k])) + Math.max(...box.map(p => p[k]))) / 2);
  const P = t => [O[0] + P0(t)[0], O[1] + P0(t)[1]];
  const whorl = (t0, t1, n = 48) => Array.from({ length: n }, (_, i) => P(t0 + (t1 - t0) * i / (n - 1)));
  const shell = whorl(te - TAU, te, 60);
  const body = puff([shell], 0.22, bronze), face = pts => pts.map(([x, y]) => [x, y, onFace(body, x, y) + 0.003]);
  trim(shell, 0.035, 0.013);
  // The coil on its face: a gilt suture winding in to a boss, dark tiger stripes flaring out to the rim.
  line(face(whorl(te - TAU - 4.2, te - TAU, 50)), 0.016);
  for (let i = 0; i < 7; i++) {
    const t = te - 0.6 - i * 0.72, a = P(t), c = P(t - TAU), s = Array.from({ length: 9 }, (_, j) => { const f = j / 8 * 0.5; return [a[0] + (c[0] - a[0]) * f + 0.03 * f * Math.cos(t - 1.4), a[1] + (c[1] - a[1]) * f + 0.03 * f * Math.sin(t - 1.4)]; });
    S().stroke(face(s).map(([x, y, z]) => [x, y, z + 0.006]), t => 0.028 * (1 - 0.7 * t), 0, pitch);
  }
  ball(face([O])[0], 0.03);
  // Mouth of the siphon at the top of the coil; three threads twist up from it and merge into the jet.
  const mouth = P(te), inner = P(te - TAU), m = [(mouth[0] + inner[0]) / 2, (mouth[1] + inner[1]) / 2];
  S().ball([m[0], m[1] + 0.02, 0.02], [0.2, 0.07, 0.08], G(4.5));
  for (let k = 0; k < 3; k++) {
    const pts = Array.from({ length: 48 }, (_, i) => { const t = i / 47, y = m[1] + 0.05 + t * 0.72, rr = 0.27 * (1 - t) ** 1.2 + 0.012, a = k * TAU / 3 + t * 8.5; return [m[0] * (1 - t) + Math.cos(a) * rr, y, Math.sin(a) * rr * 0.5]; });
    S().stroke(pts, t => 0.036 * (1 - 0.65 * t), 0.008, tone(sig, (nx, ny, nz, x, y, z) => 5.2 + z * 11));
  }
  blade([0, 0.5, 0.02], [0, 0.98, 0.02], 0.045, 0.06, G(7));
});
};
