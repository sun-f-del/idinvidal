import { isPlatformServer } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  DestroyRef,
  PLATFORM_ID,
  Signal,
  TransferState,
  afterNextRender,
  inject,
  makeStateKey,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { PRERENDER_API_URL } from './site';

export type LoadState<T> =
  | { status: 'loading' }
  | { status: 'ready'; data: T }
  | { status: 'notFound' }
  | { status: 'error' };

interface LoadOptions<T> {
  /** 每份資料的唯一名稱，用來把建置時的資料交給瀏覽器。 */
  key: string;
  request: () => Observable<T>;
  onReady?: (data: T) => void;
  onNotFound?: () => void;
}

/**
 * 載入頁面內容。必須在元件建構時呼叫。
 *
 * - 建置時：從 PRERENDER_API_URL 取得資料並寫入 HTML，讓搜尋引擎讀得到內容。
 * - 瀏覽器：先顯示 HTML 內的資料，再向 API 取得最新版本。更新失敗時保留原內容。
 */
export function loadContent<T>(options: LoadOptions<T>): Signal<LoadState<T>> {
  const transferState = inject(TransferState);
  const destroyRef = inject(DestroyRef);
  const isServer = isPlatformServer(inject(PLATFORM_ID));
  const hasPrerenderApi = inject(PRERENDER_API_URL) !== '';

  const key = makeStateKey<T | null>(options.key);
  const state = signal<LoadState<T>>({ status: 'loading' });

  const setReady = (data: T) => {
    state.set({ status: 'ready', data });
    options.onReady?.(data);
  };

  const load = () =>
    options
      .request()
      .pipe(takeUntilDestroyed(destroyRef))
      .subscribe({
        next: (data) => {
          setReady(data);
          if (isServer) {
            transferState.set(key, data);
          }
        },
        error: (error: unknown) => {
          if (error instanceof HttpErrorResponse && error.status === 404) {
            state.set({ status: 'notFound' });
            options.onNotFound?.();
          } else if (state().status !== 'ready') {
            state.set({ status: 'error' });
          }
        },
      });

  if (isServer) {
    if (hasPrerenderApi) {
      load();
    }
  } else {
    const prerendered = transferState.get(key, null);
    if (prerendered !== null) {
      setReady(prerendered);
    }
    afterNextRender(load);
  }

  return state.asReadonly();
}
