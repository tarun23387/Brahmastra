// app ke UPPCS prashn local JSON files se ikattha karta hai (Firestore nahi chhoota).
const fs = require('fs'), path = require('path');
const ADMIN = path.join(__dirname, '..');
const files = [];
(function walk(d, depth) {
  for (const f of fs.readdirSync(d)) {
    const p = path.join(d, f);
    if (f === 'node_modules' || f === 'public' || f === 'uppcs-pre-2026') continue;
    const st = fs.statSync(p);
    if (st.isDirectory() && depth < 2) walk(p, depth + 1);
    else if (f.endsWith('.json')) files.push(p);
  }
})(ADMIN, 0);
const out = new Map(), perFile = {};
for (const f of files) {
  let j; try { j = JSON.parse(fs.readFileSync(f, 'utf8')); } catch { continue; }
  let arr = Array.isArray(j) ? j : Array.isArray(j.questions) ? j.questions : null;
  if (!arr) continue;
  for (const q of arr) {
    if (!q || typeof q.question !== 'string') continue;
    const ex = q.exams || [];
    const isU = ex.some(e => String(e).startsWith('uppcs')) || /uppcs/i.test(path.basename(f));
    if (!isU) continue;
    const key = q.question.replace(/\s+/g, ' ').trim();
    if (!out.has(key)) { out.set(key, { id: q.id, file: path.relative(ADMIN, f), subject: q.subject, question: q.question, options: q.options, answer: q.answer, explanation: q.explanation || '' }); perFile[path.relative(ADMIN, f)] = (perFile[path.relative(ADMIN, f)] || 0) + 1; }
  }
}
fs.writeFileSync(path.join(__dirname, 'app-uppcs-bank.json'), JSON.stringify([...out.values()], null, 1));
console.log('kul', out.size); console.log(perFile);
