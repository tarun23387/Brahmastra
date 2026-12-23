/**
 * मॉक प्रश्नपत्र को Firestore के `mocks` में चढ़ाना और `mocks/_index` में जोड़ना.
 *
 *   node upload-mock.js uppcs-mock2/uppcs-mock2.json uppcs-mock-2            # सिर्फ़ दिखाता है
 *   node upload-mock.js uppcs-mock2/uppcs-mock2.json uppcs-mock-2 --commit   # लिखता है
 *
 * फ़ाइल का रूप वही है जो uppcs-mock2/build.py बनाता है:
 *   { exam, title, subtitle, minutes, marks, negative, sections[{name,from,count}], questions[] }
 *
 * ऐप (lib/mock/mock_data.dart) `_index` से सूची और `mocks/<id>` से पूरा पेपर लेता है;
 * पेपर फ़ोन में तभी दोबारा उतरता है जब `version` बदले. इसलिए:
 *   - वही प्रश्न दोबारा चढ़ाने पर (hash वही) कुछ नहीं लिखा जाता;
 *   - प्रश्न बदले हों तो version एक बढ़ता है.
 * लागत: 2 reads (_index और पेपर) + 2 writes. `questions` collection नहीं छूता.
 *
 * प्रश्नों में सिर्फ़ वही फ़ील्ड जाती हैं जो मॉक-1 में हैं: id, subject, question,
 * options, answer, explanation, match. id का ढंग मॉक-1 जैसा: uppcs-m2-001.
 */

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const [file, docId] = process.argv.slice(2).filter((a) => !a.startsWith('--'));
const COMMIT = process.argv.includes('--commit');
if (!file || !docId) {
  console.error('उपयोग: node upload-mock.js <फ़ाइल.json> <mock-id> [--commit]');
  process.exit(1);
}

const src = JSON.parse(fs.readFileSync(path.resolve(file), 'utf8'));
const num = (docId.match(/(\d+)$/) || [])[1] || 'x';
const prefix = `${src.exam}-m${num}-`;

// ── जाँच ──
const errs = [];
const qs = src.questions.map((q, i) => {
  const at = `प्रश्न ${i + 1}`;
  if (typeof q.question !== 'string' || !q.question.trim()) errs.push(`${at}: पाठ ख़ाली`);
  if (!Array.isArray(q.options) || q.options.length !== 4) errs.push(`${at}: ठीक 4 विकल्प नहीं`);
  else if (new Set(q.options).size !== 4 || q.options.some((o) => !String(o).trim())) errs.push(`${at}: विकल्प दोहराए/ख़ाली`);
  if (!Number.isInteger(q.answer) || q.answer < 0 || q.answer > 3) errs.push(`${at}: answer 0–3 नहीं`);
  if (!q.explanation) errs.push(`${at}: व्याख्या नहीं`);
  const out = {
    id: prefix + String(i + 1).padStart(3, '0'),
    subject: q.subject,
    question: q.question,
    options: q.options,
    answer: q.answer,
    explanation: q.explanation,
  };
  if (q.match) {
    const m = q.match;
    if (!Array.isArray(m.left) || !Array.isArray(m.right) || m.left.length !== m.right.length) errs.push(`${at}: match की सूचियाँ बराबर नहीं`);
    out.match = m;
  }
  return out;
});
const secSum = (src.sections || []).reduce((a, s) => a + s.count, 0);
if (secSum !== qs.length) errs.push(`खंडों का योग ${secSum}, प्रश्न ${qs.length}`);
let next = 0;
for (const s of src.sections || []) {
  if (s.from !== next) errs.push(`खंड "${s.name}" ${s.from} से शुरू, ${next} से होना था`);
  next = s.from + s.count;
}
if (errs.length) {
  console.error('गड़बड़ियाँ:\n  ' + errs.join('\n  '));
  process.exit(1);
}

const hash = crypto.createHash('sha1').update(JSON.stringify({ sections: src.sections, questions: qs })).digest('hex');
const perSec = (src.sections || []).map((s) => `${s.name} ${s.count}`).join(' · ');
console.log(`${docId}: ${src.title}\n  ${qs.length} प्रश्न, ${qs.filter((q) => q.match).length} सूची-मिलान\n  ${perSec}\n  hash ${hash}`);

const admin = require('firebase-admin');
admin.initializeApp({ credential: admin.credential.cert(require('../seed/serviceAccountKey.json')) });
const db = admin.firestore();

(async () => {
  const idxRef = db.collection('mocks').doc('_index');
  const [idxSnap, docSnap] = await Promise.all([idxRef.get(), db.collection('mocks').doc(docId).get()]);
  const list = (idxSnap.exists && Array.isArray(idxSnap.data().mocks)) ? idxSnap.data().mocks : [];
  const old = list.find((m) => m.id === docId);
  const oldDoc = docSnap.exists ? docSnap.data() : null;

  if (old && oldDoc && old.hash === hash && oldDoc.hash === hash) {
    console.log('पहले से यही संस्करण live है — कुछ नहीं लिखा.');
    return;
  }
  const version = old ? (old.version || 1) + 1 : 1;
  const now = new Date().toISOString();
  const info = {
    id: docId,
    exam: src.exam,
    title: src.title,
    subtitle: src.subtitle || '',
    minutes: src.minutes,
    marks: src.marks,
    negative: src.negative,
    questions: qs.length,
    version,
    hash,
    liveFrom: old ? old.liveFrom ?? null : null,
    liveTo: old ? old.liveTo ?? null : null,
  };
  const newList = old ? list.map((m) => (m.id === docId ? info : m)) : [...list, info];

  console.log(`  version ${version} (${old ? 'बदला' : 'नया'}); _index में अब: ${newList.map((m) => m.id).join(', ')}`);
  if (!COMMIT) {
    console.log('\nसिर्फ़ जाँच थी. लिखने के लिए --commit जोड़िए.');
    return;
  }

  const backup = `backup-mocks-index-${now.slice(0, 10)}.json`;
  fs.writeFileSync(path.join(__dirname, backup), JSON.stringify({ index: idxSnap.exists ? idxSnap.data() : null, doc: oldDoc }, null, 1));

  // पहले पेपर, फिर सूची — ताकि सूची में दिखे तो पेपर उतर सके.
  await db.collection('mocks').doc(docId).set({
    id: docId, exam: info.exam, title: info.title, subtitle: info.subtitle, minutes: info.minutes,
    marks: info.marks, negative: info.negative, version, hash, sections: src.sections, questions: qs, updatedAt: now,
  });
  await idxRef.set({ mocks: newList, updatedAt: now });
  console.log(`लिखा. पुराना _index ${backup} में रखा.`);
})().catch((e) => {
  console.error(e.message || e);
  process.exit(1);
});
