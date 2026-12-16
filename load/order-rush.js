// The order rush under HTTP load (ADR-072, README §9.3, §11, §17).
//
// Proves over real HTTP (Kestrel, cookie auth against SQLite on every request, JSON binding and error mapping)
// what the in-process load tests prove:
//   - Phase 1 (order_rush):   160 students (Wallet and AtCounter mixed) race simultaneously for 50 portions (R4).
//   - Phase 2 (double_spend):  40 students, each funded for exactly one portion, send two Wallet orders at once
//                              across two menu days (so R11 does not mask R33) and verify balance === 0 (R33).
//
// Re-runnable on the same running Development API: every dish name and student email carries this run's id,
// and each run picks the next two free future working days from the API.
import { check, sleep } from 'k6';
import exec from 'k6/execution';
import http from 'k6/http';
import { Counter, Rate } from 'k6/metrics';

const BASE_URL = (__ENV.BASE_URL || 'http://localhost:5080').replace(/\/$/, '');
const DEV_ACCOUNTS_PATH = __ENV.DEV_ACCOUNTS || '../.dev-accounts.json';
const SUMMARY_MD_PATH = __ENV.K6_SUMMARY_MD || '';

const RUSH_PORTIONS = 50;
const PHASE1_STUDENTS = 160;
const PHASE2_STUDENTS = 40;
const ABUNDANT_PORTIONS = PHASE2_STUDENTS * 2 + 20;
const SLOT_CAPACITY = PHASE1_STUDENTS + PHASE2_STUDENTS + 50;
const PICKUP_START = '12:00:00';
const PICKUP_END = '12:15:00';
const RUSH_PRICE = 15;
const WALLET_DISH_PRICE = 12.5;
const STUDENT_PASSWORD = 'LoadTest123!';
const SIGN_IN_WINDOW_MS = 10000;

const devAccounts = JSON.parse(open(DEV_ACCOUNTS_PATH));

const acceptedRushOrders = new Counter('accepted_rush_orders');
const refusedRushSoldOut = new Counter('refused_rush_sold_out');
const refusedRushConflict = new Counter('refused_rush_conflict');
const phase2AcceptedOrders = new Counter('phase2_accepted_orders');
const phase2InsufficientFunds = new Counter('phase2_insufficient_funds');
const phase2Conflicts = new Counter('phase2_conflicts');
const serverErrors = new Counter('server_errors');
const walletViolations = new Rate('wallet_violations');
const teardownPortionsLeftZero = new Rate('teardown_portions_left_zero');

const phase1Expected = http.expectedStatuses(201, 409);
const phase2Expected = http.expectedStatuses(201, 409, 422);

export const options = {
  setupTimeout: '5m',
  teardownTimeout: '1m',
  scenarios: {
    order_rush: {
      executor: 'per-vu-iterations',
      vus: PHASE1_STUDENTS,
      iterations: 1,
      maxDuration: '2m',
      exec: 'orderRush',
    },
    double_spend: {
      executor: 'per-vu-iterations',
      vus: PHASE2_STUDENTS,
      iterations: 1,
      startTime: '25s',
      maxDuration: '2m',
      exec: 'doubleSpend',
    },
  },
  thresholds: {
    accepted_rush_orders: ['count==50'],
    teardown_portions_left_zero: ['rate==1'],
    phase2_accepted_orders: ['count>=35'],
    wallet_violations: ['rate==0'],
    server_errors: ['count==0'],
    checks: ['rate==1'],
    'http_req_duration{name:place-order}': ['p(95)<5000'],
  },
};

function findSeedAccount(role) {
  const seed = devAccounts && devAccounts.Accounts && devAccounts.Accounts.Seed;
  if (!Array.isArray(seed)) {
    throw new Error(`Invalid ${DEV_ACCOUNTS_PATH}: expected Accounts.Seed array.`);
  }
  const account = seed.find((entry) => entry.Role === role);
  if (!account) {
    throw new Error(`${DEV_ACCOUNTS_PATH} has no ${role} account.`);
  }
  return { email: account.Email, password: account.Password };
}

const MANAGER = findSeedAccount('Manager');
const COUNTER = findSeedAccount('CounterStaff');

function jsonParams(extra) {
  return Object.assign(
    { headers: { 'Content-Type': 'application/json' } },
    extra || {},
  );
}

