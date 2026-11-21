// The crest kit: materials and drawing helpers every school's crests share. A crest is a relief in the XY plane
// (it turns to face the viewer), about two units across, tinted by its school at run time.
module.exports = ({ finish, bake, glow, material, metal, TAU, upright, rotY, mul3, silver, bronze, ghost, moon, toxic, ember, darkIron, darkStone, slate, road, moss, dark }) => {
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

return { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon,
  tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S: () => S, use: s => { S = s; } };
};
