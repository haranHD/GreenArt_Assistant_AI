import { ScreenContainer } from "@/components/layout";
import { AppText, AppCard } from "@/components/ui";
import { WithOverview } from "@/hooks/Overview";

export default function Screen() {
  return (
    <ScreenContainer>
      <WithOverview>
        {(d) => (
          <>
            <AppText>{d.newLeads} new leads today · Selected examples</AppText>
            {d.examples.map((l) => (
              <AppCard key={l.id}>
                <AppText variant="heading">{l.name}</AppText>
                <AppText>
                  {l.source} · {l.stage}
                </AppText>
              </AppCard>
            ))}
          </>
        )}
      </WithOverview>
    </ScreenContainer>
  );
}
