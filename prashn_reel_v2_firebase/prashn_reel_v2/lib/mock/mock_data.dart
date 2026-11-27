import 'dart:convert';
import 'dart:math';

import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../models.dart';
import '../repository.dart';

/// मॉक प्रश्नपत्र की छोटी जानकारी — सूची में दिखाने के लिए (`mocks/_index`).
class MockInfo {
  final String id;
  final String exam;
  final String title;
  final String subtitle;
  final int minutes;
  final int marks;

  /// ग़लत उत्तर पर प्रश्न के अंकों का कितना हिस्सा कटता है (1/3).
  final double negative;
  final int questions;
  final int version;
  final DateTime? liveFrom;
  final DateTime? liveTo;

  const MockInfo({
    required this.id,
    required this.exam,
    required this.title,
    required this.subtitle,
    required this.minutes,
    required this.marks,
    required this.negative,
    required this.questions,
    required this.version,
    this.liveFrom,
    this.liveTo,
  });

  /// एक प्रश्न के अंक — RO/ARO में 1, UPPCS में 200/150 = 1.33.
  double get perQ => questions == 0 ? 0 : marks / questions;
  double get penalty => perQ * negative;

  bool get isLiveNow {
    final now = DateTime.now();
    return liveFrom != null &&
        liveTo != null &&
        now.isAfter(liveFrom!) &&
        now.isBefore(liveTo!);
  }

  bool get isUpcoming => liveFrom != null && DateTime.now().isBefore(liveFrom!);

  static MockInfo? fromMap(dynamic raw) {
    if (raw is! Map) return null;
    final m = Map<String, dynamic>.from(raw);
    final id = '${m['id'] ?? ''}';
    if (id.isEmpty) return null;
    DateTime? t(dynamic v) => v is String ? DateTime.tryParse(v)?.toLocal() : null;
    int n(dynamic v, int d) => v is num ? v.toInt() : d;
    return MockInfo(
      id: id,
      exam: '${m['exam'] ?? ''}',
      title: '${m['title'] ?? 'मॉक टेस्ट'}',
      subtitle: '${m['subtitle'] ?? ''}',
      minutes: n(m['minutes'], 120),
      marks: n(m['marks'], 200),
      negative: m['negative'] is num ? (m['negative'] as num).toDouble() : 1 / 3,
      questions: n(m['questions'], 0),
      version: n(m['version'], 1),
      liveFrom: t(m['liveFrom']),
      liveTo: t(m['liveTo']),
    );
  }

  Map<String, dynamic> toMap() => {
        'id': id,
        'exam': exam,
        'title': title,
        'subtitle': subtitle,
        'minutes': minutes,
        'marks': marks,
        'negative': negative,
        'questions': questions,
        'version': version,
        'liveFrom': liveFrom?.toUtc().toIso8601String(),
        'liveTo': liveTo?.toUtc().toIso8601String(),
      };
}

class MockSection {
  final String name;
  final int from;
  final int count;
  const MockSection(this.name, this.from, this.count);
}

/// पूरा पेपर — प्रश्न उसी क्रम में जैसे छपे पेपर में.
class MockPaper {
  final MockInfo info;
  final List<MockSection> sections;
  final List<Question> questions;
  const MockPaper(this.info, this.sections, this.questions);

  String sectionOf(int index) {
    for (final s in sections) {
      if (index >= s.from && index < s.from + s.count) return s.name;
    }
    return '';
  }
}

/// चलती हुई परीक्षा की हालत — ऐप बंद हो जाए तो यहीं से दोबारा शुरू.
class MockRun {
  /// प्रश्न का क्रमांक (0 से) → चुना हुआ विकल्प.
  final Map<int, int> answers;
  final Set<int> marked;
  int cur;
  int leftSec;

  MockRun({Map<int, int>? answers, Set<int>? marked, this.cur = 0, required this.leftSec})
      : answers = answers ?? {},
        marked = marked ?? {};

  Map<String, dynamic> toMap() => {
        'a': answers.map((k, v) => MapEntry('$k', v)),
        'm': marked.toList(),
        'c': cur,
        'l': leftSec,
      };

  static MockRun? fromMap(dynamic raw) {
    if (raw is! Map) return null;
    final a = <int, int>{};
    final ra = raw['a'];
    if (ra is Map) {
      ra.forEach((k, v) {
        final i = int.tryParse('$k');
        if (i != null && v is int) a[i] = v;
      });
    }
    final m = <int>{};
    final rm = raw['m'];
    if (rm is List) m.addAll(rm.whereType<int>());
    final l = raw['l'];
    if (l is! int || l <= 0) return null;
    return MockRun(answers: a, marked: m, cur: raw['c'] is int ? raw['c'] as int : 0, leftSec: l);
  }
}

