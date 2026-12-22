'use strict';
// Firefly, Cricket, Mantis and Snail. Same shape as bugs1.js: a base plus one part per upgrade path.
const { INK, leg, antenna, wing, poly, star, diamond, flame, note, coin, gold, steel } = require('./lib');

const both = (fn) => { fn((v) => 100 - v, -1); fn((v) => 100 + v, 1); };

// ---------------------------------------------------------------- FIREFLY
// Focus: the lantern. Multi-beam: the antennae. Heatwave: the wings.
const firefly = {
  wingPivot: [100, 90],
  base(get) {
    const legs = get('legs');
    leg(legs, [[92, 70], [78, 62], [72, 70]], '#2a2218', 2.6);
    leg(legs, [[92, 80], [76, 80], [70, 92]], '#2a2218', 2.6);
    leg(legs, [[93, 90], [80, 98], [78, 112]], '#2a2218', 2.6);

    const glow = get('glow');
    const gg = glow.grad('radial', [[0, '#fffbd0', 0.95], [0.5, '#d8f060', 0.45], [1, '#7fc23a', 0]], 'cx="0.5" cy="0.5" r="0.5"');
    glow.circ(100, 134, 56, gg, { stroke: null });

    const b = get('body');
    b.ell(100, 138, 23, 34, b.grad('radial', [[0, '#fffbd0'], [0.45, '#d8f060'], [1, '#5f9a28']], 'cx="0.4" cy="0.35" r="0.75"'));
    b.shine(91, 124, 7, 14, -15, 0.6);
    b.ell(100, 106, 16, 16, b.body('#6a5438', '#3a2c1c', '#1a1209'));
    b.ell(100, 82, 18, 18, b.body('#6a5438', '#3a2c1c', '#1a1209'));
    b.path('M86 76 Q100 66 114 76 Q100 88 86 76 Z', '#f08a60', { sw: 1.8 });
    b.shine(93, 78, 5, 8, -10, 0.25);
    b.ell(100, 56, 15, 13, b.body('#6a5438', '#3a2c1c', '#1a1209'));
    b.eye(92, 54, 6.5, 7.5);
    b.eye(108, 54, 6.5, 7.5);
  },
  parts: [
    // Focus
    (t, get) => {
      if (t < 1) return;
      const b = get('skin');
      const brass = gold(b);
      const bar = (y, half) => b.path(`M${100 - half} ${y} L${100 + half} ${y} L${100 + half - 2} ${y + 8} L${102 - half} ${y + 8} Z`, brass, { sw: 2 });
      const core = (r, c) => { b.circ(100, 142, r, b.grad('radial', [[0, '#ffffff'], [0.65, '#ffffff'], [1, c]]), { stroke: 'none' }); };
      if (t === 1) core(12, '#fff6a0');
      if (t === 2) { core(10, '#fff6a0'); b.circ(100, 142, 18, 'none', { stroke: INK, sw: 7 }); b.circ(100, 142, 18, 'none', { stroke: '#8fe8ff', sw: 4 }); }
      if (t >= 3 && t < 6) {
        core(t >= 5 ? 14 : 10, '#aef8ff');
        bar(120, 24); bar(158, 21);
        b.line('M82 126 L82 160 M118 126 L118 160', INK, 7); b.line('M82 126 L82 160 M118 126 L118 160', '#f2c230', 4);
      }
      if (t >= 4 && t < 6) both((x) => { b.path(`M${x(20)} 130 Q${x(40)} 142 ${x(20)} 156 L${x(26)} 143 Z`, brass, { sw: 2.2 }); });
      if (t === 5) { diamond(b, 100, 142, 16, 25, '#d8fbff', { stroke: '#2a90b0', sw: 2.6 }); b.line('M100 119 L100 165 M86 142 L114 142', '#7adcf0', 1.6); b.shine(94, 132, 4, 7, 20, 0.95); }
      if (t === 6) {
        star(b, 100, 142, 46, '#ffb81c', { stroke: '#a85a08', sw: 2 }, 14, 0.66);
        b.circ(100, 142, 28, b.grad('radial', [[0, '#ffffff'], [0.5, '#fff27a'], [1, '#ff9a1a']]), { stroke: '#a85a08', sw: 3 });
        b.circ(100, 142, 17, 'none', { stroke: '#ffffff', sw: 2.6 });
      }
    },
    // Multi-beam
    (t, get) => {
      const b = get('top');
      const ink = '#2a2218';
      const stalk = (pts, r, c) => { antenna(b, pts, ink, 2.2, 0, ink, false); const [x, y] = pts[pts.length - 1]; b.circ(x, y, r, c, { sw: 2 }); b.shine(x - r * 0.3, y - r * 0.35, r * 0.3, r * 0.2, -30, 0.9); };
      const outer = (r, c, k = 1) => both((x) => stalk([[x(5), 46], [x(14 * k), 28], [x(24 * k), 16]], r, c));
      const inner = (r, c) => both((x) => stalk([[x(4), 46], [x(8), 26], [x(9), 10]], r, c));
      const lamp = '#fff25a';
      if (t === 0) { outer(3.2, ink); return; }
      if (t === 1) outer(8.5, lamp);
      if (t === 2) { outer(8, lamp); stalk([[100, 46], [100, 24], [100, 9]], 8, lamp); }
      if (t === 3) { outer(8, lamp, 1.7); stalk([[100, 46], [100, 24], [100, 9]], 8, lamp); }
      if (t >= 4) {
        const c = t >= 5 ? ['#7ae8ff', '#ff9ae0'] : [lamp, lamp];
        if (t === 5) b.line('M58 16 L91 10 L109 10 L142 16', '#ffffff', 2.4);
        outer(8, c[0], 1.75); inner(8, c[1]);
        if (t === 5) for (const [x, y] of [[76, 4], [124, 4], [46, 34], [154, 34]]) star(b, x, y, 6, '#ffffff', { sw: 1.2 }, 4, 0.3);
      }
      if (t === 6) {
        for (const [r, c] of [[68, '#7ae84a'], [59, '#4ad8ff'], [50, '#c878ff']]) b.line(`M${100 - r} 58 Q${100 - r} ${58 - r * 0.92} 100 ${58 - r * 0.92} Q${100 + r} ${58 - r * 0.92} ${100 + r} 58`, c, 6.5, { op: 0.92 });
      }
    },
    // Heatwave
    (t, get) => {
      const w = get('wings');
      const tints = [['#d8d2c0', '#6a5a40'], ['#ffa018', '#b84a00'], ['#ff9a3a', '#a84008'], ['#ff8a2a', '#8a2a04'], ['#ff6a1a', '#6a1a02'], ['#f84418', '#5a0c02'], ['#e82a10', '#ffd23f']];
      const [tint, vein] = tints[t];
      const long = t >= 5 ? 1.14 : 1;
      const fill = t >= 2 ? w.grad('linear', [[0, '#ffe27a', 0.95], [1, tint, 0.92]]) : undefined;
      both((x) => wing(w, x(8), 88, x(56 * long), 110 + (long - 1) * 30, t >= 5 ? 23 : 18, { tint, vein, fill, edge: t >= 4 ? '#8a2a08' : '#ffffff' }));
      if (t < 3) return;
      const f = get('wingskin');
      if (t === 3) both((x) => { for (const [dx, dy] of [[30, 98], [42, 104], [50, 112]]) f.circ(x(dx), dy, 3.6, '#fff2a0', { stroke: '#a84008', sw: 1.4 }); });
      if (t === 4) both((x, s) => { for (const [dx, dy, k] of [[52, 112, 0.9], [38, 110, 0.7]]) flame(f, x(dx), dy + 4, k, -s * 150); });
      if (t === 5) both((x, s) => { for (const [dx, dy, k] of [[62, 118, 1.3], [46, 120, 1.05], [30, 108, 0.8]]) flame(f, x(dx), dy, k, -s * 140); });
      if (t === 6) both((x, s) => {
        for (const [dx, dy, k, a] of [[66, 122, 1.6, 140], [52, 130, 1.3, 160], [70, 98, 1.3, 100], [36, 120, 1.1, 165], [54, 90, 1, 70]]) flame(f, x(dx), dy, k, -s * a, '#ff3a10', '#ffe23f');
        f.line(`M${x(30)} 62 Q${x(84)} 66 ${x(88)} 108`, '#ff8a2a', 3.4, { op: 0.9 });
      });
    },
  ],
};

