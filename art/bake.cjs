// Sculpts the game's Ink Studio models into game/splats/catalog.splat (or $INK_OUT).
// Models live in terrain.cjs, flora.cjs, landmarks.cjs, towers.cjs and actors.cjs; each receives the shared kit below.
const { writeFileSync } = require('node:fs');
const { resolve, join } = require('node:path');
const { gzipSync } = require('node:zlib');
const ink = require(resolve(process.argv[2] ?? '.ink-studio')).load();
const { makeBuilder, makeSculpt, KIT: K } = ink;

// Every material is one ramp, dark to light, with a finish. The game stores (ramp, ambient light, normal) per splat and
// lights it on the GPU, so moon, lamps, spells and the turning camera walk each splat along its own ramp.
const palette = [], ramps = [], rampOf = new Map();
const KIND = { solid: 0, foliage: 1, loose: 2, glow: 3 }; // loose: no surface normal (leaves, strands), lit from both sides
// How a ramp answers light: [specular, gloss, anisotropy, fresnel, sheen, translucency, metal, facet], each 0..1.
const FINISH = {
  stone:   [0.10, 0.30, 0, 0.12, 0, 0, 0, 0],
  marble:  [0.30, 0.55, 0, 0.30, 0, 0.15, 0, 0],
  nacre:   [0.74, 0.72, 0.12, 0.65, 0.18, 0.48, 0.32, 0],
  wet:     [0.55, 0.72, 0, 0.60, 0, 0, 0, 0],       // rain-slick: sheen at grazing angles, tight highlights
  iron:    [0.65, 0.50, 0.75, 0.20, 0, 0, 0.6, 0],  // forged: highlight drawn out along the grain
  steel:   [0.80, 0.68, 0.15, 0.40, 0, 0, 0.8, 0],
  gilt:    [1.00, 0.80, 0.2, 0.35, 0, 0, 1, 0.12],  // burnished: sharp warm glints
  velvet:  [0, 0, 0, 0, 0.70, 0.25, 0, 0],          // moss, turf, fur: light catches the nap at the rim
  leaf:    [0.10, 0.40, 0, 0.10, 0.30, 0.70, 0, 0],
  cloth:   [0, 0, 0, 0, 0.50, 0.15, 0, 0],
  wax:     [0.25, 0.50, 0, 0.20, 0, 0.55, 0, 0],    // bone, candle, mushroom: light soaks through
  crystal: [0.90, 0.90, 0, 0.60, 0, 0.60, 0.3, 1],  // ice, gems: glassy rim, facets that flash
  none:    [0, 0, 0, 0, 0, 0, 0, 0],
};
function ramp(kind, finish, list) {
  if (list.length > 8 || ramps.length > 254) throw Error('Ramps hold at most 8 colors, 255 ramps');
  const first = palette.length;
  palette.push(...list);
  const m = { r: list.map((_, i) => first + i) };
  rampOf.set(m.r, ramps.length);
  ramps.push({ kind, finish, list });
  return m;
}
const material = (...list) => ramp(KIND.solid, 'stone', list);
const metal = (...list) => ({ ...ramp(KIND.solid, 'iron', list), gl: true });
const glow = (...list) => ({ ...ramp(KIND.glow, 'none', list), em: true });
/// Gives m's ramp a named finish.
function finish(name, m) {
  if (!FINISH[name]) throw Error(`No finish ${name}`);
  ramps[rampOf.get(m.r)].finish = name;
  return m;
}

// The world is moonstone and ink: every ramp of stone, soil and leaf runs from indigo shadow through cold slate or
// teal to a pale light. Warm and saturated color belongs to flame and to magic.
const slate     = material(0x0b0a1c, 0x14182e, 0x1f2b45, 0x30455d, 0x4c6476, 0x7c97a0);
const darkStone = material(0x070714, 0x0d1122, 0x161f35, 0x25354b, 0x3c5164);
const road      = finish('wet', material(0x0e1024, 0x1b2340, 0x303e5c, 0x4c5d7a, 0x73849c, 0xa6b2c0));
const soil      = material(0x05091a, 0x09131f, 0x0f2029, 0x183036, 0x274748);
const moss      = finish('velvet', material(0x050c18, 0x081b22, 0x0d2e2e, 0x16463d, 0x266250, 0x468568));
const bark      = material(0x0a0b18, 0x131824, 0x1f2a36, 0x33424c);

