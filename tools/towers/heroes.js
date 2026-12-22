'use strict';
// The launch heroes, drawn like the bugs (top-down, facing up, 200x200 box, centre 100,100).
// Each one follows its banner painting (design/art/heroes/banner-<name>.webp): same colours, outfit and
// expression, with a big head so the face still reads at match size. Heroes have no upgrade paths, so
// each is a single set of layers.
const { INK, leg, antenna, wing } = require('./lib');

// Draw something on the right half, then again mirrored onto the left.
const sym = (L, fn) => {
  fn();
  L.add('<g transform="translate(200 0) scale(-1 1)">');
  fn();
  L.add('</g>');
};
// A ring of small puffs, for fur collars.
const fuzz = (L, cx, cy, rx, ry, r, n, fill) => {
  for (let i = 0; i < n; i++) {
    const a = (i / n) * Math.PI * 2;
    L.circ(+(cx + Math.cos(a) * rx).toFixed(1), +(cy + Math.sin(a) * ry).toFixed(1), r, fill, { sw: 2 });
  }
};
// Stripes clipped to an ellipse.
const stripes = (L, cx, cy, rx, ry, rows, color) => {
  const clip = L.clip(`M${cx - rx} ${cy} a${rx} ${ry} 0 1 0 ${rx * 2} 0 a${rx} ${ry} 0 1 0 ${-rx * 2} 0`);
  L.add(`<g clip-path="${clip}">${rows.map(([y, h]) => `<path d="M${cx - rx - 6} ${y} Q${cx} ${y + 7} ${cx + rx + 6} ${y} L${cx + rx + 6} ${y + h} Q${cx} ${y + h + 7} ${cx - rx - 6} ${y + h} Z" fill="${color}"/>`).join('')}</g>`);
  L.ell(cx, cy, rx, ry, 'none');
};
// The paintings' eyes: large white, brown iris, two catchlights. side is -1 left, 1 right; lashes flick outwards.
const eye = (L, x, y, rx, ry, side, lashes = false) => {
  L.ell(x, y, rx, ry, '#fffdf3', { sw: 2.2 });
  const ix = x - side * rx * 0.1;
  L.ell(ix, y, rx * 0.72, ry * 0.74, '#7a3c12', { stroke: 'none' });
  L.ell(ix, y - ry * 0.04, rx * 0.45, ry * 0.5, '#1e0e06', { stroke: 'none' });
  L.circ(ix + rx * 0.24, y - ry * 0.3, rx * 0.25, '#fff', { stroke: 'none' });
  L.circ(ix - rx * 0.26, y + ry * 0.32, rx * 0.11, '#fff', { stroke: 'none' });
  if (lashes) {
    L.line(`M${x - rx * 0.95} ${y - ry * 0.35} Q${x} ${y - ry * 1.28} ${x + rx * 0.95} ${y - ry * 0.35}`, INK, 3.4);
    L.line(`M${x + side * rx * 0.85} ${y - ry * 0.55} l${side * 5} -4 M${x + side * rx * 0.98} ${y - ry * 0.2} l${side * 6} -1.5`, INK, 2.4);
  }
};
// Soft raised brows and a smile: what keeps a face friendly at this size.
const brows = (L, y, dx, w, color = INK) => sym(L, () => L.line(`M${100 + dx - w} ${y + 2} Q${100 + dx} ${y - 4} ${100 + dx + w} ${y + 1}`, color, 2.4));
const smile = (L, y, w = 8) => L.line(`M${100 - w} ${y} Q100 ${y + w * 0.8} ${100 + w} ${y}`, INK, 2.4);

// ---------------------------------------------------------------- HONEY (worker bee)
const honey = {
  wingPivot: [100, 92],
  draw(get) {
    const legs = get('legs');
    leg(legs, [[80, 96], [60, 88], [52, 100]], '#7a4214', 6);
    leg(legs, [[78, 112], [56, 118], [52, 138]], '#7a4214', 6);
    leg(legs, [[82, 130], [66, 150], [68, 170]], '#7a4214', 6);

    const b = get('body');
    const yellow = b.body('#fff08a', '#ffc21c', '#e2880a');
    b.path('M92 175 L100 194 L108 175 Z', '#4a2408', { sw: 2.4 });
    b.ell(100, 142, 33, 37, yellow);
    stripes(b, 100, 142, 33, 37, [[126, 13], [153, 13]], '#7a3e10');
    b.shine(85, 128, 6, 13, -20, 0.45);
    b.ell(100, 98, 25, 20, yellow);

    const w = get('wings');
    const look = { tint: '#ffe9ae', vein: '#e0a63c', edge: '#fffaf0', spread: 0.38 };
    wing(w, 82, 108, 32, 138, 32, look);
    wing(w, 118, 108, 168, 138, 32, look);
    wing(w, 80, 96, 14, 80, 44, look);
    wing(w, 120, 96, 186, 80, 44, look);

    const top = get('top');
    // leather satchel on a strap, gold button
    top.line('M76 92 Q110 108 126 130', INK, 9);
    top.line('M76 92 Q110 108 126 130', '#8a4a1c', 5);
    top.add(`<g transform="rotate(-16 134 138)"><rect x="117" y="124" width="34" height="30" rx="8" fill="${top.body('#c87a3c', '#94501e', '#5e2e0e')}" stroke="${INK}" stroke-width="2.6"/><path d="M116 134 Q134 148 152 134 L152 131 Q151 123 142 123 L126 123 Q117 123 116 131 Z" fill="#a85c26" stroke="${INK}" stroke-width="2.4" stroke-linejoin="round"/></g>`);
    top.circ(136, 141, 4.6, '#ffc93a', { sw: 1.8 });
    // head: bright fuzzy yellow, like the painting
    antenna(top, [[84, 38], [70, 16], [54, 16]], '#5a2c0c', 4, 6.5, '#6a3410');
    top.ell(100, 62, 37, 33, top.body('#fff39a', '#ffc927', '#ee9a0c'));
    top.line('M64 58 l-5 -3 M64 68 l-6 0 M136 58 l5 -3 M136 68 l6 0 M96 30 l-2 -6 M104 30 l3 -5', '#e89a10', 2.4);
    top.shine(82, 40, 10, 5, -28, 0.5);
    sym(top, () => eye(top, 117, 58, 13.5, 16, 1));
    brows(top, 39, 17, 8, '#8a4a10');
    top.ell(100, 74, 3.4, 2.4, '#8a4a10', { stroke: 'none' });
    smile(top, 80, 9);
    // coral neck scarf, knotted at one side with two tails
    top.path('M66 82 Q100 108 134 82 L138 92 Q100 122 62 92 Z', '#ee6446', { sw: 2.6 });
    top.line('M72 93 Q100 112 128 93', '#ff8a68', 2.4);
    top.path('M132 90 Q156 78 176 92 Q158 94 160 102 Q146 94 134 98 Z', '#ee6446', { sw: 2.4 });
    top.path('M130 98 Q150 102 162 118 Q146 114 142 122 Q138 108 126 104 Z', '#d9503a', { sw: 2.4 });
    top.circ(132, 94, 8, '#f87654', { sw: 2.4 });
  },
};

