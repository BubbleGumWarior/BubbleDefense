'use strict';
// Builds the tower art into game/assets/towers: one SVG per draw layer for every bug's base and for
// every tier of each upgrade path, plus manifest.json and a shop icon. Also writes tools/towers/out/.
const fs = require('fs');
const path = require('path');
const { slots } = require('./lib');
const b1 = require('./bugs1');
const b2 = require('./bugs2');
const b3 = require('./bugs3');
const b4 = require('./bugs4');
const b5 = require('./bugs5');
const b6 = require('./bugs6');
const b7 = require('./bugs7');

const BUGS = {
  bee: b1.bee, beetle: b1.beetle, spittlebug: b1.spittlebug, firefly: b2.firefly, dragonfly: b1.dragonfly,
  mosquito: b1.mosquito, cricket: b2.cricket, mantis: b2.mantis, snail: b2.snail, lanternbug: b3.lanternbug,
  assassin: b5.assassin, waterstrider: b6.waterstrider,
  weevil: b4.weevil, tumblebug: b4.tumblebug, atlasmoth: b4.atlasmoth, gardenspider: b4.gardenspider, ladybird: b4.ladybird,
  stinkbug: b7.stinkbug, farmant: b7.farmant, whirligig: b7.whirligig, antlion: b7.antlion, rhinobeetle: b7.rhinobeetle, antnest: b7.antnest,
};
// Draw order, bottom to top. The game animates a layer by its slot name.
const ORDER = ['water', 'trail', 'legs', 'glow', 'tail', 'body', 'skin', 'shell', 'arms', 'wings', 'wingskin', 'back', 'top'];
const SIZE = 240; // texture size in Godot, per side
const TIERS = 6;

const outDir = path.join(__dirname, '..', '..', 'game', 'assets', 'towers');
const layerDir = path.join(outDir, 'layers');
const sheetDir = path.join(__dirname, 'out');
fs.mkdirSync(layerDir, { recursive: true });
fs.mkdirSync(sheetDir, { recursive: true });

const svgDoc = (defs, body, size) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="${size}" height="${size}"><defs>${defs}</defs>${body}</svg>`;

function draw(fn) {
  const { out, get } = slots();
  fn(get);
  for (const name of Object.keys(out)) if (!ORDER.includes(name)) throw new Error(`unknown slot ${name}`);
  return out;
}

const written = new Set();
function save(name, layers) {
  return Object.fromEntries(ORDER.filter((s) => layers[s]).map((slot) => {
    const own = layers[slot].defs.join(''), parts = layers[slot].parts.join('');
    for (const m of parts.matchAll(/url\(#(\w+)\)/g)) if (!own.includes(`id="${m[1]}"`)) throw new Error(`${name}-${slot}: #${m[1]} is defined in another layer`);
    const file = `${name}-${slot}.svg`;
    fs.writeFileSync(path.join(layerDir, file), svgDoc(own, parts, SIZE));
    written.add(file);
    return [slot, file];
  }));
}

// One bug at the given tiers, as layer groups in draw order (for the shop icon and the gallery).
const FAMILY = { wings: 'wings', wingskin: 'wings', arms: 'arms', shell: 'shell', glow: 'glow', legs: 'legs', trail: 'trail' };
function composite(art, tiers) {
  const all = [art.base, ...art.parts.map((p, i) => p[tiers[i]])];
  let defs = '';
  const groups = new Map();
  for (const slot of ORDER) {
    for (const layers of all) {
      const L = layers[slot];
      if (!L) continue;
      defs += L.defs.join('');
      const fam = FAMILY[slot] || 'body';
      groups.set(fam, (groups.get(fam) || '') + L.parts.join(''));
    }
  }
  const body = [...groups].map(([f, s]) => `<g class="layer ${f}" data-layer="${f}">${s}</g>`).join('');
  return { defs, body };
}

