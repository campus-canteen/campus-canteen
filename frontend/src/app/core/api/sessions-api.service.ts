import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Guid, SignInSessions } from '../models/api.models';

/** The signed-in account's sessions (R44, D78): every role. */
@Injectable({ providedIn: 'root' })
export class SessionsApiService {
  private readonly http = inject(HttpClient);

  /** The open sessions, this one first (route 64). */
  getMine(): Observable<SignInSessions> {
    return this.http.get<SignInSessions>('/api/v1/me/sessions');
  }

  /** Ends one session (route 65): its device is signed out at its next request. */
  end(id: Guid): Observable<void> {
    return this.http.delete<void>(`/api/v1/me/sessions/${id}`);
  }

  /** *Sign out everywhere* (route 66): every session ends, this one too. */
  signOutEverywhere(): Observable<void> {
    return this.http.delete<void>('/api/v1/me/sessions');
  }
}