// ---------------------------------------------------------------- CRICKET
// Chorus: hat and bow tie. Resonance: the speaker wings. Serenade: coins at its tail.
const CRICKET = ['#c8aa5e', '#8a7230', '#4c3e16'];
const cricket = {
  wingPivot: [100, 100],
  base(get) {
    const legs = get('legs');
    both((x) => {
      legs.path(`M${x(14)} 118 Q${x(46)} 110 ${x(56)} 140 Q${x(46)} 150 ${x(30)} 132 Z`, legs.body(...CRICKET), { sw: 2.6 });
      legs.line(`M${x(54)} 140 L${x(50)} 182`, INK, 6);
      legs.line(`M${x(54)} 140 L${x(50)} 182`, CRICKET[1], 3);
    });
    leg(legs, [[90, 82], [66, 78], [58, 92]], '#4c3e16', 3.2);
    leg(legs, [[90, 98], [68, 102], [62, 118]], '#4c3e16', 3.2);
    const b = get('body');
    b.ell(100, 130, 21, 40, b.body(...CRICKET));
    b.ell(100, 92, 24, 24, b.body(...CRICKET));
    b.shine(92, 88, 6, 12, -10, 0.35);
    b.ell(100, 54, 18, 17, b.body(...CRICKET));
    b.eye(91, 52, 7.5, 8.5);
    b.eye(109, 52, 7.5, 8.5);
    b.line('M93 66 Q100 72 107 66', '#4c3e16', 2.2);
    antenna(b, [[93, 42], [80, 24], [58, 18], [40, 30]], '#4c3e16', 2, 0, '#000');
  },
  parts: [
    // Chorus
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const red = t === 6 ? '#f2c230' : '#e0362c';
      const bow = () => { both((x) => poly(b, [[x(3), 72], [x(19), 63], [x(19), 82]], red, { sw: 2.2 })); b.circ(100, 72, 5, red, { sw: 2 }); };
      const hat = (band, fill = '#26202a') => {
        b.ell(100, 36, 24, 7, fill, { sw: 2.4 });
        b.path('M86 36 L88 8 Q100 3 112 8 L114 36 Q100 42 86 36 Z', fill, { sw: 2.4 });
        b.path('M87 26 Q100 31 113 26 L114 33 Q100 39 86 33 Z', band, { sw: 1.6 });
      };
      bow();
      if (t === 2) note(b, 46, 58, 1.2);
      if (t === 3) hat('#e0362c');
      if (t === 4) { hat('#ffd23f'); note(b, 42, 56, 1.2); note(b, 152, 58, 1.2); }
      if (t === 5) {
        hat('#ffd23f'); note(b, 42, 56, 1.2); note(b, 148, 34, 1.2);
        b.line('M122 76 L168 46', INK, 6.5); b.line('M122 76 L168 46', '#fff6e0', 3.4); b.circ(122, 76, 5, '#e0362c', { sw: 2 });
      }
      if (t === 6) {
        hat('#e0362c', gold(b));
        star(b, 100, 17, 8, '#ff3a5a');
        b.line('M122 76 L170 42', INK, 6.5); b.line('M122 76 L170 42', '#fff6e0', 3.4); star(b, 172, 40, 9, '#ffffff', { sw: 1.4 }, 4, 0.35);
        for (const [x, y, c] of [[30, 56, '#ff7ac0'], [54, 26, '#4ad8ff'], [146, 20, '#7ae84a'], [178, 70, '#ffd45e'], [20, 92, '#ffd45e'], [176, 100, '#ff7ac0']]) note(b, x, y, 1.15, c);
      }
    },
    // Resonance
    (t, get) => {
      const w = get('wings');
      const pale = w.grad('linear', [[0, '#e8dba0', 0.95], [1, '#a38a3e', 0.95]]);
      const blue = w.grad('radial', [[0, '#d8f4ff'], [1, '#3a7ab0']], 'cx="0.4" cy="0.35" r="0.8"');
      const metal = w.grad('radial', [[0, '#ffffff'], [0.6, '#aab6c2'], [1, '#55626e']], 'cx="0.4" cy="0.35" r="0.8"');
      const big = [1, 1, 1, 1.1, 1.1, 1.2, 1.25][t];
      const rx = 22 * big, ry = 46 * big;
      both((x) => {
        const cx = x(18 * big);
        w.ell(cx, 116, rx, ry, t >= 5 ? metal : t === 4 ? blue : pale, { sw: t >= 5 ? 3 : 2.4 });
        if (t === 0) {
          w.line(`M${cx} 74 L${cx} 160`, '#6a5226', 1.4, { op: 0.6 });
          for (let y = 88; y < 150; y += 12) w.line(`M${cx} ${y} L${x(18 + 18)} ${y + 6}`, '#6a5226', 1.1, { op: 0.5 });
          return;
        }
        const rings = [[], [0.36], [0.36, 0.68], [0.36, 0.6, 0.84], [0.36, 0.6, 0.84], [0.42, 0.66, 0.86], [0.42, 0.66, 0.86]][t];
        const c = t >= 5 ? '#2a343e' : t === 4 ? '#12406a' : '#5a3e1a';
        for (const k of rings) w.ell(cx, 114, rx * k, ry * k * 0.9, 'none', { stroke: c, sw: 3 });
        w.circ(cx, 114, t >= 3 ? 7 : 3.5, t >= 5 ? '#ff5a3a' : c, { stroke: INK, sw: 1.6 });
        if (t >= 5) for (const dy of [-0.95, 0.95]) w.circ(cx, 116 + dy * ry * 0.86, 3, '#ffd23f', { sw: 1.2 });
      });
      if (t === 6) {
        const f = get('wingskin');
        both((x, s) => {
          for (const [d, c] of [[52, '#ffffff'], [64, '#7ae8ff'], [76, '#ffffff']]) f.line(`M${x(d - 8)} ${114 - d * 0.62} Q${x(d + 8)} 114 ${x(d - 8)} ${114 + d * 0.62}`, c, 4.6, { op: 0.95 });
        });
      }
    },
    // Serenade
    (t, get) => {
      if (t < 1) return;
      const b = get('back');
      const stack = (x, y, n) => { for (let i = 0; i < n; i++) b.ell(x, y - i * 6, 13, 6, '#ffd45e', { stroke: '#8a5c08', sw: 2 }); b.shine(x - 4, y - (n - 1) * 6 - 1.5, 4, 1.8, 0, 0.9); };
      const bands = () => both((x) => { for (const y of [150, 164]) { b.line(`M${x(47)} ${y} L${x(58)} ${y - 1}`, INK, 8); b.line(`M${x(47)} ${y} L${x(58)} ${y - 1}`, '#ffd23f', 5); } });
      if (t === 1) coin(b, 100, 178, 13);
      if (t === 2) stack(100, 186, 3);
      if (t === 3) { stack(80, 186, 3); stack(120, 186, 4); }
      if (t >= 4) bands();
      if (t === 4) { stack(80, 188, 3); stack(120, 188, 3); coin(b, 100, 172, 12); }
      if (t === 5) {
        both((x) => { b.line(`M${x(54)} 140 L${x(50)} 182`, '#ffd23f', 6); });
        bands(); stack(74, 190, 4); stack(100, 192, 5); stack(126, 190, 4);
      }
      if (t === 6) {
        b.path('M72 160 Q52 198 100 198 Q148 198 128 160 Q116 150 100 152 Q84 150 72 160 Z', b.body('#d89a5a', '#a8642a', '#5a2c0a'), { sw: 2.8 });
        b.line('M76 160 Q100 170 124 160', '#ffd23f', 5);
        for (const [x, y] of [[80, 154], [96, 150], [112, 153], [90, 142], [106, 141]]) coin(b, x, y, 9);
        for (const [x, y] of [[52, 192], [152, 190], [62, 176], [142, 174]]) coin(b, x, y, 8);
        star(b, 100, 182, 11, '#ffd23f');
      }
    },
  ],
};

