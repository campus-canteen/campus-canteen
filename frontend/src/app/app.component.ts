import { Component, signal, ChangeDetectionStrategy } from '@angular/core';
import { HeaderComponent } from './features/header/header.component';
import { OrderConfirmationComponent } from './features/confirmation/order-confirmation.component';
import { PublisherPageComponent } from './features/publisher/publisher-page.component';
import { MyOrdersPageComponent } from './features/orders/my-orders-page.component';
import { StudentMenuPageComponent } from './features/menu/student-menu-page.component';
import { PlaceOrderResponse } from './core/models/api.models';

type Role = 'Student' | 'Publisher';
type StudentView = 'menu' | 'orders' | 'confirmation';

/**
 * Top level: the workspace (Student or Publisher, switched in the header, no authentication) and, for the student, which
 * page is shown. Each page loads its own data when it is shown, so switching never shows stale menus or orders.
 */
@Component({
  selector: 'cc-root',
  standalone: true,
  imports: [HeaderComponent, StudentMenuPageComponent, OrderConfirmationComponent, PublisherPageComponent, MyOrdersPageComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <cc-header [role]="role()" [searchText]="search()" [showSearch]="role() === 'Publisher' || view() === 'menu'"
      [placeholder]="role() === 'Publisher' ? 'Search all menu items...' : 'Search the menu...'"
      (roleChange)="switchRole($event)" (myOrders)="show('orders')" (searchChange)="search.set($event)"></cc-header>
    @if (role() === 'Publisher') {
      <cc-publisher-page [searchText]="search()"></cc-publisher-page>
    } @else {
      @switch (view()) {
        @case ('confirmation') { <cc-order-confirmation [order]="confirmation()!" (back)="show('menu')" (orders)="show('orders')"></cc-order-confirmation> }
        @case ('orders') { <cc-my-orders-page (back)="show('menu')"></cc-my-orders-page> }
        @default { <cc-student-menu-page [searchText]="search()" (placed)="confirm($event)"></cc-student-menu-page> }
      }
    }
  `
})
export class AppComponent {
  readonly role = signal<Role>('Student');
  readonly view = signal<StudentView>('menu');
  readonly search = signal('');
  readonly confirmation = signal<PlaceOrderResponse | null>(null);

  switchRole(role: Role): void {
    this.role.set(role);
    this.search.set('');
    this.view.set('menu');
  }

  show(view: StudentView): void {
    this.search.set('');
    this.view.set(view);
  }

  confirm(order: PlaceOrderResponse): void {
    this.confirmation.set(order);
    this.view.set('confirmation');
  }
}
