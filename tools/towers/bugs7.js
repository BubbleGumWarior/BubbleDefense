'use strict';
// The six bugs past 1,200,000 pops: Stink Bug, Farming Ant, Whirligig Beetle, Antlion, Rhino Beetle and Ant Nest.
// Same shape as bugs4.js: a base plus one part per upgrade path, each part drawn for tiers 0 to 6.
// Top-down, facing up, 200x200 box, centre 100,100.
const { INK, leg, antenna, poly, star, diamond, gold, steel, coin } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };
const halo = (g, cx, cy, r, color, op = 0.7) => g.circ(cx, cy, r, g.grad('radial', [[0.45, color, op], [1, color, 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
const spiral = (cx, cy, r0, r1, turns, start) => {
  const pts = [];
  for (let i = 0; i <= 22; i++) {
    const f = i / 22, a = start + f * turns * Math.PI * 2, r = r0 + (r1 - r0) * f;
    pts.push(`${(cx + Math.cos(a) * r).toFixed(1)} ${(cy + Math.sin(a) * r * 0.9).toFixed(1)}`);
  }
  return 'M' + pts.join(' L');
};
const drop = (L, x, y, s, fill, o = {}) => L.path(`M${x} ${y - s * 1.5} Q${x + s} ${y - s * 0.2} ${x} ${y + s} Q${x - s} ${y - s * 0.2} ${x} ${y - s * 1.5} Z`, fill, { sw: 1.6, ...o });

// ---------------------------------------------------------------- STINK BUG
// Rot: blotches and ooze on the shield. Fumes: clouds trailing behind it. Spoil: purple bands, goggles and flies.
const SHIELD = 'M100 72 Q130 78 134 110 Q136 152 100 180 Q64 152 66 110 Q70 78 100 72 Z';
const stinkbug = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    leg(legs, [[74, 98], [52, 90], [42, 106]], '#4a3a14', 4);
    leg(legs, [[70, 122], [48, 126], [40, 146]], '#4a3a14', 4);
    leg(legs, [[74, 146], [56, 158], [52, 178]], '#4a3a14', 4);
    const b = get('body');
    b.path(SHIELD, b.body('#c4c85a', '#7e8a2a', '#3e4a10'), { sw: 3 });
    b.path('M100 100 Q116 112 112 134 Q106 152 100 160 Q94 152 88 134 Q84 112 100 100 Z', b.body('#d8dc78', '#98a638', '#56640e'), { sw: 2, op: 0.9 });
    b.line('M100 76 L100 100', INK, 2, { op: 0.6 });
    for (const [x, y] of [[82, 100], [118, 100], [76, 122], [124, 122], [80, 146], [120, 146]]) b.circ(x, y, 2.6, '#4a5a14', { stroke: null, op: 0.8 });
    b.shine(84, 116, 6, 18, -8, 0.4);
    antenna(b, [[92, 54], [80, 36], [70, 30]], '#3a2e0e', 2.8, 3.4, '#d8dc78');
    b.ell(100, 64, 16, 13, b.body('#c4c85a', '#7e8a2a', '#3e4a10'));
    both((x) => b.eye(x(9.5), 62, 6, 6.6));
    b.line('M95 72 Q100 77 105 72', INK, 2);
  },
  parts: [
    // Rot
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      if (t >= 5) s.path(SHIELD, s.body('#9a9a40', '#52521a', '#1e2206'), { sw: 3, op: 0.6 });
      const spots = [[84, 118, 7], [116, 128, 6], [96, 148, 6], [112, 104, 5], [80, 142, 4.5], [118, 150, 4.5]];
      for (const [x, y, r] of spots.slice(0, Math.min(spots.length, 1 + t))) {
        s.circ(x, y, r, t >= 4 ? '#3a2a10' : '#6a4a18', { stroke: null, op: 0.88 });
        s.circ(x - r * 0.25, y - r * 0.3, r * 0.4, '#b08a42', { stroke: null, op: 0.6 });
      }
      if (t >= 3) for (const x of [76, 124]) s.path(`M${x - 3.5} 152 Q${x} 176 ${x + 3.5} 152 Z`, '#5a6a14', { sw: 1.4 });
      if (t >= 5) {
        const top = get('top');
        for (const [x, y] of [[58, 70], [146, 82], [150, 128]]) {
          top.ell(x - 4, y - 4, 5, 3, '#ffffff', { op: 0.7, stroke: null, rot: -30 });
          top.ell(x + 4, y - 4, 5, 3, '#ffffff', { op: 0.7, stroke: null, rot: 30 });
          top.circ(x, y, 3, INK, { stroke: null });
        }
      }
      if (t === 6) halo(get('glow'), 100, 130, 88, '#a8ff3a', 0.5);
    },
    // Fumes
    (t, get) => {
      if (t < 1) return;
      const tr = get('trail');
      const puffs = [[100, 190, 17], [76, 184, 12], [124, 184, 12], [58, 164, 10], [142, 164, 10], [100, 174, 14]];
      for (const [x, y, r] of puffs.slice(0, Math.min(puffs.length, 1 + t))) {
        const rr = r * (0.85 + t * 0.06);
        tr.circ(x, y, rr, '#b8d048', { stroke: null, op: 0.42 });
        tr.circ(x - rr * 0.2, y - rr * 0.2, rr * 0.55, '#e4f48a', { stroke: null, op: 0.45 });
      }
      if (t >= 3) both((x) => tr.line(`M${x(44)} 150 q8 -10 0 -20 t0 -20`, '#d4ec6a', 3, { op: 0.6 }));
      if (t >= 5) both((x) => tr.line(`M${x(58)} 120 q8 -10 0 -20 t0 -20`, '#d4ec6a', 3, { op: 0.6 }));
      if (t === 6) halo(get('glow'), 100, 140, 96, '#c8ff4a', 0.4);
    },
    // Spoil
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      for (let i = 0; i < Math.min(t, 5); i++) s.line(`M${76 - (i % 2)} ${114 + i * 12} Q100 ${124 + i * 12} ${124 + (i % 2)} ${114 + i * 12}`, t >= 5 ? '#c88aff' : '#7a3a9a', 4, { op: 0.8 });
      const top = get('top');
      if (t >= 2) both((x) => top.circ(x(30), 30, 4.6, '#c88aff', { sw: 1.6 }));
      if (t >= 4) {
        both((x) => top.circ(x(9.5), 62, 9.5, 'none', { stroke: '#4a2a6a', sw: 2.6 }));
        top.line('M90.5 62 L109.5 62', '#4a2a6a', 2.4);
      }
      if (t >= 5) top.circ(100, 76, 6, '#7a3a9a', { sw: 1.8 });
      if (t === 6) halo(get('glow'), 100, 120, 92, '#b060ff', 0.45);
    },
  ],
};

