import 'dart:async';

import 'package:flutter/material.dart';
import 'package:font_awesome_flutter/font_awesome_flutter.dart';

import '../models.dart';
import '../question_card.dart';
import 'mistakes.dart';
import 'mock_data.dart';
import 'mock_result.dart';

String _clock(int sec) {
  final h = sec ~/ 3600, m = (sec % 3600) ~/ 60, s = sec % 60;
  String two(int v) => v.toString().padLeft(2, '0');
  return h > 0 ? '$h:${two(m)}:${two(s)}' : '${two(m)}:${two(s)}';
}

String _duration(int minutes) {
  if (minutes % 60 == 0) return '${minutes ~/ 60} घंटे';
  return minutes > 60 ? '${minutes ~/ 60} घंटे ${minutes % 60} मिनट' : '$minutes मिनट';
}

String scoreText(double v) =>
    v == v.roundToDouble() ? v.toStringAsFixed(0) : v.toStringAsFixed(2);

/// course के पन्ने का तीसरा टैब: इस परीक्षा के मॉक, और नीचे "ग़लती की कॉपी".
class MockListView extends StatefulWidget {
  final String examId;
  final Color accent;
  const MockListView({super.key, required this.examId, required this.accent});

  @override
  State<MockListView> createState() => _MockListViewState();
}

class _MockListViewState extends State<MockListView> {
  List<MockInfo>? _mocks;
  final Map<String, MockResult> _last = {};
  final Set<String> _running = {};
  int _mistakes = 0;
  int _due = 0;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load({bool force = false}) async {
    final list = await MockStore.list(widget.examId, force: force);
    final last = <String, MockResult>{};
    final running = <String>{};
    for (final m in list) {
      final r = await MockStore.results(m.id);
      if (r.isNotEmpty) last[m.id] = r.last;
      if (await MockStore.loadRun(m.id) != null) running.add(m.id);
    }
    final ms = await Mistakes.all();
    if (!mounted) return;
    setState(() {
      _mocks = list;
      _last
        ..clear()
        ..addAll(last);
      _running
        ..clear()
        ..addAll(running);
      _mistakes = ms.length;
      _due = Mistakes.dueOf(ms).length;
    });
  }

