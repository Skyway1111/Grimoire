// The crest kit: materials and drawing helpers every school's crests share. A crest is a relief in the XY plane
// (it turns to face the viewer), about two units across (keep it within y -0.75..0.95: below that it sinks into the
// plinth), tinted by its school at run time.
//
// A crest is a sigil, not an object on a stand: a strong outline no other crest of its school shares, read at 64 pixels.
// Its school's hue carries the mass, white-hot (6.5-7) only in small cores; every glowing form sits on a dark keyline
// (`inlay`, `wire`) so the colour pops as on black. Each school has its own metal for trim instead of gold, and one motif
// its five crests share. Glow reads by hue: about stop 5 is a hue at its fullest, 4 turns dull, 6 already pales toward
// white (cool and violet hues sit higher than warm ones). Use whole stops: fractions dither. A puff's face toward the eye
// renders about a stop brighter than its rim; `flat` holds one tone. Lit dark metal (`forge`) warms brown by the plinth's
// lantern; matte `dark` or a near-black glow stays cold. Make ramps when a file loads, never inside a crest.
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
  const ax = b.map((v, i) => v - a[i]), L = Math.hypot(...ax), u = ax.map(v => v / L), l = Math.hypot(u[0], u[1]);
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
const rot = ([x, y], a) => [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a)];
const hash = i => { const s = Math.sin(i * 12.9898 + 78.233) * 43758.5453; return s - Math.floor(s); };
// A zigzag from a to b: n kinks alternating sides by amp, each varied by up to jitter of it (0: a regular heraldic zigzag).
const zig = (a, b, n, amp, seed = 0, jitter = 0.5) => Array.from({ length: n + 1 }, (_, i) => {
  const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy), o = i % n ? (i % 2 ? 1 : -1) * amp * (1 - jitter + 2 * jitter * hash(i + seed)) : 0;
  return [a[0] + dx * i / n - dy / l * o, a[1] + dy * i / n + dx / l * o];
});
// A polygon grown outward by d (mitred).
const grow = (P0, d) => {
  const P = P0.filter((p, i) => Math.hypot(p[0] - P0[(i + 1) % P0.length][0], p[1] - P0[(i + 1) % P0.length][1]) > 1e-6), n = P.length, o = Math.sign(P.reduce((s, p, i) => s + p[0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * p[1], 0));
  const out = (p, q) => { const l = Math.hypot(q[0] - p[0], q[1] - p[1]); return [(q[1] - p[1]) / l * o, -(q[0] - p[0]) / l * o]; };
  return P.map((p, i) => {
    const a = out(P[(i + n - 1) % n], p), b = out(p, P[(i + 1) % n]), k = d / Math.max(0.3, 1 + a[0] * b[0] + a[1] * b[1]);
    return [p[0] + (a[0] + b[0]) * k, p[1] + (a[1] + b[1]) * k];
  });
};
// Mitred outline of a polyline at half-width w(t), closing to a point where w is 0.
const outline = (sp, w) => {
  const n = sp.length, L = [], R = [], nrm = (p, q) => { const dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy); return [-dy / l, dx / l]; };
  sp.forEach((p, i) => {
    const a = i > 0 ? nrm(sp[i - 1], p) : null, b = i < n - 1 ? nrm(p, sp[i + 1]) : null, m = a && b ? [a[0] + b[0], a[1] + b[1]] : a || b;
    const k = w(i / (n - 1)) / (a && b ? Math.max(0.3, 1 + a[0] * b[0] + a[1] * b[1]) : 1);
    L.push([p[0] + m[0] * k, p[1] + m[1] * k]);
    R.push([p[0] - m[0] * k, p[1] - m[1] * k]);
  });
  return [...L, ...R.reverse()];
};
// Frame whose second axis (a torus's axis) is v.
const frame = v => {
  const l = Math.hypot(...v), n = v.map(x => x / l), t = Math.abs(n[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0];
  const c = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], u0 = c(t, n), lu = Math.hypot(...u0), u = u0.map(x => x / lu);
  return [u, n, c(u, n)];
};
// A glowing form on its keyline: outline P (or a list of them, their keylines all laid first so touching forms flow into
// one) puffed h deep in m (or one material each). key: keyline width past the outline, 0 for none; traced: the keyline
// a stroke round the rim instead of a plate under the form (half the splats); ink: its material; flat: the glow rises over
// this far from its edge and holds one tone; res: sampling relative to the crest's (broad forms need fewer splats).
const inlay = (P, m, z = 0, { key = 0.026, h = 0.09, traced = false, ink = dark, flat = 0, res = 1.3 } = {}) => {
  const Ps = Array.isArray(P[0][0]) ? P : [P];
  if (key) for (const Q of Ps) {
    if (traced) S.stroke(at(loopOf(grow(Q, key / 2)), z - 0.02), key / 2 + 0.006, key / 2 + 0.006, ink);
    else plate([grow(Q, key)], h * 0.66, ink, z - 0.02, { rd: 0.01, res: S.res * Math.max(1.2, res) });
  }
  Ps.forEach((Q, i) => puff([Q], h, Array.isArray(m) ? m[i] : m, z, { res: S.res * res, ...(flat ? { width: flat } : {}) }));
};
// A live line on its keyline: radius r (a number, or a function of 0..1 along it), a dark stroke behind.
const wire = (pts, r, m, z = 0) => {
  const w = typeof r === 'function' ? r : t => r * (1 - 0.4 * t);
  S.stroke(at(pts, z - 0.025), t => w(t) * 2 + 0.01, 0, dark);
  S.stroke(at(pts, z), w, 0, m);
};
// A four-point star of two crossed blades, r to each point, k of r wide.
const star = ([x, y, z = 0], r, m, k = 0.22) => { for (const a of [0, Math.PI / 2]) blade([x - Math.cos(a) * r, y - Math.sin(a) * r, z], [x + Math.cos(a) * r, y + Math.sin(a) * r, z], r * k, 0.5, m); };
// A faceted crystal over a flat triangle: three facets rising to a peak h over its centroid, a flat back t behind it.
const pyramid = (tri, h, t, m, z = 0, o) => {
  const cx = (tri[0][0] + tri[1][0] + tri[2][0]) / 3, cy = (tri[0][1] + tri[1][1] + tri[2][1]) / 3, planes = [{ n: [0, 0, -1], d: t }];
  tri.forEach((p, i) => {
    const q = tri[(i + 1) % 3], P = [p[0] - cx, p[1] - cy, 0], u = [q[0] - p[0], q[1] - p[1], 0], v = [-P[0], -P[1], h];
    let n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    const l = Math.hypot(...n) * Math.sign(n[0] * P[0] + n[1] * P[1]);
    n = n.map(x => x / l);
    planes.push({ n, d: n[0] * P[0] + n[1] * P[1] });
  });
  const solid = S.poly([cx, cy, z], planes, m, o), size = Math.max(...tri.map(([x, y]) => Math.hypot(x - cx, y - cy)));
  for (const f of solid.faces) f.r = size * 1.1;
  solid.br = size + h + t;
  return solid;
};

function crest(name, draw, res = 0.018) {
  bake(name, res, s => { S = s; s.face = [0, 0, 1]; draw(); }, { fat: 0.54, aoK: 1.1, smooth: 1.4 });
}

return { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon,
  tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, rot, hash, zig, grow, outline, frame, inlay, wire, star, pyramid, S: () => S, use: s => { S = s; } };
};
