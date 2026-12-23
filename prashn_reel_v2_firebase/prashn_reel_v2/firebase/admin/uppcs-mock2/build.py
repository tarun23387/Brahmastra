"""UPPCS अभ्यास मॉक-2: प्रश्नों से ऐप-JSON, प्रश्नपत्र PDF और उत्तर-व्याख्या PDF बनाता है।

    uv run --no-project python -X utf8 build.py

इस मशीन पर node नहीं है, इसलिए match-options.js का तर्क यहाँ Python में दोहराया
गया है (हर अक्षर का सही अंक ठीक दो विकल्पों में, गिनती वाली चाल बेकार)।
"""
import html
import itertools
import json
import os
import random
import subprocess
import sys
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from data_1 import ITIHAS, BHUGOL  # noqa: E402
from data_2 import POLITY, ARTH, PARYAVARAN  # noqa: E402
from data_3 import VIGYAN, CA, UP  # noqa: E402

APP = HERE.parents[2]
FONTS = APP / "assets" / "fonts"
LOGO = APP / "assets" / "images" / "logo.png"
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

MOCK_ID = "uppcs-mock2"
LETTERS = ["अ", "ब", "स", "द"]
SECTIONS = [
    ("इतिहास, राष्ट्रीय आंदोलन और कला-संस्कृति", "itihas", ITIHAS),
    ("भारत और विश्व का भूगोल", "bhugol", BHUGOL),
    ("भारतीय राजव्यवस्था और शासन", "polity", POLITY),
    ("आर्थिक और सामाजिक विकास", "arth", ARTH),
    ("पर्यावरण और पारिस्थितिकी", "paryavaran", PARYAVARAN),
    ("सामान्य विज्ञान और प्रौद्योगिकी", "vigyan", VIGYAN),
    ("समसामयिक घटनाएँ", "ca", CA),
    ("उत्तर प्रदेश विशेष", "up", UP),
]
AR_OPTS = [
    "(A) और (R) दोनों सही हैं, तथा (R), (A) की सही व्याख्या है।",
    "(A) और (R) दोनों सही हैं, परन्तु (R), (A) की सही व्याख्या नहीं है।",
    "(A) सही है, परन्तु (R) गलत है।",
    "(A) गलत है, परन्तु (R) सही है।",
]
MATCH_INTRO = "सूची-I को सूची-II से सुमेलित कीजिए और सूचियों के नीचे दिए गए कूट (A, B, C, D के क्रम में) से सही उत्तर चुनिए:"
rng = random.Random(20261127)

# ── सूची-मिलान के कूट (match-options.js का अनुवाद) ──────────────────────────
ALL = [list(p) for p in itertools.permutations([1, 2, 3, 4])]


def vote(sets):
    out = []
    for i in range(4):
        t = Counter(p[i] for p in sets)
        mx = max(t.values())
        w = [k for k, v in t.items() if v == mx]
        out.append(w[0] if len(w) == 1 else None)
    return out


def score(c, sets):
    strict = True
    for i in range(4):
        have = [p for p in sets if p[i] == c[i]]
        if len(have) == 1:
            return -1
        if len(have) != 2:
            strict = False
            continue
        rest = [p for p in sets if p[i] != c[i]]
        if rest[0][i] != rest[1][i]:
            strict = False
    if all(v == c[i] for i, v in enumerate(vote(sets))):
        return -1
    return 2 if strict else 1


def match_options(correct, pos):
    others = [p for p in ALL if p != correct]
    best, best_s = [], -1
    for a, b, c in itertools.combinations(range(len(others)), 3):
        s = score(correct, [correct, others[a], others[b], others[c]])
        if s > best_s:
            best_s, best = s, []
        if s == best_s:
            best.append([others[a], others[b], others[c]])
    assert best_s >= 0, correct
    trio = list(rng.choice(best))
    rng.shuffle(trio)
    trio.insert(pos, correct)
    return [", ".join(map(str, p)) for p in trio], best_s == 2


# ── कालक्रम के ग़लत विकल्प ───────────────────────────────────────────────────
def chrono_options(correct, pos):
    others = [p for p in ALL if p != correct]
    same_first = [p for p in others if p[0] == correct[0]]
    same_last = [p for p in others if p[3] == correct[3] and p[0] != correct[0]]
    picks = [rng.choice(same_first)]
    picks.append(rng.choice([p for p in same_last if p not in picks] or others))
    rest = [p for p in others if p not in picks and sum(a == b for a, b in zip(p, correct)) <= 2]
    picks.append(rng.choice(rest))
    rng.shuffle(picks)
    picks.insert(pos, correct)
    return [", ".join(map(str, p)) for p in picks]


