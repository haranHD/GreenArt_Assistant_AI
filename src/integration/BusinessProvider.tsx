import { createContext, useContext } from "react";
import type { BusinessUser, Organization, Subscription } from "../types";
import type { BusinessService } from "../services/business";
import type { Page } from "../config/pages";
import type { BackendStatus } from "../services/infrastructure";
export interface BusinessHost {
  user: BusinessUser | null;
  organization: Organization | null;
  permissions: readonly Page[];
  subscription: Subscription | null;
  apiBaseUrl: string | null;
  backendStatus?: BackendStatus;
  getAccessToken: () => Promise<string | null>;
  onExit: () => void;
  service: BusinessService | null;
  navigate: (page: Page) => void;
  current: Page;
}
const Context = createContext<BusinessHost | null>(null);
export const BusinessProvider = Context.Provider;
export function useBusiness() {
  const host = useContext(Context);
  if (!host) throw Error("BusinessProvider required");
  return host;
}
