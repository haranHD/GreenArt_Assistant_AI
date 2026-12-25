import { createContext, useContext } from "react";
import type { BusinessUser, Organization, Subscription } from "../types";
import type { BusinessService } from "../services/business";
import type { Page } from "../config/pages";
export interface BusinessHost {
  user: BusinessUser;
  organization: Organization;
  permissions: readonly Page[];
  subscription: Subscription;
  apiBaseUrl: string | null;
  getAccessToken: () => Promise<string | null>;
  onExit: () => void;
  service: BusinessService;
  navigate: (page: Page) => void;
  current: Page;
  setDemoPlan?: (subscription: Subscription) => void;
}
const Context = createContext<BusinessHost | null>(null);
export const BusinessProvider = Context.Provider;
export function useBusiness() {
  const host = useContext(Context);
  if (!host) throw Error("BusinessProvider required");
  return host;
}
