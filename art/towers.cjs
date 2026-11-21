// Pedestals, the ten school crests, and spell props.
module.exports = ({ finish, bake, glow, material, metal, TAU, upright, rotY, mul3, slate, darkStone, road, moss, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, toxic, dark }) => {
// Crest materials: forged iron body, filigree of gold that holds its own light, and one grey glow ramp the school tint colours (dim enamel .. white-hot).
const forge = metal(0x06080e, 0x0e121c, 0x181e2c, 0x262e40, 0x3a455b, 0x56637c, 0x8290a8);
const lumen = glow(0x2e1c0d, 0x523216, 0x7d5221, 0xab7a32, 0xd6aa4e, 0xf4d886, 0xfff3c4);
const sig = finish('crystal', glow(0x0b0b0b, 0x1d1d1d, 0x343434, 0x515151, 0x767676, 0xa1a1a1, 0xd1d1d1, 0xfcfcfc));
const nacre = finish('nacre', material(0x102433, 0x285464, 0x518b8a, 0x96b7a8, 0xd1cbbb, 0xf7eddb));
// Glow picks its ramp stop per splat (r is a stand-in so the bake keeps the picked stop): `fire` burns at one heat (the
// shader cools it toward the rim), `shard` is lit by a fixed upper-left key light (lit facets).
const tone = (ramp, f) => ({ r: forge.r, em: true, tex: (x, y, z, ny, t, nx, nz) => ramp.r[Math.max(0, Math.min(ramp.r.length - 1, Math.round(f(nx, ny, nz, x, y, z))))] });
const fire = (lo, hi, f) => f ? tone(sig, (nx, ny, nz, x, y, z) => (lo + hi) / 2 + f(x, y, z)) : { ...sig, v: ((lo + hi) / 2 + 0.5) / 8 };
const shard = (lo, hi, ramp = sig) => tone(ramp, (nx, ny, nz) => lo + (hi - lo) * Math.max(0, 0.5 * ny - 0.42 * nx + 0.76 * Math.abs(nz)) ** 1.6);
const hot = fire(4, 7), lit = fire(3, 6), jewel = shard(2, 7), ice = shard(3, 7);
// `black` drinks light: the heart of an eclipse or a singularity stays black whatever burns beside it.
const gilded = { ...lumen, v: 0.52 }, pitch = { ...forge, mod: () => -0.3 }, black = { ...glow(0x000000, 0x000000), v: 0 };

const bez = (a, b, c, d, n = 12) => Array.from({ length: n }, (_, i) => {
  const t = i / (n - 1), u = 1 - t;
  return a.map((_, k) => u * u * u * a[k] + 3 * u * u * t * b[k] + 3 * u * t * t * c[k] + t * t * t * d[k]);
});
const sym = half => [...half, ...half.slice().reverse().map(([x, y]) => [-x, y])];
const circ = (cx, cy, r, n = 40, a0 = 0, a1 = TAU) => Array.from({ length: n }, (_, i) => [cx + Math.cos(a0 + (a1 - a0) * i / n) * r, cy + Math.sin(a0 + (a1 - a0) * i / n) * r]);
const at = (pts, z = 0) => pts.map(([x, y, w]) => [x, y, w ?? z]);
const loopOf = L => [...L, L[0]];
const polar = (r, a, z = 0) => [Math.cos(a) * r, Math.sin(a) * r, z];
// Outline of a 2D spine swept to half-width w(t).
const ribbon = (sp, w) => {
  const L = [], R = [];
  sp.forEach((p, i) => {
    const a = sp[Math.max(0, i - 1)], b = sp[Math.min(sp.length - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, h = w(i / (sp.length - 1));
    L.push([p[0] - dy / l * h, p[1] + dx / l * h]);
    R.push([p[0] + dy / l * h, p[1] - dx / l * h]);
  });
  return [...L, ...R.reverse()];
};

let S;
const tube = (pts, r0, r1, m, o) => S.tube(at(pts), r0, r1, m, o);
const line = (pts, r, m = gilded, r1 = r) => S.stroke(at(pts), r, r1, m);
const plate = (loops, d, m = forge, z = 0, o = {}) => S.extrude(loops, [0, 0, z], d, m, { rd: 0.014, res: S.res * 1.2, ...o });
const puff = (loops, h, m, z = 0, o = {}) => S.puff(loops, [0, 0, z], h, m, { res: S.res * 1.3, ...o });
const ring = (R, r, m, c = [0, 0, 0], ax = upright) => S.torus(c, R, r, m, { ax });
const ball = (c, r, m = gilded) => S.ball(c, r, m);
const gem = (c, r, m = jewel) => S.regular('d8', c, r, m);
// Gilt line tracing an outline on both faces of a plate of half-depth hd.
const trim = (L, hd, r = 0.012, m = gilded) => { for (const z of [hd, -hd]) line(at(L, z), r, m); };
// Faceted crystal (square bipyramid) from a to b, widest (w in-plane, d in depth) at `belly`.
const crystal = (a, b, w, d, belly, m) => {
  a = at([a])[0]; b = at([b])[0];
  const ax = b.map((v, i) => v - a[i]), L = Math.hypot(...ax), u = ax.map(v => v / L), l = Math.hypot(u[0], u[1]) || 1;
  const p = l > 0.3 ? [u[1] / l, -u[0] / l, 0] : [1, 0, 0], q = [u[1] * p[2] - u[2] * p[1], u[2] * p[0] - u[0] * p[2], u[0] * p[1] - u[1] * p[0]];
  const c = a.map((v, i) => v + ax[i] * belly), sides = [p.map(v => v * w), p.map(v => -v * w), q.map(v => v * d), q.map(v => -v * d)];
  const planes = [];
  for (const e of [a, b]) for (const s1 of sides.slice(0, 2)) for (const s2 of sides.slice(2)) {
    const E = e.map((v, i) => v - c[i]), A = s1.map((v, i) => v - E[i]), B = s2.map((v, i) => v - E[i]);
    let n = [A[1] * B[2] - A[2] * B[1], A[2] * B[0] - A[0] * B[2], A[0] * B[1] - A[1] * B[0]];
    const l = Math.hypot(...n) * Math.sign(n[0] * E[0] + n[1] * E[1] + n[2] * E[2]);
    n = n.map(v => v / l);
    planes.push({ n, d: n[0] * E[0] + n[1] * E[1] + n[2] * E[2] });
  }
  const solid = S.poly(c, planes, m);
  for (const f of solid.faces) f.r = Math.max(L, w) * 0.9;
  solid.br = Math.max(L * Math.max(belly, 1 - belly), w, d) + 0.02;
  return solid;
};
// Blade in the crest's plane from a to b: a tapered stroke widest (w) at `belly`, a ridge of `edge` down each face.
const blade = (a, b, w, belly, m, edge) => {
  const P = (t, z = 0) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, (a[2] ?? 0) + ((b[2] ?? 0) - (a[2] ?? 0)) * t + z];
  const r = t => w * (t < belly ? 0.4 + 0.6 * t / belly : (1 - t) / (1 - belly)) + 0.003, steps = [0, 1, 2, 3, 4, 5, 6, 7, 8].map(i => i / 8);
  S.stroke(steps.map(t => P(t)), r, 0, m);
  if (edge) for (const k of [-1, 1]) S.stroke(steps.slice(0, 8).map(t => P(0.04 + 0.92 * t, k * r(0.04 + 0.92 * t) * 0.82)), t => r(0.04 + 0.92 * t) * 0.3, 0, edge);
};
const G = k => ({ ...sig, v: (k + 0.5) / 8 }); // glow at ramp stop k
const steel = { ...silver, mod: () => -0.1 };

function crest(name, draw, res = 0.018) {
  bake(name, res, s => { S = s; s.face = [0, 0, 1]; draw(); }, { fat: 0.54, aoK: 1.1, smooth: 1.4 });
}

// FLAME: forged brazier crowned by a five-tongued flame, white at the coals and red at the tips, gilt scrolls tracing its heat.
crest('flame', () => {
  const bowl = [...circ(0, -0.3, 0.44, 22, Math.PI, TAU).map(([x, y]) => [x, -0.3 + (y + 0.3) * 0.62]), [0.44, -0.3], [0.22, -0.335], [0, -0.35], [-0.22, -0.335]];
  plate([bowl], 0.13);
  trim(bowl.slice(0, 23), 0.066);
  line([[-0.47, -0.29, 0.05], [0, -0.355, 0.075], [0.47, -0.29, 0.05]], 0.02);
  for (const x of [-0.22, 0, 0.22]) blade([x, -0.38, 0.05], [x * 0.8, -0.53, 0.05], 0.026, 0.3, G(6));
  blade([0, -0.47], [0, -0.63], 0.04, 0.3, gilded);
  const heat = (x, y) => 2.4 - (y + 0.3) * 2.9, g = S.grp(0.05), m = S.grp(0.04);
  const tongue = (c, w0) => {
    const sp = bez(...c, 18);
    puff([ribbon(sp, t => w0 * 1.28 * (1 - t) ** 0.7 + 0.014)], 0.07, pitch, -0.04, { ...g, res: S.res * 2 });
    puff([ribbon(sp, t => w0 * (1 - t) ** 0.75)], 0.15, fire(3, 5, heat), 0, { ...m, res: S.res * 1.4 });
  };
  tongue([[0, -0.32], [-0.2, 0.06], [0.18, 0.42], [0.0, 0.88]], 0.17);
  for (const k of [-1, 1]) {
    tongue([[k * 0.1, -0.32], [k * 0.34, -0.04], [k * 0.4, 0.36], [k * 0.2, 0.64]], 0.13);
    tongue([[k * 0.22, -0.3], [k * 0.54, -0.2], [k * 0.66, 0.12], [k * 0.46, 0.38]], 0.095);
    line(bez([k * 0.47, -0.28, -0.05], [k * 0.8, -0.08, -0.05], [k * 0.72, 0.5, -0.05], [k * 0.42, 0.64, -0.05], 16), 0.016, gilded, 0.007);
    line(bez([k * 0.42, 0.64, -0.05], [k * 0.3, 0.68, -0.05], [k * 0.3, 0.56, -0.05], [k * 0.36, 0.56, -0.05], 6), 0.007);
    ball([k * 0.24, 0.82, 0], 0.022, G(5));
  }
  ball([0.09, 0.95, 0], 0.016, G(4));
});

// TIDE: forged crescent moon carrying a breaking wave whose crest curls over a pearl.
crest('tide', () => {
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
  for (let i = 0; i < 5; i++) {
    const a = 2.0 + i * 0.5, o = [-0.04 + Math.cos(a) * 0.6, 0.06 + Math.sin(a) * 0.6], c = [o[0] + Math.cos(a) * 0.075, o[1] + Math.sin(a) * 0.075];
    line(Array.from({ length: 14 }, (_, j) => { const t = j / 13, f = a + Math.PI - t * 4.6, r = 0.075 * (1 - 0.6 * t); return [c[0] + Math.cos(f) * r, c[1] + Math.sin(f) * r]; }), 0.018, gilded, 0.005);
  }
  const pearl = [0.249, -0.042, 0];
  S.ball(pearl, [0.116,0.134,0.098], { ...nacre, mod: (x,y,z) => 0.09 * Math.sin(y*45 + x*23 + 1.8*Math.sin(14*z)) }, { res: 0.009 });
  for (let j = 0; j < 3; j++) {
    const a = -Math.PI/2 + j*TAU/3;
    const tip = [pearl[0]+0.092*Math.cos(a), pearl[1]+0.119*Math.sin(a), 0.043];
    line([[pearl[0]+0.153*Math.cos(a),pearl[1]+0.174*Math.sin(a),-0.012],tip,[tip[0]-0.012*Math.cos(a),tip[1]-0.012*Math.sin(a),0.062]], 0.011, gilded, 0.003);
  }
  line(loopOf(circ(pearl[0], pearl[1], 0.167, 36)), 0.008);
  for (const z of [-0.06,0.06]) {
    line(bez([-0.51,0.25,z],[-0.62,-0.11,z],[-0.35,-0.42,z],[0.03,-0.45,z],22), 0.010, gilded, 0.003);
    line(bez([-0.44,-0.25,z],[-0.35,-0.22,z],[-0.28,-0.30,z],[-0.26,-0.36,z]), 0.007, silver, 0.002);
  }
  for (const [x, y, r] of [[0.18, -0.36, 0.035], [0.32, -0.46, 0.025]]) S.ball([x, y, 0], [r, r * 1.35, r], G(5.5));
});

// STORM: forged trident on a horned collar, each tine split by a lightning bolt and tipped with a charged crystal.
crest('storm', () => {
  tube([[0, -0.56], [0, 0.06]], 0.04, 0.034, forge);
  for (const y of [-0.46, -0.28]) line(loopOf(circ(0, y, 0.05, 12)).map(([x, q]) => [x, y, q - y]), 0.012);
  blade([0, -0.5], [0, -0.64], 0.04, 0.3, gilded);
  const collar = bez([-0.4, 0.3], [-0.24, 0.02], [0.24, 0.02], [0.4, 0.3], 18);
  puff([ribbon(collar, t => 0.02 + 0.05 * Math.sin(Math.PI * t))], 0.12, forge);
  line(at(collar.slice(2, -2), 0.055), 0.010);
  const arch = sym([[0, 0.86], ...bez([0.12, 0.7], [0.3, 0.56], [0.3, 0.3], [0.2, 0.14], 8), [0.08, 0.1], [0, 0.12]]);
  plate([arch], 0.06, pitch, -0.05);
  trim(loopOf(arch), -0.02, 0.010);
  const bolt = (pts, r0) => { for (const z of [0.065, -0.065]) line(at(pts, z), r0, G(5.5), 0.008); };
  blade([0, 0.06], [0, 0.74], 0.085, 0.25, forge, steel);
  blade([0, 0.62], [0, 0.96], 0.045, 0.35, G(4), G(6.5));
  bolt([[0, 0.62], [0.035, 0.48], [-0.03, 0.4], [0.03, 0.26], [-0.02, 0.1], [0.015, -0.1], [-0.015, -0.4]], 0.02);
  for (const k of [-1, 1]) {
    const sp = bez([k * 0.3, 0.2], [k * 0.4, 0.34], [k * 0.4, 0.5], [k * 0.38, 0.62], 10);
    puff([ribbon(sp, t => 0.07 * (1 - 0.35 * t))], 0.12, forge);
    blade([k * 0.38, 0.58], [k * 0.4, 0.84], 0.036, 0.35, G(4), G(6.5));
    bolt([[k * 0.385, 0.6], [k * 0.36, 0.5], [k * 0.41, 0.44], [k * 0.37, 0.32], [k * 0.28, 0.24], [k * 0.16, 0.2], [k * 0.08, 0.12]], 0.015);
    blade([k * 0.39, 0.32], [k * 0.6, 0.45], 0.028, 0.3, forge, steel);
    ball([k * 0.4, 0.3, 0.04], 0.024);
  }
  gem([0, 0.1, 0.06], 0.05, jewel);
});

// FROST: six ice blades with feathered barbs over a forged hex hub, iron thorns between the arms.
crest('frost', () => {
  const hex = circ(0, 0, 0.2, 6, Math.PI / 6);
  plate([hex], 0.12);
  trim(loopOf(hex), 0.062);
  gem([0, 0, 0.04], 0.1);
  for (let i = 0; i < 6; i++) {
    const a = Math.PI / 2 + i * Math.PI / 3, major = i % 2 === 0, L = major ? 0.88 : 0.66, c = Math.cos(a), s = Math.sin(a), w = major ? 0.062 : 0.05;
    blade([c * 0.14, s * 0.14], [c * L, s * L], w, 0.3, G(4), G(6.5));
    for (const f of major ? [0.42, 0.6, 0.76] : [0.5, 0.7]) for (const k of [-1, 1]) {
      const b = a + k * 0.7, l = (major ? 0.24 : 0.17) * (1.25 - f), x = c * L * f, y = s * L * f;
      blade([x, y], [x + Math.cos(b) * l, y + Math.sin(b) * l], 0.022, 0.25, G(4.5), G(6.5));
    }
    const t = a + Math.PI / 6;
    blade(polar(0.17, t), polar(0.4, t), 0.034, 0.3, forge, steel);
    ball(polar(0.215, t, 0.03), 0.022);
  }
});

// IRON: forged escutcheon bearing a glowing sword, a crown of three blades fanned behind it.
crest('iron', () => {
  for (const a of [-0.44, 0, 0.44]) {
    const len = a ? 0.84 : 1.0;
    blade([Math.sin(a) * 0.2, -0.1 + Math.cos(a) * 0.2, -0.06], [Math.sin(a) * len, -0.1 + Math.cos(a) * len, -0.06], 0.07, 0.78, forge, G(5.5));
  }
  const half = [[0, 0.36], [0.2, 0.42], [0.39, 0.36], [0.39, 0.06], ...bez([0.39, 0.06], [0.38, -0.22], [0.2, -0.38], [0, -0.54], 8).slice(1)];
  const shield = sym(half);
  plate([shield], 0.11);
  trim(loopOf(shield), 0.058, 0.014);
  plate([sym(half.map(([x, y]) => [x * 0.74, y * 0.76 - 0.01]))], 0.12, pitch);
  trim(loopOf(sym(half.map(([x, y]) => [x * 0.74, y * 0.76 - 0.01]))), 0.062, 0.006, steel);
  for (const z of [0.068, -0.068]) {
    blade([0, 0.2, z], [0, -0.4, z], 0.034, 0.12, G(5.5));
    line([[-0.16, 0.12, z], [0.16, 0.12, z]], 0.022, G(5.5));
    line([[0, 0.2, z], [0, 0.29, z]], 0.016, G(5));
  }
  gem([0, 0.3, 0.07], 0.045, jewel);
  for (const [x, y] of [[-0.3, 0.3], [0.3, 0.3], [-0.26, -0.12], [0.26, -0.12]]) ball([x, y, 0.06], 0.022);
});

// BLIGHT: petrified rot-tree under a gilt halo, sap burning in its veins and spore buds at every tip.
crest('blight', () => {
  line(loopOf(circ(0, 0.36, 0.36, 48)).map(([x, y]) => [x, y, -0.05]), 0.016);
  for (let i = 0; i < 10; i++) { const a = i * TAU / 10 + 0.31; blade([Math.cos(a) * 0.37, 0.36 + Math.sin(a) * 0.37, -0.05], [Math.cos(a) * 0.48, 0.36 + Math.sin(a) * 0.48, -0.05], 0.018, 0.3, gilded); }
  const buds = [];
  const limb = (p, a, len, w, depth, k, up) => {
    const q = [p[0] + Math.cos(a) * len, p[1] + Math.sin(a) * len], m = [p[0] + Math.cos(a + 0.3 * k * up) * len * 0.55, p[1] + Math.sin(a + 0.3 * k * up) * len * 0.55];
    S.stroke(at([p, m, q]), w, w * 0.72, pitch);
    if (up > 0) for (const z of [w * 0.8, -w * 0.8]) S.stroke(at([p, m, q], z), w * 0.5, w * 0.36, G(5.5));
    if (!depth) return up > 0 && buds.push(q);
    for (const s of [-1, 1]) limb(q, a + s * 0.42 + 0.12 * k * up, len * 0.72, w * 0.68, depth - 1, k, up);
  };
  const trunk = bez([0, -0.42], [0.04, -0.26], [-0.04, -0.12], [0, 0.04], 8);
  S.stroke(at(trunk), 0.072, 0.05, pitch);
  for (const z of [0.058, -0.058]) S.stroke(at(trunk, z), 0.036, 0.026, G(5.5));
  limb([0, 0.02], Math.PI / 2, 0.26, 0.04, 2, 1, 1);
  for (const k of [-1, 1]) {
    limb([0, 0.02], Math.PI / 2 - k * 0.72, 0.29, 0.046, 2, -k, 1);
    limb([0, -0.36], -Math.PI / 2 + k * 0.85, 0.18, 0.036, 1, k, -1);
  }
  buds.forEach((q, i) => S.ball([q[0], q[1], 0], i % 3 ? 0.03 : 0.044, i % 3 ? G(5.5) : jewel));
});

// FORCE: gravity well: black singularity in a burning accretion ring, crossed orbits, forged annulus with four lances.
crest('force', () => {
  const R0 = 0.6, R1 = 0.47;
  plate([circ(0, 0, R0, 56), circ(0, 0, R1, 48).reverse()], 0.1);
  trim(loopOf(circ(0, 0, R0, 56)), 0.052);
  trim(loopOf(circ(0, 0, R1, 48)), 0.052, 0.010);
  for (let i = 0; i < 12; i++) {
    const a = i * TAU / 12 + TAU / 24;
    for (const z of [0.052, -0.052]) line([polar(0.505, a, z), polar(0.565, a, z)], 0.013, G(4.5));
  }
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2;
    blade(polar(0.56, a), polar([0.84, 0.94, 0.84, 0.72][i], a), 0.06, 0.2, forge, steel);
    gem(polar(0.66, a, 0.04), 0.03, G(5.5));
  }
  S.ball([0, 0, 0], 0.17, black);
  ring(0.21, 0.026, G(5.5));
  for (const k of [-1, 1]) {
    const u = [Math.SQRT1_2, k * Math.SQRT1_2, 0], v = [-k * 0.42, 0.42, 0.8];
    const orbit = Array.from({ length: 49 }, (_, i) => { const t = i / 48 * TAU; return u.map((_, j) => 0.4 * (Math.cos(t) * u[j] + Math.sin(t) * v[j] / Math.hypot(...v))); });
    S.stroke(orbit, 0.012, 0.012, G(5.5));
    S.ball(orbit[k > 0 ? 10 : 34], 0.03, jewel);
  }
});

// LINK: endless knot of flat forged ribbon, steel-edged with a glowing inlay, one strand passing over the other.
crest('link', () => {
  const knot = (t0, t1, n = 30) => Array.from({ length: n }, (_, i) => {
    const t = t0 + (t1 - t0) * i / (n - 1), d = 1 + Math.sin(t) ** 2;
    return [0.66 * Math.cos(t) / d, 0.66 * Math.sin(t) * Math.cos(t) / d * 1.65];
  });
  const band = (sp, z) => {
    plate([ribbon(sp, () => 0.075)], 0.08, forge, z, { rd: 0.016 });
    for (const f of [0.044, -0.044]) {
      line(at(sp, z + f), 0.02, G(6));
      for (const k of [-1, 1]) line(at(ribbon(sp, () => 0.064 * k).slice(0, sp.length), z + f * 0.95), 0.008, steel);
    }
  };
  const h = Math.PI / 2;
  band(knot(-h - 0.06, h - 0.38), -0.02);
  band(knot(h + 0.38, 3 * h + 0.06), -0.02);
  band(knot(h - 0.5, h + 0.5, 12), 0.04);
  gem([0, 0, 0.1], 0.08);
  line(loopOf(circ(0, 0, 0.1, 24)).map(([x, y]) => [x, y, 0.09]), 0.010);
  for (const k of [-1, 1]) {
    blade([k * 0.7, 0], [k * 0.9, 0], 0.04, 0.3, steel);
    line(loopOf(circ(0, 0, 0.05, 12)).map(([y, z]) => [k * 0.7, y, z]), 0.012);
  }
});

// TIME: forged hourglass of smoked glass and burning sand, cradled in a gilt laurel.
crest('time', () => {
  for (const y of [0.44, -0.44]) {
    const o = Math.sign(y) * 0.045;
    plate([[[-0.27, y - o], [0.27, y - o], [0.32, y + o], [-0.32, y + o]]], 0.13);
    line([[-0.29, y, 0.068], [0.29, y, 0.068]], 0.012);
  }
  blade([0, 0.48], [0, 0.68], 0.04, 0.3, gilded);
  for (const k of [-1, 1]) {
    tube([[k * 0.25, 0.4, 0], [k * 0.25, -0.4, 0]], 0.024, 0.024, forge);
    ball([k * 0.25, 0, 0], 0.034);
  }
  const top = [[0, 0.4], [0.17, 0.39], ...bez([0.2, 0.3], [0.2, 0.12], [0.04, 0.08], [0.03, 0], 6)];
  const bulb = sym([...top, ...top.slice(0, -1).reverse().map(([x, y]) => [x, -y])]);
  puff([bulb], 0.15, pitch);
  trim(loopOf(bulb), 0.03, 0.008, steel);
  puff([[[0, 0.16], [0.13, 0.24], [0.17, 0.33], [-0.17, 0.33], [-0.13, 0.24]]], 0.19, G(5.5));
  line([[0, 0.18, 0.03], [0, -0.28, 0.03]], 0.011, G(5.5));
  puff([[[0, -0.18], [0.17, -0.37], [-0.17, -0.37]]], 0.2, G(5.5));
  for (const k of [-1, 1]) {
    const stem = bez([0, -0.58, 0], [k * 0.52, -0.58, 0], [k * 0.64, -0.06, 0], [k * 0.44, 0.48, 0], 16);
    line(stem, 0.014, gilded, 0.008);
    stem.forEach((p, i) => {
      if (i < 2 || i > 14) return;
      const q = stem[i + 1], a = Math.atan2(q[1] - p[1], q[0] - p[0]) + (i % 2 ? 0.75 : -0.75) * k;
      blade(p, [p[0] + Math.cos(a) * 0.16, p[1] + Math.sin(a) * 0.16], 0.032, 0.4, gilded);
    });
  }
  gem([0, -0.58, 0.02], 0.055);
});

// ASTRAL: eclipse: black sun in a white-hot corona and diamond-ring flare, rays in three ranks.
crest('astral', () => {
  S.ball([0, 0, 0], [0.26, 0.26, 0.08], black);
  ring(0.285, 0.03, G(6));
  S.ball([-0.19, 0.2, 0.03], 0.045, G(7));
  for (const a of [0, Math.PI / 2]) blade([-0.19 - Math.cos(a) * 0.17, 0.2 - Math.sin(a) * 0.17, 0.04], [-0.19 + Math.cos(a) * 0.17, 0.2 + Math.sin(a) * 0.17, 0.04], 0.016, 0.5, G(6.5));
  line(loopOf(circ(0, 0, 0.42, 56)), 0.013);
  for (let i = 0; i < 16; i++) {
    const a = i * TAU / 16 + Math.PI / 2, card = i % 4 === 0, maj = i % 2 === 0, r1 = i === 8 ? 0.64 : card ? 0.94 : maj ? 0.68 : 0.54;
    blade(polar(0.33, a), polar(r1, a), card ? 0.058 : maj ? 0.042 : 0.02, 0.16, maj ? G(4) : G(4.5), maj ? G(6.5) : null);
    if (maj) ball(polar(0.42, a, 0.02), 0.022);
  }
});

// Stone of the reliquary: octagonal slabs lying flat, gilt bands, amber runes.
const flat = [[1, 0, 0], [0, 0, 1], [0, 1, 0]];
const oct = r => circ(0, 0, r, 8, Math.PI / 8);
const slab = (loops, y0, y1, m, o = {}) => S.extrude(loops, [0, (y0 + y1) / 2, 0], y1 - y0, m, { ax: flat, rd: 0.016, ...o });
const band = (r, y, rr = 0.01, m = bronze) => S.tube(loopOf(oct(r)).map(([x, z]) => [x, y, z]), rr, rr, m, { res: 0.018 });
const rune = { ...gold, v: 0.1 };

// Empty build socket: sunken octagonal ring, a faint amber rune circle and four gilt corner marks.
bake('pad', 0.036, s => {
  S = s;
  slab([oct(0.46), oct(0.33).reverse()], -0.1, 0.07, darkStone);
  slab([oct(0.34)], -0.1, 0.03, { ...slate, mod: () => -0.12 });
  band(0.335, 0.07);
  s.torus([0, 0.035, 0], 0.22, 0.008, rune, { res: 0.016 });
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4 + Math.PI / 8, c = Math.cos(a), sn = Math.sin(a);
    s.tube([[c * 0.25, 0.035, sn * 0.25], [c * (i % 2 ? 0.28 : 0.3), 0.035, sn * (i % 2 ? 0.28 : 0.3)]], 0.007, 0.007, rune, { res: 0.016 });
    if (i % 2) crystal([c * 0.36, 0.075, sn * 0.36], [c * 0.45, 0.075, sn * 0.45], 0.035, 0.02, 0.35, gilded);
  }
}, { smooth: 1.2 });

