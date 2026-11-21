// Flame crests, one per spell (towers.md): ember-orange fire on dark keylines, wrought in charred black iron with
// red-hot edges. Motif: the flame tongue.
module.exports = (kit, { crest, forge, sig, tone, fire, hash, black, bez, circ, at, loopOf, polar, line, plate, puff, ring, gem, shard, G, S, outline, wire, inlay }) => {
const { TAU } = kit;
const char = { ...forge, mod: () => -0.25 }, heat = G(3.8);
const add = (p, q, k = 1) => [p[0] + q[0] * k, p[1] + q[1] * k];
// A glowing outline on its keyline: a dark iron stroke round its rim (cheaper than kit inlay's plate, the same look).
const key = (P, m, z = 0, k = 0.028, h = 0.07) => inlay(P, m, z, { key: k - 0.006, h, traced: true, ink: forge });
// The flame tongue: a lick along cubic spine c, a round root swelling to w at `peak`, tapering to a whipped tip, on a
// keyline that thins to its point. Its heat cools as a flame does, white at the root, orange in the body, red at the tip
// (k shifts it all), the bands dithered into each other. `inward`: a lick drawn in, pointed at the root, hottest at the tip.
const lick = (c, w, k = 5, z = 0, peak = 0.26, inward = false) => {
  const sp = bez(...c, 30), W = t => w * (t < peak ? (inward ? Math.sin(t / peak * Math.PI / 2) : Math.sqrt(1 - (1 - t / peak) ** 2)) : ((1 - t) / (1 - peak)) ** 1.2) + 0.004;
  const P = outline(sp, W);
  for (const side of [P.slice(0, 30), P.slice(30).reverse()]) S().stroke(at(side, z - 0.015), t => 0.028 * (1 - 0.8 * t * t) * (inward ? Math.min(1, 0.3 + 4 * t) : 1), 0, forge);
  puff([P], Math.min(0.06, w * 0.3), tone(sig, (nx, ny, nz, x, y) => {
    let d = 1e9, i = 0;
    sp.forEach(([px, py], j) => { const e = (x - px) ** 2 + (y - py) ** 2; if (e < d) { d = e; i = j; } });
    const t = inward ? 1 - i / 29 : i / 29, r = Math.max(0, 1 - Math.sqrt(d) / W(i / 29));
    return k - 0.35 + 2.2 * (1 - t) ** 1.4 * (0.6 + 0.4 * r) + 0.3 * (hash(x * 317.1 + y * 911.7) - 0.5);
  }), z);
};
// Spine from a to b bowed into an S by s (a fraction of its length; the sign picks the hand, + leans the tip left).
const sway = (a, b, s) => { const d = [b[0] - a[0], b[1] - a[1]], n = [-d[1] * s, d[0] * s]; return [a, add(add(a, d, 1 / 3), n), add(add(a, d, 2 / 3), n, -1.6), b]; };
// Charred iron plate with a red-hot edge.
const iron = (P, d, z = 0) => { plate([P], d, char, z - d / 2); line(at(loopOf(P), z + d / 2 + 0.004), 0.011, heat); };

// DRAGON'S BREATH: a wide fan of seven flame tongues, each licking its own way, bursting from a white-hot iron maw.
crest('dragonsbreath', () => {
  const O = [0, -0.44];
  for (const i of [3, 2, 1, 0]) for (const k of i ? [-1, 1] : [1]) {
    const a = Math.PI / 2 - k * i * 0.42, L = [1.38, 1.1, 1.2, 0.98][i], hand = (i % 2 ? -1 : 1) * (k < 0 && i ? -1 : 1);
    lick(sway(add(O, polar(0.12, a)), add(O, polar(L, a)), hand * [0.12, 0.2, 0.18, 0.22][i]), [0.19, 0.15, 0.16, 0.14][i], [5.3, 4.9, 5.1, 4.8][i], -0.05 * i);
  }
  plate([circ(...O, 0.25, 48), circ(...O, 0.16, 40).reverse()], 0.08, char, 0.08);
  for (const r of [0.25, 0.16]) line(at(loopOf(circ(...O, r, 48)), 0.124), 0.012, heat);
  S().ball([...O, 0.08], [0.17, 0.17, 0.03], fire(5, 6, (x, y) => 1.4 - 60 * ((x - O[0]) ** 2 + (y - O[1]) ** 2)));
}, 0.02);

// KILN LANCE: a white-hot spindle of flame driven up through a slotted kiln vent-ring, its two heat vanes either side.
crest('kilnlance', () => {
  const C = [0, -0.14];
  for (const k of [-1, 1]) {
    const fin = [[k * 0.3, -0.02], [k * 0.74, -0.1], [k * 0.78, -0.16], [k * 0.74, -0.2], [k * 0.3, -0.26]];
    iron(k > 0 ? fin : fin.slice().reverse(), 0.06, -0.06);
    for (const x of [0.42, 0.52, 0.62]) S().stroke([[k * x, -0.06 - 0.06 * (x - 0.3), -0.02], [k * x, -0.22 + 0.04 * (x - 0.3), -0.02]], 0.013, 0.013, G(6));
  }
  plate([circ(...C, 0.36, 48), circ(...C, 0.22, 40).reverse()], 0.08, char, -0.02);
  for (const r of [0.36, 0.22]) line(at(loopOf(circ(...C, r, 48)), 0.024), 0.011, heat);
  for (let i = 0; i < 12; i++) { const a = i * TAU / 12; S().stroke([[...add(C, polar(0.25, a)), 0.03], [...add(C, polar(0.33, a)), 0.03]], 0.016, 0.016, G(6.3)); }
  S().ball([...C, -0.04], [0.22, 0.22, 0.02], black);
  const sp = [[0, -0.72], [0.035, -0.3], [-0.035, 0.4], [0, 0.95]];
  lick(sp, 0.11, 5, 0.08, 0.34);
  S().stroke(at(bez(...sp, 16).slice(2, 12), 0.13), t => 0.026 * Math.sin(Math.PI * (0.15 + 0.85 * t)) + 0.006, 0.005, G(7));
}, 0.02);

// BRIMSTONE BRAZIER: a fire in a black iron hearth at the heart of widening rings: live coals, then a shimmer of heat
// with six embers riding it.
crest('brimstonebrazier', () => {
  const C = [0, 0.13];
  const wave = Array.from({ length: 97 }, (_, i) => add(C, polar(0.74 + 0.035 * Math.sin(i * 14 * TAU / 96), i * TAU / 96 + Math.PI / 2)));
  for (const [r, m, z] of [[0.056, forge, -0.02], [0.036, G(5.2), 0.01]]) S().stroke(at(wave, z), r, r, m);
  for (let q = 0; q < 6; q++) gem([...add(C, polar(0.74, Math.PI / 2 + q * TAU / 6)), 0.05], 0.065, shard(4.5, 7));
  ring(0.55, 0.05, char, [...C, -0.02]);
  for (let i = 0; i < 12; i++) { const a = i * TAU / 12, r = i % 2 ? 0.045 : 0.06; S().ball([...add(C, polar(0.55, a)), 0.04], [r, r, r * 0.7], i % 2 ? shard(3.5, 6) : shard(4.5, 7)); }
  plate([circ(...C, 0.42, 48)], 0.06, char, -0.04);
  line(at(loopOf(circ(...C, 0.42, 48)), -0.008), 0.014, heat);
  lick(sway(add(C, [0, -0.3]), add(C, [0, 0.36]), 0.16), 0.17, 5.3, 0.04, 0.3);
  for (const k of [-1, 1]) lick(sway(add(C, [k * 0.06, -0.3]), add(C, [k * 0.26, 0.08]), k * 0.2), 0.09, 4.9, 0.0, 0.3);
}, 0.02);

// PITCH FUSE: a rope of pitch beads wound in an S with flash-fire racing up it: burnt black where it began, glowing
// hotter bead by bead, a blaze at its head streaming back over the beads it has lit.
crest('pitchfuse', () => {
  const sp = [...bez([-0.56, -0.44], [0.1, -0.6], [0.66, -0.4], [0.38, -0.1], 14), ...bez([0.38, -0.1], [0.14, 0.12], [-0.6, 0.02], [-0.44, 0.36], 14).slice(1),
    ...bez([-0.44, 0.36], [-0.32, 0.64], [0.12, 0.58], [0.3, 0.36], 12).slice(1)];
  const len = [0]; for (let i = 1; i < sp.length; i++) len.push(len[i - 1] + Math.hypot(sp[i][0] - sp[i - 1][0], sp[i][1] - sp[i - 1][1]));
  const L = len[len.length - 1], pt = s => { let i = 1; while (i < len.length - 1 && len[i] < s) i++; const u = (s - len[i - 1]) / (len[i] - len[i - 1]); return add(sp[i - 1], [sp[i][0] - sp[i - 1][0], sp[i][1] - sp[i - 1][1]], u); };
  wire(sp, 0.022, G(4), -0.02);
  const n = 15, step = L / n;
  for (let i = 0; i < n - 1; i++) {
    const p = pt(i * step), u = i / (n - 1), r = 0.06 + 0.02 * u;
    if (u < 0.25) { S().ball([...p, 0], [r, r, r * 0.8], char); line(at(loopOf(circ(...p, r * 0.92, 20)), r * 0.5), 0.011, G(4 + 2 * u)); }
    else key(circ(...p, r, 20), G(3.7 + 2.6 * (u - 0.25) / 0.75), 0.02, 0.026, 0.07);
  }
  const h = sp[sp.length - 1];
  for (const [tip, s, w, k, z] of [[[-0.5, 0.72], 0.16, 0.1, 4.7, -0.07], [[0.5, 0.86], -0.12, 0.08, 4.8, -0.07], [[-0.16, 0.94], 0.14, 0.18, 5.2, -0.02]]) lick(sway(add(h, [0, 0.02]), tip, s), w, k, z, 0.28);
  S().ball([...h, 0.08], 0.06, G(7));
}, 0.02);

// BACKDRAFT CRUCIBLE: six tongues hooked inward like a pinwheel, drawn white-hot into a black heart.
crest('backdraftcrucible', () => {
  const C = [0, 0.14];
  for (let i = 0; i < 6; i++) {
    const a = i * TAU / 6 + 0.3;
    lick([add(C, polar(0.8, a)), add(C, polar(0.84, a + 1.1)), add(C, polar(0.52, a + 1.8)), add(C, polar(0.28, a + 2.0))], 0.09, i % 2 ? 4.8 : 5.1, -0.01 * i, 0.34, true);
  }
  plate([circ(...C, 0.3, 40)], 0.06, char, 0.04);
  line(at(loopOf(circ(...C, 0.3, 40)), 0.072), 0.011, heat);
  ring(0.24, 0.026, G(6.5), [...C, 0.08]);
  S().ball([...C, 0.1], [0.21, 0.21, 0.03], black);
}, 0.02);
};
