import { auditText, DELETED_ACCOUNT } from './audit-text';
import { AuditEntry } from '../../core/models/api.models';
import { auditEntry } from '../../../testing/api-fakes';

const nbsp = '\u00a0';
const account = (email: string | null) => ({ id: 'account-1', label: null, email });

// Every staff action as one whole sentence (R45): the API sends the action and its values, the UI words it.
describe('auditText', () => {
  const cases: [string, Partial<AuditEntry>, string][] = [
    ['a dish added', {}, `Added the dish Tomato soup (SYNTHETIC) at 12.50${nbsp}RON.`],
    ['a dish changed, not its price', { action: 'DishChanged', amount: 12.5 }, 'Changed the dish Tomato soup (SYNTHETIC).'],
    ['a price changed', { action: 'DishChanged', amount: 12.5, previousAmount: 10 },
      `Changed the dish Tomato soup (SYNTHETIC): its price went from 10.00${nbsp}RON to 12.50${nbsp}RON.`],
    ['a dish deactivated', { action: 'DishDeactivated', amount: null }, 'Deactivated the dish Tomato soup (SYNTHETIC).'],
    ['a dish reactivated', { action: 'DishReactivated', amount: null }, 'Reactivated the dish Tomato soup (SYNTHETIC).'],
    ['a dish deleted', { action: 'DishDeleted', amount: null }, 'Deleted the dish Tomato soup (SYNTHETIC).'],
    ['a menu published', { action: 'MenuPublished', amount: null, target: { id: 'menu-1', label: '2026-11-03', email: null } }, 'Published the menu for Tue 3 Nov.'],
    ['a menu changed', { action: 'MenuChanged', amount: null, target: { id: 'menu-1', label: '2026-11-03', email: null } }, 'Changed the menu for Tue 3 Nov.'],
    ['a menu deleted', { action: 'MenuDeleted', amount: null, target: { id: 'menu-1', label: '2026-11-03', email: null } }, 'Deleted the menu for Tue 3 Nov.'],
    ['a manager added', { action: 'StaffCreated', amount: null, role: 'Manager', isActive: true, target: account('ana@canteen.example') }, 'Added ana@canteen.example as a manager.'],
    ['counter staff added', { action: 'StaffCreated', amount: null, role: 'CounterStaff', isActive: true, target: account('ana@canteen.example') }, 'Added ana@canteen.example as counter staff.'],
    ['a manager, active', { action: 'StaffChanged', amount: null, role: 'Manager', isActive: true, target: account('ana@canteen.example') }, 'Changed ana@canteen.example: now a manager, active.'],
    ['a manager, deactivated', { action: 'StaffChanged', amount: null, role: 'Manager', isActive: false, target: account('ana@canteen.example') }, 'Changed ana@canteen.example: now a manager, deactivated.'],
    ['counter staff, active', { action: 'StaffChanged', amount: null, role: 'CounterStaff', isActive: true, target: account('ana@canteen.example') }, 'Changed ana@canteen.example: now counter staff, active.'],
    ['counter staff, deactivated', { action: 'StaffChanged', amount: null, role: 'CounterStaff', isActive: false, target: account('ana@canteen.example') }, 'Changed ana@canteen.example: now counter staff, deactivated.'],
    ['a password reset', { action: 'StaffPasswordReset', amount: null, target: account('ana@canteen.example') }, 'Reset the password of ana@canteen.example.'],
    ['a student deactivated', { action: 'StudentDeactivated', amount: null, target: account('ana.pop@info.uaic.ro') }, 'Deactivated the student account of ana.pop@info.uaic.ro.'],
    ['a student reactivated', { action: 'StudentReactivated', amount: null, target: account('ana.pop@info.uaic.ro') }, 'Reactivated the student account of ana.pop@info.uaic.ro.'],
    ['a top-up', { action: 'WalletToppedUp', amount: 7.5, target: account('ana.pop@info.uaic.ro') }, `Topped up the wallet of ana.pop@info.uaic.ro with 7.50${nbsp}RON.`],
    ['a payout', { action: 'WalletPaidOut', amount: 20, target: account('ana.pop@info.uaic.ro') }, `Paid out 20.00${nbsp}RON from the wallet of ana.pop@info.uaic.ro.`]
  ];
  for (const [what, overrides, expected] of cases) {
    it(`given ${what}, when worded, then it reads "${expected}"`, () => {
      const text = auditText(auditEntry(overrides), 'en-GB');

      expect(text).toBe(expected);
    });
  }

  it('given an account deleted since, when worded, then it names a deleted account', () => {
    const text = auditText(auditEntry({ action: 'WalletPaidOut', amount: 20, target: account(null) }), 'en-GB');

    expect(text).toBe(`Paid out 20.00${nbsp}RON from the wallet of ${DELETED_ACCOUNT}.`);
  });

  it('given a menu label that is not a date, when worded, then it shows the label as it is', () => {
    const text = auditText(auditEntry({ action: 'MenuPublished', amount: null, target: { id: 'menu-1', label: 'Exam week', email: null } }), 'en-GB');

    expect(text).toBe('Published the menu for Exam week.');
  });

  it('given a dish with no label, when worded, then the name is left empty, not the word null', () => {
    const text = auditText(auditEntry({ action: 'DishDeleted', amount: null, target: { id: 'dish-1', label: null, email: null } }), 'en-GB');

    expect(text).toBe('Deleted the dish .');
  });

  it('given a menu with no label, when worded, then the day is left empty', () => {
    const text = auditText(auditEntry({ action: 'MenuDeleted', amount: null, target: { id: 'menu-1', label: null, email: null } }), 'en-GB');

    expect(text).toBe('Deleted the menu for .');
  });

  it('given an action newer than the page, when worded, then it shows the action\'s name', () => {
    const text = auditText(auditEntry({ action: 'SomethingNew' as AuditEntry['action'] }), 'en-GB');

    expect(text).toBe('SomethingNew');
  });
});
