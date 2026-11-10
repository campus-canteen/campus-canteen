import { Component, input, output } from '@angular/core';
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
      <label class="relative max-w-2xl flex-1">
        <cc-icon name="search" class="absolute left-5 top-1/2 -translate-y-1/2 text-slate-400"></cc-icon>
        <input [value]="searchText()" (input)="searchChange.emit($any($event.target).value)" placeholder="Search today’s menu..."
          class="h-14 w-full rounded-2xl border-0 bg-canvas pl-14 pr-5 text-sm text-ink outline-none ring-1 ring-transparent transition focus:bg-white focus:ring-brand/30">
      </label>
      <div class="ml-auto flex items-center gap-5">
        <button class="rounded-xl px-4 py-3 text-sm font-semibold text-muted transition hover:bg-canvas hover:text-ink">My orders</button>
        <div class="h-10 w-px bg-slate-200"></div>
        <div class="flex items-center gap-3"><div class="grid h-10 w-10 place-items-center rounded-full bg-[#ffe4d8] font-bold text-brand">TM</div><div><p class="text-sm font-bold text-ink">Teodora</p><p class="text-xs text-muted">Student</p></div></div>
      </div>
    </header>
  `,
  styles: `:host { display:block; }`
})
export class HeaderComponent {
  readonly searchText = input('');
  readonly searchChange = output<string>();
}
