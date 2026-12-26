import { LockKeyhole } from "lucide-react-native";
import { useBusiness } from "@/integration/BusinessProvider";
import { features, reasons } from "@/services/subscriptions";
import { AppButton, AppCard, AppText } from "@/components/ui";
import { c } from "@/theme";

export function FeatureAccessState() {
  const { billing, current, navigate, organization, session } = useBusiness();
  if (
    !organization ||
    !billing ||
    !Object.values(features).some((page) => page === current)
  )
    return null;
  const allowance = (
    billing.summary ??
    (current === "crm" ? billing.refreshingSummary : undefined)
  )?.features.find((item) => features[item.featureKey] === current);
  if (allowance && !allowance.denial) return null;
  if (
    current === "crm" &&
    allowance?.included &&
    ["SUBSCRIPTION_EXPIRED", "USAGE_LIMIT_REACHED"].includes(
      allowance.denial ?? "",
    )
  )
    return null;
  return (
    <AppCard>
      <LockKeyhole size={22} color={c.primary} />
      <AppText>
        {billing.loading
          ? "Checking workspace access…"
          : (billing.error ??
            reasons[allowance?.denial ?? ""] ??
            "Access unavailable.")}
      </AppText>
      {!billing.loading &&
        (session?.owner ? (
          <AppButton
            light
            label="Review subscription"
            onPress={() => navigate("subscription")}
          />
        ) : (
          <AppText variant="small">
            Contact your organization owner for access.
          </AppText>
        ))}
    </AppCard>
  );
}
