import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:font_awesome_flutter/font_awesome_flutter.dart';
import 'package:path_provider/path_provider.dart';
import 'package:share_plus/share_plus.dart';

import '../models.dart';
import '../question_card.dart';
import 'mistakes.dart';
import 'mock_data.dart';
import 'mock_pages.dart' show scoreText;

const String _playLink = 'https://play.google.com/store/apps/details?id=com.brahmastra.app';

String _took(int sec) {
  final h = sec ~/ 3600, m = (sec % 3600) ~/ 60;
  if (h > 0) return '$h घं $m मि';
  return m > 0 ? '$m मिनट' : '$sec सेकंड';
}

/// नतीजा: अंक, रैंक, विषय-वार तालिका, और आगे के रास्ते.
class MockResultPage extends StatefulWidget {
  final MockPaper paper;
  final MockResult result;
  final Color accent;

  /// अभी-अभी जमा हुआ है: रैंक server से माँगी जाएगी.
  final bool fresh;
  final bool firstAttempt;
  final int newMistakes;
  final bool timeUp;

  const MockResultPage({
    super.key,
    required this.paper,
    required this.result,
    required this.accent,
    this.fresh = false,
    this.firstAttempt = false,
    this.newMistakes = 0,
    this.timeUp = false,
  });

  @override
  State<MockResultPage> createState() => _MockResultPageState();
}

class _MockResultPageState extends State<MockResultPage> {
  bool _ranking = false;

  MockResult get r => widget.result;

  @override
  void initState() {
    super.initState();
    if (widget.fresh || r.rank == null) _fetchRank();
  }

