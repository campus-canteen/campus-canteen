import { TestBed } from '@angular/core/testing';
import { FrameScheduler, MOTION, REDUCED_MOTION, animationFrames, countUp, easeOut, mediaSignal } from './motion';

/** Frames a spec runs by hand: `run(now)` calls the waiting callback with that time. */
function manualFrames() {
  let waiting: ((now: number) => void) | null = null;
  let cancelled = 0;
  const frames: FrameScheduler = callback => {
    waiting = callback;
    return () => { cancelled++; waiting = null; };
  };
  return {
    frames,
    run: (now: number) => { const callback = waiting; waiting = null; callback?.(now); },
    pending: () => waiting !== null,
    cancelled: () => cancelled
  };
}

describe('MOTION', () => {
  it('given the tokens, when read, then they match styles.css and tailwind.config.js', () => {
    const tokens = MOTION;

    expect(tokens).toEqual({ quick: 120, base: 200, reveal: 400, count: 800 });
  });
});

describe('easeOut', () => {
  it('given the start, the middle and the end, when eased, then it starts at 0, is past halfway at the middle and ends at 1', () => {
    const values = [easeOut(0), easeOut(0.5), easeOut(1)];

    expect(values[0]).toBe(0);
    expect(values[1]).toBeGreaterThan(0.9);
    expect(values[2]).toBe(1);
  });
});

describe('countUp', () => {
  it('given a count from 0 to 100, when its frames run, then it reports whole numbers rising to exactly 100 and stops', () => {
    const clock = manualFrames();
    const values: number[] = [];

    countUp(0, 100, 800, value => values.push(value), clock.frames);
    clock.run(1000);
    clock.run(1400);
    clock.run(1800);

    expect(values[0]).toBe(0);
    expect(values[1]).toBeGreaterThan(90);
    expect(values[1]).toBeLessThan(100);
    expect(Number.isInteger(values[1])).toBe(true);
    expect(values[2]).toBe(100);
    expect(clock.pending()).toBe(false);
  });

  it('given a count down from 10 to 4, when it ends, then it reports 4', () => {
    const clock = manualFrames();
    const values: number[] = [];

    countUp(10, 4, 100, value => values.push(value), clock.frames);
    clock.run(0);
    clock.run(100);

    expect(values).toEqual([10, 4]);
  });

  it('given a running count, when stopped, then its next frame is cancelled', () => {
    const clock = manualFrames();
    const stop = countUp(0, 100, 800, () => {}, clock.frames);

    stop();

    expect(clock.cancelled()).toBe(1);
    expect(clock.pending()).toBe(false);
  });

  it('given no duration, when its first frame runs, then it reports the end at once', () => {
    const clock = manualFrames();
    const values: number[] = [];

    countUp(0, 7, 0, value => values.push(value), clock.frames);
    clock.run(5);

    expect(values).toEqual([7]);
  });
});

describe('REDUCED_MOTION', () => {
  it('given no matchMedia (jsdom), when injected, then motion counts as reduced, so specs never wait for a frame', () => {
    const reduced = TestBed.inject(REDUCED_MOTION);

    expect(reduced()).toBe(true);
  });
});

describe('mediaSignal', () => {
  const view = window as unknown as { matchMedia?: (query: string) => MediaQueryList };
  const original = view.matchMedia;
  afterEach(() => { view.matchMedia = original; });

  /** A media query list whose answer a spec changes, as the device would. */
  function fakeMedia(matches: boolean) {
    const listeners: ((event: MediaQueryListEvent) => void)[] = [];
    const queries: string[] = [];
    view.matchMedia = query => {
      queries.push(query);
      return { matches, addEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) => listeners.push(listener),
        removeEventListener: () => {} } as unknown as MediaQueryList;
    };
    return { queries, change: (next: boolean) => listeners.forEach(listener => listener({ matches: next } as MediaQueryListEvent)) };
  }

  it('given the browser answers the query, when read, then the signal holds its answer and follows its changes', () => {
    const media = fakeMedia(true);

    const reduced = TestBed.runInInjectionContext(() => mediaSignal('(prefers-reduced-motion: reduce)', false));
    const before = reduced();
    media.change(false);

    expect(media.queries).toEqual(['(prefers-reduced-motion: reduce)']);
    expect(before).toBe(true);
    expect(reduced()).toBe(false);
  });

  it('given no matchMedia, when read, then the signal holds the fallback', () => {
    view.matchMedia = undefined;

    const dark = mediaSignal('(prefers-color-scheme: dark)', false);

    expect(dark()).toBe(false);
  });
});

describe('animationFrames', () => {
  afterEach(() => vi.useRealTimers());

  it('given a callback, when the next frame comes, then it runs, and a cancelled one never does', () => {
    vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame'] });
    const ran: string[] = [];

    animationFrames(() => ran.push('kept'));
    const cancel = animationFrames(() => ran.push('cancelled'));
    cancel();
    vi.advanceTimersToNextFrame();

    expect(ran).toEqual(['kept']);
  });
});
