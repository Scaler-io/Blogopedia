import 'server-only';
import { z } from 'zod';

const booleanFromEnv = z
  .enum(['true', 'false', '1', '0', ''])
  .optional()
  .transform((value) => value === 'true' || value === '1');

const serverEnvSchema = z.object({
  NODE_ENV: z.enum(['development', 'production', 'test']).default('development'),
  SITE_URL: z.url().default('http://localhost:4201'),
  GATEWAY_INTERNAL_URL: z.url().default('http://localhost:5000'),
  GATEWAY_SUBSCRIPTION_KEY: z.string().default(''),
  IDENTITY_SERVER_INTERNAL_URL: z.url().default('http://localhost:5100'),
  IDENTITY_SERVER_PUBLIC_URL: z.url().default('http://localhost:5100'),
  OIDC_CLIENT_ID: z.string().min(1).default('blogopedia-user-web'),
  OIDC_CLIENT_SECRET: z.string().default(''),
  USER_WEB_SESSION_SECRET: z.string().default(''),
  REDIS_HOST: z.string().min(1).default('localhost'),
  REDIS_PORT: z.coerce.number().int().positive().default(6379),
  REDIS_PASSWORD: z.string().default(''),
  OTEL_ENABLED: booleanFromEnv,
  OTEL_EXPORTER_OTLP_ENDPOINT: z.url().default('http://localhost:4318'),
  OTEL_SERVICE_NAME: z.string().min(1).default('Blogopedia.UserWeb'),
  LOG_LEVEL: z.enum(['fatal', 'error', 'warn', 'info', 'debug', 'trace', 'silent']).default('info'),
});

export type ServerEnv = z.infer<typeof serverEnvSchema>;

let cachedEnv: ServerEnv | null = null;

export function parseServerEnv(rawEnv: NodeJS.ProcessEnv): ServerEnv {
  const normalized: Record<string, string | undefined> = {};
  for (const [key, value] of Object.entries(rawEnv)) {
    normalized[key] = value === '' ? undefined : value;
  }
  return serverEnvSchema.parse(normalized);
}

export function getServerEnv(): ServerEnv {
  if (!cachedEnv || process.env.NODE_ENV === 'test') {
    cachedEnv = parseServerEnv(process.env);
  }
  return cachedEnv;
}

export function requireAuthSecrets(env: ServerEnv = getServerEnv()): {
  clientSecret: string;
  sessionSecret: string;
} {
  if (!env.OIDC_CLIENT_SECRET) {
    throw new Error('OIDC_CLIENT_SECRET is required for User web sign-in.');
  }
  if (env.USER_WEB_SESSION_SECRET.length < 32) {
    throw new Error('USER_WEB_SESSION_SECRET must be at least 32 characters.');
  }
  return {
    clientSecret: env.OIDC_CLIENT_SECRET,
    sessionSecret: env.USER_WEB_SESSION_SECRET,
  };
}