# ── कथन वाले प्रश्नों के विकल्प ───────────────────────────────────────────────
def label(ok, n):
    if n == 2:
        return {(): "न तो 1 और न ही 2", (1,): "केवल 1", (2,): "केवल 2", (1, 2): "1 और 2 दोनों"}[tuple(ok)]
    if len(ok) == 3:
        return "1, 2 और 3"
    if len(ok) == 2:
        return f"केवल {ok[0]} और {ok[1]}"
    return f"केवल {ok[0]}"


def statement_options(ok, n, pos):
    right = label(ok, n)
    if n == 2:
        pool = ["केवल 1", "केवल 2", "1 और 2 दोनों", "न तो 1 और न ही 2"]
    elif len(ok) >= 2:
        pool = ["केवल 1 और 2", "केवल 2 और 3", "केवल 1 और 3", "1, 2 और 3"]
    else:
        k = ok[0]
        o = [x for x in (1, 2, 3) if x != k]
        pool = [f"केवल {k}", f"केवल {o[0]}", f"केवल {min(k, o[1])} और {max(k, o[1])}", "1, 2 और 3"]
    wrong = [x for x in pool if x != right]
    rng.shuffle(wrong)
    wrong.insert(pos, right)
    return wrong


# ── उत्तर की जगह: चारों पर बराबर ───────────────────────────────────────────────
def plan_positions(items):
    counts = Counter()
    for q in items:
        if q["t"] == "AR":
            counts[q["ans"]] += 1
    out, last = [], []
    for q in items:
        if q["t"] == "AR":
            out.append(q["ans"])
        else:
            mn = min(counts[i] for i in range(4))
            cand = [i for i in range(4) if counts[i] == mn and not (len(last) >= 2 and last[-1] == last[-2] == i)]
            if not cand:
                cand = [i for i in range(4) if counts[i] <= mn + 1 and i != last[-1]]
            p = rng.choice(cand)
            counts[p] += 1
            out.append(p)
        last.append(out[-1])
    return out


def build_question(q, num, sub, pos):
    t = q["t"]
    base = {"id": f"{MOCK_ID}-{num:03d}", "subject": sub, "exams": ["uppcs"], "difficulty": q["diff"]}
    if t == "S":
        n = len(q["st"])
        tail = "उपर्युक्त में से कौन सा/से कथन सही है/हैं?" if n == 2 else "उपर्युक्त कथनों में से कौन सा/से सही है/हैं?"
        text = q["intro"] + "\n" + "\n".join(f"{i + 1}. {s}" for i, s in enumerate(q["st"])) + "\n" + tail
        opts = statement_options(q["ok"], n, pos)
        base.update(question=text, options=opts, answer=pos)
    elif t == "M":
        opts, strict = match_options(q["ok"], pos)
        left = [f"{'ABCD'[i]}. {x}" for i, x in enumerate(q["left"])]
        right = [f"{i + 1}. {x}" for i, x in enumerate(q["right"])]
        text = MATCH_INTRO + "\n" + q["lt"] + "\n" + "\n".join(left) + "\n" + q["rt"] + "\n" + "\n".join(right)
        base.update(question=text, options=opts, answer=pos,
                    match={"intro": MATCH_INTRO, "leftTitle": q["lt"], "rightTitle": q["rt"], "left": left, "right": right})
        base["_strict"] = strict
    elif t == "C":
        text = q["intro"] + "\n" + "\n".join(f"{i + 1}. {s}" for i, s in enumerate(q["items"])) + "\nनीचे दिए गए कूट से सही उत्तर चुनिए:"
        base.update(question=text, options=chrono_options(q["ok"], pos), answer=pos)
    elif t == "AR":
        text = ("नीचे दो कथन दिए गए हैं, एक को कथन (A) और दूसरे को कारण (R) कहा गया है:\n"
                f"कथन (A): {q['a']}\nकारण (R): {q['r']}\nनीचे दिए गए कूट से सही उत्तर चुनिए:")
        base.update(question=text, options=list(AR_OPTS), answer=q["ans"])
    elif t == "P":
        pairs = [f"{a} – {b}" for a, b in q["pairs"]]
        bad = pairs[q["bad"]]
        rest = [p for i, p in enumerate(pairs) if i != q["bad"]]
        rng.shuffle(rest)
        rest.insert(pos, bad)
        base.update(question=q["intro"], options=rest, answer=pos)
    elif t == "D":
        right, wrong = q["opts"][0], list(q["opts"][1:])
        rng.shuffle(wrong)
        wrong.insert(pos, right)
        base.update(question=q["q"], options=wrong, answer=pos)
    base["explanation"] = q["ex"]
    base["_t"] = t
    base["_q"] = q
    return base


