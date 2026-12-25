import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard, AppButton, StatusBadge } from "@/components/ui";
import { useBusiness } from "@/integration/BusinessProvider";
export default function Plans() {
  const { subscription, setDemoPlan } = useBusiness();
  return (
    <ScreenContainer>
      <AppCard>
        <StatusBadge status={subscription} />
        {setDemoPlan && (
          <>
            <AppText variant="heading">Demo subscription</AppText>
            <AppText>
              {
                {
                  Free: "Upgrade preview",
                  Active: "Full demo access",
                  Expired: "Renewal preview",
                }[subscription]
              }{" "}
              · All screens remain available. No payments.
            </AppText>
            {(["Free", "Active", "Expired"] as const).map((plan) => (
              <AppButton
                key={plan}
                label={plan}
                light={plan !== subscription}
                onPress={() => setDemoPlan(plan)}
              />
            ))}
          </>
        )}
      </AppCard>
    </ScreenContainer>
  );
}
