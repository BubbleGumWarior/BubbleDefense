'use strict';
// The Assassin Bug: a leaf that hunts. Top-down, facing up, 200x200 box, centre 100,100.
// Open Wounds: the leaf reddens and the beak grows barbs. Killer Blade: the forelegs become scythes.
// Stalker: longer legs, leaf camouflage and wings.
const { INK, leg, antenna, star } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };

// The leaf-shaped back, tip towards the tail.
const LEAF = 'M100 96 Q128 98 136 124 Q142 148 122 168 Q110 180 100 194 Q90 180 78 168 Q58 148 64 124 Q72 98 100 96 Z';
const veins = (L, color, w, op = 1) => {
  L.line('M100 100 L100 188', color, w + 0.8, { op });
  both((x) => {
    for (const [y, dx, dy] of [[112, 26, 12], [128, 34, 14], [146, 30, 15], [163, 19, 13]]) L.line(`M${x(0)} ${y} Q${x(dx * 0.55)} ${y + dy * 0.3} ${x(dx)} ${y + dy}`, color, w, { op });
  });
};

// A raptorial foreleg: shoulder, elbow, wrist, then the blade.
const foreleg = (L, color, w, tip) => {
  leg(L, [[88, 90], [62, 80], [66, 56]], color, w);
  both((x) => L.path(`M${x(34)} 58 Q${x(44)} ${tip} ${x(14)} ${tip + 4} Q${x(30)} ${tip + 12} ${x(27)} 58 Z`, '#d8e4a0', { sw: 2 }));
};