// ---------------------------------------------------------------- CAPTAIN STAG (stag beetle)
const stag = {
  wingPivot: null,
  draw(get) {
    const legs = get('legs');
    const limb = '#742610';
    leg(legs, [[68, 96], [40, 80], [34, 58]], limb, 8);
    leg(legs, [[64, 122], [34, 122], [22, 146]], limb, 8);
    leg(legs, [[72, 148], [46, 164], [46, 188]], limb, 8);
    sym(legs, () => { for (const [x, y] of [[160, 80], [166, 122], [154, 164]]) legs.circ(x, y, 5.5, '#94330f', { sw: 2 }); });

    const b = get('body');
    const shell = b.body('#e86428', '#a82c0c', '#560e02');
    b.ell(100, 140, 49, 48, shell);
    b.line('M100 106 L100 187', INK, 3);
    sym(b, () => b.line('M140 122 Q146 152 122 178', '#ffb060', 3, { op: 0.7 }));
    b.shine(76, 130, 9, 20, -18, 0.45);
    b.ell(100, 106, 45, 27, shell);

    const top = get('top');
    // teal collar wrapped round the neck, gold button to one side
    top.path('M50 80 Q54 122 100 122 Q146 122 150 80 L134 78 Q128 102 100 102 Q72 102 66 78 Z', '#1fa294', { sw: 2.8 });
    top.line('M59 88 Q68 114 100 113 Q132 114 141 88', '#66d8c4', 3);
    top.circ(131, 108, 10.5, top.body('#fff3a0', '#f6b828', '#b06c06'), { sw: 2.6 });
    top.shine(128, 104, 3.2, 2.2, -30, 0.9);
    // antler mandibles sweeping up from the forehead
    const jaw = top.grad('linear', [[0, '#b8401a'], [1, '#5a1406']], 'x1="0" y1="0" x2="1" y2="1"');
    sym(top, () => top.path('M108 48 Q122 40 134 30 Q141 17 128 3 Q154 7 157 28 Q158 52 122 62 Z M133 28 L119 24 L135 17 Z', jaw, { sw: 2.8 }));
    top.ell(100, 68, 35, 28, top.body('#e05e22', '#a62a0a', '#661404'));
    top.line('M100 42 L100 54', '#661404', 2.2);
    top.shine(78, 52, 9, 4.5, -30, 0.45);
    // tan face plate with a small set mouth
    top.path('M86 78 Q100 72 114 78 Q112 94 100 96 Q88 94 86 78 Z', '#eda23c', { sw: 2.4 });
    top.line('M93 89 Q100 85 107 89', INK, 2.4);
    sym(top, () => eye(top, 118, 66, 12.5, 12.5, 1));
    // determined brows
    sym(top, () => top.path('M104 57 Q118 47 135 47 L136 54 Q119 54 107 63 Z', '#5a1804', { sw: 2.2 }));
  },
};

