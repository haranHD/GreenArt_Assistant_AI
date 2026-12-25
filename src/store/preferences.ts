import { create } from "zustand";
import { persist, createJSONStorage } from "zustand/middleware";
import AsyncStorage from "@react-native-async-storage/async-storage";
import type { Subscription, BusinessUser, Organization } from "../types";
export const usePreferences = create<{ language: "en" | "ta" }>()(
  persist(() => ({ language: "en" as "en" | "ta" }), {
    name: "greenart.preferences",
    storage: createJSONStorage(() => AsyncStorage),
  }),
);
export const useDemo = create<{
  user: BusinessUser;
  organization: Organization;
  subscription: Subscription;
}>()(
  persist(
    () => ({
      user: { id: "demo", name: "Arjun Raj" },
      organization: { id: "demo-org", name: "GreenArt Realty" },
      subscription: "Active" as Subscription,
    }),
    {
      name: "greenart.demo",
      partialize: (s) => ({ subscription: s.subscription }),
      storage: createJSONStorage(() => AsyncStorage),
    },
  ),
);
