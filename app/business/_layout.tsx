import { Slot, usePathname, router } from "expo-router";
import { BusinessProvider } from "@/integration/BusinessProvider";
import { all, path } from "@/config/pages";
import { demoService } from "@/mocks/business";
import { useDemo } from "@/store/preferences";
import { Workspace } from "@/components/layout";
export default function Standalone() {
  const pathname = usePathname();
  const session = useDemo();
  return (
    <BusinessProvider
      value={{
        ...session,
        current: all.find((p) => path(p) === pathname) ?? "home",
        permissions: all,
        apiBaseUrl: null,
        getAccessToken: async () => null,
        onExit: () => router.replace("/?exit=1"),
        navigate: (p) => router.navigate(path(p)),
        service: demoService,
        setDemoPlan: (subscription) => useDemo.setState({ subscription }),
      }}
    >
      <Workspace>
        <Slot />
      </Workspace>
    </BusinessProvider>
  );
}
