import { TestBed } from '@angular/core/testing';
import { REMEMBER_PASSWORD } from './passwords';

/** A stand-in for Chromium's `PasswordCredential`, which jsdom lacks. */
class FakePasswordCredential {
  constructor(readonly data: { id: string; password: string }) {}
}

describe('REMEMBER_PASSWORD', () => {
  let stored: unknown[];
  const remember = () => TestBed.inject(REMEMBER_PASSWORD);
  const withCredentials = (store: (credential: unknown) => Promise<unknown>) => {
    vi.stubGlobal('PasswordCredential', FakePasswordCredential);
    Object.defineProperty(navigator, 'credentials', { value: { store }, configurable: true });
  };

  beforeEach(() => {
    stored = [];
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    Reflect.deleteProperty(navigator, 'credentials');
  });

  it('given a browser with PasswordCredential, when a password is remembered, then the credential for the email is stored', () => {
    withCredentials(credential => {
      stored.push(credential);
      return Promise.resolve(credential);
    });

    remember()('ana.pop@info.uaic.ro', 'new horse staple');

    expect(stored).toHaveLength(1);
    expect((stored[0] as FakePasswordCredential).data).toEqual({ id: 'ana.pop@info.uaic.ro', password: 'new horse staple' });
  });

  it('given a browser without PasswordCredential (Firefox, Safari, jsdom), when a password is remembered, then nothing happens', () => {
    expect(() => remember()('ana.pop@info.uaic.ro', 'new horse staple')).not.toThrow();
  });

  it('given no email, when a password is remembered, then nothing is stored', () => {
    withCredentials(credential => {
      stored.push(credential);
      return Promise.resolve(credential);
    });

    remember()('', 'new horse staple');

    expect(stored).toEqual([]);
  });

  it('given the browser refuses to store, when a password is remembered, then the refusal is ignored', async () => {
    let refused = false;
    withCredentials(() => {
      refused = true;
      return Promise.reject(new DOMException('Not allowed', 'NotAllowedError'));
    });

    remember()('ana.pop@info.uaic.ro', 'new horse staple');
    await Promise.resolve();

    expect(refused).toBe(true);
  });
});
