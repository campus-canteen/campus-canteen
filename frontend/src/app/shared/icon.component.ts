import { Component, input } from '@angular/core';

@Component({
  selector: 'cc-icon',
  template: `
    @switch (name()) {
      @case ('search') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="11" cy="11" r="6"/><path d="m16 16 4 4"/></svg> }
      @case ('bag') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M5 8h14l-1 12H6L5 8Z"/><path d="M9 8a3 3 0 0 1 6 0"/></svg> }
      @case ('plus') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 5v14M5 12h14"/></svg> }
      @case ('minus') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M5 12h14"/></svg> }
      @case ('check') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m5 12 4 4L19 6"/></svg> }
      @case ('pan') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="6" width="18" height="12" rx="1.5"/><path d="M8 9v6M12 9v6M16 9v6"/></svg> }
      @case ('calendar') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="4" y="5" width="16" height="15" rx="1.5"/><path d="M4 10h16M9 3v4M15 3v4"/></svg> }
      @case ('ticket') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 7h16v3a2 2 0 0 0 0 4v3H4v-3a2 2 0 0 0 0-4V7Z"/><path d="M14 7v10" stroke-dasharray="2 2"/></svg> }
      @case ('user') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="8" r="3.5"/><path d="M5 20a7 7 0 0 1 14 0"/></svg> }
      @case ('profile') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="5" width="18" height="14" rx="1.5"/><circle cx="9" cy="11" r="2"/><path d="M5.5 16a3.5 3.5 0 0 1 7 0M15 10h3M15 14h3"/></svg> }
      @case ('list') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M9 6h11M9 12h11M9 18h11M4 6h1M4 12h1M4 18h1"/></svg> }
      @case ('clock') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="8"/><path d="M12 8v4l3 2"/></svg> }
      @case ('chart') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 20h16M7 16v-4M12 16V7M17 16v-7"/></svg> }
      @case ('report') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M6 3h9l4 4v14H6V3Z"/><path d="M9 12h7M9 16h7M14 3v5h5"/></svg> }
      @case ('counter') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 11h18M5 11v9M19 11v9M7 11V7a5 5 0 0 1 10 0v4"/></svg> }
      @case ('shield') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 3 5 6v5c0 4.5 3 8 7 10 4-2 7-5.5 7-10V6l-7-3Z"/></svg> }
      @case ('bars') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 7h16M4 12h16M4 17h16"/></svg> }
      @case ('chevron') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m6 9 6 6 6-6"/></svg> }
      @case ('chevron-left') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m15 6-6 6 6 6"/></svg> }
      @case ('chevron-right') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m9 6 6 6-6 6"/></svg> }
      @case ('download') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 4v11M7 10l5 5 5-5M5 20h14"/></svg> }
      <!-- A bell: the student's notifications (D70). -->
      @case ('bell') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15L6 16Z"/><path d="M10 20a2 2 0 0 0 4 0"/></svg> }
      <!-- A star: a dish the student starred (R43), outlined or filled. -->
      @case ('star') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m12 3.5 2.6 5.3 5.9.9-4.3 4.1 1 5.8-5.2-2.7-5.2 2.7 1-5.8-4.3-4.1 5.9-.9L12 3.5Z"/></svg> }
      @case ('star-filled') { <svg viewBox="0 0 24 24" fill="currentColor" stroke="currentColor"><path d="m12 3.5 2.6 5.3 5.9.9-4.3 4.1 1 5.8-5.2-2.7-5.2 2.7 1-5.8-4.3-4.1 5.9-.9L12 3.5Z"/></svg> }
      @case ('eye') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12Z"/><circle cx="12" cy="12" r="3"/></svg> }
      @case ('eye-off') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M10.6 5.6A9.6 9.6 0 0 1 12 5.5c6 0 9.5 6.5 9.5 6.5a17 17 0 0 1-2.6 3.4M6.6 6.6C3.9 8.3 2.5 12 2.5 12S6 18.5 12 18.5c1.9 0 3.5-.6 4.9-1.5"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2M4 4l16 16"/></svg> }
      <!-- A wallet: the student's prepaid money and the counter's top-up (D66). -->
      @case ('wallet') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 7h14a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7Z"/><path d="M4 7l11-3v3M15 13h5v3h-5a1.5 1.5 0 0 1 0-3Z"/></svg> }
      <!-- A camera's frame around a code: the counter's Scan (D64). -->
      @case ('scan') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 8V5a1 1 0 0 1 1-1h3M16 4h3a1 1 0 0 1 1 1v3M20 16v3a1 1 0 0 1-1 1h-3M8 20H5a1 1 0 0 1-1-1v-3"/><path d="M8 8h3v3H8zM13 13h3v3h-3zM13 8h3M8 16h3"/></svg> }
      <!-- A thumb up and down: rating a dish (R31, D65). -->
      @case ('thumb-up') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M7 11v9H4v-9h3Z"/><path d="M7 11l4-7c1.4 0 2.5 1.2 2.2 2.6L12.6 10H19a2 2 0 0 1 2 2.3l-1.2 6A2 2 0 0 1 17.8 20H7"/></svg> }
      @case ('thumb-down') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><g transform="rotate(180 12 12)"><path d="M7 11v9H4v-9h3Z"/><path d="M7 11l4-7c1.4 0 2.5 1.2 2.2 2.6L12.6 10H19a2 2 0 0 1 2 2.3l-1.2 6A2 2 0 0 1 17.8 20H7"/></g></svg> }
      @case ('close') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m6 6 12 12M18 6 6 18"/></svg> }
      <!-- A chart's forms (D54, cc-chart-choice): each drawn as the marks it shows. -->
      @case ('form-bar') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="9" width="18" height="6"/><path d="M10 9v6M16 9v6"/></svg> }
      @case ('form-donut') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3.5"/><path d="M12 4v4.5M19 16l-3.9-2.2"/></svg> }
      @case ('form-pie') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="8"/><path d="M12 4v8l6.9 4"/></svg> }
      @case ('form-stacked') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 6h16M4 12h12M4 18h8M12 4v4M9 10v4M6 16v4"/></svg> }
      @case ('form-side-by-side') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 5h14M4 9h9M4 15h16M4 19h7"/></svg> }
      @case ('form-percent') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 6h16M4 12h16M4 18h16M14 4v4M9 10v4M16 16v4"/></svg> }
      @case ('form-share') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M11 5a8 8 0 1 0 8 8h-8V5Z"/><path d="M14.5 2.5a7 7 0 0 1 7 7h-7v-7Z"/></svg> }
      @case ('form-columns') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 20h16M7 20v-8M11 20V6M15 20v-9M19 20v-5"/></svg> }
      @case ('form-line') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m4 17 5-6 4 3 7-8"/></svg> }
      @case ('form-lines') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m4 14 5-6 4 3 7-7"/><path d="m4 20 5-3 4 1 7-5" stroke-dasharray="2 2.5"/></svg> }
      @case ('form-fill') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="5" y="4" width="5" height="16"/><rect x="14" y="4" width="5" height="16"/><path d="M5 13h5M14 8h5"/></svg> }
      @case ('form-difference') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 12h18M7 12V5M12 12v6M17 12V8"/></svg> }
      @default { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="9"/></svg> }
    }
  `,
  // Decorative: every icon sits next to a word or inside a control with its own name.
  host: { 'aria-hidden': 'true' },
  styles: `:host { display:inline-flex; width:1.15rem; height:1.15rem; } svg { width:100%; height:100%; stroke-width:1.8; stroke-linecap:round; stroke-linejoin:round; }`
})
export class IconComponent {
  readonly name = input.required<string>();
}
