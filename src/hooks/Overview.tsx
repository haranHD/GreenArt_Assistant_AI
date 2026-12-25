import { useEffect, useState, type ReactNode } from "react";
import { useBusiness } from "@/integration/BusinessProvider";
import type { Overview } from "@/types";
import { LoadingState, ErrorState, EmptyState } from "@/components/feedback";
export function WithOverview({
  children,
  disconnected,
}: {
  disconnected?: ReactNode;
  children: (data: Overview) => ReactNode;
}) {
  const { service } = useBusiness();
  const [attempt, retry] = useState(0);
  const [data, set] = useState<Overview | null>();
  useEffect(() => {
    if (!service) return;
    let active = true;
    service.getOverview().then(
      (d) => {
        if (active) set(d);
      },
      () => {
        if (active) set(null);
      },
    );
    return () => {
      active = false;
    };
  }, [service, attempt]);
  if (!service)
    return (
      disconnected ?? <EmptyState message="Business data is not connected." />
    );
  return data === undefined ? (
    <LoadingState />
  ) : data === null ? (
    <ErrorState
      retry={() => {
        set(undefined);
        retry((v) => v + 1);
      }}
    />
  ) : (
    children(data)
  );
}
export function cost({ campaign }: Overview) {
  return campaign.leads
    ? "₹" + Math.round(campaign.spend / campaign.leads)
    : "—";
}