// Gothic reliquary altar: stepped octagonal base, niched shaft between four pinnacled buttresses, flared capital
// and an obsidian dish the crest hovers over.
bake('plinth', 0.032, s => {
  S = s;
  const big = { res: 0.04 };
  slab([oct(0.45)], -0.02, 0.09, darkStone, big);
  slab([oct(0.4)], 0.09, 0.16, slate, big);
  band(0.403, 0.16);
  slab([oct(0.22)], 0.16, 0.6, darkStone, big);
  const ap = 0.22 * Math.cos(Math.PI / 8);
  for (let i = 0; i < 4; i++) {
    const a = i * Math.PI / 2, c = Math.cos(a), sn = Math.sin(a), b = a + Math.PI / 4, bc = Math.cos(b), bs = Math.sin(b);
    s.extrude([sym([[0, 0.12], [0.035, 0.08], [0.055, 0.03], [0.055, -0.12]])], [c * ap, 0.38, sn * ap], 0.07, dark, { neg: true, ax: [[-sn, 0, c], [0, 1, 0], [c, 0, sn]] });
    s.tube([[c * (ap - 0.03), 0.29, sn * (ap - 0.03)], [c * (ap - 0.03), 0.47, sn * (ap - 0.03)]], 0.012, 0.008, rune, { res: 0.018 });
    s.box([bc * 0.31, 0.4, bs * 0.31], [0.045, 0.24, 0.045], slate, { ax: rotY(-b), rd: 0.008 });
    s.box([bc * 0.31, 0.655, bs * 0.31], [0.055, 0.015, 0.055], darkStone, { ax: rotY(-b), rd: 0.006 });
    crystal([bc * 0.31, 0.66, bs * 0.31], [bc * 0.31, 0.86, bs * 0.31], 0.05, 0.05, 0.1, slate);
    s.ball([bc * 0.31, 0.87, bs * 0.31], 0.018, gilded, { res: 0.018 });
    s.tube([[bc * 0.27, 0.5, bs * 0.27], [bc * 0.2, 0.6, bs * 0.2]], 0.024, 0.02, darkStone);
  }
  s.lathe([0, 0.56, 0], 0.1, t => 0.21 + 0.09 * t * t, slate);
  slab([oct(0.3)], 0.66, 0.74, road);
  band(0.303, 0.74);
  s.torus([0, 0.752, 0], 0.15, 0.014, bronze, { res: 0.018 });
  s.ball([0, 0.745, 0], [0.14, 0.026, 0.14], black);
  s.ball([0.3, 0.1, 0.24], [0.1, 0.05, 0.08], moss, { res: 0.04 });
  s.ball([-0.34, 0.08, -0.14], [0.07, 0.04, 0.06], moss, { res: 0.04 });
}, { smooth: 1.2 });

