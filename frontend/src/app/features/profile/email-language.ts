import { Profile } from '../../core/models/api.models';
import { LANGUAGES } from '../../core/state/language.store';

/**
 * Which language the student's emails come in (D68, R36), as one sentence for Me, or '' before the profile is read. The
 * stored language wins; with none, the API uses the language of the page that asks for the email. Each language keeps
 * its own name (*Română*), as on the switch.
 */
export function emailLanguageText(profile: Profile | null): string {
  if (!profile) return '';
  const language = LANGUAGES.find(option => option.code === profile.language);
  return language
    ? $localize`:@@profile.emailsIn:Your emails come in ${language.name}:language:.`
    : $localize`:@@profile.emailsFollowPage:Your emails come in the language of the page you are on. Choose one above to keep it.`;
}
