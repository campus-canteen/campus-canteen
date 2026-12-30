/** One link of a shell's navigation. `exact` marks an area's home, which is current only on its own URL. */
export interface NavItem {
  path: string;
  label: string;
  icon: string;
  exact?: boolean;
  /** In the student's top bar only from 1024 px, where it fits in every language. */
  wide?: boolean;
}

export type StaffArea = 'manage' | 'counter' | 'admin';

/** The staff profile (D68), last in every staff area's rail. */
function profileOf(area: string): NavItem {
  return { path: `/${area}/profile`, label: $localize`:@@nav.profile:Profile`, icon: 'profile' };
}

/** The student's four places on a phone's bottom bar (README §8.5); the desktop top bar adds My orders, Wallet and Spending. */
export const STUDENT_NAV: readonly NavItem[] = [
  { path: '/', label: $localize`:@@nav.menu:Menu`, icon: 'pan', exact: true },
  { path: '/week', label: $localize`:@@nav.week:Week`, icon: 'calendar' },
  { path: '/ticket', label: $localize`:@@nav.ticket:Ticket`, icon: 'ticket' },
  { path: '/me', label: $localize`:@@nav.me:Me`, icon: 'user' }
];

export const STAFF_AREAS: Readonly<Record<StaffArea, { title: string; nav: readonly NavItem[] }>> = {
  manage: {
    title: $localize`:@@area.manager:Manager`,
    nav: [
      { path: '/manage', label: $localize`:@@nav.today:Today`, icon: 'clock', exact: true },
      { path: '/manage/menus', label: $localize`:@@nav.menus:Menus`, icon: 'pan' },
      { path: '/manage/dishes', label: $localize`:@@nav.dishes:Dishes`, icon: 'list' },
      { path: '/manage/forecast', label: $localize`:@@nav.forecast:Forecast`, icon: 'chart' },
      { path: '/manage/reports', label: $localize`:@@nav.reports:Reports`, icon: 'report' },
      profileOf('manage')
    ]
  },
  counter: {
    title: $localize`:@@area.counterStaff:Counter staff`,
    nav: [{ path: '/counter', label: $localize`:@@nav.counter:Counter`, icon: 'counter', exact: true }, profileOf('counter')]
  },
  admin: {
    title: $localize`:@@area.administrator:Administrator`,
    nav: [
      { path: '/admin', label: $localize`:@@nav.staffAccounts:Staff accounts`, icon: 'user', exact: true },
      { path: '/admin/students', label: $localize`:@@nav.students:Students`, icon: 'list' },
      { path: '/admin/audit', label: $localize`:@@nav.audit:Audit log`, icon: 'shield' },
      profileOf('admin')
    ]
  }
};
