import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { MarkNotificationsReadRequest, NotificationsPage } from '../models/api.models';

/** The signed-in student's notifications (D70, R39; D42: the student is the cookie's). */
@Injectable({ providedIn: 'root' })
export class NotificationsApiService {
  private readonly http = inject(HttpClient);

  /** One page, newest first, with the unread count (route 56). */
  getMine(page = 1): Observable<NotificationsPage> {
    return this.http.get<NotificationsPage>('/api/v1/me/notifications', { params: { page } });
  }

  /** Marks some, or all, read (route 57); an id not the student's is passed over. */
  markRead(request: MarkNotificationsReadRequest): Observable<void> {
    return this.http.post<void>('/api/v1/me/notifications/read', request);
  }
}