// ---------------------------------------------------------------- LUNA (luna moth)
const luna = {
  wingPivot: [100, 92],
  draw(get) {
    const legs = get('legs');
    leg(legs, [[86, 96], [74, 94], [72, 106]], '#7a4a20', 5);

    const w = get('backwings');
    const mint = w.grad('radial', [[0, '#e4ffd8'], [0.55, '#9ee8b0'], [1, '#62c99c']], 'cx="0.35" cy="0.35" r="0.85"');
    // a cream rim with a thin ink line outside it
    const panel = (d) => { w.path(d, 'none', { sw: 9.5 }); w.path(d, mint, { stroke: '#fdf2a8', sw: 5 }); };
    const moon = (x, y, r, turn) => w.add(`<path d="M${x - r * 0.2} ${y - r} A${r} ${r} 0 1 1 ${x - r} ${y + r * 0.2} A${r * 0.72} ${r * 0.72} 0 1 0 ${x - r * 0.2} ${y - r} Z" fill="#ffd857" stroke="#c99a28" stroke-width="1.2" transform="rotate(${turn} ${x} ${y})"/>`);
    sym(w, () => {
      // hindwing with its long curling tail
      panel('M104 100 Q146 96 160 120 Q164 142 146 152 Q134 164 148 176 Q160 186 178 178 Q176 196 154 194 Q124 186 126 158 Q132 144 120 134 Q106 122 104 100 Z');
      // forewing
      panel('M104 88 Q122 46 188 28 Q198 56 176 88 Q150 112 104 104 Z');
      w.line('M110 92 Q140 66 180 38 M112 96 Q144 84 178 68 M112 100 Q138 100 160 96 M112 108 Q134 122 146 140', '#e0fcd0', 2, { op: 0.9 });
      moon(158, 66, 12, 0);
      moon(142, 124, 9, 0);
    });

    const b = get('body');
    const cream = b.body('#fffef0', '#fdefbc', '#e4c878');
    b.ell(100, 134, 16, 34, cream);
    b.line('M88 134 Q100 141 112 134 M90 147 Q100 153 110 147', '#d8b460', 2);
    fuzz(b, 100, 101, 28, 17, 11, 15, '#fff4cc');
    b.ell(100, 101, 30, 18, '#fff4cc', { stroke: 'none' });
    b.line('M84 104 l4 8 M100 108 l0 9 M116 104 l-4 8', '#e4c878', 2.2);

    const top = get('top');
    // golden feather antennae
    const feather = (bx, by, tx, ty, wide) => {
      const n = 7, dx = tx - bx, dy = ty - by, len = Math.hypot(dx, dy), nx = -dy / len, ny = dx / len;
      const edge = (s) => {
        const pts = [];
        for (let i = 1; i < n; i++) {
          const k = i / n, half = Math.sin(Math.PI * (0.12 + k * 0.82)) * wide;
          pts.push([bx + dx * k + nx * s * half, by + dy * k + ny * s * half]);
          pts.push([bx + dx * (k + 0.04) + nx * s * half * 0.6, by + dy * (k + 0.04) + ny * s * half * 0.6]);
        }
        return pts;
      };
      const pts = [[bx, by], ...edge(1), [tx, ty], ...edge(-1).reverse()];
      top.path('M' + pts.map(([x, y]) => `${x.toFixed(1)} ${y.toFixed(1)}`).join(' L') + ' Z', '#ffd75a', { sw: 2 });
      top.line(`M${bx} ${by} L${tx - dx * 0.1} ${ty - dy * 0.1}`, '#c8881c', 2);
    };
    sym(top, () => feather(110, 46, 154, 8, 12));
    top.ell(100, 66, 30, 28, top.body('#fffef0', '#fdefbc', '#e8ce84'));
    // mint around the eyes
    sym(top, () => top.ell(115, 62, 15, 16, '#8ee0a8', { stroke: 'none', rot: 14 }));
    sym(top, () => eye(top, 115, 65, 10.5, 12.5, 1, true));
    top.ell(100, 76, 2.8, 2, '#8a5a20', { stroke: 'none' });
    smile(top, 82, 7);
  },
};

// ---------------------------------------------------------------- VEX (scorpion)
// Deliberately not friendly, coloured after the banner painting. Three clear zones so nothing gets lost at
// match size: the tail curling high over the top, a pincer on each side, and the face low in the middle.

// A smooth spine through the points (Catmull-Rom), sampled evenly enough for a tail.
const spine = (pts, steps) => {
  const out = [], n = pts.length - 1;
  for (let i = 0; i <= steps; i++) {
    const u = (i / steps) * n, k = Math.min(Math.floor(u), n - 1), t = u - k;
    const [p0, p1, p2, p3] = [pts[Math.max(k - 1, 0)], pts[k], pts[k + 1], pts[Math.min(k + 2, n)]];
    out.push([0, 1].map((a) => 0.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t * t * t)));
  }
  return out;
};

