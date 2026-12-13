import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { WalletStore } from './wallet.store';
import { wallet } from '../../../testing/api-fakes';

describe('WalletStore', () => {
  let store: WalletStore;
  let http: HttpTestingController;
  const request = () => http.expectOne(r => r.url === '/api/v1/me/wallet');

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    store = TestBed.inject(WalletStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given a wallet, when loaded, then the balance is the API\'s', () => {
    store.load();
    request().flush(wallet({ balance: 7.5 }));

    expect([store.balance(), store.failed()]).toEqual([7.5, false]);
  });

  it('given a balance, when the next read fails, then it is unknown and said so', () => {
    store.load();
    request().flush(wallet());

    store.load();
    request().flush(null, { status: 500, statusText: 'Server Error' });

    expect([store.balance(), store.failed()]).toEqual([null, true]);
  });

  it('given two reads, when the first answers last, then the balance is the second\'s', () => {
    store.load();
    const first = request();
    store.load();
    const [second] = http.match(r => r.url === '/api/v1/me/wallet');
    second.flush(wallet({ balance: 5 }));

    first.flush(wallet({ balance: 99 }));

    expect(store.balance()).toBe(5);
  });

  for (const status of [200, 401]) {
    it(`given a read on its way, when signing out, then its answer ${status} changes nothing`, () => {
      store.load();
      const waiting = request();

      store.reset();
      waiting.flush(wallet(), { status, statusText: 'Answer' });

      expect([store.balance(), store.failed()]).toEqual([null, false]);
    });
  }
});
