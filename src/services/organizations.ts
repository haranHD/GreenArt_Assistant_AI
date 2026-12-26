import { createApiClient } from "./apiClient";
import type { BusinessUser, Organization } from "@/types";
export const types = {
  IndividualAgent: "Individual Agent",
  RealEstateAgency: "Real Estate Agency",
  BuilderDeveloper: "Builder / Developer",
  Other: "Other",
};
export const roles = ["Owner", "Manager", "SalesRepresentative"] as const;
export type Role = (typeof roles)[number];
export type WorkspaceInfo = Organization & { businessType: keyof typeof types };
export type Membership = WorkspaceInfo & { role: Role };
export type Profile = { user: BusinessUser; memberships: Membership[] };
export type Member = {
  id: string;
  userId: string;
  name: string;
  role: Role;
  isActive: boolean;
  userActive: boolean;
};
type Login = { token: string; expiresAt: string };
const isMembership = (value: unknown): value is Membership => {
  const m = value as Membership;
  return (
    !!m &&
    typeof m.id === "string" &&
    typeof m.name === "string" &&
    Object.hasOwn(types, m.businessType) &&
    roles.includes(m.role)
  );
};
const empty = (v: unknown): v is null => v === null;
const login = "/api/v1/business/development/session";
const orgs = "/api/v1/business/organizations";

export function organizationApi(
  url: string,
  token: string | null,
  signal: AbortSignal,
) {
  const { request } = createApiClient(url, async () => token);
  return {
    login: (key: string) =>
      request(
        login,
        (v): v is Login =>
          typeof (v as Login)?.token === "string" &&
          Number.isFinite(Date.parse((v as Login).expiresAt)),
        signal,
        false,
        "POST",
        { key },
      ),
    logout: () => request(login, empty, signal, true, "DELETE"),
    me: () =>
      request(
        "/api/v1/business/me",
        (v): v is Profile => {
          const p = v as Profile;
          return (
            typeof p?.user?.id === "string" &&
            typeof p.user.name === "string" &&
            Array.isArray(p.memberships) &&
            p.memberships.every(isMembership)
          );
        },
        signal,
        true,
      ),
    select: (id: string) =>
      request(`${orgs}/${id}`, isMembership, signal, true),
    create: (input: Omit<WorkspaceInfo, "id">) =>
      request(
        "/api/v1/business/organizations",
        isMembership,
        signal,
        true,
        "POST",
        input,
      ),
    edit: (id: string, input: Omit<WorkspaceInfo, "id">) =>
      request(`${orgs}/${id}`, empty, signal, true, "PATCH", input),
    members: (id: string) =>
      request(
        `${orgs}/${id}/members`,
        (v): v is Member[] =>
          Array.isArray(v) &&
          v.every(
            (m) =>
              typeof m?.id === "string" &&
              typeof m.name === "string" &&
              roles.includes(m.role) &&
              typeof m.isActive === "boolean" &&
              typeof m.userActive === "boolean",
          ),
        signal,
        true,
      ),
    update: (id: string, action: MemberAction) =>
      request(
        `${orgs}/${id}/members${action.method === "POST" ? "" : "/" + action.id}`,
        empty,
        signal,
        true,
        action.method,
        action.body,
      ),
  };
}
export type MemberAction =
  | { method: "POST"; body: { userId: string; role: Role } }
  | { method: "PATCH"; id: string; body: { role: Role } | { isActive: true } }
  | { method: "DELETE"; id: string; body?: never };