def build_all():
    flat = [(name, sub, q) for name, sub, qs in SECTIONS for q in qs]
    assert len(flat) == 150, len(flat)
    positions = plan_positions([q for _, _, q in flat])
    out, sections, start = [], [], 0
    for name, sub, qs in SECTIONS:
        sections.append({"name": name, "from": start, "count": len(qs)})
        start += len(qs)
    for i, ((name, sub, q), pos) in enumerate(zip(flat, positions)):
        out.append(build_question(q, i + 1, sub, pos))
    return out, sections


# ── जाँचें ────────────────────────────────────────────────────────────────────
def checks(qs):
    probs = []
    seen = set()
    for i, q in enumerate(qs, 1):
        o = q["options"]
        if len(o) != 4 or len(set(o)) != 4 or any(not x.strip() for x in o):
            probs.append(f"{i}: विकल्प गड़बड़ {o}")
        if not 0 <= q["answer"] <= 3:
            probs.append(f"{i}: answer {q['answer']}")
        if q["question"] in seen:
            probs.append(f"{i}: दोहराव")
        seen.add(q["question"])
        if "$" in q["question"] or "\\" in q["question"]:
            probs.append(f"{i}: LaTeX/बैकस्लैश")
        for word in ("विकल्प (", "option (", "(अ)", "(ब)", "(स)", "(द)"):
            if word in q["explanation"]:
                probs.append(f"{i}: व्याख्या में विकल्प-अक्षर '{word}'")
        # सत्यापन: बना हुआ सही विकल्प सचमुच वही है जो लिखा था
        src, t = q["_q"], q["_t"]
        ans = o[q["answer"]]
        if t == "S" and ans != label(src["ok"], len(src["st"])):
            probs.append(f"{i}: कथन-उत्तर बेमेल")
        if t == "M" and ans != ", ".join(map(str, src["ok"])):
            probs.append(f"{i}: मिलान-उत्तर बेमेल")
        if t == "C" and ans != ", ".join(map(str, src["ok"])):
            probs.append(f"{i}: क्रम-उत्तर बेमेल")
        if t == "P" and ans != "{} – {}".format(*src["pairs"][src["bad"]]):
            probs.append(f"{i}: युग्म-उत्तर बेमेल")
        if t == "D" and ans != src["opts"][0]:
            probs.append(f"{i}: सीधा-उत्तर बेमेल")
    return probs


def report(qs, sections):
    print("उत्तर की जगह:", dict(sorted(Counter(LETTERS[q["answer"]] for q in qs).items())))
    print("ढाँचे:", dict(Counter(q["_t"] for q in qs)))
    st = Counter(q["options"][q["answer"]] for q in qs if q["_t"] == "S")
    print("कथन-उत्तर:", dict(st))
    print("A-R उत्तर:", dict(Counter(q["answer"] for q in qs if q["_t"] == "AR")))
    codes = Counter(q["options"][q["answer"]] for q in qs if q["_t"] == "M")
    print("मिलान के सही कूट:", dict(codes))
    print("मिलान कड़े नियम पर:", sum(1 for q in qs if q.get("_strict")), "/", sum(1 for q in qs if q["_t"] == "M"))
    print("खंड:", [(s["name"][:12], s["count"]) for s in sections])
    longest = "".join(str(q["answer"]) for q in qs)
    run = max(len(list(g)) for _, g in itertools.groupby(longest))
    print("एक ही अक्षर लगातार अधिकतम:", run)


# ── HTML / PDF ────────────────────────────────────────────────────────────────
def esc(s):
    return html.escape(s, quote=False)


def font_css():
    faces = []
    for w, f in ((400, "Regular"), (500, "Medium"), (600, "SemiBold"), (700, "Bold"), (800, "ExtraBold")):
        faces.append(f"@font-face{{font-family:'Mukta';font-weight:{w};src:url('{(FONTS / f'Mukta-{f}.ttf').as_uri()}');}}")
    return "\n".join(faces)


