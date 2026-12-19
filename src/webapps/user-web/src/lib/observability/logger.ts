import 'server-only';
import pino, { type Logger } from 'pino';
import { getServerEnv } from '@/lib/config/env';

let rootLogger: Logger | null = null;

export function getLogger(): Logger {
  if (!rootLogger) {
    const env = getServerEnv();
    rootLogger = pino({
      name: env.OTEL_SERVICE_NAME,
      level: env.NODE_ENV === 'test' ? 'silent' : env.LOG_LEVEL,
      redact: {
        paths: [
          'authorization',
          'headers.authorization',
          'headers.cookie',
          'cookie',
          'accessToken',
          'refreshToken',
          'idToken',
          'access_token',
          'refresh_token',
          'id_token',
          'clientSecret',
          'client_secret',
          'sessionId',
          'code',
        ],
        censor: '[REDACTED]',
      },
      timestamp: pino.stdTimeFunctions.isoTime,
    });
  }
  return rootLogger;
}

export function createRequestLogger(
  correlationId: string,
  context?: Record<string, unknown>,
): Logger {
  return getLogger().child({ correlationId, ...context });
}
