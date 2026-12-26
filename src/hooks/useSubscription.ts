import { useEffect, useState } from "react";
import { HttpError } from "@/services/apiClient";
import {
  getSubscription,
  type Feature,
  type Plan,
  type Summary,
} from "@/services/subscriptions";
import type { Membership } from "@/services/organizations";

interface Result {
  selection: Membership;
  revision: number;
  summary?: Summary;
  plans?: Plan[];
  error?: string;
}
export function useSubscription(
  url: string | null,
  token: string | undefined,
  selection: Membership | null | undefined,
  expire: (message: string) => void,
) {
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState<Result>();
  useEffect(() => {
    if (!selection || !url || !token) return;
    const task = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;
    void getSubscription(
      url,
      token,
      selection.id,
      selection.role === "Owner",
      task.signal,
    )
      .then((data) => {
        if (task.signal.aborted) return;
        setResult({ selection, revision, ...data });
        const { expiresAt, serverTime, status } = data.summary;
        const delay =
          expiresAt && status === "Active"
            ? Date.parse(expiresAt) - Date.parse(serverTime)
            : Infinity;
        timer = setTimeout(
          () => setRevision((n) => n + 1),
          Math.max(1000, Math.min(delay, 300000)),
        );
      })
      .catch((e) => {
        if (task.signal.aborted) return;
        if (e instanceof HttpError && e.status === 401) {
          expire("Your session expired. Sign in again.");
          return;
        }
        if (e instanceof HttpError && e.code === "ORGANIZATION_ACCESS_DENIED") {
          expire("Organization access changed. Sign in again.");
          return;
        }
        setResult({
          selection,
          revision,
          error: "Could not verify subscription access.",
        });
      });
    return () => {
      task.abort();
      clearTimeout(timer);
    };
  }, [selection, token, url, revision, expire]);
  if (result && result.selection !== selection) setResult(undefined);
  const active =
    selection && result?.selection === selection && result.revision === revision
      ? result
      : undefined;
  return {
    summary: active?.summary,
    refreshingSummary:
      selection && result?.selection === selection ? result.summary : undefined,
    plans: active?.plans ?? [],
    loading: !!selection && !active,
    error: active?.error,
    refresh: () => setRevision((n) => n + 1),
    canAccessFeature: (key: Feature) =>
      active?.summary?.status === "Active" &&
      active.summary.features.some(
        (f) => f.featureKey === key && f.included && !f.denial,
      ),
  };
}