// ---------------------------------------------------------------- PRAYING MANTIS
// Orbit Blades: shuriken on its back. Wide Sweep: the scythe arms. Tornado: headband and third eye.
const GREEN = ['#d8f58a', '#6cb83a', '#2e6a1c'];
const mantis = {
  base(get) {
    const legs = get('legs');
    for (const [y0, y1, x1, y2] of [[100, 92, 60, 112], [124, 130, 56, 150]]) leg(legs, [[88, y0], [x1 + 12, y1], [x1, y2]], '#2e6a1c', 3.6);
    const b = get('body');
    b.path('M100 96 Q74 130 88 176 Q100 188 112 176 Q126 130 100 96 Z', b.body(...GREEN));
    b.line('M100 106 L100 176', '#2e6a1c', 2, { op: 0.5 });
    b.ell(100, 98, 16, 24, b.body(...GREEN));
    b.shine(93, 92, 4, 12, -8, 0.4);
    b.path('M100 30 Q124 34 122 58 Q112 70 100 70 Q88 70 78 58 Q76 34 100 30 Z', b.body(...GREEN));
    b.eye(88, 48, 8, 10);
    b.eye(112, 48, 8, 10);
    b.line('M95 62 Q100 66 105 62', '#2e6a1c', 1.8);
    antenna(b, [[95, 34], [90, 18], [84, 8]], '#2e6a1c', 1.8, 0, '#000');
    const flat = b.grad('linear', [[0, '#c8ee9a', 0.85], [1, '#6cb83a', 0.85]], 'x1="0" y1="0" x2="0" y2="1"');
    b.path('M84 110 Q76 150 96 180 L100 112 Z', flat, { sw: 1.8 });
    b.path('M116 110 Q124 150 104 180 L100 112 Z', flat, { sw: 1.8 });
  },
  parts: [
    // Orbit Blades
    (t, get) => {
      if (t < 1) return;
      const b = get('skin');
      const blade = (x, y, r, c = '#ffd45e') => { star(b, x, y, r, c, { sw: 2 }, 4, 0.34, 0.4); b.circ(x, y, r * 0.2, INK, { stroke: 'none' }); };
      if (t === 1) blade(100, 146, 17);
      if (t === 2) { blade(100, 128, 15); blade(100, 162, 15); }
      if (t === 3) { b.line('M80 120 Q70 146 84 168 M120 120 Q130 146 116 168', '#ffffff', 4.2); blade(100, 128, 16); blade(100, 162, 16); }
      if (t === 4) for (const [x, y] of [[86, 128], [114, 128], [86, 158], [114, 158]]) blade(x, y, 14);
      if (t === 5) {
        b.path('M84 114 Q64 150 100 184 Q136 150 116 114 Q100 126 84 114 Z', gold(b), { sw: 2.4, op: 0.95 });
        for (const [x, y] of [[86, 132], [114, 132], [90, 162], [110, 162]]) blade(x, y, 14, '#eef4f8');
      }
      if (t === 6) {
        b.circ(100, 148, 34, gold(b), { sw: 2.6 });
        b.circ(100, 148, 22, '#2e6a1c', { sw: 2 });
        for (let i = 0; i < 8; i++) { const a = (i / 8) * Math.PI * 2; blade(100 + Math.cos(a) * 33, 148 + Math.sin(a) * 33, 13, '#eef4f8'); }
        blade(100, 148, 17);
      }
    },
    // Wide Sweep
    (t, get) => {
      const a = get('arms');
      const spread = [1, 1.14, 1.34, 1.4, 1.5, 1.55, 1.6][t];
      const tipY = [14, 8, 8, 8, 1, 1, 0][t];
      both((x) => {
        const elbow = x(34 * spread);
        const fill = t === 6 ? a.body('#c89aff', '#6a2aa8', '#2a0a4a') : t === 5 ? a.body('#ffffff', '#b8c4cc', '#6a7884') : a.body(...GREEN);
        a.path(`M${x(14)} 92 L${elbow} 70 L${x(38 * spread)} 78 L${x(20)} 104 Z`, a.body(...GREEN), { sw: 2.6 });
        a.path(`M${elbow} 70 Q${x(48 * spread)} 38 ${x(30 * spread)} ${tipY} Q${x(22 * spread)} 36 ${x(26 * spread)} 70 Z`, fill, { sw: 2.6 });
        if (t >= 3) a.path(`M${x(36 * spread)} 74 Q${x(60 * spread)} 70 ${x(56 * spread)} ${t >= 4 ? 28 : 40} Q${x(46 * spread)} 60 ${x(32 * spread)} 66 Z`, fill, { sw: 2.4 });
        const edge = t === 5 ? '#e0362c' : t === 6 ? '#ffd23f' : t >= 1 ? '#ffffff' : null;
        if (edge) a.line(`M${elbow} 68 Q${x(46 * spread)} 40 ${x(30 * spread)} ${tipY + 2}`, edge, t >= 4 ? 4.6 : 3);
        for (const k of [0.35, 0.6]) a.line(`M${x(28 * spread)} ${70 - k * 54} L${x(36 * spread)} ${70 - k * 50}`, INK, 1.8);
        a.circ(elbow, 70, t >= 4 ? 7.5 : 5, t >= 4 ? '#ffd23f' : '#2e6a1c', { sw: 2 });
        if (t === 2 || t === 3) { a.line(`M${x(19)} 80 L${x(27)} 92`, INK, 11); a.line(`M${x(19)} 80 L${x(27)} 92`, '#e0362c', 7); }
        if (t === 6) a.path(`M${x(30 * spread)} ${tipY} Q${x(8)} 4 ${x(14)} 24 Q${x(24)} 12 ${x(27 * spread)} 20 Z`, fill, { sw: 2.4 });
      });
    },
    // Tornado
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const cloth = t >= 5 ? '#f4fff8' : '#2ac8a0';
      b.path('M78 42 Q100 30 122 42 L121 50 Q100 40 79 50 Z', cloth, { sw: 2.2 });
      const tail = (len, w) => both((x) => b.path(`M${x(20)} 43 Q${x(34)} ${40 - w} ${x(len)} ${46} Q${x(36)} 46 ${x(len - 4)} ${56 + w} Q${x(30)} 50 ${x(20)} 50 Z`, cloth, { sw: 2 }));
      const swirl = (cx, cy, r, c, w = 3.4) => { const d = `M${cx} ${cy} q${r * 0.5} ${-r * 0.5} ${r} 0 q${r * 0.3} ${r} ${-r * 0.7} ${r} q${-r * 1.3} ${-r * 0.2} ${-r} ${-r * 1.3} q${r * 0.5} ${-r * 1} ${r * 2} ${-r * 0.5}`; b.line(d, INK, w + 2.8); b.line(d, c, w); };
      if (t >= 2) tail(t >= 4 ? 54 : 44, t >= 4 ? 5 : 2);
      if (t === 3) swirl(98, 22, 10, '#bfffe8', 4);
      if (t === 4) { swirl(48, 34, 9, '#bfffe8'); swirl(146, 34, 9, '#bfffe8'); swirl(98, 20, 10, '#bfffe8', 4); }
      if (t === 5) {
        for (const [x, y, r] of [[40, 28, 11], [146, 28, 11], [96, 16, 12], [66, 10, 8], [128, 10, 8]]) swirl(x, y, r, '#ffffff', 4);
      }
      if (t === 6) {
        for (const r of [44, 56]) b.line(`M${100 - r} 52 A${r} ${r} 0 0 1 ${100 + r} 52`, r === 44 ? '#7affc8' : '#ffffff', 5);
        for (const [x, y] of [[36, 50], [160, 50], [96, 0]]) swirl(x, y + 6, 8, '#bfffe8');
        b.ell(100, 37, 13, 9.5, '#f4fff0', { sw: 2.6 });
        b.circ(100, 37, 6.5, '#12c878', { stroke: 'none' });
        b.circ(100, 37, 3, '#04301c', { stroke: 'none' });
        b.circ(98, 35, 1.8, '#fff', { stroke: 'none' });
      }
    },
  ],
};

