import { create } from "zustand";
import { persist, createJSONStorage } from "zustand/middleware";
import AsyncStorage from "@react-native-async-storage/async-storage";
export const usePreferences = create<{ language: "en" | "ta" }>()(
  persist(() => ({ language: "en" as "en" | "ta" }), {
    name: "greenart.preferences",
    storage: createJSONStorage(() => AsyncStorage),
  }),
);
