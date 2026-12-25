import { Redirect, useLocalSearchParams, router } from "expo-router";
import { SafeAreaView } from "react-native-safe-area-context";
import { AppButton, AppText } from "@/components/ui";
import { c, g } from "@/theme";
export default function Entry() {
  const { exit } = useLocalSearchParams();
  return exit ? (
    <SafeAreaView
      style={{
        flex: 1,
        padding: g.xl,
        gap: g.lg,
        justifyContent: "center",
        alignItems: "center",
        backgroundColor: c.bg,
      }}
    >
      <AppText variant="title">GreenArt Business AI</AppText>
      <AppText>
        Your entire real estate business. One intelligent workspace.
      </AppText>
      <AppButton
        label="Enter demo workspace"
        onPress={() => router.replace("/business")}
      />
    </SafeAreaView>
  ) : (
    <Redirect href="/business" />
  );
}
