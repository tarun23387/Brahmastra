const fs=require('fs');const bank=JSON.parse(fs.readFileSync(__dirname+'/'+(process.env.BANK||'app-uppcs-bank.json'),'utf8'));
const norm=s=>String(s||'').normalize('NFC').replace(/़/g,'').replace(/ँ/g,'ं').replace(/\s+/g,' ').toLowerCase();
for(const term of process.argv.slice(2)){console.log('\n=== '+term);let n=0;
for(const q of bank){const t=norm([q.question,...(q.options||[]),q.explanation].join(' '));if(t.includes(norm(term))&&n++<2){console.log(`[${q.file}] Q: ${q.question.replace(/\s+/g,' ').slice(0,260)}\n  उत्तर: ${(q.options||[])[q.answer]} | व्याख्या: ${(q.explanation||'').replace(/\s+/g,' ').slice(0,260)}`);}}}
