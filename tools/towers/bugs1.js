'use strict';
// Each bug is a base body plus three parts, one per upgrade path. A part draws its own region of the
// bug for every tier 0..6, so any mix of paths can be read straight off the tower.
const { INK, leg, antenna, wing, mx, poly, star, diamond, flame, note, coin, gold, steel } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };
const gem = (L, x, y, r, c, edge) => L.circ(x, y, r, c, { stroke: edge, sw: 1.8 }).shine(x - r * 0.3, y - r * 0.35, r * 0.28, r * 0.2, -30, 0.9);

// ---------------------------------------------------------------- BEE
// Rapid Stings: neck scarf and racing stripes. Piercing: the stinger. Homing: goggles and antennae.
const bee = {
  wingPivot: [100, 78],
  base(get) {
    const legs = get('legs');
    leg(legs, [[85, 80], [68, 72], [60, 86]], '#5a3a14', 3.2);
    leg(legs, [[84, 90], [64, 94], [58, 112]], '#5a3a14', 3.2);
    leg(legs, [[86, 102], [72, 116], [70, 136]], '#5a3a14', 3.2);

    const b = get('body');
    const clip = b.clip('M79 126 a21 33 0 1 0 42 0 a21 33 0 1 0 -42 0');
    b.ell(100, 126, 21, 33, b.body('#ffe98a', '#f6c32a', '#c58a10'));
    let s = `<g clip-path="${clip}">`;
    for (const [y, h] of [[110, 8], [127, 9], [145, 9]]) s += `<rect x="60" y="${y}" width="80" height="${h}" fill="#3d2610"/>`;
    b.add(s + '</g>');
    b.shine(90, 112, 6, 14, -15, 0.45);
    b.ell(100, 80, 23, 20, b.body('#fff0a0', '#f2bf25', '#b98010'));
    b.line('M82 74 Q100 66 118 74', '#8a5a10', 1.6, { op: 0.5 });
    b.line('M80 84 Q100 92 120 84', '#8a5a10', 1.6, { op: 0.5 });
    b.shine(90, 72, 8, 5, -20, 0.45);
    b.ell(100, 54, 18, 16, b.body('#7a5426', '#4a2e12', '#2a1808'));
    b.eye(90, 52, 8, 9);
    b.eye(110, 52, 8, 9);
    b.line('M95 64 Q100 68 105 64', '#f6c32a', 1.6, { op: 0.8 });

    const w = get('wings');
    wing(w, 88, 76, 44, 64, 31, { tint: '#d6f1f4' });
    wing(w, 112, 76, 156, 64, 31, { tint: '#d6f1f4' });
  },
  parts: [
    // Rapid Stings
    (t, get) => {
      if (t < 1) return;
      const s = get('skin');
      const stripe = (x, y0, y1, c, w = 5) => { s.line(`M${x} ${y0} L${x} ${y1}`, INK, w + 2.6); s.line(`M${x} ${y0} L${x} ${y1}`, c, w); };
      if (t === 1) stripe(100, 106, 154, '#ff7a1a', 6);
      else if (t < 4) { stripe(92, 108, 153, '#ff7a1a', 5.5); stripe(108, 108, 153, '#ff7a1a', 5.5); }
      else if (t === 4) { stripe(100, 104, 156, '#ff7a1a', 5); stripe(89, 110, 150, '#ff7a1a', 5); stripe(111, 110, 150, '#ff7a1a', 5); }
      else {
        const n = t === 5 ? [[89, 140, 1], [111, 140, 1], [100, 148, 1.15]] : [[78, 134, 1.05], [122, 134, 1.05], [88, 146, 1.25], [112, 146, 1.25], [100, 152, 1.45]];
        for (const [x, y, k] of n) flame(s, x, y - 12, k, 180, t === 6 ? '#ff3a1a' : '#ff6a1a');
      }
      if (t >= 3) {
        const top = get('top');
        const c = t < 5 ? '#e0362c' : t === 5 ? '#f2a81c' : '#26141c';
        // neckerchief with tails flying off both sides
        both((x) => top.path(`M${x(20)} 70 Q${x(42)} 66 ${x(52)} 80 Q${x(38)} 76 ${x(34)} 84 Q${x(30)} 74 ${x(19)} 76 Z`, c, { sw: 2.2 }));
        top.path('M77 66 Q100 76 123 66 L121 74 Q100 86 79 74 Z', c, { sw: 2.4 });
        if (t === 5) both((x) => top.circ(x(9), 75, 2.6, '#fff6c0', { stroke: 'none' }));
        if (t === 6) { both((x) => star(top, x(12), 75, 5.5, '#ffd23f', { sw: 1.2 })); star(top, 100, 79, 7, '#ff3a1a'); }
      }
    },
    // Piercing Stings
    (t, get) => {
      const b = get('tail');
      if (t === 0) { b.path('M95 154 L100 172 L105 154 Z', '#4a2a10', { sw: 2 }); return; }
      const metal = steel(b);
      const spear = (half, tipY, fill) => b.path(`M${100 - half * 1.45} 150 L100 ${tipY} L${100 + half * 1.45} 150 Z`, fill, { sw: 2.6 });
      const barbs = (y, reach, fill) => both((x) => poly(b, [[x(3), y - 9], [x(reach), y - 8], [x(3), y + 5]], fill, { sw: 1.8 }));
      if (t === 1) spear(6, 189, metal);
      if (t === 2) { spear(6, 193, metal); barbs(174, 19, metal); }
      if (t === 3) { spear(7, 200, metal); b.path('M86 157 L114 157 L111 168 L89 168 Z', gold(b), { sw: 2.2 }); }
      if (t === 4) {
        const blue = b.grad('linear', [[0, '#e6f8ff'], [0.5, '#5ab4ff'], [1, '#1c5aa8']], 'x1="0" y1="0" x2="1" y2="0"');
        spear(9, 200, blue); barbs(179, 23, blue);
        b.path('M89 156 L111 156 L109 166 L91 166 Z', gold(b), { sw: 2 });
      }
      if (t === 5) {
        const red = b.grad('linear', [[0, '#ffd0c0'], [0.5, '#ee4030'], [1, '#8a1408']], 'x1="0" y1="0" x2="1" y2="0"');
        both((x) => b.path(`M${x(8)} 154 Q${x(30)} 166 ${x(23)} 194 Q${x(16)} 174 ${x(3)} 166 Z`, red, { sw: 2 }));
        spear(8, 199, red);
        b.path('M89 156 L111 156 L109 166 L91 166 Z', gold(b), { sw: 2 });
      }
      if (t === 6) {
        const g = gold(b);
        b.circ(100, 178, 24, b.grad('radial', [[0, '#fff6b0', 0.9], [1, '#ffd23f', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: 'none' });
        b.path('M95 150 L105 150 L105 176 L95 176 Z', g, { sw: 2.2 });
        poly(b, [[100, 200], [72, 170], [91, 174], [88, 158], [100, 168], [112, 158], [109, 174], [128, 170]], g, { sw: 2.4 });
        b.line('M100 172 L100 192', '#fffbe0', 2.4);
      }
    },
    // Homing and Range
    (t, get) => {
      const b = get('top');
      const tips = (r, c, pts = [[94, 42], [90, 28], [85, 20]]) => antenna(b, pts, '#3a2410', 2.4, r, c);
      if (t === 0) tips(3.2, '#3a2410');
      if (t === 1) tips(6, '#ffd23f');
      if (t === 2) tips(6, '#ffd23f');
      if (t >= 3 && t < 6) tips(6.5, t >= 4 ? '#7ae8ff' : '#ffd23f', [[94, 42], [80, 24], [66, 14], [54, 20]]);
      if (t === 6) {
        tips(7, '#ff5a3a', [[94, 42], [80, 22], [62, 10], [46, 16]]);
        both((x) => {
          b.circ(x(54), 16, 12, 'none', { stroke: '#ffb03a', sw: 2.4, op: 0.9 });
          b.circ(x(54), 16, 17, 'none', { stroke: '#ffd23f', sw: 1.6, op: 0.7 });
          // hawk feathers sweeping back from the head
          b.path(`M${x(16)} 52 Q${x(40)} 44 ${x(50)} 60 Q${x(36)} 56 ${x(34)} 66 Q${x(28)} 58 ${x(16)} 62 Z`, '#8a4a1c', { sw: 2 });
          b.line(`M${x(20)} 56 Q${x(34)} 52 ${x(44)} 59`, '#e8c08a', 1.4);
        });
      }
      if (t >= 2) {
        const rim = t >= 5 ? '#f2c230' : '#c8932a';
        const lens = t === 4 ? '#ff6a5a' : t >= 5 ? '#ffb000' : '#9fe0f0';
        b.line('M78 52 L122 52', rim, 3);
        for (const x of [89, 111]) {
          b.circ(x, 52, 11.5, lens, { stroke: rim, sw: 3.8, op: t >= 4 ? 0.82 : 0.55 });
          b.shine(x - 4, 47, 3.5, 2.2, -30, 0.9);
          if (t === 4) b.line(`M${x - 8} 52 L${x + 8} 52 M${x} 44 L${x} 60`, '#5a0a04', 1.6);
          if (t >= 5) b.ell(x, 52, 2.4, 8, '#2a1000', { stroke: 'none' });
        }
        if (t >= 5) both((x) => b.path(`M${x(2)} 44 Q${x(14)} 32 ${x(30)} 38 Q${x(16)} 40 ${x(9)} 47 Z`, '#8a4a1c', { sw: 1.8 }));
      }
    },
  ],
};

// ---------------------------------------------------------------- BOMBARDIER BEETLE
// Bigger Blast: the tail bulb. Cluster Bombs: pods on the wing cases. Rapid Mortar: the barrels.
const beetle = {
  base(get) {
    const legs = get('legs');
    leg(legs, [[78, 84], [58, 78], [50, 92]], '#3a2410', 4);
    leg(legs, [[74, 104], [52, 104], [46, 122]], '#3a2410', 4);
    leg(legs, [[78, 126], [58, 134], [56, 152]], '#3a2410', 4);

    const b = get('body');
    b.ell(100, 120, 41, 51, b.body('#4f9aa6', '#1f4f5a', '#0e2a33'));
    b.line('M100 72 L100 170', INK, 2.6);
    b.line('M76 92 Q70 120 80 156', '#7fd0da', 2.2, { op: 0.45 });
    b.line('M124 92 Q130 120 120 156', '#0b2229', 2.2, { op: 0.4 });
    b.shine(84, 100, 9, 20, -12, 0.35);
    b.ell(100, 76, 33, 20, b.body('#ffc06a', '#f08a24', '#a8480f'));
    b.ell(100, 52, 15, 13, b.body('#ffc06a', '#f08a24', '#a8480f'));
    b.eye(89, 50, 6.5, 7.5);
    b.eye(111, 50, 6.5, 7.5);
    b.line('M91 42 L84 33', INK, 2.6);
    b.line('M109 42 L116 33', INK, 2.6);
  },
  parts: [
    // Bigger Blast
    (t, get) => {
      const b = get('top');
      const R = [17, 21, 23, 27, 28, 32, 34][t];
      const y = 162;
      const orange = b.body('#ffc06a', '#f08a24', '#a8480f');
      const hot = b.grad('radial', [[0, '#fff2b0'], [0.55, '#ff6a1a'], [1, '#b01c04']], 'cx="0.4" cy="0.35" r="0.8"');
      if (t === 6) star(b, 100, y, 45, '#ff6a1a', { sw: 2, stroke: '#8a2a08' }, 11, 0.72);
      b.circ(100, y, R, t >= 2 ? hot : orange);
      if (t === 1) b.line(`M${100 - R + 2} ${y + 6} Q100 ${y + 17} ${100 + R - 2} ${y + 6}`, '#c8200a', 7);
      if (t === 3) for (const dx of [-12, 2, 16]) b.line(`M${100 + dx - 8} ${y + 19} L${100 + dx + 4} ${y + 1}`, '#2a1a0c', 6);
      if (t === 4) {
        b.line(`M${100 - R} ${y + 2} Q100 ${y + 14} ${100 + R} ${y + 2}`, INK, 10);
        b.line(`M${100 - R} ${y + 2} Q100 ${y + 14} ${100 + R} ${y + 2}`, '#c4ced6', 6.5);
        for (const [dx, dy] of [[-18, 6], [0, 9], [18, 6]]) b.circ(100 + dx, y + dy, 2.6, '#fff', { sw: 1.2 });
      }
      if (t === 5) {
        b.line('M78 170 L90 162 L86 150 M100 193 L98 178 L110 172 M122 166 L112 158 L118 148', '#fff2a0', 3.4);
      }
      if (t === 6) {
        b.circ(100, y, 25, '#3a2018', { sw: 2.6 });
        b.circ(100, y, 17, hot);
        for (const [dx, dy, k] of [[-12, 8, 1], [12, 8, 1], [0, 12, 1.3]]) flame(b, 100 + dx, y + dy, k, 180);
      } else b.shine(100 - R * 0.35, y - R * 0.3, R * 0.3, R * 0.2, -25, 0.55);
    },
    // Cluster Bombs
    (t, get) => {
      if (t < 1) return;
      const b = get('skin');
      const pod = (x, y, r) => {
        gem(b, x, y, r, '#cfd9dc', INK);
        const holes = t === 1 ? [[0, 0]] : t < 4 ? [[-0.42, -0.25], [0.42, -0.25], [0, 0.42]] : [[-0.42, -0.4], [0.42, -0.4], [0, 0], [-0.42, 0.42], [0.42, 0.42]];
        for (const [dx, dy] of holes) b.circ(x + dx * r, y + dy * r, t === 1 ? r * 0.42 : r * 0.22, t >= 3 ? '#4ad8ff' : '#2a0f06', { stroke: INK, sw: 1 });
      };
      if (t <= 3) both((x) => pod(x(30), 112, t === 1 ? 10 : 12));
      else if (t === 4) both((x) => { pod(x(31), 102, 11); pod(x(33), 128, 11); });
      else if (t === 5) both((x) => { pod(x(29), 96, 10); pod(x(36), 118, 11); pod(x(30), 141, 10); });
      else {
        both((x, s) => {
          poly(b, [[x(18), 88], [x(48), 92], [x(54), 140], [x(22), 152]], '#8a5a10', { sw: 2.4 });
          for (const [dx, dy] of [[28, 100], [43, 108], [29, 118], [44, 126], [30, 136]]) {
            star(b, 100 + s * dx, dy, 9.5, '#ffd23f', { sw: 1.8 }, 6, 0.86);
            b.circ(100 + s * dx, dy, 4, '#4ad8ff', { sw: 1.4 });
          }
        });
      }
    },
    // Rapid Mortar
    (t, get) => {
      const b = get('top');
      const metal = b.grad('linear', [[0, '#a8480f'], [0.35, '#ffb255'], [0.7, '#f08a24'], [1, '#8f3a0a']], 'x1="0" y1="0" x2="1" y2="0"');
      const barrel = (x, w, y1, y0 = 140) => {
        b.add(`<rect x="${x - w / 2}" y="${y1}" width="${w}" height="${y0 - y1}" rx="${w / 2.4}" fill="${metal}" stroke="${INK}" stroke-width="2.5"/>`);
        b.ell(x, y1 + 1, w * 0.62, w * 0.42, t >= 5 ? '#ff3a1a' : '#8f3a0a');
        b.ell(x, y1 + 1, w * 0.32, w * 0.2, t >= 5 ? '#ffe08a' : '#2a0f06', { sw: 1.2 });
      };
      if (t === 0) barrel(100, 17, 86);
      if (t === 1) { barrel(100, 17, 82); b.line('M92 98 L108 98', '#fff', 5); }
      if (t === 2 || t === 3) { barrel(90, 14, 84); barrel(110, 14, 84); }
      if (t === 4 || t === 5) { barrel(84, 13, 90); barrel(116, 13, 90); barrel(100, 14, 76); }
      if (t >= 3 && t < 6) {
        // auto-loader: an ammo belt strapped across the barrels
        b.add(`<rect x="72" y="112" width="56" height="18" rx="5" fill="${steel(b)}" stroke="${INK}" stroke-width="2.5"/>`);
        for (let x = 80; x <= 120; x += 10) b.ell(x, 121, 3.4, 7, '#ffd23f', { sw: 1.4 });
      }
      if (t === 6) {
        b.circ(100, 108, 27, steel(b));
        for (let i = 0; i < 6; i++) {
          const x = 100 + Math.cos(i * 1.047 - 1.571) * 16, y = 92 + Math.sin(i * 1.047 - 1.571) * 16;
          b.circ(x, y, 9.5, metal);
          b.circ(x, y, 5, '#2a0f06', { stroke: '#ffb255', sw: 1.6 });
        }
        b.circ(100, 92, 5, '#f2c230');
      }
    },
  ],
};

// ---------------------------------------------------------------- SPITTLEBUG
// Slippery: the nymph's headgear. Corrosive: acid on the mound. Flood: water around the mound.
const FOAM = { stroke: '#8fa6b2', sw: 1.8 };
const spittlebug = {
  base(get) {
    const b = get('body');
    const foam = b.grad('radial', [[0, '#ffffff'], [0.6, '#eaf2f6'], [1, '#a9bcc6']], 'cx="0.38" cy="0.32" r="0.85"');
    const head = b.body('#c8ee78', '#7cc243', '#3f7a22');
    b.ell(100, 42, 21, 18, head);
    b.eye(89, 38, 9, 10.5);
    b.eye(111, 38, 9, 10.5);
    b.line('M95 52 Q100 56 105 52', '#2f6a1c', 1.8);
    const ring = [];
    for (let i = 0; i < 10; i++) { const a = (i / 10) * Math.PI * 2 + 0.3; ring.push([100 + Math.cos(a) * 44, 114 + Math.sin(a) * 41, 21 + (i % 3) * 3]); }
    for (let i = 0; i < 14; i++) { const a = (i / 14) * Math.PI * 2 + 0.1; ring.push([100 + Math.cos(a) * 57, 114 + Math.sin(a) * 53, 11 + (i % 4) * 2]); }
    ring.sort((p, q) => p[1] - q[1]);
    const puff = (x, y, r) => { b.circ(x, y, r, foam, FOAM); b.circ(x - r * 0.35, y - r * 0.38, r * 0.22, '#fff', { stroke: 'none', op: 0.85 }); };
    for (const [x, y, r] of ring) if (!(y < 80 && Math.abs(x - 100) < 28)) puff(x, y, r);
    b.circ(100, 116, 42, foam, FOAM);
    for (const [x, y, r] of [[84, 84, 14], [116, 84, 14], [100, 88, 12]]) puff(x, y, r);
    b.circ(88, 106, 7, '#fff', { stroke: 'none', op: 0.8 });
  },
  parts: [
    // Slippery Foam
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const ice = b.grad('linear', [[0, '#f0ffff'], [1, '#4ac8e0']], 'x1="0" y1="0" x2="0" y2="1"');
      if (t === 1) b.path('M100 9 Q112 25 107 30 Q100 35 93 30 Q88 25 100 9 Z', ice, { sw: 2.2 }).shine(96, 25, 2.4, 4, 20, 0.9);
      if (t >= 2) {
        // goggles, then cap, then crown
        if (t === 2) {
          b.line('M76 38 Q100 28 124 38', '#1c7a90', 4);
          for (const x of [89, 111]) b.circ(x, 38, 11.5, '#8ff0ff', { stroke: '#1c7a90', sw: 3.6, op: 0.6 });
        }
        if (t === 3 || t === 4) b.path('M76 30 Q78 4 100 4 Q122 4 124 30 Q100 20 76 30 Z', ice, { sw: 2.4 });
        if (t === 4) { for (const x of [86, 100, 114]) diamond(b, x, 14, 4, 7, '#ffffff', { stroke: '#2a90b0' }); b.circ(100, 2, 6.5, '#fff'); }
        if (t >= 5 && t < 6) {
          poly(b, [[74, 30], [68, 4], [86, 16], [100, -2], [114, 16], [132, 4], [126, 30], [100, 22]], ice, { sw: 2.4 });
          for (const x of [84, 100, 116]) gem(b, x, 20, 3.6, '#ffffff', '#2a90b0');
        }
        if (t === 6) {
          poly(b, [[77, 28], [100, -4], [123, 28], [100, 20]], '#ff4a9a', { sw: 2.4 });
          b.line('M87 18 L112 21 M93 8 L106 11', '#ffe23f', 4.2);
          star(b, 100, 0, 8, '#ffe23f');
          for (const [x, y, c] of [[58, 20, '#4ad8ff'], [142, 18, '#ffe23f'], [62, 46, '#ff4a9a'], [140, 46, '#7ae84a'], [72, 8, '#7ae84a'], [130, 2, '#4ad8ff']]) diamond(b, x, y, 3.6, 5.5, c, { sw: 1.2 });
        }
      }
    },
    // Corrosive Foam
    (t, get) => {
      if (t < 1) return;
      const b = get('skin');
      const acid = b.grad('radial', [[0, '#faffd0'], [0.55, '#c8ee3a'], [1, '#7a9a10']], 'cx="0.38" cy="0.32" r="0.85"');
      const blob = (x, y, r) => { b.circ(x, y, r, acid, { stroke: '#5a7a08', sw: 2 }); b.circ(x - r * 0.35, y - r * 0.38, r * 0.22, '#fff', { stroke: 'none', op: 0.9 }); };
      if (t >= 3) b.circ(100, 116, t >= 4 ? 34 : 30, acid, { stroke: '#5a7a08', sw: 2.4, op: 0.95 });
      if (t === 1) for (const [x, y, r] of [[88, 122, 9], [114, 108, 8], [106, 138, 7]]) blob(x, y, r);
      if (t === 2) for (const [x, y, r] of [[82, 108, 9], [116, 104, 10], [90, 134, 11], [118, 132, 8], [102, 118, 7], [72, 126, 6]]) blob(x, y, r);
      if (t === 3) for (const [x, y, r] of [[88, 108, 7], [114, 122, 9], [94, 132, 6]]) blob(x, y, r);
      if (t === 4) {
        for (const [x, y, r] of [[86, 104, 8], [116, 118, 10], [92, 134, 7]]) blob(x, y, r);
        for (const [x, y] of [[74, 126], [126, 96], [112, 144], [100, 100]]) b.line(`M${x} ${y} l-5 -8 M${x} ${y} l5 -8 M${x} ${y} l0 -11`, '#3f5a04', 2.6);
      }
      if (t === 5) {
        b.circ(100, 116, 24, '#3f5a04', { sw: 2.4 });
        for (const x of [90, 110]) b.circ(x, 110, 6.5, '#e6ff5a', { stroke: 'none' });
        b.line('M86 128 L92 122 L98 128 L104 122 L110 128 L116 122', '#e6ff5a', 3.4);
      }
      if (t === 6) {
        both((x) => b.circ(x(18), 112, 17, '#5a6a50', { stroke: '#2a3420', sw: 2 }));
        b.circ(100, 104, 24, '#6a7a5c', { stroke: '#2a3420', sw: 2 });
        b.shine(92, 94, 9, 5, -20, 0.35);
        for (const [x, y] of [[78, 134], [92, 144], [108, 138], [122, 134], [100, 160]]) b.path(`M${x} ${y - 8} Q${x + 7} ${y + 2} ${x} ${y + 7} Q${x - 7} ${y + 2} ${x} ${y - 8} Z`, '#c8ff2a', { sw: 1.6 });
        poly(b, [[104, 94], [92, 114], [101, 113], [94, 130], [113, 107], [103, 108]], '#f4ff5a', { sw: 1.8 });
      }
    },
    // Flood Puddles
    (t, get) => {
      if (t < 1) return;
      const b = get('water');
      const water = '#4ac0e8', edge = '#1c6a90';
      const pool = (x, y, rx, ry) => { b.ell(x, y, rx, ry, water, { stroke: edge, sw: 2.2 }); b.shine(x - rx * 0.3, y - ry * 0.35, rx * 0.35, ry * 0.2, 0, 0.7); };
      const lily = (x, y, rot) => { b.ell(x, y, 12, 8, '#6bb04a', { rot, sw: 2 }); b.line(`M${x - 8} ${y} L${x + 8} ${y}`, '#3f7a22', 1.4); };
      const drop = (x, y) => b.path(`M${x} ${y - 9} Q${x + 8} ${y + 3} ${x} ${y + 7} Q${x - 8} ${y + 3} ${x} ${y - 9} Z`, water, { sw: 1.8, stroke: edge });
      if (t === 1) both((x) => pool(x(74), 150, 15, 11));
      if (t === 2) b.ell(100, 120, 84, 72, 'none', { stroke: water, sw: 9 });
      if (t === 3) { b.ell(100, 120, 84, 72, 'none', { stroke: water, sw: 10 }); pool(100, 188, 24, 11); both((x) => pool(x(78), 82, 12, 9)); }
      if (t === 4) { b.ell(100, 120, 85, 73, 'none', { stroke: water, sw: 12 }); for (const [x, y] of [[20, 70], [180, 70], [10, 140], [190, 140], [46, 188], [154, 188]]) drop(x, y); }
      if (t >= 5) {
        b.ell(100, 118, 88, 78, water, { stroke: edge, sw: 3 });
        for (const k of [0.84, 0.95]) b.ell(100, 118, 88 * k, 78 * k, 'none', { stroke: '#e0f8ff', sw: 2.4, op: 0.9 });
        if (t === 5) both((x) => lily(x(72), 164, 20));
      }
      if (t === 6) {
        both((x, s) => {
          b.path(`M${x(70)} 60 Q${x(104)} 56 ${x(96)} 96 Q${x(92)} 76 ${x(74)} 84 Z`, water, { sw: 2.4, stroke: edge });
          b.line(`M${x(76)} 66 Q${x(94)} 66 ${x(93)} 82`, '#fff', 3);
          lily(x(76), 160, 30 * s);
          lily(x(48), 186, -20 * s);
        });
        lily(100, 192, 0);
        star(b, 26, 150, 8, '#ff8ac8'); star(b, 174, 150, 8, '#ff8ac8');
      }
    },
  ],
};

// ---------------------------------------------------------------- DRAGONFLY
// Deep Chill: frost on the head. Gale: the wings. Whirlwind: the tail.
const dragonfly = {
  wingPivot: [100, 74],
  base(get) {
    const legs = get('legs');
    leg(legs, [[93, 62], [82, 52], [76, 58]], '#1a4a48', 2.6);
    leg(legs, [[92, 70], [80, 66], [74, 74]], '#1a4a48', 2.6);
    leg(legs, [[93, 78], [82, 80], [78, 90]], '#1a4a48', 2.6);
    const cols = ['#9ff0d8', '#1fb89a', '#0a6a68'];
    const b = get('body');
    b.path('M94 84 Q92 130 96 176 L104 176 Q108 130 106 84 Z', b.grad('linear', [[0, cols[0]], [0.5, cols[1]], [1, cols[2]]], 'x1="0" y1="0" x2="1" y2="0"'));
    for (let y = 96; y < 172; y += 11) b.line(`M${95.4 - (y - 90) * 0.02} ${y} L${104.6 + (y - 90) * 0.02} ${y}`, '#0a4a48', 1.5, { op: 0.7 });
    for (let y = 102; y < 170; y += 22) b.ell(100, y, 2.6, 2.6, '#ffd45e', { stroke: 'none', op: 0.95 });
    b.ell(100, 68, 15, 18, b.body(cols[0], cols[1], cols[2]));
    b.line('M90 60 L96 76 M110 60 L104 76', '#ffd45e', 2.2, { op: 0.9 });
    b.shine(94, 60, 4, 9, -10, 0.5);
    b.ell(100, 40, 14, 12, b.body(cols[0], cols[1], cols[2]));
    const eg = b.grad('radial', [[0, '#baf7ea'], [0.6, '#1fb89a'], [1, '#0b6a62']], 'cx="0.35" cy="0.3" r="0.9"');
    both((x) => {
      b.ell(x(12), 36, 12, 13, eg, { sw: 2.2 });
      b.ell(x(12), 35, 6, 7, '#12302c', { stroke: 'none' });
    });
    b.circ(85.5, 31.5, 2.6, '#fff', { stroke: 'none' });
    b.circ(109.5, 31.5, 2.6, '#fff', { stroke: 'none' });
  },
  parts: [
    // Deep Chill
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const ice = b.grad('linear', [[0, '#ffffff'], [1, '#6cc8ee']], 'x1="0" y1="0" x2="0" y2="1"');
      const shard = (x, y, tx, ty, w) => {
        const dx = tx - x, dy = ty - y, l = Math.hypot(dx, dy), nx = (-dy / l) * w, ny = (dx / l) * w;
        poly(b, [[x + nx, y + ny], [tx, ty], [x - nx, y - ny]], ice, { stroke: '#2a7a98', sw: 1.8 });
      };
      if (t === 1) shard(100, 30, 100, 8, 6);
      if (t === 2) both((x) => { b.ell(x(12), 36, 12, 13, '#d8f6ff', { stroke: '#2a90c0', sw: 3, op: 0.72 }); b.shine(x(16), 31, 3, 5, 30, 0.95); });
      if (t >= 3) {
        both((x) => b.ell(x(12), 36, 12, 13, '#d8f6ff', { stroke: '#2a90c0', sw: 3, op: 0.72 }));
        shard(100, 30, 100, 2, 6);
        both((x) => shard(x(14), 27, x(32), 6, 5));
      }
      if (t >= 4) both((x) => { shard(x(22), 34, x(48), 24, 5); shard(x(12), 66, x(30), 104, 7); });
      if (t >= 5) {
        both((x) => { shard(x(10), 62, x(40), 50, 7); shard(x(10), 72, x(38), 80, 6); });
        b.path('M86 58 L100 50 L114 58 L108 72 L100 78 L92 72 Z', ice, { stroke: '#2a7a98', sw: 2.2 });
      }
      if (t === 6) {
        for (let i = -4; i <= 4; i++) { const a = i * 0.34; shard(100 + Math.sin(a) * 34, 40 - Math.cos(a) * 34, 100 + Math.sin(a) * (i % 2 ? 50 : 58), 40 - Math.cos(a) * (i % 2 ? 50 : 58), 5); }
        star(b, 100, 64, 12, '#ffffff', { stroke: '#2a7a98' }, 6, 0.4);
        both((x) => b.ell(x(12), 36, 6, 7, '#7af0ff', { stroke: 'none' }));
      }
    },
    // Gale
    (t, get) => {
      const w = get('wings');
      const storm = t === 6;
      const tint = storm ? '#8a96b8' : t >= 4 ? '#c8ffd8' : '#bff3e6';
      const edge = storm ? '#3a4468' : '#e8fffa';
      const vein = storm ? '#2a3458' : '#1f9a86';
      const big = [1, 1, 1.14, 1.14, 1.14, 1.22, 1.24][t];
      const fw = [[96, 68, 96 - 74 * big, 50 - 4 * big, 18 * big], [96, 80, 96 - 76 * big, 92 + 6 * big, 16 * big]];
      if (t >= 4) fw.push([96, 90, 42, 132, 13]);
      for (const [bx, by, tx, ty, ww] of fw) {
        const o = { tint, edge, vein, fill: storm ? '#9aa6c8' : undefined };
        wing(w, bx, by, tx, ty, ww, o);
        wing(w, mx(bx), by, mx(tx), ty, ww, o);
        both((x, s) => w.circ(x(100 - tx - 8), ty, t >= 1 ? 4.2 : 2.4, t >= 1 ? '#ffd45e' : '#2a4a48', { stroke: 'none' }));
      }
      if (t === 2) {
        const band = get('wingskin');
        both((x) => { band.line(`M${x(46)} 46 L${x(54)} 66`, '#ffd45e', 6); band.line(`M${x(46)} 90 L${x(44)} 106`, '#ffd45e', 6); });
      }
      if (t >= 3) {
        const top = get('wingskin');
        both((x) => {
          for (const [a, b2, c] of [[76, 36, 62], [80, 108, 118]]) top.line(`M${x(a)} ${b2} Q${x(a + 14)} ${b2 + 14} ${x(c > 100 ? 66 : 80)} ${c > 100 ? 124 : b2 + 26}`, '#ffffff', t >= 5 ? 5 : 3.6, { op: 0.95 });
          if (t >= 5) top.line(`M${x(92)} 56 Q${x(104)} 82 ${x(92)} 108`, '#8af0ff', 4);
        });
      }
      if (storm) both((x) => poly(get('wingskin'), [[x(58), 50], [x(40), 72], [x(52), 70], [x(44), 92], [x(70), 64], [x(56), 66]], '#ffe23f', { sw: 1.6 }));
    },
    // Whirlwind Pulse
    (t, get) => {
      if (t < 1) return;
      const b = get('skin');
      const ring = (y, rx, c = '#ffffff') => { b.ell(100, y, rx, 5, 'none', { stroke: INK, sw: 6.4 }); b.ell(100, y, rx, 5, 'none', { stroke: c, sw: 3.6 }); };
      if (t === 1) ring(146, 11);
      if (t === 2) { ring(128, 11); ring(158, 11); }
      if (t === 3) { ring(118, 12); ring(140, 12); ring(162, 12); both((x) => poly(b, [[x(3), 172], [x(22), 194], [x(2), 186]], '#8affe8', { sw: 2 })); }
      if (t >= 4) {
        const c = t === 4 ? '#ffffff' : '#8affe8';
        const spiral = 'M100 108 Q126 116 100 126 Q74 134 100 144 Q128 154 100 164 Q80 172 100 180';
        b.line(spiral, INK, 8); b.line(spiral, c, 5);
        both((x) => poly(b, [[x(3), 170], [x(26), 196], [x(2), 188]], c, { sw: 2 }));
      }
      if (t === 5) for (const dx of [-30, -15, 15, 30]) b.path(`M100 176 Q${100 + dx * 0.4} 184 ${100 + dx} ${198 - Math.abs(dx) * 0.25} Q${100 + dx * 0.9} 184 100 176 Z`, '#bffff0', { sw: 2 });
      if (t === 6) {
        const sp = [];
        for (let i = 0; i < 46; i++) { const a = i * 0.42, r = 2 + i * 0.68; sp.push(`${(100 + Math.cos(a) * r).toFixed(1)} ${(166 + Math.sin(a) * r * 0.9).toFixed(1)}`); }
        b.circ(100, 166, 32, '#1fb89a', { stroke: 'none', op: 0.45 });
        b.line('M' + sp.join(' L'), INK, 7);
        b.line('M' + sp.join(' L'), '#e8fffa', 4);
      }
    },
  ],
};