class SectionScore {
  final String name;
  final int total;
  final int correct;
  final int wrong;
  const SectionScore(this.name, this.total, this.correct, this.wrong);
  int get skipped => total - correct - wrong;

  Map<String, dynamic> toMap() => {'n': name, 't': total, 'c': correct, 'w': wrong};
  static SectionScore fromMap(Map m) => SectionScore(
      '${m['n']}', (m['t'] as num).toInt(), (m['c'] as num).toInt(), (m['w'] as num).toInt());
}

/// जमा किए गए एक प्रयास का नतीजा.
class MockResult {
  final String mockId;
  final int at;
  final int correct;
  final int wrong;
  final int total;
  final double score;
  final int marks;
  final int tookSec;
  final Map<int, int> answers;
  final List<SectionScore> sections;

  /// रैंक server से आती है; इंटरनेट न हो तो null.
  int? rank;
  int? outOf;

  MockResult({
    required this.mockId,
    required this.at,
    required this.correct,
    required this.wrong,
    required this.total,
    required this.score,
    required this.marks,
    required this.tookSec,
    required this.answers,
    required this.sections,
    this.rank,
    this.outOf,
  });

  int get skipped => total - correct - wrong;
  int get attempted => correct + wrong;
  int get accuracy => attempted == 0 ? 0 : (100 * correct / attempted).round();

  /// अंकों का सार: सही × अंक − ग़लत × कटौती.
  static MockResult grade(MockPaper p, MockRun run, int tookSec) {
    int c = 0, w = 0;
    final secs = <SectionScore>[];
    for (final s in p.sections) {
      int sc = 0, sw = 0;
      for (int i = s.from; i < s.from + s.count && i < p.questions.length; i++) {
        final a = run.answers[i];
        if (a == null) continue;
        if (a == p.questions[i].answer) {
          sc++;
        } else {
          sw++;
        }
      }
      c += sc;
      w += sw;
      secs.add(SectionScore(s.name, s.count, sc, sw));
    }
    final raw = c * p.info.perQ - w * p.info.penalty;
    return MockResult(
      mockId: p.info.id,
      at: DateTime.now().millisecondsSinceEpoch,
      correct: c,
      wrong: w,
      total: p.questions.length,
      score: (raw * 100).round() / 100,
      marks: p.info.marks,
      tookSec: tookSec,
      answers: Map.of(run.answers),
      sections: secs,
    );
  }

  Map<String, dynamic> toMap() => {
        'id': mockId,
        'at': at,
        'c': correct,
        'w': wrong,
        't': total,
        's': score,
        'mk': marks,
        'tk': tookSec,
        'a': answers.map((k, v) => MapEntry('$k', v)),
        'sec': sections.map((s) => s.toMap()).toList(),
        'r': rank,
        'o': outOf,
      };

  static MockResult? fromMap(dynamic raw) {
    if (raw is! Map) return null;
    try {
      final a = <int, int>{};
      (raw['a'] as Map).forEach((k, v) => a[int.parse('$k')] = (v as num).toInt());
      return MockResult(
        mockId: '${raw['id']}',
        at: (raw['at'] as num).toInt(),
        correct: (raw['c'] as num).toInt(),
        wrong: (raw['w'] as num).toInt(),
        total: (raw['t'] as num).toInt(),
        score: (raw['s'] as num).toDouble(),
        marks: (raw['mk'] as num).toInt(),
        tookSec: (raw['tk'] as num).toInt(),
        answers: a,
        sections: (raw['sec'] as List).map((e) => SectionScore.fromMap(e as Map)).toList(),
        rank: raw['r'] is num ? (raw['r'] as num).toInt() : null,
        outOf: raw['o'] is num ? (raw['o'] as num).toInt() : null,
      );
    } catch (_) {
      return null;
    }
  }
}

/// मॉक की सूची, पेपर, चलती परीक्षा और नतीजे — सब यहीं से.
///
/// Firestore की लागत: सूची 1 read (6 घंटे तक कैश), पेपर 1 read (संस्करण बदलने तक कैश),
/// जमा करने पर 1 write (केवल पहला प्रयास) और रैंक के लिए 2 गिनती-queries.
class MockStore {
  static const _indexKey = 'mock_index_v1';
  static const _indexTimeKey = 'mock_index_time_v1';
  static const _sidKey = 'mock_sid_v1';
  static const _nameKey = 'mock_name_v1';
  static const Duration _indexLife = Duration(hours: 6);

