// API calls an end-to-end test uses to arrange data (frontend-testing skill). They go through the dev server's /api
// proxy, like the UI's own requests. Every name carries the run id and every date is asked from the API, so the tests
// can run any number of times on one database.
//
// Every route but the canteen settings needs a signed-in account (D42). A request context keeps the sign-in cookie like
// a browser: the test's `request` signs in as the manager to arrange dishes and menus. The page signs in through the
// sign-in and register pages (support/auth.ts), never through this file.
import { APIRequestContext, expect } from '@playwright/test';
import { addDays } from '../../src/app/core/time/canteen-time';
import { CanteenSettings, DailyMenu, Product } from '../../src/app/core/models/api.models';
import { readStaff } from './dev-accounts';

export const runId = Date.now().toString(36);

/**
 * The SYNTHETIC staff seeded in Development, with this machine's generated passwords and TOTP secret (D69, F8): the e2e
 * API runs in Development and reads the same `.dev-accounts.json` (support/dev-accounts.ts).
 */
export const staff = readStaff();

async function signIn(request: APIRequestContext, email: string, password: string): Promise<void> {
  const response = await request.post('/api/v1/auth/sign-in', { data: { email, password } });
  expect(response.status(), `sign in as ${email}`).toBe(200);
}

export async function signInAsManager(request: APIRequestContext): Promise<void> {
  await signIn(request, staff.manager.email, staff.manager.password);
}

export async function signInAsCounter(request: APIRequestContext): Promise<void> {
  await signIn(request, staff.counter.email, staff.counter.password);
}

/**
 * Cash into a student's wallet at the counter (route 44, D66), for a flow that only needs the money there. The request
 * context holds one cookie, so the counter signs in for the top-up and the manager is signed in again after it: what the
 * test arranges next, and its `afterEach`, find the manager as before.
 */
export async function topUpWallet(request: APIRequestContext, email: string, amount: number): Promise<void> {
  await signInAsCounter(request);
  const response = await request.post('/api/v1/wallets/top-ups', { data: { email, amount } });
  expect(response.status(), `top up the wallet of ${email}`).toBe(201);
  await signInAsManager(request);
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

export async function createDish(
  request: APIRequestContext, name: string, category = 'Soup', price = 12.5, details: { description?: string; allergens?: string[] } = {}
): Promise<Product> {
  const response = await request.post('/api/v1/menu-items', { data: { name, category, price, ...details } });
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

/** Deletes the menu of `date` (a menu without orders, on a later day), so a run gives back the day it took. */
export async function deleteMenu(request: APIRequestContext, date: string): Promise<void> {
  const menu = await request.get(`/api/v1/daily-menus/by-date/${date}`);
  expect(menu.status(), `the menu of ${date}`).toBe(200);
  const response = await request.delete(`/api/v1/daily-menus/${(await menu.json()).id}`);
  expect(response.status(), `delete the menu of ${date}`).toBe(204);
}
