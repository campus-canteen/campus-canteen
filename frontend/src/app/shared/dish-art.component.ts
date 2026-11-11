import { Component, computed, input } from '@angular/core';

/** The shape colours, in the order a dish's id picks them (tailwind.config.js). */
const COLOURS = ['#3B4CCA', '#6FD3B0', '#FFC94A', '#F25C54', '#B9A7FF'];

type Motif = 'bowl' | 'slice' | 'glass' | 'plate';

/** A number from the id, stable across reloads, so each dish keeps its own colours and shape positions. */
export function dishSeed(id: string): number {
  let seed = 7;
  for (const char of id) seed = (seed * 31 + char.charCodeAt(0)) % 9973;
  return seed;
}

export function dishMotif(category: string): Motif {
  const name = category.toLowerCase();
  return name.includes('soup') ? 'bowl' : name.includes('dessert') ? 'slice' : name.includes('drink') ? 'glass' : 'plate';
}

/**
 * A flat, Memphis-style picture of a dish (README §8.5): the category gives the motif (bowl, slice, glass, plate) and
 * the dish's id gives its colours and the confetti around it, so two mains no longer look the same. Decorative only:
 * the dish's name is always written next to it.
 */
@Component({
  selector: 'cc-dish-art',
  template: `
    <svg viewBox="0 0 160 110" preserveAspectRatio="xMidYMid slice" aria-hidden="true" class="h-full w-full">
      <rect width="160" height="110" [attr.fill]="back()" />
      <circle [attr.cx]="20 + seed() % 30" cy="22" r="9" [attr.fill]="accent()" />
      <rect [attr.x]="118 - seed() % 20" y="14" width="16" height="16" rx="3" [attr.fill]="second()" [attr.transform]="'rotate(' + (seed() % 45) + ' 126 22)'" />
      <path [attr.d]="'M' + (12 + seed() % 18) + ' 92 q 8 -10 16 0 t 16 0'" fill="none" stroke="#1E1B4B" stroke-width="3" stroke-linecap="round" />
      @switch (motif()) {
        @case ('bowl') {
          <path d="M44 58 h72 a36 36 0 0 1 -72 0 z" fill="#FFFFFF" stroke="#1E1B4B" stroke-width="3" />
          <path d="M50 58 h60" [attr.stroke]="accent()" stroke-width="8" stroke-linecap="round" />
          <path d="M70 46 q -6 -8 0 -16 M82 46 q -6 -8 0 -16 M94 46 q -6 -8 0 -16" fill="none" stroke="#1E1B4B" stroke-width="3" stroke-linecap="round" />
        }
        @case ('slice') {
          <path d="M50 80 L112 80 L112 46 Z" [attr.fill]="accent()" stroke="#1E1B4B" stroke-width="3" stroke-linejoin="round" />
          <path d="M50 80 L112 46" fill="none" stroke="#FFFFFF" stroke-width="6" />
          <circle cx="104" cy="40" r="7" [attr.fill]="second()" stroke="#1E1B4B" stroke-width="3" />
        }
        @case ('glass') {
          <path d="M64 30 h32 l-5 54 h-22 z" fill="#FFFFFF" stroke="#1E1B4B" stroke-width="3" stroke-linejoin="round" />
          <path d="M67 50 h26 l-3 32 h-20 z" [attr.fill]="accent()" />
          <path d="M88 22 l-6 30" stroke="#1E1B4B" stroke-width="3" stroke-linecap="round" />
        }
        @default {
          <ellipse cx="80" cy="64" rx="44" ry="22" fill="#FFFFFF" stroke="#1E1B4B" stroke-width="3" />
          <circle cx="66" cy="60" r="12" [attr.fill]="accent()" stroke="#1E1B4B" stroke-width="3" />
          <rect x="80" y="52" width="24" height="14" rx="7" [attr.fill]="second()" stroke="#1E1B4B" stroke-width="3" />
        }
      }
    </svg>
  `,
  styles: `:host { display:block; }`
})
export class DishArtComponent {
  readonly id = input.required<string>();
  readonly category = input('');
  readonly seed = computed(() => dishSeed(this.id()));
  readonly motif = computed(() => dishMotif(this.category()));
  readonly accent = computed(() => COLOURS[this.seed() % COLOURS.length]);
  readonly second = computed(() => COLOURS[(this.seed() + 2) % COLOURS.length]);
  /** The background: a soft tint, never the same colour as the dish's accent. */
  readonly back = computed(() => ['#E4E7FB', '#DDF5EC', '#FFF1CC', '#FDE3E1', '#ECE6FF'][(this.seed() + 1) % 5]);
}
