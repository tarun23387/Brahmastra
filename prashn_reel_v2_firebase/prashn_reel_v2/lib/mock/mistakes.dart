import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:font_awesome_flutter/font_awesome_flutter.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../models.dart';
import '../question_card.dart';

/// "ग़लती की कॉपी" — मॉक में ग़लत हुए प्रश्न, जो तय अंतराल पर दोबारा पूछे जाते हैं.
///
/// हर ग़लत प्रश्न 1 दिन बाद लौटता है. सही हुआ तो 3 दिन बाद, फिर 7 दिन बाद, और
/// तीसरी बार सही होने पर कॉपी से निकल जाता है. बीच में ग़लत हुआ तो फिर 1 दिन से शुरू.
/// सब कुछ फ़ोन में ही रहता है; इंटरनेट या लॉगिन नहीं चाहिए.
class Mistake {
  final Question q;
  final String source;
  int box;
  int due;
  Mistake(this.q, this.source, this.box, this.due);

  Map<String, dynamic> toMap() => {'q': q.toMap(), 's': source, 'b': box, 'd': due};

  static Mistake? fromMap(dynamic raw) {
    if (raw is! Map || raw['q'] is! Map) return null;
    final m = Map<String, dynamic>.from(raw['q'] as Map);
    final q = Question.fromMap('${m['id']}', m);
    if (q == null) return null;
    return Mistake(q, '${raw['s'] ?? ''}', raw['b'] is int ? raw['b'] as int : 0,
        raw['d'] is int ? raw['d'] as int : 0);
  }
}

class Mistakes {
  static const _key = 'mistakes_v1';
  static const List<int> _gapDays = [1, 3, 7];

  /// कॉपी बहुत बड़ी न हो — सबसे पुराने प्रश्न पहले हटते हैं.
  static const int _max = 400;

  static int _after(int box) =>
      DateTime.now().add(Duration(days: _gapDays[box.clamp(0, 2)])).millisecondsSinceEpoch;

  static Future<List<Mistake>> all() async {
    final prefs = await SharedPreferences.getInstance();
    try {
      final raw = prefs.getString(_key);
      if (raw == null) return [];
      return (jsonDecode(raw) as List).map(Mistake.fromMap).whereType<Mistake>().toList();
    } catch (_) {
      return [];
    }
  }

  static Future<void> _save(List<Mistake> list) async {
    final prefs = await SharedPreferences.getInstance();
    final keep = list.length > _max ? list.sublist(list.length - _max) : list;
    await prefs.setString(_key, jsonEncode(keep.map((m) => m.toMap()).toList()));
  }

  /// मॉक के ग़लत प्रश्न जोड़ता है. लौटाता है: कितने नए जुड़े.
  static Future<int> addAll(List<Question> wrong, String source) async {
    if (wrong.isEmpty) return 0;
    final list = await all();
    final have = {for (final m in list) m.q.id};
    int added = 0;
    for (final q in wrong) {
      if (have.contains(q.id)) {
        // पहले से है और फिर ग़लत हुआ — गिनती दोबारा शुरू
        final m = list.firstWhere((x) => x.q.id == q.id);
        m.box = 0;
        m.due = _after(0);
        continue;
      }
      list.add(Mistake(q, source, 0, _after(0)));
      added++;
    }
    await _save(list);
    return added;
  }

  static List<Mistake> dueOf(List<Mistake> list) {
    final now = DateTime.now().millisecondsSinceEpoch;
    return list.where((m) => m.due <= now).toList();
  }

  /// दोहराने का नतीजा दर्ज करता है.
  static Future<void> answered(String id, bool correct) async {
    final list = await all();
    final i = list.indexWhere((m) => m.q.id == id);
    if (i < 0) return;
    final m = list[i];
    if (!correct) {
      m.box = 0;
      m.due = _after(0);
    } else if (m.box >= 2) {
      list.removeAt(i);
    } else {
      m.box++;
      m.due = _after(m.box);
    }
    await _save(list);
  }
}

/// कॉपी का पन्ना: आज दोहराने वाले प्रश्न, और पूरी सूची.
class MistakesPage extends StatefulWidget {
  final Color accent;
  const MistakesPage({super.key, required this.accent});

  @override
  State<MistakesPage> createState() => _MistakesPageState();
}