const vex = {
  wingPivot: null,
  draw(get) {
    const legs = get('legs');
    const limb = '#6a3016';
    leg(legs, [[78, 138], [50, 134], [34, 152]], limb, 7);
    leg(legs, [[80, 152], [56, 160], [46, 180]], limb, 7);
    leg(legs, [[84, 166], [70, 178], [70, 194]], limb, 7);

    const b = get('body');
    const shell = b.body('#b4683a', '#5e2814', '#220c05');

    // the tail: one tapering piece, pinched into segments
    const N = 160, SEGS = 8;
    const line = spine([[108, 140], [132, 106], [139, 68], [126, 34], [99, 21], [72, 31]], N);
    const at = (i) => {
      const t = i / N, [x, y] = line[i];
      const [ax, ay] = line[Math.max(i - 1, 0)], [bx, by] = line[Math.min(i + 1, N)];
      const len = Math.hypot(bx - ax, by - ay), tx = (bx - ax) / len, ty = (by - ay) / len;
      const r = (20 - 8 * t) * (0.78 + 0.3 * Math.sqrt(Math.abs(Math.sin(Math.PI * t * SEGS))));
      return { x, y, tx, ty, nx: -ty, ny: tx, r };
    };
    const xy = (x, y) => `${x.toFixed(1)} ${y.toFixed(1)}`;
    const all = Array.from({ length: N + 1 }, (_, i) => at(i));
    const left = all.map((p) => xy(p.x + p.nx * p.r, p.y + p.ny * p.r));
    const right = all.map((p) => xy(p.x - p.nx * p.r, p.y - p.ny * p.r)).reverse();
    b.path(`M${left.join(' L')} L${right.join(' L')} Z`, shell, { sw: 3.2 });
    for (let s = 1; s < SEGS; s++) {
      const p = at(Math.round((s / SEGS) * N)), k = p.r * 0.92;
      b.line(`M${xy(p.x + p.nx * k, p.y + p.ny * k)} Q${xy(p.x + p.tx * 8, p.y + p.ty * 8)} ${xy(p.x - p.nx * k, p.y - p.ny * k)}`, INK, 2.8);
    }
    // a glint down the outside of each segment
    for (let s = 0; s < SEGS; s++) {
      const a = at(Math.round(((s + 0.28) / SEGS) * N)), m = at(Math.round(((s + 0.5) / SEGS) * N)), z = at(Math.round(((s + 0.72) / SEGS) * N));
      const off = (p) => xy(p.x - p.nx * p.r * 0.5, p.y - p.ny * p.r * 0.5);
      b.line(`M${off(a)} Q${off(m)} ${off(z)}`, '#ffb04a', 3.2, { op: 0.85 });
    }

    // abdomen under the head
    b.path('M70 144 Q70 186 100 192 Q130 186 130 144 Z', shell, { sw: 3 });
    for (const y of [162, 175]) b.line(`M75 ${y} Q100 ${y + 9} 125 ${y}`, INK, 2.8);

    const top = get('top');
    // venom sac under a dark cap, with the hooked stinger and its drop, as painted
    top.circ(62, 46, 34, top.grad('radial', [[0, '#d4ff3a', 0.6], [1, '#d4ff3a', 0]], 'cx="0.5" cy="0.5" r="0.5"'), { stroke: 'none' });
    top.ell(61, 44, 21, 21, top.body('#fbffb0', '#b6e618', '#4c7a06'), { sw: 3 });
    top.path('M40 45 Q37 20 62 20 Q84 19 85 40 Q78 34 73 44 Q67 33 59 45 Q51 35 40 45 Z', top.body('#b4683a', '#5e2814', '#220c05'), { sw: 3 });
    top.line('M48 30 Q58 24 70 26', '#ffb04a', 3, { op: 0.85 });
    top.shine(51, 51, 4, 6.5, 30, 0.7);
    const barb = top.grad('linear', [[0, '#8aa818'], [1, '#26340a']], 'x1="0" y1="0" x2="1" y2="1"');
    top.path('M62 55 Q46 66 52 74 Q58 82 75 83 Q62 75 64 70 Q66 64 72 60 Q68 54 62 55 Z', barb, { sw: 2.6 });
    top.path('M77 85 Q84 94 77 98 Q70 94 77 85 Z', '#d4ff3a', { sw: 1.8 });

    // pincers, held up on each side
    const claw = top.body('#b4683a', '#5e2814', '#220c05');
    sym(top, () => {
      top.line('M76 142 L50 154 L36 136', INK, 15);
      top.line('M76 142 L50 154 L36 136', limb, 9);
      top.add('<g transform="translate(0 10) translate(32 104) scale(0.92) translate(-32 -104)">');
      top.path('M36 136 Q8 134 6 106 Q6 82 26 70 Q21 90 31 100 Q35 84 49 78 Q64 96 58 116 Q54 134 36 136 Z', claw, { sw: 3.2 });
      top.line('M15 116 Q11 100 17 88', '#ffb04a', 3, { op: 0.85 });
      top.add('</g>');
    });

    // the face: sculpted brow ridges, slit eyes, a small frown with two fangs
    top.path('M66 134 Q66 102 100 100 Q134 102 134 134 Q132 164 100 168 Q68 164 66 134 Z', top.body('#c47c46', '#6c3018', '#2a1008'), { sw: 3.2 });
    top.shine(80, 111, 9, 5, -30, 0.35);
    top.line('M100 103 L100 122', '#2a1008', 2.6);
    const glow = top.grad('radial', [[0, '#fbffc0'], [0.55, '#e4f426'], [1, '#7a9408']], 'cx="0.5" cy="0.5" r="0.6"');
    sym(top, () => {
      top.path('M104 134 Q107 118 129 117 Q128 138 115 140 Q106 140 104 134 Z', glow, { sw: 2.6 });
      top.ell(115.5, 129, 2.8, 8.5, '#141604', { stroke: 'none', rot: 20 });
      top.circ(120.5, 123.5, 2.2, '#fff', { stroke: 'none' });
      top.path('M101 126 Q106 108 135 104 L134 119 Q116 119 103 135 Z', '#7c3a1a', { sw: 2.8 });
      top.line('M106 118 Q116 109 131 108', '#ffb04a', 2.6, { op: 0.85 });
    });
    top.line('M87 154 Q100 146 113 154', INK, 3.4);
    sym(top, () => top.path('M106 151 Q112 149 112 153 Q111 159 108 162 Q109 156 106 151 Z', '#fff2d8', { sw: 1.6 }));
  },
};

// ---------------------------------------------------------------- QUEEN BEE
const queen = {
  wingPivot: [100, 94],
  draw(get) {
    const legs = get('legs');
    leg(legs, [[78, 96], [60, 90], [52, 102]], '#7a3c14', 5.5);

    const w = get('backwings');
    const look = { tint: '#ffe49a', vein: '#dc9c28', edge: '#fff6d8', spread: 0.38 };
    wing(w, 84, 98, 28, 148, 36, look);
    wing(w, 116, 98, 172, 148, 36, look);
    wing(w, 82, 90, 8, 62, 48, look);
    wing(w, 118, 90, 192, 62, 48, look);

    const b = get('body');
    // red cape with a white trim
    const cape = 'M74 96 Q58 128 46 176 Q64 170 74 186 Q88 176 100 190 Q112 176 126 186 Q136 170 154 176 Q142 128 126 96 Z';
    b.path(cape, 'none', { sw: 10 });
    b.path(cape, b.grad('linear', [[0, '#f2662c'], [1, '#b82a14']], 'x1="0" y1="0" x2="0" y2="1"'), { stroke: '#fff0d0', sw: 5.5 });
    const amber = b.body('#fff08a', '#ffbe1c', '#d87c0a');
    b.path('M94 184 L100 198 L106 184 Z', '#4a2408', { sw: 2.4 });
    b.ell(100, 147, 29, 39, amber);
    stripes(b, 100, 147, 29, 39, [[132, 13], [159, 13]], '#6e380e');
    b.shine(87, 133, 5, 13, -18, 0.45);

    const top = get('top');
    // white ruff with a red jewel
    fuzz(top, 100, 100, 27, 12, 10, 14, '#fff8e8');
    top.ell(100, 100, 29, 13, '#fff8e8', { stroke: 'none' });
    top.circ(100, 109, 9, '#ffc93a', { sw: 2.4 });
    top.circ(100, 109, 5.6, '#e42c24', { stroke: 'none' });
    top.circ(98, 107, 1.8, '#fff', { stroke: 'none' });
    antenna(top, [[78, 46], [58, 30], [44, 34]], '#5a2c0c', 4, 6, '#6a3410');
    top.ell(100, 68, 32, 29, top.body('#fff39a', '#ffc927', '#ee9a0c'));
    sym(top, () => eye(top, 115, 68, 11.5, 13.5, 1, true));
    brows(top, 49, 15, 8, '#8a4a10');
    top.ell(100, 81, 2.8, 2, '#8a4a10', { stroke: 'none' });
    smile(top, 86, 7);
    // gold crown set with red jewels
    const gold = top.body('#fff6a8', '#ffc42c', '#b87406');
    top.path('M76 47 L70 16 L86 29 L100 4 L114 29 L130 16 L124 47 Q100 38 76 47 Z', gold, { sw: 2.6 });
    for (const [x, y] of [[70, 15], [100, 5], [130, 15]]) top.circ(x, y, 3.8, '#ffe070', { sw: 1.6 });
    top.path('M100 19 L107 30 L100 39 L93 30 Z', '#e42c24', { sw: 1.8 });
    top.circ(83, 36, 3.6, '#e42c24', { sw: 1.4 });
    top.circ(117, 36, 3.6, '#e42c24', { sw: 1.4 });
    top.circ(97.5, 27, 1.6, '#fff', { stroke: 'none' });
  },
};

