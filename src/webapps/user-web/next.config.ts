import path from 'node:path';
import type { NextConfig } from 'next';

const webappsRoot = path.resolve(import.meta.dirname, '..');
const designSystemStyles = path.resolve(webappsRoot, 'design-system', 'styles');

const securityHeaders = [
  { key: 'X-Content-Type-Options', value: 'nosniff' },
  { key: 'X-Frame-Options', value: 'DENY' },
  { key: 'Referrer-Policy', value: 'strict-origin-when-cross-origin' },
  { key: 'Permissions-Policy', value: 'camera=(), microphone=(), geolocation=()' },
  { key: 'Cross-Origin-Opener-Policy', value: 'same-origin' },
];

const nextConfig: NextConfig = {
  output: 'standalone',
  outputFileTracingRoot: webappsRoot,
  reactCompiler: true,
  cacheComponents: true,
  partialPrefetching: true,
  typedRoutes: true,
  poweredByHeader: false,
  serverExternalPackages: [
    'pino',
    'redis',
    'openid-client',
    'jose',
    '@opentelemetry/api',
    '@opentelemetry/sdk-node',
    '@opentelemetry/exporter-trace-otlp-http',
    '@opentelemetry/resources',
    '@opentelemetry/semantic-conventions',
  ],
  turbopack: {
    root: webappsRoot,
  },
  sassOptions: {
    loadPaths: [designSystemStyles],
    silenceDeprecations: ['import'],
  },
  images: {
    remotePatterns: [
      {
        protocol: 'http',
        hostname: 'localhost',
        pathname: '/api/v1/media/**',
      },
      {
        protocol: 'http',
        hostname: '127.0.0.1',
        pathname: '/api/v1/media/**',
      },
      {
        protocol: 'http',
        hostname: 'gateway',
        pathname: '/api/v1/media/**',
      },
      {
        protocol: 'https',
        hostname: '*.blogopedia.dev',
        pathname: '/api/v1/media/**',
      },
    ],
  },
  async headers() {
    return [
      {
        source: '/:path*',
        headers: securityHeaders,
      },
    ];
  },
};

export default nextConfig;