function mustStatus(res, expected, label) {
  if (res.status !== expected) {
    throw new Error(`${label}: expected ${expected}, got ${res.status} (${res.body})`);
  }
  return res;
}

function parseJson(res) {
  try {
    return res.json();
  } catch (_) {
    return null;
  }
}

function addDays(isoDate, days) {
  const parts = isoDate.split('-').map(Number);
  const dt = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2] + days));
  const y = dt.getUTCFullYear();
  const m = String(dt.getUTCMonth() + 1).padStart(2, '0');
  const d = String(dt.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

function isWeekend(isoDate) {
  const parts = isoDate.split('-').map(Number);
  const dow = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2])).getUTCDay();
  return dow === 0 || dow === 6;
}

function signIn(email, password, jar, stageTag) {
  const res = http.post(
    `${BASE_URL}/api/v1/auth/sign-in`,
    JSON.stringify({ email, password }),
    jsonParams({ jar, tags: { stage: stageTag } }),
  );
  return res;
}

function findFreeWorkingDays(managerJar, count) {
  const settingsRes = mustStatus(
    http.get(`${BASE_URL}/api/v1/canteen/settings`, { jar: managerJar, tags: { stage: 'setup' } }),
    200,
    'GET /api/v1/canteen/settings',
  );
  const today = settingsRes.json('today');
  const from = addDays(today, 1);
  const to = addDays(today, 365);

  const menusRes = mustStatus(
    http.get(`${BASE_URL}/api/v1/daily-menus?from=${from}&to=${to}`, {
      jar: managerJar,
      tags: { stage: 'setup' },
    }),
    200,
    'GET /api/v1/daily-menus',
  );
  const taken = new Set((menusRes.json('items') || []).map((menu) => menu.date));

  const free = [];
  for (let offset = 1; offset <= 365 && free.length < count; offset++) {
    const candidate = addDays(today, offset);
    if (!isWeekend(candidate) && !taken.has(candidate)) {
      free.push(candidate);
    }
  }
  if (free.length < count) {
    throw new Error(`Could not find ${count} free future working days within 365 days of ${today}.`);
  }
  return free;
}

function createDish(managerJar, name, category, price) {
  const res = mustStatus(
    http.post(
      `${BASE_URL}/api/v1/menu-items`,
      JSON.stringify({ name, category, price }),
      jsonParams({ jar: managerJar, tags: { stage: 'setup' } }),
    ),
    201,
    `create dish ${name}`,
  );
  return res.json();
}

function publishMenu(managerJar, date, entries) {
  mustStatus(
    http.post(
      `${BASE_URL}/api/v1/daily-menus`,
      JSON.stringify({
        date,
        entries,
        slots: [{ start: PICKUP_START, end: PICKUP_END, capacity: SLOT_CAPACITY }],
      }),
      jsonParams({ jar: managerJar, tags: { stage: 'setup' } }),
    ),
    201,
    `publish menu for ${date}`,
  );
}

function registerStudent(anonJar, email, name) {
  mustStatus(
    http.post(
      `${BASE_URL}/api/v1/accounts/register/code`,
      JSON.stringify({ email, name, password: STUDENT_PASSWORD }),
      jsonParams({ jar: anonJar, tags: { stage: 'setup' } }),
    ),
    202,
    `register/code ${email}`,
  );

  const mailRes = mustStatus(
    http.get(`${BASE_URL}/api/v1/dev/mail/latest-code?to=${encodeURIComponent(email)}`, {
      jar: anonJar,
      tags: { stage: 'setup' },
    }),
    200,
    `dev/mail/latest-code ${email}`,
  );
  const code = mailRes.json('code');

  mustStatus(
    http.post(
      `${BASE_URL}/api/v1/accounts/register/verify`,
      JSON.stringify({ email, code }),
      jsonParams({ jar: anonJar, tags: { stage: 'setup' } }),
    ),
    201,
    `register/verify ${email}`,
  );
}

function topUpWallet(counterJar, email, amount) {
  mustStatus(
    http.post(
      `${BASE_URL}/api/v1/wallets/top-ups`,
      JSON.stringify({ email, amount }),
      jsonParams({ jar: counterJar, tags: { stage: 'setup' } }),
    ),
    201,
    `top-up ${email}`,
  );
}

