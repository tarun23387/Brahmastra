// exam ke har prashn ke khoj-shabd app ke UPPCS prashnon (aur mock-1) mein dhoondhta hai.
const fs = require('fs');
const K = require('./keywords');
const BANK = process.argv[2] || 'app-uppcs-bank.json', OUT = process.argv[3] || 'match-result.txt';
const bank = JSON.parse(fs.readFileSync(__dirname + '/' + BANK, 'utf8'));
if (BANK === 'app-uppcs-bank.json') for (const l of fs.readFileSync(__dirname + '/mock1-prashn.txt', 'utf8').split('\n')) {
  const m = l.match(/^(\d+)\. (.*)/); if (m) bank.push({ id: 'mock1-' + m[1], file: 'mock-1 (PDF)', question: m[2], options: [], explanation: '' });
}
const norm = s => String(s || '').normalize('NFC').replace(/़/g, '').replace(/ँ/g, 'ं')
  .replace(/[​-‍]/g, '').replace(/([ऀ-ॿ])\1+/g, '$1').replace(/\s+/g, ' ').toLowerCase();
const docs = bank.map(q => ({ q, t: norm([q.question, ...(q.options || []), q.explanation].join(' ')) }));
let out = '';
for (const [n, [topic, groups]] of Object.entries(K)) {
  const hits = docs.filter(d => groups.some(g => g.every(w => d.t.includes(norm(w)))));
  out += `\n### ${n}. ${topic}  — ${hits.length} mile\n`;
  for (const d of hits.slice(0, 4)) out += `  [${d.q.file}] ${String(d.q.question).replace(/\s+/g, ' ').slice(0, 170)}\n`;
}
fs.writeFileSync(__dirname + '/' + OUT, out);
console.log('bank', bank.length);
