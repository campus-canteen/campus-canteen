import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Account, RegisterStudentRequest } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AccountsApiService {
  private readonly http = inject(HttpClient);

  /** A student creates their own account (R15); it does not sign in. */
  register(request: RegisterStudentRequest): Observable<Account> {
    return this.http.post<Account>('/api/v1/accounts/register', request);
  }
}
