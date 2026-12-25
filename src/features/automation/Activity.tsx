import { View } from "react-native";
import { AppCard, AppText } from "@/components/ui";
import type { Automation } from "@/types";
import { c, g } from "@/theme";
export function Activity({ data }: { data: Automation[] }) {
  return (
    <AppCard>
      {data.map((a) => (
        <View
          key={a.name}
          style={{ flexDirection: "row", gap: g.sm, paddingVertical: g.sm }}
        >
          <AppText style={{ color: c.primary }}>●</AppText>
          <AppText style={{ flex: 1 }}>{a.name}</AppText>
          <AppText variant="small" style={{ color: c.muted }}>
            {a.time}
          </AppText>
        </View>
      ))}
    </AppCard>
  );
}