  static String _paperKey(String id) => 'mock_paper_$id';
  static String _runKey(String id) => 'mock_run_$id';
  static String _resultsKey(String id) => 'mock_results_$id';

  static List<MockInfo> _parseIndex(String? raw) {
    if (raw == null) return const [];
    try {
      final list = jsonDecode(raw);
      if (list is! List) return const [];
      return list.map(MockInfo.fromMap).whereType<MockInfo>().toList();
    } catch (_) {
      return const [];
    }
  }

  /// किसी परीक्षा के मॉक. इंटरनेट न हो तो पिछली बार की सूची.
  static Future<List<MockInfo>> list(String examId, {bool force = false}) async {
    final prefs = await SharedPreferences.getInstance();
    final cached = _parseIndex(prefs.getString(_indexKey));
    final at = prefs.getInt(_indexTimeKey) ?? 0;
    final fresh = DateTime.now().millisecondsSinceEpoch - at < _indexLife.inMilliseconds;

    var all = cached;
    if (QuestionRepo.firebaseReady && (force || !fresh || cached.isEmpty)) {
      try {
        final snap = await FirebaseFirestore.instance
            .collection('mocks')
            .doc('_index')
            .get()
            .timeout(const Duration(seconds: 15));
        final raw = snap.data()?['mocks'];
        if (raw is List) {
          final got = raw.map(MockInfo.fromMap).whereType<MockInfo>().toList();
          if (got.isNotEmpty) {
            all = got;
            await prefs.setString(_indexKey, jsonEncode(got.map((m) => m.toMap()).toList()));
            await prefs.setInt(_indexTimeKey, DateTime.now().millisecondsSinceEpoch);
          }
        }
      } catch (_) {
        // इंटरनेट नहीं, या नियम अभी न चढ़े हों — कैश है ही
      }
    }
    return all.where((m) => m.exam == examId).toList();
  }

  static MockPaper? _parsePaper(MockInfo info, Map<String, dynamic> d) {
    final rq = d['questions'];
    if (rq is! List) return null;
    final qs = <Question>[];
    for (final e in rq) {
      if (e is! Map) continue;
      final m = Map<String, dynamic>.from(e);
      final q = Question.fromMap('${m['id']}', m);
      if (q != null) qs.add(q);
    }
    if (qs.isEmpty) return null;
    final secs = <MockSection>[];
    final rs = d['sections'];
    if (rs is List) {
      for (final e in rs) {
        if (e is Map && e['from'] is num && e['count'] is num) {
          secs.add(MockSection('${e['name']}', (e['from'] as num).toInt(), (e['count'] as num).toInt()));
        }
      }
    }
    if (secs.isEmpty) secs.add(MockSection('पूरा पेपर', 0, qs.length));
    return MockPaper(info, secs, qs);
  }

  /// पूरा पेपर. एक बार उतरने के बाद बिना इंटरनेट भी चलता है.
  static Future<MockPaper?> paper(MockInfo info) async {
    final prefs = await SharedPreferences.getInstance();
    Map<String, dynamic>? cached;
    try {
      final raw = prefs.getString(_paperKey(info.id));
      if (raw != null) cached = Map<String, dynamic>.from(jsonDecode(raw) as Map);
    } catch (_) {}

    if (cached != null && cached['version'] == info.version) {
      final p = _parsePaper(info, cached);
      if (p != null) return p;
    }

    if (QuestionRepo.firebaseReady) {
      try {
        final snap = await FirebaseFirestore.instance
            .collection('mocks')
            .doc(info.id)
            .get()
            .timeout(const Duration(seconds: 25));
        final d = snap.data();
        if (d != null) {
          final keep = {
            'version': d['version'],
            'sections': d['sections'],
            'questions': d['questions'],
          };
          final p = _parsePaper(info, keep);
          if (p != null) {
            await prefs.setString(_paperKey(info.id), jsonEncode(keep));
            return p;
          }
        }
      } catch (_) {}
    }
    // नया संस्करण न मिले तो पुराना ही सही — ख़ाली हाथ लौटने से बेहतर
    return cached == null ? null : _parsePaper(info, cached);
  }