// ---------------------------------------------------------------- MONARCH (butterfly)
const monarch = {
  wingPivot: [100, 100],
  draw(get) {
    const legs = get('legs');
    leg(legs, [[92, 94], [80, 92], [78, 106]], '#3a2010', 4);

    const w = get('backwings');
    const orange = w.grad('radial', [[0, '#ffd23c'], [0.55, '#ff9414'], [1, '#e8620a']], 'cx="0.25" cy="0.45" r="0.85"');
    const dark = '#3a1c0a';
    sym(w, () => {
      // hindwing
      w.path('M103 104 Q152 98 170 128 Q178 164 148 180 Q114 184 103 116 Z', dark, { sw: 2.6 });
      w.path('M106 109 Q146 106 160 130 Q164 156 143 166 Q121 166 106 117 Z', orange, { stroke: 'none' });
      w.line('M106 112 L157 126 M106 114 L156 152 M106 116 L134 165', dark, 3.2);
      // forewing
      w.path('M103 92 Q118 34 180 18 Q202 22 196 52 Q184 94 154 106 Q124 112 103 104 Z', dark, { sw: 2.6 });
      w.path('M108 93 Q122 48 172 31 Q185 33 182 51 Q172 84 147 96 Q125 102 108 100 Z', orange, { stroke: 'none' });
      w.line('M108 95 Q138 68 178 36 M108 98 Q146 82 180 58 M109 101 L160 94 M132 72 Q138 54 148 42', dark, 3.2);
      for (const [x, y, r] of [[178, 25, 3.8], [190, 35, 3.4], [190, 48, 3], [185, 63, 3], [178, 77, 3], [168, 91, 2.8], [156, 100, 2.6], [164, 26, 2.8], [150, 33, 2.4], [168, 130, 3], [170, 145, 3], [164, 159, 3], [153, 171, 3], [139, 175, 2.8], [126, 169, 2.4]]) {
        w.circ(x, y, r, '#fff6d8', { stroke: 'none' });
      }
    });

    const b = get('body');
    const brown = b.body('#8a5630', '#4e2a12', '#261206');
    b.ell(100, 142, 10.5, 34, brown);
    b.line('M91 140 Q100 144 109 140 M91 154 Q100 158 109 154', '#1e0e04', 2);
    b.ell(100, 106, 15, 20, brown);
    for (const [x, y, r] of [[94, 102, 3.4], [106, 108, 3.4], [96, 118, 2.6], [105, 96, 2.2], [100, 130, 2.2]]) b.circ(x, y, r, '#fff0c8', { stroke: 'none' });

    const top = get('top');
    sym(top, () => top.line('M112 46 Q122 18 142 12 Q158 9 156 23 Q154 31 146 26', '#4e2408', 4));
    top.ell(100, 67, 31, 29, top.body('#d08a4c', '#9c5a28', '#5e3010'));
    top.shine(84, 48, 8, 4, -28, 0.35);
    sym(top, () => eye(top, 114, 64, 12, 14.5, 1, true));
    top.ell(100, 78, 3, 2.2, '#4e2408', { stroke: 'none' });
    // open happy smile
    top.path('M90 82 Q100 85 110 82 Q108 94 100 94 Q92 94 90 82 Z', '#5a1c10', { sw: 2.2 });
    top.path('M94 90 Q100 86 106 90 Q104 93 100 93 Q96 93 94 90 Z', '#ff7a6a', { stroke: 'none' });
  },
};