// ---------------------------------------------------------------- SNAIL
// Sticky: the slime trail. Sinkhole: the shell. Bog: growth on its head.
const TRAIL = 'M88 130 Q84 170 92 196 L108 196 Q116 170 112 130 Z';
const snail = {
  base(get) {
    const b = get('body');
    const sk = b.body('#fff0e0', '#e0c8a6', '#a8906c');
    b.path('M78 112 Q76 60 100 50 Q124 60 122 112 Q124 150 100 156 Q76 150 78 112 Z', sk);
    b.shine(90, 76, 5, 14, -10, 0.5);
    b.ell(100, 56, 18, 15, sk);
    both((x) => {
      b.line(`M${x(8)} 48 Q${x(14)} 28 ${x(16)} 14`, INK, 6);
      b.line(`M${x(8)} 48 Q${x(14)} 28 ${x(16)} 14`, sk, 3);
      b.eye(x(16), 12, 7.5, 8.5);
    });
    b.line('M94 62 Q100 67 106 62', '#8a6a4a', 1.8);
  },
  parts: [
    // Sticky
    (t, get) => {
      const b = get('trail');
      if (t === 0) {
        b.path(TRAIL, b.grad('linear', [[0, '#e8f3ee', 0], [0.5, '#e8f3ee', 0.55], [1, '#cfe2da', 0.85]], 'x1="0" y1="0" x2="0" y2="1"'), { stroke: '#a8c0b6', sw: 1.6 });
        b.line('M95 150 Q93 170 97 188', '#fff', 2.2, { op: 0.8 });
        return;
      }
      const tar = t >= 3;
      const fill = t === 5 ? '#b8bcc0' : tar ? '#3a2418' : '#f0b440';
      const edge = t === 5 ? '#6a6e74' : tar ? '#140a04' : '#a8640c';
      const w = [0, 16, 26, 30, 40, 46, 54][t];
      const goo = t === 6 ? '#ff5ac0' : fill, gooEdge = t === 6 ? '#8a1a60' : edge;
      b.path(`M${100 - w * 0.7} 128 Q${100 - w} 166 ${100 - w * 0.8} 192 Q100 204 ${100 + w * 0.8} 192 Q${100 + w} 166 ${100 + w * 0.7} 128 Z`, goo, { stroke: gooEdge, sw: 2.6 });
      b.line(`M${100 - w * 0.4} 156 Q${100 - w * 0.55} 174 ${100 - w * 0.35} 188`, '#fff', 2.8, { op: 0.7 });
      const drip = (x, y, r) => { b.circ(x, y, r, goo, { stroke: gooEdge, sw: 2 }); b.circ(x - r * 0.3, y - r * 0.35, r * 0.25, '#fff', { stroke: 'none', op: 0.85 }); };
      if (t >= 2) both((x) => drip(x(w + 8), 180, 7));
      if (t >= 4) both((x) => { drip(x(w + 4), 152, 9); drip(x(w + 16), 194, 5); });
      if (t === 5) for (const [x, y] of [[84, 168], [116, 174], [100, 188], [100, 160]]) poly(b, [[x - 7, y - 3], [x + 1, y - 7], [x + 7, y], [x + 2, y + 6], [x - 5, y + 5]], '#8a9096', { sw: 1.6 });
      if (t === 6) { both((x) => { drip(x(64), 128, 10); drip(x(72), 104, 6); }); for (const [x, y] of [[74, 176], [126, 168], [100, 186]]) star(b, x, y, 7, '#ffffff', { sw: 1.2 }, 4, 0.3); }
    },
    // Sinkhole
    (t, get) => {
      const s = get('shell');
      const cols = [['#e8b070', '#b0743a', '#6a3c14'], ['#d8b88a', '#a47a4a', '#5a3c1c'], ['#c8a07a', '#8a5a34', '#4a2c14'], ['#b08a6a', '#6e4628', '#341c0a'],
        ['#e8d090', '#c09040', '#6a4a10'], ['#8a7aa8', '#4c3a70', '#20143c'], ['#5a4a8a', '#261a4c', '#08041a']];
      const c = cols[t];
      if (t >= 2) s.ell(100, 150, 34 + t * 3, 11 + t, '#1a0c04', { stroke: null, op: 0.5 });
      s.circ(100, 112, 42, s.body(...c));
      const sp = [];
      for (let i = 0; i < 22; i++) { const a = i * 0.62, r = 3 + i * 1.65; sp.push(`${(100 + Math.cos(a) * r * 0.92).toFixed(1)} ${(112 + Math.sin(a) * r * 0.92).toFixed(1)}`); }
      const spiral = 'M' + sp.join(' L');
      s.line(spiral, t >= 5 ? (t === 6 ? '#c86aff' : '#c8b0ff') : c[2], t === 0 ? 3 : 4 + Math.min(t, 3), { op: 0.9 });
      if (t === 1) s.circ(100, 112, 9, c[2], { stroke: INK, sw: 2 });
      if (t === 2) s.circ(100, 112, 15, '#2a1608', { stroke: INK, sw: 2.4 });
      if (t === 3) { s.circ(100, 112, 20, '#140a04', { stroke: '#e8c89a', sw: 3 }); for (let i = 0; i < 5; i++) s.circ(100 + Math.cos(i * 1.257) * 30, 112 + Math.sin(i * 1.257) * 30, 4, '#e8c89a', { sw: 1.4 }); }
      if (t === 4) {
        // quicksand: hourglass
        s.circ(100, 112, 23, '#3a2608', { stroke: '#fff0b0', sw: 3 });
        poly(s, [[88, 98], [112, 98], [100, 112], [112, 126], [88, 126], [100, 112]], '#ffd860', { sw: 2 });
        for (let i = 0; i < 8; i++) s.circ(100 + Math.cos(i * 0.785) * 33, 112 + Math.sin(i * 0.785) * 33, 2.6, '#fff0b0', { stroke: 'none' });
      }
      if (t >= 5) {
        const R = t === 6 ? 30 : 23;
        s.circ(100, 112, R, '#05020c', { stroke: t === 6 ? '#ff6af0' : '#a890ff', sw: 3.6 });
        for (const k of [0.66, 0.36]) s.circ(100, 112, R * k, 'none', { stroke: '#6a4ac0', sw: 2.4 });
        if (t === 6) {
          for (let i = 0; i < 8; i++) { const a = i * 0.785; poly(s, [[100 + Math.cos(a - 0.16) * 41, 112 + Math.sin(a - 0.16) * 41], [100 + Math.cos(a) * 58, 112 + Math.sin(a) * 58], [100 + Math.cos(a + 0.16) * 41, 112 + Math.sin(a + 0.16) * 41]], '#3a2a6a', { sw: 2 }); }
          for (const [x, y] of [[90, 106], [112, 120], [104, 98], [100, 112]]) s.circ(x, y, 2.2, '#ffffff', { stroke: 'none' });
        }
      }
      s.shine(83, 88, 7, 12, -30, 0.45);
    },
    // Bog
    (t, get) => {
      if (t < 1) return;
      const b = get('top');
      const moss = (x, y, r) => { b.circ(x, y, r, '#5a9a38', { stroke: '#2a5a1c', sw: 1.8 }); b.circ(x - r * 0.3, y - r * 0.3, r * 0.35, '#8fce5a', { stroke: 'none' }); };
      const shroom = (x, y, r, cap = '#e0553a') => {
        b.line(`M${x} ${y} L${x} ${y - r}`, INK, r * 0.75); b.line(`M${x} ${y} L${x} ${y - r}`, '#f4ead8', r * 0.4);
        b.path(`M${x - r} ${y - r} Q${x - r} ${y - r * 2.1} ${x} ${y - r * 2.1} Q${x + r} ${y - r * 2.1} ${x + r} ${y - r} Q${x} ${y - r * 0.6} ${x - r} ${y - r} Z`, cap, { sw: 1.8 });
        for (const [dx, dy] of [[-0.45, -1.4], [0.35, -1.65]]) b.circ(x + dx * r, y + dy * r, r * 0.17, '#fff', { stroke: 'none' });
      };
      if (t === 1) for (const [x, y, r] of [[92, 46, 8], [104, 44, 9], [99, 52, 6]]) moss(x, y, r);
      if (t >= 2) for (const [x, y, r] of [[86, 50, 9], [100, 44, 11], [114, 50, 9]]) moss(x, y, r);
      if (t === 2) shroom(100, 46, 10);
      if (t >= 3) both((x) => { for (const [dx, dy, r] of [[24, 68, 9], [28, 82, 7]]) moss(x(dx), dy, r); });
      if (t === 3) { shroom(89, 48, 10); shroom(113, 46, 11); }
      if (t === 4) { shroom(86, 48, 11, '#a84ae0'); shroom(114, 48, 11, '#a84ae0'); shroom(100, 42, 14, '#a84ae0'); for (const [x, y] of [[60, 66], [140, 72], [132, 30]]) b.circ(x, y, 6, '#c8ee3a', { stroke: '#5a7a08', sw: 1.6 }); }
      if (t === 5) { both((x) => { shroom(x(30), 72, 12); shroom(x(38), 92, 9); }); shroom(100, 46, 17); }
      if (t === 6) {
        for (const [x, y] of [[54, 34], [146, 30], [38, 62], [164, 60], [100, 2]]) b.circ(x, y, 9, '#b0e83a', { stroke: 'none', op: 0.6 });
        both((x) => { shroom(x(36), 78, 14, '#7a2ac0'); shroom(x(48), 100, 9, '#c8ee3a'); shroom(x(22), 56, 9, '#c8ee3a'); });
        shroom(100, 46, 22, '#7a2ac0');
      }
    },
  ],
};

module.exports = { firefly, cricket, mantis, snail };
