export type Guid = string;
export type IsoDate = string;
export type IsoTime = string;
export type OrderStatus = 'Placed' | 'Cancelled' | 'PickedUp' | 'NoShow';

export interface Product {
  id: Guid;
  name: string;
  category: string;
  price: number;
  isActive: boolean;
}

export interface MenuItemsResponse { items: Product[]; }
export interface MenuEntry {
  id: Guid;
  menuItemId: Guid;
  portionsTotal: number;
  portionsLeft: number;
}
export interface PickupSlot {
  id: Guid;
  start: IsoTime;
  end: IsoTime;
  capacity: number;
  booked: number;
}
export interface DailyMenu {
  id: Guid;
  date: IsoDate;
  entries: MenuEntry[];
  slots: PickupSlot[];
}
export interface CartItem { product: Product; quantity: number; }
export interface PlaceOrderRequest {
  studentId: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
}
export interface PlaceOrderResponse {
  id: Guid;
  studentId: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
}
export interface StudentOrder {
  id: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  pickupEnd: IsoTime;
  status: OrderStatus;
  placedAtUtc: string;
  lines: { menuItemId: Guid; name: string | null; quantity: number }[];
}
export interface StudentOrdersResponse {
  items: StudentOrder[];
  page: number;
  pageSize: number;
  totalCount: number;
}
