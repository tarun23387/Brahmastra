import 'dart:math';

import 'package:android_id/android_id.dart';
import 'package:device_info_plus/device_info_plus.dart';
import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// इस फ़ोन (या PC) की पहचान — ताकि एक आईडी एक फ़ोन और एक PC पर ही चले.
///
/// पहचान के दो हिस्से हैं:
///   • `id`   — Android का अपना पहचान अंक. ऐप हटाकर दोबारा डालने पर भी वही
///              रहता है, इसलिए छात्र को बार-बार छुड़वाना नहीं पड़ता.
///   • `name` — "Redmi Note 13" जैसा नाम, सिर्फ़ एडमिन को दिखाने के लिए —
///              ताकि फ़ोन बदलने की बात आए तो पता चले कौन-सा फ़ोन दर्ज है.
///
/// ── फ़ोन और PC के अलग-अलग खाने ──
///
/// एक आईडी एक फ़ोन *और* एक PC (वेबसाइट या desktop ऐप) पर चल सकती है.
/// इसलिए `isPc` बताता है कि यह पहचान किस खाने में दर्ज होगी — फ़ोन वाली
/// `deviceId` में या PC वाली `pcDeviceId` में (auth.dart देखिए).
class DeviceId {
  static const _fallbackKey = 'device_id_fallback_v1';

  static String id = '';
  static String name = '';

  static bool get ready => id.isNotEmpty;

  /// वेबसाइट या desktop ऐप — यानी PC वाला खाना.
  static bool get isPc =>
      kIsWeb ||
      defaultTargetPlatform == TargetPlatform.windows ||
      defaultTargetPlatform == TargetPlatform.macOS ||
      defaultTargetPlatform == TargetPlatform.linux;

  static Future<void> init() async {
    name = await _readName();
    id = await _readId();
  }

  static Future<String> _readId() async {
    // पहली पसंद — Android का पहचान अंक (ऐप दोबारा डालने पर भी वही)
    if (!kIsWeb && defaultTargetPlatform == TargetPlatform.android) {
      try {
        final v = await const AndroidId().getId();
        if (v != null && v.trim().isNotEmpty) return v.trim();
      } catch (_) {}
    }

    // Windows पर मशीन का अपना पहचान अंक — दोबारा install करने पर भी वही
    if (!kIsWeb && defaultTargetPlatform == TargetPlatform.windows) {
      try {
        final v = (await DeviceInfoPlugin().windowsInfo).deviceId.trim();
        if (v.isNotEmpty) return 'win-$v';
      } catch (_) {}
    }

    // न मिले (या वेबसाइट हो) तो अपना बनाकर सेव कर लेते हैं. यह ऐप हटाने
    // पर — या ब्राउज़र का डेटा मिटाने पर — मिट जाता है. तब छात्र को एक बार
    // कहकर छुड़वाना पड़ेगा.
    final prefs = await SharedPreferences.getInstance();
    final saved = prefs.getString(_fallbackKey);
    if (saved != null && saved.isNotEmpty) return saved;

    final r = Random.secure();
    final made = List<int>.generate(16, (_) => r.nextInt(256))
        .map((b) => b.toRadixString(16).padLeft(2, '0'))
        .join();
    await prefs.setString(_fallbackKey, kIsWeb ? 'web-$made' : made);
    return prefs.getString(_fallbackKey)!;
  }

  static Future<String> _readName() async {
    if (kIsWeb) return _webName();
    if (defaultTargetPlatform == TargetPlatform.windows) {
      try {
        final n = (await DeviceInfoPlugin().windowsInfo).computerName.trim();
        return n.isEmpty ? 'Windows PC' : 'Windows · $n';
      } catch (_) {
        return 'Windows PC';
      }
    }
    try {
      final info = await DeviceInfoPlugin().androidInfo;
      final brand = info.brand.trim();
      final model = info.model.trim();
      if (model.isEmpty) return brand.isEmpty ? 'Android' : brand;
      // "xiaomi" + "Redmi Note 13" → "Redmi Note 13" (दोहराव हटा देते हैं)
      if (brand.isEmpty ||
          model.toLowerCase().startsWith(brand.toLowerCase())) {
        return model;
      }
      return '$brand $model';
    } catch (_) {
      return 'Android';
    }
  }

  /// "Chrome · Windows" जैसा — एडमिन को दिखाने भर के लिए.
  static Future<String> _webName() async {
    try {
      final info = await DeviceInfoPlugin().webBrowserInfo;
      final browser = switch (info.browserName) {
        BrowserName.chrome => 'Chrome',
        BrowserName.edge => 'Edge',
        BrowserName.firefox => 'Firefox',
        BrowserName.safari => 'Safari',
        BrowserName.opera => 'Opera',
        _ => 'ब्राउज़र',
      };
      final p = (info.platform ?? '').toLowerCase();
      final os = p.contains('win')
          ? 'Windows'
          : p.contains('mac')
              ? 'Mac'
              : p.contains('linux')
                  ? 'Linux'
                  : '';
      return os.isEmpty ? 'वेबसाइट · $browser' : 'वेबसाइट · $browser · $os';
    } catch (_) {
      return 'वेबसाइट';
    }
  }
}
