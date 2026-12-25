import { ScreenContainer } from "@/components/layout";
import { EmptyState } from "@/components/feedback";
export default function Assistant() {
  return (
    <ScreenContainer>
      <EmptyState message="AI Assistant is not connected." />
    </ScreenContainer>
  );
}
