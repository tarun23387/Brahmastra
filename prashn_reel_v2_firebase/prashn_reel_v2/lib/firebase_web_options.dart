import 'package:firebase_core/firebase_core.dart';

/// वेबसाइट वाले version की Firebase settings.
///
/// Android पर ये settings `google-services.json` से अपने-आप आ जाती हैं,
/// पर ब्राउज़र में वह फ़ाइल नहीं होती — इसलिए यहाँ लिखनी पड़ती हैं.
///
/// कहाँ से मिलेंगी: Firebase Console → Project settings → General →
/// "Your apps" → Web app (</>) जोड़िए → जो `firebaseConfig` दिखे, उसके
/// apiKey, appId और measurementId (अगर हो) यहाँ भर दीजिए. बाक़ी पहले से भरे हैं.
///
/// `appId` ख़ाली रहे तो वेबसाइट बंडल किए प्रश्नों के साथ ऑफ़लाइन चलती है —
/// न लॉगिन, न नए प्रश्न.
///
/// ये settings छिपी नहीं होतीं (हर वेबसाइट इन्हें ब्राउज़र को भेजती है).
/// असली पहरा firestore.rules का है, इसलिए इन्हें git में रखना ठीक है.
const FirebaseOptions kWebFirebaseOptions = FirebaseOptions(
  apiKey: '',
  appId: '',
  messagingSenderId: '127950707366',
  projectId: 'exampreparation-bc34c',
  authDomain: 'exampreparation-bc34c.firebaseapp.com',
  storageBucket: 'exampreparation-bc34c.firebasestorage.app',
);

bool get webFirebaseConfigured =>
    kWebFirebaseOptions.appId.isNotEmpty &&
    kWebFirebaseOptions.apiKey.isNotEmpty;
