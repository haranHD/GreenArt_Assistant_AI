import { createApiClient, HttpError } from "./apiClient";

export type BackendStatus =
  "unconfigured" | "checking" | "offline" | "database-unavailable" | "ready";

interface Info {
  applicationName: string;
  apiVersion: "v1";
  status: "Running";
}
function isInfo(value: unknown): value is Info {
  const info = value as Partial<Info> | null;
  return (
    info?.applicationName === "GreenArt Business AI" &&
    info.apiVersion === "v1" &&
    info.status === "Running"
  );
}

export async function checkBackend(
  url: string,
  signal: AbortSignal,
): Promise<BackendStatus> {
  const client = createApiClient(url);
  try {
    await client.request("/api/v1/business/info", isInfo, signal);
    await client.request(
      "/health/ready",
      (v): v is { status: "Ready" } =>
        (v as { status?: unknown } | null)?.status === "Ready",
      signal,
    );
    return "ready";
  } catch (error) {
    return error instanceof HttpError && error.status === 503
      ? "database-unavailable"
      : "offline";
  }
}
