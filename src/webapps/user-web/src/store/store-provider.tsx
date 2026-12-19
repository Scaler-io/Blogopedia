'use client';

import { type ReactNode, useState } from 'react';
import { Provider } from 'react-redux';
import { makeStore, type PreloadedRootState } from '@/store/store';

export interface StoreProviderProps {
  preloadedState?: PreloadedRootState;
  children: ReactNode;
}

export function StoreProvider({ preloadedState, children }: StoreProviderProps) {
  const [store] = useState(() => makeStore(preloadedState));
  return <Provider store={store}>{children}</Provider>;
}
