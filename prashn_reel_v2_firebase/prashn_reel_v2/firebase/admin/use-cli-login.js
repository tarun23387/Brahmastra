/**
 * जब `seed/serviceAccountKey.json` न हो, तब admin लिपियाँ Firebase CLI के login से चलाने के लिए.
 *
 *   npx firebase-tools login                               # एक बार, browser में
 *   node -r ./use-cli-login.js upload-mock.js … --commit   # किसी भी लिपि के आगे -r ./use-cli-login.js
 *
 * कोई लिपि बदलनी नहीं पड़ती: यह `require('../seed/serviceAccountKey.json')` को ख़ाली
 * वस्तु लौटाता है और `admin.credential.cert()` की जगह CLI वाले login (refresh token,
 * `~/.config/configstore/firebase-tools.json`) का credential दे देता है. लिखने का
 * अधिकार उसी Google account का है जिससे login हुआ — project owner चाहिए.
 * key फ़ाइल मौजूद हो तो यह कुछ नहीं करता.
 *
 * client_id / client_secret Firebase CLI के अपने सार्वजनिक मान हैं (firebase-tools/lib/api.js);
 * गुप्त चीज़ सिर्फ़ refresh token है, जो CLI की अपनी फ़ाइल में ही रहता है, यहाँ नहीं लिखा जाता.
 */
const fs = require('fs');
const os = require('os');
const path = require('path');
const Module = require('module');

const KEY = path.join(__dirname, '..', 'seed', 'serviceAccountKey.json');
const PROJECT = 'exampreparation-bc34c';

if (!fs.existsSync(KEY)) {
  const store = path.join(os.homedir(), '.config', 'configstore', 'firebase-tools.json');
  const cfg = JSON.parse(fs.readFileSync(store, 'utf8'));
  const refresh = cfg.tokens && cfg.tokens.refresh_token;
  if (!refresh) throw new Error('Firebase CLI login नहीं मिला — पहले `npx firebase-tools login` चलाइए.');
  console.error(`[use-cli-login] key फ़ाइल नहीं; ${cfg.user && cfg.user.email ? cfg.user.email : 'CLI'} के login से चल रहा है.`);

  // Firestore client सिर्फ़ cert या "application default credentials" मानता है, इसलिए वही login
  // authorized_user रूप में एक अस्थायी फ़ाइल में रखकर ADC बनाया जाता है; लिपि ख़त्म होते ही फ़ाइल मिटती है.
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'fb-cli-'));
  const adc = path.join(tmp, 'adc.json');
  fs.writeFileSync(adc, JSON.stringify({
    type: 'authorized_user',
    client_id: '563584335869-fgrhgmd47bqnekij5i8b5pr03ho849e6.apps.googleusercontent.com',
    client_secret: 'j9iVZfS8kkCEFUPaAeJV0sAi',
    refresh_token: refresh,
    quota_project_id: PROJECT,
  }), { mode: 0o600 });
  const cleanup = () => { try { fs.rmSync(tmp, { recursive: true, force: true }); } catch {} };
  process.on('exit', cleanup);
  for (const s of ['SIGINT', 'SIGTERM']) process.on(s, () => { cleanup(); process.exit(130); });
  process.env.GOOGLE_APPLICATION_CREDENTIALS = adc;

  // कुछ लिपियाँ (patch-questions, build-packs) पहले fs.existsSync से key जाँचती हैं.
  const origExists = fs.existsSync;
  fs.existsSync = (p) => (typeof p === 'string' && path.resolve(p) === KEY) || origExists(p);

  const origRequire = Module.prototype.require;
  let patched = false;
  Module.prototype.require = function (id) {
    if (typeof id === 'string' && id.endsWith('serviceAccountKey.json')) return {};
    const mod = origRequire.apply(this, arguments);
    if (id === 'firebase-admin' && !patched) {
      patched = true;
      mod.credential.cert = () => mod.credential.applicationDefault();
      const init = mod.initializeApp.bind(mod);
      mod.initializeApp = (opts = {}, ...rest) => init({ projectId: PROJECT, ...opts }, ...rest);
    }
    return mod;
  };
  process.env.GOOGLE_CLOUD_PROJECT = process.env.GOOGLE_CLOUD_PROJECT || PROJECT;
}