// ---------------------------------------------------------------- MOSQUITO
// Eagle Eye: the scope. Heavy: the needle. Marksman: the quiver on its back.
const mosquito = {
  wingPivot: [100, 86],
  base(get) {
    const legs = get('legs');
    const lc = '#4a3a2a';
    leg(legs, [[92, 84], [66, 70], [46, 82], [40, 100]], lc, 2.2);
    leg(legs, [[91, 94], [62, 98], [44, 116], [42, 136]], lc, 2.2);
    leg(legs, [[93, 106], [68, 124], [56, 148], [60, 168]], lc, 2.2);
    const b = get('body');
    b.ell(100, 126, 9.5, 32, b.body('#e4d2b0', '#9a7a56', '#5a4430'));
    const clip = b.clip('M90.5 126 a9.5 32 0 1 0 19 0 a9.5 32 0 1 0 -19 0');
    let s = `<g clip-path="${clip}">`;
    for (const y of [108, 120, 132, 144]) s += `<rect x="70" y="${y}" width="60" height="4.5" fill="#fff4dc" opacity=".85"/>`;
    b.add(s + '</g>');
    b.ell(100, 88, 12.5, 15, b.body('#c8aa80', '#7a5c3c', '#3f2d1c'));
    b.ell(100, 62, 12, 11, b.body('#c8aa80', '#7a5c3c', '#3f2d1c'));
    b.eye(92, 60, 7, 8);
    b.eye(108, 60, 7, 8);
    antenna(b, [[96, 53], [90, 44], [84, 40]], lc, 1.8, 0, '#000');
    const w = get('wings');
    wing(w, 94, 84, 44, 70, 14, { tint: '#e0eef0', vein: '#6a7a80' });
    wing(w, 106, 84, 156, 70, 14, { tint: '#e0eef0', vein: '#6a7a80' });
  },
  parts: [
    // Eagle Eye
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const brass = '#e0a820';
      const scope = (r, lens) => {
        b.circ(110, 59, r, lens, { stroke: INK, sw: 7, op: 0.92 });
        b.circ(110, 59, r, 'none', { stroke: brass, sw: 4 });
        b.shine(110 - r * 0.35, 59 - r * 0.4, r * 0.3, r * 0.2, -30, 0.95);
      };
      if (t === 1) scope(9, '#bff0ff');
      if (t === 2) { scope(14, '#8fe0ff'); b.circ(110, 59, 5, '#12304a', { stroke: 'none' }); }
      if (t >= 3 && t < 6) {
        // a tube scope reaching forward
        b.path('M106 58 L110 28 L128 30 L120 62 Z', gold(b), { sw: 2.4 });
        b.ell(119, 29, t >= 4 ? 12 : 10, t >= 4 ? 8 : 6.5, t >= 4 ? '#ff5a4a' : '#8fe0ff', { stroke: INK, sw: 2.8 });
        scope(t >= 4 ? 12 : 10, t >= 4 ? '#ff8a7a' : '#8fe0ff');
        if (t >= 4) b.line('M99 59 L121 59 M110 48 L110 70', '#5a0a04', 1.8);
      }
      if (t === 5) {
        b.line('M90 56 L66 36', INK, 4);
        b.ell(58, 30, 17, 10, steel(b), { rot: -40, sw: 2.4 });
        b.circ(58, 30, 4, '#ff3a2a');
        for (const r of [22, 29]) b.line(`M${58 - r} 30 Q${58 - r} ${30 - r} 58 ${30 - r}`, '#ff5a3a', 3);
      }
      if (t === 6) {
        // hood and a long rifle scope across the head
        b.path('M80 68 Q76 40 100 40 Q124 40 120 68 Q114 52 100 52 Q86 52 80 68 Z', '#3f5a24', { sw: 2.4 });
        for (const [x, y] of [[82, 54], [94, 44], [108, 44], [118, 56]]) b.ell(x, y, 6, 3.4, '#7a9a3a', { rot: x - 100, sw: 1.2 });
        b.add(`<g transform="rotate(14 124 44)"><rect x="113" y="6" width="22" height="66" rx="6" fill="#2a2e34" stroke="${INK}" stroke-width="2.6"/><rect x="110" y="14" width="28" height="8" rx="3" fill="${brass}" stroke="${INK}" stroke-width="2"/><rect x="110" y="52" width="28" height="8" rx="3" fill="${brass}" stroke="${INK}" stroke-width="2"/></g>`);
        b.ell(132, 13, 12, 8, '#ff3a2a', { rot: 14, sw: 2.6 });
        b.shine(128, 11, 4, 2.4, 14, 0.9);
        scope(9, '#ff8a7a');
      }
    },
    // Heavy
    (t, get) => {
      const b = get('tail');
      if (t === 0) { b.line('M100 66 L100 10', INK, 4.6); b.line('M100 66 L100 10', '#c9d3da', 2); return; }
      const metal = steel(b);
      const lance = (half, tipY, fill) => b.path(`M${100 - half} 62 L100 ${tipY} L${100 + half} 62 Z`, fill, { sw: 2.2 });
      const band = (y, half, fill) => b.path(`M${100 - half} ${y} L${100 + half} ${y} L${100 + half} ${y + 7} L${100 - half} ${y + 7} Z`, fill, { sw: 1.8 });
      const barbs = (y, reach, fill) => both((x) => poly(b, [[x(2), y - 9], [x(reach), y + 7], [x(3), y + 2]], fill, { sw: 1.8 }));
      if (t === 1) lance(5.5, 8, metal);
      if (t === 2) { lance(5.5, 8, metal); b.ell(100, 26, 10, 9, metal); }
      if (t === 3) { lance(7, 4, metal); band(34, 8, gold(b)); band(22, 7, gold(b)); }
      if (t === 4) { lance(7, 3, metal); barbs(16, 14, metal); barbs(32, 14, metal); band(40, 8, gold(b)); }
      if (t === 5) {
        const titan = b.grad('linear', [[0, '#ffffff'], [0.45, '#9ab4ff'], [1, '#3a4a9a']], 'x1="0" y1="0" x2="1" y2="0"');
        lance(14, 0, titan); band(34, 13, gold(b)); b.line('M100 8 L100 34', '#ffffff', 2.2);
      }
      if (t === 6) {
        const g = gold(b);
        b.line('M100 62 L100 18', INK, 11); b.line('M100 62 L100 18', '#8a5a2c', 6.5);
        poly(b, [[100, -2], [118, 30], [106, 26], [104, 36], [96, 36], [94, 26], [82, 30]], metal, { sw: 2.4 });
        band(36, 8, g); band(46, 7, g);
        // coiled rope trailing from the harpoon
        const rope = 'M96 42 Q70 30 74 12 Q80 -2 66 4 Q52 14 62 34 Q70 50 86 54';
        b.line(rope, INK, 5); b.line(rope, '#e8c88a', 2.6);
      }
    },
    // Marksman
    (t, get) => {
      if (t < 1) return;
      const b = get('back');
      const sash = (c) => { b.line('M90 80 L112 108', INK, 10); b.line('M90 80 L112 108', c, 6.5); };
      const quiver = (x, y, rot, arrows) => {
        b.add(`<g transform="rotate(${rot} ${x} ${y})">`);
        for (let i = 0; i < arrows; i++) {
          const ax = x + (i - (arrows - 1) / 2) * 7;
          b.line(`M${ax} ${y - 8} L${ax} ${y - 30}`, INK, 4); b.line(`M${ax} ${y - 8} L${ax} ${y - 30}`, '#e8d0a0', 1.8);
          poly(b, [[ax, y - 38], [ax + 5, y - 28], [ax, y - 31], [ax - 5, y - 28]], '#e0362c', { sw: 1.4 });
        }
        b.path(`M${x - 11} ${y - 12} L${x + 11} ${y - 12} L${x + 8} ${y + 26} L${x - 8} ${y + 26} Z`, b.body('#c88a4a', '#8a5424', '#4a2a0c'), { sw: 2.4 });
        b.line(`M${x - 10} ${y - 6} L${x + 10} ${y - 6}`, '#ffd23f', 3);
        b.add('</g>');
      };
      if (t === 6) {
        // executioner's cape
        b.path('M88 76 L112 76 Q146 120 142 186 L122 172 L112 190 L100 176 L88 190 L78 172 L58 186 Q54 120 88 76 Z', '#8a1018', { sw: 2.8 });
        b.path('M90 80 L110 80 Q126 124 120 166 L100 154 L80 166 Q74 124 90 80 Z', '#1c1014', { sw: 2 });
        for (const x of [88, 112]) gem(b, x, 79, 5, '#ffd23f', INK);
        b.circ(100, 118, 10, '#f4ecd8', { sw: 2 });
        for (const x of [96, 104]) b.circ(x, 116, 2.8, '#1c1014', { stroke: 'none' });
        b.line('M96 124 L104 124', '#1c1014', 2.2);
        return;
      }
      sash(t >= 4 ? '#e0362c' : '#4a8a2c');
      if (t === 2) quiver(114, 122, 24, 1);
      if (t === 3 || t === 4) quiver(114, 122, 24, 3);
      if (t === 4) { b.circ(92, 130, 13, '#fff', { sw: 2.2 }); b.circ(92, 130, 8.5, '#e0362c', { stroke: 'none' }); b.circ(92, 130, 4, '#fff', { stroke: 'none' }); b.circ(92, 130, 1.8, '#e0362c', { stroke: 'none' }); }
      if (t === 5) { quiver(118, 124, 30, 3); quiver(82, 124, -30, 3); }
    },
  ],
};

module.exports = { bee, beetle, spittlebug, dragonfly, mosquito };
