// The SYNTHETIC staff the e2e API seeds in Development, read from the same file the API reads (D69, F8, teacher's review
// MIN-08): `.dev-accounts.json` at the repository root, generated once per machine (and per CI run) by
// `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts` and gitignored. No password or TOTP secret is written
// in e2e/. `E2E_DEV_ACCOUNTS` points at another file.
import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';

interface SeedEntry {
  Email: string;
  Name: string;
  Role: 'Manager' | 'CounterStaff' | 'Administrator';
  Password: string;
  TotpSecret?: string;
}

export interface StaffAccount {
  email: string;
  password: string;
  name: string;
}

/** Playwright runs from frontend/, one folder below the repository root. */
const file = process.env['E2E_DEV_ACCOUNTS'] || resolve(process.cwd(), '..', '.dev-accounts.json');

function readSeed(): SeedEntry[] {
  if (!existsSync(file)) {
    throw new Error(`No development credentials: ${file} does not exist. From the repository root, run once: ` +
      'dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts (README §17).');
  }

  return (JSON.parse(readFileSync(file, 'utf-8')) as { Accounts: { Seed: SeedEntry[] } }).Accounts.Seed;
}

function account(seed: SeedEntry[], role: SeedEntry['Role']): SeedEntry {
  const entry = seed.find(candidate => candidate.Role === role);
  if (!entry) throw new Error(`${file} has no ${role} account: make it again with --dev-accounts --force.`);
  return entry;
}

/** The manager, the counter staff and the administrator (with its TOTP secret, R17) of this machine's file. */
export function readStaff(): { manager: StaffAccount; counter: StaffAccount; admin: StaffAccount & { totpSecret: string } } {
  const seed = readSeed();
  const of = (role: SeedEntry['Role']): StaffAccount => {
    const entry = account(seed, role);
    return { email: entry.Email, password: entry.Password, name: entry.Name };
  };
  return { manager: of('Manager'), counter: of('CounterStaff'), admin: { ...of('Administrator'), totpSecret: account(seed, 'Administrator').TotpSecret ?? '' } };
}
