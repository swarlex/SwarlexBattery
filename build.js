// Builds the site: index.html (English) and <code>/index.html for every src/strings/<code>.json, from src/template.html.
// The device list comes from the README's table, so the site and the README say the same.
//   node build.js <path to the app's README.md>
// {{key}} is a text (HTML-escaped), {{{key}}} is put in as it is. A key missing in a language falls back to English.
const fs = require('fs'), path = require('path');
const here = __dirname, base = 'https://swarlex.github.io/SwarlexBattery/';
const readme = process.argv[2];
if (!readme || !fs.existsSync(readme)) { console.error('usage: node build.js <README.md>'); process.exit(1); }

// the app's languages, in its menu order; the folder and the html lang of each
const LANGS = [
  ['en', '', 'en'], ['tr', 'tr', 'tr'], ['de', 'de', 'de'], ['es', 'es', 'es'], ['it', 'it', 'it'], ['fr', 'fr', 'fr'],
  ['pt', 'pt', 'pt-BR'], ['pl', 'pl', 'pl'], ['ru', 'ru', 'ru'], ['uk', 'uk', 'uk'], ['ja', 'ja', 'ja'], ['kk', 'kk', 'kk'],
  ['zh', 'zh-cn', 'zh-Hans'], ['zh-TW', 'zh-tw', 'zh-Hant']];

const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const read = code => { const f = path.join(here, 'src', 'strings', code + '.json'); return fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : null; };
const en = read('en');
const template = fs.readFileSync(path.join(here, 'src', 'template.html'), 'utf8');

// | **Brand** | models |
const rows = fs.readFileSync(readme, 'utf8').split(/\r?\n/).filter(l => /^\| \*\*/.test(l)).map(l => {
  const m = l.match(/^\| \*\*(.+?)\*\* \| (.+) \|\s*$/);
  if (!m) { console.error('skipped a README row: ' + l); return ''; }
  return '<div class="dev"><b>' + esc(m[1]) + '</b><span>' + esc(m[2]) + '</span></div>';
}).filter(Boolean);
if (rows.length < 5) { console.error('the README device table was not found'); process.exit(1); }

const present = LANGS.filter(l => read(l[0]));
for (const [code, dir, htmlLang] of present) {
  const t = Object.assign({}, en, read(code));
  const root = dir ? '../' : '', url = base + (dir ? dir + '/' : '');
  const vars = Object.assign({}, t, {
    _htmlLang: htmlLang, _root: root, _url: url, _home: root || './',
    _alternates: present.map(([c, d, h]) => '<link rel="alternate" hreflang="' + h + '" href="' + base + (d ? d + '/' : '') + '">').join('\n')
                 + '\n<link rel="alternate" hreflang="x-default" href="' + base + '">',
    _langOptions: present.map(([c, d]) => '<option value="' + (root + (d ? d + '/' : '')) + '"' + (c === code ? ' selected' : '') + '>'
                                           + esc(read(c)._name) + '</option>').join(''),
    _devices: rows.join('\n'),
    _stateTexts: JSON.stringify({ ok: t.stOkText, warn: t.stWarnText, low: t.stLowText, charging: t.stChargingText, asleep: t.stAsleepText,
                                  two: t.stTwoText, tip: t.heroTip }).replace(/</g, '\\u003c')
  });
  // one pass, so a value that holds {{x}} is never filled in again
  const html = template.replace(/\{\{\{(\w+)\}\}\}|\{\{(\w+)\}\}/g, (_, raw, k) => {
    const key = raw || k; if (!(key in vars)) throw new Error(code + ': no ' + key); return raw ? vars[key] : esc(vars[key]); });
  const out = dir ? path.join(here, dir, 'index.html') : path.join(here, 'index.html');
  fs.mkdirSync(path.dirname(out), { recursive: true });
  fs.writeFileSync(out, html, 'utf8');
  const missing = Object.keys(en).filter(k => !k.startsWith('_') && !(k in (read(code) || {})));
  console.log((dir || '/') + ': ' + (missing.length ? missing.length + ' texts in English' : 'complete'));
}
