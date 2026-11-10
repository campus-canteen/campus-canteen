import { Component, input, output, signal, ChangeDetectionStrategy } from '@angular/core';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-header',
  standalone: true,
  imports: [IconComponent],
  template: `
    <header class="flex h-24 items-center gap-10 border-b border-slate-200/80 bg-white px-12">
      <div class="flex w-64 items-center gap-3">
        <div class="grid h-11 w-11 place-items-center rounded-2xl bg-brand text-lg font-black text-white">cc</div>
        <div><p class="text-lg font-extrabold tracking-tight text-ink">Campus Canteen</p><p class="text-xs font-medium text-muted">Order ahead. Eat better.</p></div>
      </div>
      @if (showSearch()) {
        <label class="relative max-w-2xl flex-1">
          <cc-icon name="search" class="absolute left-5 top-1/2 -translate-y-1/2 text-slate-400"></cc-icon>
          <input [value]="searchText()" (input)="searchChange.emit($any($event.target).value)" [placeholder]="placeholder()"
            class="h-14 w-full rounded-2xl border-0 bg-canvas pl-14 pr-5 text-sm text-ink outline-none ring-1 ring-transparent transition focus:bg-white focus:ring-brand/30">
        </label>
      }
      <div class="relative ml-auto flex items-center gap-5">
        @if (role() === 'Student') {
          <button (click)="myOrders.emit()" class="rounded-xl px-4 py-3 text-sm font-semibold text-muted transition hover:bg-canvas hover:text-ink">My orders</button>
          <div class="h-10 w-px bg-slate-200"></div>
        }
        <button (click)="profileOpen.set(!profileOpen())" class="flex items-center gap-3 rounded-xl p-2 text-left transition hover:bg-canvas">
          <div class="grid h-10 w-10 place-items-center rounded-full bg-[#ffe4d8] font-bold text-brand">{{ role() === 'Student' ? 'S' : 'P' }}</div>
          <div><p class="text-sm font-bold text-ink">{{ role() }}</p><p class="text-xs text-muted">Workspace</p></div>
        </button>
        @if (profileOpen()) {
          <div class="absolute right-0 top-16 z-20 w-56 rounded-2xl border border-slate-100 bg-white p-2 shadow-panel">
            <p class="px-3 py-2 text-xs font-bold uppercase tracking-wider text-muted">Switch workspace</p>
            <button (click)="switchRole('Student')" class="flex w-full items-center justify-between rounded-xl px-3 py-3 text-sm font-bold transition hover:bg-canvas"><span>Student</span>@if (role() === 'Student') {<span class="text-brand">●</span>}</button>
            <button (click)="switchRole('Publisher')" class="flex w-full items-center justify-between rounded-xl px-3 py-3 text-sm font-bold transition hover:bg-canvas"><span>Publisher</span>@if (role() === 'Publisher') {<span class="text-brand">●</span>}</button>
          </div>
        }
      </div>
    </header>
  `,
  changeDetection: ChangeDetectionStrategy.Eager,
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
