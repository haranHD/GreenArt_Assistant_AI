import { createApiClient, HttpError } from "./apiClient";
import { useBusiness } from "@/integration/BusinessProvider";
import { useEffect, useRef, useState } from "react";
export type Team = {
  id: string;
  displayName: string;
  active: boolean;
  role: string;
};
export type Stats = {
  total: number;
  active: number;
  newCustomers: number;
  closed: number;
  today: number;
  overdue: number;
  team: Team[];
  memberId: string;
  role: string;
};
export type Customer = {
  id: string;
  version: string;
  fullName: string;
  phoneNumber: string;
  alternatePhoneNumber?: string;
  email?: string;
  customerSource?: string;
  address?: string;
  preferredLanguage?: string;
  assignedMemberId?: string;
  status: string;
  archivedAt?: string;
};
export type Requirement = {
  id: string;
  version: string;
  propertyType: string;
  transactionType: string;
  preferredLocation: string;
  minimumBudget?: string;
  maximumBudget?: string;
  minimumArea?: string;
  maximumArea?: string;
  areaUnit?: string;
  notes?: string;
};
export type Follow = {
  id: string;
  version: string;
  customerId: string;
  fullName: string;
  title: string;
  description?: string;
  followUpType: string;
  assignedMemberId: string;
  scheduledAt: string;
  status: string;
  overdue: boolean;
};
export type Activity = {
  id: string;
  createdAt: string;
  displayName: string;
  description: string;
  activityType: string;
};
export type Page<T> = { items: T[]; total: number };
type Method = "POST" | "PATCH" | "DELETE" | "GET";
export function useCrm() {
  const host = useBusiness();
  const current = useRef(host);
  useEffect(() => {
    current.current = host;
  }, [host]);
  const org = host.organization!.id;
  const tasks = useRef(new Set<AbortController>());
  useEffect(() => {
    const active = tasks.current;
    return () => {
      for (const t of active) t.abort();
    };
  }, [org]);
  return async function request<T>(
    path: string,
    method: Method = "GET",
    body?: unknown,
    signal?: AbortSignal,
  ) {
    const task = new AbortController();
    const cancel = () => task.abort();
    tasks.current.add(task);
    signal?.addEventListener("abort", cancel);
    try {
      const h = current.current;
      const result = await createApiClient(
        h.apiBaseUrl!,
        h.getAccessToken,
      ).request<T>(
        `/api/v1/business/organizations/${org}/crm${path}`,
        (v): v is T => {
          if (!v || typeof v !== "object") return false;
          if (method !== "GET")
            return "id" in v || "saved" in v || "duplicate" in v;
          if (path === "/dashboard")
            return (
              "team" in v &&
              Array.isArray(v.team) &&
              [
                "total",
                "active",
                "newCustomers",
                "closed",
                "today",
                "overdue",
              ].every((k) => Number.isInteger(Reflect.get(v, k)))
            );
          if (/^\/customers\/[\da-f-]+$/i.test(path))
            return "id" in v && "version" in v && "fullName" in v;
          return (
            "items" in v &&
            Array.isArray(v.items) &&
            v.items.every((i) => typeof i?.id === "string") &&
            "total" in v &&
            Number.isInteger(v.total)
          );
        },
        task.signal,
        true,
        method,
        body,
      );
      if (task.signal.aborted) throw Error("Cancelled");
      return result;
    } catch (e) {
      if (!task.signal.aborted && e instanceof HttpError && e.status === 401)
        current.current.session?.expire();
      if (!task.signal.aborted && e instanceof HttpError && e.status === 403) {
        if (e.code === "ORGANIZATION_ACCESS_DENIED")
          current.current.session?.expire();
        else current.current.billing?.refresh();
      }
      throw e;
    } finally {
      tasks.current.delete(task);
      signal?.removeEventListener("abort", cancel);
    }
  };
}
export type Request = ReturnType<typeof useCrm>;
export function useRead<T>(request: Request, path: string, revision: number) {
  const [retry, setRetry] = useState(0);
  const key = JSON.stringify([path, revision, retry]);
  const latest = useRef(request);
  useEffect(() => {
    latest.current = request;
  }, [request]);
  const [result, set] = useState<{ key: string; data?: T; failed?: boolean }>();
  useEffect(() => {
    const ac = new AbortController();
    void latest
      .current<T>(path, "GET", undefined, ac.signal)
      .then((data) => {
        if (!ac.signal.aborted) set({ key, data });
      })
      .catch(() => {
        if (!ac.signal.aborted) set({ key, failed: true });
      });
    return () => ac.abort();
  }, [key, path]);
  return {
    ...(result?.key === key ? result : {}),
    retry: () => setRetry((x) => x + 1),
  };
}
export function query(filters: Record<string, string>, page: number) {
  return (
    "?page=" +
    page +
    "&pageSize=10" +
    Object.entries(filters)
      .filter(([, v]) => v)
      .map(([k, v]) => "&" + k + "=" + encodeURIComponent(v))
      .join("")
  );
}