  Future<void> _open(MockInfo m) async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => MockIntroPage(info: m, accent: widget.accent),
    ));
    _load();
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.accent;
    final mocks = _mocks;
    if (mocks == null) {
      return const Padding(
        padding: EdgeInsets.only(top: 60),
        child: Center(child: CircularProgressIndicator()),
      );
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('पूरा पेपर, घड़ी के साथ — ठीक असली परीक्षा की तरह.',
            style: TextStyle(fontSize: 13.5, color: P.muted, height: 1.5)),
        const SizedBox(height: 14),
        if (mocks.isEmpty)
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(18),
            decoration: BoxDecoration(
              color: P.card,
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: P.line),
            ),
            child: Column(
              children: [
                FaIcon(FontAwesomeIcons.hourglassHalf, size: 22, color: P.muted),
                const SizedBox(height: 10),
                const Text('इस परीक्षा का मॉक जल्द आ रहा है',
                    style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
                const SizedBox(height: 4),
                Text('सूची दिखने के लिए एक बार इंटरनेट चाहिए.',
                    style: TextStyle(fontSize: 12.5, color: P.muted)),
                TextButton(
                    onPressed: () => _load(force: true), child: const Text('दोबारा देखें')),
              ],
            ),
          ),
        ...mocks.map((m) => _card(m, c)),
        const SizedBox(height: 6),
        _notebook(c),
      ],
    );
  }

  Widget _card(MockInfo m, Color c) {
    final last = _last[m.id];
    final running = _running.contains(m.id);
    final label = running ? 'जारी रखें' : (last == null ? 'शुरू करें' : 'फिर से दें');
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Material(
        color: P.card,
        borderRadius: BorderRadius.circular(16),
        child: InkWell(
          borderRadius: BorderRadius.circular(16),
          onTap: () => _open(m),
          child: Container(
            padding: const EdgeInsets.all(15),
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: m.isLiveNow ? P.goldBright : P.line, width: m.isLiveNow ? 1.5 : 1),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (m.isLiveNow || m.isUpcoming)
                  Container(
                    margin: const EdgeInsets.only(bottom: 8),
                    padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 3),
                    decoration: BoxDecoration(
                      color: P.goldBright,
                      borderRadius: BorderRadius.circular(8),
                    ),
                    child: Text(m.isLiveNow ? 'लाइव — अभी दीजिए' : 'जल्द लाइव',
                        style: const TextStyle(
                            fontSize: 11.5, fontWeight: FontWeight.w800, color: P.onSaffron)),
                  ),
                Text(m.title,
                    style: const TextStyle(
                        fontSize: 15.5, fontWeight: FontWeight.w700, height: 1.35)),
                if (m.subtitle.isNotEmpty) ...[
                  const SizedBox(height: 2),
                  Text(m.subtitle, style: TextStyle(fontSize: 12.5, color: P.muted)),
                ],
                const SizedBox(height: 8),
                Text('${m.questions} प्रश्न · ${m.marks} अंक · ${_duration(m.minutes)}',
                    style: TextStyle(fontSize: 12.5, color: P.muted)),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: last == null
                          ? Text(running ? 'अधूरा छोड़ा हुआ है' : 'अभी तक नहीं दिया',
                              style: TextStyle(fontSize: 12.5, color: P.muted))
                          : Text(
                              'पिछला: ${scoreText(last.score)} / ${last.marks}'
                              '${last.rank != null ? ' · रैंक ${last.rank}' : ''}',
                              style: TextStyle(
                                  fontSize: 13, fontWeight: FontWeight.w700, color: c)),
                    ),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 13, vertical: 8),
                      decoration:
                          BoxDecoration(color: c, borderRadius: BorderRadius.circular(11)),
                      child: Text(label,
                          style: const TextStyle(
                              fontSize: 13, fontWeight: FontWeight.w800, color: P.card)),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _notebook(Color c) {
    return Material(
      color: P.card,
      borderRadius: BorderRadius.circular(16),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: () async {
          await Navigator.of(context)
              .push(MaterialPageRoute(builder: (_) => MistakesPage(accent: c)));
          _load();
        },
        child: Container(
          padding: const EdgeInsets.all(15),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(16),
            border: Border.all(color: P.line),
          ),
          child: Row(
            children: [
              Container(
                width: 38,
                height: 38,
                alignment: Alignment.center,
                decoration: BoxDecoration(
                    color: P.wrong.withOpacity(0.09), borderRadius: BorderRadius.circular(11)),
                child: const FaIcon(FontAwesomeIcons.bookBookmark, size: 15, color: P.wrong),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('ग़लती की कॉपी',
                        style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 2),
                    Text(
                      _mistakes == 0
                          ? 'मॉक के ग़लत प्रश्न यहाँ जमा होंगे'
                          : '$_mistakes प्रश्न'
                              '${_due > 0 ? ' · आज $_due दोहराने हैं' : ''}',
                      style: TextStyle(
                          fontSize: 12.5,
                          color: _due > 0 ? P.wrong : P.muted,
                          fontWeight: _due > 0 ? FontWeight.w700 : FontWeight.w400),
                    ),
                  ],
                ),
              ),
              FaIcon(FontAwesomeIcons.chevronRight, size: 12, color: P.muted),
            ],
          ),
        ),
      ),
    );
  }
}

/// शुरू करने से पहले: नियम, और पिछले प्रयास.
class MockIntroPage extends StatefulWidget {
  final MockInfo info;
  final Color accent;
  const MockIntroPage({super.key, required this.info, required this.accent});

  @override
  State<MockIntroPage> createState() => _MockIntroPageState();
}

