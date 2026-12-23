# UPPCS मॉक-2 के प्रश्न लिखने के छोटे सहायक।
# हर प्रश्न एक dict है; build.py इन्हें ऐप वाले JSON और PDF में बदलता है।
#
#   S  — कथन वाले प्रश्न (2 या 3 कथन); ok = सही कथनों की संख्याएँ, जैसे [1, 3]
#   M  — सूची-मिलान; ok = A, B, C, D के सही अंक, जैसे [3, 4, 1, 2]
#   C  — कालक्रम/क्रम; ok = सही क्रम, जैसे [2, 4, 3, 1]
#   AR — कथन (A) / कारण (R); ans = 0 (दोनों सही, R व्याख्या) … 3 (A ग़लत, R सही)
#   P  — "कौन-सा युग्म सही सुमेलित नहीं है"; bad = ग़लत युग्म का सूचकांक (0 से)
#   D  — सीधा प्रश्न; opts[0] सही उत्तर है (build.py जगह बदल देता है)


def S(intro, st, ok, ex, diff="moderate"):
    return dict(t="S", intro=intro, st=st, ok=sorted(ok), ex=ex, diff=diff)


def M(lt, rt, left, right, ok, ex, diff="moderate"):
    assert len(left) == len(right) == len(ok) == 4 and sorted(ok) == [1, 2, 3, 4]
    return dict(t="M", lt=lt, rt=rt, left=left, right=right, ok=ok, ex=ex, diff=diff)


def C(intro, items, ok, ex, diff="moderate"):
    assert len(items) == 4 and sorted(ok) == [1, 2, 3, 4]
    return dict(t="C", intro=intro, items=items, ok=ok, ex=ex, diff=diff)


def AR(a, r, ans, ex, diff="moderate"):
    assert ans in (0, 1, 2, 3)
    return dict(t="AR", a=a, r=r, ans=ans, ex=ex, diff=diff)


def P(intro, pairs, bad, ex, diff="moderate"):
    assert len(pairs) == 4 and 0 <= bad < 4
    return dict(t="P", intro=intro, pairs=pairs, bad=bad, ex=ex, diff=diff)


def D(q, opts, ex, diff="moderate"):
    assert len(opts) == 4 and len(set(opts)) == 4
    return dict(t="D", q=q, opts=opts, ex=ex, diff=diff)