const darkIron  = metal(0x0a0e16, 0x18202c, 0x2d3948, 0x4d5d6e, 0x7d8f9e);
const silver    = finish('steel', metal(0x1f2f3b, 0x3e596b, 0x6c8d9e, 0xa7c9cc, 0xe4f2ea));
const bronze    = finish('steel', metal(0x281e1d, 0x543c2c, 0x88623d, 0xc09864, 0xf2d99b));
const obsidian  = finish('steel', metal(0x06080f, 0x0e1320, 0x1b2336, 0x313e59));

const gold      = glow(0xb86228, 0xefad52, 0xffd98a, 0xfff4cc);
const ghost     = finish('crystal', glow(0x1f537a, 0x3f95bf, 0x75d3e8, 0xc8fff9));
const moon      = glow(0x22689c, 0x4dbbd4, 0xa8fff0);
const ember     = glow(0x9e240e, 0xe8581a, 0xffa33b, 0xfff0a8);
const toxic     = glow(0x2b5916, 0x5aa828, 0xa2e848, 0xeaffb0);
const crimson   = finish('cloth', material(0x190913, 0x381222, 0x611f32, 0x8f3742, 0xbe615a));
const bone      = finish('wax', material(0x152538, 0x324d61, 0x617f91, 0x9eb8bf, 0xe6e8d5));
const blue      = material(0x0d1c2e, 0x19374a, 0x285d6b, 0x4a9498, 0x82cfc4);
const dark      = material(0x04050c, 0x090c18, 0x111a2a);

// Packed builder color -> palette index, ramp, stop (first ramp wins for a shared color).
const colorIndex = new Map(), paletteRamp = [], paletteStop = [];
function indexPalette() {
  for (let id = 0, index = 0; id < ramps.length; id++)
    ramps[id].list.forEach((h, k) => {
      if (index++ < paletteRamp.length) return;
      const packed = (h >> 16) + ((h >> 8) & 255) * 256 + (h & 255) * 65536;
      if (!colorIndex.has(packed)) colorIndex.set(packed, paletteRamp.length);
      paletteRamp.push(id);
      paletteStop.push(k);
    });
}

road.mod = (x, y, z) => 0.14 * Math.sin(13 * x - 11 * z) + 0.08 * Math.sin(34 * z + x * 27);
slate.mod = (x, y, z) => 0.08 * Math.sin(17 * x + 13 * y - 9 * z);

const archive = [];
const TAU = Math.PI * 2;
const upright = [[1, 0, 0], [0, 0, 1], [0, -1, 0]];

function rotY(a) {
  const c = Math.cos(a), s = Math.sin(a);
  return [[c, 0, -s], [0, 1, 0], [s, 0, c]];
}
function rotX(a) {
  const c = Math.cos(a), s = Math.sin(a);
  return [[1, 0, 0], [0, c, s], [0, -s, c]];
}
function rotZ(a) {
  const c = Math.cos(a), s = Math.sin(a);
  return [[c, s, 0], [-s, c, 0], [0, 0, 1]];
}
function mul3(A, B) {
  return [0, 1, 2].map(i => [0, 1, 2].map(j => A[i][0] * B[0][j] + A[i][1] * B[1][j] + A[i][2] * B[2][j]));
}
function arcPts(cx, cy, r, a0, a1, n, zFn = () => 0, rx = 1, ry = 1) {
  return Array.from({ length: n }, (_, i) => {
    const t = i / (n - 1), a = a0 + (a1 - a0) * t;
    return [cx + Math.cos(a) * r * rx, cy + Math.sin(a) * r * ry, zFn(t, a)];
  });
}

