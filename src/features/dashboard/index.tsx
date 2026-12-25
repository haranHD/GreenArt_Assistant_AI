import { View, StyleSheet, useWindowDimensions } from "react-native";
import { Sparkles, Users, UserPlus, Clock, Target } from "lucide-react-native";
import Svg, {
  Defs,
  LinearGradient,
  Stop,
  Rect,
  Path,
  Circle,
} from "react-native-svg";
import {
  AppText,
  AppButton,
  AppCard,
  ModuleCard,
  SectionHeader,
} from "@/components/ui";
import { ScreenContainer } from "@/components/layout";
import { WithOverview, cost } from "@/hooks/Overview";
import { useBusiness } from "@/integration/BusinessProvider";
import { c, g, r } from "@/theme";
import { Activity } from "../automation/Activity";
import type { Page } from "@/config/pages";
import { useLabel } from "@/localization";
function Skyline() {
  return (
    <Svg
      width="100%"
      height="100%"
      viewBox="0 0 1000 210"
      preserveAspectRatio="xMaxYMid slice"
      style={StyleSheet.absoluteFill}
    >
      <Defs>
        <LinearGradient id="sky">
          <Stop stopColor={c.dark} />
          <Stop offset="1" stopColor={c.primary} />
        </LinearGradient>
      </Defs>
      <Rect width="1000" height="210" fill="url(#sky)" />
      <Circle cx="852" cy="134" r="119" fill={c.surface} opacity={0.09} />
      <Circle cx="852" cy="134" r="92" fill={c.surface} opacity={0.09} />
      {[80, 126, 92, 182, 140, 90, 119].map((h, i) => (
        <Path
          key={i}
          transform={"translate(" + (625 + i * 58) + " 210)"}
          d={`M0 0V-${h - 17}L40 -${h}L58 -${h - 10}V0Z M40 -${h}V0 M10 0V-${h - 18} M20 0V-${h - 22} M30 0V-${h - 26}`}
          stroke={c.surface}
          strokeOpacity={0.36}
          fill={c.dark}
          fillOpacity={0.48}
        />
      ))}
    </Svg>
  );
}
export default function Dashboard() {
  const { width } = useWindowDimensions();
  const { navigate, permissions } = useBusiness();
  const label = useLabel();
  const modules: Page[] = [
    "crm",
    "ocr",
    "meta-ads",
    "subscription",
    "settings",
  ];
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <>
            <View style={s.hero}>
              {width >= 768 && <Skyline />}
              <View style={s.row}>
                <Sparkles color={c.surface} />
                <AppText variant="heading" style={s.white}>
                  AI business summary
                </AppText>
                <AppText variant="small" style={s.white}>
                  • Sample
                </AppText>
              </View>
              <AppText style={[s.white, { maxWidth: 490 }]}>
                You received {d.newLeads} new leads today, including{" "}
                {d.campaign.leads} from Meta Ads. You have {d.followUps}{" "}
                follow-ups pending.
              </AppText>
              {permissions.includes("assistant") && (
                <AppButton
                  light
                  label="Open AI Assistant  →"
                  onPress={() => navigate("assistant")}
                />
              )}
            </View>
            <View style={s.row}>
              {(
                [
                  [UserPlus, "New leads today", d.newLeads],
                  [Users, "Customers", d.customers],
                  [Clock, "Follow-ups due", d.followUps],
                  [Target, "Ad cost per lead", cost(d)],
                ] as const
              ).map(([Icon, title, value]) => (
                <AppCard
                  key={title}
                  style={{
                    flexGrow: 1,
                    flexBasis: width >= 768 ? "21%" : "44%",
                  }}
                >
                  <Icon color={c.primary} size={21} />
                  <AppText variant="title">{value}</AppText>
                  <AppText variant="small" style={{ color: c.muted }}>
                    {title}
                  </AppText>
                </AppCard>
              ))}
            </View>
            <View style={s.group}>
              <SectionHeader>Quick actions</SectionHeader>
              <View style={s.row}>
                {(["leads", "automation", "reports"] as const)
                  .filter((p) => permissions.includes(p))
                  .map((p) => (
                    <AppButton
                      key={p}
                      light={p !== "leads"}
                      label={label(p) + "  →"}
                      onPress={() => navigate(p)}
                    />
                  ))}
              </View>
            </View>
            <View style={s.group}>
              <SectionHeader>Business modules</SectionHeader>
              <View style={s.row}>
                {modules
                  .filter((p) => permissions.includes(p))
                  .map((page) => (
                    <View
                      key={page}
                      style={{
                        flexBasis:
                          width >= 960 ? "18%" : width >= 600 ? "30%" : "45%",
                        flexGrow: 1,
                      }}
                    >
                      <ModuleCard page={page} />
                    </View>
                  ))}
              </View>
            </View>
            <SectionHeader>Recent automation activity</SectionHeader>
            <Activity data={d.activity} />
          </>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
const s = StyleSheet.create({
  row: {
    flexDirection: "row",
    gap: g.md,
    flexWrap: "wrap",
    alignItems: "stretch",
  },
  group: { gap: g.md },
  hero: {
    padding: g.xl,
    gap: g.lg,
    backgroundColor: c.dark,
    borderRadius: r.card,
    alignItems: "flex-start",
    overflow: "hidden",
  },
  white: { color: c.surface },
});
