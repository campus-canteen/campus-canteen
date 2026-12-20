import { AuditEntry } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';
import { formatRon } from '../../shared/ui/ron.pipe';

/** An account deleted since (R37): the log keeps its id, the email is gone. */
export const DELETED_ACCOUNT = $localize`:@@audit.deletedAccount:a deleted account`;

/** A menu's label is its date as the API wrote it (`2026-11-02`): written as a day; any other label as it is. */
function menuDay(label: string | null): string {
  return label && /^\d{4}-\d{2}-\d{2}$/.test(label) ? formatMenuDate(label) : (label ?? '');
}

function dishText(entry: AuditEntry, locale: string): string | null {
  const dish = entry.target.label ?? '';
  const price = entry.amount === null ? '' : formatRon(entry.amount, locale);
  switch (entry.action) {
    case 'DishCreated':
      return $localize`:@@audit.dishCreated:Added the dish ${dish}:dish: at ${price}:price:.`;
    case 'DishChanged':
      if (entry.previousAmount === null) return $localize`:@@audit.dishChanged:Changed the dish ${dish}:dish:.`;
      return $localize`:@@audit.dishPriceChanged:Changed the dish ${dish}:dish:: its price went from ${formatRon(entry.previousAmount, locale)}:before: to ${price}:price:.`;
    case 'DishDeactivated':
      return $localize`:@@audit.dishDeactivated:Deactivated the dish ${dish}:dish:.`;
    case 'DishReactivated':
      return $localize`:@@audit.dishReactivated:Reactivated the dish ${dish}:dish:.`;
    case 'DishDeleted':
      return $localize`:@@audit.dishDeleted:Deleted the dish ${dish}:dish:.`;
    default:
      return null;
  }
}

function menuText(entry: AuditEntry): string | null {
  const day = menuDay(entry.target.label);
  switch (entry.action) {
    case 'MenuPublished':
      return $localize`:@@audit.menuPublished:Published the menu for ${day}:day:.`;
    case 'MenuChanged':
      return $localize`:@@audit.menuChanged:Changed the menu for ${day}:day:.`;
    case 'MenuDeleted':
      return $localize`:@@audit.menuDeleted:Deleted the menu for ${day}:day:.`;
    default:
      return null;
  }
}

/** A staff account's new role and state: each pair a sentence of its own (a role is never a word put into a sentence). */
function staffChanged(email: string, entry: AuditEntry): string {
  if (entry.role === 'Manager') {
    return entry.isActive
      ? $localize`:@@audit.staffChanged.managerActive:Changed ${email}:email:: now a manager, active.`
      : $localize`:@@audit.staffChanged.managerDeactivated:Changed ${email}:email:: now a manager, deactivated.`;
  }
  return entry.isActive
    ? $localize`:@@audit.staffChanged.counterActive:Changed ${email}:email:: now counter staff, active.`
    : $localize`:@@audit.staffChanged.counterDeactivated:Changed ${email}:email:: now counter staff, deactivated.`;
}

function accountText(entry: AuditEntry, locale: string): string | null {
  const email = entry.target.email ?? DELETED_ACCOUNT;
  const amount = entry.amount === null ? '' : formatRon(entry.amount, locale);
  switch (entry.action) {
    case 'StaffCreated':
      return entry.role === 'Manager'
        ? $localize`:@@audit.staffCreated.manager:Added ${email}:email: as a manager.`
        : $localize`:@@audit.staffCreated.counter:Added ${email}:email: as counter staff.`;
    case 'StaffChanged':
      return staffChanged(email, entry);
    case 'StaffPasswordReset':
      return $localize`:@@audit.staffPasswordReset:Reset the password of ${email}:email:.`;
    case 'StudentDeactivated':
      return $localize`:@@audit.studentDeactivated:Deactivated the student account of ${email}:email:.`;
    case 'StudentReactivated':
      return $localize`:@@audit.studentReactivated:Reactivated the student account of ${email}:email:.`;
    case 'WalletToppedUp':
      return $localize`:@@audit.walletToppedUp:Topped up the wallet of ${email}:email: with ${amount}:amount:.`;
    case 'WalletPaidOut':
      return $localize`:@@audit.walletPaidOut:Paid out ${amount}:amount: from the wallet of ${email}:email:.`;
    default:
      return null;
  }
}

/**
 * What a staff member did, in the page's language (R45): the API sends the action and its values, never its text. Every
 * sentence is whole per action; money by `formatRon` in `locale`, a menu's day by `formatMenuDate`; a dish's name is as
 * the manager typed it then. An action this page does not know yet (an API newer than the page) shows its name.
 */
export function auditText(entry: AuditEntry, locale: string): string {
  return dishText(entry, locale) ?? menuText(entry) ?? accountText(entry, locale) ?? entry.action;
}