  Future<void> _fetchRank() async {
    setState(() => _ranking = true);
    final got = await MockStore.rank(r, firstAttempt: widget.fresh && widget.firstAttempt);
    if (!mounted) return;
    setState(() {
      _ranking = false;
      if (got != null) {
        r.rank = got.rank;
        r.outOf = got.outOf;
      }
    });
    // सूची और "पिछले प्रयास" में रैंक दिखे, इसलिए सहेज लेते हैं (केवल ताज़ा नतीजे में)
    if (got != null && widget.fresh) MockStore.updateLast(r);
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.accent;
    return Scaffold(
      backgroundColor: P.bg,
      appBar: AppBar(
        backgroundColor: P.card,
        surfaceTintColor: P.card,
        elevation: 0,
        title: const Text('नतीजा',
            style: TextStyle(fontWeight: FontWeight.w800, fontSize: 17)),
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(18, 14, 18, 28),
          children: [
            if (widget.timeUp)
              Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: Text('समय पूरा हो गया, इसलिए पेपर अपने-आप जमा हो गया.',
                    style: TextStyle(fontSize: 13, color: P.muted)),
              ),
            _hero(c),
            const SizedBox(height: 14),
            _sections(c),
            const SizedBox(height: 14),
            if (widget.newMistakes > 0)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Text(
                    '${widget.newMistakes} ग़लत प्रश्न आपकी "ग़लती की कॉपी" में जुड़ गए; '
                    'वे कल से दोहराने के लिए लौटेंगे.',
                    style: TextStyle(fontSize: 13, height: 1.5, color: P.muted)),
              ),
            _action(FontAwesomeIcons.listCheck, 'उत्तर और व्याख्या देखें', c, () {
              Navigator.of(context).push(MaterialPageRoute(
                builder: (_) => MockReviewPage(paper: widget.paper, result: r, accent: c),
              ));
            }, filled: true),
            const SizedBox(height: 8),
            _action(FontAwesomeIcons.shareNodes, 'स्कोरकार्ड शेयर करें', c, () {
              showScoreCard(context, widget.paper.info, r, c);
            }),
            const SizedBox(height: 8),
            _action(FontAwesomeIcons.bookBookmark, 'ग़लती की कॉपी खोलें', c, () {
              Navigator.of(context)
                  .push(MaterialPageRoute(builder: (_) => MistakesPage(accent: c)));
            }),
          ],
        ),
      ),
    );
  }

  Widget _hero(Color c) {
    return Container(
      padding: const EdgeInsets.fromLTRB(18, 18, 18, 16),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(20),
        gradient: const LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [P.brand, P.brandDeep],
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(widget.paper.info.title,
              style: TextStyle(
                  fontSize: 13, fontWeight: FontWeight.w600, color: Colors.white.withOpacity(0.8))),
          const SizedBox(height: 10),
          Row(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Text(scoreText(r.score),
                  style: const TextStyle(
                      fontSize: 44, height: 1, fontWeight: FontWeight.w800, color: Colors.white)),
              Padding(
                padding: const EdgeInsets.only(left: 6, bottom: 5),
                child: Text('/ ${r.marks} अंक',
                    style: TextStyle(fontSize: 15, color: Colors.white.withOpacity(0.8))),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 11, vertical: 6),
            decoration: BoxDecoration(
              color: P.goldBright,
              borderRadius: BorderRadius.circular(10),
            ),
            child: Text(
              _ranking
                  ? 'रैंक निकाली जा रही है…'
                  : r.rank != null
                      ? 'रैंक ${r.rank} / ${r.outOf}'
                      : 'रैंक के लिए इंटरनेट चाहिए',
              style: const TextStyle(
                  fontSize: 13.5, fontWeight: FontWeight.w800, color: P.onSaffron),
            ),
          ),
          if (!_ranking && r.rank == null)
            TextButton(
              style: TextButton.styleFrom(
                  foregroundColor: Colors.white, padding: EdgeInsets.zero),
              onPressed: _fetchRank,
              child: const Text('दोबारा कोशिश करें', style: TextStyle(fontSize: 12.5)),
            ),
          const SizedBox(height: 14),
          Row(
            children: [
              _stat('सही', '${r.correct}'),
              _stat('ग़लत', '${r.wrong}'),
              _stat('छोड़े', '${r.skipped}'),
              _stat('सटीकता', '${r.accuracy}%'),
              _stat('समय', _took(r.tookSec)),
            ],
          ),
        ],
      ),
    );
  }

  Widget _stat(String label, String value) => Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(value,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(
                    fontSize: 15, fontWeight: FontWeight.w800, color: Colors.white)),
            Text(label, style: TextStyle(fontSize: 11, color: Colors.white.withOpacity(0.7))),
          ],
        ),
      );

  Widget _sections(Color c) {
    return Container(
      padding: const EdgeInsets.fromLTRB(14, 13, 14, 6),
      decoration: BoxDecoration(
        color: P.card,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: P.line),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('खंड-वार प्रदर्शन',
              style: TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
          const SizedBox(height: 10),
          for (final s in r.sections)
            Padding(
              padding: const EdgeInsets.only(bottom: 11),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Expanded(
                          child: Text(s.name,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600))),
                      Text('${s.correct} / ${s.total}',
                          style: TextStyle(
                              fontSize: 13, fontWeight: FontWeight.w800, color: c)),
                    ],
                  ),
                  const SizedBox(height: 5),
                  // हरा = सही, लाल = ग़लत, बाक़ी = छोड़े
                  ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: SizedBox(
                      height: 6,
                      child: Row(
                        children: [
                          if (s.correct > 0)
                            Expanded(flex: s.correct, child: Container(color: P.right)),
                          if (s.wrong > 0)
                            Expanded(flex: s.wrong, child: Container(color: P.wrong)),
                          if (s.skipped > 0)
                            Expanded(flex: s.skipped, child: Container(color: P.line)),
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Widget _action(FaIconData icon, String text, Color c, VoidCallback onTap,
      {bool filled = false}) {
    final shape = RoundedRectangleBorder(borderRadius: BorderRadius.circular(12));
    const pad = EdgeInsets.symmetric(vertical: 13);
    final label =
        Text(text, style: const TextStyle(fontSize: 14.5, fontWeight: FontWeight.w800));
    return SizedBox(
      width: double.infinity,
      child: filled
          ? FilledButton.icon(
              style: FilledButton.styleFrom(backgroundColor: c, padding: pad, shape: shape),
              onPressed: onTap,
              icon: FaIcon(icon, size: 14),
              label: label)
          : OutlinedButton.icon(
              style: OutlinedButton.styleFrom(
                  foregroundColor: c, side: BorderSide(color: c.withOpacity(0.5)), padding: pad, shape: shape),
              onPressed: onTap,
              icon: FaIcon(icon, size: 14),
              label: label),
    );
  }
}

/// समीक्षा: हर प्रश्न पर आपका उत्तर, सही उत्तर और व्याख्या.
class MockReviewPage extends StatefulWidget {
  final MockPaper paper;
  final MockResult result;
  final Color accent;
  const MockReviewPage(
      {super.key, required this.paper, required this.result, required this.accent});

  @override
  State<MockReviewPage> createState() => _MockReviewPageState();
}

class _MockReviewPageState extends State<MockReviewPage> {
  /// 0 सभी, 1 ग़लत, 2 छोड़े, 3 सही
  int _filter = 1;
  int _pos = 0;

  List<int> get _items {
    final qs = widget.paper.questions;
    final a = widget.result.answers;
    return [
      for (int i = 0; i < qs.length; i++)
        if (_filter == 0 ||
            (_filter == 1 && a[i] != null && a[i] != qs[i].answer) ||
            (_filter == 2 && a[i] == null) ||
            (_filter == 3 && a[i] == qs[i].answer))
          i,
    ];
  }

  @override
  void initState() {
    super.initState();
    // ग़लत कोई न हो तो सीधे पूरी सूची
    if (_items.isEmpty) _filter = 0;
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.accent;
    final items = _items;
    final r = widget.result;
    final labels = [
      'सभी ${r.total}',
      'ग़लत ${r.wrong}',
      'छोड़े ${r.skipped}',
      'सही ${r.correct}',
    ];
    final has = items.isNotEmpty;
    final pos = has ? _pos.clamp(0, items.length - 1) : 0;
    final i = has ? items[pos] : 0;
    final picked = r.answers[i];

    return Scaffold(
      backgroundColor: P.bg,
      appBar: AppBar(
        backgroundColor: P.card,
        surfaceTintColor: P.card,
        elevation: 0,
        title: const Text('उत्तर और व्याख्या',
            style: TextStyle(fontWeight: FontWeight.w800, fontSize: 17)),
      ),
      body: SafeArea(
        child: Column(
          children: [
            SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.fromLTRB(14, 10, 14, 6),
              child: Row(
                children: [
                  for (int f = 0; f < labels.length; f++)
                    Padding(
                      padding: const EdgeInsets.only(right: 8),
                      child: ChoiceChip(
                        label: Text(labels[f],
                            style: TextStyle(
                                fontSize: 12.5,
                                fontWeight: FontWeight.w700,
                                color: _filter == f ? Colors.white : P.ink)),
                        selected: _filter == f,
                        showCheckmark: false,
                        selectedColor: c,
                        backgroundColor: P.card,
                        side: BorderSide(color: _filter == f ? c : P.line),
                        onSelected: (_) => setState(() {
                          _filter = f;
                          _pos = 0;
                        }),
                      ),
                    ),
                ],
              ),
            ),
            if (!has)
              Expanded(
                child: Center(
                  child: Text('इस सूची में कोई प्रश्न नहीं है.',
                      style: TextStyle(fontSize: 14, color: P.muted)),
                ),
              )
            else ...[
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 6),
                child: Row(
                  children: [
                    Text('प्रश्न ${i + 1}',
                        style: const TextStyle(fontSize: 13.5, fontWeight: FontWeight.w800)),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        picked == null
                            ? 'आपने छोड़ा था'
                            : 'आपका उत्तर: ${picked < kLetters.length ? kLetters[picked] : picked + 1}',
                        style: TextStyle(
                            fontSize: 12.5,
                            fontWeight: FontWeight.w700,
                            color: picked == null
                                ? P.muted
                                : (picked == widget.paper.questions[i].answer
                                    ? P.right
                                    : P.wrong)),
                      ),
                    ),
                    Text('${pos + 1} / ${items.length}',
                        style: TextStyle(fontSize: 12.5, color: P.muted)),
                  ],
                ),
              ),
              Expanded(
                child: QuestionCard(
                  key: ValueKey('rev-$i'),
                  q: widget.paper.questions[i],
                  number: i + 1,
                  total: r.total,
                  selected: picked,
                  onSelect: (_) {},
                  reveal: true,
                  onNext: pos + 1 < items.length ? () => setState(() => _pos = pos + 1) : null,
                  onPrev: pos > 0 ? () => setState(() => _pos = pos - 1) : null,
                ),
              ),
              Container(
                padding: const EdgeInsets.fromLTRB(10, 8, 10, 8),
                decoration: const BoxDecoration(
                  color: P.card,
                  border: Border(top: BorderSide(color: P.line)),
                ),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    TextButton.icon(
                      onPressed: pos > 0 ? () => setState(() => _pos = pos - 1) : null,
                      icon: const FaIcon(FontAwesomeIcons.arrowLeft, size: 12),
                      label: const Text('पिछला',
                          style: TextStyle(fontSize: 13.5, fontWeight: FontWeight.w700)),
                    ),
                    FilledButton.icon(
                      style: FilledButton.styleFrom(
                        backgroundColor: c,
                        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 11),
                        shape:
                            RoundedRectangleBorder(borderRadius: BorderRadius.circular(11)),
                      ),
                      onPressed: pos + 1 < items.length
                          ? () => setState(() => _pos = pos + 1)
                          : null,
                      iconAlignment: IconAlignment.end,
                      icon: const FaIcon(FontAwesomeIcons.arrowRight, size: 12),
                      label: const Text('अगला',
                          style: TextStyle(fontSize: 14, fontWeight: FontWeight.w800)),
                    ),
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// स्कोरकार्ड: एक तस्वीर जो WhatsApp/Telegram पर भेजी जा सके.
///
/// नाम केवल इसी तस्वीर पर छपता है और फ़ोन में ही रहता है; server पर नहीं जाता.
Future<void> showScoreCard(BuildContext context, MockInfo info, MockResult r, Color c) async {
  final name = await MockStore.name();
  if (!context.mounted) return;
  await showDialog<void>(
    context: context,
    builder: (_) => _ScoreCardDialog(info: info, result: r, accent: c, name: name),
  );
}

class _ScoreCardDialog extends StatefulWidget {
  final MockInfo info;
  final MockResult result;
  final Color accent;
  final String name;
  const _ScoreCardDialog(
      {required this.info, required this.result, required this.accent, required this.name});

  @override
  State<_ScoreCardDialog> createState() => _ScoreCardDialogState();
}

class _ScoreCardDialogState extends State<_ScoreCardDialog> {
  final _boundary = GlobalKey();
  late final _name = TextEditingController(text: widget.name);
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _share() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await MockStore.setName(_name.text);
      // नाम बदलने के बाद कार्ड दोबारा बन जाए, तब तस्वीर लें
      await Future<void>.delayed(const Duration(milliseconds: 80));
      final obj = _boundary.currentContext!.findRenderObject() as RenderRepaintBoundary;
      final image = await obj.toImage(pixelRatio: 3);
      final bytes = (await image.toByteData(format: ui.ImageByteFormat.png))!;
      final png = bytes.buffer.asUint8List();
      // ब्राउज़र में फ़ाइल लिखने की जगह नहीं होती — वहाँ तस्वीर सीधे भेजते हैं
      final XFile shot;
      if (kIsWeb) {
        shot = XFile.fromData(png,
            name: 'brahmastra-scorecard.png', mimeType: 'image/png');
      } else {
        final dir = await getTemporaryDirectory();
        final file = File('${dir.path}/brahmastra-scorecard.png');
        await file.writeAsBytes(png);
        shot = XFile(file.path, mimeType: 'image/png');
      }
      final r = widget.result;
      await Share.shareXFiles(
        [shot],
        text: '${widget.info.title} में मेरे ${scoreText(r.score)} / ${r.marks} अंक आए'
            '${r.rank != null ? ', रैंक ${r.rank}' : ''}. '
            'यह मुफ़्त मॉक आप भी दीजिए — ब्रह्मास्त्र ऐप: $_playLink',
      );
      if (mounted) Navigator.of(context).pop();
    } catch (_) {
      if (mounted) setState(() => _error = 'शेयर नहीं हो सका. दोबारा कोशिश कीजिए.');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final r = widget.result;
    return Dialog(
      insetPadding: const EdgeInsets.symmetric(horizontal: 18, vertical: 24),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(14),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            RepaintBoundary(
              key: _boundary,
              child: Container(
                width: double.infinity,
                padding: const EdgeInsets.fromLTRB(20, 20, 20, 16),
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(16),
                  gradient: const LinearGradient(
                    begin: Alignment.topLeft,
                    end: Alignment.bottomRight,
                    colors: [P.brand, P.brandDeep],
                  ),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        ClipRRect(
                          borderRadius: BorderRadius.circular(9),
                          child: Image.asset('assets/images/logo.png', width: 36, height: 36),
                        ),
                        const SizedBox(width: 10),
                        const Text('ब्रह्मास्त्र',
                            style: TextStyle(
                                fontSize: 20, fontWeight: FontWeight.w800, color: Colors.white)),
                        const Spacer(),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 3),
                          decoration: BoxDecoration(
                              color: P.goldBright, borderRadius: BorderRadius.circular(8)),
                          child: const Text('मॉक टेस्ट',
                              style: TextStyle(
                                  fontSize: 11.5,
                                  fontWeight: FontWeight.w800,
                                  color: P.onSaffron)),
                        ),
                      ],
                    ),
                    const SizedBox(height: 16),
                    ValueListenableBuilder<TextEditingValue>(
                      valueListenable: _name,
                      builder: (_, v, __) => v.text.trim().isEmpty
                          ? const SizedBox.shrink()
                          : Padding(
                              padding: const EdgeInsets.only(bottom: 4),
                              child: Text(v.text.trim(),
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(
                                      fontSize: 18,
                                      fontWeight: FontWeight.w800,
                                      color: Colors.white)),
                            ),
                    ),
                    Text(widget.info.title,
                        style:
                            TextStyle(fontSize: 13, color: Colors.white.withOpacity(0.82))),
                    const SizedBox(height: 14),
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Text(scoreText(r.score),
                            style: const TextStyle(
                                fontSize: 50,
                                height: 1,
                                fontWeight: FontWeight.w800,
                                color: P.goldBright)),
                        Padding(
                          padding: const EdgeInsets.only(left: 6, bottom: 6),
                          child: Text('/ ${r.marks}',
                              style: TextStyle(
                                  fontSize: 17, color: Colors.white.withOpacity(0.85))),
                        ),
                        const Spacer(),
                        if (r.rank != null)
                          Column(
                            crossAxisAlignment: CrossAxisAlignment.end,
                            children: [
                              Text('रैंक',
                                  style: TextStyle(
                                      fontSize: 12, color: Colors.white.withOpacity(0.75))),
                              Text('${r.rank}',
                                  style: const TextStyle(
                                      fontSize: 30,
                                      height: 1.1,
                                      fontWeight: FontWeight.w800,
                                      color: Colors.white)),
                              Text('${r.outOf} में से',
                                  style: TextStyle(
                                      fontSize: 11.5, color: Colors.white.withOpacity(0.75))),
                            ],
                          ),
                      ],
                    ),
                    const SizedBox(height: 14),
                    Text('सही ${r.correct}  ·  ग़लत ${r.wrong}  ·  छोड़े ${r.skipped}  ·  सटीकता ${r.accuracy}%',
                        style: const TextStyle(
                            fontSize: 12.5, fontWeight: FontWeight.w600, color: Colors.white)),
                    const SizedBox(height: 14),
                    Container(height: 1, color: Colors.white.withOpacity(0.18)),
                    const SizedBox(height: 10),
                    const Text('यह मुफ़्त मॉक आप भी दीजिए — Google Play पर "Brahmastra"',
                        style: TextStyle(
                            fontSize: 12, fontWeight: FontWeight.w700, color: P.goldBright)),
                    const SizedBox(height: 3),
                    Text('अभ्यास मॉक, आयोग का प्रश्नपत्र नहीं · यह सरकारी ऐप नहीं है',
                        style:
                            TextStyle(fontSize: 9.5, color: Colors.white.withOpacity(0.65))),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _name,
              maxLength: 30,
              textCapitalization: TextCapitalization.words,
              decoration: InputDecoration(
                labelText: 'कार्ड पर आपका नाम (चाहें तो)',
                helperText: 'नाम केवल इस तस्वीर पर छपता है.',
                counterText: '',
                isDense: true,
                border: OutlineInputBorder(borderRadius: BorderRadius.circular(11)),
              ),
            ),
            if (_error != null)
              Padding(
                padding: const EdgeInsets.only(top: 8),
                child: Text(_error!, style: const TextStyle(fontSize: 12.5, color: P.wrong)),
              ),
            const SizedBox(height: 12),
            SizedBox(
              width: double.infinity,
              child: FilledButton.icon(
                style: FilledButton.styleFrom(
                  backgroundColor: widget.accent,
                  padding: const EdgeInsets.symmetric(vertical: 13),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
                onPressed: _busy ? null : _share,
                icon: _busy
                    ? const SizedBox(
                        width: 14,
                        height: 14,
                        child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : const FaIcon(FontAwesomeIcons.shareNodes, size: 14),
                label: const Text('शेयर करें',
                    style: TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