BASE_CSS = """
:root{--ink:#1d1d2b;--muted:#5d5f73;--brand:#2f2a8f;--saffron:#e07b12;--line:#d9dbe6;--soft:#f3f4fb;}
*{box-sizing:border-box}
html,body{margin:0;background:#fff;color:var(--ink);font-family:'Mukta',sans-serif;font-size:10.4pt;line-height:1.42}
@page{size:A4;margin:14mm 12mm 16mm 12mm;
  @bottom-center{content:"__FOOT__ · पृष्ठ " counter(page);font-family:'Mukta';font-size:7.5pt;color:#7a7c8f}}
.cover{page-break-after:always;text-align:center;padding-top:0}
.cover img{width:28mm;height:28mm;border-radius:6mm}
.brand{font-size:22pt;font-weight:800;color:var(--brand);margin:1mm 0 4mm}
.cover h1{font-size:18pt;margin:0 0 1mm;font-weight:700}
.cover .sub{color:var(--muted);font-size:10.5pt;margin-bottom:5mm}
.stats{display:grid;grid-template-columns:repeat(4,1fr);gap:4mm;margin:0 0 5mm}
.stat{border:1.2px solid var(--brand);border-radius:4mm;padding:3mm 0}
.stat b{display:block;font-size:15pt;color:var(--brand);font-weight:800}
.stat span{font-size:8.5pt;color:var(--muted)}
.box{border:1px solid var(--line);border-radius:4mm;padding:3mm 6mm;text-align:left;margin-bottom:5mm}
.box h3{margin:0 0 2mm;font-size:11pt}
.box ol{margin:0;padding-left:5mm}
table.sec{width:100%;border-collapse:collapse;text-align:left;margin-bottom:6mm;font-size:9.5pt}
table.sec th{background:#e8eafc;color:var(--brand)}
table.sec th,table.sec td{border:1px solid var(--line);padding:0.9mm 3mm}
.namedate{display:flex;gap:10mm;text-align:left;margin-bottom:6mm}
.namedate div{flex:1;border-bottom:1px solid var(--ink);padding-bottom:6mm;font-size:9.5pt}
.disc{font-size:8.5pt;color:var(--muted);border-top:1px solid var(--line);padding-top:3mm}
.sechead{background:var(--brand);color:#fff;font-weight:700;font-size:11pt;padding:1.6mm 4mm;border-radius:2.5mm;margin:0 0 3mm;column-span:all}
.cols{column-count:2;column-gap:8mm;column-rule:1px solid var(--line)}
.q{break-inside:avoid;margin:0 0 4mm}
.q .stem{white-space:pre-line}
.q .num{font-weight:700}
.opts{display:grid;grid-template-columns:1fr 1fr;gap:0.6mm 4mm;margin-top:1.2mm}
.opts.one{grid-template-columns:1fr}
table.mt{width:100%;border-collapse:collapse;margin:1.5mm 0;font-size:9.6pt}
table.mt th{background:var(--soft);text-align:left}
table.mt th,table.mt td{border:1px solid var(--line);padding:1mm 2mm}
.omr{page-break-before:always}
.omrgrid{display:grid;grid-template-columns:repeat(5,1fr);gap:0 4mm;font-size:8.6pt}
.omrrow{display:flex;align-items:center;gap:1.1mm;height:6.1mm}
.omrrow b{width:7mm;text-align:right;margin-right:1mm}
.bub{width:4.4mm;height:4.4mm;border:1px solid #555;border-radius:50%;display:inline-flex;align-items:center;justify-content:center;font-size:6.2pt;color:#555}
.tally{display:grid;grid-template-columns:repeat(4,1fr);gap:4mm;margin-top:6mm}
.tally div{border:1px solid #888;border-radius:3mm;height:16mm;padding:2mm 3mm;font-size:9pt}
.keygrid{display:grid;grid-template-columns:repeat(10,1fr);border-top:1px solid var(--line);border-left:1px solid var(--line);margin-bottom:6mm;font-size:9pt}
.keygrid div{border-right:1px solid var(--line);border-bottom:1px solid var(--line);padding:1mm 0;text-align:center}
.keygrid b{color:var(--brand)}
.ex{break-inside:avoid;margin:0 0 3.2mm}
.ex .h{font-weight:700}
.ex .h span{color:var(--saffron)}
.ex .t{color:var(--muted);font-size:9pt}
"""

