import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard } from "@/components/ui";
import { WithOverview } from "@/hooks/Overview";

export default function Screen() {
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <AppCard>
            <AppText variant="heading">{d.customers} customers</AppText>
            <AppText>Sample customer · {d.customer.name}</AppText>
          </AppCard>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
