// API calls an end-to-end test uses to arrange data (frontend-testing skill). They go through the dev server's /api
// proxy, like the UI's own requests. Every name carries the run id and every date is asked from the API, so the tests
// can run any number of times on one database.
//
// Every route but the canteen settings needs a signed-in account (D42). A request context keeps the sign-in cookie like
// a browser: the test's `request` signs in as the manager to arrange dishes and menus, and `page.request`, which shares
// the browser's cookies, signs the page in (until B3 adds the sign-in pages).
import { APIRequestContext, expect } from '@playwright/test';
import { addDays } from '../../src/app/core/time/canteen-time';
import { CanteenSettings, DailyMenu, Product } from '../../src/app/core/models/api.models';

export const runId = Date.now().toString(36);

/** The SYNTHETIC manager seeded in Development (appsettings.Development.json); the e2e API runs in Development. */
const manager = { email: 'manager@canteen.example', password: 'dev-manager-2026' };

async function signIn(request: APIRequestContext, email: string, password: string): Promise<void> {
  const response = await request.post('/api/v1/auth/sign-in', { data: { email, password } });
  expect(response.status(), `sign in as ${email}`).toBe(200);
}

export async function signInAsManager(request: APIRequestContext): Promise<void> {
  await signIn(request, manager.email, manager.password);
}

/** Registers a new student (a new email every call) and signs `request` in as it. */
export async function signInAsNewStudent(request: APIRequestContext): Promise<void> {
  const email = `e2e.${runId}.${Math.random().toString(36).slice(2, 8)}@student.example`;
  const password = 'e2e-student-2026';
  const response = await request.post('/api/v1/accounts/register', { data: { email, name: 'E2E Student (SYNTHETIC)', password } });
  expect(response.status(), `register ${email}`).toBe(201);
  await signIn(request, email, password);
}

export async function settings(request: APIRequestContext): Promise<CanteenSettings> {
  const response = await request.get('/api/v1/canteen/settings');
  expect(response.status(), 'GET /api/v1/canteen/settings').toBe(200);
  return response.json();
}

/** The first `count` days from tomorrow to 14 days ahead (what the student page lists) with no menu yet. */
export async function freeMenuDates(request: APIRequestContext, count: number): Promise<string[]> {
  const { today } = await settings(request);
  const response = await request.get('/api/v1/daily-menus', { params: { from: addDays(today, 1), to: addDays(today, 14) } });
  expect(response.status(), 'GET /api/v1/daily-menus').toBe(200);
  const taken = new Set(((await response.json()).items as DailyMenu[]).map(menu => menu.date));
  const free = Array.from({ length: 14 }, (_, i) => addDays(today, i + 1)).filter(date => !taken.has(date)).slice(0, count);
  expect(free.length, 'free menu days in the next 14 (use a fresh database)').toBe(count);
  return free;
}

export async function createDish(request: APIRequestContext, name: string, category = 'Soup', price = 12.5): Promise<Product> {
  const response = await request.post('/api/v1/menu-items', { data: { name, category, price } });
  expect(response.status(), `create dish ${name}`).toBe(201);
  return response.json();
}

/** Publishes a menu with the dishes and pickup windows starting at the given times (15 minutes each). */
export async function publishMenu(
  request: APIRequestContext, date: string, dishIds: string[], options: { portions: number; capacity: number; starts?: string[] }
): Promise<DailyMenu> {
  const starts = options.starts ?? ['12:00', '12:15'];
  const end = (start: string) => {
    const [h, m] = start.split(':').map(Number);
    const minutes = h * 60 + m + 15;
    return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}:00`;
  };
  const response = await request.post('/api/v1/daily-menus', {
    data: {
      date,
      entries: dishIds.map(menuItemId => ({ menuItemId, portionsTotal: options.portions })),
      slots: starts.map(start => ({ start: `${start}:00`, end: end(start), capacity: options.capacity }))
    }
  });
  expect(response.status(), `publish the menu of ${date}`).toBe(201);
  return response.json();
}

/** Today's menu: the one already published, or a new one with this dish. */
export async function todaysMenu(request: APIRequestContext, today: string, dishId: string): Promise<DailyMenu> {
  const existing = await request.get(`/api/v1/daily-menus/by-date/${today}`);
  return existing.status() === 200 ? existing.json() : publishMenu(request, today, [dishId], { portions: 5, capacity: 5 });
}
