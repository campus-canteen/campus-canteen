import { Injectable, signal } from '@angular/core';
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
 * The allergens the student hides on the menu (D49, Sprint 7 item 4). Remembered in localStorage under
 * `cc.avoidedAllergens` across days and reloads, and cleared on sign-out or when the API says nobody is signed in, so a shared computer never reveals a student's
 * choices to the next person.
 */
@Injectable({ providedIn: 'root' })
export class AllergenFilterStore {
  private readonly state = signal<Allergen[]>(readStored());
  readonly avoided = this.state.asReadonly();

  toggle(allergen: Allergen): void {
    const chosen = new Set(this.state());
    if (chosen.has(allergen)) chosen.delete(allergen);
    else chosen.add(allergen);
    this.save(ALLERGENS.filter(item => chosen.has(item)));
  }

  clear(): void {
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
