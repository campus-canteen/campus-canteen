import { Component } from '@angular/core';
import { BrandComponent } from '../shell/brand.component';

/**
 * The frame of the sign-in and register pages, outside every area's shell: the brand, then one narrow column (the
 * heading, the form panel and the links to the other pages, projected by the page).
 */
@Component({
  selector: 'cc-auth-frame',
  imports: [BrandComponent],
  template: `
    <div class="min-h-screen bg-canvas">
      <header class="mx-auto flex h-14 max-w-md items-center px-4 md:h-16">
        <cc-brand [compact]="false" />
      </header>
      <main id="content" class="mx-auto max-w-md px-4 pb-12 pt-6 md:pt-12">
        <ng-content />
      </main>
    </div>
  `
})
export class AuthFrameComponent {}
