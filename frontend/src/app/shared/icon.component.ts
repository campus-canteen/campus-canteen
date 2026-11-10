import { Component, input, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'cc-icon',
  standalone: true,
  template: `
    @switch (name()) {
      @case ('search') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="11" cy="11" r="6"/><path d="m16 16 4 4"/></svg> }
      @case ('bag') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M5 8h14l-1 12H6L5 8Z"/><path d="M9 8a3 3 0 0 1 6 0"/></svg> }
      @case ('plus') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 5v14M5 12h14"/></svg> }
      @case ('minus') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M5 12h14"/></svg> }
      @case ('check') { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="m5 12 4 4L19 6"/></svg> }
      @default { <svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="9"/></svg> }
    }
  `,
  changeDetection: ChangeDetectionStrategy.Eager,
  styles: `:host { display:inline-flex; width:1.15rem; height:1.15rem; } svg { width:100%; height:100%; stroke-width:1.8; stroke-linecap:round; stroke-linejoin:round; }`
})
export class IconComponent {
  readonly name = input.required<string>();
}