// ---------------------------------------------------------------- BREWSTER (rhino beetle barman)
// His brewery: a great barrel with a window in it, and him inside behind the counter. Kept plain on
// purpose, so that at match size the shop, the fedora and the cigar are all that has to read.
// The cigar's ember is at (64, 126): Hero draws the smoke rising from there.
const HIDE = ['#c05a2a', '#842c14', '#3c1008'];
// The fedora after banners/brewster.webp, set on his head in the window.
const fedora = (L, band = '#d02a1e', trim = INK) => {
  const felt = L.body('#5a6274', '#2e323f', '#15171f');
  L.add('<g transform="translate(103 92) scale(0.68) rotate(5) translate(-115 -52)">');
  L.path('M86 40 Q84 12 96 6 Q106 10 114 9 Q124 5 136 8 Q148 16 146 40 Z', felt, { sw: 3.6 });
  L.line('M115 11 Q112 18 115 24', '#101218', 3.4);
  L.path('M85 28 Q116 38 147 28 L146 41 Q116 49 86 41 Z', band, { sw: 2.4, stroke: trim });
  L.path('M58 42 Q68 34 86 39 Q116 47 146 39 Q164 33 172 41 Q166 57 115 56 Q70 56 58 42 Z', felt, { sw: 3.6 });
  L.add('</g>');
};
const smallMug = (L, x, y, s = 1) => {
  L.add(`<g transform="translate(${x} ${y}) scale(${s})">`);
  L.line('M6 -3 q8 0 7 6 q-1 6 -8 5', INK, 5.5);
  L.line('M6 -3 q8 0 7 6 q-1 6 -8 5', '#e8f4f4', 2.4);
  L.path('M-8 -7 L8 -7 L7 11 Q0 13 -7 11 Z', '#f0a020', { sw: 2.2 });
  for (const [dx, dy, r] of [[-5, -8, 4.5], [1, -10, 5.5], [6, -7, 4]]) L.circ(dx, dy, r, '#fff4d8', { sw: 1.6 });
  L.add('</g>');
};
// A barrel on its end, hoops and all.
const cask = (L, x, y, s = 1) => {
  const wood = L.grad('linear', [[0, '#7a4418'], [0.4, '#c88440'], [1, '#64340e']], 'x1="0" y1="0" x2="1" y2="0"');
  L.add(`<g transform="translate(${x} ${y}) scale(${s})">`);
  L.path('M-13 -18 Q0 -23 13 -18 Q21 0 13 18 Q0 23 -13 18 Q-21 0 -13 -18 Z', wood, { sw: 2.6 });
  L.line('M-17 -9 Q0 -5 17 -9 M-17 9 Q0 13 17 9', '#3a3440', 4);
  L.add('</g>');
};
const brewster = {
  wingPivot: null,
  draw(get) {
    const b = get('body');
    const wood = b.grad('linear', [[0, '#7a4418'], [0.35, '#c88440'], [0.7, '#a4602a'], [1, '#5c3010']], 'x1="0" y1="0" x2="1" y2="0"');
    b.path('M50 42 Q100 22 150 42 Q182 112 154 184 Q100 200 46 184 Q18 112 50 42 Z', wood, { sw: 3.4 });
    b.line('M70 36 Q52 112 66 190 M130 36 Q148 112 134 190 M100 160 L100 191', '#6a3810', 2.4, { op: 0.8 });
    b.line('M42 57 Q100 40 158 57 M40 168 Q100 188 160 168', INK, 11);
    b.line('M42 57 Q100 40 158 57 M40 168 Q100 188 160 168', '#5c5866', 6.5);
    const window = 'M52 150 L52 102 Q54 60 100 60 Q146 60 148 102 L148 150 Z';
    b.path(window, b.grad('radial', [[0, '#a4601c'], [1, '#2a1206']], 'cx="0.5" cy="0.6" r="0.75"'), { stroke: INK, sw: 10 });
    b.path(window, 'none', { stroke: '#e8ae62', sw: 4.5 });

    // him, in the window
    const him = get('arms');
    const green = him.grad('linear', [[0, '#3c7058'], [1, '#1a382e']], 'x1="0" y1="0" x2="0" y2="1"');
    him.path('M62 150 Q64 122 88 117 L112 117 Q136 122 138 150 Z', green, { sw: 2.8 });
    him.path('M87 118 L100 142 L113 118 Z', '#f6e8cc', { sw: 2.2 });
    const hide = him.body(...HIDE);
    him.path('M74 102 Q73 80 101 80 Q128 81 127 104 Q125 124 112 129 Q101 134 90 130 Q75 124 74 102 Z', hide, { sw: 2.8 });
    // narrowed eyes, brows drawn down to the middle
    for (const [x, side] of [[87, -1], [115, 1]]) {
      him.ell(x, 103, 8.5, 5.5, '#fff6e4', { sw: 2 });
      him.circ(x - side, 103.5, 3.8, '#3a1606', { stroke: null });
      him.circ(x - side + 1.4, 102, 1.1, '#fff', { stroke: null });
      him.line(`M${x + side * 11} 94 L${x - side * 10} 101`, '#280a04', 5.5);
    }
    him.line('M94 126 Q104 121 116 125', INK, 3);
    // the cigar
    him.path('M97 116 L64 122 L65 132 L99 125 Z', '#8a4e24', { sw: 2.4 });
    him.line('M84 119 L86 128', '#e8b860', 2.8);
    him.ell(64, 127, 4.5, 6, '#ff6a1a', { sw: 1.8 });
    him.circ(63, 126, 2.2, '#ffd45e', { stroke: null });
    // tie under the chin
    him.path('M101 137 L88 131 L88 144 Z M101 137 L114 131 L114 144 Z', '#1c181c', { sw: 2 });
    fedora(him);
    // the horn, up from his nose past the brim
    const horn = him.grad('linear', [[0, '#b0421e'], [1, '#4a1208']], 'x1="0" y1="1" x2="0" y2="0"');
    him.path('M98 116 Q94 104 96 92 Q95 78 80 68 Q104 68 108 86 Q109 94 106 101 Q105 108 111 113 Q105 120 98 116 Z', horn, { sw: 2.6 });
    him.line('M101 110 Q99 100 101 90 Q100 79 90 73', '#f09060', 2, { op: 0.8 });

    // the counter in front of him, a full one on it, and the sign over the door
    const top = get('top');
    const plank = top.grad('linear', [[0, '#e8ae62'], [1, '#8a5020']], 'x1="0" y1="0" x2="0" y2="1"');
    top.path('M38 145 L162 145 L166 160 L34 160 Z', plank, { sw: 3 });
    const claws = top.body(...HIDE);
    for (const x of [68, 112]) {
      top.ell(x, 145, 10, 7, claws, { sw: 2.4 });
      top.line(`M${x - 3} 147 l0 5 M${x + 4} 147 l0 5`, INK, 2);
    }
    smallMug(top, 138, 134, 1.15);
    top.circ(100, 27, 19, '#fff1d0', { sw: 3 });
    top.circ(100, 27, 15.5, 'none', { stroke: '#a4602a', sw: 2.6 });
    smallMug(top, 98, 29, 1.05);
  },
  stages: [
    // Level 10: business is good: a second cask outside
    {
      level: 10,
      draw(get) { cask(get('top'), 170, 170, 1.15); },
    },
    // Level 20: the house is his: a gold band on the hat and a gilded sign
    {
      level: 20,
      draw(get) {
        fedora(get('arms'), '#ffd23f', '#8a5c08');
        const him = get('arms');
        const horn = him.grad('linear', [[0, '#b0421e'], [1, '#4a1208']], 'x1="0" y1="1" x2="0" y2="0"');
        him.path('M98 116 Q94 104 96 92 Q95 78 80 68 Q104 68 108 86 Q109 94 106 101 Q105 108 111 113 Q105 120 98 116 Z', horn, { sw: 2.6 });
        him.line('M101 110 Q99 100 101 90 Q100 79 90 73', '#f09060', 2, { op: 0.8 });
        const top = get('top');
        top.circ(100, 27, 19, 'none', { stroke: '#ffd23f', sw: 4.5 });
        for (const [x, y, r] of [[128, 16, 7], [72, 30, 5]]) {
          top.path(`M${x} ${y - r} L${x + r * 0.28} ${y - r * 0.28} L${x + r} ${y} L${x + r * 0.28} ${y + r * 0.28} L${x} ${y + r} L${x - r * 0.28} ${y + r * 0.28} L${x - r} ${y} L${x - r * 0.28} ${y - r * 0.28} Z`, '#fff6b0', { sw: 1, stroke: '#c8932a' });
        }
      },
    },
  ],
};

