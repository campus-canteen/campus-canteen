import { DestroyRef, InjectionToken, Injector, Signal, afterNextRender, effect, inject, signal, untracked } from '@angular/core';

/**
 * The motion tokens in milliseconds (D43, D51), for motion driven from script (a number counting up, ECharts' own
 * animation). The same values are styles.css's --motion-* and tailwind.config.js's duration-*.
 */
export const MOTION = { quick: 120, base: 200, reveal: 400, count: 800 } as const;

/**
 * A media query as a signal that follows the device. Where the browser has no `matchMedia` (a test's jsdom), it holds
 * `fallback`.
 */
export function mediaSignal(query: string, fallback: boolean): Signal<boolean> {
  const view = typeof window === 'undefined' ? undefined : window;
  if (!view?.matchMedia) return signal(fallback).asReadonly();
  const list = view.matchMedia(query);
  const matches = signal(list.matches);
  const update = (event: MediaQueryListEvent) => matches.set(event.matches);
  list.addEventListener('change', update);
  inject(DestroyRef, { optional: true })?.onDestroy(() => list.removeEventListener('change', update));
  return matches.asReadonly();
}

/**
 * True when the person asked for reduced motion: every motion is then off, a counted number shows its value at once
 * and charts draw without animating. Without `matchMedia` (jsdom) it is true, so specs never wait for a frame.
 */
export const REDUCED_MOTION = new InjectionToken<Signal<boolean>>('REDUCED_MOTION', {
  providedIn: 'root',
  factory: () => mediaSignal('(prefers-reduced-motion: reduce)', true)
});

/** True when the device prefers a dark theme (what `system` follows, ThemeStore). */
export const PREFERS_DARK = new InjectionToken<Signal<boolean>>('PREFERS_DARK', {
  providedIn: 'root',
  factory: () => mediaSignal('(prefers-color-scheme: dark)', false)
});

/**
 * True from 1024 px (Tailwind's `lg`), where the staff rail is part of the page; below it the rail is a drawer over
 * the page. False without `matchMedia` (jsdom), so a spec sees the drawer.
 */
export const WIDE_SCREEN = new InjectionToken<Signal<boolean>>('WIDE_SCREEN', {
  providedIn: 'root',
  factory: () => mediaSignal('(min-width: 1024px)', false)
});

/** Schedules a callback for the next frame and returns a way to cancel it (requestAnimationFrame in the browser). */
export type FrameScheduler = (callback: (now: number) => void) => () => void;

export const animationFrames: FrameScheduler = callback => {
  const id = requestAnimationFrame(callback);
  return () => cancelAnimationFrame(id);
};

/** The motion tokens' ease-out curve, cubic-bezier(0.16, 1, 0.3, 1), close enough for a count: an ease-out quint. */
export function easeOut(progress: number): number {
  return 1 - (1 - progress) ** 5;
}

/**
 * A number that counts up to `source()` whenever it changes (from 0 the first time, then from what it showed), over
 * the count duration; under reduced motion it follows `source()` at once. Call it in an injection context (a field
 * initialiser): the count stops with its component. What it returns is for the eyes only (`aria-hidden`); a screen
 * reader gets the final number beside it.
 */
export function counted(source: () => number, frames: FrameScheduler = animationFrames): Signal<number> {
  const reduced = inject(REDUCED_MOTION);
  const shown = signal(0);
  let stop = () => {};
  inject(DestroyRef).onDestroy(() => stop());
  effect(() => {
    const target = source();
    const still = reduced();
    stop();
    if (still) {
      shown.set(target);
      return;
    }
    stop = countUp({ from: untracked(shown), to: target, duration: MOTION.count, onValue: value => shown.set(value), frames });
  });
  return shown.asReadonly();
}

/**
 * Turns true on the frame after the component has rendered with its content (`ready()`, true by default): what grows
 * in on arrival (a pan's fill, the cutoff ring, the hero's bar) starts from its empty state and transitions to its value
 * once this is true. Content that arrives after the component (the menu loading under the hero band) passes `ready`,
 * so its elements exist, empty, for a frame before they fill. Under reduced motion it is true from the start, so
 * nothing waits for a frame.
 */
export function arrived(ready: () => boolean = () => true, frames: FrameScheduler = animationFrames): Signal<boolean> {
  const reduced = inject(REDUCED_MOTION);
  const injector = inject(Injector);
  const state = signal(untracked(reduced));
  if (!state()) {
    let cancel = () => {};
    let isScheduled = false;
    inject(DestroyRef).onDestroy(() => cancel());
    effect(() => {
      if (isScheduled || !ready()) return;
      isScheduled = true;
      afterNextRender(() => { cancel = frames(() => state.set(true)); }, { injector });
    });
  }
  return state.asReadonly();
}

/** What `countUp` counts: from `from` to `to` over `duration` ms, each whole number to `onValue`, on `frames`. */
export interface CountUp {
  from: number;
  to: number;
  duration: number;
  onValue: (value: number) => void;
  frames?: FrameScheduler;
}

/**
 * Counts from `from` to `to` over `duration` ms, reporting whole numbers on each frame and `to` exactly at the end.
 * Returns a function that stops it. The first frame sets the start time, so the count never jumps.
 */
export function countUp({ from, to, duration, onValue, frames = animationFrames }: CountUp): () => void {
  let start: number | null = null;
  let cancel = () => {};
  const step = (now: number) => {
    start ??= now;
    const progress = duration <= 0 ? 1 : Math.min(1, (now - start) / duration);
    onValue(progress >= 1 ? to : Math.round(from + (to - from) * easeOut(progress)));
    if (progress < 1) cancel = frames(step);
  };
  cancel = frames(step);
  return () => cancel();
}
