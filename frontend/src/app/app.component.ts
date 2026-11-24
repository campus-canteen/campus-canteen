import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** Top level: only the router outlet. The areas, their shells and pages are in `app.routes.ts`. */
@Component({
  selector: 'cc-root',
  imports: [RouterOutlet],
  template: '<router-outlet />'
})
export class AppComponent {}