// ---------------------------------------------------------------- SILK (golden garden spider)
// After banner-silk: plump gold abdomen with brown chevrons, a small orange head with two big eyes, a teal
// scarf, eight banded legs (four a side, so they can be counted), and a glinting silk thread at the back.
// A banded leg: ink outline, gold core, brown dashes across it.
const bandLeg = (L, pts, w) => {
  const d = 'M' + pts.map(([x, y]) => `${x} ${y}`).join(' L');
  const side = (p) => p.map(([x, y]) => [200 - x, y]);
  for (const p of [pts, side(pts)]) {
    const dd = 'M' + p.map(([x, y]) => `${x} ${y}`).join(' L');
    L.line(dd, INK, w + 3);
    L.line(dd, '#f0b43a', w);
    L.add(`<path d="${dd}" fill="none" stroke="#6a3412" stroke-width="${w}" stroke-dasharray="6 9" stroke-dashoffset="-3" stroke-linecap="butt" stroke-linejoin="round"/>`);
  }
  return d;
};
const silk = {
  wingPivot: null,
  draw(get) {
    const legs = get('legs');
    bandLeg(legs, [[88, 98], [66, 70], [52, 52], [36, 50]], 6.5);
    bandLeg(legs, [[86, 106], [58, 92], [38, 78], [22, 84]], 6.5);
    bandLeg(legs, [[86, 114], [56, 124], [38, 142], [26, 166]], 6.5);
    bandLeg(legs, [[90, 122], [70, 150], [62, 172], [52, 190]], 6.5);

    const b = get('body');
    // silk thread curling off the spinnerets
    b.line('M100 191 Q92 197 101 199 Q111 198 106 193', '#ffffff', 2.4, { op: 0.9 });
    // abdomen: gold with brown chevrons and cream spots, clipped to the shape
    const gold = b.body('#ffe98a', '#f4b834', '#b8740c');
    b.ell(100, 150, 38, 42, gold);
    const clip = b.clip('M62 150 a38 42 0 1 0 76 0 a38 42 0 1 0 -76 0');
    b.add(`<g clip-path="${clip}">${[118, 142, 166].map((y) => `<path d="M58 ${y} L100 ${y - 14} L142 ${y} L142 ${y + 11} L100 ${y - 3} L58 ${y + 11} Z" fill="#6a3412"/>`).join('')}</g>`);
    for (const [x, y] of [[100, 134], [100, 158], [100, 180]]) b.circ(x, y, 3.6, '#fff1c8', { stroke: null });
    b.ell(100, 150, 38, 42, 'none');
    b.shine(80, 128, 6, 14, -16, 0.45);
    b.ell(100, 108, 21, 17, b.body('#ffc860', '#d8861c', '#8a4a10'));

    const top = get('top');
    // head: small, orange-gold, two big friendly eyes
    top.ell(100, 70, 31, 28, top.body('#ffd070', '#ec9a2c', '#a85a12'));
    top.shine(82, 50, 9, 4.5, -28, 0.5);
    top.line('M96 44 l-2 -5 M104 44 l2 -5', '#a85a12', 2.2);
    sym(top, () => eye(top, 116, 68, 13, 15.5, 1, true));
    brows(top, 46, 17, 8, '#6a3412');
    top.ell(100, 83, 3, 2.2, '#8a4a10', { stroke: 'none' });
    smile(top, 88, 8);
    // teal scarf, knotted at one side with a long tail
    top.path('M70 94 Q100 120 130 94 L134 104 Q100 134 66 104 Z', '#1fa294', { sw: 2.6 });
    top.line('M76 106 Q100 122 124 106', '#66d8c4', 2.4);
    top.path('M130 100 Q158 96 178 118 Q160 114 160 126 Q146 112 132 112 Z', '#1fa294', { sw: 2.4 });
    top.circ(130, 104, 7.5, '#34baa8', { sw: 2.4 });
  },
};

