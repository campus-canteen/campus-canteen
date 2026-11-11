import { Component } from '@angular/core';

/**
 * The one illustration (README §8.5, frontend-design skill: boldness in one place): two students carrying their trays,
 * drawn flat in the Corporate Memphis manner, with oversized limbs and no faces. Decorative only, so it is hidden from
 * screen readers.
 */
@Component({
  selector: 'cc-hero-art',
  template: `
    <svg viewBox="0 0 340 200" aria-hidden="true" class="h-full w-full">
      <!-- Ground shapes -->
      <path d="M20 170 C 70 110, 150 120, 200 80 S 320 40, 330 110 L 330 190 L 20 190 Z" fill="#FFC94A" />
      <circle cx="292" cy="44" r="26" fill="#6FD3B0" />
      <!-- Confetti, kept in the empty sky, clear of both figures -->
      <path d="M150 26 q 8 -11 16 0 t 16 0 t 16 0" fill="none" stroke="#1E1B4B" stroke-width="4" stroke-linecap="round" />
      <rect x="30" y="34" width="16" height="16" rx="3" fill="#F25C54" transform="rotate(20 38 42)" />

      <!-- Student one: long legs mid-stride, a tray with a bowl -->
      <path d="M96 128 L80 186 M108 128 L128 184" stroke="#1E1B4B" stroke-width="12" stroke-linecap="round" />
      <path d="M84 70 h36 a8 8 0 0 1 8 8 v52 h-52 v-52 a8 8 0 0 1 8 -8 z" fill="#3B4CCA" />
      <circle cx="102" cy="52" r="13" fill="#B9A7FF" />
      <!-- Hair: a cap over the top of the head, and a bun at the back (she faces right, towards the food) -->
      <path d="M115 52 a13 13 0 0 0 -26 0 q 3 -6 9 -7 q 9 -1 17 7 z" fill="#1E1B4B" />
      <circle cx="91" cy="40" r="6.5" fill="#1E1B4B" />
      <path d="M80 86 C 60 100, 64 116, 84 112" fill="none" stroke="#B9A7FF" stroke-width="10" stroke-linecap="round" />
      <path d="M124 86 C 144 92, 150 96, 156 92" fill="none" stroke="#B9A7FF" stroke-width="10" stroke-linecap="round" />
      <rect x="132" y="84" width="54" height="8" rx="3" fill="#FFFFFF" stroke="#1E1B4B" stroke-width="3" />
      <path d="M144 84 h30 a15 15 0 0 1 -30 0 z" fill="#F25C54" stroke="#1E1B4B" stroke-width="3" />

      <!-- Student two: smaller, further back, a tray with a plate -->
      <path d="M232 132 L222 182 M244 132 L254 180" stroke="#1E1B4B" stroke-width="10" stroke-linecap="round" />
      <path d="M222 84 h30 a7 7 0 0 1 7 7 v43 h-44 v-43 a7 7 0 0 1 7 -7 z" fill="#F25C54" />
      <circle cx="237" cy="68" r="11" fill="#6FD3B0" />
      <!-- Hair: a swept mop with two spikes on the crown and a jagged fringe falling forward (he faces left) -->
      <path d="M249 68 Q 253 56 244 53 L 246 47 L 240 51 L 239 45 L 234 51 Q 224 51 219 60 L 225 59 L 222 67 L 228 61 L 228 69 L 232 62 L 234 68 L 236 61 Q 244 59 249 68 Z" fill="#1E1B4B" />
      <path d="M216 98 C 200 104, 196 112, 192 108" fill="none" stroke="#6FD3B0" stroke-width="9" stroke-linecap="round" />
      <rect x="156" y="100" width="46" height="7" rx="3" fill="#FFFFFF" stroke="#1E1B4B" stroke-width="3" />
      <ellipse cx="179" cy="98" rx="14" ry="5" fill="#FFC94A" stroke="#1E1B4B" stroke-width="3" />
    </svg>
  `,
  styles: `:host { display:block; }`
})
export class HeroArtComponent {}
