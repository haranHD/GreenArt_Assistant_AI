import { FeatureAccessState } from "@/features/subscription/FeatureAccessState";
import { useState, useEffect, type PropsWithChildren } from "react";
import {
  View,
  ScrollView,
  Pressable,
  StyleSheet,
  useWindowDimensions,
  Animated,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { Building2, LogOut } from "lucide-react-native";
import { c, g, r } from "@/theme";
import { pages, primary, all } from "@/config/pages";
import { useBusiness } from "@/integration/BusinessProvider";
import { AppText, StatusBadge, AppIconButton } from "../ui";
import { useLabel } from "@/localization";
import { ConfirmationModal } from "../feedback";
export function Workspace({ children }: PropsWithChildren) {
  const { width } = useWindowDimensions(),
    wide = width >= 1024;
  const { current, permissions, navigate, onExit, organization, subscription } =
    useBusiness();
  const [confirm, set] = useState(false);
  const label = useLabel();
  const nav = (
    <ScrollView
      horizontal={!wide}
      showsHorizontalScrollIndicator={false}
      style={wide ? s.side : s.bottom}
      contentContainerStyle={{
        flexGrow: 1,
        padding: wide ? g.lg : g.xs,
        gap: g.xs,
      }}
    >
      {wide && (
        <AppText variant="small" style={s.caption}>
          WORKSPACE
        </AppText>
      )}
      {(wide ? all : primary)
        .filter((p) => permissions.includes(p))
        .map((p) => {
          const Icon = pages[p][0],
            active = p === current,
            color = active ? c.dark : c.muted;
          return (
            <Pressable
              accessibilityRole="button"
              accessibilityState={{ selected: active }}
              key={p}
              onPress={() => navigate(p)}
              style={({ pressed }) => [
                s.link,
                wide
                  ? s.row
                  : { flexGrow: 1, minWidth: 52, justifyContent: "center" },
                (active || pressed) && { backgroundColor: c.secondary },
              ]}
            >
              <Icon size={21} color={active ? c.primary : color} />
              <AppText
                style={{
                  color,
                  fontWeight: active ? "700" : "500",
                  fontSize: wide ? 15 : 11,
                }}
              >
                {label(p)}
              </AppText>
            </Pressable>
          );
        })}
    </ScrollView>
  );
  return (
    <SafeAreaView style={s.root}>
      <View style={[s.row, s.bar]}>
        <View style={s.logo}>
          <Building2 color={c.surface} size={22} />
        </View>
        <View style={{ flex: 1 }}>
          <AppText style={{ fontWeight: "800" }}>
            GreenArt{" "}
            <AppText style={{ color: c.primary, fontWeight: "700" }}>
              Business AI
            </AppText>
          </AppText>
          <AppText variant="small" style={{ color: c.muted }}>
            {organization?.name ?? "Business workspace"}
          </AppText>
        </View>
        {subscription && <StatusBadge status={subscription} />}
        <AppIconButton
          label="Exit workspace"
          icon={LogOut}
          onPress={() => set(true)}
        />
      </View>
      <View style={{ flex: 1, flexDirection: wide ? "row" : "column" }}>
        {wide && nav}
        <View style={{ flex: 1 }}>
          {permissions.includes(current) ? (
            children
          ) : (
            <AppText>Access unavailable</AppText>
          )}
        </View>
        {!wide && nav}
      </View>
      <ConfirmationModal
        visible={confirm}
        cancel={() => set(false)}
        confirm={onExit}
      />
    </SafeAreaView>
  );
}
export function ScreenHeader() {
  const { current, user } = useBusiness();
  const label = useLabel();
  return (
    <View style={{ gap: g.xs }}>
      <AppText variant="title" accessibilityRole="header">
        {current === "home"
          ? user
            ? "Welcome back, " + user.name.split(" ")[0]
            : "Business overview"
          : label(current)}
      </AppText>
      <AppText style={{ color: c.muted }}>
        {current === "home"
          ? "Your real estate business at a glance."
          : pages[current][2]}
      </AppText>
    </View>
  );
}
export function ScreenContainer({ children }: PropsWithChildren) {
  const { width } = useWindowDimensions();
  const [opacity] = useState(() => new Animated.Value(0.8));
  useEffect(() => {
    Animated.timing(opacity, {
      toValue: 1,
      duration: 180,
      useNativeDriver: false,
    }).start();
  }, [opacity]);
  return (
    <ScrollView style={{ backgroundColor: c.bg }}>
      <Animated.View
        style={{
          opacity,
          padding: width >= 768 ? g.xxl : g.lg,
          gap: g.xl,
          maxWidth: 1220,
          width: "100%",
          alignSelf: "center",
        }}
      >
        <ScreenHeader />
        <FeatureAccessState />
        {children}
      </Animated.View>
    </ScrollView>
  );
}
const s = StyleSheet.create({
  root: { flex: 1, backgroundColor: c.surface },
  row: { flexDirection: "row", alignItems: "center", gap: g.sm },
  bar: {
    paddingHorizontal: g.md,
    paddingVertical: g.md,
    borderBottomColor: c.line,
    borderBottomWidth: 1,
  },
  logo: { padding: g.sm, backgroundColor: c.primary, borderRadius: r.small },
  side: { width: 226, flexGrow: 0, borderRightWidth: 1, borderColor: c.line },
  bottom: {
    flexGrow: 0,
    flexShrink: 0,
    borderTopWidth: 1,
    borderColor: c.line,
  },
  link: {
    alignItems: "center",
    minHeight: 48,
    padding: g.xs,
    borderRadius: r.small,
  },
  caption: { color: c.muted, letterSpacing: 1.4, marginVertical: g.md },
});