class _MockIntroPageState extends State<MockIntroPage> {
  MockRun? _run;
  List<MockResult> _results = [];
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    final run = await MockStore.loadRun(widget.info.id);
    final res = await MockStore.results(widget.info.id);
    if (!mounted) return;
    setState(() {
      _run = run;
      _results = res;
    });
  }

  Future<MockPaper?> _paper() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    final p = await MockStore.paper(widget.info);
    if (!mounted) return null;
    setState(() {
      _busy = false;
      if (p == null) _error = 'पेपर नहीं उतर सका. इंटरनेट जाँचकर दोबारा कोशिश कीजिए.';
    });
    return p;
  }

  Future<void> _start({required bool resume}) async {
    final p = await _paper();
    if (p == null || !mounted) return;
    final run = (resume ? _run : null) ?? MockRun(leftSec: widget.info.minutes * 60);
    if (!resume) await MockStore.clearRun(widget.info.id);
    if (!mounted) return;
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => MockExamPage(paper: p, run: run, accent: widget.accent),
    ));
    _load();
  }

  Future<void> _show(MockResult r) async {
    final p = await _paper();
    if (p == null || !mounted) return;
    Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => MockResultPage(paper: p, result: r, accent: widget.accent),
    ));
  }

  @override
  Widget build(BuildContext context) {
    final m = widget.info;
    final c = widget.accent;
    final rules = [
      '${m.questions} प्रश्न, ${m.marks} अंक, समय ${_duration(m.minutes)}.',
      'हर प्रश्न ${scoreText((m.perQ * 100).round() / 100)} अंक का है. ग़लत उत्तर पर '
          '${scoreText((m.penalty * 100).round() / 100)} अंक कटेगा; छोड़े गए प्रश्न पर कुछ नहीं कटेगा.',
      'उत्तर चुनने पर सही-ग़लत नहीं दिखेगा. नतीजा और व्याख्या पेपर जमा करने के बाद मिलेंगे.',
      'उत्तर बदल सकते हैं, हटा सकते हैं, और किसी प्रश्न पर "बाद में देखूँगा" का चिह्न लगा सकते हैं.',
      'समय पूरा होते ही पेपर अपने-आप जमा हो जाएगा.',
      'बीच में ऐप बंद हो जाए तो आप वहीं से जारी रख सकते हैं.',
      'रैंक में केवल आपका पहला प्रयास गिना जाता है.',
    ];
    return Scaffold(
      backgroundColor: P.bg,
      appBar: AppBar(
        backgroundColor: P.card,
        surfaceTintColor: P.card,
        elevation: 0,
        title: const Text('मॉक टेस्ट',
            style: TextStyle(fontWeight: FontWeight.w800, fontSize: 17)),
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(18, 16, 18, 28),
          children: [
            Text(m.title,
                style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w800, height: 1.3)),
            if (m.subtitle.isNotEmpty) ...[
              const SizedBox(height: 4),
              Text(m.subtitle, style: TextStyle(fontSize: 13.5, color: P.muted)),
            ],
            const SizedBox(height: 16),
            Container(
              padding: const EdgeInsets.fromLTRB(15, 14, 15, 6),
              decoration: BoxDecoration(
                color: P.card,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: P.line),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('निर्देश',
                      style: TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
                  const SizedBox(height: 8),
                  for (int i = 0; i < rules.length; i++)
                    Padding(
                      padding: const EdgeInsets.only(bottom: 8),
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          SizedBox(
                              width: 22,
                              child: Text('${i + 1}.',
                                  style: TextStyle(
                                      fontSize: 13.5, fontWeight: FontWeight.w700, color: c))),
                          Expanded(
                              child: Text(rules[i],
                                  style: const TextStyle(fontSize: 13.5, height: 1.5))),
                        ],
                      ),
                    ),
                ],
              ),
            ),
            const SizedBox(height: 8),
            Text('यह अभ्यास-पत्र है, आयोग का प्रश्नपत्र नहीं.',
                style: TextStyle(fontSize: 12, color: P.muted)),
            const SizedBox(height: 16),
            if (_error != null)
              Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: Text(_error!, style: const TextStyle(fontSize: 13, color: P.wrong)),
              ),
            if (_busy)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Center(child: CircularProgressIndicator()),
              )
            else ...[
              if (_run != null) ...[
                _button('जहाँ छोड़ा था वहीं से जारी रखें · ${_clock(_run!.leftSec)} बाक़ी', c,
                    () => _start(resume: true)),
                const SizedBox(height: 8),
                _button('नए सिरे से शुरू करें', c, () => _start(resume: false), outline: true),
              ] else
                _button(_results.isEmpty ? 'परीक्षा शुरू करें' : 'फिर से दीजिए', c,
                    () => _start(resume: false)),
            ],
            if (_results.isNotEmpty) ...[
              const SizedBox(height: 22),
              Text('पिछले प्रयास',
                  style:
                      TextStyle(fontSize: 13, fontWeight: FontWeight.w800, color: P.muted)),
              const SizedBox(height: 8),
              ..._results.reversed.map((r) {
                final d = DateTime.fromMillisecondsSinceEpoch(r.at);
                return Container(
                  margin: const EdgeInsets.only(bottom: 8),
                  decoration: BoxDecoration(
                    color: P.card,
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: P.line),
                  ),
                  child: ListTile(
                    dense: true,
                    onTap: () => _show(r),
                    title: Text('${scoreText(r.score)} / ${r.marks}',
                        style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
                    subtitle: Text(
                        '${d.day}/${d.month}/${d.year} · सही ${r.correct}, ग़लत ${r.wrong}'
                        '${r.rank != null ? ' · रैंक ${r.rank}/${r.outOf}' : ''}',
                        style: TextStyle(fontSize: 12, color: P.muted)),
                    trailing: FaIcon(FontAwesomeIcons.chevronRight, size: 12, color: P.muted),
                  ),
                );
              }),
            ],
          ],
        ),
      ),
    );
  }

  Widget _button(String text, Color c, VoidCallback onTap, {bool outline = false}) {
    final shape = RoundedRectangleBorder(borderRadius: BorderRadius.circular(12));
    const pad = EdgeInsets.symmetric(vertical: 14, horizontal: 12);
    final label = Text(text,
        textAlign: TextAlign.center,
        style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w800));
    return SizedBox(
      width: double.infinity,
      child: outline
          ? OutlinedButton(
              style: OutlinedButton.styleFrom(
                  foregroundColor: c, side: BorderSide(color: c), padding: pad, shape: shape),
              onPressed: onTap,
              child: label)
          : FilledButton(
              style: FilledButton.styleFrom(backgroundColor: c, padding: pad, shape: shape),
              onPressed: onTap,
              child: label),
    );
  }
}

