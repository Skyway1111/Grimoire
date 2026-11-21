// Flame crests, one per spell (towers.md).
module.exports = (kit, { crest, forge, lumen, sig, nacre, tone, fire, shard, hot, lit, jewel, ice, gilded, pitch, black, bez, sym, circ, at, loopOf, polar, ribbon, tube, line, plate, puff, ring, ball, gem, trim, crystal, blade, G, steel, S }) => {
const { TAU, upright, silver, bronze, gold, ghost, moon, ember, toxic, darkIron, darkStone, slate, obsidian, dark, material, metal, glow, finish } = kit;
// Points turned by a about the origin, then moved to o.
const turn = (pts, a, o = [0, 0]) => pts.map(([x, y, z]) => [o[0] + x * Math.cos(a) - y * Math.sin(a), o[1] + x * Math.sin(a) + y * Math.cos(a), z]);
// Flame tongue on spine c (bezier) at depth z: white at the root cooling to tint at the tip, its sides inked so a tongue
// laid over another parts from it cleanly.
const tongue = (c, w0, z, hot0, hot1) => {
  const sp = bez(...c, 18), y0 = c[0][1], y1 = c[3][1], L = ribbon(sp, t => w0 * (1 - t) ** 0.75);
  puff([L], 0.07, tone(sig, (nx, ny, nz, x, y) => hot1 + (hot0 - hot1) * (1 - Math.max(0, Math.min(1, (y - y0) / (y1 - y0)))) ** 1.6), z, { res: S().res * 1.3 });
  line(at(L, z + 0.02), 0.011, black);
};

// DRAGON'S BREATH: forged brazier crowned by a fan of five flame tongues, gilt scrolls tracing its heat.
crest('dragonsbreath', () => {
  const bowl = [...circ(0, -0.3, 0.46, 22, Math.PI, TAU).map(([x, y]) => [x, -0.3 + (y + 0.3) * 0.62]), [0.46, -0.3], [0.22, -0.335], [0, -0.35], [-0.22, -0.335]];
  plate([bowl], 0.13);
  trim(bowl.slice(0, 23), 0.066, 0.014);
  line([[-0.49, -0.29, 0.05], [0, -0.36, 0.075], [0.49, -0.29, 0.05]], 0.022);
  for (const k of [-1, 1]) blade([k * 0.2, -0.5], [k * 0.3, -0.72], 0.04, 0.25, forge, steel);
  blade([0, -0.5], [0, -0.74], 0.045, 0.3, gilded);
  tongue([[0, -0.32], [-0.2, 0.06], [0.18, 0.42], [0.0, 0.92]], 0.17, 0.05, 7, 4.4);
  for (const k of [-1, 1]) {
    tongue([[k * 0.1, -0.32], [k * 0.36, -0.04], [k * 0.44, 0.36], [k * 0.26, 0.7]], 0.13, 0, 6.6, 4);
    tongue([[k * 0.24, -0.3], [k * 0.58, -0.2], [k * 0.74, 0.1], [k * 0.6, 0.42]], 0.1, -0.05, 6.2, 3.6);
    line(bez([k * 0.49, -0.28, -0.05], [k * 0.86, -0.08, -0.05], [k * 0.8, 0.5, -0.05], [k * 0.46, 0.7, -0.05], 16), 0.018, gilded, 0.008);
    ball([k * 0.36, 0.84, 0], 0.03, G(6));
  }
});

// KILN LANCE: slotted siege-kiln, twin heat-vanes swept up from its neck like horns, a long white-hot jet driven straight up.
crest('kilnlance', () => {
  const kiln = sym([[0, 0.02], [0.1, 0.02], [0.12, -0.22], [0.25, -0.34], [0.28, -0.56], [0.18, -0.72], [0, -0.75]]);
  plate([kiln], 0.14, pitch);
  trim(loopOf(kiln), 0.07, 0.014);
  for (const [y, w] of [[-0.06, 0.06], [-0.17, 0.07]]) puff([[[-w, y - 0.03], [w, y - 0.03], [w, y + 0.03], [-w, y + 0.03]]], 0.17, G(6.5));
  const mouth = sym([[0, -0.36], [0.08, -0.4], [0.12, -0.5], [0.12, -0.64], [0, -0.64]]);
  puff([mouth], 0.17, fire(5, 7));
  trim(loopOf(mouth), 0.075, 0.011);
  for (const k of [-1, 1]) {
    const vane = [...bez([k * 0.1, -0.24], [k * 0.4, -0.3], [k * 0.56, -0.08], [k * 0.54, 0.34], 10), ...bez([k * 0.54, 0.34], [k * 0.44, 0.06], [k * 0.3, -0.06], [k * 0.1, -0.06], 10).slice(1)];
    plate([k > 0 ? vane : vane.slice().reverse()], 0.07, forge, -0.015);
    trim(loopOf(vane), 0.02, 0.012);
    for (const [f, L] of [[0.3, 0.07], [0.5, 0.08], [0.7, 0.07]]) {
      const p = bez([k * 0.1, -0.15], [k * 0.4, -0.18], [k * 0.52, -0.02], [k * 0.5, 0.3], 11)[Math.round(f * 10)];
      line([[p[0] - k * L * 0.5, p[1] - L * 0.6, 0.026], [p[0] + k * L * 0.5, p[1] + L * 0.6, 0.026]], 0.022, G(6));
    }
  }
  const lip = [[-0.15, 0.12], [0.15, 0.12], [0.11, 0.0], [-0.11, 0.0]];
  plate([lip], 0.15, forge);
  trim(loopOf(lip), 0.076, 0.014);
  // The jet: a straight lance of light, a white core in a tinted sheath, flaring at the mouth.
  const j0 = 0.13, j1 = 0.98;
  S().stroke([[0, j0, 0], [0, j1 - 0.12, 0], [0, j1, 0]], t => 0.07 * Math.min(1, (1 - t) * 5) * (1 - 0.25 * t) + 0.004, 0, G(4.5));
  S().stroke([[0, j0, 0.03], [0, j1 - 0.1, 0.03]], t => 0.03 * Math.min(1, (1 - t) * 4) + 0.004, 0, G(7));
  S().ball([0, 0.15, 0.05], [0.12, 0.035, 0.03], G(7));
});

// BRIMSTONE BRAZIER: iron thurible hung on three chains, coals ringed about it in widening rings of heat.
crest('brimstonebrazier', () => {
  // A red-hot iron orb (white where it faces you, cooling to its rim) caged in dark straps.
  const C = [0, -0.06], R = [0.23, 0.22, 0.12], front = (x, y) => R[2] * Math.sqrt(Math.max(0, 1 - (x / R[0]) ** 2 - ((y - C[1]) / R[1]) ** 2)) + 0.01;
  S().ball([C[0], C[1], 0], R, tone(sig, (nx, ny, nz) => 3.2 + 4.3 * Math.max(0, nz) ** 1.4));
  const strap = pts => line(pts.map(([x, y]) => [x, y, front(x, y)]), 0.022, forge);
  for (const f of [-0.62, 0, 0.62]) strap(Array.from({ length: 13 }, (_, i) => { const y = C[1] - R[1] * 0.97 + i * R[1] * 1.94 / 12; return [f * R[0] * Math.sqrt(Math.max(0, 1 - ((y - C[1]) / R[1]) ** 2)), y]; }));
  strap(Array.from({ length: 13 }, (_, i) => [-R[0] * 0.97 + i * R[0] * 1.94 / 12, C[1]]));
  for (const x of [-0.62, 0, 0.62]) ball([x * R[0], C[1], front(x * R[0], C[1]) + 0.01], 0.024);
  S().ball([0, C[1] + 0.21, 0], [0.12, 0.065, 0.08], forge);
  ball([0, C[1] + 0.29, 0], 0.035);
  blade([0, C[1] - 0.2], [0, C[1] - 0.38], 0.045, 0.3, gilded);
  ring(0.06, 0.016, gilded, [0, 0.86, 0]);
  for (const k of [-1, 0, 1]) line([[0, 0.8, 0], [k * 0.15, 0.2, 0.02 + 0.03 * Math.abs(k)]], 0.011, gilded, 0.009);
  // Coal ring: forged band studded with glowing coals; heat rings beyond it, broken where the chains pass.
  ring(0.47, 0.03, forge);
  trim(loopOf(circ(0, 0, 0.47, 64)), 0.028, 0.009);
  for (let i = 0; i < 14; i++) {
    const a = Math.PI / 2 + TAU / 28 + i * TAU / 14, r = i % 2 ? 0.048 : 0.062;
    S().ball(polar(0.47, a, 0.025), [r, r * 0.85, r * 0.7], i % 2 ? shard(3, 6) : shard(4, 7));
  }
  for (const [Rk, r, k] of [[0.66, 0.026, 5.5], [0.84, 0.018, 4]]) {
    const gap = 0.32 * 0.47 / Rk;
    for (let q = 0; q < 4; q++) {
      const a0 = Math.PI / 2 + q * TAU / 4 + gap / 2, a1 = Math.PI / 2 + (q + 1) * TAU / 4 - gap / 2;
      line(circ(0, 0, Rk, 20, a0, a1).concat([[Math.cos(a1) * Rk, Math.sin(a1) * Rk]]), r, G(k));
    }
  }
});

// PITCH FUSE: alchemical crucible tipped to pour, its trail of pitch beaded with embers and flashing to a star at its end.
crest('pitchfuse', () => {
  const cup = [[-0.25, 0.2], [0.2, 0.2], [0.34, 0.27], [0.27, 0.15], ...bez([0.26, 0.08], [0.3, -0.12], [0.16, -0.25], [0, -0.25], 7), ...bez([0, -0.25], [-0.16, -0.25], [-0.3, -0.12], [-0.27, 0.12], 7).slice(1)];
  const o = [-0.4, 0.42], a = -0.85, cupW = turn(cup, a, o);
  plate([cupW], 0.15);
  trim(loopOf(cupW), 0.076, 0.014);
  line(at(turn([[-0.27, 0.1], [0.27, 0.1]], a, o), 0.078), 0.02);
  line(at(turn(circ(0, -0.02, 0.33, 22, Math.PI * 0.55, Math.PI * 1.45), a, o), -0.05), 0.016);
  puff([turn(circ(0.02, 0.2, 0.2, 18).map(([x, y]) => [x, 0.2 + (y - 0.2) * 0.3]), a, o)], 0.06, G(5), 0.07);
  const spout = turn([[0.33, 0.26]], a, o)[0];
  const fall = bez([spout[0], spout[1]], [spout[0] + 0.04, spout[1] - 0.2], [-0.02, -0.22], [-0.04, -0.36], 10);
  const path = [...bez([-0.04, -0.36], [-0.06, -0.54], [0.08, -0.62], [0.26, -0.6], 9), ...bez([0.26, -0.6], [0.58, -0.54], [0.66, -0.16], [0.52, 0.24], 12).slice(1)];
  S().stroke(at(fall), t => 0.03 * (1 - 0.45 * t), 0, G(5.5));
  S().stroke(at([fall[fall.length - 2], ...path], -0.012), 0.032, 0.03, pitch);
  path.forEach((p, i) => { if (i % 2 === 0) S().ball([p[0], p[1], 0.025], 0.036 + i * 0.001, G(4.2 + i * 0.12)); });
  const star = [0.52, 0.42];
  for (let i = 0; i < 8; i++) {
    const t = Math.PI / 2 + i * TAU / 8, L = i % 2 ? 0.15 : 0.28;
    blade([star[0] + Math.cos(t) * 0.04, star[1] + Math.sin(t) * 0.04, 0.02], [star[0] + Math.cos(t) * L, star[1] + Math.sin(t) * L, 0.02], i % 2 ? 0.03 : 0.048, 0.2, i % 2 ? G(5) : G(6.5));
  }
  S().ball([star[0], star[1], 0.04], 0.075, G(7));
});

// BACKDRAFT CRUCIBLE: inverted iron bell-jar on a heavy foot, an ember vortex drawn into a white-hot heart inside it.
crest('backdraftcrucible', () => {
  const dome = sym([[0, 0.66], ...bez([0.18, 0.66], [0.42, 0.56], [0.46, 0.3], [0.46, 0.0], 10), [0.46, -0.48], [0, -0.48]]);
  plate([dome], 0.05, pitch, -0.05);
  const rim = dome.slice(0, 12);
  for (const s of [1, -1]) tube(rim.map(([x, y]) => [s * x, y, 0]), 0.045, 0.045, forge);
  trim(loopOf(dome).slice(0, 12), 0.04, 0.012);
  trim(loopOf(dome).slice(12, 24), 0.04, 0.012);
  for (const s of [1, -1]) {
    line(bez([0, 0.66, 0.02], [s * 0.2, 0.56, 0.08], [s * 0.26, 0.2, 0.08], [s * 0.26, -0.46, 0.06], 14), 0.012, forge);
  }
  const foot = [[-0.6, -0.48], [0.6, -0.48], [0.52, -0.6], [0.3, -0.64], [0.3, -0.72], [-0.3, -0.72], [-0.3, -0.64], [-0.52, -0.6]];
  plate([foot], 0.16);
  trim(loopOf(foot), 0.08, 0.013);
  S().ball([0, 0.72, 0], [0.06, 0.05, 0.05], forge);
  ball([0, 0.81, 0], 0.045);
  const c = [0, 0.06];
  for (let k = 0; k < 3; k++) {
    const arm = Array.from({ length: 22 }, (_, i) => { const t = i / 21, r = 0.38 * (1 - t) ** 1.1 + 0.03, ang = k * TAU / 3 + t * 4.2; return [c[0] + Math.cos(ang) * r, c[1] + Math.sin(ang) * r * 1.05, 0.0]; });
    S().stroke(arm, t => 0.035 * (1 - 0.5 * t), 0, tone(sig, (nx, ny, nz, x, y) => 4 + 3 * (1 - Math.hypot(x - c[0], y - c[1]) / 0.4)));
    S().ball([arm[3][0], arm[3][1], 0.02], 0.03, G(5));
  }
  S().ball([c[0], c[1], 0.01], 0.075, G(7));
});
};