// ---------------------------------------------------------------- FARMING ANT
// Herd: green aphids on its back. Honeydew: amber drops and a glow. Savings: a pile of coins, and a crown.
const FARM = '#b8501e';
const farmant = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    for (const [y, out, down] of [[84, 54, -10], [94, 58, 8], [104, 50, 28]]) {
      leg(legs, [[88, y], [88 - out * 0.5, y - 6 + (down > 0 ? 4 : 0)], [88 - out, y + down]], '#5a2a10', 3.6);
    }
    const b = get('body');
    b.ell(100, 146, 27, 35, b.body('#e0743a', FARM, '#5a220a'));
    b.line('M100 114 L100 178', INK, 1.8, { op: 0.4 });
    b.shine(88, 138, 6, 18, -8, 0.4);
    b.circ(100, 108, 6, '#7a3414', { sw: 2.2 });
    b.ell(100, 90, 14, 17, b.body('#e0743a', FARM, '#5a220a'));
    b.ell(100, 62, 17, 15, b.body('#e0743a', FARM, '#5a220a'));
    for (const s of [-1, 1]) {
      b.path(`M${100 + s * 8} 50 Q${100 + s * 15} 40 ${100 + s * 9} 34 Q${100 + s * 10} 44 ${100 + s * 4} 50 Z`, '#3a1a08', { sw: 1.6 });
      b.eye(100 + s * 10.5, 62, 5, 5.6);
    }
    b.line('M95 72 Q100 76 105 72', INK, 1.8);
    antenna(b, [[92, 52], [80, 38], [70, 36]], '#3a1a08', 2.6, 2.8, '#3a1a08');
  },
  parts: [
    // Herd
    (t, get) => {
      if (t < 1) return;
      const L = get('back');
      const spots = [[100, 138], [84, 152], [116, 152], [100, 166], [80, 130], [120, 130]];
      for (const [x, y] of spots.slice(0, t)) {
        const fill = t === 6 ? L.body('#fff6b0', '#ffd23f', '#a8780a') : L.body('#c8f88a', '#7ad03a', '#2e6a10');
        L.ell(x, y, 8, 9.5, fill, { sw: 1.8 });
        for (const dx of [-3, 3]) L.circ(x + dx, y - 3, 1.4, INK, { stroke: null });
        L.line(`M${x - 6} ${y + 3} l-5 4 M${x + 6} ${y + 3} l5 4`, INK, 1.6);
      }
      if (t === 6) halo(get('glow'), 100, 146, 70, '#ffd23f', 0.5);
    },
    // Honeydew
    (t, get) => {
      if (t < 1) return;
      const L = get('top');
      const spots = [[88, 136, 5], [112, 148, 5.5], [98, 160, 4.5], [118, 128, 4], [84, 154, 4], [100, 128, 4]];
      for (const [x, y, r] of spots.slice(0, Math.min(spots.length, t + 1))) {
        drop(L, x, y, r, L.body('#fff0a0', '#f2b01e', '#a8660a'), { stroke: '#8a5206' });
        L.circ(x - r * 0.3, y - r * 0.2, r * 0.25, '#fff', { stroke: null, op: 0.8 });
      }
      if (t >= 3) for (const x of [76, 124]) L.line(`M${x} 150 L${x} ${164 + t}`, '#f2b01e', 3.6, { op: 0.9 });
      if (t >= 5) halo(get('glow'), 100, 146, 78, '#ffcf4a', 0.45);
      if (t === 6) for (const [x, y] of [[62, 120], [140, 168], [136, 112]]) star(L, x, y, 5, '#fffbe0', { sw: 0.8, stroke: '#c8932a' }, 4, 0.3);
    },
    // Savings
    (t, get) => {
      if (t < 1) return;
      const L = get('arms');
      const n = Math.min(t + 1, 6);
      for (let i = 0; i < n; i++) coin(L, 46 + (i % 2) * 5, 142 - i * 7, 10);
      if (t >= 3) {
        L.path('M30 150 Q22 128 34 124 Q42 134 46 150 Z', '#8a6a3a', { sw: 2 });
        L.line('M33 124 Q38 118 44 124', '#8a6a3a', 3);
      }
      const top = get('top');
      if (t >= 5) {
        const g = gold(top);
        poly(top, [[86, 50], [88, 36], [94, 44], [100, 32], [106, 44], [112, 36], [114, 50]], g, { sw: 2 });
        diamond(top, 100, 42, 3, 4, '#e0242c', { sw: 1 });
      }
      if (t === 6) halo(get('glow'), 54, 130, 46, '#ffd23f', 0.55);
    },
  ],
};

