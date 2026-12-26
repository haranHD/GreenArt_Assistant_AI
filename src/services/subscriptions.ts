import { createApiClient } from "./apiClient";
import type { Page } from "@/config/pages";

export const features = {
  AI_ASSISTANT: "assistant",
  CRM: "crm",
  LEAD_MANAGEMENT: "leads",
  OCR: "ocr",
  META_ADS: "meta-ads",
  AUTOMATION: "automation",
  REPORTS: "reports",
} as const satisfies Record<string, Page>;
export type Feature = keyof typeof features;
export const statuses = {
  NoSubscription: "No subscription",
  PendingActivation: "Pending activation",
  Active: "Active",
  Expired: "Expired",
  Suspended: "Suspended",
  Cancelled: "Cancelled",
};
export type Status = keyof typeof statuses;
export const reasons: Record<string, string> = {
  SUBSCRIPTION_REQUIRED: "A subscription is required.",
  SUBSCRIPTION_PENDING: "Activation is pending.",
  SUBSCRIPTION_EXPIRED:
    "Your subscription has expired. Your organization data is retained.",
  SUBSCRIPTION_SUSPENDED: "Subscription access is suspended.",
  SUBSCRIPTION_CANCELLED:
    "This subscription was cancelled. Your organization data is retained.",
  INSUFFICIENT_ROLE: "Your role does not include this feature.",
  FEATURE_NOT_INCLUDED: "This feature is not included in your package.",
  USAGE_LIMIT_REACHED: "The usage limit has been reached.",
  SEAT_LIMIT_REACHED: "All team seats are in use.",
  ORGANIZATION_OVER_LIMIT:
    "Your team exceeds the current seat limit. Existing memberships are retained.",
};
interface Allowance {
  featureKey: Feature;
  included: boolean;
  denial: string | null;
  limit?: number | null;
  used?: number | null;
  period?: "CalendarMonth" | "SubscriptionTerm" | null;
}
export interface Summary {
  organizationId: string;
  status: Status;
  serverTime: string;
  expiresAt: string | null;
  startsAt?: string | null;
  planName?: string | null;
  grantSource?: string | null;
  seatsUsed?: number;
  seatLimit?: number | null;
  seatDenial?: string | null;
  features: Allowance[];
}
export interface Plan {
  id: string;
  name: string;
  description: string | null;
  priceMinorUnits: number;
  currency: string;
  durationMonths: number;
  maxTeamMembers: number;
  features: {
    featureKey: Feature;
    isEnabled: boolean;
    usageLimit: number | null;
    usagePeriod: string | null;
  }[];
}

export async function getSubscription(
  url: string,
  token: string,
  org: string,
  owner: boolean,
  signal: AbortSignal,
) {
  const client = createApiClient(url, async () => token);
  const summary = await client.request(
    `/api/v1/business/organizations/${org}/${owner ? "subscription" : "entitlements"}`,
    (v): v is Summary => {
      const s = v as Summary;
      return (
        s?.organizationId === org &&
        Object.hasOwn(statuses, s.status) &&
        Number.isFinite(Date.parse(s.serverTime)) &&
        Array.isArray(s.features) &&
        s.features.every(
          (f) =>
            Object.hasOwn(features, f.featureKey) &&
            typeof f.included === "boolean" &&
            (f.denial === null || typeof f.denial === "string"),
        )
      );
    },
    signal,
    true,
  );
  const plans = owner
    ? await client.request(
        "/api/v1/business/subscription-plans",
        (v): v is Plan[] =>
          Array.isArray(v) &&
          v.every(
            (p) =>
              typeof p.id === "string" &&
              typeof p.name === "string" &&
              Number.isSafeInteger(p.priceMinorUnits) &&
              /^[A-Z]{3}$/.test(p.currency) &&
              Array.isArray(p.features) &&
              p.features.every((f: Plan["features"][number]) =>
                Object.hasOwn(features, f.featureKey),
              ),
          ),
        signal,
        true,
      )
    : [];
  return { summary, plans };
}
