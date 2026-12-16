// Fails when a text marked for translation has no Romanian or French translation, or when a translation's
// placeholders ({$INTERPOLATION}, {$START_TAG_SPAN}, and the named ones of a $localize in TypeScript, {$max}, {$total}, ...)
// differ from the English text's (D57, README §11).
// Run from frontend/: `npm run i18n:check`. It extracts the messages with `ng extract-i18n` into a temporary folder,
// then compares their ids with src/locale/messages.ro.json and messages.fr.json. An id a translation file still holds
// but the source no longer has is listed as a warning, so the files can be tidied, but does not fail.
import { execSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const LANGUAGES = ['ro', 'fr'];
const out = mkdtempSync(join(tmpdir(), 'cc-i18n-'));

try {
  execSync(`npx ng extract-i18n --format json --output-path "${out}"`, { stdio: ['ignore', 'ignore', 'inherit'] });
  const source = readMessages(join(out, 'messages.json'));
  let failed = false;

  for (const language of LANGUAGES) {
    const file = join('src', 'locale', `messages.${language}.json`);
    const translated = readMessages(file);
    const missing = Object.keys(source).filter(id => !(id in translated));
    const stale = Object.keys(translated).filter(id => !(id in source));
    const mismatched = Object.keys(source).filter(id => id in translated && placeholders(source[id]) !== placeholders(translated[id]));

    for (const id of missing) console.error(`${file}: missing "${id}": ${source[id]}`);
    for (const id of mismatched) console.error(`${file}: "${id}" has placeholders ${placeholders(translated[id]) || 'none'}, the English text ${placeholders(source[id]) || 'none'}`);
    for (const id of stale) console.warn(`${file}: "${id}" is no longer in the source (warning)`);
    if (missing.length || mismatched.length) failed = true;
    console.log(`${language}: ${Object.keys(source).length - missing.length} of ${Object.keys(source).length} translated, ${mismatched.length} with other placeholders`);
  }
  process.exitCode = failed ? 1 : 0;
} finally {
  rmSync(out, { recursive: true, force: true });
}

function readMessages(path) {
  return JSON.parse(readFileSync(path, 'utf8')).translations ?? {};
}

/**
 * The message's placeholders, sorted and joined: their order may change between languages, not their set. A name is in
 * capitals from a template and as written from TypeScript (`${max}:max:` is {$max}), so both cases are read: with
 * capitals alone a translation that dropped {$wallet} passed.
 */
function placeholders(message) {
  return [...message.matchAll(/\{\$[A-Za-z0-9_]+\}/g)].map(match => match[0]).sort().join(' ');
}
