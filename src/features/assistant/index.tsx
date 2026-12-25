import { ScreenContainer } from "@/components/layout";
import { AppCard, AppText, AppInput } from "@/components/ui";
export default function Assistant() {
  return (
    <ScreenContainer>
      <AppCard>
        <AppText variant="heading">Example prompt</AppText>
        <AppInput
          accessibilityLabel="Sample prompt"
          editable={false}
          multiline
          value="Which leads should I follow up with today?"
        />
        <AppText>
          Preview only. AI responses are unavailable in this demo.
        </AppText>
      </AppCard>
    </ScreenContainer>
  );
}