// ---------------------------------------------------------------- WHIRLIGIG BEETLE
// Maelstrom: whirlpool arms on the water. Undertow: waves on its back and a wake. Drowning: jaws and bubbles.
const whirligig = {
  wingPivot: null,
  base(get) {
    const w = get('water');
    w.circ(100, 112, 74, 'none', { stroke: '#e8faff', sw: 3, op: 0.55 });
    w.circ(100, 112, 90, 'none', { stroke: '#bfeeff', sw: 2.4, op: 0.32 });
    const legs = get('legs');
    both((x) => { for (const y of [100, 124, 148]) legs.ell(x(44), y, 15, 5.5, '#202638', { sw: 2, rot: x(1) < 100 ? -12 : 12 }); });
    const b = get('body');
    b.ell(100, 118, 34, 46, b.body('#6a7ea0', '#1e2a46', '#080c18'));
    b.line('M100 76 L100 162', INK, 2, { op: 0.8 });
    b.shine(84, 106, 7, 24, -8, 0.5);
    b.ell(100, 66, 18, 13, b.body('#5a6a8a', '#1a2236', '#080c18'));
    both((x) => { b.circ(x(8), 62, 4.4, '#0a0f1a', { sw: 1.6 }); b.circ(x(13), 70, 3.4, '#0a0f1a', { sw: 1.4 }); b.circ(x(9.2), 60.6, 1.3, '#fff', { stroke: null }); });
    antenna(b, [[92, 54], [84, 46]], '#202638', 2.6, 2.6, '#202638');
  },
  parts: [
    // Maelstrom
    (t, get) => {
      if (t < 1) return;
      const w = get('water');
      const arms = Math.min(1 + Math.ceil(t / 2), 4);
      for (let k = 0; k < arms; k++) w.line(spiral(100, 112, 80 + t * 0.8, 22, 0.9 + t * 0.06, (k * Math.PI * 2) / arms), t >= 5 ? '#ffffff' : '#e8faff', 3.4 + t * 0.2, { op: 0.8 });
      if (t >= 4) w.circ(100, 112, 30, 'none', { stroke: '#4ac0ee', sw: 3, op: 0.7 });
      if (t === 6) halo(get('glow'), 100, 112, 100, '#4ac8ff', 0.55);
    },
    // Undertow
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      for (let i = 0; i < Math.min(t, 5); i++) s.line(`M${78 + (i % 2) * 2} ${96 + i * 13} Q100 ${88 + i * 13} ${122 - (i % 2) * 2} ${96 + i * 13}`, t >= 4 ? '#bfeeff' : '#5ac0ee', 3.6, { op: 0.9 });
      const tr = get('trail');
      for (let i = 0; i < Math.min(t, 4); i++) {
        const y = 170 + i * 7;
        both((x) => tr.line(`M${x(8 + i * 2)} ${y} Q${x(26 + i * 6)} ${y + 6} ${x(40 + i * 10)} ${y + 18}`, '#e8faff', 3.2, { op: 0.85 - i * 0.1 }));
      }
      if (t === 6) halo(get('glow'), 100, 130, 80, '#9ae0ff', 0.45);
    },
    // Drowning
    (t, get) => {
      if (t < 1) return;
      const a = get('arms');
      const len = 14 + t * 3.4;
      both((x) => {
        a.path(`M${x(10)} 60 Q${x(18)} ${46 - len * 0.4} ${x(4)} ${52 - len} Q${x(8)} ${46 - len * 0.3} ${x(3)} 58 Z`, steel(a), { sw: 1.8 });
      });
      const s = get('skin');
      if (t >= 3) for (const y of [112, 130, 148]) s.line(`M82 ${y} L118 ${y}`, '#e0422c', 3, { op: 0.75 });
      const top = get('top');
      for (const [x, y, r] of [[150, 90, 6], [58, 76, 5], [146, 140, 4], [52, 120, 4]].slice(0, 1 + Math.min(t, 3))) { top.circ(x, y, r, 'none', { stroke: '#e8faff', sw: 2, op: 0.9 }); top.shine(x - r * 0.3, y - r * 0.3, r * 0.25, r * 0.18, -30, 0.9); }
      if (t === 6) halo(get('glow'), 100, 112, 96, '#1a6aa8', 0.6);
    },
  ],
};

