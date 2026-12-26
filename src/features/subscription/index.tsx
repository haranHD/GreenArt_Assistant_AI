import { StyleSheet, View } from "react-native";
import { CheckCircle2, Crown, LockKeyhole, Users } from "lucide-react-native";
import { ScreenContainer } from "@/components/layout";
import {
  AppButton,
  AppCard,
  AppText,
  SectionHeader,
  StatusBadge,
} from "@/components/ui";
import { EmptyState, LoadingState } from "@/components/feedback";
import { useBusiness } from "@/integration/BusinessProvider";
import {
  features,
  reasons,
  type Plan,
  type Summary,
} from "@/services/subscriptions";
import { pages } from "@/config/pages";
import { c, g, r } from "@/theme";

function date(value: string) {
  return new Date(value).toLocaleDateString("en-GB", {
    day: "numeric",
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  });
}
function period(value?: string | null) {
  return value === "CalendarMonth" ? "UTC month" : "term";
}
function PlanCard({ plan }: { plan: Plan }) {
  const format = new Intl.NumberFormat("en-IN", {
    style: "currency",
    currency: plan.currency,
  });
  const decimals = format.resolvedOptions().maximumFractionDigits ?? 2;
  const units = String(plan.priceMinorUnits).padStart(decimals + 1, "0");
  const amount = decimals
    ? units.slice(0, -decimals) + "." + units.slice(-decimals)
    : units;
  return (
    <AppCard>
      <AppText variant="heading">{plan.name}</AppText>
      {plan.description && <AppText>{plan.description}</AppText>}
      <AppText variant="heading" style={{ color: c.dark }}>
        {plan.currency} {amount} / {plan.durationMonths} months
      </AppText>
      <AppText>{plan.maxTeamMembers} seats including owners</AppText>
      {plan.features
        .filter((f) => f.isEnabled)
        .map((f) => (
          <AppText key={f.featureKey}>
            {pages[features[f.featureKey]][1]} ·{" "}
            {f.usageLimit === null
              ? "Unlimited"
              : f.usageLimit + " per " + period(f.usagePeriod)}
          </AppText>
        ))}
    </AppCard>
  );
}
function Overview({ info }: { info: Summary }) {
  const left = info.expiresAt
    ? Math.max(
        0,
        Math.ceil(
          (Date.parse(info.expiresAt) - Date.parse(info.serverTime)) / 86400000,
        ),
      )
    : 0;
  return (
    <>
      <View style={styles.hero}>
        <View style={styles.row}>
          <Crown color={c.surface} />
          <StatusBadge status={info.status} />
        </View>
        <AppText variant="title" style={styles.white}>
          {info.planName ?? "Your workspace"}
        </AppText>
        {info.grantSource === "Development" && (
          <AppText style={styles.white}>
            Local development grant · No payment
          </AppText>
        )}
        {info.status === "NoSubscription" && (
          <AppText style={styles.white}>
            Your workspace is ready. A subscription is required for premium
            features and additional seats.
          </AppText>
        )}
        {info.status === "Expired" && (
          <AppText style={styles.white}>{reasons.SUBSCRIPTION_EXPIRED}</AppText>
        )}
        {info.status === "Suspended" && (
          <AppText style={styles.white}>
            {reasons.SUBSCRIPTION_SUSPENDED}
          </AppText>
        )}
        {info.status === "Cancelled" && (
          <AppText style={styles.white}>
            {reasons.SUBSCRIPTION_CANCELLED}
          </AppText>
        )}
        {info.status === "PendingActivation" && (
          <AppText style={styles.white}>{reasons.SUBSCRIPTION_PENDING}</AppText>
        )}
        {info.startsAt && info.expiresAt && (
          <AppText style={styles.white}>
            {date(info.startsAt)} – {date(info.expiresAt)} UTC
          </AppText>
        )}
        {info.status === "Active" && (
          <AppText style={styles.white}>
            {left} {left === 1 ? "day" : "days"} remaining
          </AppText>
        )}
      </View>
      {info.seatsUsed != null && (
        <AppCard>
          <View style={styles.row}>
            <Users color={c.primary} size={20} />
            <SectionHeader>Team seats</SectionHeader>
          </View>
          <AppText>
            {info.seatsUsed} active · Owners count toward the limit
          </AppText>
          {info.seatLimit != null && (
            <>
              <View style={styles.track}>
                <View
                  style={[
                    styles.fill,
                    {
                      width: `${Math.min(100, (100 * info.seatsUsed) / info.seatLimit)}%`,
                    },
                  ]}
                />
              </View>
              <AppText>
                {Math.max(0, info.seatLimit - info.seatsUsed)} of{" "}
                {info.seatLimit} seats available
              </AppText>
            </>
          )}
          {info.seatDenial && (
            <AppText style={{ color: c.warning }}>
              {reasons[info.seatDenial]}
            </AppText>
          )}
        </AppCard>
      )}
      <SectionHeader>Feature access</SectionHeader>
      <AppCard>
        {info.features.map((f) => (
          <View key={f.featureKey} style={styles.line}>
            {f.denial ? (
              <LockKeyhole color={c.muted} size={18} />
            ) : (
              <CheckCircle2 color={c.success} size={18} />
            )}
            <View style={{ flex: 1 }}>
              <AppText style={{ fontWeight: "600" }}>
                {pages[features[f.featureKey]][1]}
              </AppText>
              <AppText variant="small" style={{ color: c.muted }}>
                {f.denial
                  ? reasons[f.denial]
                  : f.limit === null
                    ? "Unlimited"
                    : f.limit === undefined
                      ? "Included"
                      : f.used +
                        " of " +
                        f.limit +
                        " used per " +
                        period(f.period)}
              </AppText>
              {f.denial === "USAGE_LIMIT_REACHED" && f.limit != null && (
                <AppText variant="small">
                  {f.used} of {f.limit} used per {period(f.period)}
                </AppText>
              )}
            </View>
          </View>
        ))}
      </AppCard>
    </>
  );
}
export default function Plans() {
  const { billing, organization, session } = useBusiness();
  if (!organization || !billing)
    return (
      <ScreenContainer>
        <EmptyState message="Subscription status unavailable." />
      </ScreenContainer>
    );
  return (
    <ScreenContainer>
      {billing.loading ? (
        <LoadingState />
      ) : billing.error ? (
        <EmptyState message={billing.error} />
      ) : (
        billing.summary && (
          <>
            <Overview info={billing.summary} />
            {session?.owner ? (
              <>
                <SectionHeader>Available packages</SectionHeader>
                {billing.plans.length ? (
                  <>
                    <AppText>
                      Package comparison only. Checkout is unavailable.
                    </AppText>
                    {billing.plans.map((p) => (
                      <PlanCard key={p.id} plan={p} />
                    ))}
                  </>
                ) : (
                  <EmptyState message="No subscription packages are currently available." />
                )}
              </>
            ) : (
              <AppText>
                Contact your organization owner to manage your subscription.
              </AppText>
            )}
          </>
        )
      )}
      <AppButton light label="Refresh access" onPress={billing.refresh} />
    </ScreenContainer>
  );
}
const styles = StyleSheet.create({
  hero: {
    backgroundColor: c.dark,
    borderRadius: r.card,
    gap: g.md,
    padding: g.xl,
  },
  white: { color: c.surface },
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: g.md,
    flexWrap: "wrap",
  },
  track: {
    backgroundColor: c.secondary,
    height: g.sm,
    borderRadius: r.pill,
    overflow: "hidden",
  },
  fill: { height: g.sm, backgroundColor: c.primary },
  line: {
    flexDirection: "row",
    gap: g.md,
    alignItems: "center",
    paddingVertical: g.sm,
  },
});
