import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Signal, afterNextRender, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';

export type LoadState<T> =
  | { status: 'loading' }
  | { status: 'ready'; data: T }
  | { status: 'notFound' }
  | { status: 'error' };

/**
 * 在瀏覽器載入資料並回傳狀態。預渲染（建置）時沒有後端可呼叫，因此維持 loading。
 * 必須在元件建構時呼叫。
 */
export function loadInBrowser<T>(request: () => Observable<T>): Signal<LoadState<T>> {
  const state = signal<LoadState<T>>({ status: 'loading' });
  const destroyRef = inject(DestroyRef);

  afterNextRender(() => {
    request()
      .pipe(takeUntilDestroyed(destroyRef))
      .subscribe({
        next: (data) => state.set({ status: 'ready', data }),
        error: (error: unknown) =>
          state.set({
            status: error instanceof HttpErrorResponse && error.status === 404 ? 'notFound' : 'error',
          }),
      });
  });

  return state.asReadonly();
}
