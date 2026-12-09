import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { followNavigation } from './shared/ui/focus';

/**
 * Top level: only the router outlet. The areas, their shells and pages are in `app.routes.ts`. After each navigation
 * to another page the focus goes to that page's heading (`followNavigation`).
 */
@Component({
  selector: 'cc-root',
  imports: [RouterOutlet],
  template: '<router-outlet />'
})
export class AppComponent {
  constructor() {
    followNavigation();
  }
}
