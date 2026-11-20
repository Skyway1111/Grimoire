// Sculpts the game's Ink Studio models into game/splats/catalog.splat (or $INK_OUT).
// Models live in terrain.cjs, flora.cjs, landmarks.cjs, towers.cjs and actors.cjs; each receives the shared kit below.
const { writeFileSync } = require('node:fs');
const { resolve, join } = require('node:path');
const { gzipSync } = require('node:zlib');
const ink = require(resolve(process.argv[2] ?? '.ink-studio')).load();
const { makeBuilder, makeSculpt, KIT: K } = ink;

// Every material is one ramp, dark to light. The game stores (ramp, light) per splat and resolves color on the GPU,
// so night, spell light, and fog walk each splat along its own ramp.
const palette = [], ramps = [], rampOf = new Map();
const KIND = { matte: 0, foliage: 1, metal: 2, glow: 3 };
function ramp(kind, list) {
  if (list.length > 8 || ramps.length > 254) throw Error('Ramps hold at most 8 colors, 255 ramps');
  const first = palette.length;
  palette.push(...list);
  const m = { r: list.map((_, i) => first + i) };
  rampOf.set(m.r, ramps.length);
  ramps.push({ kind, list });
  return m;
}
const material = (...list) => ramp(KIND.matte, list);
const metal = (...list) => ({ ...ramp(KIND.metal, list), gl: true });
const glow = (...list) => ({ ...ramp(KIND.glow, list), em: true });

// Deep nocturnal dark-fantasy palette inspired by Sunken Causeway, Animal Well & Elden Ring crests.
const slate     = material(0x0f1a24, 0x1c2c38, 0x2e434f, 0x486068, 0x6c8788, 0x99b2ad);
const darkStone = material(0x091018, 0x131e29, 0x20303d, 0x344854, 0x526a73);
const road      = material(0x161d2e, 0x283244, 0x404c5e, 0x5e6978, 0x868f99, 0xb2b6ba);
const soil      = material(0x07131c, 0x0e202a, 0x162e35, 0x234144, 0x375955);
const moss      = material(0x07181d, 0x0d2b2e, 0x18453c, 0x2d664e, 0x4d8c65, 0x7cb57e);
const pine      = material(0x06121b, 0x0b232d, 0x133840, 0x205254, 0x3b766c, 0x6ca28d);
const canopy    = material(0x071522, 0x0e2633, 0x173f42, 0x285e55, 0x48826c, 0x78ac89);
const vesperLeaf= material(0x0f1024, 0x1d1c3d, 0x332d5e, 0x554586, 0x826ab0, 0xb79bd6);
const bark      = material(0x0d151c, 0x18232a, 0x29383c, 0x425756);

const darkIron  = metal(0x0a0e16, 0x18202c, 0x2d3948, 0x4d5d6e, 0x7d8f9e);
const silver    = metal(0x1f2f3b, 0x3e596b, 0x6c8d9e, 0xa7c9cc, 0xe4f2ea);
const bronze    = metal(0x281e1d, 0x543c2c, 0x88623d, 0xc09864, 0xf2d99b);
const obsidian  = metal(0x06080f, 0x0e1320, 0x1b2336, 0x313e59);

const gold      = glow(0xb86228, 0xefad52, 0xffd98a, 0xfff4cc);
const ghost     = glow(0x1f537a, 0x3f95bf, 0x75d3e8, 0xc8fff9);
const moon      = glow(0x22689c, 0x4dbbd4, 0xa8fff0);
const ember     = glow(0x9e240e, 0xe8581a, 0xffa33b, 0xfff0a8);
const toxic     = glow(0x2b5916, 0x5aa828, 0xa2e848, 0xeaffb0);
const crimson   = material(0x190913, 0x381222, 0x611f32, 0x8f3742, 0xbe615a);
const bone      = material(0x152538, 0x324d61, 0x617f91, 0x9eb8bf, 0xe6e8d5);
const blue      = material(0x0d1c2e, 0x19374a, 0x285d6b, 0x4a9498, 0x82cfc4);
const enamel    = material(0x0e1429, 0x1c2645, 0x2f3e66, 0x4a5e8c);
const dark      = material(0x06090f, 0x0c131d, 0x16212f);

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

