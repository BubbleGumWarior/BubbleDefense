'use strict';
// The five bugs earned with lifetime pops: Weevil, Tumblebug, Atlas Moth, Garden Spider and Ladybird.
// Same shape as bugs1.js: a base plus one part per upgrade path, each part drawn for tiers 0 to 6.
const { INK, leg, antenna, mx, poly, star, diamond, flame, gold, steel } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };
const rot = (deg, cx, cy, inner, op = 1) => `<g transform="rotate(${deg} ${cx} ${cy})" opacity="${op}">${inner}</g>`;

// ---------------------------------------------------------------- WEEVIL
// Drill: the snout. Crack: the shell and head plate. Gnaw: jaws, chips and blur.
const SNOUT = (L, fill) => L.path('M93 62 Q91 38 96 14 L104 14 Q109 38 107 62 Z', fill, { sw: 2.6 });
const weevil = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    leg(legs, [[80, 96], [60, 86], [50, 100]], '#4a3016', 3.6);
    leg(legs, [[76, 114], [54, 116], [46, 136]], '#4a3016', 3.6);
    leg(legs, [[80, 134], [62, 146], [58, 166]], '#4a3016', 3.6);

    const b = get('body');
    b.ell(100, 138, 32, 44, b.body('#ecd49c', '#b8894e', '#6a4622'));
    b.line('M100 100 L100 180', INK, 2.2, { op: 0.7 });
    for (const [x, y] of [[84, 118], [116, 120], [80, 140], [120, 142], [86, 162], [114, 164], [92, 130], [108, 152], [92, 106], [108, 108]]) b.circ(x, y, 2.4, '#7a5530', { stroke: null, op: 0.85 });
    b.shine(84, 118, 7, 18, -10, 0.4);
    b.ell(100, 96, 23, 17, b.body('#ecd49c', '#b8894e', '#6a4622'));
    b.circ(100, 72, 16.5, b.body('#e2c288', '#a87a42', '#5e3c1a'));
    SNOUT(b, b.grad('linear', [[0, '#5e3c1a'], [0.35, '#b8894e'], [1, '#4a2e12']], 'x1="0" y1="0" x2="1" y2="0"'));
    b.circ(100, 14, 4.2, '#2a1a0c', { sw: 1.6 });
    b.circ(98.4, 12.6, 1.3, '#fff', { stroke: null });
    antenna(b, [[93, 42], [78, 38], [72, 24]], '#4a3016', 2.6, 4, '#4a3016');
    both((x) => { b.circ(x(10), 70, 5.2, '#241408', { sw: 1.8 }); b.circ(x(11.6), 68.4, 1.6, '#fff', { stroke: null }); });
  },
  parts: [
    // Drill: a steel bit over the snout, longer and brighter each tier
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const tip = [0, 14, 11, 8, 4, 4, 2][t], half = [0, 4.6, 5, 5.6, 6.4, 7, 9.5][t];
      const metal = t >= 5 ? top.grad('linear', [[0, '#e8fbff'], [0.5, '#7ad8ff'], [1, '#2a78b0']], 'x1="0" y1="0" x2="1" y2="0"') : steel(top);
      if (t === 6) { const g = get('glow'); g.circ(100, 18, 34, g.grad('radial', [[0, '#d8f6ff', 0.95], [1, '#7ad8ff', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
      top.path(`M${100 - half} 48 L${100 - half} ${tip + 12} L100 ${tip} L${100 + half} ${tip + 12} L${100 + half} 48 Z`, metal, { sw: 2.4 });
      const grooves = [0, 2, 3, 4, 5, 6, 7][t];
      for (let i = 0; i < grooves; i++) {
        const y = tip + 16 + (i * (44 - tip - 12)) / Math.max(1, grooves);
        top.line(`M${100 - half} ${y + 5} L${100 + half} ${y - 5}`, '#4a5a68', 1.8, { op: 0.8 });
      }
      if (t >= 3) top.path('M90 50 Q100 56 110 50 L108 42 L92 42 Z', gold(top), { sw: 2.2 });
      if (t === 5) diamond(top, 100, tip + 4, 5, 8, '#ffffff', { stroke: '#2a78b0' });
      if (t === 6) { star(top, 100, tip - 2, 9, '#ffffff', { stroke: '#7ad8ff', sw: 1.2 }, 4, 0.3); star(top, 78, 22, 5, '#ffffff', { sw: 0.8, stroke: '#7ad8ff' }, 4, 0.3); star(top, 124, 30, 4, '#ffffff', { sw: 0.8, stroke: '#7ad8ff' }, 4, 0.3); }
    },
    // Crack: splits in the shell, a plated head, shards at the end
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      const cracks = [
        'M100 104 L93 122 L102 138 L95 158 L100 176',
        'M101 122 L114 132 L109 148 L118 160',
        'M92 130 L80 140 L85 156',
        'M108 108 L120 116 L116 130',
        'M96 150 L84 164 L90 176',
        'M104 160 L116 172',
      ];
      const n = [0, 1, 2, 3, 4, 5, 6][t];
      if (t >= 4) for (let i = 0; i < n; i++) s.line(cracks[i], t === 6 ? '#bfe9ff' : '#ffe9a0', 7, { op: 0.4 });
      for (let i = 0; i < n; i++) { s.line(cracks[i], INK, 3.6); s.line(cracks[i], '#fff7d8', 1.7); }
      if (t >= 3) {
        const top = get('top');
        const plate = steel(top);
        top.path('M85 70 Q86 56 100 54 Q114 56 115 70 Q108 64 100 64 Q92 64 85 70 Z', plate, { sw: 2.2 });
        top.line('M100 54 L100 64', '#4a5a68', 1.6);
      }
      if (t >= 5) {
        const top = get('top');
        for (const [x, y, r, k] of [[64, 120, 7, -20], [138, 132, 8, 30], [70, 168, 6, 50], [132, 176, 7, -40], [58, 146, 5, 10]]) {
          poly(top, [[x, y - r], [x + r * 0.9, y + r * 0.6], [x - r * 0.9, y + r * 0.7]], '#dfe6ee', { sw: 1.6 });
        }
      }
      if (t === 6) {
        const g = get('glow');
        g.ell(100, 138, 48, 60, g.grad('radial', [[0, '#e8f8ff', 0.9], [0.7, '#9ad8ff', 0.5], [1, '#7ad8ff', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
        for (const [x, y] of [[48, 100], [152, 96], [44, 174], [158, 170]]) star(get('top'), x, y, 8, '#ffffff', { sw: 1, stroke: '#7ad8ff' }, 4, 0.3);
      }
    },
    // Gnaw: jaws on the snout, flying chips, a second snout, then a blur of them
    (t, get) => {
      if (t < 1) return;
      const top = get('top'), back = get('back');
      const k = [0, 0.8, 0.95, 1.1, 1.2, 1.3, 1.45][t];
      both((x, sg) => top.path(`M${x(3)} 20 Q${x(13 * k)} 17 ${x(11 * k)} ${20 - 10 * k} Q${x(8 * k)} ${22 - 6 * k} ${x(3)} 12 Z`, '#3a2410', { sw: 1.8 }));
      if (t >= 2) both((x) => { top.circ(x(8 * k), 14 - 6 * k, 1.6, '#fff', { stroke: null }); });
      if (t >= 3) for (const [x, y, a] of [[70, 20, -30], [128, 12, 25], [82, 4, 60], [116, 30, -50]])
        back.add(rot(a, x, y, `<rect x="${x - 4}" y="${y - 2}" width="9" height="4.5" rx="1.2" fill="#d8b070" stroke="${INK}" stroke-width="1.4"/>`));
      if (t >= 4) {
        const wood = back.grad('linear', [[0, '#b8894e'], [1, '#6a4622']], 'x1="0" y1="0" x2="1" y2="0"');
        back.path('M114 62 Q118 40 124 18 L130 20 Q127 42 122 64 Z', wood, { sw: 2.2 });
        back.circ(127, 17, 3.2, '#2a1a0c', { sw: 1.4 });
      }
      if (t >= 5) for (const [a, o] of [[-9, 0.5], [9, 0.5]]) top.add(rot(a, 100, 66, `<path d="M94 62 Q92 40 97 16 L103 16 Q108 40 106 62 Z" fill="#b8894e" stroke="${INK}" stroke-width="1.6"/>`, o));
      if (t === 6) {
        for (const [a, o] of [[-18, 0.3], [18, 0.3], [-26, 0.18], [26, 0.18]]) top.add(rot(a, 100, 66, `<path d="M94 62 Q92 40 97 16 L103 16 Q108 40 106 62 Z" fill="#b8894e" stroke="${INK}" stroke-width="1.4"/>`, o));
        for (const [x, y, a] of [[56, 40, 20], [146, 44, -35], [64, 8, 70], [136, 6, 10], [50, 64, -15]])
          back.add(rot(a, x, y, `<rect x="${x - 5}" y="${y - 2.5}" width="11" height="5.5" rx="1.4" fill="#e8c888" stroke="${INK}" stroke-width="1.4"/>`));
      }
    },
  ],
};

// ---------------------------------------------------------------- TUMBLEBUG
// Bigger Ball: the ball. Rolling Stock: spare balls behind. Dirty Work: what the mud does.
const BALL = { x: 100, y: 52 };
const tumblebug = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    leg(legs, [[78, 134], [54, 138], [44, 160]], '#14202c', 4);
    leg(legs, [[78, 152], [56, 162], [50, 184]], '#14202c', 4);

    const b = get('body');
    b.ell(100, 144, 28, 38, b.body('#4a6684', '#1c2e44', '#0a121c'));
    b.line('M100 112 L100 180', INK, 2.2, { op: 0.8 });
    b.line('M82 124 Q76 148 84 172', '#8fb4d8', 2, { op: 0.45 });
    b.shine(86, 130, 7, 20, -8, 0.4);
    b.ell(100, 112, 21, 14, b.body('#4a6684', '#1c2e44', '#0a121c'));
    b.circ(100, 98, 14.5, b.body('#4a6684', '#1c2e44', '#0a121c'));
    // the toothed clypeus
    for (const dx of [-8, 0, 8]) b.path(`M${100 + dx - 3} 86 L${100 + dx} 80 L${100 + dx + 3} 86 Z`, '#14202c', { sw: 1.4 });
    both((x) => { b.circ(x(8), 96, 4.4, '#0a0f18', { sw: 1.6 }); b.circ(x(9.4), 94.6, 1.4, '#fff', { stroke: null }); });

    const arms = get('arms');
    leg(arms, [[86, 108], [78, 90], [80, 72]], '#14202c', 4.4);

    // the ball of mud, held out in front
    const back = get('back');
    const mud = back.grad('radial', [[0, '#b8905e'], [0.6, '#8a6a48'], [1, '#4a3418']], 'cx="0.35" cy="0.3" r="0.85"');
    back.circ(BALL.x, BALL.y, 28, mud, { sw: 3 });
    for (const [dx, dy, r] of [[-12, -10, 3], [8, -14, 2.4], [14, 4, 3.2], [-6, 10, 2.6], [-16, 6, 2]]) back.circ(BALL.x + dx, BALL.y + dy, r, '#5a4228', { stroke: null });
    back.shine(BALL.x - 10, BALL.y - 12, 8, 5, -30, 0.35);
  },
  parts: [
    // Bigger Ball: the ball itself grows, then gathers stones and twigs
    (t, get) => {
      if (t < 1) return;
      const L = get('top');
      const R = [28, 31, 33, 36, 38, 40, 42][t];
      const mud = L.grad('radial', [[0, t >= 5 ? '#ffcf8a' : '#c49c68'], [0.6, t >= 5 ? '#d8601c' : '#8a6a48'], [1, t >= 5 ? '#6a1a08' : '#4a3418']], 'cx="0.35" cy="0.3" r="0.85"');
      if (t === 6) { const g = get('glow'); g.circ(BALL.x, BALL.y, 56, g.grad('radial', [[0.55, '#ffb04a', 0.8], [1, '#ff6a1a', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
      L.circ(BALL.x, BALL.y, R, mud, { sw: 3 });
      for (const [dx, dy, r] of [[-12, -10, 3], [10, -16, 2.4], [16, 4, 3.2], [-6, 12, 2.6], [-18, 6, 2.2]]) L.circ(BALL.x + dx * R / 28, BALL.y + dy * R / 28, r, t >= 5 ? '#2a0e04' : '#5a4228', { stroke: null });
      if (t >= 3) for (const [dx, dy, r] of [[-16, -14, 6], [14, -8, 5], [-4, 16, 5.5]]) { L.circ(BALL.x + dx, BALL.y + dy, r, '#aeb4bc', { sw: 1.8 }); L.shine(BALL.x + dx - 1.5, BALL.y + dy - 1.5, r * 0.4, r * 0.3, -30, 0.7); }
      if (t >= 4) for (const [x1, y1, x2, y2] of [[-22, 6, -42, -4], [20, -18, 40, -32], [6, 22, 26, 38]]) L.line(`M${BALL.x + x1} ${BALL.y + y1} L${BALL.x + x2} ${BALL.y + y2}`, '#5a3a18', 3.4);
      if (t === 5) for (const [dx, dy] of [[-8, -4], [10, 8], [0, -16]]) L.line(`M${BALL.x + dx} ${BALL.y + dy} l6 -8 l-4 -6`, '#ffe08a', 2.6);
      if (t === 6) {
        for (const dx of [-22, 0, 22]) L.line(`M${BALL.x + dx} ${BALL.y + 40} L${BALL.x + dx * 1.2} ${BALL.y + 58}`, '#c8a070', 3, { op: 0.6 });
        flame(L, BALL.x - 26, BALL.y - 30, 0.9, -30, '#ff6a1a', '#ffd23f');
        flame(L, BALL.x + 28, BALL.y - 26, 0.8, 30, '#ff6a1a', '#ffd23f');
      }
    },
    // Rolling Stock: more balls waiting behind the bug
    (t, get) => {
      if (t < 1) return;
      const L = get('tail');
      const mud = L.grad('radial', [[0, '#b8905e'], [1, '#4a3418']], 'cx="0.35" cy="0.3" r="0.85"');
      const ball = (x, y, r) => { L.circ(x, y, r, mud, { sw: 2.4 }); L.shine(x - r * 0.3, y - r * 0.35, r * 0.3, r * 0.2, -30, 0.35); };
      const spots = [[], [], [[60, 172, 12]], [[60, 172, 12]], [[60, 172, 12], [140, 174, 12]], [[58, 172, 13], [142, 174, 13], [100, 192, 11]], [[52, 172, 12], [148, 172, 12], [76, 190, 10], [124, 190, 10], [100, 168, 12]]][t];
      for (const [x, y, r] of spots) ball(x, y, r);
      if (t === 1 || t === 3 || t === 5) for (const dx of [-18, 0, 18]) L.line(`M${100 + dx} 186 L${100 + dx} 200`, '#c8b080', 3.2, { op: 0.65 });
      if (t >= 5) for (const dx of [-34, 34]) L.line(`M${100 + dx} 150 L${100 + dx * 1.15} 192`, '#fff6d8', 2.4, { op: 0.6 });
    },
    // Dirty Work: sticky, marked, dripping, and in the end a heap
    (t, get) => {
      if (t < 1) return;
      const top = get('top'), trail = get('trail');
      if (t >= 3) {
        const w = t >= 4 ? 40 : 28;
        trail.path(`M${100 - w} 118 L${100 + w} 118 L${100 + w * 0.8} 200 L${100 - w * 0.8} 200 Z`, '#8a6a48', { stroke: null, op: 0.5 });
        for (const [x, y, r] of [[78, 150, 7], [124, 170, 8], [96, 190, 6], [66, 184, 5]]) trail.circ(x, y, r, '#7a5a38', { stroke: null, op: 0.55 });
      }
      if (t === 1 || t === 2) for (const [dx, dy] of [[-18, 18], [4, 26], [20, 14]])
        top.path(`M${BALL.x + dx - 4} ${BALL.y + dy} q4 14 8 0 q0 -4 -4 -4 q-4 0 -4 4 Z`, '#d8b84a', { sw: 1.4 });
      if (t >= 2) for (const [dx, dy] of [[-10, -18], [14, -6], [-16, 8]]) { top.circ(BALL.x + dx, BALL.y + dy, 4.2, '#e0382a', { sw: 1.4 }); top.circ(BALL.x + dx, BALL.y + dy, 1.6, '#fff', { stroke: null }); }
      if (t >= 4) for (const dx of [-26, 6, 24]) top.path(`M${BALL.x + dx - 4} ${BALL.y + 20} q4 22 8 0 q0 -5 -4 -5 q-4 0 -4 5 Z`, '#6a4a28', { sw: 1.4 });
      if (t >= 5) {
        for (const [x, y, a] of [[BALL.x - 30, BALL.y - 22, -30], [BALL.x + 32, BALL.y - 10, 40]]) top.add(rot(a, x, y, `<path d="M${x} ${y} q-12 -10 -4 -22 q12 4 4 22 Z" fill="#6cc04a" stroke="${INK}" stroke-width="1.6"/>`));
        for (const [x, y] of [[44, 100], [150, 110]]) { top.circ(x, y, 3.4, '#241408', { stroke: null }); top.ell(x - 3.4, y - 3, 3.6, 1.8, '#dff4ff', { stroke: INK, sw: 0.8, op: 0.8, rot: -30 }); top.ell(x + 3.4, y - 3, 3.6, 1.8, '#dff4ff', { stroke: INK, sw: 0.8, op: 0.8, rot: 30 }); }
      }
      if (t === 6) {
        top.path('M54 198 Q66 160 100 156 Q134 160 146 198 Z', '#6a4a28', { sw: 2.6 });
        for (const [x, y] of [[84, 176], [112, 170], [98, 188], [126, 186]]) top.circ(x, y, 3.4, '#4a3018', { stroke: null });
        for (const dx of [-18, 0, 18]) top.line(`M${100 + dx} 150 q-8 -14 0 -26 q8 -12 0 -24`, '#c8d8a0', 2.6, { op: 0.6 });
      }
    },
  ],
};

// ---------------------------------------------------------------- ATLAS MOTH
// Static: crackling tendrils at the wing tips. Shock: blue wings with electric veins. Moonglow: halo and dust.
const mothWing = (L, x, s, fill, o = {}) => {
  // forewing: a broad sail with a hooked tip; hindwing underneath
  L.path(`M${x(4)} 100 Q${x(40)} 50 ${x(88)} 44 Q${x(96)} 60 ${x(84)} 76 Q${x(94)} 112 ${x(58)} 124 Q${x(26)} 130 ${x(4)} 108 Z`, fill, { sw: 2.8, ...o });
};
const atlasmoth = {
  wingPivot: [100, 100],
  base(get) {
    const legs = get('legs');
    leg(legs, [[92, 106], [76, 112], [72, 126]], '#4a2a14', 3);
    const w = get('wings');
    both((x, s) => {
      const hind = w.grad('linear', [[0, '#d8905a'], [0.5, '#a85a2c'], [1, '#6a3016']], 'x1="0" y1="0" x2="1" y2="1"');
      w.path(`M${x(6)} 112 Q${x(34)} 114 ${x(72)} 140 Q${x(82)} 172 ${x(54)} 178 Q${x(26)} 160 ${x(6)} 128 Z`, hind, { sw: 2.6 });
      const fore = w.grad('linear', [[0, '#e8b070'], [0.45, '#b8642c'], [1, '#6a2a12']], 'x1="0" y1="0" x2="1" y2="1"');
      mothWing(w, x, s, fore);
      // the clear window, and the pale band across the wing
      w.path(`M${x(22)} 92 Q${x(38)} 78 ${x(54)} 86 Q${x(48)} 104 ${x(28)} 108 Z`, '#fff3d8', { sw: 1.8, op: 0.85 });
      w.line(`M${x(12)} 120 Q${x(40)} 112 ${x(74)} 116`, '#f4e0b0', 3, { op: 0.8 });
      // a snake-head mark at the tip
      w.circ(x(80), 56, 5.2, '#2a1008', { sw: 1.4 });
      w.circ(x(81.4), 54.4, 1.4, '#fff', { stroke: null });
      w.line(`M${x(30)} 60 Q${x(54)} 54 ${x(78)} 70`, '#f0cf98', 1.8, { op: 0.65 });
    });
    const b = get('body');
    b.ell(100, 136, 14, 38, b.body('#e8d4b0', '#a8804e', '#5e3c1c'));
    for (const y of [120, 134, 148, 162]) b.line(`M89 ${y} Q100 ${y + 5} 111 ${y}`, '#7a5530', 1.8, { op: 0.6 });
    b.ell(100, 100, 17, 15, b.body('#e8d4b0', '#a8804e', '#5e3c1c'));
    b.circ(100, 80, 12.5, b.body('#e8d4b0', '#a8804e', '#5e3c1c'));
    both((x) => { b.circ(x(6.5), 78, 4.2, '#1a0c06', { sw: 1.6 }); b.circ(x(7.8), 76.6, 1.3, '#fff', { stroke: null }); });
    // feathered antennae
    both((x) => {
      b.line(`M${x(5)} 70 Q${x(14)} 48 ${x(32)} 36`, '#4a2a14', 2.6);
      for (let i = 0; i < 6; i++) { const f = i / 6, px = 5 + 27 * f, py = 70 - 34 * f - 10 * f * (1 - f); b.line(`M${x(px)} ${py} L${x(px + 7)} ${py - 3 + i * 0.6}`, '#4a2a14', 1.6); b.line(`M${x(px)} ${py} L${x(px - 3)} ${py - 8}`, '#4a2a14', 1.6); }
    });
  },
  parts: [
    // Static: bolts crackle off the wing tips
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const bolt = (x1, y1, pts, w = 2.6) => {
        let d = `M${x1} ${y1}`;
        for (const [dx, dy] of pts) d += ` l${dx} ${dy}`;
        top.line(d, '#7ab8ff', w + 3, { op: 0.5 });
        top.line(d, '#ffffff', w);
      };
      const n = [0, 1, 1, 2, 2, 3, 4][t];
      both((x, s) => {
        bolt(x(86), 46, [[s * 4, -10], [-s * 6, -6], [s * 8, -10]]);
        if (n >= 2) bolt(x(70), 44, [[-s * 3, -10], [s * 7, -6]]);
        if (n >= 3) bolt(x(92), 70, [[s * 8, -2], [-s * 3, -8], [s * 8, -4]]);
        if (n >= 4) bolt(x(52), 56, [[0, -10], [s * 6, -6], [-s * 3, -8]], 2);
      });
      if (t >= 4) both((x, s) => bolt(x(90), 52, [[s * 10, 6], [s * 4, 8], [s * 8, 4]], 2));
      if (t === 6) {
        const back = get('back');
        back.path('M50 20 Q58 6 76 10 Q88 -2 108 8 Q130 2 140 18 Q156 24 148 38 Q130 44 100 40 Q62 44 52 34 Q40 28 50 20 Z', '#4a5878', { sw: 2.4, op: 0.9 });
        for (const x of [72, 100, 128]) bolt(x, 38, [[-4, 8], [6, 6], [-4, 8]], 2.2);
      }
    },
    // Shock: the wings turn blue, with bright veins
    (t, get) => {
      if (t < 1) return;
      const s = get('wingskin');
      const op = [0, 0.18, 0.3, 0.42, 0.55, 0.7, 0.88][t];
      both((x, sg) => {
        mothWing(s, x, sg, '#2a50b8', { stroke: null, op });
        if (t >= 2) for (const [x1, y1, x2, y2] of [[10, 100, 52, 62], [14, 108, 64, 96], [24, 114, 78, 110], [30, 84, 70, 52], [40, 102, 84, 84]]) {
          const d = `M${x(x1)} ${y1} L${x(x1 + (x2 - x1) * 0.4)} ${y1 + (y2 - y1) * 0.4 - 6} L${x(x1 + (x2 - x1) * 0.6)} ${y1 + (y2 - y1) * 0.6 + 4} L${x(x2)} ${y2}`;
          if (t >= 3 || (x1 + y1) % 2 === 0) { s.line(d, '#3acbff', 4, { op: 0.45 }); s.line(d, '#e8fbff', 1.6); }
        }
      });
      if (t >= 5) for (const [x, y] of [[40, 70], [160, 70], [34, 126], [166, 126]]) star(s, x, y, 5.5, '#ffffff', { sw: 0.8, stroke: '#3acbff' }, 4, 0.25);
      if (t === 6) { const g = get('glow'); g.circ(100, 100, 82, g.grad('radial', [[0.5, '#3acbff', 0.5], [1, '#2a50b8', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
    },
    // Moonglow: a soft halo that grows, silver dust and a crescent
    (t, get) => {
      if (t < 1) return;
      const g = get('glow'), top = get('top');
      if (t >= 2) {
        const r = [0, 0, 48, 52, 56, 80, 96][t];
        g.circ(100, 104, r, g.grad('radial', [[0.2, '#fffbe0', 0.85], [0.7, '#d8f0ff', 0.4], [1, '#b8d8ff', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
      }
      const dust = [[44, 60], [156, 62], [30, 110], [170, 108], [60, 164], [140, 168], [100, 24], [76, 30], [126, 34]];
      const n = [0, 3, 4, 5, 7, 8, 9][t];
      for (let i = 0; i < n; i++) star(top, dust[i][0], dust[i][1], 4.4 + (i % 3), '#ffffff', { sw: 0.8, stroke: '#9ac8ff' }, 4, 0.3);
      if (t >= 3) both((x) => top.circ(x(30), 37, 4.4, '#fff8c0', { sw: 1.4, stroke: '#c8a020' }));
      if (t === 6) top.path('M84 22 Q100 4 116 22 Q100 14 84 22 Z', '#fff6b0', { sw: 2, stroke: '#c8a020' });
    },
  ],
};

// ---------------------------------------------------------------- GARDEN SPIDER
// Strong Silk: the web and what hangs in it. Venom Bite: fangs and the belly. Wide Web: how big the web is.
const spiderWeb = (L, R, spokes, rings, o = {}) => {
  const c = o.color || '#ffffff', op = o.op != null ? o.op : 0.75, w = o.w || 1.6;
  for (let i = 0; i < spokes; i++) { const a = (i / spokes) * Math.PI * 2 + 0.2; L.line(`M100 112 L${100 + Math.cos(a) * R} ${112 + Math.sin(a) * R}`, c, w, { op }); }
  for (let r = 1; r <= rings; r++) {
    const rr = (R * r) / rings;
    let d = '';
    for (let i = 0; i <= spokes; i++) {
      const a = ((i % spokes) / spokes) * Math.PI * 2 + 0.2, sag = 1 - 0.08;
      const px = 100 + Math.cos(a) * rr * (i % 2 ? sag : 1), py = 112 + Math.sin(a) * rr * (i % 2 ? sag : 1);
      d += (i ? ' L' : 'M') + `${px.toFixed(1)} ${py.toFixed(1)}`;
    }
    L.line(d, c, w, { op });
  }
};
const gardenspider = {
  wingPivot: null,
  base(get) {
    const trail = get('trail');
    spiderWeb(trail, 56, 8, 3, { op: 0.45 });
    const legs = get('legs');
    // four long jointed legs a side
    const L = [[[86, 100], [58, 78], [40, 84]], [[84, 112], [52, 104], [30, 118]], [[84, 124], [52, 134], [34, 156]], [[88, 136], [64, 156], [56, 184]]];
    for (const p of L) leg(legs, p, '#6a4622', 3.4);
    const b = get('body');
    b.ell(100, 138, 29, 38, b.body('#f0d098', '#b88a4c', '#5e3c1a'));
    // the pale cross on the back
    b.line('M100 114 L100 162', '#fff6d8', 4, { op: 0.95 });
    b.line('M86 132 L114 132', '#fff6d8', 4, { op: 0.95 });
    for (const [x, y] of [[90, 124], [110, 124], [90, 146], [110, 146]]) b.circ(x, y, 3.2, '#fff6d8', { stroke: null, op: 0.9 });
    b.shine(86, 124, 6, 14, -12, 0.4);
    b.ell(100, 98, 18, 17, b.body('#d8b078', '#9a6e3a', '#4e3016'));
    for (const [x, y, r] of [[93, 90, 2.6], [107, 90, 2.6], [95, 97, 2], [105, 97, 2]]) { b.circ(x, y, r, '#140a04', { sw: 1 }); b.circ(x - 0.7, y - 0.8, r * 0.3, '#fff', { stroke: null }); }
    both((x) => b.path(`M${x(5)} 82 Q${x(8)} 74 ${x(4)} 70 Q${x(2)} 78 ${x(1.5)} 84 Z`, '#2a1608', { sw: 1.2 }));
  },
  parts: [
    // Strong Silk: a denser web, dewdrops, a cocoon
    (t, get) => {
      if (t < 1) return;
      const L = get('trail');
      const silver = t >= 5;
      spiderWeb(L, 56, 8 + (t >= 3 ? 4 : 0), 3 + (t >= 2 ? 2 : 0), { w: 1.4 + t * 0.35, op: 0.7 + t * 0.04, color: silver ? '#dcecff' : '#ffffff' });
      if (t >= 3) for (const [x, y] of [[62, 70], [136, 60], [152, 118], [48, 142], [122, 168], [86, 56], [70, 112]]) { L.circ(x, y, t >= 4 ? 4.4 : 3.4, '#bfeaff', { stroke: '#4a90c0', sw: 1, op: 0.95 }); L.circ(x - 1, y - 1, 1.2, '#fff', { stroke: null }); }
      if (t === 6) {
        const top = get('top');
        top.ell(100, 40, 15, 22, top.grad('radial', [[0, '#ffffff'], [1, '#c8d0dc']], 'cx="0.4" cy="0.35" r="0.85"'), { sw: 2.4 });
        for (const y of [30, 40, 50]) top.line(`M86 ${y} Q100 ${y + 6} 114 ${y}`, '#8a98a8', 1.6, { op: 0.8 });
        top.line('M100 18 L100 4', '#ffffff', 2.4);
      }
    },
    // Venom Bite: bigger fangs, a darker body, the hourglass
    (t, get) => {
      if (t < 1) return;
      const top = get('top'), s = get('skin');
      const fang = (len, c) => both((x) => top.path(`M${x(6)} 84 Q${x(10)} ${84 + len / 2} ${x(3)} ${84 + len} Q${x(3)} ${84 + len / 2} ${x(2)} 84 Z`, c, { sw: 1.4 }));
      fang(8 + t * 2, t >= 5 ? '#fff4f0' : '#f6efd8');
      if (t >= 2) both((x) => top.circ(x(3.4), 84 + 10 + t * 2, 2.2, '#8aff3a', { sw: 1, stroke: '#2a6a0a', op: 0.95 }));
      if (t >= 3) s.ell(100, 138, 28, 37, '#3a1a52', { stroke: null, op: [0, 0, 0, 0.3, 0.45, 0.62, 0.96][t] });
      if (t >= 4) { s.path('M92 122 L108 122 L100 138 L108 154 L92 154 L100 138 Z', t === 6 ? '#ff2a1a' : '#d8402a', { sw: 1.8 }); }
      if (t >= 5) s.circ(100, 138, 3, '#ffd0c0', { stroke: null });
      if (t === 6) { s.ell(88, 124, 6, 12, '#ffffff', { stroke: null, op: 0.28, rot: -10 }); const g = get('glow'); g.circ(100, 138, 44, g.grad('radial', [[0.4, '#ff2a1a', 0.45], [1, '#ff2a1a', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
    },
    // Wide Web: the web grows out beyond the bug
    (t, get) => {
      if (t < 1) return;
      const L = get('trail');
      const R = [56, 64, 72, 80, 84, 92, 98][t];
      spiderWeb(L, R, 8 + t, 3 + Math.floor(t / 2), { op: 0.55, w: 1.5 });
      if (t >= 2) { const legs = get('legs'); leg(legs, [[84, 112], [48, 100], [26, 114]], '#6a4622', 3.4); }
      if (t === 6) spiderWeb(L, R * 0.62, 16, 5, { op: 0.6, w: 1.1 });
    },
  ],
};

// ---------------------------------------------------------------- LADYBIRD
// Heavy Shell: the shells themselves. Quick Return: the wings under them. Warning Colours: the stripes.
const SHELL = (x, w = 30) => `M${x(1)} 94 Q${x(w + 6)} 90 ${x(w)} 138 Q${x(w - 2)} 176 ${x(2)} 186 Q${x(0)} 140 ${x(1)} 94 Z`;
const SPOTS = [[18, 118, 5.4], [20, 146, 5.6], [14, 168, 4], [26, 106, 3.8]];
const ladybird = {
  wingPivot: [100, 110],
  base(get) {
    const legs = get('legs');
    leg(legs, [[84, 104], [62, 96], [52, 110]], '#14100c', 3.2);
    leg(legs, [[82, 122], [58, 124], [50, 142]], '#14100c', 3.2);
    leg(legs, [[84, 142], [64, 152], [60, 170]], '#14100c', 3.2);
    const w = get('wings');
    both((x) => w.path(`M${x(6)} 112 Q${x(40)} 112 ${x(48)} 150 Q${x(22)} 160 ${x(6)} 138 Z`, w.grad('linear', [[0, '#ffffff', 0.7], [1, '#d8e8f0', 0.4]], 'x1="0" y1="0" x2="1" y2="1"'), { sw: 1.8, op: 0.9 }));
    const b = get('body');
    b.ell(100, 142, 24, 40, b.body('#4a4038', '#1c1612', '#0a0806'));
    b.ell(100, 98, 19, 12, b.body('#4a4038', '#1c1612', '#0a0806'));
    b.circ(100, 80, 13.5, b.body('#4a4038', '#1c1612', '#0a0806'));
    both((x) => b.path(`M${x(10)} 76 Q${x(14)} 70 ${x(9)} 66 Q${x(5)} 70 ${x(5)} 78 Z`, '#fff6e8', { sw: 1.6 }));
    both((x) => { b.circ(x(7), 78, 2.3, '#0a0806', { stroke: null }); });
    antenna(b, [[94, 70], [86, 56], [80, 50]], '#14100c', 2.4, 2.8, '#14100c');
    const sh = get('back');
    const red = sh.grad('radial', [[0, '#ff7a5a'], [0.5, '#e0301e'], [1, '#8a1208']], 'cx="0.3" cy="0.25" r="0.9"');
    both((x) => {
      sh.path(SHELL(x), red, { sw: 3 });
      for (const [dx, dy, r] of SPOTS) sh.circ(x(dx), dy, r, '#14100c', { stroke: null });
      sh.shine(x(14), 112, 5, 14, x(1) > 100 ? 10 : -10, 0.4);
    });
    sh.line('M100 94 L100 186', INK, 2.4);
    sh.circ(100, 130, 5, '#14100c', { stroke: null });
  },
  parts: [
    // Heavy Shell: deeper, bigger shells; at the top, a fan of spare shells
    (t, get) => {
      if (t < 1) return;
      const sk = get('back');
      const k = [0, 0.04, 0.07, 0.1, 0.16, 0.2, 0.22][t];
      const deep = sk.grad('radial', [[0, t >= 5 ? '#ff9a7a' : '#ff6a4a'], [0.5, t >= 5 ? '#c81a10' : '#d02a18'], [1, '#6a0c06']], 'cx="0.3" cy="0.25" r="0.9"');
      both((x) => {
        sk.path(SHELL(x, 30 + 12 * k * 10), deep, { sw: 3 });
        for (const [dx, dy, r] of SPOTS) sk.circ(x(dx * (1 + k)), dy, r * (1 + k * 2), '#14100c', { stroke: null });
        if (t >= 3) sk.circ(x(12), 126, 2.8, '#14100c', { stroke: null });
        if (t >= 5) sk.path(SHELL(x, 30 + 12 * k * 10), 'none', { stroke: '#f2c230', sw: 2.2 });
        sk.shine(x(14), 112, 5, 14, x(1) > 100 ? 10 : -10, 0.4 + 0.05 * t);
      });
      sk.line('M100 94 L100 186', INK, 2.4);
      if (t === 6) {
        const back = get('tail');
        for (const [a, o] of [[-62, 0.9], [-42, 0.9], [-22, 0.9], [22, 0.9], [42, 0.9], [62, 0.9]]) {
          back.add(rot(a, 100, 130, `<path d="M100 40 Q114 36 112 66 Q108 84 100 88 Q92 84 88 66 Q86 36 100 40 Z" fill="#e0301e" stroke="${INK}" stroke-width="2.4"/><circle cx="100" cy="58" r="4" fill="#14100c"/>`, o));
        }
      }
    },
    // Quick Return: the wings come out wider and wider
    (t, get) => {
      if (t < 1) return;
      const ws = get('wingskin');
      const out = [0, 14, 22, 30, 40, 48, 58][t];
      both((x) => ws.path(`M${x(8)} 112 Q${x(34 + out)} 104 ${x(44 + out)} 146 Q${x(20 + out / 2)} 162 ${x(8)} 140 Z`, ws.grad('linear', [[0, '#ffffff', 0.65], [1, '#cfe4ee', 0.3]], 'x1="0" y1="0" x2="1" y2="1"'), { sw: 1.8, op: 0.85 }));
      if (t >= 3) both((x) => { for (const i of [0, 1, 2]) ws.line(`M${x(12)} ${120 + i * 6} Q${x(30 + out / 2)} ${118 + i * 6} ${x(40 + out)} ${136 + i * 4}`, '#a8c0d0', 1, { op: 0.7 }); });
      const top = get('top');
      if (t >= 4) for (const dy of [-6, 0, 6]) both((x) => top.line(`M${x(60 + out)} ${150 + dy} L${x(78 + out)} ${156 + dy}`, '#fff6d8', 2.4, { op: 0.6 }));
      if (t === 6) both((x, s) => {
        top.add(rot(s * 30, x(66), 40, `<path d="M${x(66)} 24 Q${x(78)} 22 ${x(76)} 46 Q${x(72)} 60 ${x(66)} 62 Q${x(60)} 60 ${x(56)} 46 Q${x(54)} 22 ${x(66)} 24 Z" fill="#e0301e" stroke="${INK}" stroke-width="2.2"/><circle cx="${x(66)}" cy="40" r="3.4" fill="#14100c"/>`));
      });
    },
    // Warning Colours: yellow and black over the red
    (t, get) => {
      if (t < 1) return;
      const sk = get('top');
      both((x) => {
        const clip = sk.clip(SHELL(x));
        let s = `<g clip-path="${clip}">`;
        if (t >= 2) for (const y of [112, 134, 156, 178]) s += `<path d="M${x(-4)} ${y} L${x(40)} ${y - 10} L${x(40)} ${y - 2} L${x(-4)} ${y + 8} Z" fill="${t >= 5 ? '#ffd23f' : '#f2c230'}" opacity="${t >= 5 ? 0.95 : 0.8}"/>`;
        if (t >= 4) for (const y of [122, 144, 166]) s += `<path d="M${x(-4)} ${y} L${x(40)} ${y - 10} L${x(40)} ${y - 6} L${x(-4)} ${y + 4} Z" fill="#14100c" opacity="0.9"/>`;
        sk.add(s + '</g>');
        for (const [dx, dy, r] of SPOTS) sk.circ(x(dx), dy, r, '#14100c', { stroke: '#ffd23f', sw: t >= 3 ? 1.8 : 1.1 });
        sk.path(SHELL(x), 'none', { stroke: t >= 2 ? '#ffd23f' : '#f2c230', sw: 2.4 });
      });
      if (t === 6) { const g = get('glow'); g.ell(100, 140, 52, 60, g.grad('radial', [[0.4, '#ffd23f', 0.6], [1, '#ffd23f', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); for (const [x, y] of [[38, 100], [162, 100], [40, 176], [160, 176]]) star(sk, x, y, 6, '#ffffff', { sw: 0.8, stroke: '#ffd23f' }, 4, 0.3); }
    },
  ],
};

module.exports = { weevil, tumblebug, atlasmoth, gardenspider, ladybird };
