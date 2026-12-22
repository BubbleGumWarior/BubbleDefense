'use strict';
// Dev only: a contact sheet of the six late bugs from the built layer files -> out/sheet7.html
const fs = require('fs'), path = require('path');
const dir = path.join(__dirname, '..', '..', 'game', 'assets', 'towers');
const m = JSON.parse(fs.readFileSync(path.join(dir, 'manifest.json'), 'utf8'));
const bugs = process.argv[2] ? process.argv[2].split(',') : ['stinkbug', 'farmant', 'whirligig', 'antlion', 'rhinobeetle', 'antnest'];
const cols = [['base', [0, 0, 0]], ['p1t3', [3, 0, 0]], ['p1t6', [6, 0, 0]], ['p2t3', [0, 3, 0]], ['p2t6', [0, 6, 0]], ['p3t3', [0, 0, 3]], ['p3t6', [0, 0, 6]], ['all', [6, 6, 6]]];
const SZ = 200;
const stack = (bug, tiers) => {
  const e = m.bugs[bug];
  let s = '';
  for (const slot of m.order) {
    const sets = [e.base, ...e.parts.map((p, i) => p[tiers[i]])];
    for (const L of sets) if (L[slot]) s += `<img src="data:image/svg+xml;base64,${fs.readFileSync(path.join(dir, 'layers', L[slot])).toString('base64')}" style="position:absolute;left:0;top:0;width:${SZ}px;height:${SZ}px">`;
  }
  return s;
};
let html = '<body style="margin:0;background:#7ab05a;font:12px sans-serif"><table>';
for (const bug of bugs) {
  html += `<tr><td style="width:60px;background:#fff">${bug}</td>`;
  for (const [name, t] of cols) html += `<td><div style="position:relative;width:${SZ}px;height:${SZ}px">${stack(bug, t)}</div><div style="text-align:center">${name}</div></td>`;
  html += '</tr>';
}
html += '</table></body>';
fs.writeFileSync(path.join(__dirname, 'out', 'sheet7.html'), html);
console.log('ok');