  // ── चलती परीक्षा ──
  static Future<MockRun?> loadRun(String id) async {
    final prefs = await SharedPreferences.getInstance();
    try {
      final raw = prefs.getString(_runKey(id));
      return raw == null ? null : MockRun.fromMap(jsonDecode(raw));
    } catch (_) {
      return null;
    }
  }

  static Future<void> saveRun(String id, MockRun run) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_runKey(id), jsonEncode(run.toMap()));
  }

  static Future<void> clearRun(String id) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_runKey(id));
  }

  // ── नतीजे (हर मॉक के पिछले 5) ──
  static Future<List<MockResult>> results(String id) async {
    final prefs = await SharedPreferences.getInstance();
    try {
      final raw = prefs.getString(_resultsKey(id));
      if (raw == null) return [];
      return (jsonDecode(raw) as List).map(MockResult.fromMap).whereType<MockResult>().toList();
    } catch (_) {
      return [];
    }
  }

  static Future<void> _writeResults(String id, List<MockResult> all) async {
    final prefs = await SharedPreferences.getInstance();
    final keep = all.length > 5 ? all.sublist(all.length - 5) : all;
    await prefs.setString(_resultsKey(id), jsonEncode(keep.map((r) => r.toMap()).toList()));
  }

  /// नतीजा सहेजता है. लौटाता है: यह पहला प्रयास था या नहीं.
  static Future<bool> addResult(MockResult r) async {
    final all = await results(r.mockId);
    final first = all.isEmpty;
    all.add(r);
    await _writeResults(r.mockId, all);
    return first;
  }

  static Future<void> updateLast(MockResult r) async {
    final all = await results(r.mockId);
    if (all.isEmpty) return;
    all[all.length - 1] = r;
    await _writeResults(r.mockId, all);
  }

  // ── रैंक ──

  /// इस फ़ोन की बेनाम पहचान — यादृच्छिक, फ़ोन या व्यक्ति से जुड़ी नहीं.
  static Future<String> _sid() async {
    final prefs = await SharedPreferences.getInstance();
    final saved = prefs.getString(_sidKey);
    if (saved != null && saved.length >= 16) return saved;
    final r = Random.secure();
    final made = List<int>.generate(16, (_) => r.nextInt(256))
        .map((b) => b.toRadixString(16).padLeft(2, '0'))
        .join();
    await prefs.setString(_sidKey, made);
    return made;
  }

  /// पहले प्रयास के अंक server पर दर्ज करता है और रैंक लौटाता है.
  ///
  /// रैंक = मुझसे ज़्यादा अंक वालों की गिनती + 1. इंटरनेट न हो तो null;
  /// नतीजा फिर भी फ़ोन में सुरक्षित रहता है.
  static Future<({int rank, int outOf})?> rank(MockResult r, {required bool firstAttempt}) async {
    if (!QuestionRepo.firebaseReady) return null;
    try {
      final col = FirebaseFirestore.instance
          .collection('mockScores')
          .doc(r.mockId)
          .collection('scores');
      if (firstAttempt) {
        try {
          await col.doc(await _sid()).set({
            'score': r.score,
            'correct': r.correct,
            'wrong': r.wrong,
            'at': FieldValue.serverTimestamp(),
          }).timeout(const Duration(seconds: 12));
        } catch (_) {
          // पहले से दर्ज है (ऐप दोबारा डाला गया) — रैंक फिर भी निकल सकती है
        }
      }
      final above = await col
          .where('score', isGreaterThan: r.score)
          .count()
          .get()
          .timeout(const Duration(seconds: 12));
      final all = await col.count().get().timeout(const Duration(seconds: 12));
      final rank = (above.count ?? 0) + 1;
      // दोबारा दिए प्रयास के अंक server पर दर्ज नहीं होते; तब रैंक बताती है कि इन
      // अंकों से वह कहाँ आता, इसलिए "कुल" में उसे भी जोड़ा जाता है.
      final total = (all.count ?? 0) + (firstAttempt ? 0 : 1);
      return (rank: rank, outOf: total < rank ? rank : total);
    } catch (_) {
      return null;
    }
  }

  // ── स्कोरकार्ड पर नाम (केवल फ़ोन में रहता है, server पर नहीं जाता) ──
  static Future<String> name() async =>
      (await SharedPreferences.getInstance()).getString(_nameKey) ?? '';

  static Future<void> setName(String v) async =>
      (await SharedPreferences.getInstance()).setString(_nameKey, v.trim());
}
