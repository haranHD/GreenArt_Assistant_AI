import { useEffect, useState } from "react";
import { checkBackend, type BackendStatus } from "@/services/infrastructure";

export function useBackendStatus(url: string | null): BackendStatus {
  const [result, setResult] = useState<{
    url: string;
    status: BackendStatus;
  }>();
  useEffect(() => {
    if (!url) return;
    const controller = new AbortController();
    void checkBackend(url, controller.signal).then((next) => {
      if (!controller.signal.aborted) setResult({ url, status: next });
    });
    return () => controller.abort();
  }, [url]);
  if (!url) return "unconfigured";
  return result?.url === url ? result.status : "checking";
}
