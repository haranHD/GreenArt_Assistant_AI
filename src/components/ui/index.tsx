import { statuses } from "@/services/subscriptions";
import {
  Text,
  View,
  Pressable,
  TextInput,
  StyleSheet,
  type TextProps,
  type ViewProps,
  type TextInputProps,
} from "react-native";
import { ArrowUpRight, type LucideIcon } from "lucide-react-native";
import { c, g, r, shadow, type } from "@/theme";
import { pages, type Page } from "@/config/pages";
import { useBusiness } from "@/integration/BusinessProvider";
import { useLabel } from "@/localization";
import type { Subscription } from "@/types";
export function AppText({
  variant = "body",
  style,
  ...props
}: TextProps & { variant?: keyof typeof type }) {
  return <Text {...props} style={[{ color: c.ink }, type[variant], style]} />;
}
export function AppCard({ style, ...props }: ViewProps) {
  return <View {...props} style={[s.card, style]} />;
}
type Action = { label: string; onPress: () => void };
export function AppButton({
  label,
  onPress,
  light = false,
}: Action & { light?: boolean }) {
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [
        s.button,
        {
          backgroundColor: light
            ? pressed
              ? c.secondary
              : c.surface
            : pressed
              ? c.dark
              : c.primary,
        },
      ]}
    >
      <AppText style={{ fontWeight: "700", color: light ? c.dark : c.surface }}>
        {label}
      </AppText>
    </Pressable>
  );
}
export function AppIconButton({
  label,
  onPress,
  icon: Icon,
}: Action & { icon: LucideIcon }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      onPress={onPress}
      style={({ pressed }) => [
        s.button,
        { backgroundColor: pressed ? c.secondary : c.surface },
      ]}
    >
      <Icon size={20} color={c.dark} />
    </Pressable>
  );
}
export function AppInput(props: TextInputProps) {
  return (
    <TextInput
      placeholderTextColor={c.muted}
      {...props}
      style={[s.input, props.style]}
    />
  );
}
export function StatusBadge({ status }: { status: Subscription }) {
  return (
    <AppText
      variant="small"
      style={{
        flexShrink: 1,
        backgroundColor: c.surface,
        borderRadius: r.pill,
        paddingHorizontal: g.md,
        paddingVertical: g.xs,
        fontWeight: "700",
        color:
          status === "Active"
            ? c.success
            : status === "NoSubscription"
              ? c.muted
              : c.warning,
      }}
    >
      ● {statuses[status]}
    </AppText>
  );
}
export function SectionHeader({ children }: { children: string }) {
  return (
    <AppText accessibilityRole="header" variant="heading">
      {children}
    </AppText>
  );
}
export function ModuleCard({ page }: { page: Page }) {
  const { navigate } = useBusiness();
  const label = useLabel();
  const Icon = pages[page][0];
  return (
    <Pressable
      accessibilityRole="button"
      onPress={() => navigate(page)}
      style={({ pressed }) => [
        s.card,
        { flex: 1, backgroundColor: pressed ? c.secondary : c.surface },
      ]}
    >
      <View style={{ flexDirection: "row", justifyContent: "space-between" }}>
        <Icon color={c.primary} />
        <ArrowUpRight color={c.muted} size={16} />
      </View>
      <AppText style={{ fontWeight: "700" }}>{label(page)}</AppText>
      <AppText variant="small" style={{ color: c.muted }}>
        {pages[page][2]}
      </AppText>
    </Pressable>
  );
}
const s = StyleSheet.create({
  card: {
    padding: g.lg,
    gap: g.sm,
    backgroundColor: c.surface,
    borderWidth: 1,
    borderColor: c.line,
    borderRadius: r.card,
    ...shadow,
  },
  button: {
    minHeight: 44,
    minWidth: 44,
    alignItems: "center",
    justifyContent: "center",
    borderRadius: r.small,
    paddingHorizontal: g.md,
  },
  input: {
    padding: g.md,
    borderColor: c.line,
    borderWidth: 1,
    color: c.ink,
    borderRadius: r.small,
  },
});