/// परीक्षा का परदा: घड़ी, एक बार में एक प्रश्न, प्रश्न-सूची, और जमा करना.
class MockExamPage extends StatefulWidget {
  final MockPaper paper;
  final MockRun run;
  final Color accent;
  const MockExamPage({super.key, required this.paper, required this.run, required this.accent});

  @override
  State<MockExamPage> createState() => _MockExamPageState();
}

class _MockExamPageState extends State<MockExamPage> with WidgetsBindingObserver {
  late final MockRun _run = widget.run;
  Timer? _timer;
  int? _pausedAt;
  bool _done = false;

  int get _n => widget.paper.questions.length;
  String get _id => widget.paper.info.id;

  @override
  void initState() {
    super.initState();
    if (_run.cur < 0 || _run.cur >= _n) _run.cur = 0;
    WidgetsBinding.instance.addObserver(this);
    _timer = Timer.periodic(const Duration(seconds: 1), (_) => _tick(1));
  }

  @override
  void dispose() {
    _timer?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  // ऐप पीछे चला जाए तो घड़ी रुकती नहीं: लौटने पर बीता समय घटा दिया जाता है.
  // ऐप पूरी तरह बंद हो जाए तो परीक्षा वहीं से शुरू होती है जहाँ आख़िरी बार सहेजी गई थी.
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (_done) return;
    if (state == AppLifecycleState.paused) {
      _pausedAt = DateTime.now().millisecondsSinceEpoch;
      MockStore.saveRun(_id, _run);
    } else if (state == AppLifecycleState.resumed && _pausedAt != null) {
      final gone = (DateTime.now().millisecondsSinceEpoch - _pausedAt!) ~/ 1000;
      _pausedAt = null;
      if (gone > 0) _tick(gone);
    }
  }

