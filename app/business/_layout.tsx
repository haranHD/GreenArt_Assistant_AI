import { Slot, usePathname, router } from "expo-router";
import { BusinessProvider } from "@/integration/BusinessProvider";
import { all, path } from "@/config/pages";
import { Workspace } from "@/components/layout";
import { apiBaseUrl } from "@/config/api";
import { useBackendStatus } from "@/hooks/useBackendStatus";
import { useState, useEffect, useRef } from "react";
import { useBusinessSession } from "@/hooks/useBusinessSession";
import { WorkspaceAccess } from "@/features/organizations/WorkspaceAccess";
import { LoadingState } from "@/components/feedback";
export default function Standalone() {
  const pathname = usePathname();
  const backendStatus = useBackendStatus(apiBaseUrl);
  const [offline, setOffline] = useState(false);
  const homePending = useRef(false);
  const session = useBusinessSession(apiBaseUrl, () => {
    homePending.current = true;
  });
  useEffect(() => {
    if (
      session.selected &&
      session.panel === "workspace" &&
      homePending.current
    ) {
      homePending.current = false;
      if (pathname !== "/business") router.navigate("/business");
    }
  }, [session.selected, session.panel, pathname]);
  if (backendStatus === "checking") return <LoadingState />;
  const local =
    apiBaseUrl &&
    /^https?:\/\/(localhost|127\.0\.0\.1|10\.0\.2\.2|\[::1\])(:\d+)?$/i.test(
      apiBaseUrl,
    );
  if (
    local &&
    backendStatus === "ready" &&
    !offline &&
    (!session.selected || session.panel !== "workspace")
  )
    return (
      <WorkspaceAccess
        s={session}
        offline={() => {
          session.signOut();
          setOffline(true);
        }}
      />
    );

  return (
    <BusinessProvider
      value={{
        session,
        user: session.user,
        organization: session.selected,
        billing: session.billing,
        subscription: session.billing.summary?.status ?? null,
        current: all.find((p) => path(p) === pathname) ?? "home",
        permissions: all,
        apiBaseUrl,
        backendStatus,
        getAccessToken: session.getToken,
        onExit: () => {
          session.signOut();
          router.replace("/?exit=1");
        },
        navigate: (p) => router.navigate(path(p)),
        service: null,
      }}
    >
      <Workspace key={session.selected?.id ?? "offline"}>
        <Slot />
      </Workspace>
    </BusinessProvider>
  );
}
