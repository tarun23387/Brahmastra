// live Firestore se UPPCS ke packs (aur mock) REST se padhta hai. Bina login khule docs hi.
// laagat: har pack/mock doc = 1 read.
const fs = require('fs');
const BASE = 'https://firestore.googleapis.com/v1/projects/exampreparation-bc34c/databases/(default)/documents/';
const val = v => v == null ? null : 'stringValue' in v ? v.stringValue : 'integerValue' in v ? +v.integerValue
  : 'doubleValue' in v ? v.doubleValue : 'booleanValue' in v ? v.booleanValue : 'nullValue' in v ? null
  : 'timestampValue' in v ? v.timestampValue : 'arrayValue' in v ? (v.arrayValue.values || []).map(val)
  : 'mapValue' in v ? Object.fromEntries(Object.entries(v.mapValue.fields || {}).map(([k, x]) => [k, val(x)])) : v;
const get = async p => { const r = await fetch(BASE + p); return r.ok ? Object.fromEntries(Object.entries((await r.json()).fields || {}).map(([k, x]) => [k, val(x)])) : { _err: r.status }; };
(async () => {
  let reads = 0; const qs = new Map(); const info = {};
  for (const paper of ['uppcs-gs1', 'uppcs-csat']) {
    for (let i = 1; ; i++) {
      const d = await get(`packs/${paper}-${i}`); reads++;
      if (d._err) { info[paper + '-' + i] = 'nahi (' + d._err + ')'; break; }
      info[`${paper}-${i}`] = { prashn: (d.questions || []).length, version: d.version, updatedAt: d.updatedAt };
      for (const q of d.questions || []) qs.set(q.id || q.question, { ...q, file: 'live:' + paper });
    }
  }
  const idx = await get('mocks/_index'); reads++;
  info.mocksIndex = idx._err ? 'nahi (' + idx._err + ')' : idx;
  if (!idx._err) for (const m of (idx.mocks || idx.items || [])) {
    const id = m.id || m; if (!String(id).startsWith('uppcs')) continue;
    const d = await get('mocks/' + id); reads++;
    info['mock:' + id] = d._err ? 'nahi (' + d._err + ')' : (d.questions || []).length;
    for (const q of d.questions || []) qs.set(q.id || q.question, { ...q, file: 'live:mock:' + id });
  }
  fs.writeFileSync(__dirname + '/live-uppcs-bank.json', JSON.stringify([...qs.values()], null, 1));
  console.log(JSON.stringify(info, null, 1)); console.log('kul prashn', qs.size, '| reads', reads);
})();
