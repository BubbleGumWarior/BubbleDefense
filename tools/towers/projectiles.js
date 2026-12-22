'use strict';
// Hero projectiles: single-layer art, drawn top-down in the 200x200 box, centre 100,100.
const { slots } = require('./lib');

// Rolo's ball of packed clay, with the pebbles and the clover leaf from his banner.
const roloBall = (get) => {
  const L = get('body');
  const clay = L.grad('radial', [[0, '#d2a272'], [0.6, '#9a6c42'], [1, '#583a1e']], 'cx="0.35" cy="0.3" r="0.85"');
  L.circ(100, 100, 78, clay, { sw: 4.5 });
  for (const [x, y, r] of [[68, 80, 10], [142, 132, 8.5], [134, 66, 7], [78, 132, 7.5], [100, 160, 6]]) {
    L.circ(x, y, r, '#b8a890', { sw: 2.4 });
    L.shine(x - r * 0.3, y - r * 0.3, r * 0.35, r * 0.22, -30, 0.5);
  }
  L.line('M44 96 Q58 112 50 132 M120 40 Q136 54 128 72 M140 140 Q124 150 114 140', '#583a1e', 3, { op: 0.7 });
  L.shine(66, 56, 20, 10, -30, 0.35);
  // a little clover stuck in it
  for (const [dx, dy] of [[-7, -7], [7, -7], [-7, 7], [7, 7]]) L.circ(112 + dx, 104 + dy, 7.5, '#5cb848', { sw: 2 });
  L.line('M112 104 L100 124', '#3a7a28', 3.4);
};

module.exports = { 'rolo-ball': roloBall };