// ---------------------------------------------------------------- ANTLION
// Deep Pit: the jaws. Sand Trap: the crater it sits in. Colony: young antlions peeking out.
const JAW = (L, x, s, fill, teeth) => {
  const out = x(34) - x(0);
  L.path(`M${x(12)} 70 Q${x(34 + s * 6)} ${50 - s * 6} ${x(16 + s * 2)} ${20 - s * 12} Q${x(26 + s * 2)} ${46 - s * 4} ${x(8)} 62 Z`, fill, { sw: 2.2 });
  for (let i = 0; i < teeth; i++) {
    const f = 0.25 + i * 0.16;
    L.path(`M${x(12 + out * 0)} ${68 - i * 6 - f * 8} L${x(6)} ${64 - i * 6 - f * 8} L${x(10)} ${58 - i * 6 - f * 8} Z`, '#f4ecd0', { sw: 1, stroke: '#4a2e10' });
  }
};
const antlion = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    both((x) => { for (const [y, o] of [[104, 26], [118, 30], [132, 26]]) leg(legs, [[x(20), y], [x(20 + o), y - 4], [x(26 + o), y + 14]], '#5a4426', 3.6, false); });
    const b = get('body');
    b.ell(100, 150, 32, 36, b.body('#d8c08a', '#9a7c48', '#4a3618'));
    for (const y of [138, 154, 170]) b.line(`M72 ${y} Q100 ${y + 8} 128 ${y}`, INK, 1.8, { op: 0.35 });
    for (const [x, y] of [[84, 146], [116, 156], [96, 168], [108, 140]]) b.circ(x, y, 2.4, '#5a4426', { stroke: null, op: 0.7 });
    b.ell(100, 106, 25, 19, b.body('#c8ae78', '#8a6c3c', '#3e2c10'));
    b.ell(100, 78, 25, 18, b.body('#b89a66', '#6a4c26', '#2a1c08'));
    both((x) => { b.circ(x(12), 72, 4.2, '#0a0804', { sw: 1.6 }); b.circ(x(13.4), 70.6, 1.3, '#fff', { stroke: null }); });
    b.shine(88, 140, 7, 18, -8, 0.4);
  },
  parts: [
    // Deep Pit
    (t, get) => {
      const a = get('arms');
      const fill = t >= 5 ? a.body('#ffd6a0', '#d8501c', '#5a1204') : a.body('#6a4c26', '#3a280e', '#1a1004');
      both((x) => JAW(a, x, [0, 0.4, 0.8, 1.2, 1.6, 2, 2.6][t], fill, Math.min(t, 4)));
      if (t === 6) halo(get('glow'), 100, 40, 54, '#ff6a2a', 0.6);
    },
    // Sand Trap
    (t, get) => {
      const w = get('water');
      const R = 76 + t * 3;
      w.circ(100, 114, R, w.grad('radial', [[0.2, '#8a6a38', 0.8], [0.7, '#d8c08a', 0.7], [1, '#e8d8a8', 0.2]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
      for (const k of [0.9, 0.66, 0.42]) w.circ(100, 114, R * k, 'none', { stroke: '#7a5c2c', sw: 2.4, op: 0.55 });
      if (t >= 3) w.line(spiral(100, 114, R * 0.9, R * 0.3, 1.4, 0), '#7a5c2c', 3, { op: 0.6 });
      if (t >= 5) for (const [x, y] of [[40, 80], [160, 90], [48, 150], [156, 150]]) w.circ(x, y, 5, '#a88a50', { stroke: null, op: 0.8 });
      if (t === 6) halo(get('glow'), 100, 114, 98, '#ffd88a', 0.4);
    },
    // Colony
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const spots = [[40, 120], [160, 120], [52, 168], [148, 168], [30, 88], [170, 88]];
      for (const [x, y] of spots.slice(0, Math.min(spots.length, t))) {
        top.ell(x, y + 6, 17, 10, '#8a6a38', { stroke: '#4a3618', sw: 2, op: 0.9 });
        top.ell(x, y, 11, 8, top.body('#c8ae78', '#8a6c3c', '#3e2c10'), { sw: 2 });
        for (const d of [-1, 1]) top.path(`M${x + d * 4} ${y - 4} q${d * 7} -8 ${d * 2} -14`, 'none', { stroke: INK, sw: 2.2 });
      }
    },
  ],
};

// ---------------------------------------------------------------- RHINO BEETLE
// Slam: cracks in the ground round its feet. Shove: shoulder plates and dust behind it. Horn: the horn itself.
const rhinobeetle = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    both((x) => { for (const [y, o] of [[92, 36], [118, 42], [144, 36]]) leg(legs, [[x(24), y], [x(24 + o), y - 6], [x(30 + o), y + 14]], '#2a1608', 5.4, false); });
    const b = get('body');
    b.ell(100, 142, 44, 50, b.body('#a8683a', '#5a2e12', '#1c0c04'));
    b.line('M100 94 L100 192', INK, 2.6, { op: 0.8 });
    b.shine(80, 130, 8, 28, -8, 0.4);
    b.ell(100, 96, 36, 24, b.body('#8a5430', '#4a260e', '#180a02'));
    b.ell(100, 66, 21, 15, b.body('#8a5430', '#4a260e', '#180a02'));
    both((x) => { b.circ(x(15), 64, 4.4, '#0a0804', { sw: 1.6 }); b.circ(x(16.4), 62.6, 1.4, '#fff', { stroke: null }); });
  },
  parts: [
    // Slam
    (t, get) => {
      if (t < 1) return;
      const w = get('water');
      const cracks = [
        'M52 96 L34 86 L26 70', 'M148 96 L166 86 L174 70', 'M46 132 L26 138 L16 154', 'M154 132 L174 138 L184 154',
        'M60 178 L50 194', 'M140 178 L150 194', 'M100 198 L96 190',
      ];
      for (const d of cracks.slice(0, Math.min(cracks.length, 1 + t))) w.line(d, t >= 5 ? '#ff7a1a' : '#3a2410', 3.8);
      if (t >= 3) for (const [x, y, r] of [[38, 108, 5], [162, 112, 5], [70, 190, 4], [132, 190, 4]]) w.circ(x, y, r, '#7a6a58', { sw: 1.6 });
      if (t === 6) halo(get('glow'), 100, 130, 100, '#ff7a1a', 0.55);
    },
    // Shove
    (t, get) => {
      if (t < 1) return;
      const L = get('back');
      const metal = t >= 6 ? gold(L) : steel(L);
      both((x) => poly(L, [[x(30), 84], [x(46), 94], [x(40), 112], [x(24), 106]], metal, { sw: 2.2 }));
      if (t >= 3) poly(L, [[84, 80], [100, 74], [116, 80], [112, 92], [88, 92]], metal, { sw: 2.2 });
      if (t >= 5) for (const y of [118, 136, 154]) L.line(`M70 ${y} Q100 ${y + 8} 130 ${y}`, metal, 4.2);
      const tr = get('trail');
      for (let i = 0; i < Math.min(t, 4); i++) both((x) => tr.line(`M${x(30 + i * 12)} ${186 + i * 3} L${x(34 + i * 12)} ${198}`, '#d8c8a0', 3.4, { op: 0.7 }));
      if (t >= 4) for (const [x, y, r] of [[100, 196, 10], [74, 192, 8], [126, 192, 8]]) tr.circ(x, y, r, '#d8c8a0', { stroke: null, op: 0.5 });
    },
    // Horn
    (t, get) => {
      const top = get('top');
      const len = [44, 52, 58, 64, 70, 76, 84][t], thick = [5, 6, 6.6, 7.2, 8, 8.8, 10][t];
      const metal = t >= 6 ? gold(top) : t >= 3 ? steel(top) : top.body('#6a4a2a', '#3a2410', '#1c1004');
      const tipY = 66 - len;
      poly(top, [[100 - thick, 62], [100 - thick * 0.7, tipY + 20], [100 - thick * 0.9, tipY + 8], [100 - 1, tipY], [100 + 1, tipY], [100 + thick * 0.9, tipY + 8], [100 + thick * 0.7, tipY + 20], [100 + thick, 62]], metal, { sw: 2.6 });
      if (t >= 1) both((x) => poly(top, [[x(thick * 0.6), tipY + 24], [x(thick + 9), tipY + 14], [x(thick * 0.5), tipY + 12]], metal, { sw: 2 }));
      if (t >= 2) for (const y of [tipY + 34, tipY + 44]) top.line(`M${100 - thick * 0.7} ${y} L${100 + thick * 0.7} ${y}`, INK, 1.8, { op: 0.6 });
      if (t >= 4) both((x) => poly(top, [[x(thick * 0.8), tipY + 40], [x(thick + 11), tipY + 34], [x(thick * 0.7), tipY + 28]], metal, { sw: 2 }));
      if (t >= 5) diamond(top, 100, tipY + 14, 3.4, 6, '#e0242c', { sw: 1 });
      if (t === 6) { halo(get('glow'), 100, tipY + 10, 46, '#ffd23f', 0.6); star(top, 100, tipY - 4, 8, '#fffbe0', { sw: 1, stroke: '#c8932a' }, 4, 0.3); }
    },
  ],
};

