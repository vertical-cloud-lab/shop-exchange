// Measures the part that Verify cut (Save Stock as STL) at given spots, so a missing feature can't hide behind an empty collision report.
// Run with VS Code's own Node: ELECTRON_RUN_AS_NODE=1 Code.exe check-part.js <stock.stl> "x,y=z1/z2/..." ... [tol=0.05]
// Each spot is a vertical line through the part in the setup's axes, in mm. z1/z2/... are the heights where it must
// enter and leave metal, lowest first ("none" for a line that must meet no metal).
const fs = require('fs');
const [file, ...args] = process.argv.slice(2);
const b = fs.readFileSync(file);
let tris = [];
const count = b.length > 84 ? b.readUInt32LE(80) : 0;
if (84 + count * 50 === b.length) {
  for (let i = 0, o = 84; i < count; i++, o += 50) {
    const t = [];
    for (let v = 0; v < 3; v++) t.push([0, 1, 2].map(a => b.readFloatLE(o + 12 + v * 12 + a * 4)));
    tris.push(t);
  }
} else {
  const n = [...b.toString('latin1').matchAll(/vertex\s+(\S+)\s+(\S+)\s+(\S+)/g)].map(m => [+m[1], +m[2], +m[3]]);
  for (let i = 0; i + 2 < n.length; i += 3) tris.push([n[i], n[i + 1], n[i + 2]]);
}
if (!tris.length) { console.log('FAIL  no triangles in the STL'); process.exit(1); }
let lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
for (const t of tris) for (const p of t) for (let a = 0; a < 3; a++) { lo[a] = Math.min(lo[a], p[a]); hi[a] = Math.max(hi[a], p[a]); }
const scale = Math.max(hi[0] - lo[0], hi[1] - lo[1]) < 12 ? 25.4 : 1;      // inches or mm
const f = v => v.toFixed(2);
console.log(tris.length + ' triangles, size ' + [0, 1, 2].map(a => f((hi[a] - lo[a]) * scale)).join(' x ') + ' mm, Z ' + f(lo[2] * scale) + ' to ' + f(hi[2] * scale));
const tol = +((args.find(a => a.startsWith('tol=')) || 'tol=0.05').slice(4));
let bad = 0;
for (const a of args.filter(a => !a.startsWith('tol='))) {
  const [spot, want] = a.split('='), [x, y] = spot.split(',').map(v => +v / scale + 1.7e-5);      // off any shared edge
  const zs = [];
  for (const [p, q, r] of tris) {
    const d = (q[1] - r[1]) * (p[0] - r[0]) + (r[0] - q[0]) * (p[1] - r[1]);
    if (Math.abs(d) < 1e-14) continue;
    const u = ((q[1] - r[1]) * (x - r[0]) + (r[0] - q[0]) * (y - r[1])) / d, v = ((r[1] - p[1]) * (x - r[0]) + (p[0] - r[0]) * (y - r[1])) / d;
    if (u >= 0 && v >= 0 && u + v <= 1) zs.push((u * p[2] + v * q[2] + (1 - u - v) * r[2]) * scale);
  }
  zs.sort((m, n) => m - n);
  const got = zs.filter((z, i) => !i || z - zs[i - 1] > 0.005), exp = want === 'none' ? [] : want.split('/').map(Number);
  const ok = got.length === exp.length && got.every((z, i) => Math.abs(z - exp[i]) <= tol);
  if (!ok) bad++;
  console.log((ok ? 'PASS' : 'FAIL') + '  at ' + spot + ': metal from ' + (got.map(f).join(' / ') || 'nowhere') + ', expected ' + want);
}
console.log(bad ? 'PART: ' + bad + ' spot(s) wrong' : 'PART: all spots right');
process.exit(bad ? 1 : 0);
