import { Injectable, signal } from '@angular/core';

export const RAIL_KEY = 'cc.rail';

/**
 * Whether the staff rail is folded to its icon strip on a wide screen (item 10, RL1). Shown the first time; the choice
 * is remembered in localStorage (`hidden`, or nothing for shown), and lasts for the visit where storage is unavailable.
 */
@Injectable({ providedIn: 'root' })
export class RailStore {
  private readonly state = signal(readCollapsed());
  readonly collapsed = this.state.asReadonly();

  toggle(): void {
    const collapsed = !this.state();
    this.state.set(collapsed);
    try {
      if (collapsed) localStorage.setItem(RAIL_KEY, 'hidden');
      else localStorage.removeItem(RAIL_KEY);
    } catch { /* storage unavailable: the choice lasts for this visit */ }
  }
}

function readCollapsed(): boolean {
  try {
    return localStorage.getItem(RAIL_KEY) === 'hidden';
  } catch {
    return false;
  }
}
