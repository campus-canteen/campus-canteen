import { DestroyRef, InjectionToken, Signal, inject, signal } from '@angular/core';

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
 * Counts from `from` to `to` over `duration` ms, reporting whole numbers on each frame and `to` exactly at the end.
 * Returns a function that stops it. The first frame sets the start time, so the count never jumps.
 */
export function countUp(from: number, to: number, duration: number, onValue: (value: number) => void,
  frames: FrameScheduler = animationFrames): () => void {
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