// Lobbed tide orb: water sphere lit from within, a breaking crest of foam wrapped round it, droplets trailing.
bake('proj_tide', 0.024, s => {
  S = s;
  s.ball([0, 0, 0], 0.12, tone(ghost, (nx, ny, nz) => 0.7 + 1.9 * Math.max(0, 0.6 * ny + 0.5 * nz) ** 2));
  const curl = Array.from({ length: 26 }, (_, i) => { const t = i / 25, a = t * 4.6, r = 0.13 + 0.03 * Math.sin(t * Math.PI); return [Math.cos(a) * r, 0.05 * Math.sin(t * 7) - 0.02 + t * 0.06, Math.sin(a) * r]; });
  s.tube(curl, t => 0.012 + 0.03 * Math.sin(Math.PI * t), 0.004, tone(moon, () => 2));
  for (const [x, y, z, r] of [[-0.17, 0.02, -0.06, 0.03], [-0.22, -0.02, -0.02, 0.02], [0.05, -0.17, 0.08, 0.022]]) s.ball([x, y, z], r, tone(moon, () => 1));
});

// Lobbed blight vial: glowing rot in a glass bulb caged in gilt, bronze neck and an ember-sealed stopper.
bake('proj_vial', 0.022, s => {
  S = s;
  s.ball([0, -0.04, 0], 0.11, tone(toxic, (nx, ny, nz) => 0.8 + 2 * Math.max(0, 0.5 * ny + 0.5 * nz) ** 2));
  for (const a of [0, Math.PI / 2]) s.torus([0, -0.04, 0], 0.112, 0.008, gilded, { ax: mul3(rotY(a), [[1, 0, 0], [0, 0, 1], [0, -1, 0]]) });
  s.torus([0, -0.04, 0], 0.114, 0.01, gilded);
  s.lathe([0, 0.05, 0], 0.09, t => 0.04 - 0.012 * Math.sin(Math.PI * t), bronze);
  s.torus([0, 0.13, 0], 0.042, 0.012, gilded);
  s.lathe([0, 0.13, 0], 0.05, [0.034, 0.03], darkIron);
  s.ball([0, 0.19, 0], 0.022, ember);
});

