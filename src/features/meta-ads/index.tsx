import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard } from "@/components/ui";
import { WithOverview, cost } from "@/hooks/Overview";

export default function Screen() {
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <AppCard>
            <AppText variant="heading">{d.campaign.name}</AppText>
            <AppText>
              Spend ₹{d.campaign.spend} · {d.campaign.leads} leads
            </AppText>
            <AppText>{cost(d)} per lead · No live connection</AppText>
          </AppCard>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
