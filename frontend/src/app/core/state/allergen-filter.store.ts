import { Injectable, inject, signal } from '@angular/core';
import { Subject, catchError, concatMap, map, of } from 'rxjs';
import { AccountsApiService } from '../api/accounts-api.service';
import { ALLERGENS, Allergen } from '../models/api.models';

export const AVOIDED_ALLERGENS_KEY = 'cc.avoidedAllergens';

const KNOWN = new Set<string>(ALLERGENS);

/**
 * Parses a stored JSON value of avoided allergens and keeps only the EU's 14 known keys in their fixed order (R22).
 * A missing, corrupt or outdated value becomes an empty choice and never throws.
 */
export function readAvoided(raw: string | null): Allergen[] {
  if (!raw) return [];
  try {
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) return [];
    const valid = new Set(parsed.filter((item): item is Allergen => typeof item === 'string' && KNOWN.has(item)));
    return ALLERGENS.filter(allergen => valid.has(allergen));
  } catch {
    return [];
  }
}

/**
 * The allergens the student hides on the menu (D49, Sprint 7 item 4), kept on the account since D68 (R36), so the
 * filter is the same on every device. The browser keeps a copy in localStorage under `cc.avoidedAllergens`, shown at once
 * on a reload and kept when the account cannot be read or saved; it is cleared on sign-out or when the API says nobody
 * is signed in, so a shared computer never reveals a student's choices to the next person.
 *
 * `follow()` (the student's shell, once per sign-in) reads the account's choice and takes it, unless the student changed
 * the filter while it was being read: then the student's change is saved instead. From then on every change is saved to
 * the account, one request after the other in the order made, so the last change is the one kept; `syncFailed()` says
 * when the last save was refused (the choice still applies on this device).
 */
@Injectable({ providedIn: 'root' })
export class AllergenFilterStore {
  private readonly accounts = inject(AccountsApiService);
  private readonly state = signal<Allergen[]>(readStored());
  readonly avoided = this.state.asReadonly();
  private readonly failed = signal(false);
  readonly syncFailed = this.failed.asReadonly();
  /** Whether changes are saved to the account: after `follow()` read it, until `clear()`. */
  private synced = false;
  /** Counts the student's changes, so `follow()` knows whether one came while it read the account. */
  private changes = 0;
  private readonly saves = new Subject<Allergen[]>();

  constructor() {
    // A root store lives as long as the app (rule 9): no teardown.
    this.saves.pipe(
      concatMap(hiddenAllergens => this.accounts.updateProfile({ hiddenAllergens }).pipe(map(() => false), catchError(() => of(true))))
    ).subscribe(failed => this.failed.set(failed));
  }

  toggle(allergen: Allergen): void {
    const chosen = new Set(this.state());
    if (chosen.has(allergen)) chosen.delete(allergen);
    else chosen.add(allergen);
    this.changes++;
    this.save(ALLERGENS.filter(item => chosen.has(item)));
    if (this.synced) this.saves.next(this.state());
  }

  /** Reads the signed-in student's choice from the account and takes it, then saves every change (D68). */
  follow(): void {
    const mark = this.changes;
    this.accounts.getProfile().subscribe({
      next: profile => {
        this.synced = true;
        if (this.changes !== mark) this.saves.next(this.state());
        else this.save(ALLERGENS.filter(item => profile.hiddenAllergens.includes(item)));
      },
      // Not read: the copy on this device stays, and changes stay on it until the next sign-in.
      error: () => undefined
    });
  }

  /** Forgets the choice on this device (sign-out); the account keeps it. */
  clear(): void {
    this.synced = false;
    this.failed.set(false);
    this.save([]);
  }

  private save(next: Allergen[]): void {
    this.state.set(next);
    try {
      if (next.length) localStorage.setItem(AVOIDED_ALLERGENS_KEY, JSON.stringify(next));
      else localStorage.removeItem(AVOIDED_ALLERGENS_KEY);
    } catch { /* storage unavailable: the choice lasts for this visit */ }
  }
}

function readStored(): Allergen[] {
  try {
    return readAvoided(localStorage.getItem(AVOIDED_ALLERGENS_KEY));
  } catch {
    return [];
  }
}
