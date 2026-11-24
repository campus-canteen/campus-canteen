/** One link of a shell's navigation. `exact` marks an area's home, which is current only on its own URL. */
export interface NavItem {
  path: string;
  label: string;
  icon: string;
  exact?: boolean;
}

export type StaffArea = 'manage' | 'counter' | 'admin';

/** The student's four places on a phone's bottom bar (README §8.5); the desktop top bar adds My orders. */
export const STUDENT_NAV: readonly NavItem[] = [
  { path: '/', label: 'Menu', icon: 'pan', exact: true },
  { path: '/week', label: 'Week', icon: 'calendar' },
  { path: '/ticket', label: 'Ticket', icon: 'ticket' },
  { path: '/me', label: 'Me', icon: 'user' }
];

export const STAFF_AREAS: Readonly<Record<StaffArea, { title: string; nav: readonly NavItem[] }>> = {
  manage: {
    title: 'Manager',
    nav: [
      { path: '/manage', label: 'Today', icon: 'clock', exact: true },
      { path: '/manage/menus', label: 'Menus', icon: 'pan' },
      { path: '/manage/dishes', label: 'Dishes', icon: 'list' },
      { path: '/manage/forecast', label: 'Forecast', icon: 'chart' },
      { path: '/manage/reports', label: 'Reports', icon: 'report' }
    ]
  },
  counter: { title: 'Counter staff', nav: [{ path: '/counter', label: 'Counter', icon: 'counter', exact: true }] },
  admin: { title: 'Administrator', nav: [{ path: '/admin', label: 'Administration', icon: 'shield', exact: true }] }
};

/**
 * The temporary area switch (until B3's sign-in pages): which role's pages to look at. It only navigates; the API still
 * answers with what the signed-in account may do (D42).
 */
export const AREAS: readonly NavItem[] = [
  { path: '/', label: 'Student', icon: 'pan', exact: true },
  { path: '/manage', label: 'Manager', icon: 'clock' },
  { path: '/counter', label: 'Counter staff', icon: 'counter' },
  { path: '/admin', label: 'Administrator', icon: 'shield' }
];
