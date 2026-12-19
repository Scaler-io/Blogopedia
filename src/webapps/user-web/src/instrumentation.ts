export async function register(): Promise<void> {
  if (process.env.NEXT_RUNTIME === 'nodejs') {
    const { startNodeTelemetry } = await import('@/lib/observability/otel.node');
    startNodeTelemetry();
  }
}
