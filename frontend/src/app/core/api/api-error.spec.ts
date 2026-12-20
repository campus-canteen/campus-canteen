import { HttpErrorResponse } from '@angular/common/http';
import { clearTranslations, loadTranslations } from '@angular/localize';
import { useLanguage } from '../state/language.store';
import { historyShortfall, problemCode, problemDetail, problemMessage, withProblemFromBlob } from './api-error';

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

  it('given a wallet that holds too little, when making the message, then it names both amounts from the API\'s detail', () => {
    const error = httpError(422, { code: 'Wallet.InsufficientFunds', detail: 'The wallet holds 4.50 RON; 12.00 RON is needed.' });

    expect(problemMessage(error, 'fallback')).toBe(
      'Your wallet holds 4.50\u00a0RON, and this needs 12.00\u00a0RON. Top it up on the Wallet page, or pay at the counter.');
  });

  it('given a top-up outside the range, when making the message, then it names the API\'s range', () => {
    const error = httpError(400, { code: 'Wallet.InvalidTopUp', detail: 'A top-up is 1.00 to 500.00 RON, with at most 2 decimals.' });

    expect(problemMessage(error, 'fallback')).toBe('Enter an amount from 1.00\u00a0RON to 500.00\u00a0RON, with at most two decimals.');
  });

  for (const code of ['Wallet.InsufficientFunds', 'Wallet.InvalidTopUp']) {
    it(`given ${code} without amounts in its detail, when making the message, then it is the API's detail`, () => {
      expect(problemMessage(httpError(422, { code, detail: 'No amounts here.' }), 'fallback')).toBe('No amounts here.');
    });
  }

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

  it('given too little history, when making the message, then it is the UI\'s with the API\'s numbers', () => {
    const message = problemMessage(httpError(422, { code: 'Forecast.NotEnoughHistory', detail: 'The forecast needs at least 5 working days of orders; there are 0.' }), 'fallback');

    expect(message).toBe('Not enough order history for a forecast yet. It needs at least 5 working days with orders; so far: 0.');
  });

  it('given a period too long, when making the message, then it is the UI\'s with the API\'s limit', () => {
    const message = problemMessage(httpError(400, { code: 'Report.PeriodTooLong', detail: 'The period cannot exceed 92 days.' }), 'fallback');

    expect(message).toBe('A report period covers at most 92 days. Pick a shorter one.');
  });

  it('given the sign-in lock (R30), when making the message, then it is the UI\'s with the API\'s minutes', () => {
    const locked = (minutes: number) => problemMessage(httpError(429, { code: 'Account.TooManySignIns', detail: `Too many wrong sign-ins. Try again in ${minutes} min.` }), 'fallback');

    expect(locked(15)).toBe('Too many wrong sign-ins. Try again in 15 minutes.');
    expect(locked(1)).toBe('Too many wrong sign-ins. Try again in 1 minute.');
  });

  it('given a numbered code whose detail has no numbers, when making the message, then it is the API\'s detail', () => {
    expect(problemMessage(httpError(400, { code: 'Report.PeriodTooLong', detail: 'Too long.' }), 'fallback')).toBe('Too long.');
    expect(problemMessage(httpError(422, { code: 'Forecast.NotEnoughHistory', detail: 'Needs 5.' }), 'fallback')).toBe('Needs 5.');
  });

  // The student's spending (route 55, R38): the period's three refusals.
  describe('the spending period', () => {
    const tooLong = (detail: string) => problemMessage(httpError(400, { code: 'Spending.PeriodTooLong', detail }), 'fallback');
    const worded: [string, string][] = [
      ['Spending.PeriodRequired', 'Enter the first and the last day of the period.'],
      ['Spending.InvalidPeriod', 'The period’s first day must be on or before its last day.']
    ];
    for (const [code, expected] of worded) {
      it(`given ${code}, when making the message, then it is the UI's, not the API's detail`, () => {
        const message = problemMessage(httpError(400, { code, detail: 'raw' }), 'fallback');

        expect(message).toBe(expected);
      });
    }

    it('given a period too long, when making the message, then it is the UI\'s with the API\'s limit', () => {
      const message = tooLong('The period cannot exceed 366 days.');

      expect(message).toBe('Your spending shows at most 366 days at a time. Pick a shorter period.');
    });

    it('given a limit of one day, when making the message, then the day is singular', () => {
      const message = tooLong('The period cannot exceed 1 days.');

      expect(message).toBe('Your spending shows at most 1 day at a time. Pick a shorter period.');
    });

    it('given a detail without its limit, when making the message, then it is the API\'s detail', () => {
      const message = tooLong('The period is too long.');

      expect(message).toBe('The period is too long.');
    });

    it('given neither a limit nor a detail, when making the message, then it is the fallback', () => {
      const message = problemMessage(httpError(400, { code: 'Spending.PeriodTooLong' }), 'fallback');

      expect(message).toBe('fallback');
    });

    describe('in Romanian', () => {
      afterEach(() => {
        useLanguage('en');
        clearTranslations();
      });

      const romanian: [number, string][] = [[1, 'cel mult 1 zi odată'], [5, 'cel mult 5 zile odată'], [366, 'cel mult 366 de zile odată']];
      for (const [limit, expected] of romanian) {
        it(`given the app in Romanian and a limit of ${limit}, when making the message, then it reads "${expected}" (D57's plural forms)`, () => {
          loadTranslations({
            'error.Spending.PeriodTooLong.one': 'Cheltuielile se arată pe cel mult {$max} zi odată. Alege o perioadă mai scurtă.',
            'error.Spending.PeriodTooLong.few': 'Cheltuielile se arată pe cel mult {$max} zile odată. Alege o perioadă mai scurtă.',
            'error.Spending.PeriodTooLong.other': 'Cheltuielile se arată pe cel mult {$max} de zile odată. Alege o perioadă mai scurtă.'
          });
          useLanguage('ro');

          const message = tooLong(`The period cannot exceed ${limit} days.`);

          expect(message).toBe(`Cheltuielile se arată pe ${expected}. Alege o perioadă mai scurtă.`);
        });
      }
    });
  });

  // The audit log (routes 67, 68, R45): one code for a missing, reversed or too long period, with the API's limit.
  describe('the audit period', () => {
    const invalid = (detail?: string) => problemMessage(httpError(400, { code: 'Audit.InvalidPeriod', detail }), 'fallback');

    it('given the API\'s detail with its limit, when making the message, then it is the UI\'s with that limit', () => {
      const message = invalid("Give 'from' and 'to' (yyyy-MM-dd), 'from' not after 'to', at most 366 days.");

      expect(message).toBe('Choose a first and a last day, the first on or before the last, at most 366 days in all.');
    });

    it('given a limit of one day, when making the message, then the day is singular', () => {
      const message = invalid('At most 1 days.');

      expect(message).toBe('Choose a first and a last day, the first on or before the last, at most 1 day in all.');
    });

    it('given a detail without its limit, when making the message, then it is the API\'s detail', () => {
      const message = invalid('The period is wrong.');

      expect(message).toBe('The period is wrong.');
    });

    it('given Audit.InvalidPage, when making the message, then it says to start from the first page', () => {
      const message = problemMessage(httpError(400, { code: 'Audit.InvalidPage', detail: 'raw' }), 'fallback');

      expect(message).toBe('That page of the audit log does not exist. Press Show to start from the first page.');
    });
  });
});

