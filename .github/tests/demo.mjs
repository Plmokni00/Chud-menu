// Checks that index.html, the browser demo, still draws the same menu as the C# code.
// Run with: dotnet run --project .github/tests views.json && node .github/tests/demo.mjs views.json
import { readFileSync, readdirSync } from 'node:fs';
import assert from 'node:assert/strict';

const page = readFileSync('index.html', 'utf8');
const script = id => page.match(new RegExp(`<script id="${id}"[^>]*>([\\s\\S]*?)</script>`))[1];
const Chud = new Function(script('layout') + '\nreturn Chud;')();
const views = JSON.parse(readFileSync(process.argv[2], 'utf8'));

const fields = { text: null, x: 0, y: 0, w: 0, h: 0, radius: 0, size: 0, turn: 0, layer: 0, color: '', motion: null, align: 'Left', bold: false };
const clean = e => Object.entries(fields).map(([k, none]) => k + '=' + (typeof none === 'number' ? (e[k] ?? 0).toFixed(2).replace(/^-0.00$/, '0.00') : e[k] ?? none)).join(' ');
const same = (made, real, what) => {
  assert.deepEqual(made.elements.map(clean), real.elements.map(clean), what);
  assert.deepEqual([made.width, made.height], [real.width, real.height], what);
};

for (const { style, view, layout, targets } of views.menus) {
  const made = new Chud.Layout(view, style);
  same(made, layout, style + ' menu');
  assert.deepEqual(made.targets.map(t => clean(t) + t.id), targets.map(t => clean(t) + t.id), style + ' buttons');
}
for (const { style, title, detail, tone, tag, card } of views.toasts) same(new Chud.ToastCard(title, detail, tone, tag, style), card, style + ' ' + title);
for (const [i, theme] of views.themes.entries())
  for (const [role, hex] of Object.entries(theme)) assert.equal(Chud.themes[i][role], hex, 'theme ' + Chud.themes[i].name + ' ' + role);

// The rows are typed out in the page, so a renamed mod or a new tip has to be changed there too.
const code = readdirSync('.').filter(f => f.endsWith('.cs')).map(f => readFileSync(f, 'utf8')).join('\n');
const rows = Object.values(JSON.parse(script('catalog'))).flat();
for (const row of rows) for (const text of [row.n, row.t]) assert(!text || row.demo || code.includes(JSON.stringify(text)), 'not in the menu any more: ' + text);
console.log('Demo matches the menu, ' + rows.length + ' rows');