  void _tick(int sec) {
    if (_done || !mounted) return;
    setState(() => _run.leftSec = (_run.leftSec - sec).clamp(0, 1 << 30));
    if (_run.leftSec <= 0) {
      _submit(auto: true);
    } else if (_run.leftSec % 10 == 0) {
      MockStore.saveRun(_id, _run);
    }
  }

  void _go(int i) {
    if (i < 0 || i >= _n) return;
    setState(() => _run.cur = i);
  }

  void _pick(int v) {
    setState(() {
      // वही विकल्प दोबारा छूने पर उत्तर हट जाता है
      if (_run.answers[_run.cur] == v) {
        _run.answers.remove(_run.cur);
      } else {
        _run.answers[_run.cur] = v;
      }
    });
    MockStore.saveRun(_id, _run);
  }

  void _toggleMark() {
    setState(() {
      if (!_run.marked.remove(_run.cur)) _run.marked.add(_run.cur);
    });
    MockStore.saveRun(_id, _run);
  }

  Future<void> _submit({bool auto = false}) async {
    if (_done) return;
    if (!auto) {
      final left = _n - _run.answers.length;
      final ok = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Text('पेपर जमा करें?',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
          content: Text(
            'हल किए: ${_run.answers.length}\nछोड़े: $left\n'
            '"बाद में देखूँगा" वाले: ${_run.marked.length}\n\n'
            'जमा करने के बाद उत्तर नहीं बदले जा सकेंगे.',
            style: const TextStyle(fontSize: 14.5, height: 1.6),
          ),
          actions: [
            TextButton(
                onPressed: () => Navigator.of(ctx).pop(false), child: const Text('अभी नहीं')),
            FilledButton(
                style: FilledButton.styleFrom(backgroundColor: widget.accent),
                onPressed: () => Navigator.of(ctx).pop(true),
                child: const Text('जमा करें')),
          ],
        ),
      );
      if (ok != true || !mounted) return;
    }
    _done = true;
    _timer?.cancel();
    final p = widget.paper;
    // कुल लगा समय = पूरा समय − बचा समय (बीच में छोड़कर लौटने पर भी सही रहे)
    final result = MockResult.grade(p, _run, p.info.minutes * 60 - _run.leftSec);
    final first = await MockStore.addResult(result);
    final wrong = <Question>[
      for (final e in _run.answers.entries)
        if (e.key < _n && e.value != p.questions[e.key].answer) p.questions[e.key],
    ];
    final added = await Mistakes.addAll(wrong, p.info.title);
    await MockStore.clearRun(_id);
    if (!mounted) return;
    Navigator.of(context).pushReplacement(MaterialPageRoute(
      builder: (_) => MockResultPage(
        paper: p,
        result: result,
        accent: widget.accent,
        fresh: true,
        firstAttempt: first,
        newMistakes: added,
        timeUp: auto,
      ),
    ));
  }

  Future<bool> _leave() async {
    final go = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('परीक्षा बीच में छोड़ें?',
            style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
        content: const Text(
            'आपके उत्तर और बचा हुआ समय सुरक्षित रहेंगे. आप बाद में यहीं से जारी रख सकते हैं.',
            style: TextStyle(fontSize: 14.5, height: 1.5)),
        actions: [
          TextButton(
              onPressed: () => Navigator.of(ctx).pop(true), child: const Text('बाद में पूरा करूँगा')),
          FilledButton(
              style: FilledButton.styleFrom(backgroundColor: widget.accent),
              onPressed: () => Navigator.of(ctx).pop(false),
              child: const Text('जारी रखें')),
        ],
      ),
    );
    if (go == true) await MockStore.saveRun(_id, _run);
    return go == true;
  }

  void _palette() {
    final c = widget.accent;
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: P.card,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (ctx) => DraggableScrollableSheet(
        expand: false,
        initialChildSize: 0.75,
        maxChildSize: 0.92,
        builder: (ctx, scroll) => ListView(
          controller: scroll,
          padding: const EdgeInsets.fromLTRB(16, 14, 16, 24),
          children: [
            Row(
              children: [
                const Expanded(
                    child: Text('प्रश्न-सूची',
                        style: TextStyle(fontSize: 17, fontWeight: FontWeight.w800))),
                Text('हल ${_run.answers.length} / $_n',
                    style: TextStyle(fontSize: 13, fontWeight: FontWeight.w700, color: c)),
              ],
            ),
            const SizedBox(height: 10),
            Wrap(spacing: 14, runSpacing: 6, children: [
              _legend(c, Colors.white, c, 'हल किया'),
              _legend(P.card, P.ink, P.line, 'छोड़ा'),
              _legend(P.goldBright, P.onSaffron, P.goldBright, 'बाद में देखूँगा'),
            ]),
            for (final s in widget.paper.sections) ...[
              const SizedBox(height: 16),
              Text(s.name,
                  style:
                      TextStyle(fontSize: 12.5, fontWeight: FontWeight.w800, color: P.muted)),
              const SizedBox(height: 8),
              Wrap(
                spacing: 7,
                runSpacing: 7,
                children: [
                  for (int i = s.from; i < s.from + s.count && i < _n; i++) _dot(i, c, ctx),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _legend(Color bg, Color fg, Color border, String text) => Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 14,
            height: 14,
            decoration: BoxDecoration(
                color: bg, shape: BoxShape.circle, border: Border.all(color: border)),
          ),
          const SizedBox(width: 6),
          Text(text, style: TextStyle(fontSize: 12, color: P.muted)),
        ],
      );

  Widget _dot(int i, Color c, BuildContext sheet) {
    final answered = _run.answers.containsKey(i);
    final marked = _run.marked.contains(i);
    final bg = marked ? P.goldBright : (answered ? c : P.card);
    final fg = marked ? P.onSaffron : (answered ? Colors.white : P.ink);
    final here = i == _run.cur;
    return InkWell(
      customBorder: const CircleBorder(),
      onTap: () {
        Navigator.of(sheet).pop();
        _go(i);
      },
      child: Container(
        width: 38,
        height: 38,
        alignment: Alignment.center,
        decoration: BoxDecoration(
          color: bg,
          shape: BoxShape.circle,
          border: Border.all(
              color: here ? P.ink : (marked ? P.goldBright : (answered ? c : P.line)),
              width: here ? 2 : 1),
        ),
        // StackFit.expand: कोने का बिंदु पूरे गोले के कोने पर लगे, संख्या के नहीं
        child: Stack(
          fit: StackFit.expand,
          clipBehavior: Clip.none,
          alignment: Alignment.center,
          children: [
            Center(
              child: Text('${i + 1}',
                  style: TextStyle(fontSize: 12.5, fontWeight: FontWeight.w700, color: fg)),
            ),
            // चिह्नित भी है और हल भी — कोने का हरा बिंदु बताता है कि उत्तर दर्ज है
            if (marked && answered)
              Positioned(
                  top: -3,
                  right: -3,
                  child: Container(
                      width: 12,
                      height: 12,
                      decoration: BoxDecoration(
                          color: c,
                          shape: BoxShape.circle,
                          border: Border.all(color: P.card, width: 2)))),
          ],
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.accent;
    final i = _run.cur;
    final q = widget.paper.questions[i];
    final low = _run.leftSec <= 300;
    final marked = _run.marked.contains(i);
    final picked = _run.answers[i];

    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) async {
        if (didPop || _done) return;
        if (await _leave() && context.mounted) Navigator.of(context).pop();
      },
      child: Scaffold(
        backgroundColor: P.bg,
        appBar: AppBar(
          backgroundColor: P.card,
          surfaceTintColor: P.card,
          elevation: 0,
          titleSpacing: 0,
          title: Container(
            padding: const EdgeInsets.symmetric(horizontal: 11, vertical: 5),
            decoration: BoxDecoration(
              color: (low ? P.wrong : c).withOpacity(0.10),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                FaIcon(FontAwesomeIcons.clock, size: 13, color: low ? P.wrong : c),
                const SizedBox(width: 7),
                Text(_clock(_run.leftSec),
                    style: TextStyle(
                        fontSize: 16,
                        fontWeight: FontWeight.w800,
                        fontFeatures: const [FontFeature.tabularFigures()],
                        color: low ? P.wrong : c)),
              ],
            ),
          ),
          actions: [
            IconButton(
              tooltip: 'प्रश्न-सूची',
              onPressed: _palette,
              icon: const FaIcon(FontAwesomeIcons.tableCells, size: 17),
            ),
            Padding(
              padding: const EdgeInsets.only(right: 10, left: 2),
              child: FilledButton(
                style: FilledButton.styleFrom(
                  backgroundColor: c,
                  padding: const EdgeInsets.symmetric(horizontal: 14),
                  minimumSize: const Size(0, 36),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                ),
                onPressed: () => _submit(),
                child: const Text('जमा करें',
                    style: TextStyle(fontSize: 13.5, fontWeight: FontWeight.w800)),
              ),
            ),
          ],
        ),
        body: SafeArea(
          child: Column(
            children: [
              LinearProgressIndicator(
                value: _run.answers.length / _n,
                minHeight: 3,
                backgroundColor: P.line,
                color: c,
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 9, 16, 7),
                child: Row(
                  children: [
                    Text('प्रश्न ${i + 1} / $_n',
                        style: const TextStyle(fontSize: 13.5, fontWeight: FontWeight.w800)),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(widget.paper.sectionOf(i),
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: TextStyle(fontSize: 12.5, color: P.muted)),
                    ),
                    if (marked)
                      const FaIcon(FontAwesomeIcons.solidBookmark,
                          size: 13, color: P.goldBright),
                  ],
                ),
              ),
              Expanded(
                child: QuestionCard(
                  q: q,
                  number: i + 1,
                  total: _n,
                  selected: picked,
                  onSelect: _pick,
                  examMode: true,
                  onNext: i + 1 < _n ? () => _go(i + 1) : null,
                  onPrev: i > 0 ? () => _go(i - 1) : null,
                ),
              ),
              Container(
                padding: const EdgeInsets.fromLTRB(10, 8, 10, 8),
                decoration: const BoxDecoration(
                  color: P.card,
                  border: Border(top: BorderSide(color: P.line)),
                ),
                child: Row(
                  children: [
                    _nav(FontAwesomeIcons.arrowLeft, 'पिछला', i > 0 ? () => _go(i - 1) : null),
                    Expanded(
                      child: TextButton.icon(
                        onPressed: _toggleMark,
                        icon: FaIcon(
                            marked
                                ? FontAwesomeIcons.solidBookmark
                                : FontAwesomeIcons.bookmark,
                            size: 13,
                            color: marked ? P.gold : P.muted),
                        label: Text(marked ? 'चिह्न हटाएँ' : 'बाद में देखूँगा',
                            style: TextStyle(
                                fontSize: 12.5,
                                fontWeight: FontWeight.w700,
                                color: marked ? P.gold : P.muted)),
                      ),
                    ),
                    i + 1 < _n
                        ? FilledButton.icon(
                            style: FilledButton.styleFrom(
                              backgroundColor: c,
                              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 11),
                              shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(11)),
                            ),
                            onPressed: () => _go(i + 1),
                            iconAlignment: IconAlignment.end,
                            icon: const FaIcon(FontAwesomeIcons.arrowRight, size: 12),
                            label: const Text('अगला',
                                style: TextStyle(fontSize: 14, fontWeight: FontWeight.w800)),
                          )
                        : FilledButton(
                            style: FilledButton.styleFrom(
                              backgroundColor: P.right,
                              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 11),
                              shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(11)),
                            ),
                            onPressed: () => _submit(),
                            child: const Text('जमा करें',
                                style: TextStyle(fontSize: 14, fontWeight: FontWeight.w800)),
                          ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _nav(FaIconData icon, String label, VoidCallback? onTap) => TextButton.icon(
        onPressed: onTap,
        icon: FaIcon(icon, size: 12),
        label: Text(label, style: const TextStyle(fontSize: 13.5, fontWeight: FontWeight.w700)),
      );
}
