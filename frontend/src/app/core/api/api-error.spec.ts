import { HttpErrorResponse } from '@angular/common/http';
import { problemCode, problemMessage } from './api-error';

describe('problemMessage', () => {
  const httpError = (status: number, error: unknown) => new HttpErrorResponse({ status, error });

  it('given a known error code, when making the message, then it is the code\'s message', () => {
    const message = problemMessage(httpError(409, { code: 'Order.AlreadyExists', detail: 'raw' }), 'fallback');

    expect(message).toBe('You already have an order for this day. Cancel it in My orders to order again.');
  });

  it('given an unknown code, when making the message, then it is the API\'s detail', () => {
    const message = problemMessage(httpError(400, { code: 'Order.Something', detail: 'What the API said.' }), 'fallback');

    expect(message).toBe('What the API said.');
  });

  it('given no answer from the server, when making the message, then it says the API is not reachable', () => {
    const message = problemMessage(httpError(0, null), 'fallback');

    expect(message).toContain('not reachable');
  });

  it('given an error that is not an HTTP error, when making the message, then it is the fallback', () => {
    const message = problemMessage(new Error('boom'), 'fallback');

    expect(message).toBe('fallback');
  });

  it('given an HTTP error without a body, when making the message, then it is the fallback', () => {
    const message = problemMessage(httpError(500, null), 'fallback');

    expect(message).toBe('fallback');
  });
});

describe('problemCode', () => {
  it('given an API problem, when reading its code, then it is the code', () => {
    expect(problemCode(new HttpErrorResponse({ status: 409, error: { code: 'Account.EmailTaken' } }))).toBe('Account.EmailTaken');
  });

  it('given an error without a code, when reading its code, then it is empty', () => {
    expect(problemCode(new HttpErrorResponse({ status: 500, error: null }))).toBe('');
    expect(problemCode(new Error('boom'))).toBe('');
  });
});
