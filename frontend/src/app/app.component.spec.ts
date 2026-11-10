import { Component, input, output, ChangeDetectionStrategy } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AppComponent } from './app.component';
import { HeaderComponent } from './features/header/header.component';
import { PlaceOrderResponse } from './core/models/api.models';
import { placedOrder } from '../testing/api-fakes';

// The pages load their own data and have their own specs; here they are stubs, so only the switching is tested.
@Component({ selector: 'cc-student-menu-page', standalone: true, changeDetection: ChangeDetectionStrategy.Eager, template: 'student menu' })
class StudentMenuStub { readonly searchText = input(''); readonly placed = output<PlaceOrderResponse>(); }
@Component({ selector: 'cc-my-orders-page', standalone: true, changeDetection: ChangeDetectionStrategy.Eager, template: 'my orders' })
class MyOrdersStub { readonly back = output<void>(); }
@Component({ selector: 'cc-order-confirmation', standalone: true, changeDetection: ChangeDetectionStrategy.Eager, template: 'confirmation' })
class ConfirmationStub { readonly order = input<PlaceOrderResponse>(); readonly back = output<void>(); readonly orders = output<void>(); }
@Component({ selector: 'cc-publisher-page', standalone: true, changeDetection: ChangeDetectionStrategy.Eager, template: 'publisher' })
class PublisherStub { readonly searchText = input(''); }

describe('AppComponent', () => {
  let fixture: ComponentFixture<AppComponent>;
  const text = () => fixture.nativeElement.textContent as string;

  beforeEach(() => {
    TestBed.overrideComponent(AppComponent, {
      set: { imports: [HeaderComponent, StudentMenuStub, MyOrdersStub, ConfirmationStub, PublisherStub] }
    });
    fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
  });

  it('given a new visit, when shown, then the student menu is shown', () => {
    expect(text()).toContain('student menu');
  });

  it('given the student menu, when switching to Publisher, then the publisher page is shown', () => {
    fixture.componentInstance.switchRole('Publisher');
    fixture.detectChanges();

    expect(text()).toContain('publisher');
    expect(text()).not.toContain('student menu');
  });

  it('given an order placed, when confirming it, then the confirmation is shown', () => {
    fixture.componentInstance.confirm(placedOrder());
    fixture.detectChanges();

    expect(text()).toContain('confirmation');
  });

  it('given My orders shown, when switching workspaces back and forth, then the student menu is shown again', () => {
    fixture.componentInstance.show('orders');
    fixture.componentInstance.switchRole('Publisher');
    fixture.componentInstance.switchRole('Student');
    fixture.detectChanges();

    expect(text()).toContain('student menu');
  });
});
