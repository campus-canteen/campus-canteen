import { StudentNotification } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';
import { formatRon } from '../../shared/ui/ron.pipe';

/** Where a notification leads: a page of the student's area and the words of its link. */
export interface NotificationLink { path: string[]; queryParams?: Record<string, string>; label: string; }

/**
 * A notification in the page's language (D70, R39): the API sends its kind and values, never its text. Every sentence is
 * written whole per kind, the day by `formatMenuDate`, money by `formatRon` in `locale`; a dish's name is as the manager
 * typed it. Only the values a kind has are read, so a missing one is a bug in the API's answer, shown as an empty word.
 */
export function notificationText(notification: StudentNotification, locale: string): string {
  const date = notification.menuDate ? formatMenuDate(notification.menuDate) : '';
  const dish = notification.dishName ?? '';
  const amount = notification.amount === null ? '' : formatRon(notification.amount, locale);
  switch (notification.kind) {
    case 'DishBack':
      return $localize`:@@notifications.dishBack:${dish}:dish: is back for ${date}:date:. No portion is held for you: the first to order gets it.`;
    case 'CutoffReminder':
      return $localize`:@@notifications.reminder:Your cart for ${date}:date: is saved but not ordered yet. Order it before the cutoff.`;
    case 'TopUpCredited':
      return $localize`:@@notifications.topUp:Your card top-up of ${amount}:amount: is in your wallet.`;
    case 'CounterTopUp':
      return $localize`:@@notifications.counterTopUp:The counter added ${amount}:amount: in cash to your wallet.`;
    case 'CounterPayOut':
      return $localize`:@@notifications.counterPayOut:The counter paid your whole balance out in cash: ${amount}:amount:.`;
    case 'NoShowRecorded':
      return notification.amount === null
        ? $localize`:@@notifications.noShow:Your order for ${date}:date: was not picked up.`
        : $localize`:@@notifications.noShowKept:Your order for ${date}:date: was not picked up. The ${amount}:amount: paid from your wallet is not refunded.`;
  }
}

/** Where to act on it: the day's menu, the ticket, the wallet or the order. */
export function notificationLink(notification: StudentNotification): NotificationLink {
  switch (notification.kind) {
    case 'DishBack':
      return { path: ['/'], queryParams: notification.menuDate ? { day: notification.menuDate } : undefined, label: $localize`:@@notifications.link.menu:See the menu` };
    case 'CutoffReminder':
      return { path: ['/ticket'], label: $localize`:@@notifications.link.ticket:Open your ticket` };
    case 'TopUpCredited':
    case 'CounterTopUp':
    case 'CounterPayOut':
      return { path: ['/wallet'], label: $localize`:@@nav.wallet:Wallet` };
    case 'NoShowRecorded':
      return { path: ['/orders', notification.orderId ?? ''], label: $localize`:@@notifications.link.order:See the order` };
  }
}