// ---------------------------------------------------------------- ROLO (dung beetle)
// After banner-rolo: olive-brown shell with a copper sheen, a tan work cap, a good-natured grin, and the
// great ball of clay is his projectile, so it is not part of the sprite.
const rolo = {
  wingPivot: null,
  draw(get) {
    const legs = get('legs');
    const limb = '#5e3a1c';
    leg(legs, [[58, 146], [34, 152], [24, 176]], limb, 9);
    leg(legs, [[64, 168], [44, 180], [46, 198]], limb, 9);
    sym(legs, () => { for (const [x, y] of [[176, 176], [154, 198]]) legs.circ(x, y, 4.5, '#3a2210', { sw: 1.6 }); });

    const b = get('body');
    const shell = b.body('#b8b462', '#6e6e30', '#33361a');
    b.ell(100, 152, 47, 40, shell);
    b.line('M100 114 L100 191', INK, 3);
    sym(b, () => b.line('M140 132 Q146 160 124 182', '#f0b060', 3.2, { op: 0.75 }));
    b.shine(76, 138, 9, 18, -18, 0.4);
    b.ell(100, 120, 40, 18, b.body('#c4824a', '#8a5226', '#4a2a10'));

    const top = get('top');
    // forelegs held out ready to shove
    sym(top, () => {
      top.line('M72 124 Q40 112 42 82', INK, 13);
      top.line('M72 124 Q40 112 42 82', limb, 9);
      top.circ(42, 80, 5.5, '#3a2210', { sw: 1.8 });
    });
    // shovel head with a ridged horn at each side
    sym(top, () => top.path('M126 100 Q142 92 140 76 Q134 88 124 90 Z', '#8a5226', { sw: 2.2 }));
    top.ell(100, 102, 33, 26, top.body('#e0a064', '#a8683a', '#5e3414'));
    top.shine(82, 90, 9, 4, -28, 0.4);
    sym(top, () => eye(top, 117, 104, 11.5, 12.5, 1));
    top.ell(100, 112, 3.2, 2.2, '#4a2408', { stroke: 'none' });
    smile(top, 118, 10);
    // determined brows, and the work cap pulled low over them
    sym(top, () => top.path('M106 94 Q118 88 132 92 L132 97 Q118 94 108 100 Z', '#3a1c08', { sw: 1.8 }));
    const felt = top.body('#e8d49c', '#bfa468', '#7a6234');
    top.path('M66 92 Q66 66 100 64 Q134 66 134 92 Q100 84 66 92 Z', felt, { sw: 2.8 });
    top.path('M76 70 Q100 56 124 70 Q100 62 76 70 Z', '#f6ecc4', { stroke: 'none', op: 0.7 });
    top.line('M100 66 L100 84', '#7a6234', 2);
    top.path('M80 66 Q100 52 120 66 Q100 60 80 66 Z', felt, { sw: 2.4 });
    top.line('M84 78 Q100 72 116 78', '#7a6234', 1.8, { op: 0.8 });
    // without the ball he sits low in the box: bring him up to the middle
    for (const n of ['legs', 'body', 'top']) { const L = get(n); L.parts = ['<g transform="translate(100 100) scale(1.12) translate(-100 -130)">', ...L.parts, '</g>']; }
  },
};

// ---------------------------------------------------------------- DOT (ladybug guardian)
// After banner-dot: glossy coral shell opened a little over clear wings, seven black spots, a black head
// with white cheeks and a golden face, gold-tipped antennae, and a gold charm on a chain.
const dot = {
  wingPivot: [100, 124],
  draw(get) {
    const legs = get('legs');
    leg(legs, [[78, 112], [56, 104], [46, 120]], '#1a1410', 6);
    leg(legs, [[74, 136], [48, 138], [40, 158]], '#1a1410', 6);
    leg(legs, [[78, 162], [56, 170], [52, 190]], '#1a1410', 6);

    const w = get('backwings');
    const look = { tint: '#fff0c8', vein: '#d8a840', edge: '#fffaf0', spread: 0.38 };
    wing(w, 84, 132, 14, 166, 36, look);
    wing(w, 116, 132, 186, 166, 36, look);

    const b = get('body');
    const red = b.body('#ff8a60', '#e03a24', '#8a1408');
    // two shell halves with a dark gap between them
    sym(b, () => b.path('M104 112 Q152 110 152 152 Q150 192 104 192 Z', red, { sw: 3 }));
    b.line('M103 116 L103 190', '#1a1410', 3);
    sym(b, () => b.line('M142 128 Q148 152 134 178', '#ffc8a0', 3.4, { op: 0.75 }));
    sym(b, () => { for (const [x, y, r] of [[126, 132, 8], [132, 160, 8.5], [118, 180, 6.5]]) b.circ(x, y, r, '#1a1410', { stroke: null }); });
    b.circ(100, 114, 6, '#1a1410', { stroke: null });
    // the black collar under the head, with white corners
    b.ell(100, 108, 32, 15, b.body('#4a4038', '#1c1612', '#0a0806'));
    sym(b, () => b.ell(124, 104, 9, 6, '#fffaf0', { sw: 1.8, rot: 20 }));

    const top = get('top');
    antenna(top, [[84, 44], [72, 22], [58, 16]], '#1a1410', 4, 6.5, '#f6c030');
    // head: black with white cheeks and a golden face
    top.ell(100, 68, 33, 29, top.body('#4a4038', '#1c1612', '#0a0806'));
    sym(top, () => top.ell(126, 68, 8, 11, '#fffaf0', { sw: 1.8 }));
    top.ell(100, 74, 26, 22, top.body('#ffe298', '#f4b440', '#c47a14'), { sw: 2.4 });
    top.shine(86, 60, 8, 4, -28, 0.5);
    sym(top, () => eye(top, 114, 70, 11.5, 13, 1));
    // strong, steady brows
    sym(top, () => top.path('M104 56 Q116 50 128 58 L128 64 Q116 58 106 63 Z', '#1a1410', { sw: 1.8 }));
    top.ell(100, 83, 3, 2.2, '#8a4a10', { stroke: 'none' });
    smile(top, 89, 8);
    // gold charm on its chain
    top.line('M72 96 Q100 116 128 96', '#d8a020', 2);
    top.circ(100, 108, 9, top.body('#fff6a8', '#f6c428', '#a86c06'), { sw: 2.4 });
    top.circ(100, 108, 5, 'none', { stroke: '#a86c06', sw: 1.6 });
    top.shine(97, 105, 2.4, 1.8, -30, 0.9);
  },
};

module.exports = { honey, stag, luna, vex, queen, monarch, brewster, silk, rolo, dot };
