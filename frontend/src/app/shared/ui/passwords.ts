import { InjectionToken } from '@angular/core';

/**
 * Shared by every form that asks for a new password twice (register, forgot password, change password, the
 * administrator's reset): whether *Confirm password* matches is the form's own check (item 10), made on submit; the API
 * never receives the second field, so it is not a business rule.
 */
export const PASSWORDS_DIFFER = $localize`:@@register.passwordsDiffer:The passwords do not match.`;

/** The browser's `PasswordCredential` (Chromium only; not in TypeScript's DOM types). */
type PasswordCredentialConstructor = new (data: { id: string; password: string }) => Credential;

/**
 * Tells the browser's password manager that this account's password is now `password`, after the API accepted it
 * (a reset or a change of one's own password). Chrome and Edge then offer *Update password?* at once, instead of
 * guessing whether the form succeeded, so a saved entry does not keep filling the old password. A browser without
 * `PasswordCredential` (Firefox, Safari) keeps its own prompts; a refusal is ignored. Never for another account's
 * password (the administrator's reset of a staff password). A token, so specs replace it (jsdom has none of it).
 */
export const REMEMBER_PASSWORD = new InjectionToken<(email: string, password: string) => void>('REMEMBER_PASSWORD', {
  providedIn: 'root',
  factory: () => (email, password) => {
    const credential = (globalThis as { PasswordCredential?: PasswordCredentialConstructor }).PasswordCredential;
    if (!credential || !navigator.credentials || !email) return;
    navigator.credentials.store(new credential({ id: email, password })).catch(() => undefined);
  }
});