// Iron spears erupting through shattered paving.
bake('iron_spike', 0.03, s => {
  S = s;
  for (let i = 0; i < 6; i++) {
    const a = i * TAU / 6 + 0.3;
    s.rock([Math.cos(a) * 0.2, 0.03, Math.sin(a) * 0.2], [0.09, 0.06, 0.08], darkStone);
  }
  const steel = { ...darkIron, mod: () => 0.1 };
  crystal([0, -0.1, 0], [0, 0.92, 0], 0.09, 0.09, 0.22, steel);
  s.torus([0, 0.12, 0], 0.075, 0.016, gilded);
  for (let i = 0; i < 4; i++) {
    const a = i * TAU / 4 + 0.6, c = Math.cos(a), sn = Math.sin(a), h = 0.46 + 0.14 * (i % 2);
    crystal([c * 0.06, -0.05, sn * 0.06], [c * 0.3, h, sn * 0.3], 0.06, 0.06, 0.25, i % 2 ? steel : silver);
  }
});

// Ice cluster: faceted crystals splaying from one root (frost nova shards, and the prison of a frozen enemy).
bake('ice_shard', 0.026, s => {
  S = s;
  const rime = tone(ghost, (nx, ny, nz) => 3.4 * Math.max(0, 0.55 * ny - 0.45 * nx + 0.5 * nz + 0.15) ** 1.4);
  crystal([0, -0.04, 0], [0.02, 0.7, 0], 0.11, 0.11, 0.3, rime);
  [[0.24, 0.42, 0.05, 0.075], [-0.2, 0.5, 0.1, 0.08], [0.06, 0.36, -0.24, 0.07], [-0.08, 0.3, 0.24, 0.06], [0.2, 0.26, 0.2, 0.05], [-0.22, 0.24, -0.16, 0.05]]
    .forEach(([x, y, z, w]) => crystal([x * 0.15, -0.02, z * 0.15], [x, y, z], w, w, 0.3, rime));
});

