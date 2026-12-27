'use client';

import { useEffect } from 'react';
import { useAppDispatch } from '@/store/hooks';
import { setSession, type SessionState } from '@/store/slices/session-slice';

export function SessionHydrator({ session }: { session: SessionState }) {
  const dispatch = useAppDispatch();

  useEffect(() => {
    dispatch(setSession(session));
  }, [dispatch, session]);

  return null;
}
