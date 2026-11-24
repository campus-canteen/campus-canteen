import { Routes } from '@angular/router';

/**
 * The page map (README §8.5, Sprint 5 step A2): one area per role of D42, every page lazy. The student's area is the
 * root; the staff areas share one shell with a side rail. Pages that later steps fill (A3, A4, B3, the counter and the
 * administrator) are placeholders that say where the work happens today. Until B3 the areas are not guarded: the
 * temporary area switch (Me, and the staff rail) chooses one, and the API still refuses what the account may not do.
 */
const placeholder = () => import('./features/shell/placeholder-page.component').then(m => m.PlaceholderPageComponent);
const staffShell = () => import('./features/shell/staff-shell.component').then(m => m.StaffShellComponent);
const title = (page: string) => `${page} | CampusCanteen`;

export const routes: Routes = [
  {
    path: 'sign-in', title: title('Sign in'), loadComponent: placeholder,
    data: { heading: 'Sign in', note: 'Signing in from the app is coming soon.', link: '/', linkLabel: 'Go to the menu' }
  },
  {
    path: 'register', title: title('Create an account'), loadComponent: placeholder,
    data: { heading: 'Create an account', note: 'Creating an account from the app is coming soon.', link: '/', linkLabel: 'Go to the menu' }
  },
  {
    path: 'manage', loadComponent: staffShell, data: { area: 'manage' },
    children: [
      {
        path: '', pathMatch: 'full', title: title('Today'), loadComponent: placeholder,
        data: { heading: 'Today', note: 'Orders per pickup window and the portions left will show here. Plan and publish menus in Menus.', link: '/manage/menus', linkLabel: 'Go to Menus' }
      },
      { path: 'menus', title: title('Menus'), loadComponent: () => import('./features/publisher/publisher-page.component').then(m => m.PublisherPageComponent) },
      {
        path: 'dishes', title: title('Dishes'), loadComponent: placeholder,
        data: { heading: 'Dishes', note: 'The dish list gets its own page here. For now, create and pick dishes in Menus.', link: '/manage/menus', linkLabel: 'Go to Menus' }
      },
      {
        path: 'forecast', title: title('Forecast'), loadComponent: placeholder,
        data: { heading: 'Forecast', note: 'The demand forecast gets its own page here. For now, it shows next to the menu you publish in Menus.', link: '/manage/menus', linkLabel: 'Go to Menus' }
      },
      {
        path: 'reports', title: title('Reports'), loadComponent: placeholder,
        data: { heading: 'Reports', note: 'Day reports get their own page here. For now, read them at the bottom of Menus.', link: '/manage/menus', linkLabel: 'Go to Menus' }
      }
    ]
  },
  {
    path: 'counter', loadComponent: staffShell, data: { area: 'counter' },
    children: [
      { path: '', title: title('Counter'), loadComponent: placeholder, data: { heading: 'Counter', note: 'Marking pickups and no-shows will happen here.' } }
    ]
  },
  {
    path: 'admin', loadComponent: staffShell, data: { area: 'admin' },
    children: [
      { path: '', title: title('Administration'), loadComponent: placeholder, data: { heading: 'Administration', note: 'Staff accounts will be managed here.' } }
    ]
  },
  {
    path: '', loadComponent: () => import('./features/shell/student-shell.component').then(m => m.StudentShellComponent),
    children: [
      { path: '', pathMatch: 'full', title: title('Menu'), loadComponent: () => import('./features/menu/student-menu-page.component').then(m => m.StudentMenuPageComponent) },
      {
        path: 'week', title: title('Week'), loadComponent: placeholder,
        data: { heading: 'This week', note: 'The menus of the next days get their own page here. For now, choose a day on the menu.', link: '/', linkLabel: 'Go to the menu' }
      },
      { path: 'ticket', title: title('Ticket'), loadComponent: () => import('./features/cart/ticket-page.component').then(m => m.TicketPageComponent) },
      { path: 'orders', title: title('My orders'), loadComponent: () => import('./features/orders/my-orders-page.component').then(m => m.MyOrdersPageComponent) },
      { path: 'orders/:id', title: title('Order'), loadComponent: () => import('./features/confirmation/order-page.component').then(m => m.OrderPageComponent) },
      { path: 'me', title: title('Me'), loadComponent: () => import('./features/me/me-page.component').then(m => m.MePageComponent) }
    ]
  },
  { path: '**', redirectTo: '' }
];