export function setup() {
  const runId = `${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 6)}`;
  const managerJar = http.cookieJar();
  const counterJar = http.cookieJar();
  const anonJar = http.cookieJar();

  mustStatus(signIn(MANAGER.email, MANAGER.password, managerJar, 'setup'), 200, 'manager sign-in');

  const [day1, day2] = findFreeWorkingDays(managerJar, 2);

  const rushDish = createDish(managerJar, `Rush Soup ${runId} (SYNTHETIC)`, 'Soup', RUSH_PRICE);
  const walletDish = createDish(managerJar, `Wallet Stew ${runId} (SYNTHETIC)`, 'Main', WALLET_DISH_PRICE);

  publishMenu(managerJar, day1, [
    { menuItemId: rushDish.id, portionsTotal: RUSH_PORTIONS },
    { menuItemId: walletDish.id, portionsTotal: ABUNDANT_PORTIONS },
  ]);
  publishMenu(managerJar, day2, [
    { menuItemId: walletDish.id, portionsTotal: ABUNDANT_PORTIONS },
  ]);

  mustStatus(signIn(COUNTER.email, COUNTER.password, counterJar, 'setup'), 200, 'counter sign-in');

  const studentsA = [];
  for (let i = 0; i < PHASE1_STUDENTS; i++) {
    const email = `rush-a-${runId}-${i}@info.uaic.ro`;
    const payment = i % 2 === 0 ? 'Wallet' : 'AtCounter';
    registerStudent(anonJar, email, `Rush A ${i} (SYNTHETIC)`);
    if (payment === 'Wallet') {
      topUpWallet(counterJar, email, RUSH_PRICE);
    }
    studentsA.push({ email, payment });
  }

  const studentsB = [];
  for (let i = 0; i < PHASE2_STUDENTS; i++) {
    const email = `rush-b-${runId}-${i}@info.uaic.ro`;
    registerStudent(anonJar, email, `Rush B ${i} (SYNTHETIC)`);
    topUpWallet(counterJar, email, WALLET_DISH_PRICE);
    studentsB.push({ email });
  }

  return {
    runId,
    day1,
    day2,
    rushDishId: rushDish.id,
    walletDishId: walletDish.id,
    studentsA,
    studentsB,
    rushAtMs: Date.now() + SIGN_IN_WINDOW_MS,
  };
}

export function orderRush(data) {
  const index = exec.scenario.iterationInTest;
  const student = data.studentsA[index];

  const signInRes = http.post(
    `${BASE_URL}/api/v1/auth/sign-in`,
    JSON.stringify({ email: student.email, password: STUDENT_PASSWORD }),
    jsonParams({ tags: { stage: 'phase1-auth' } }),
  );
  if (signInRes.status >= 500 || signInRes.status === 0) {
    serverErrors.add(1);
  }
  check(signInRes, {
    'phase1 sign-in is 200': (r) => r.status === 200,
  });

  const waitSec = (data.rushAtMs - Date.now()) / 1000;
  if (waitSec > 0) {
    sleep(waitSec);
  }

  const orderRes = http.post(
    `${BASE_URL}/api/v1/orders`,
    JSON.stringify({
      menuDate: data.day1,
      pickupStart: PICKUP_START,
      lines: [{ menuItemId: data.rushDishId, quantity: 1 }],
      payment: student.payment,
    }),
    jsonParams({
      tags: { name: 'place-order', phase: 'rush', payment: student.payment },
      responseCallback: phase1Expected,
    }),
  );

  if (orderRes.status >= 500 || orderRes.status === 0) {
    serverErrors.add(1);
  }

  const body = parseJson(orderRes);
  if (orderRes.status === 201) {
    acceptedRushOrders.add(1);
  } else if (orderRes.status === 409 && body && body.code === 'DailyMenu.SoldOut') {
    refusedRushSoldOut.add(1);
  } else if (orderRes.status === 409 && body && body.code === 'Concurrency.Conflict') {
    refusedRushConflict.add(1);
  }

  check(orderRes, {
    'phase1 order is 201 or expected 409': (r) =>
      r.status === 201 ||
      (r.status === 409 &&
        body !== null &&
        (body.code === 'DailyMenu.SoldOut' || body.code === 'Concurrency.Conflict')),
  });
}

