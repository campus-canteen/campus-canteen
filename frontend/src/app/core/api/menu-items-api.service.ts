import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { MenuItemsResponse, Product } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class MenuItemsApiService {
  private readonly http = inject(HttpClient);

  getProducts(category?: string): Observable<MenuItemsResponse> {
    let params = new HttpParams().set('isActive', true);
    if (category) params = params.set('category', category);
    return this.http.get<MenuItemsResponse>('/api/v1/menu-items', { params });
  }

  getById(id: string): Observable<Product> {
    return this.http.get<Product>(`/api/v1/menu-items/${id}`);
  }

  create(request: { name: string; category: string; price: number }): Observable<Product> {
    return this.http.post<Product>('/api/v1/menu-items', request);
  }
}
