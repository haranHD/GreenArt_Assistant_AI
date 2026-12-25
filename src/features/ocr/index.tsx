import { ScreenContainer } from "@/components/layout";
import { EmptyState } from "@/components/feedback";
export default function Documents() {
  return (
    <ScreenContainer>
      <EmptyState message="No documents yet. Uploads and text recognition are planned for a future release." />
    </ScreenContainer>
  );
}
