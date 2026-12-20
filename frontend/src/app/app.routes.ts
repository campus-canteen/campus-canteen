import { Routes } from '@angular/router';
import { areaGuard, signedOutGuard } from './core/auth/access';

/**
 * The page map (README §8.5, Sprint 5 step A2): one area per role of D42, every page lazy. The student's area is the
 * root; the staff areas share one shell with a side rail. Each area is guarded for its role (B3): nobody
 * signed in goes to that area's sign-in page (students, staff, administrator), another role to its own area. The API
 * still refuses what the account may not do (R16).
 */
const signIn = () => import('./features/auth/sign-in-page.component').then(m => m.SignInPageComponent);
const staffShell = () => import('./features/shell/staff-shell.component').then(m => m.StaffShellComponent);
const title = (page: string) => `${page} | CampusCanteen`;
const staffProfile = {
  path: 'profile', title: title($localize`:@@route.profile:Profile`),
  loadComponent: () => import('./features/profile/staff-profile-page.component').then(m => m.StaffProfilePageComponent)
};

export const routes: Routes = [
  { path: 'sign-in', title: title($localize`:@@route.signIn:Sign in`), canActivate: [signedOutGuard], loadComponent: signIn, data: { page: 'student' } },
  { path: 'staff/sign-in', title: title($localize`:@@route.staffSignIn:Staff sign-in`), canActivate: [signedOutGuard], loadComponent: signIn, data: { page: 'staff' } },
  // Before `admin`, so the administrator's sign-in is not a page of the guarded area.
  { path: 'admin/sign-in', title: title($localize`:@@route.adminSignIn:Administrator sign-in`), canActivate: [signedOutGuard], loadComponent: signIn, data: { page: 'admin' } },
  {
    path: 'register', title: title($localize`:@@route.register:Create an account`), canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/register-page.component').then(m => m.RegisterPageComponent)
  },
  {
    path: 'forgot-password', title: title($localize`:@@route.forgotPassword:Forgot password`), canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/forgot-password-page.component').then(m => m.ForgotPasswordPageComponent)
  },
  {
    path: 'manage', canActivate: [areaGuard('Manager')], loadComponent: staffShell, data: { area: 'manage' },
    children: [
      { path: '', pathMatch: 'full', title: title($localize`:@@route.today:Today`), loadComponent: () => import('./features/manage/today-page.component').then(m => m.TodayPageComponent) },
      { path: 'menus', title: title($localize`:@@route.menus:Menus`), loadComponent: () => import('./features/manage/menus-page.component').then(m => m.MenusPageComponent) },
      { path: 'dishes', title: title($localize`:@@route.dishes:Dishes`), loadComponent: () => import('./features/manage/dishes-page.component').then(m => m.DishesPageComponent) },
      { path: 'forecast', title: title($localize`:@@route.forecast:Forecast`), loadComponent: () => import('./features/manage/forecast-page.component').then(m => m.ForecastPageComponent) },
      { path: 'reports', title: title($localize`:@@route.reports:Reports`), loadComponent: () => import('./features/manage/reports-page.component').then(m => m.ReportsPageComponent) },
      staffProfile
    ]
  },
  {
    path: 'counter', canActivate: [areaGuard('CounterStaff')], loadComponent: staffShell, data: { area: 'counter' },
    children: [
      { path: '', pathMatch: 'full', title: title($localize`:@@route.counter:Counter`), loadComponent: () => import('./features/counter/counter-page.component').then(m => m.CounterPageComponent) },
      staffProfile
    ]
  },
  {
    path: 'admin', canActivate: [areaGuard('Administrator')], loadComponent: staffShell, data: { area: 'admin' },
    children: [
      { path: '', pathMatch: 'full', title: title($localize`:@@route.staffAccounts:Staff accounts`), loadComponent: () => import('./features/admin/staff-accounts-page.component').then(m => m.StaffAccountsPageComponent) },
      { path: 'students', title: title($localize`:@@route.students:Students`), loadComponent: () => import('./features/admin/students-page.component').then(m => m.StudentsPageComponent) },
      { path: 'audit', title: title($localize`:@@route.audit:Audit log`), loadComponent: () => import('./features/admin/audit-page.component').then(m => m.AuditPageComponent) },
      staffProfile
    ]
  },
  {
    path: '', canActivate: [areaGuard('Student')], loadComponent: () => import('./features/shell/student-shell.component').then(m => m.StudentShellComponent),
    children: [
      { path: '', pathMatch: 'full', title: title($localize`:@@route.menu:Menu`), loadComponent: () => import('./features/menu/student-menu-page.component').then(m => m.StudentMenuPageComponent) },
      { path: 'week', title: title($localize`:@@route.week:Week`), loadComponent: () => import('./features/week/week-page.component').then(m => m.WeekPageComponent) },
      { path: 'ticket', title: title($localize`:@@route.ticket:Ticket`), loadComponent: () => import('./features/cart/ticket-page.component').then(m => m.TicketPageComponent) },
      { path: 'orders', title: title($localize`:@@route.myOrders:My orders`), loadComponent: () => import('./features/orders/my-orders-page.component').then(m => m.MyOrdersPageComponent) },
      { path: 'orders/:id', title: title($localize`:@@route.order:Order`), loadComponent: () => import('./features/confirmation/order-page.component').then(m => m.OrderPageComponent) },
      { path: 'wallet', title: title($localize`:@@route.wallet:Wallet`), loadComponent: () => import('./features/wallet/wallet-page.component').then(m => m.WalletPageComponent) },
      { path: 'notifications', title: title($localize`:@@route.notifications:Notifications`), loadComponent: () => import('./features/notifications/notifications-page.component').then(m => m.NotificationsPageComponent) },
      { path: 'spending', title: title($localize`:@@route.spending:Spending`), loadComponent: () => import('./features/spending/spending-page.component').then(m => m.SpendingPageComponent) },
      { path: 'me', title: title($localize`:@@route.me:Me`), loadComponent: () => import('./features/me/me-page.component').then(m => m.MePageComponent) }
    ]
  },
  { path: '**', redirectTo: '' }
];