FOOT_PAPER = "ब्रह्मास्त्र — UPPCS अभ्यास मॉक-2 · यह आयोग (UPPSC) का प्रश्नपत्र नहीं है · ब्रह्मास्त्र एक निजी अभ्यास ऐप है, सरकारी ऐप नहीं"
FOOT_KEY = "ब्रह्मास्त्र — UPPCS अभ्यास मॉक-2 · उत्तर-कुंजी और व्याख्या · यह आयोग (UPPSC) की उत्तर-कुंजी नहीं है"
DISCLAIMER = ("यह ब्रह्मास्त्र ऐप का बनाया अभ्यास-पत्र है, उत्तर प्रदेश लोक सेवा आयोग का प्रश्नपत्र नहीं। प्रश्न आयोग के पाठ्यक्रम और "
              "2025 के प्रश्नपत्र के ढाँचे पर बने हैं; ये अनुमान हैं, भविष्यवाणी नहीं। ब्रह्मास्त्र एक निजी अभ्यास ऐप है, किसी आयोग या "
              "सरकारी विभाग से जुड़ा नहीं। ऐप Google Play पर \"Brahmastra\" खोजकर मुफ़्त पाइए।")


def page(title, foot, body):
    css = font_css() + BASE_CSS.replace("__FOOT__", foot)
    return f"<!doctype html><html lang='hi'><head><meta charset='utf-8'><title>{esc(title)}</title><style>{css}</style></head><body>{body}</body></html>"


def cover(subtitle, sections, extra=""):
    rows = "".join(f"<tr><td>{esc(s['name'])}</td><td>{s['count']}</td></tr>" for s in sections)
    return f"""<div class='cover'>
<img src='{LOGO.as_uri()}'><div class='brand'>ब्रह्मास्त्र</div>
<h1>सम्मिलित राज्य / प्रवर अधीनस्थ सेवा (PCS)</h1>
<div class='sub'>{esc(subtitle)}</div>
<div class='stats'><div class='stat'><b>150</b><span>प्रश्न</span></div><div class='stat'><b>200</b><span>अंक</span></div>
<div class='stat'><b>2 घंटे</b><span>समय</span></div><div class='stat'><b>−⅓</b><span>ग़लत उत्तर पर</span></div></div>
{extra}
<table class='sec'><tr><th>खंड</th><th style='width:22mm'>प्रश्न</th></tr>{rows}</table>
<div class='disc'>{esc(DISCLAIMER)}</div></div>"""


def q_html(q, n):
    opts = q["options"]
    one = any(len(o) > 30 for o in opts) or q["_t"] == "AR"
    parts = [f"<div class='q'><div class='stem'><span class='num'>{n}.</span> "]
    if q.get("match"):
        m = q["match"]
        rows = "".join(f"<tr><td>{esc(a)}</td><td>{esc(b)}</td></tr>" for a, b in zip(m["left"], m["right"]))
        parts.append(esc(m["intro"]) + "</div>")
        parts.append(f"<table class='mt'><tr><th>{esc(m['leftTitle'])}</th><th>{esc(m['rightTitle'])}</th></tr>{rows}</table>")
    else:
        parts.append(esc(q["question"]) + "</div>")
    cls = "opts one" if one else "opts"
    parts.append(f"<div class='{cls}'>" + "".join(f"<div>({LETTERS[i]}) {esc(o)}</div>" for i, o in enumerate(opts)) + "</div></div>")
    return "".join(parts)


