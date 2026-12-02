import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  Account, CreateStaffAccountRequest, Guid, RegistrationCodeSent, SendRegistrationCodeRequest, StaffAccount, UpdateStaffAccountRequest,
  VerifyRegistrationRequest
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
}
