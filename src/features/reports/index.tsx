import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard } from "@/components/ui";
import { WithOverview } from "@/hooks/Overview";

export default function Screen() {
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <AppCard>
            <AppText variant="heading">Today’s snapshot</AppText>
            <AppText>{d.newLeads} new leads</AppText>
            <AppText>{d.followUps} pending follow-ups</AppText>
            <AppText>{d.campaign.leads} leads from ads</AppText>
          </AppCard>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