export function doubleSpend(data) {
  const index = exec.scenario.iterationInTest;
  const student = data.studentsB[index];

  const signInRes = http.post(
    `${BASE_URL}/api/v1/auth/sign-in`,
    JSON.stringify({ email: student.email, password: STUDENT_PASSWORD }),
    jsonParams({ tags: { stage: 'phase2-auth' } }),
  );
  if (signInRes.status >= 500 || signInRes.status === 0) {
    serverErrors.add(1);
  }
  check(signInRes, {
    'phase2 sign-in is 200': (r) => r.status === 200,
  });

  // Stagger students slightly so they do not all contend on the shared dish row at once;
  // each student's own two Wallet orders still fire simultaneously via http.batch to race on Wallet.Version (R33).
  if (index > 0) {
    sleep(index * 0.15);
  }

  const makeOrderReq = (menuDate) => [
    'POST',
    `${BASE_URL}/api/v1/orders`,
    JSON.stringify({
      menuDate,
      pickupStart: PICKUP_START,
      lines: [{ menuItemId: data.walletDishId, quantity: 1 }],
      payment: 'Wallet',
    }),
    jsonParams({
      tags: { name: 'place-order', phase: 'double-spend', payment: 'Wallet' },
      responseCallback: phase2Expected,
    }),
  ];

  const responses = http.batch([makeOrderReq(data.day1), makeOrderReq(data.day2)]);

  let accepted = 0;
  let allExpected = true;
  for (const res of responses) {
    if (res.status >= 500 || res.status === 0) {
      serverErrors.add(1);
    }
    const body = parseJson(res);
    if (res.status === 201) {
      accepted += 1;
      phase2AcceptedOrders.add(1);
    } else if (res.status === 422 && body && body.code === 'Wallet.InsufficientFunds') {
      phase2InsufficientFunds.add(1);
    } else if (res.status === 409 && body && body.code === 'Concurrency.Conflict') {
      phase2Conflicts.add(1);
    } else {
      allExpected = false;
    }
  }

  check(responses, {
    'phase2 responses are 201 or expected refusal': () => allExpected,
    'phase2 accepted at most one order': () => accepted <= 1,
  });

  const walletRes = http.get(`${BASE_URL}/api/v1/me/wallet`, {
    tags: { stage: 'phase2-wallet' },
  });
  if (walletRes.status >= 500 || walletRes.status === 0) {
    serverErrors.add(1);
  }
  const walletBody = parseJson(walletRes);
  const balance = walletBody ? walletBody.balance : -1;
  const expectedBalance = accepted === 1 ? 0 : WALLET_DISH_PRICE;

  check(walletRes, {
    'phase2 wallet read is 200': (r) => r.status === 200,
    'phase2 wallet balance never negative': () => typeof balance === 'number' && balance >= 0,
    'phase2 wallet balance matches accepted orders': () => balance === expectedBalance,
  });

  const violated = accepted > 1 || typeof balance !== 'number' || balance < 0 || balance !== expectedBalance;
  walletViolations.add(violated);
}

export function teardown(data) {
  const managerJar = http.cookieJar();
  const signInRes = signIn(MANAGER.email, MANAGER.password, managerJar, 'teardown');
  if (signInRes.status >= 500 || signInRes.status === 0) {
    serverErrors.add(1);
  }
  check(signInRes, {
    'teardown manager sign-in is 200': (r) => r.status === 200,
  });

  const menuRes = http.get(`${BASE_URL}/api/v1/daily-menus/by-date/${data.day1}`, {
    jar: managerJar,
    tags: { stage: 'teardown' },
  });
  if (menuRes.status >= 500 || menuRes.status === 0) {
    serverErrors.add(1);
  }
  const menuBody = parseJson(menuRes);
  const entry =
    menuBody && Array.isArray(menuBody.entries)
      ? menuBody.entries.find((item) => item.menuItemId === data.rushDishId)
      : null;
  const portionsLeft = entry ? entry.portionsLeft : -1;

  teardownPortionsLeftZero.add(portionsLeft === 0);

  check(menuRes, {
    'teardown menu read is 200': (r) => r.status === 200,
    'teardown rush dish has portionsLeft === 0': () => portionsLeft === 0,
  });
}

function metricCount(data, name) {
  const m = data.metrics[name];
  return m && m.values && typeof m.values.count === 'number' ? m.values.count : 0;
}

function metricRate(data, name) {
  const m = data.metrics[name];
  return m && m.values && typeof m.values.rate === 'number' ? m.values.rate : 0;
}

