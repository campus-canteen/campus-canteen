import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  DayOrdersResponse, DishRatingRequest, Guid, IsoDate, PlaceOrderRequest, PlaceOrderResponse, StudentOrdersResponse, UpdateOrderRequest,
  UpdateOrderResponse
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);

  placeOrder(request: PlaceOrderRequest): Observable<PlaceOrderResponse> {
    return this.http.post<PlaceOrderResponse>('/api/v1/orders', request);
  }

  /** The student changes their own placed order before the cutoff (R20): the full new lines and the window. */
  updateOrder(orderId: Guid, request: UpdateOrderRequest): Observable<UpdateOrderResponse> {
    return this.http.put<UpdateOrderResponse>(`/api/v1/orders/${orderId}`, request);
  }

  /** The signed-in student's orders (D42): the API reads the student from the sign-in cookie. */
  getMyOrders(page = 1): Observable<StudentOrdersResponse> {
    return this.http.get<StudentOrdersResponse>('/api/v1/me/orders', {
      params: { page }
    });
  }

  /** The student rates dishes of their own picked-up order, thumbs up or down (route 42, R31); a dish rated again is replaced. */
  rateDishes(orderId: Guid, ratings: DishRatingRequest[]): Observable<void> {
    return this.http.put<void>(`/api/v1/orders/${orderId}/ratings`, { ratings });
  }

  cancelOrder(orderId: string): Observable<void> {
    return this.http.post<void>(`/api/v1/orders/${orderId}/cancel`, null);
  }

  /** The day's orders for counter staff (UC-19): every status but cancelled. */
  getDay(date: IsoDate): Observable<DayOrdersResponse> {
    return this.http.get<DayOrdersResponse>('/api/v1/orders', { params: { date } });
  }

  /** Counter staff: the order is handed out (UC-06, R7). */
  markPickedUp(orderId: string): Observable<void> {
    return this.http.post<void>(`/api/v1/orders/${orderId}/pickup`, null);
  }

  /** Counter staff: nobody came for the order; the API allows it once its window has ended (UC-07, R6). */
  markNoShow(orderId: string): Observable<void> {
    return this.http.post<void>(`/api/v1/orders/${orderId}/no-show`, null);
  }

  /** Counter staff: undoes a pickup or no-show mark on the order's menu date (UC-29, R27). */
  undoMark(orderId: string): Observable<void> {
    return this.http.post<void>(`/api/v1/orders/${orderId}/undo-mark`, null);
  }
}