// Engraved sigil ring (flat in XZ): a band of rune marks between bright rails, diamond nodes and outward spines. Takes the tint.
bake('rune_ring', 0.026, s => {
  S = s;
  const L = k => ({ ...sig, v: (k + 0.65) / 8 }), fine = { res: 0.018 };
  s.torus([0, 0, 0], 0.995, 0.012, L(6), fine);
  s.torus([0, 0, 0], 0.86, 0.02, L(7));
  s.torus([0, 0, 0], 0.75, 0.01, L(5), fine);
  for (let i = 0; i < 32; i++) {
    const a = i * TAU / 32, at = (r, da = 0) => [Math.cos(a + da) * r, 0, Math.sin(a + da) * r];
    if (i % 4 === 0) {
      crystal(at(0.87), at(0.99), 0.035, 0.012, 0.5, L(7));
      crystal(at(0.995), at(i % 8 ? 1.03 : 1.05), 0.02, 0.01, 0.2, L(6));
    } else if (i % 2) crystal(at(0.9), at(0.96), 0.02, 0.008, 0.5, L(5));
    else s.tube([at(0.9, -0.03), at(0.96, 0.03)], 0.007, 0.007, L(5), fine);
    if (i % 2) s.tube([at(0.76), at(0.845, 0.05)], 0.006, 0.006, L(4), fine);
  }
}, { smooth: 0 });
};