// Bilateral smoothing of baked light across same-ramp neighbors: keeps form shading, drops per-splat speckle. Also finds
// how the surface curves at each splat, and how the smoothed light slopes across it (so a band of the stepped ramp
// crosses a dab where the light does, not around its outline).
function smooth(n, data, rampId, light, normal, radius, curvature, slope) {
  const cell = radius, grid = new Map(), key = (x, y, z) => `${x},${y},${z}`;
  for (let i = 0; i < n; i++) {
    const k = key(Math.floor(data[i * 16] / cell), Math.floor(data[i * 16 + 1] / cell), Math.floor(data[i * 16 + 2] / cell));
    (grid.get(k) || grid.set(k, []).get(k)).push(i);
  }
  // Calls visit(j, offset to j, weight, distance squared) for the neighbors of i that lie on the same surface.
  const near = (i, visit) => {
    const x = data[i * 16], y = data[i * 16 + 1], z = data[i * 16 + 2];
    const cx = Math.floor(x / cell), cy = Math.floor(y / cell), cz = Math.floor(z / cell);
    for (let dz = -1; dz <= 1; dz++) for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++)
      for (const j of grid.get(key(cx + dx, cy + dy, cz + dz)) || []) {
        if (j === i || rampId[j] !== rampId[i] || !normal[j]) continue;
        const px = data[j * 16] - x, py = data[j * 16 + 1] - y, pz = data[j * 16 + 2] - z;
        const distance2 = px * px + py * py + pz * pz, d2 = distance2 / (radius * radius);
        const facing = normal[i][0] * normal[j][0] + normal[i][1] * normal[j][1] + normal[i][2] * normal[j][2];
        if (d2 <= 1 && facing >= 0.55) visit(j, px, py, pz, (1 - d2) * facing * facing, distance2);
      }
  };
  const out = light.slice();
  for (let i = 0; i < n; i++) {
    if (!normal[i]) continue;
    let sum = light[i] * 2, weight = 2, turn = 0, span = 0;
    near(i, (j, px, py, pz, w, distance2) => {
      sum += light[j] * w;
      weight += w;
      turn += w * (px * (normal[j][0] - normal[i][0]) + py * (normal[j][1] - normal[i][1]) + pz * (normal[j][2] - normal[i][2]));
      span += w * distance2;
    });
    out[i] = sum / weight;
    curvature[i] = span > 1e-8 ? turn / span : 0;
  }
  // Least squares for the light's gradient in each splat's tangent plane.
  for (let i = 0; i < n; i++) {
    if (!normal[i]) continue;
    const [u, v] = tangents(normal[i]);
    let uu = 0, uv = 0, vv = 0, ul = 0, vl = 0;
    near(i, (j, px, py, pz, w) => {
      const du = px * u[0] + py * u[1] + pz * u[2], dv = px * v[0] + py * v[1] + pz * v[2], dl = out[j] - out[i];
      uu += w * du * du; uv += w * du * dv; vv += w * dv * dv; ul += w * du * dl; vl += w * dv * dl;
    });
    const det = uu * vv - uv * uv;
    if (det < 1e-12) continue;
    const gu = (vv * ul - uv * vl) / det, gv = (uu * vl - uv * ul) / det;
    for (let k = 0; k < 3; k++) slope[i * 3 + k] = gu * u[k] + gv * v[k];
  }
  return out;
}

// Tangent frame of a unit normal, singular only straight down.
function tangents([x, y, z]) {
  const a = 1 / (1 + Math.max(y, -0.9999)), b = -x * z * a;
  return [[1 - x * x * a, -x, b], [b, -z, 1 - z * z * a]];
}

// Draws a dab back from an edge it overhangs. `off(x, y, z)` is the distance to the sculpture's surface: where it grows
// along the dab's own plane the surface has ended (a corner, a rim, a tight curve), and a disc left hanging past it
// scallops the silhouette. The dab is narrowed across the edge and moved inward so it still covers its near side.
function trim(data, p, normal, off) {
  const c = [data[p], data[p + 1], data[p + 2]], [u, v] = tangents(normal);
  const spread = e => [data[p + 4] * e[0] + data[p + 5] * e[1] + data[p + 6] * e[2], data[p + 5] * e[0] + data[p + 8] * e[1] + data[p + 9] * e[2], data[p + 6] * e[0] + data[p + 9] * e[1] + data[p + 10] * e[2]];
  const away = (e, d) => Math.abs(off(c[0] + e[0] * d, c[1] + e[1] * d, c[2] + e[2] * d));
  for (let pass = 0; pass < 2; pass++) {
    let worst = 0, edge, reach, slack;
    for (let k = 0; k < 8; k++) {
      const e = u.map((x, i) => x * Math.cos(k * Math.PI / 4) + v[i] * Math.sin(k * Math.PI / 4)), a = spread(e);
      const r = 1.73 * Math.sqrt(a[0] * e[0] + a[1] * e[1] + a[2] * e[2]), far = away(e, r) / r;
      if (far > worst) [worst, edge, reach, slack] = [far, e, r, 0.19 * r];
    }
    if (worst <= 0.19 || away(edge, 0) > slack) return;
    // How far the surface runs each way across the edge.
    const run = e => {
      let lo = 0, hi = reach;
      for (let i = 0; i < 4; i++) away(e, (lo + hi) / 2) > slack ? hi = (lo + hi) / 2 : lo = (lo + hi) / 2;
      return lo;
    };
    const fore = run(edge), back = away(edge, -reach) > slack ? run(edge.map(x => -x)) : reach;
    const a = spread(edge), k = (1 - Math.max((fore + back) / (2 * reach), 0.2) ** 2) / (a[0] * edge[0] + a[1] * edge[1] + a[2] * edge[2]);
    data[p + 4] -= k * a[0] * a[0]; data[p + 5] -= k * a[0] * a[1]; data[p + 6] -= k * a[0] * a[2];
    data[p + 8] -= k * a[1] * a[1]; data[p + 9] -= k * a[1] * a[2]; data[p + 10] -= k * a[2] * a[2];
    for (let i = 0; i < 3; i++) c[i] = data[p + i] += edge[i] * (fore - back) / 2;
  }
}

