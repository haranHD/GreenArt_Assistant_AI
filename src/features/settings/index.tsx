import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard, AppButton } from "@/components/ui";
import { useBusiness } from "@/integration/BusinessProvider";
import { usePreferences } from "@/store/preferences";
export default function Settings() {
  const { organization, user } = useBusiness();
  const { language } = usePreferences();
  return (
    <ScreenContainer>
      <AppCard>
        <AppText variant="heading">
          {organization?.name ?? "No organization connected"}
        </AppText>
        <AppText>{user?.name ?? "No account connected"}</AppText>
      </AppCard>
      <AppCard>
        <AppText variant="heading">Navigation language</AppText>
        <AppButton
          light={language !== "en"}
          onPress={() => usePreferences.setState({ language: "en" })}
          label="English"
        />
        <AppButton
          light={language !== "ta"}
          onPress={() => usePreferences.setState({ language: "ta" })}
          label="தமிழ் · Partial translation"
        />
      </AppCard>
    </ScreenContainer>
  );
}
