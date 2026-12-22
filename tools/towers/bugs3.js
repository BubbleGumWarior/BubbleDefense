'use strict';
// The Lantern Bug. Same shape as bugs1.js: a base plus one part per upgrade path.
// Range: the lantern head. Damage: the wings. Fire: flames at the tail and around it.
const { INK, leg, antenna, star, diamond, flame, gold } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };

const WING = ['#b794e8', '#6c4aa8', '#30205c'];
// The paper lantern: centre (100, 66).
const LAMP = { x: 100, y: 66, rx: 35, ry: 31 };

const wingPath = (x, k = 1) => `M${x(3)} 104 Q${x(34 * k)} 112 ${x(32 * k)} 150 Q${x(27 * k)} 182 ${x(8)} 186 Q${x(1)} 150 ${x(3)} 104 Z`;

const lanternbug = {
  wingPivot: null,
  base(get) {
    const legs = get('legs');
    leg(legs, [[90, 106], [68, 96], [60, 80]], '#30205c', 3.4);
    leg(legs, [[90, 116], [64, 118], [56, 136]], '#30205c', 3.4);
    leg(legs, [[92, 126], [72, 142], [66, 164]], '#30205c', 3.4);

    const glow = get('glow');
    glow.circ(LAMP.x, LAMP.y, 62, glow.grad('radial', [[0, '#fff3b0', 0.9], [0.55, '#ffc24a', 0.45], [1, '#ff9a1a', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: 'none' });

    const b = get('body');
    b.ell(100, 140, 17, 36, b.body('#8a6ab8', '#4a3378', '#22164a'));
    both((x) => {
      b.path(wingPath(x), b.body(...WING), { sw: 2.8 });
      b.line(`M${x(7)} 114 Q${x(22)} 140 ${x(17)} 172`, '#e8d8ff', 1.6, { op: 0.6 });
      for (const [dx, dy, r] of [[18, 132, 4.6], [22, 152, 3.4], [13, 166, 2.8]]) b.circ(x(dx), dy, r, '#ffd45e', { sw: 1.6 });
    });
    b.ell(100, 108, 17, 16, b.body('#8a6ab8', '#4a3378', '#22164a'));
    b.shine(94, 102, 6, 4, -30, 0.4);

    antenna(b, [[72, 56], [56, 48], [50, 34]], '#30205c', 2.6, 4.2, '#ffd45e');

    // the lantern head: warm paper, ribbed, with a cap above and a collar below
    const paper = b.grad('radial', [[0, '#fffbe0'], [0.45, '#ffdd6a'], [1, '#ee8418']], 'cx="0.45" cy="0.42" r="0.68"');
    b.ell(LAMP.x, LAMP.y, LAMP.rx, LAMP.ry, paper, { sw: 3 });
    for (const k of [0.42, 0.75]) both((x) => b.line(`M${x(9 * k)} ${LAMP.y - LAMP.ry + 3} Q${x(LAMP.rx * k * 1.3)} ${LAMP.y} ${x(9 * k)} ${LAMP.y + LAMP.ry - 3}`, '#c86a10', 1.8, { op: 0.65 }));
    b.path('M85 39 L89 29 L111 29 L115 39 Q100 44 85 39 Z', '#5a3a1a', { sw: 2.4 });
    b.path('M87 93 Q100 98 113 93 L108 104 L92 104 Z', '#5a3a1a', { sw: 2.4 });
    b.line('M90 33 L110 33', '#c89a4a', 2);
    b.eye(88, 62, 8, 9.5);
    b.eye(112, 62, 8, 9.5);
    b.line('M92 79 Q100 86 108 79', '#8a3a08', 2.6);
    b.shine(79, 52, 5, 10, 30, 0.55);
  },
  parts: [
    // Range: the lantern
    (t, get) => {
      if (t < 1) return;
      const top = get('top');
      const behind = get('tail');
      const brass = gold(top);
      if (t === 6) {
        // a harvest moon behind the whole lantern
        behind.circ(100, 66, 62, behind.grad('radial', [[0.45, '#fff8d8', 1], [0.85, '#ffdc7a', 0.95], [1, '#ffb830', 0.85]]), { stroke: '#b8821a', sw: 3 });
        for (const [x, y, r] of [[58, 42, 9], [146, 52, 6], [62, 96, 5], [138, 98, 8]]) behind.circ(x, y, r, '#f0c860', { stroke: 'none', op: 0.7 });
        for (const [x, y] of [[28, 30], [172, 28], [22, 92], [178, 90], [100, 0]]) star(behind, x, y + 4, 7, '#ffffff', { sw: 1.2 }, 4, 0.3);
      }
      if (t >= 4) {
        const silver = behind.grad('linear', [[0, '#ffffff'], [0.5, '#b8c8d8'], [1, '#62788c']], 'x1="0" y1="0" x2="1" y2="1"');
        both((x) => behind.path(`M${x(34)} 30 Q${x(62)} 66 ${x(34)} 102 Q${x(46)} 66 ${x(34)} 30 Z`, silver, { sw: 2.8 }));
      }
      if (t === 5) for (const [a, b] of [[64, 82], [100, 100], [136, 118]]) top.path(`M${a - 4} 2 L${a + 4} 2 L${b + 2} 30 L${b - 2} 30 Z`, '#fff6b0', { stroke: 'none', op: 0.75 });
      // wick flame, then brass hoops, then a tiled roof
      if (t < 3) flame(top, 100, 20, t === 1 ? 0.85 : 1);
      if (t >= 2) {
        for (const y of [45, 87]) {
          const half = 27;
          top.line(`M${100 - half} ${y} Q100 ${y + (y < 66 ? -7 : 7)} ${100 + half} ${y}`, INK, 6.5);
          top.line(`M${100 - half} ${y} Q100 ${y + (y < 66 ? -7 : 7)} ${100 + half} ${y}`, '#f2c230', 3.6);
        }
      }
      if (t >= 3) {
        top.path('M68 36 Q86 32 90 20 L110 20 Q114 32 132 36 Q100 46 68 36 Z', brass, { sw: 2.6 });
        top.circ(100, 16, 6, brass, { sw: 2.2 });
        flame(top, 100, 9, 0.6);
      }
      if (t >= 5) {
        top.circ(100, 34, 10, top.grad('radial', [[0, '#ffffff'], [0.6, '#bff4ff'], [1, '#3aa0c8']]), { sw: 2.6 });
        top.shine(96, 30, 3, 2, -30, 0.95);
      }
      if (t === 6) both((x) => { top.circ(x(38), 66, 6, brass, { sw: 2.2 }); });
    },
    // Damage: the wings
    (t, get) => {
      if (t < 1) return;
      const behind = get('tail');
      const s = get('skin');
      if (t >= 3) {
        const blade = behind.grad('linear', [[0, '#fff2a0'], [1, t >= 6 ? '#ff7a1a' : '#e8a020']]);
        both((x) => behind.path(`M${x(10)} 106 Q${x(62)} 104 ${x(66)} 142 Q${x(48)} 134 ${x(44)} 156 Q${x(30)} 142 ${x(14)} 150 Z`, blade, { sw: 2.8 }));
      }
      const eye = t >= 4 ? '#ffffff' : '#ff8a2a';
      both((x) => { s.circ(x(18), 132, 7.5, eye, { sw: 2 }); s.circ(x(18), 132, 3.4, t >= 4 ? '#ffb81c' : '#fff2a0', { stroke: 'none' }); });
      if (t >= 2) both((x) => diamond(s, x(16), 111, 6, 10, '#d8fbff', { stroke: '#2a90b0', sw: 2 }));
      if (t >= 4) both((x) => { for (const [dx, dy] of [[31, 128], [32, 150], [24, 172]]) s.path(`M${x(dx - 3)} ${dy - 7} L${x(dx + 14)} ${dy} L${x(dx - 3)} ${dy + 6} Z`, '#fff6b0', { sw: 1.8 }); });
      if (t === 5) star(s, 100, 138, 22, '#ffd23f', { stroke: '#a85a08' }, 10, 0.5);
      if (t === 6) {
        star(s, 100, 138, 40, '#ffb81c', { stroke: '#a85a08', sw: 2 }, 12, 0.5);
        star(s, 100, 138, 25, '#fff6b0', { stroke: 'none' }, 8, 0.45, 0.3);
        s.circ(100, 138, 9, '#ffffff', { stroke: '#a85a08', sw: 1.6 });
      }
    },
    // Fire: flames at the tail and around the bug
    (t, get) => {
      if (t < 1) return;
      const f = get('back');
      const hot = t >= 6 ? ['#ff3a10', '#ffe23f'] : ['#ff6a1a', '#ffd23f'];
      const at = (x, y, s, turn) => flame(f, x, y, s, turn, ...hot);
      if (t >= 2) both((x) => { f.line(`M${x(20)} 180 L${x(-6)} 192`, INK, 7); f.line(`M${x(20)} 180 L${x(-6)} 192`, '#a8703a', 3.6); });
      at(100, 184, t >= 4 ? 1.5 : 1.1, 180);
      if (t >= 2) both((x, s) => at(x(17), 180, 0.9, -s * 150));
      if (t === 3 || t === 4) for (const [x, y] of [[44, 120], [156, 112], [52, 172], [150, 166]]) {
        f.circ(x, y, 8, '#e4ff6a', { stroke: 'none', op: 0.35 });
        f.circ(x, y, 3.6, '#f4ffc0', { stroke: '#6a8a10', sw: 1.4 });
      }
      if (t >= 4) both((x, s) => at(x(36), 160, 1.05, -s * 125));
      if (t >= 5) for (let i = 0; i < 10; i++) {
        const a = (i / 10) * Math.PI * 2 + Math.PI / 10;
        const x = 100 + Math.sin(a) * 76, y = 112 - Math.cos(a) * 74;
        if (y > 50) at(Math.round(x), Math.round(y), 0.85, 0);
      }
      if (t === 6) {
        both((x, s) => { at(x(52), 134, 1.6, -s * 40); at(x(62), 96, 1.3, -s * 70); });
        at(100, 190, 1.7, 180);
      }
    },
  ],
};

module.exports = { lanternbug };