const manifest = { order: ORDER, bugs: {} };
const gallery = {};
for (const [bug, def] of Object.entries(BUGS)) {
  const art = { base: draw(def.base), parts: def.parts.map((fn) => Array.from({ length: TIERS + 1 }, (_, t) => draw((get) => fn(t, get)))) };
  manifest.bugs[bug] = {
    wingPivot: def.wingPivot || null,
    base: save(`${bug}-base`, art.base),
    parts: art.parts.map((tiers, p) => tiers.map((layers, t) => save(`${bug}-p${p + 1}t${t}`, layers))),
  };
  const icon = composite(art, [0, 0, 0]);
  fs.writeFileSync(path.join(outDir, `${bug}.svg`), svgDoc(icon.defs, icon.body, SIZE));
  written.add(`${bug}.svg`);
  gallery[bug] = {};
  [['base', [0, 0, 0]], ['p1', [6, 0, 0]], ['p2', [0, 6, 0]], ['p3', [0, 0, 6]]].forEach(([key, tiers]) => {
    gallery[bug][key] = { ...composite(art, tiers), wingPivot: def.wingPivot || null };
  });
}
fs.writeFileSync(path.join(outDir, 'manifest.json'), JSON.stringify(manifest, null, 1));

// Drop art the current generator no longer makes (and Godot's import notes for it).
for (const dir of [outDir, layerDir]) {
  for (const f of fs.readdirSync(dir)) {
    const svg = f.endsWith('.svg') ? f : f.endsWith('.svg.import') ? f.slice(0, -'.import'.length) : null;
    if (svg && !written.has(svg)) fs.unlinkSync(path.join(dir, f));
  }
}

const tpl = fs.readFileSync(path.join(__dirname, 'gallery.template.html'), 'utf8');
fs.writeFileSync(path.join(sheetDir, 'gallery.html'), tpl.replace('/*DATA*/null', () => JSON.stringify(gallery)));
fs.rmSync(path.join(sheetDir, 'sheet.html'), { force: true });
console.log('built', written.size, 'svg files for', Object.keys(BUGS).length, 'bugs');

// ---------------------------------------------------------------- heroes
// One set of layers per hero in game/assets/heroes, its own manifest, and a whole-hero icon.
const HEROES = require('./heroes');
const heroDir = path.join(__dirname, '..', '..', 'game', 'assets', 'heroes');
const HERO_ORDER = ['legs', 'backwings', 'body', 'arms', 'wings', 'top'];
fs.mkdirSync(heroDir, { recursive: true });
const heroes = { order: HERO_ORDER, heroes: {} };
for (const [name, def] of Object.entries(HEROES)) {
  const { out, get } = slots();
  def.draw(get);
  for (const s of Object.keys(out)) if (!HERO_ORDER.includes(s)) throw new Error(`unknown hero slot ${s}`);
  const used = HERO_ORDER.filter((s) => out[s]);
  heroes.heroes[name] = {
    wingPivot: def.wingPivot,
    layers: Object.fromEntries(used.map((slot) => {
      const file = `${name}-${slot}.svg`;
      fs.writeFileSync(path.join(heroDir, file), svgDoc(out[slot].defs.join(''), out[slot].parts.join(''), SIZE));
      return [slot, file];
    })),
  };
  // What a hero puts on over that at later levels, one set of layers each.
  for (const stage of def.stages || []) {
    const { out: more, get: extra } = slots();
    stage.draw(extra);
    for (const s of Object.keys(more)) if (!HERO_ORDER.includes(s)) throw new Error(`unknown hero slot ${s}`);
    (heroes.heroes[name].stages ||= []).push({
      level: stage.level,
      layers: Object.fromEntries(HERO_ORDER.filter((s) => more[s]).map((slot) => {
        const file = `${name}-l${stage.level}-${slot}.svg`;
        fs.writeFileSync(path.join(heroDir, file), svgDoc(more[slot].defs.join(''), more[slot].parts.join(''), SIZE));
        return [slot, file];
      })),
    });
  }
  fs.writeFileSync(path.join(heroDir, `${name}.svg`), svgDoc(used.map((s) => out[s].defs.join('')).join(''), used.map((s) => out[s].parts.join('')).join(''), SIZE));
}
fs.writeFileSync(path.join(heroDir, 'manifest.json'), JSON.stringify(heroes, null, 1));
console.log('built', Object.keys(HEROES).length, 'heroes');

// Hero projectiles: one SVG each, next to the hero art.
const PROJECTILES = require('./projectiles');
for (const [name, fn] of Object.entries(PROJECTILES)) {
  const { out, get } = slots();
  fn(get);
  const L = out.body;
  fs.writeFileSync(path.join(heroDir, `${name}.svg`), svgDoc(L.defs.join(''), L.parts.join(''), SIZE));
}
