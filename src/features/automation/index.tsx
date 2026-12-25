import { ScreenContainer } from "@/components/layout";
import { AppText } from "@/components/ui";
import { WithOverview } from "@/hooks/Overview";
import { Activity } from "./Activity";
export default function Screen() {
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <>
            <AppText>Sample history only. No workflows are running.</AppText>
            <Activity data={d.activity} />
          </>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