describe('historyShortfall', () => {
  const refusal = (detail: string) => new HttpErrorResponse({ status: 422, error: { code: 'Forecast.NotEnoughHistory', detail } });

  it('given the API\'s numbers, when wording the shortfall, then it says what is needed and what there is', () => {
    expect(historyShortfall(refusal('The forecast needs at least 10 working days of orders; there are 3.'))).toBe('It needs at least 10 working days with orders; so far: 3.');
  });

  it('given a need of one day, when wording the shortfall, then the day is singular', () => {
    expect(historyShortfall(refusal('The forecast needs at least 1 working days of orders; there are 0.'))).toBe('It needs at least 1 working day with orders; so far: 0.');
  });

  it('given a detail without both numbers, when wording the shortfall, then it is the API\'s detail', () => {
    expect(historyShortfall(refusal('Not enough.'))).toBe('Not enough.');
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

describe('problemDetail', () => {
  it('given an API problem, when reading its detail, then it is the API\'s words', () => {
    expect(problemDetail(new HttpErrorResponse({ status: 422, error: { code: 'Forecast.NotEnoughHistory', detail: 'Needs 10; there are 3.' } }))).toBe('Needs 10; there are 3.');
  });

  it('given an error without a detail, when reading it, then it is empty', () => {
    expect(problemDetail(new HttpErrorResponse({ status: 500, error: null }))).toBe('');
    expect(problemDetail(new Error('boom'))).toBe('');
  });
});

describe('withProblemFromBlob', () => {
  it('given a refusal whose body is a blob of problem details, when read, then its code and detail are back', async () => {
    const error = new HttpErrorResponse({ status: 400, error: new Blob([JSON.stringify({ code: 'Forecast.InvalidLogRange', detail: 'At most 366 days.' })]) });

    const read = await withProblemFromBlob(error);

    expect(problemCode(read)).toBe('Forecast.InvalidLogRange');
    expect(problemMessage(read, 'fallback')).toBe('At most 366 days.');
    expect((read as HttpErrorResponse).status).toBe(400);
  });

  it('given a blob that is not JSON, when read, then the message is the fallback', async () => {
    const read = await withProblemFromBlob(new HttpErrorResponse({ status: 502, error: new Blob(['Bad gateway']) }));

    expect(problemMessage(read, 'fallback')).toBe('fallback');
  });

  it('given an error without a blob, when read, then it is the same error', async () => {
    const error = new HttpErrorResponse({ status: 409, error: { code: 'Account.EmailTaken' } });
    const other = new Error('boom');

    expect(await withProblemFromBlob(error)).toBe(error);
    expect(await withProblemFromBlob(other)).toBe(other);
  });
});
