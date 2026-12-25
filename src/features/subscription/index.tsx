import { ScreenContainer } from "@/components/layout";
import { StatusBadge } from "@/components/ui";
import { EmptyState } from "@/components/feedback";
import { useBusiness } from "@/integration/BusinessProvider";
export default function Plans() {
  const { subscription } = useBusiness();
  return (
    <ScreenContainer>
      {subscription ? (
        <StatusBadge status={subscription} />
      ) : (
        <EmptyState message="Subscription status unavailable." />
      )}
    </ScreenContainer>
  );
}
