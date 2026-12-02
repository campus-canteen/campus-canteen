import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CreateMenuItemRequest, MenuItemsResponse, Product, UpdateMenuItemRequest } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class MenuItemsApiService {
  private readonly http = inject(HttpClient);

  /** The active dishes: what can go on a new menu. */
  getProducts(category?: string): Observable<MenuItemsResponse> {
    let params = new HttpParams().set('isActive', true);
    if (category) params = params.set('category', category);
    return this.http.get<MenuItemsResponse>('/api/v1/menu-items', { params });
  }

  /** Every dish, active or not: the manager's dish list. */
  getAll(): Observable<MenuItemsResponse> {
    return this.http.get<MenuItemsResponse>('/api/v1/menu-items');
  }

  getById(id: string): Observable<Product> {
    return this.http.get<Product>(`/api/v1/menu-items/${id}`);
  }

  create(request: CreateMenuItemRequest): Observable<Product> {
    return this.http.post<Product>('/api/v1/menu-items', request);
  }

  /** Renames, recategorises, reprices or redescribes a dish; `isActive` false deactivates, true reactivates, omitted keeps it. */
  update(id: string, request: UpdateMenuItemRequest): Observable<Product> {
    return this.http.put<Product>(`/api/v1/menu-items/${id}`, request);
  }

  /** Refused with `MenuItem.InUse` once the dish is on a menu (R13): deactivate it instead. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/v1/menu-items/${id}`);
  }
}
