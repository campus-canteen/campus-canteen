import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CartResponse, IsoDate, SaveCartRequest } from '../models/api.models';

/** The signed-in student's cart of one menu day (D60, R28); the API takes the student from the sign-in (D42). */
@Injectable({ providedIn: 'root' })
export class CartsApiService {
  private readonly http = inject(HttpClient);

  /** Route 35: the day's cart as saved; an empty one when there is none or the day has closed. */
  getCart(date: IsoDate): Observable<CartResponse> {
    return this.http.get<CartResponse>('/api/v1/cart', { params: { date } });
  }

  /** Route 36: saves the whole cart of its day (204); no lines and no window deletes it. */
  saveCart(request: SaveCartRequest): Observable<void> {
    return this.http.put<void>('/api/v1/cart', request);
  }
}
