/**
 * Shared by every form that asks for a new password twice (register, forgot password, change password, the
 * administrator's reset): whether *Confirm password* matches is the form's own check (item 10), made on submit; the API
 * never receives the second field, so it is not a business rule.
 */
export const PASSWORDS_DIFFER = $localize`:@@register.passwordsDiffer:The passwords do not match.`;
