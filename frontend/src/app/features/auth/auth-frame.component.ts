import { Component } from '@angular/core';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { BrandComponent } from '../shell/brand.component';

/**
 * The frame of the sign-in and register pages, outside every area's shell: the brand, then one narrow column (the
 * heading, the form panel and the links to the other pages, projected by the page), and the language (D57) at its foot.
 * From 1024 px the brand stands on a side panel that says what the app does: the serving line, a pan per category in
 * its food colour, and the three steps of an order. The drawing is decoration; the steps are text.
 */
@Component({
  selector: 'cc-auth-frame',
  imports: [BrandComponent, LanguageSwitchComponent],
  template: `
    <div class="min-h-screen bg-canvas lg:grid lg:grid-cols-2">
      <div class="lg:sticky lg:top-0 lg:flex lg:h-screen lg:flex-col lg:overflow-y-auto lg:border-r lg:border-rim lg:bg-surface lg:px-12 xl:px-16">
        <header class="mx-auto flex h-14 max-w-md items-center px-4 md:h-16 lg:mx-0 lg:max-w-none lg:shrink-0 lg:px-0">
          <cc-brand [compact]="false" />
        </header>
        <aside aria-labelledby="auth-panel-title" class="hidden lg:my-auto lg:block lg:max-w-xl lg:py-10" data-auth-panel>
          <div class="grid grid-cols-4 gap-2 rounded-lg border border-rim-strong bg-sunken p-2" aria-hidden="true">
            @for (pan of pans; track pan.category) {
              <div>
                <div class="flex h-32 items-end overflow-hidden rounded border border-rim-strong bg-surface p-1 xl:h-40">
                  <span class="h-full w-full rounded-sm" [class]="pan.fill"></span>
                </div>
                <p class="-mx-1 mt-1.5 truncate text-center font-display text-sm font-bold text-fg">{{ pan.label }}</p>
              </div>
            }
          </div>
          <h2 id="auth-panel-title" class="mt-10 font-display text-3xl font-bold leading-tight text-fg xl:text-4xl xl:leading-tight" i18n="@@auth.panel.title">Lunch on campus, ordered ahead.</h2>
          <ol class="mt-6 grid gap-3 text-base text-fg-muted" aria-label="How it works" i18n-aria-label="@@auth.panel.how">
            <li class="flex gap-3"><span class="font-display font-bold text-fg" aria-hidden="true">1</span><span i18n="@@auth.panel.choose">Choose dishes from the day’s menu.</span></li>
            <li class="flex gap-3"><span class="font-display font-bold text-fg" aria-hidden="true">2</span><span i18n="@@auth.panel.order">Order before the cutoff and choose a pickup window.</span></li>
            <li class="flex gap-3"><span class="font-display font-bold text-fg" aria-hidden="true">3</span><span i18n="@@auth.panel.collect">Show your ticket at the counter and collect your lunch.</span></li>
          </ol>
        </aside>
      </div>
      <main id="content" class="mx-auto w-full max-w-md px-4 pb-12 pt-6 md:pt-12 lg:my-auto lg:py-12">
        <ng-content />
        <section class="mt-10 border-t border-rim pt-6" aria-labelledby="language-title">
          <h2 id="language-title" class="pb-2 text-sm text-fg-muted" i18n="@@language.title">Language</h2>
          <cc-language-switch />
        </section>
      </main>
    </div>
  `
})
export class AuthFrameComponent {
  /** One full pan per category: a drawing, so never at different levels, which would read as portions left. */
  protected readonly pans = ['Soup', 'Main', 'Side', 'Dessert'].map(category => ({
    category, label: categoryLabel(category), fill: FOOD_FILL[foodTone(category)]
  }));
}