def paper_html(qs, sections):
    instr = """<div class='box'><h3>निर्देश</h3><ol>
<li>हर प्रश्न के चार विकल्प (अ), (ब), (स), (द) हैं; केवल एक सही है।</li>
<li>सभी प्रश्नों के अंक समान हैं (200 ÷ 150 = 1.33 अंक)। हर ग़लत उत्तर पर उस प्रश्न के अंकों का एक-तिहाई (0.44) कटेगा। छोड़े गए प्रश्न पर कुछ नहीं कटेगा।</li>
<li>उत्तर आख़िरी पन्ने की उत्तर-पत्रक (OMR) पर गोला भरकर दीजिए।</li>
<li>समय 2 घंटे है; घड़ी लगाकर एक बैठक में हल कीजिए, बीच में उत्तर-कुंजी मत देखिए।</li>
<li>अंक = (सही − ग़लत ÷ 3) × 1.33। उत्तर-कुंजी और व्याख्या अलग PDF में है।</li></ol></div>"""
    namedate = "<div class='namedate'><div>नाम</div><div>तिथि</div></div>"
    body = [cover("प्रारंभिक परीक्षा — सामान्य अध्ययन प्रश्नपत्र-I · अभ्यास मॉक 2", sections, instr + namedate)]
    for s in sections:
        body.append(f"<div class='cols'><div class='sechead'>{esc(s['name'])}</div>")
        for i in range(s["from"], s["from"] + s["count"]):
            body.append(q_html(qs[i], i + 1))
        body.append("</div>")
    cols = []
    for c in range(5):
        rows = "".join(
            f"<div class='omrrow'><b>{n}</b>" + "".join(f"<span class='bub'>{l}</span>" for l in LETTERS) + "</div>"
            for n in range(c * 30 + 1, c * 30 + 31))
        cols.append(f"<div>{rows}</div>")
    body.append("<div class='omr'><div class='sechead'>उत्तर-पत्रक (OMR) — सही विकल्प का गोला भरिए</div>"
                f"<div class='omrgrid'>{''.join(cols)}</div>"
                "<div class='tally'><div>सही उत्तर</div><div>ग़लत उत्तर</div><div>छोड़े</div><div>अंक = (सही − ग़लत÷3) × 1.33</div></div></div>")
    return page("UPPCS अभ्यास मॉक 2", FOOT_PAPER, "".join(body))


def key_html(qs, sections):
    grid = "".join(f"<div>{i + 1} <b>{LETTERS[q['answer']]}</b></div>" for i, q in enumerate(qs))
    body = [cover("प्रारंभिक परीक्षा — सामान्य अध्ययन प्रश्नपत्र-I · अभ्यास मॉक 2 · उत्तर-कुंजी और व्याख्या", sections)]
    body.append(f"<div class='sechead'>उत्तर-कुंजी</div><div class='keygrid'>{grid}</div>")
    for s in sections:
        body.append(f"<div class='cols'><div class='sechead'>{esc(s['name'])}</div>")
        for i in range(s["from"], s["from"] + s["count"]):
            q = qs[i]
            topic = q["question"].split("\n")[0]
            if q["_t"] == "AR":
                topic = "कथन (A): " + q["_q"]["a"]
            elif q.get("match"):
                topic = q["match"]["leftTitle"] + " / " + q["match"]["rightTitle"]
            a = q["answer"]
            body.append(f"<div class='ex'><div class='h'>{i + 1}. उत्तर: <span>({LETTERS[a]}) {esc(q['options'][a])}</span></div>"
                        f"<div class='t'>{esc(topic)}</div><div>{esc(q['explanation'])}</div></div>")
        body.append("</div>")
    return page("UPPCS मॉक 2 उत्तर", FOOT_KEY, "".join(body))


def to_pdf(html_path, pdf_path):
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                    "--allow-file-access-from-files", f"--print-to-pdf={pdf_path}", html_path.as_uri()],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=180)


def main():
    qs, sections = build_all()
    probs = checks(qs)
    report(qs, sections)
    if probs:
        print("समस्याएँ:\n  " + "\n  ".join(probs))
        sys.exit(1)
    clean = [{k: v for k, v in q.items() if not k.startswith("_")} for q in qs]
    (HERE / f"{MOCK_ID}-questions.json").write_text(json.dumps(clean, ensure_ascii=False, indent=1), encoding="utf-8")
    doc = {
        "id": MOCK_ID, "exam": "uppcs", "title": "UPPCS प्रारंभिक — सामान्य अध्ययन-I, मॉक 2",
        "subtitle": "2024–25 के नए ढाँचे पर", "minutes": 120, "marks": 200, "negative": 1 / 3,
        "questions": clean, "sections": sections,
    }
    (HERE / f"{MOCK_ID}.json").write_text(json.dumps(doc, ensure_ascii=False, indent=1), encoding="utf-8")
    if "--no-pdf" in sys.argv:
        return
    for name, maker in (("prashnpatra", paper_html), ("uttar-vyakhya", key_html)):
        h = HERE / f"brahmastra-uppcs-mock2-{name}.html"
        h.write_text(maker(qs, sections), encoding="utf-8")
        to_pdf(h, HERE / f"brahmastra-uppcs-mock2-{name}.pdf")
        print("PDF:", HERE / f"brahmastra-uppcs-mock2-{name}.pdf")


if __name__ == "__main__":
    main()
