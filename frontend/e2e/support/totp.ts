// The administrator's authenticator code (R17, ADR-042 *Administrator*), as an authenticator app computes it from the
// SYNTHETIC development secret this machine generated (.dev-accounts.json, D69): RFC 6238 with HMAC-SHA1, 30-second steps, 6 digits.
// The API runs on this machine, so both read the same clock.
import { createHmac } from 'node:crypto';

const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';

/** The code of `base32Secret` now. */
export function totpCode(base32Secret: string): string {
  const bits = [...base32Secret].map(ch => alphabet.indexOf(ch).toString(2).padStart(5, '0')).join('');
  const key = Buffer.from((bits.match(/.{8}/g) ?? []).map(byte => parseInt(byte, 2)));
  const counter = Buffer.alloc(8);
  counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30_000)));
  const hash = createHmac('sha1', key).update(counter).digest();
  const offset = hash[hash.length - 1] & 0x0f;
  return String((hash.readUInt32BE(offset) & 0x7fffffff) % 1_000_000).padStart(6, '0');
}