// Surface normal of a splat the sculptor did not report (a leaf, a blade): a flat dab faces along its thin axis, a strand
// turns its side to the sky. Leaves face up or down alike, so the upward one is taken.
function looseNormal(c00, c01, c02, c11, c12, c22) {
  // Power iteration for the long axis, then on the remainder for the middle one; the thin axis is their cross.
  const mul = (v, k) => [c00 * v[0] + c01 * v[1] + c02 * v[2] - k * v[0], c01 * v[0] + c11 * v[1] + c12 * v[2] - k * v[1], c02 * v[0] + c12 * v[1] + c22 * v[2] - k * v[2]];
  const unit = v => { const l = Math.hypot(...v) || 1; return v.map(x => x / l); };
  let a = [0.577, 0.577, 0.577], la = 0;
  for (let i = 0; i < 24; i++) { const m = mul(a, 0); la = Math.hypot(...m); a = unit(m); }
  const trace = c00 + c11 + c22;
  let b = unit([a[1], -a[0], 0.3]), lb = 0;
  for (let i = 0; i < 24; i++) {
    let m = mul(b, 0);
    const d = m[0] * a[0] + m[1] * a[1] + m[2] * a[2];
    m = m.map((x, k) => x - d * a[k]);
    lb = Math.hypot(...m);
    b = unit(m);
  }
  const thin = trace - la - lb;
  let n = lb > 4 * Math.max(thin, 1e-12) && la < 9 * lb
    ? [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]
    : unit([-a[0] * a[1], 1.35 - a[1] * a[1], -a[2] * a[1]]);
  if (n[1] < 0) n = n.map(x => -x);
  return unit(n);
}

