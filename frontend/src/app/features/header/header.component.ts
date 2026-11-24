import { Component, inject, input, output, signal } from '@angular/core';
import { IconComponent } from '../../shared/icon.component';
import { ThemeChoice, ThemeStore } from '../../core/state/theme.store';

@Component({
  selector: 'cc-header',
  imports: [IconComponent],
  template: `
    <header class="flex h-16 items-center gap-10 border-b border-rim bg-surface px-12">
      <div class="flex w-64 items-center gap-3">
        <!-- The mark: a gastronorm pan seen from above, two portions in it. -->
        <svg viewBox="0 0 32 32" aria-hidden="true" class="h-8 w-8 text-fg">
          <rect x="3" y="7" width="26" height="18" rx="2" fill="none" stroke="currentColor" stroke-width="2" />
          <rect x="7" y="11" width="8" height="10" rx="1" fill="currentColor" />
          <rect x="17" y="11" width="8" height="10" rx="1" fill="currentColor" opacity=".45" />
        </svg>
        <p class="font-display text-xl font-bold leading-none text-fg">CampusCanteen</p>
      </div>
      @if (showSearch()) {
        <label class="relative max-w-xl flex-1">
          <span class="sr-only">Search</span>
          <cc-icon name="search" class="absolute left-3 top-1/2 -translate-y-1/2 text-fg-muted"></cc-icon>
          <input [value]="searchText()" (input)="searchChange.emit($any($event.target).value)" [placeholder]="placeholder()"
            class="h-11 w-full rounded border border-rim-strong bg-canvas pl-10 pr-4 text-base text-fg transition-colors duration-quick ease-out placeholder:text-fg-muted hover:border-fg">
        </label>
      }
      <div class="relative ml-auto flex items-center gap-2">
        @if (role() === 'Student') {
          <button (click)="myOrders.emit()" class="min-h-tap rounded px-4 text-sm font-semibold text-fg transition-colors duration-quick ease-out hover:bg-sunken">My orders</button>
        }
        <button (click)="profileOpen.set(!profileOpen())" [attr.aria-expanded]="profileOpen()"
          class="flex min-h-tap items-center gap-2 rounded border border-rim-strong bg-surface pl-1.5 pr-4 text-sm font-semibold text-fg transition-colors duration-quick ease-out hover:bg-sunken">
          <span class="grid h-8 w-8 place-items-center rounded bg-action font-display text-sm font-bold text-on-action">{{ role() === 'Student' ? 'S' : 'P' }}</span>
          {{ role() }} workspace
        </button>
        @if (profileOpen()) {
          <div class="absolute right-0 top-14 z-20 w-60 rounded-lg border border-rim bg-surface p-2 shadow-lift">
            <p class="px-3 pb-1 pt-2 text-sm text-fg-muted">Switch workspace</p>
            @for (item of roles; track item) {
              <button (click)="switchRole(item)" [attr.aria-pressed]="role() === item" class="flex min-h-tap w-full items-center justify-between rounded px-3 text-sm font-semibold text-fg transition-colors duration-quick ease-out hover:bg-sunken">
                <span>{{ item }}</span>@if (role() === item) {<cc-icon name="check"></cc-icon>}
              </button>
            }
            <p class="mt-2 border-t border-rim px-3 pb-1 pt-3 text-sm text-fg-muted">Theme</p>
            <div class="grid grid-cols-3 gap-1 px-1 pb-1" role="group" aria-label="Theme">
              @for (option of themes; track option.value) {
                <button (click)="theme.choice.set(option.value)" [attr.aria-pressed]="theme.choice() === option.value"
                  class="min-h-tap rounded border text-sm font-semibold transition-colors duration-quick ease-out"
                  [class]="theme.choice() === option.value ? 'border-action bg-action text-on-action' : 'border-rim-strong text-fg hover:bg-sunken'">{{ option.label }}</button>
              }
            </div>
          </div>
        }
      </div>
    </header>
  `,
  styles: `:host { display:block; }`
})
export class HeaderComponent {
  readonly theme = inject(ThemeStore);
  readonly searchText = input('');
  readonly showSearch = input(true);
  readonly placeholder = input('Search today’s menu...');
  readonly searchChange = output<string>();
  readonly role = input<'Student' | 'Publisher'>('Student');
  readonly roleChange = output<'Student' | 'Publisher'>();
  readonly myOrders = output<void>();
  readonly profileOpen = signal(false);
  readonly roles = ['Student', 'Publisher'] as const;
  readonly themes: { value: ThemeChoice; label: string }[] = [
    { value: 'system', label: 'Device' }, { value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' }
  ];

  switchRole(role: 'Student' | 'Publisher'): void {
    this.profileOpen.set(false);
    this.roleChange.emit(role);
  }
}
