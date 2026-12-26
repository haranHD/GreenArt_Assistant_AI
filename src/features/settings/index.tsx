import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard, AppButton } from "@/components/ui";
import { useBusiness } from "@/integration/BusinessProvider";
import { usePreferences } from "@/store/preferences";
import { OrganizationSettings } from "../organizations/WorkspaceAccess";
export default function Settings() {
  const { organization, user, session } = useBusiness();
  const { language } = usePreferences();
  return (
    <ScreenContainer>
      <AppCard>
        <AppText variant="heading">
          {organization?.name ?? "No organization connected"}
        </AppText>
        <AppText>{user?.name ?? "No account connected"}</AppText>
        {session && <OrganizationSettings s={session} />}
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
