// Shared helpers for drawing the tower bugs as layered SVG (top-down, facing up, 200x200 box, centre 100,100).
'use strict';

const INK = '#3a2410';
let uid = 0;
const nid = () => 'g' + (uid++);

class Layer {
  constructor(name) { this.name = name; this.defs = []; this.parts = []; }
  // gradient: type 'linear' | 'radial'. stops: [[offset, color, opacity?], ...]. attrs: extra attributes.
  grad(type, stops, attrs = '') {
    const i = nid();
    const st = stops.map(([o, c, a]) => `<stop offset="${o}" stop-color="${c}"${a != null ? ` stop-opacity="${a}"` : ''}/>`).join('');
    this.defs.push(`<${type}Gradient id="${i}" ${attrs}>${st}</${type}Gradient>`);
    return `url(#${i})`;
  }
  // soft body gradient lit from the top left
  body(light, mid, dark) {
    return this.grad('radial', [[0, light], [0.55, mid], [1, dark]], 'cx="0.35" cy="0.28" r="0.85"');
  }
  clip(d) {
    const i = nid();
    this.defs.push(`<clipPath id="${i}"><path d="${d}"/></clipPath>`);
    return `url(#${i})`;
  }
  add(s) { this.parts.push(s); return this; }
  // shapes
  ell(cx, cy, rx, ry, fill, o = {}) {
    return this.add(`<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${fill}"${st(o)}${o.rot ? ` transform="rotate(${o.rot} ${cx} ${cy})"` : ''}/>`);
  }
  circ(cx, cy, r, fill, o = {}) { return this.ell(cx, cy, r, r, fill, o); }
  path(d, fill, o = {}) { return this.add(`<path d="${d}" fill="${fill}"${st(o)}/>`); }
  line(d, color, w, o = {}) {
    return this.add(`<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"${o.op != null ? ` opacity="${o.op}"` : ''}/>`);
  }
  // highlight blob
  shine(cx, cy, rx, ry, rot = 0, op = 0.4) {
    return this.add(`<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="#fff" opacity="${op}" transform="rotate(${rot} ${cx} ${cy})"/>`);
  }
  // big friendly eye (white, dark pupil looking up, highlight)
  eye(cx, cy, rx, ry = rx, o = {}) {
    const white = o.white || '#fffdf3';
    this.ell(cx, cy, rx, ry, white, { stroke: INK, sw: o.sw || 2 });
    this.ell(cx, cy - ry * 0.18, rx * 0.58, ry * 0.62, o.pupil || '#2a1a0c');
    this.circ(cx - rx * 0.2, cy - ry * 0.42, rx * 0.2, '#fff');
    return this;
  }
  svg() {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="400" height="400"><defs>${this.defs.join('')}</defs>${this.parts.join('')}</svg>`;
  }
}

function st(o) {
  let s = '';
  if (o.stroke === null || o.noStroke === true) { /* no outline */ }
  else if (o.stroke !== undefined) s += ` stroke="${o.stroke}" stroke-width="${o.sw || 2.5}" stroke-linejoin="round" stroke-linecap="round"`;
  else s += ` stroke="${INK}" stroke-width="${o.sw || 2.5}" stroke-linejoin="round" stroke-linecap="round"`;
  if (o.op != null) s += ` opacity="${o.op}"`;
  return s;
}

// A leg as a polyline through points, drawn thick with a lighter core. mirror=true also draws the mirrored leg.
function leg(L, pts, color, w, mirror = true) {
  const d = (p) => 'M' + p.map(([x, y]) => `${x} ${y}`).join(' L');
  const m = (p) => p.map(([x, y]) => [200 - x, y]);
  for (const p of mirror ? [pts, m(pts)] : [pts]) {
    L.line(d(p), INK, w + 3);
    L.line(d(p), color, w);
  }
}

function antenna(L, pts, color, w, tipR, tipColor, mirror = true) {
  const d = (p) => 'M' + p.map(([x, y]) => `${x} ${y}`).join(' L');
  const m = (p) => p.map(([x, y]) => [200 - x, y]);
  for (const p of mirror ? [pts, m(pts)] : [pts]) {
    L.line(d(p), color, w);
    const t = p[p.length - 1];
    if (tipR) L.circ(t[0], t[1], tipR, tipColor, { sw: 1.8 });
  }
}

// translucent insect wing with veins, base at (bx,by), tip at (tx,ty), width w. side mirrors across x=100.
function wing(L, bx, by, tx, ty, w, o = {}) {
  const cx = (bx + tx) / 2, cy = (by + ty) / 2;
  const len = Math.hypot(tx - bx, ty - by);
  const ang = (Math.atan2(ty - by, tx - bx) * 180) / Math.PI;
  const fill = o.fill || L.grad('linear', [[0, '#ffffff', 0.75], [1, o.tint || '#cfeff2', 0.35]], 'x1="0" y1="0" x2="1" y2="1"');
  let s = `<g transform="rotate(${ang} ${cx} ${cy})">`;
  s += `<ellipse cx="${cx}" cy="${cy}" rx="${len / 2}" ry="${w / 2}" fill="${fill}" stroke="${o.edge || '#ffffff'}" stroke-width="1.6" stroke-opacity="0.9"/>`;
  const vc = o.vein || '#b98a2e';
  const spread = o.spread || 1; // under 1 keeps the veins inside a wide wing
  for (let i = -2; i <= 2; i++) {
    s += `<path d="M${cx - len / 2 + 4} ${cy} Q${cx} ${cy + i * (w / 5) * spread} ${cx + len / 2 - 5} ${cy + i * (w / 3.2) * spread}" fill="none" stroke="${vc}" stroke-width="0.9" opacity="0.55"/>`;
  }
  s += `<ellipse cx="${cx - len * 0.18}" cy="${cy - w * 0.18}" rx="${len * 0.2}" ry="${w * 0.12}" fill="#fff" opacity="0.5"/>`;
  s += '</g>';
  L.add(s);
}

const mx = (x) => 200 - x;

// ---- small shapes shared by the upgrade parts
const poly = (L, pts, fill, o) => L.path('M' + pts.map(([x, y]) => `${x.toFixed(1)} ${y.toFixed(1)}`).join(' L') + ' Z', fill, o);
// n-pointed star
function star(L, x, y, r, fill, o = {}, n = 5, inner = 0.45, turn = 0) {
  const pts = [];
  for (let i = 0; i < n * 2; i++) {
    const a = (i / (n * 2)) * Math.PI * 2 - Math.PI / 2 + turn, rr = i % 2 ? r * inner : r;
    pts.push([x + Math.cos(a) * rr, y + Math.sin(a) * rr]);
  }
  return poly(L, pts, fill, { sw: 1.6, ...o });
}
const diamond = (L, x, y, w, h, fill, o = {}) => poly(L, [[x, y - h], [x + w, y], [x, y + h], [x - w, y]], fill, { sw: 1.8, ...o });
// flame pointing along `turn` degrees (0 = up)
function flame(L, x, y, s, turn = 0, outer = '#ff6a1a', inner = '#ffd23f') {
  L.add(`<g transform="translate(${x} ${y}) rotate(${turn}) scale(${s})">`);
  L.path('M0 -16 Q10 -4 8 4 Q7 11 0 11 Q-7 11 -8 4 Q-9 -2 -3 -6 Q-3 -1 0 0 Q4 -6 0 -16 Z', outer, { sw: 1.5 / s, stroke: '#8a2a08' });
  L.path('M0 -4 Q5 3 3 6 Q2 9 0 9 Q-3 9 -3 5 Q-3 2 0 -4 Z', inner, { stroke: 'none' });
  L.add('</g>');
  return L;
}
function note(L, x, y, s = 1, fill = '#ffd45e') {
  L.ell(x, y, 6.5 * s, 4.8 * s, fill, { rot: -20, sw: 2 });
  L.line(`M${x + 5.4 * s} ${y - 1.5 * s} L${x + 5.4 * s} ${y - 19 * s} Q${x + 13 * s} ${y - 17 * s} ${x + 11 * s} ${y - 9 * s}`, INK, 2.8 * s);
  return L;
}
function coin(L, x, y, r = 8) {
  L.circ(x, y, r, '#ffd45e', { stroke: '#8a5c08', sw: 2.2 });
  L.circ(x, y, r * 0.55, 'none', { stroke: '#c8932a', sw: 1.4 });
  L.shine(x - r * 0.3, y - r * 0.35, r * 0.25, r * 0.18, -30, 0.9);
  return L;
}
const gold = (L) => L.body('#fff6b0', '#f2c230', '#9a6c08');
const steel = (L) => L.grad('linear', [[0, '#ffffff'], [0.5, '#c4ced6'], [1, '#6f7c88']], 'x1="0" y1="0" x2="1" y2="0"');

// A part's look: named draw slots, each its own layer so the game can z-order and animate it.
function slots() {
  const out = {};
  const get = (name) => out[name] || (out[name] = new Layer(name));
  return { out, get };
}

module.exports = { Layer, INK, leg, antenna, wing, mx, nid, poly, star, diamond, flame, note, coin, gold, steel, slots };
