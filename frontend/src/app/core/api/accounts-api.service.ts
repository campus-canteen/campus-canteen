import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, from, map, switchMap, throwError } from 'rxjs';
import {
  Account, ChangePasswordRequest, CreateStaffAccountRequest, DeleteAccountRequest, Guid, Profile, RegistrationCodeSent, ResetPasswordRequest,
  ResetStaffPasswordRequest, SendPasswordResetCodeRequest, SendRegistrationCodeRequest, StaffAccount, StudentAccount, StudentAccountsPage,
  UpdateProfileRequest, UpdateStaffAccountRequest, VerifyRegistrationRequest
} from '../models/api.models';
import { attachmentName } from '../export/csv';
import { withProblemFromBlob } from './api-error';
import { DownloadedFile } from './forecast-api.service';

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

  /** The signed-in account's own profile (route 49, D68). */
  getProfile(): Observable<Profile> {
    return this.http.get<Profile>('/api/v1/me/profile');
  }

  /** Changes the own profile (route 50, R36): a field left out keeps its value. */
  updateProfile(request: UpdateProfileRequest): Observable<Profile> {
    return this.http.put<Profile>('/api/v1/me/profile', request);
  }

  /**
   * Everything stored about the signed-in student as the API's JSON file (route 51, D68), fetched as a blob so a refusal
   * shows on the page (EX2); the name is the API's, from `Content-Disposition`.
   */
  getMyData(): Observable<DownloadedFile> {
    return this.http.get('/api/v1/me/data', { observe: 'response', responseType: 'blob' }).pipe(
      map(response => ({
        fileName: attachmentName(response.headers.get('Content-Disposition')) ?? 'campuscanteen-my-data.json',
        blob: response.body ?? new Blob([], { type: 'application/json' })
      })),
      catchError((error: unknown) => from(withProblemFromBlob(error)).pipe(switchMap(problem => throwError(() => problem))))
    );
  }

  /** Deletes the signed-in student's account with its current password (route 52, R37); the API clears the cookie. */
  deleteMyAccount(request: DeleteAccountRequest): Observable<void> {
    return this.http.delete<void>('/api/v1/me', { body: request });
  }

  /** The administrator's students, one page at a time, matching `search` in the name or email (route 53, R18). */
  getStudents(search: string, page: number): Observable<StudentAccountsPage> {
    let params = new HttpParams().set('page', page);
    if (search) params = params.set('search', search);
    return this.http.get<StudentAccountsPage>('/api/v1/accounts/students', { params });
  }

  /** Deactivates or reactivates a student (route 54, R18); a deactivated student's sessions end at their next request. */
  updateStudent(id: Guid, isActive: boolean): Observable<StudentAccount> {
    return this.http.put<StudentAccount>(`/api/v1/accounts/students/${id}`, { isActive });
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
