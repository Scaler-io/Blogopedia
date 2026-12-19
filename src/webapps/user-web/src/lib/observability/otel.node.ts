import 'server-only';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-http';
import { resourceFromAttributes } from '@opentelemetry/resources';
import { NodeSDK } from '@opentelemetry/sdk-node';
import { ATTR_SERVICE_NAME } from '@opentelemetry/semantic-conventions';
import { getServerEnv } from '@/lib/config/env';
import { getLogger } from '@/lib/observability/logger';

let sdkStarted = false;

export function startNodeTelemetry(): void {
  if (sdkStarted) {
    return;
  }

  const env = getServerEnv();
  if (!env.OTEL_ENABLED) {
    return;
  }

  const tracesUrl = `${env.OTEL_EXPORTER_OTLP_ENDPOINT.replace(/\/$/, '')}/v1/traces`;
  const sdk = new NodeSDK({
    resource: resourceFromAttributes({
      [ATTR_SERVICE_NAME]: env.OTEL_SERVICE_NAME,
    }),
    traceExporter: new OTLPTraceExporter({ url: tracesUrl }),
  });

  sdk.start();
  sdkStarted = true;
  getLogger().info({ tracesUrl }, 'OpenTelemetry exporter initialized');
}