const only = process.env.INK_ONLY?.split(','); // bake just the models whose names start with one of these
function bake(name, res, build, opts = {}) {
  if (only && !only.some(key => name.startsWith(key))) return;
  const seed = [...name].reduce((acc, c) => (Math.imul(acc, 31) + c.charCodeAt(0)) | 0, 1529);
  const builder = makeBuilder(seed, palette, { renderMetadata: false });
  const s = K.sculpt(makeSculpt(builder));
  // No sun in the bake: the stored light is sky and occlusion, and the moon is cast at run time.
  Object.assign(s, {
    res,
    fat: opts.fat ?? 0.56,
    amb: opts.amb ?? 0.14,
    sky: opts.sky ?? 0.22,
    sunK: 0,
    aoK: opts.aoK ?? 1.38,
  });
  const taps = [];
  s.tap = (r, t, nx, ny, nz) => { taps[builder.count()] = { ramp: r, light: t, normal: [nx, ny, nz] }; };
  // A stroke: one long dab a step along the path, radius r0 to r1 (or a function of 0..1). It has no surface to sample,
  // so it stays clean however thin it is. It is lit as if it faced `face` (default: s.face, else out and up from the model's axis).
  s.stroke = (pts, r0, r1, m, face = s.face) => {
    const radius = typeof r0 === 'function' ? r0 : t => r0 + (r1 - r0) * t;
    const lengths = pts.slice(1).map((p, i) => Math.hypot(p[0] - pts[i][0], p[1] - pts[i][1], p[2] - pts[i][2])), total = lengths.reduce((a, b) => a + b, 0);
    const stops = m.r.length, level = m.em ? m.v ?? 1 : (0.34 + (m.b || 0) + (m.mod ? m.mod(...pts[0], 1) : 0)) / 0.6;
    for (let i = 0, run = 0; i < lengths.length; run += lengths[i++]) {
      if (lengths[i] < 1e-6) continue;
      const a = pts[i], axis = pts[i + 1].map((v, k) => (v - a[k]) / lengths[i]);
      const n = Math.max(1, Math.round(lengths[i] / Math.max(2.5 * radius((run + lengths[i] / 2) / total), 0.012)));
      for (let k = 0; k < n; k++) {
        const along = (k + 0.5) / n * lengths[i], at = axis.map((v, j) => a[j] + v * along), r = Math.max(radius((run + along) / total), 0.0025);
        const color = m.tex?.(...at, 0.7, 0, 0, 0.7) ?? m.r[Math.max(0, Math.min(stops - 1, Math.round(level * stops - 0.5)))];
        const toward = face ?? [at[0], 0.6 * Math.hypot(at[0], at[2]) + 1e-3, at[2]], lean = toward[0] * axis[0] + toward[1] * axis[1] + toward[2] * axis[2];
        const normal = toward.map((v, j) => v - axis[j] * lean), length = Math.hypot(...normal);
        if (length > 1e-4) taps[builder.count()] = { loose: true, ramp: m.r, light: m.em ? level : level * 0.6, normal: normal.map(v => v / length) };
        builder.stick(...at, axis, Math.max(1.45 * lengths[i] / n, r) / 1.73, r / 1.73, builder.P[color], 3);
      }
    }
  };
  // A tube thinner than its sampling would come out as a string of beads: it is drawn as a stroke.
  const tube = s.tube;
  s.tube = (pts, r0, r1, m, o = {}) => {
    const widest = Math.max(...[0, 0.25, 0.5, 0.75, 1].map(t => typeof r0 === 'function' ? r0(t) : r0 + (r1 - r0) * t));
    return o.neg || o.hold || o.g || widest > (o.res || s.res) * 1.25 ? tube(pts, r0, r1, m, o) : s.stroke(pts, r0, r1, m, o.face);
  };
  build(s, builder);
  s.bake();
  const { count, data } = builder.finish();
  indexPalette();
  const rampId = new Uint8Array(count), light = new Float32Array(count), hasSky = new Uint8Array(count), faces = [];
  let litCount = 0;
  for (let i = 0; i < count; i++) {
    const index = colorIndex.get(data[i * 16 + 7]);
    if (index === undefined) throw Error(`${name}: splat color outside the palette`);
    const tap = taps[i], tapped = tap && !tap.loose && rampOf.has(tap.ramp) && tap.ramp.includes(index);
    rampId[i] = paletteRamp[index];
    // A leaf or blade the sculptor toned itself keeps that tone as its share of sky light.
    light[i] = tapped ? Math.min(0.999, Math.max(0, tap.light))
      : (ramps[rampId[i]].kind === KIND.glow ? 1 : 0.6) * (paletteStop[index] + 0.5) / ramps[rampId[i]].list.length;
    if (tapped) { hasSky[i] = 1; litCount++; }
    faces[i] = tap?.normal;
  }
  const curvature = new Float32Array(count), slope = new Float32Array(count * 3);
  const lit = opts.smooth === 0 ? light : smooth(count, data, rampId, light, faces.map((face, i) => taps[i]?.loose ? undefined : face), res * (opts.smooth ?? 1.7), curvature, slope);
  const key = Buffer.from(name, 'ascii');
  const record = Buffer.alloc(1 + key.length + 4 + count * 46);
  record[0] = key.length;
  key.copy(record, 1);
  record.writeUInt32LE(count, 1 + key.length);
  let offset = 5 + key.length;
  for (let i = 0; i < count; i++) {
    const p = i * 16;
    const { kind } = ramps[rampId[i]];
    const blade = kind === KIND.solid && (data[p + 11] & 15) === 11;
    const n = faces[i] ?? looseNormal(data[p + 4], data[p + 5], data[p + 6], data[p + 8], data[p + 9], data[p + 10]);
    // Keep the sampled tangent footprint. Thick surfels let edge colors stick through the adjacent face.
    const loose = !faces[i] || taps[i].loose === true;
    if (!loose && !blade) {
      const [nx, ny, nz] = n;
      const a = data[p + 4] * nx + data[p + 5] * ny + data[p + 6] * nz;
      const b = data[p + 5] * nx + data[p + 8] * ny + data[p + 9] * nz;
      const c = data[p + 6] * nx + data[p + 9] * ny + data[p + 10] * nz;
      const k = 0.90 / Math.max(1e-15, nx * a + ny * b + nz * c);
      data[p + 4] -= k * a * a; data[p + 5] -= k * a * b; data[p + 6] -= k * a * c;
      data[p + 8] -= k * b * b; data[p + 9] -= k * b * c; data[p + 10] -= k * c * c;
      trim(data, p, n, s.sdf);
    }
    const xx = Math.sqrt(Math.max(1e-10, data[p + 4]));
    const yx = data[p + 5] / xx;
    const zx = data[p + 6] / xx;
    const yy = Math.sqrt(Math.max(1e-10, data[p + 8] - yx * yx));
    const zy = (data[p + 9] - zx * yx) / yy;
    const zz = Math.sqrt(Math.max(1e-10, data[p + 10] - zx * zx - zy * zy));
    for (const f of [data[p], data[p + 1], data[p + 2], xx, yx, zx, yy, zy, zz]) {
      if (!Number.isFinite(f)) throw Error(`Invalid splat in ${name}`);
      record.writeFloatLE(f, offset);
      offset += 4;
    }
    // How much of the open sky's light reached it: creases and undersides take less of every later light too.
    const open = hasSky[i] ? Math.min(1, lit[i] / (s.amb + s.sky * (0.5 + 0.5 * n[1]))) : 1;
    record[offset++] = rampId[i];
    record[offset++] = Math.round(lit[i] * 255);
    record[offset++] = kind === KIND.glow ? kind : blade ? KIND.foliage : loose ? KIND.loose : KIND.solid;
    record[offset++] = Math.round(open * 255);
    const l1 = Math.abs(n[0]) + Math.abs(n[1]) + Math.abs(n[2]);
    const ox = n[0] / l1, oz = n[2] / l1;
    for (const v of n[1] >= 0 ? [ox, oz] : [(1 - Math.abs(oz)) * (ox < 0 ? -1 : 1), (1 - Math.abs(ox)) * (oz < 0 ? -1 : 1)])
      record.writeInt8(Math.round(v * 127), offset++);
    const footprint = Math.sqrt((data[p + 4] + data[p + 8] + data[p + 10]) / 2);
    record.writeInt8(Math.round(127 * Math.max(-1, Math.min(1, curvature[i] * footprint))), offset++);
    // The light's change over one footprint, in units of half the ramp.
    for (let k = 0; k < 3; k++) record.writeInt8(Math.round(127 * Math.max(-1, Math.min(1, slope[i * 3 + k] * footprint * 2))), offset++);
  }
  console.log(`${name.padEnd(14)} ${count.toLocaleString().padStart(7)} splats, ${Math.round(100 * litCount / count)}% lit`);
  archive.push(record);
}

const bump = [0.032, 13];
function block(s, center, half, mat = slate, options = {}) {
  s.box(center, half, mat, { bump, rd: 0.015, ...options });
}

const kit = { K, bake, block, material, metal, glow, finish, TAU, upright, rotX, rotY, rotZ, mul3, arcPts, slate, darkStone, road, soil, moss, bark, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, toxic, crimson, bone, blue, dark };
for (const part of ['terrain', 'flora', 'landmarks', 'towers', 'actors']) require(`./${part}.cjs`)(kit);

const header = [Buffer.from('INK5'), Buffer.from([ramps.length])];
for (const { finish, list } of ramps)
  header.push(Buffer.from([list.length, ...FINISH[finish].map(v => Math.round(v * 255)), ...list.flatMap(h => [h >> 16, (h >> 8) & 255, h & 255])]));
writeFileSync(process.env.INK_OUT || join(__dirname, '../game/splats/catalog.splat'), gzipSync(Buffer.concat([...header, ...archive]), { level: 9 }));
console.log(`Wrote ${process.env.INK_OUT || 'game/splats/catalog.splat'}`);
