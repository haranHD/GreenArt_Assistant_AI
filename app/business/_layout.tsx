import { Slot, usePathname, router } from "expo-router";
import { BusinessProvider } from "@/integration/BusinessProvider";
import { all, path } from "@/config/pages";
import { Workspace } from "@/components/layout";
export default function Standalone() {
  const pathname = usePathname();

  return (
    <BusinessProvider
      value={{
        user: null,
        organization: null,
        subscription: null,
        current: all.find((p) => path(p) === pathname) ?? "home",
        permissions: all,
        apiBaseUrl: null,
        getAccessToken: async () => null,
        onExit: () => router.replace("/?exit=1"),
        navigate: (p) => router.navigate(path(p)),
        service: null,
      }}
    >
      <Workspace>
        <Slot />
      </Workspace>
    </BusinessProvider>
  );
}