// ---------------------------------------------------------------- ANT NEST
// Colony: more entrances and a bigger mound. Soldiers: thorns, spears and a banner. Foragers: leaves, seeds and a hoard.
const MOUND = 62;
const antnest = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    for (let i = 0; i < 14; i++) {
      const a = (i / 14) * Math.PI * 2 + 0.2, r = MOUND + 12;
      const x = 100 + Math.cos(a) * r, y = 106 + Math.sin(a) * r * 0.92;
      legs.path(`M${x - 4} ${y + 4} Q${x} ${y - 14} ${x + 4} ${y + 4} Z`, '#5a9a2c', { sw: 1.4, stroke: '#2c5214' });
    }
    const b = get('body');
    b.circ(100, 106, MOUND, b.grad('radial', [[0, '#d8a868'], [0.6, '#a07040'], [1, '#5a3a1c']], 'cx="0.38" cy="0.3" r="0.9"'), { sw: 3.4 });
    for (const k of [0.82, 0.62]) b.circ(100, 106, MOUND * k, 'none', { stroke: '#6a4624', sw: 2, op: 0.45 });
    for (const [x, y, r] of [[56, 96, 3], [140, 92, 3.4], [66, 140, 3], [136, 138, 3.4], [100, 156, 3], [100, 62, 3]]) b.circ(x, y, r, '#7a5630', { stroke: null, op: 0.8 });
    b.shine(76, 78, 14, 8, -30, 0.3);
    const top = get('top');
    top.ell(100, 106, 22, 15, '#2a1608', { sw: 3 });
    top.ell(100, 109, 15, 9, '#0a0602', { stroke: null });
    top.path('M80 102 Q100 86 120 102', 'none', { stroke: '#d8a868', sw: 3 });
  },
  parts: [
    // Colony
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      const holes = [[62, 80], [138, 82], [60, 134], [140, 136], [100, 148], [100, 66]];
      for (const [x, y] of holes.slice(0, Math.min(holes.length, t))) {
        s.ell(x, y, 10, 7, '#6a4624', { sw: 2 });
        s.ell(x, y + 1.5, 6.4, 4, '#0a0602', { stroke: null });
      }
      const tr = get('trail');
      if (t >= 3) for (let i = 0; i < 10; i++) { const a = i * 0.65; tr.circ(100 + Math.cos(a) * 80, 106 + Math.sin(a) * 74, 3.4, '#8a8a8a', { sw: 1.4 }); }
      if (t >= 5) { const top = get('top'); top.ell(100, 92, 11, 14, top.body('#d8a868', '#a07040', '#5a3a1c'), { sw: 2.4 }); top.ell(100, 84, 6, 4, '#0a0602', { stroke: null }); }
      if (t === 6) halo(get('glow'), 100, 106, 96, '#ffb04a', 0.4);
    },
    // Soldiers
    (t, get) => {
      if (t < 1) return;
      const back = get('back');
      const n = 4 + t * 2;
      for (let i = 0; i < n; i++) {
        const a = (i / n) * Math.PI * 2 + 0.1, r = MOUND - 2;
        const cx = 100 + Math.cos(a) * r, cy = 106 + Math.sin(a) * r * 0.92;
        const len = 12 + t * 1.6, nx = Math.cos(a), ny = Math.sin(a) * 0.92;
        const tip = [cx + nx * len, cy + ny * len];
        poly(back, [[cx - ny * 4, cy + nx * 4], tip, [cx + ny * 4, cy - nx * 4]], t >= 6 ? gold(back) : '#a02a16', { sw: 1.8 });
      }
      if (t >= 3) {
        const arms = get('arms');
        arms.line('M150 78 L150 28', '#4a2e12', 3.4);
        poly(arms, [[150, 28], [176, 36], [150, 46]], t >= 6 ? '#ffd23f' : '#d8301c', { sw: 2 });
      }
      if (t === 6) halo(get('glow'), 100, 106, 92, '#ff6a2a', 0.4);
    },
    // Foragers
    (t, get) => {
      if (t < 1) return;
      const L = get('back');
      const leaves = [[62, 100, -20], [138, 98, 25], [78, 140, 160], [122, 140, -150], [100, 70, 90], [100, 150, 0]];
      for (const [x, y, a] of leaves.slice(0, Math.min(leaves.length, t))) {
        L.add(`<g transform="rotate(${a} ${x} ${y})">`);
        L.path(`M${x - 15} ${y} Q${x} ${y - 11} ${x + 15} ${y} Q${x} ${y + 11} ${x - 15} ${y} Z`, L.body('#a8e86a', '#5aa82a', '#2c6a10'), { sw: 2 });
        L.line(`M${x - 13} ${y} L${x + 13} ${y}`, '#2c5214', 1.6);
        L.add('</g>');
      }
      if (t >= 4) for (const [x, y] of [[112, 100], [88, 112], [100, 128], [120, 122]]) L.ell(x, y, 5, 3.4, '#ffd23f', { sw: 1.4, stroke: '#8a5c08', rot: x * 3 });
      if (t === 6) halo(get('glow'), 100, 106, 90, '#ffd23f', 0.5);
    },
  ],
};

module.exports = { stinkbug, farmant, whirligig, antlion, rhinobeetle, antnest };
