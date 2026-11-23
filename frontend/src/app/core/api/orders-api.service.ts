import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  PlaceOrderRequest, PlaceOrderResponse, StudentOrdersResponse
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);

  placeOrder(request: PlaceOrderRequest): Observable<PlaceOrderResponse> {
    return this.http.post<PlaceOrderResponse>('/api/v1/orders', request);
  }

  /** The signed-in student's orders (D42): the API reads the student from the sign-in cookie. */
  getMyOrders(page = 1): Observable<StudentOrdersResponse> {
    return this.http.get<StudentOrdersResponse>('/api/v1/me/orders', {
      params: { page }
    });
  }

  cancelOrder(orderId: string): Observable<void> {
    return this.http.post<void>(`/api/v1/orders/${orderId}/cancel`, null);
  }
}