// Bilateral smoothing of baked light across same-ramp neighbors: keeps form shading, drops per-splat speckle.
function smooth(n, data, rampId, light, normal, radius) {
  const cell = radius, grid = new Map(), key = (x, y, z) => `${x},${y},${z}`;
  for (let i = 0; i < n; i++) {
    const k = key(Math.floor(data[i * 16] / cell), Math.floor(data[i * 16 + 1] / cell), Math.floor(data[i * 16 + 2] / cell));
    (grid.get(k) || grid.set(k, []).get(k)).push(i);
  }
  const out = light.slice();
  for (let i = 0; i < n; i++) {
    if (!normal[i]) continue;
    const x = data[i * 16], y = data[i * 16 + 1], z = data[i * 16 + 2];
    const cx = Math.floor(x / cell), cy = Math.floor(y / cell), cz = Math.floor(z / cell);
    let sum = light[i] * 2, weight = 2;
    for (let dz = -1; dz <= 1; dz++) for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++)
      for (const j of grid.get(key(cx + dx, cy + dy, cz + dz)) || []) {
        if (j === i || rampId[j] !== rampId[i] || !normal[j]) continue;
        const d2 = ((data[j * 16] - x) ** 2 + (data[j * 16 + 1] - y) ** 2 + (data[j * 16 + 2] - z) ** 2) / (radius * radius);
        const facing = normal[i][0] * normal[j][0] + normal[i][1] * normal[j][1] + normal[i][2] * normal[j][2];
        if (d2 > 1 || facing < 0.55) continue;
        const w = (1 - d2) * facing * facing;
        sum += light[j] * w;
        weight += w;
      }
    out[i] = sum / weight;
  }
  return out;
}

function bake(name, res, build, opts = {}) {
  const seed = [...name].reduce((acc, c) => (Math.imul(acc, 31) + c.charCodeAt(0)) | 0, 1529);
  const builder = makeBuilder(seed, palette, { renderMetadata: false });
  const s = K.sculpt(makeSculpt(builder));
  Object.assign(s, {
    res,
    fat: opts.fat ?? 0.56,
    amb: opts.amb ?? 0.14,
    sky: opts.sky ?? 0.22,
    sunK: opts.sunK ?? 0.72,
    aoK: opts.aoK ?? 1.38,
    shLen: opts.shLen ?? 3.5,
  });
  const taps = [];
  s.tap = (r, t, nx, ny, nz) => { taps[builder.count()] = [r, t, nx, ny, nz]; };
  build(s, builder);
  s.bake();
  const { count, data } = builder.finish();
  indexPalette();
  const rampId = new Uint8Array(count), light = new Float32Array(count), normal = [];
  for (let i = 0; i < count; i++) {
    const index = colorIndex.get(data[i * 16 + 7]);
    if (index === undefined) throw Error(`${name}: splat color outside the palette`);
    const tap = taps[i], tapped = tap && rampOf.has(tap[0]) && tap[0].includes(index);
    rampId[i] = paletteRamp[index];
    light[i] = tapped ? Math.min(0.999, Math.max(0, tap[1])) : (paletteStop[index] + 0.5) / ramps[rampId[i]].list.length;
    normal[i] = tapped ? [tap[2], tap[3], tap[4]] : null;
  }
  const lit = opts.smooth === 0 ? light : smooth(count, data, rampId, light, normal, res * (opts.smooth ?? 1.7));
  const key = Buffer.from(name, 'ascii');
  const record = Buffer.alloc(1 + key.length + 4 + count * 40);
  record[0] = key.length;
  key.copy(record, 1);
  record.writeUInt32LE(count, 1 + key.length);
  let offset = 5 + key.length;
  for (let i = 0; i < count; i++) {
    const p = i * 16;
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
    const kind = ramps[rampId[i]].kind === KIND.matte && (data[p + 11] & 15) === 11 ? KIND.foliage : ramps[rampId[i]].kind;
    record[offset++] = rampId[i];
    record[offset++] = Math.round(lit[i] * 255);
    record[offset++] = kind;
    record[offset++] = 0;
  }
  console.log(`${name.padEnd(14)} ${count.toLocaleString().padStart(7)} splats, ${Math.round(100 * normal.filter(Boolean).length / count)}% lit`);
  archive.push(record);
}

const bump = [0.032, 13];
function block(s, center, half, mat = slate, options = {}) {
  s.box(center, half, mat, { bump, rd: 0.015, ...options });
}

const kit = { K, bake, block, material, metal, glow, TAU, upright, rotX, rotY, rotZ, mul3, arcPts, slate, darkStone, road, soil, moss, pine, canopy, vesperLeaf, bark, darkIron, silver, bronze, obsidian, gold, ghost, moon, ember, toxic, crimson, bone, blue, enamel, dark };
for (const part of ['terrain', 'flora', 'landmarks', 'towers', 'actors']) require(`./${part}.cjs`)(kit);

const header = [Buffer.from('INK2'), Buffer.from([ramps.length])];
for (const { kind, list } of ramps) header.push(Buffer.from([list.length, kind, ...list.flatMap(h => [h >> 16, (h >> 8) & 255, h & 255])]));
writeFileSync(process.env.INK_OUT || join(__dirname, '../game/splats/catalog.splat'), gzipSync(Buffer.concat([...header, ...archive]), { level: 9 }));
console.log(`Wrote ${process.env.INK_OUT || 'game/splats/catalog.splat'}`);
