import { combineReducers, configureStore } from '@reduxjs/toolkit';
import { gatewayApi } from '@/store/gateway-api';
import { sessionSlice } from '@/store/slices/session-slice';
import { uiSlice } from '@/store/slices/ui-slice';

const rootReducer = combineReducers({
  session: sessionSlice.reducer,
  ui: uiSlice.reducer,
  [gatewayApi.reducerPath]: gatewayApi.reducer,
});

export type RootState = ReturnType<typeof rootReducer>;
export type PreloadedRootState = Partial<RootState>;

export function makeStore(preloadedState?: PreloadedRootState) {
  return configureStore({
    reducer: rootReducer,
    preloadedState,
    middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(gatewayApi.middleware),
  });
}

export type AppStore = ReturnType<typeof makeStore>;
export type AppDispatch = AppStore['dispatch'];
