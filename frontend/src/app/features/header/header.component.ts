import { Component, input, output, signal } from '@angular/core';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-header',
  imports: [IconComponent],
  template: `
    <header class="flex h-20 items-center gap-10 border-b-2 border-ink bg-white px-12">
      <div class="flex w-64 items-center gap-3">
        <svg viewBox="0 0 40 40" aria-hidden="true" class="h-10 w-10">
          <rect x="2" y="12" width="36" height="22" rx="6" fill="#3B4CCA" stroke="#1E1B4B" stroke-width="2.5" />
          <circle cx="15" cy="23" r="5" fill="#FFC94A" stroke="#1E1B4B" stroke-width="2.5" />
          <rect x="23" y="19" width="10" height="8" rx="4" fill="#6FD3B0" stroke="#1E1B4B" stroke-width="2.5" />
        </svg>
        <p class="font-display text-[1.35rem] font-extrabold leading-none tracking-tight text-ink">CampusCanteen</p>
      </div>
      @if (showSearch()) {
        <label class="relative max-w-xl flex-1">
          <span class="sr-only">Search</span>
          <cc-icon name="search" class="absolute left-4 top-1/2 -translate-y-1/2 text-muted"></cc-icon>
          <input [value]="searchText()" (input)="searchChange.emit($any($event.target).value)" [placeholder]="placeholder()"
            class="h-11 w-full rounded-full border-2 border-ink/15 bg-tile pl-11 pr-5 text-sm text-ink outline-none transition placeholder:text-muted focus:border-ink focus:bg-white">
        </label>
      }
      <div class="relative ml-auto flex items-center gap-3">
        @if (role() === 'Student') {
          <button (click)="myOrders.emit()" class="rounded-full px-4 py-2 text-sm font-semibold text-ink transition hover:bg-tray-soft">My orders</button>
        }
        <button (click)="profileOpen.set(!profileOpen())" [attr.aria-expanded]="profileOpen()"
          class="flex items-center gap-2 rounded-full border-2 border-ink bg-white py-1.5 pl-1.5 pr-4 text-sm font-semibold text-ink transition hover:bg-mustard-soft">
          <span class="grid h-7 w-7 place-items-center rounded-full font-display text-sm font-bold" [class]="role() === 'Student' ? 'bg-mint' : 'bg-lilac'">{{ role() === 'Student' ? 'S' : 'P' }}</span>
          {{ role() }} workspace
        </button>
        @if (profileOpen()) {
          <div class="absolute right-0 top-14 z-20 w-56 rounded-2xl border-2 border-ink bg-white p-2 shadow-flat">
            <p class="px-3 pb-1 pt-2 text-xs font-semibold text-muted">Switch workspace</p>
            <button (click)="switchRole('Student')" class="flex w-full items-center justify-between rounded-xl px-3 py-2.5 text-sm font-semibold transition hover:bg-tile"><span>Student</span>@if (role() === 'Student') {<span class="h-2.5 w-2.5 rounded-full bg-tray"></span>}</button>
            <button (click)="switchRole('Publisher')" class="flex w-full items-center justify-between rounded-xl px-3 py-2.5 text-sm font-semibold transition hover:bg-tile"><span>Publisher</span>@if (role() === 'Publisher') {<span class="h-2.5 w-2.5 rounded-full bg-tray"></span>}</button>
          </div>
        }
      </div>
    </header>
  `,
  styles: `:host { display:block; }`
})
export class HeaderComponent {
  readonly searchText = input('');
  readonly showSearch = input(true);
  readonly placeholder = input('Search today’s menu...');
  readonly searchChange = output<string>();
  readonly role = input<'Student' | 'Publisher'>('Student');
  readonly roleChange = output<'Student' | 'Publisher'>();
  readonly myOrders = output<void>();
  readonly profileOpen = signal(false);

  switchRole(role: 'Student' | 'Publisher'): void {
    this.profileOpen.set(false);
    this.roleChange.emit(role);
  }
}
