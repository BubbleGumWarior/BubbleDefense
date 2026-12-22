'use strict';
// The Water Strider: a slim body on long thin legs. Top-down, facing up, 200x200 box, centre 100,100.
// Big Ripples: paddle feet, a blue back, then a wave behind it. Needle Spear: its beak becomes a lance.
// Surface Tension: beads on its knees, silver stripes, then frost and a mirror ring.
// The long middle legs are in the shell slot, which the game rows.
const { INK, leg, antenna, poly, star, diamond, gold, steel } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };

const BODY = 'M100 66 Q114 72 114 94 Q117 120 113 142 Q110 164 100 176 Q90 164 87 142 Q83 120 86 94 Q86 72 100 66 Z';
const LEG = '#6e4a2a';
// Offsets from the centre line: knee and foot of the middle and hind legs.
const MID = { hip: [10, 96], knee: [52, 74], foot: [88, 104] };
const HIND = { hip: [9, 118], knee: [44, 146], foot: [66, 190] };
const limb = (L, l, color, w) => leg(L, [l.hip, l.knee, l.foot].map(([x, y]) => [100 - x, y]), color, w);

const waterstrider = {
  wingPivot: [100, 100],
  base(get) {
    limb(get('legs'), HIND, LEG, 4.2);
    limb(get('shell'), MID, LEG, 4.6);
    const arms = get('arms');
    leg(arms, [[90, 80], [72, 62], [80, 42]], LEG, 4.2);
    both((x) => arms.circ(x(20), 42, 3.6, '#c89058', { sw: 1.8 }));
    const b = get('body');
    b.path(BODY, b.body('#d8a870', '#8a5c34', '#46280f'), { sw: 3 });
    both((x) => b.line(`M${x(9)} 94 Q${x(12)} 122 ${x(7)} 154`, '#f2e2c4', 2.6, { op: 0.9 }));
    b.line('M90 134 Q100 139 110 134 M92 150 Q100 155 108 150', INK, 1.8, { op: 0.6 });
    b.shine(93, 108, 4.5, 20, 8, 0.35);
    const top = get('top');
    antenna(top, [[92, 52], [78, 30], [64, 22]], '#4a2e14', 2.8, 3.4, '#c89058');
    top.ell(100, 62, 17, 15, top.body('#e0b47c', '#94663a', '#4e2e12'));
    both((x) => top.eye(x(12), 60, 9, 10));
    top.line('M93 72 Q100 77 107 72', INK, 2.2);
  },
  parts: [
    // Big Ripples
    (t, get) => {
      if (t < 1) return;
      const shell = get('shell');
      const foam = shell.body('#f0fcff', '#7ad0f0', '#1e78a8');
      const r = [0, 8, 9.5, 10.5, 11.5, 13, 15][t];
      both((x) => shell.ell(x(MID.foot[0]), MID.foot[1] + 2, r, r * 0.7, foam, { sw: 2.2, stroke: '#0e4a6c' }));
      if (t >= 2) {
        const legs = get('legs');
        const pad = legs.body('#f0fcff', '#7ad0f0', '#1e78a8');
        both((x) => legs.ell(x(HIND.foot[0]), HIND.foot[1], r * 0.85, r * 0.6, pad, { sw: 2.2, stroke: '#0e4a6c' }));
      }
      const skin = get('skin');
      if (t >= 4) skin.path(BODY, skin.body('#a8e8ff', '#2a8ac8', '#0a3a68'), { sw: 3 });
      if (t >= 3) for (const y of t >= 5 ? [96, 118, 140] : [104, 128]) skin.line(`M88 ${y} Q94 ${y - 8} 100 ${y} T112 ${y}`, '#e8faff', 3.2);
      if (t >= 5) {
        const tail = get('tail');
        const water = tail.grad('linear', [[0, '#e8faff'], [0.5, '#5ac0ee'], [1, '#14699c']], 'x1="0" y1="0" x2="0" y2="1"');
        const w = t === 6 ? 72 : 46, top = t === 6 ? 92 : 112;
        both((x) => tail.path(`M${x(0)} 196 Q${x(w * 0.8)} 188 ${x(w)} ${top + 24} Q${x(w + 6)} ${top} ${x(w - 18)} ${top + 8} Q${x(w - 6)} ${top + 16} ${x(w - 14)} ${top + 24} Q${x(w * 0.45)} 164 ${x(0)} 166 Z`, water, { sw: 2.4, stroke: '#0e4a6c' }));
      }
      if (t === 6) {
        const g = get('glow');
        g.ell(100, 116, 88, 82, g.grad('radial', [[0.45, '#4ac8ff', 0.5], [1, '#4ac8ff', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
        const top = get('top');
        for (const [x, y, s] of [[34, 56, 7], [166, 56, 7], [20, 144, 5], [180, 144, 5]]) top.path(`M${x} ${y - s * 1.8} Q${x + s} ${y - s * 0.3} ${x} ${y + s} Q${x - s} ${y - s * 0.3} ${x} ${y - s * 1.8} Z`, '#bfeeff', { sw: 1.6, stroke: '#0e4a6c' });
      }
    },
    // Needle Spear
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const golden = t === 6;
      const metal = golden ? gold(top) : steel(top);
      const tip = [0, 22, 18, 12, 8, 4, 0][t], w = [0, 4.2, 4.6, 5, 5.6, 6.4, 7.4][t];
      poly(top, [[100 - w, 52], [100 - w * 0.5, tip + 14], [100, tip], [100 + w * 0.5, tip + 14], [100 + w, 52]], metal, { sw: 2.2 });
      if (t >= 3) both((x) => poly(top, [[x(w * 0.5), tip + 10], [x(w + 8), tip + 22], [x(w * 0.6), tip + 19]], metal, { sw: 1.8 }));
      if (t >= 4) {
        const arms = get('arms');
        both((x) => { for (const [dx, y] of [[24, 70], [25, 56]]) arms.line(`M${x(dx - 5)} ${y} L${x(dx + 5)} ${y - 3}`, '#e0301c', 4.4); });
        both((x) => poly(top, [[x(w * 0.6), tip + 26], [x(w + 7), tip + 37], [x(w * 0.8), tip + 34]], metal, { sw: 1.8 }));
      }
      if (t >= 5) {
        const back = get('back');
        const plate = golden ? gold(back) : steel(back);
        back.path('M100 76 Q116 80 116 96 Q110 112 100 118 Q90 112 84 96 Q84 80 100 76 Z', plate, { sw: 2.6 });
        back.line('M100 80 L100 114', INK, 2);
        poly(top, [[83, 54], [90, 44], [100, 50], [110, 44], [117, 54], [108, 52], [100, 58], [92, 52]], golden ? gold(top) : steel(top), { sw: 2 });
      }
      if (golden) for (const [x, y, r] of [[122, 14, 8], [78, 26, 5], [130, 34, 4]]) star(top, x, y, r, '#fffbe0', { sw: 1, stroke: '#c8932a' }, 4, 0.28);
    },
    // Surface Tension
    (t, get) => {
      if (t < 1) return;
      const bead = (slot, l, r) => {
        const L = get(slot);
        const fill = L.body('#ffffff', '#a8e4f4', '#3a8aa8');
        both((x) => { L.circ(x(l.knee[0]), l.knee[1], r, fill, { sw: 1.8, stroke: '#1e5a74' }); L.shine(x(l.knee[0]) - r * 0.3, l.knee[1] - r * 0.35, r * 0.3, r * 0.22, -30, 0.95); });
      };
      const r = 5 + t * 0.8;
      bead('shell', MID, r);
      bead('legs', HIND, r);
      const skin = get('skin');
      if (t >= 2) both((x) => skin.line(`M${x(9)} 94 Q${x(12)} 122 ${x(7)} 154`, t >= 5 ? '#ffffff' : '#d8eef6', 4 + t * 0.3));
      const top = get('top');
      if (t >= 3) {
        skin.path('M106 112 Q90 116 92 132 Q95 145 109 143 Q99 138 99 128 Q99 118 106 112 Z', '#fff4b8', { sw: 1.6, stroke: '#8a6a10' });
        both((x) => { top.ell(x(12), 58, 5, 6.2, '#8ae8ff', { stroke: null }); top.circ(x(13.5), 55.5, 1.8, '#fff', { stroke: null }); });
      }
      if (t >= 4) {
        const trail = get('trail');
        both((x) => {
          trail.line(`M${x(8)} 176 Q${x(20)} 196 ${x(36)} 192 Q${x(46)} 186 ${x(36)} 180`, '#e8fbff', 4, { op: 0.9 });
          trail.line(`M${x(20)} 164 Q${x(38)} 172 ${x(42)} 162`, '#bfeeff', 3, { op: 0.8 });
        });
      }
      if (t >= 5) {
        const back = get('back');
        both((x) => {
          for (const [dx, y, w, h] of [[17, 88, 6, 14], [24, 100, 4.5, 10], [15, 150, 4.5, 10]]) diamond(back, x(dx), y, w, h, '#d8f6ff', { stroke: '#2a6a94' });
        });
      }
      if (t === 6) {
        const g = get('glow');
        g.ell(100, 110, 90, 90, g.grad('radial', [[0.55, '#ffffff', 0], [0.82, '#e8fbff', 0.85], [1, '#a8d8f0', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: null });
        g.circ(100, 110, 74, 'none', { stroke: '#ffffff', sw: 2.4, op: 0.9 });
        for (const [x, y] of [[100, 16], [26, 130], [174, 130]]) diamond(top, x, y, 6, 10, '#ffffff', { stroke: '#2a6a94' });
      }
    },
  ],
};

module.exports = { waterstrider };