class _MistakesPageState extends State<MistakesPage> {
  List<Mistake> _all = [];
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    final list = await Mistakes.all();
    if (!mounted) return;
    setState(() {
      _all = list;
      _loading = false;
    });
  }

  String _when(Mistake m) {
    final days = ((m.due - DateTime.now().millisecondsSinceEpoch) / 86400000).ceil();
    if (days <= 0) return 'आज';
    return days == 1 ? 'कल' : '$days दिन बाद';
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.accent;
    final due = Mistakes.dueOf(_all);
    return Scaffold(
      backgroundColor: P.bg,
      appBar: AppBar(
        backgroundColor: P.card,
        surfaceTintColor: P.card,
        elevation: 0,
        title: const Text('ग़लती की कॉपी',
            style: TextStyle(fontWeight: FontWeight.w800, fontSize: 17)),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : ListView(
              padding: const EdgeInsets.fromLTRB(18, 16, 18, 28),
              children: [
                Container(
                  padding: const EdgeInsets.all(16),
                  decoration: BoxDecoration(
                    color: P.card,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: P.line),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        _all.isEmpty
                            ? 'अभी कॉपी ख़ाली है'
                            : due.isEmpty
                                ? 'आज दोहराने को कुछ नहीं'
                                : 'आज ${due.length} प्रश्न दोहराने हैं',
                        style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w800),
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'मॉक में जो प्रश्न ग़लत होते हैं, वे यहाँ जमा हो जाते हैं. हर प्रश्न '
                        '1 दिन, फिर 3 दिन, फिर 7 दिन बाद लौटता है; तीन बार सही करने पर '
                        'कॉपी से निकल जाता है.',
                        style: TextStyle(fontSize: 13, height: 1.55, color: P.muted),
                      ),
                      if (due.isNotEmpty) ...[
                        const SizedBox(height: 14),
                        SizedBox(
                          width: double.infinity,
                          child: FilledButton(
                            style: FilledButton.styleFrom(
                              backgroundColor: c,
                              padding: const EdgeInsets.symmetric(vertical: 13),
                              shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(12)),
                            ),
                            onPressed: () async {
                              await Navigator.of(context).push(MaterialPageRoute(
                                builder: (_) => _ReviseRun(items: due, accent: c),
                              ));
                              _load();
                            },
                            child: const Text('दोहराना शुरू करें',
                                style: TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
                if (_all.isNotEmpty) ...[
                  const SizedBox(height: 20),
                  Text('कॉपी में ${_all.length} प्रश्न',
                      style: TextStyle(
                          fontSize: 13, fontWeight: FontWeight.w800, color: P.muted)),
                  const SizedBox(height: 10),
                  ..._all.reversed.map((m) {
                    final sub = subjectOf(m.q.subject);
                    return Container(
                      margin: const EdgeInsets.only(bottom: 8),
                      padding: const EdgeInsets.fromLTRB(13, 11, 13, 11),
                      decoration: BoxDecoration(
                        color: P.card,
                        borderRadius: BorderRadius.circular(12),
                        border: Border.all(color: P.line),
                      ),
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(m.q.question.split('\n').first,
                                    maxLines: 2,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(fontSize: 14, height: 1.4)),
                                const SizedBox(height: 4),
                                Text('${sub.label} · सही उत्तर: ${m.q.options[m.q.answer]}',
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: TextStyle(fontSize: 12, color: P.muted)),
                              ],
                            ),
                          ),
                          const SizedBox(width: 10),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                            decoration: BoxDecoration(
                              color: c.withOpacity(0.10),
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Text(_when(m),
                                style: TextStyle(
                                    fontSize: 11.5, fontWeight: FontWeight.w700, color: c)),
                          ),
                        ],
                      ),
                    );
                  }),
                ],
              ],
            ),
    );
  }
}

/// आज के प्रश्न एक-एक करके. यहाँ उत्तर तुरंत दिखता है, क्योंकि यह अभ्यास है, परीक्षा नहीं.
class _ReviseRun extends StatefulWidget {
  final List<Mistake> items;
  final Color accent;
  const _ReviseRun({required this.items, required this.accent});

  @override
  State<_ReviseRun> createState() => _ReviseRunState();
}

class _ReviseRunState extends State<_ReviseRun> {
  int _i = 0;
  int? _picked;
  int _right = 0;

  void _pick(int v) {
    if (_picked != null) return;
    final q = widget.items[_i].q;
    final ok = v == q.answer;
    setState(() {
      _picked = v;
      if (ok) _right++;
    });
    Mistakes.answered(q.id, ok);
  }

  void _next() {
    if (_i + 1 >= widget.items.length) {
      Navigator.of(context).pop();
      return;
    }
    setState(() {
      _i++;
      _picked = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    final n = widget.items.length;
    final last = _i + 1 >= n;
    return Scaffold(
      backgroundColor: P.bg,
      appBar: AppBar(
        backgroundColor: P.card,
        surfaceTintColor: P.card,
        elevation: 0,
        title: Text('दोहराव ${_i + 1} / $n · सही $_right',
            style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
      ),
      body: SafeArea(
        child: Column(
          children: [
            Expanded(
              child: QuestionCard(
                q: widget.items[_i].q,
                number: _i + 1,
                total: n,
                selected: _picked,
                onSelect: _pick,
              ),
            ),
            if (_picked != null)
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 6, 16, 12),
                child: SizedBox(
                  width: double.infinity,
                  child: FilledButton.icon(
                    style: FilledButton.styleFrom(
                      backgroundColor: widget.accent,
                      padding: const EdgeInsets.symmetric(vertical: 13),
                      shape:
                          RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                    ),
                    onPressed: _next,
                    icon: FaIcon(last ? FontAwesomeIcons.check : FontAwesomeIcons.arrowRight,
                        size: 14),
                    label: Text(last ? 'पूरा हुआ' : 'अगला प्रश्न',
                        style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w800)),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
