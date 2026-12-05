import { Component } from '@angular/core';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { BrandComponent } from '../shell/brand.component';

/**
 * The frame of the sign-in and register pages, outside every area's shell: the brand, then one narrow column (the
 * heading, the form panel and the links to the other pages, projected by the page), and the language (D57) at its foot.
 */
@Component({
  selector: 'cc-auth-frame',
  imports: [BrandComponent, LanguageSwitchComponent],
  template: `
    <div class="min-h-screen bg-canvas">
      <header class="mx-auto flex h-14 max-w-md items-center px-4 md:h-16">
        <cc-brand [compact]="false" />
      </header>
      <main id="content" class="mx-auto max-w-md px-4 pb-12 pt-6 md:pt-12">
        <ng-content />
        <section class="mt-10 border-t border-rim pt-6" aria-labelledby="language-title">
          <h2 id="language-title" class="pb-2 text-sm text-fg-muted" i18n="@@language.title">Language</h2>
          <cc-language-switch />
        </section>
      </main>
    </div>
  `
})
export class AuthFrameComponent {}