const assassin = {
  wingPivot: [100, 104],
  base(get) {
    const legs = get('legs');
    leg(legs, [[86, 104], [54, 92], [34, 112]], '#4e6a1e', 4.4);
    leg(legs, [[86, 114], [56, 132], [44, 170]], '#4e6a1e', 4.4);
    const b = get('body');
    const green = b.body('#d2ee7a', '#78ac34', '#3a661a');
    b.path(LEAF, green, { sw: 3 });
    veins(b, '#3f6a1c', 2.2);
    b.shine(82, 126, 8, 20, 22, 0.35);
    // narrow neck and shoulders
    b.path('M100 72 Q112 80 116 94 Q108 104 100 104 Q92 104 84 94 Q88 80 100 72 Z', b.body('#b8d860', '#5e8c26', '#2e5012'), { sw: 2.6 });
    both((x) => b.path(`M${x(14)} 88 L${x(24)} 82 L${x(17)} 95 Z`, '#5e8c26', { sw: 1.8 }));
    const arms = get('arms');
    foreleg(arms, '#658e28', 6.4, 36);
    const top = get('top');
    antenna(top, [[94, 56], [78, 34], [58, 30]], '#3a4a14', 2.6, 3.2, '#c8402a');
    // the stabbing beak
    top.path('M95 52 Q96 30 108 18 Q101 34 105 52 Z', '#8a4a20', { sw: 2.2 });
    top.ell(100, 62, 17, 18, top.body('#c4e26a', '#6c9a2c', '#33580f'));
    both((x) => {
      top.ell(x(13), 58, 8.5, 9.5, '#ffb020', { sw: 2.2 });
      top.ell(x(12), 55, 3.4, 5.4, '#4a1004', { stroke: null });
      top.circ(x(14), 53, 1.8, '#fff', { stroke: null });
      // a narrowed lid keeps it looking mean
      top.line(`M${x(21)} 50 L${x(5)} 55`, '#2e4a10', 3.4);
    });
  },
  parts: [
    // Open Wounds: barbs on the beak, red veins, then the whole leaf turns to blood
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const len = [0, 16, 14, 12, 10, 8, 2][t];
      top.path(`M94 52 Q94 ${len + 14} ${110} ${len} Q101 ${len + 18} 106 52 Z`, t >= 4 ? '#b01c12' : '#96381a', { sw: 2.2 });
      for (let i = 0; i < Math.min(t + 1, 5); i++) top.path(`M96 ${46 - i * 6} L${88 - (t >= 6 ? 3 : 0)} ${47 - i * 6} L97 ${41 - i * 6} Z`, '#d8341e', { sw: 1.4 });
      const s = get('skin');
      if (t >= 5) s.path(LEAF, s.body('#ff8a6a', '#b8241a', '#5c0a08'), { sw: 3 });
      if (t >= 2) veins(s, t >= 5 ? '#ffd0c0' : '#c02a18', 1.4 + t * 0.2);
      if (t >= 3) for (const [x, y, r] of [[86, 132, 4.6], [116, 144, 5.4], [96, 162, 3.8], [112, 118, 3.4], [84, 154, 3]].slice(0, t)) s.circ(x, y, r, '#d01c14', { stroke: '#5a0806', sw: 1.4 });
      if (t >= 4) {
        s.path(LEAF, 'none', { stroke: '#d01c14', sw: 3.6 });
        const tail = get('tail');
        for (const [x, y, r] of [[80, 182, 4], [120, 186, 4.6], [101, 199, 3]]) tail.path(`M${x} ${y - r * 2} Q${x + r} ${y - r * 0.4} ${x} ${y + r} Q${x - r} ${y - r * 0.4} ${x} ${y - r * 2} Z`, '#e0241a', { sw: 1.4, stroke: '#5a0806' });
      }
      if (t === 6) { const g = get('glow'); g.ell(100, 130, 66, 74, g.grad('radial', [[0.45, '#ff2a1a', 0.55], [1, '#ff2a1a', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
    },
    // Killer Blade: thicker forelegs and bigger blades, then plate on the shoulders
    (t, get) => {
      if (t < 1) return;
      const arms = get('arms');
      const gold = t === 6;
      const blade = arms.grad('linear', gold ? [[0, '#fff6b0'], [0.5, '#f2c230'], [1, '#9a6c08']] : [[0, '#ffffff'], [0.5, '#c4ced6'], [1, '#6f7c88']], 'x1="0" y1="0" x2="1" y2="1"');
      leg(arms, [[88, 90], [62 - t, 80], [66 - t, 56]], t >= 5 ? '#3e5a18' : '#658e28', 6.4 + t * 0.7);
      const reach = [0, 36, 34, 28, 26, 22, 10][t], wide = [0, 4, 6, 10, 12, 15, 24][t];
      both((x) => {
        arms.path(`M${x(36 + t)} 60 Q${x(48 + wide)} ${reach + 2} ${x(10)} ${reach} Q${x(30 + wide / 2)} ${reach + 14} ${x(27 + t)} 60 Z`, blade, { sw: 2.2 });
        if (t >= 2) for (let i = 0; i < Math.min(t, 4); i++) arms.path(`M${x(38 + t)} ${62 + i * 5} L${x(49 + t)} ${62 + i * 5} L${x(37 + t)} ${68 + i * 5} Z`, blade, { sw: 1.4 });
      });
      if (t >= 4) {
        const sh = get('shell');
        sh.path('M100 74 Q116 82 122 96 Q110 110 100 106 Q90 110 78 96 Q84 82 100 74 Z', sh.body('#e8eef2', '#8a98a4', '#3e4a54'), { sw: 2.8 });
        sh.line('M100 78 L100 106', INK, 2);
      }
      if (t >= 5) {
        const top = get('top');
        both((x) => top.line(`M${x(-10)} 124 L${x(10)} 148`, '#ffd23f', 5));
        top.circ(100, 136, 17, 'none', { stroke: '#ffd23f', sw: 3 });
      }
      if (t === 6) { const top = get('top'); for (const [x, y, r] of [[36, 30, 8], [164, 30, 8], [30, 70, 5], [170, 70, 5]]) star(top, x, y, r, '#fffbe0', { sw: 1, stroke: '#c8932a' }, 4, 0.28); }
    },
    // Stalker: long legs, glowing eyes, leaf fronds and wings
    (t, get) => {
      if (t < 1) return;
      const legs = get('legs');
      const far = [0, 8, 9, 11, 14, 17, 20][t];
      leg(legs, [[86, 104], [54 - far * 0.6, 90], [34 - far, 116]], '#4e6a1e', 4.4);
      leg(legs, [[86, 114], [56 - far * 0.6, 134], [44 - far * 0.7, 174 + far * 0.8]], '#4e6a1e', 4.4);
      const top = get('top');
      if (t >= 2) both((x) => { top.ell(x(13), 58, 7, 8, '#b6ff4a', { stroke: null, op: 0.9 }); top.ell(x(12), 56, 1.8, 6, '#143a04', { stroke: null }); });
      if (t >= 3) {
        const back = get('tail');
        const n = t >= 5 ? 3 : 2;
        both((x, s) => {
          for (let i = 0; i < n; i++) {
            const y = 118 + i * 24, out = 40 + t * 2 - i * 5;
            back.path(`M${x(16)} ${y} Q${x(out - 6)} ${y - 14} ${x(out + 12)} ${y + 8} Q${x(out - 10)} ${y + 18} ${x(16)} ${y} Z`, ['#8cbc3e', '#a8c848', '#c8a838'][i], { sw: 2.2 });
            back.line(`M${x(18)} ${y} L${x(out + 8)} ${y + 8}`, '#4a6c1c', 1.6);
          }
        });
      }
      if (t >= 4) {
        const w = get('wings');
        const film = w.grad('linear', [[0, t === 6 ? '#e8ffd8' : '#d8f0a0', 0.75], [1, t === 6 ? '#8ae0c0' : '#9ac850', 0.4]], 'x1="0" y1="0" x2="1" y2="1"');
        const span = [0, 0, 0, 0, 58, 66, 76][t];
        both((x) => {
          w.path(`M${x(8)} 104 Q${x(span * 0.7)} 84 ${x(span)} 118 Q${x(span * 0.6)} 146 ${x(12)} 132 Z`, film, { sw: 2, op: 0.92 });
          w.line(`M${x(10)} 108 Q${x(span * 0.55)} 106 ${x(span - 6)} 118 M${x(30)} 105 L${x(40)} 92 M${x(40)} 110 L${x(48)} 134`, '#4a7020', 1.3, { op: 0.7 });
        });
      }
      if (t >= 5) {
        const trail = get('trail');
        both((x) => { for (const [dx, y, len] of [[18, 186, 14], [34, 178, 18], [6, 196, 10]]) trail.line(`M${x(dx)} ${y} l${x(1) > 100 ? 4 : -4} ${len}`, '#eaffc0', 3, { op: 0.75 }); });
      }
      if (t === 6) { const g = get('glow'); g.ell(100, 110, 84, 84, g.grad('radial', [[0.5, '#7affc8', 0.45], [1, '#7affc8', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null }); }
    },
  ],
};

module.exports = { assassin };
