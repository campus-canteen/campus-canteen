import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  Account, ChangePasswordRequest, CreateStaffAccountRequest, Guid, RegistrationCodeSent, ResetPasswordRequest, ResetStaffPasswordRequest,
  SendPasswordResetCodeRequest, SendRegistrationCodeRequest, StaffAccount, UpdateStaffAccountRequest, VerifyRegistrationRequest
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AccountsApiService {
  private readonly http = inject(HttpClient);

  /** A student's sign-up, step 1 (R23, R24): the API keeps the details and emails a 6-digit code to the address. */
  sendRegistrationCode(request: SendRegistrationCodeRequest): Observable<RegistrationCodeSent> {
    return this.http.post<RegistrationCodeSent>('/api/v1/accounts/register/code', request);
  }

  /** Step 2: the emailed code creates the student's account (R15); it does not sign in. */
  verifyRegistration(request: VerifyRegistrationRequest): Observable<Account> {
    return this.http.post<Account>('/api/v1/accounts/register/verify', request);
  }

  /**
   * A forgotten password, step 1 (R25): the same 202 with no body for every email of the right shape, so the answer
   * never says whether the email has an account; only a student's gets a code.
   */
  sendPasswordResetCode(request: SendPasswordResetCodeRequest): Observable<void> {
    return this.http.post<void>('/api/v1/accounts/password/reset/code', request);
  }

  /** Step 2: the emailed code sets the student's new password and ends its sessions (R25); it does not sign in. */
  resetPassword(request: ResetPasswordRequest): Observable<void> {
    return this.http.post<void>('/api/v1/accounts/password/reset', request);
  }

  /** The signed-in account's own password (R26): other sessions end, this one gets a new cookie and stays. */
  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.http.put<void>('/api/v1/me/password', request);
  }

  /** The administrator's staff accounts, active or not, by name (R18). */
  getStaff(): Observable<StaffAccount[]> {
    return this.http.get<StaffAccount[]>('/api/v1/accounts/staff');
  }

  /** A new manager or counter staff account, active from the start (R18). */
  createStaff(request: CreateStaffAccountRequest): Observable<StaffAccount> {
    return this.http.post<StaffAccount>('/api/v1/accounts/staff', request);
  }

  /** Moves a staff account between the two roles, or deactivates or reactivates it (R18); its open session then ends. */
  updateStaff(id: Guid, request: UpdateStaffAccountRequest): Observable<StaffAccount> {
    return this.http.put<StaffAccount>(`/api/v1/accounts/staff/${id}`, request);
  }

  /** The administrator gives a staff account a new password (R26); that person's sessions end. */
  resetStaffPassword(id: Guid, request: ResetStaffPasswordRequest): Observable<void> {
    return this.http.put<void>(`/api/v1/accounts/staff/${id}/password`, request);
  }
}