function formatMs(value) {
  return typeof value === 'number' ? `${value.toFixed(1)} ms` : 'n/a';
}

export function handleSummary(data) {
  const orderDuration = data.metrics['http_req_duration{name:place-order}'];
  const dur = orderDuration && orderDuration.values ? orderDuration.values : {};
  const accepted = metricCount(data, 'accepted_rush_orders');
  const soldOut = metricCount(data, 'refused_rush_sold_out');
  const conflicts = metricCount(data, 'refused_rush_conflict');
  const p2Accepted = metricCount(data, 'phase2_accepted_orders');
  const p2Insufficient = metricCount(data, 'phase2_insufficient_funds');
  const p2Conflict = metricCount(data, 'phase2_conflicts');
  const errs5xx = metricCount(data, 'server_errors');
  const violations = metricRate(data, 'wallet_violations');
  const portionsZero = metricRate(data, 'teardown_portions_left_zero');
  const checksRate = metricRate(data, 'checks');
  const totalReqs = metricCount(data, 'http_reqs');

  const thresholdLines = [];
  for (const [metricName, metric] of Object.entries(data.metrics)) {
    if (!metric.thresholds) continue;
    for (const [expr, result] of Object.entries(metric.thresholds)) {
      thresholdLines.push(`${result.ok ? 'PASS' : 'FAIL'}  ${metricName}: ${expr}`);
    }
  }

  const textSummary = [
    '',
    '=== Order Rush HTTP Load Test (ADR-072) ===',
    `Phase 1 (R4, ${PHASE1_STUDENTS} students -> ${RUSH_PORTIONS} portions): ${accepted} x 201, ${soldOut} x DailyMenu.SoldOut, ${conflicts} x Concurrency.Conflict; teardown portionsLeft==0: ${portionsZero === 1 ? 'YES' : 'NO'}`,
    `Phase 2 (R33, ${PHASE2_STUDENTS} students x 2 Wallet orders): ${p2Accepted} x 201, ${p2Insufficient} x Wallet.InsufficientFunds, ${p2Conflict} x Concurrency.Conflict; wallet violations: ${(violations * 100).toFixed(2)}%`,
    `Order latency (place-order): avg=${formatMs(dur.avg)}, med=${formatMs(dur.med)}, p(90)=${formatMs(dur['p(90)'])}, p(95)=${formatMs(dur['p(95)'])}, max=${formatMs(dur.max)}`,
    `Checks: ${(checksRate * 100).toFixed(2)}% | 5xx/network errors: ${errs5xx} | Total HTTP requests: ${totalReqs}`,
    'Thresholds:',
    ...thresholdLines.map((line) => `  ${line}`),
    '',
  ].join('\n');

  const mdSummary = [
    '## Order Rush HTTP Load Test (k6, ADR-072)',
    '',
    '| Metric | Value |',
    '| --- | --- |',
    `| Phase 1 accepted (201, R4) | ${accepted} / ${RUSH_PORTIONS} (teardown \`portionsLeft == 0\`: ${portionsZero === 1 ? 'yes' : 'no'}) |`,
    `| Phase 1 refusals (409) | ${soldOut} × \`DailyMenu.SoldOut\`, ${conflicts} × \`Concurrency.Conflict\` |`,
    `| Phase 2 accepted (201, R33) | ${p2Accepted} / ${PHASE2_STUDENTS} |`,
    `| Phase 2 refusals (422/409) | ${p2Insufficient} × \`Wallet.InsufficientFunds\`, ${p2Conflict} × \`Concurrency.Conflict\` |`,
    `| Wallet violations (rate) | ${(violations * 100).toFixed(2)} % |`,
    `| \`place-order\` latency (avg / med / p95 / max) | ${formatMs(dur.avg)} / ${formatMs(dur.med)} / ${formatMs(dur['p(95)'])} / ${formatMs(dur.max)} |`,
    `| Checks passed | ${(checksRate * 100).toFixed(2)} % |`,
    `| 5xx / network errors | ${errs5xx} |`,
    `| Total HTTP requests | ${totalReqs} |`,
    '',
  ].join('\n');

  const out = { stdout: textSummary };
  if (SUMMARY_MD_PATH) {
    out[SUMMARY_MD_PATH] = mdSummary;
  }
  return out;
}
