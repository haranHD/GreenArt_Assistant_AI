import { Modal, ActivityIndicator, View } from "react-native";
import { AppText, AppButton, AppCard } from "../ui";
import { c, g } from "@/theme";
export function ConfirmationModal({
  visible,
  cancel,
  confirm,
}: {
  visible: boolean;
  cancel: () => void;
  confirm: () => void;
}) {
  return (
    <Modal transparent visible={visible} onRequestClose={cancel}>
      <View
        style={{
          backgroundColor: c.ink + "66",
          flex: 1,
          justifyContent: "center",
          alignItems: "center",
          padding: g.xl,
        }}
      >
        <AppCard>
          <AppText variant="heading">Exit business workspace?</AppText>
          <AppButton label="Exit" onPress={confirm} />
          <AppButton light label="Cancel" onPress={cancel} />
        </AppCard>
      </View>
    </Modal>
  );
}
export function LoadingState() {
  return (
    <ActivityIndicator
      accessibilityLabel="Loading overview"
      color={c.primary}
    />
  );
}
export function ErrorState({ retry }: { retry: () => void }) {
  return (
    <AppCard>
      <AppText style={{ color: c.error }}>Unable to load overview.</AppText>
      <AppButton label="Retry" onPress={retry} />
    </AppCard>
  );
}
export function EmptyState({ message }: { message: string }) {
  return (
    <AppCard>
      <AppText>{message}</AppText>
    </AppCard>
  );
}
