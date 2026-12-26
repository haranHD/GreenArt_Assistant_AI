import { createContext, useContext, useState, type ReactNode } from "react";
import {
  Modal,
  Pressable,
  View,
  TextInput,
  ScrollView,
  StyleSheet,
} from "react-native";
import { ChevronDown, Check } from "lucide-react-native";
import { AppText as Text, AppCard, AppButton } from "@/components/ui";
import { c } from "@/theme";
import type { Request, Stats, Page } from "@/services/crm";
import { useRead, query } from "@/services/crm";
import { usePreferences } from "@/store/preferences";
export const options = {
  Status:
    "New Contacted Interested SiteVisitScheduled Negotiation ClosedWon ClosedLost Inactive",
  PropertyType:
    "ResidentialLand AgriculturalLand CommercialLand IndividualHouse Apartment CommercialBuilding Other",
  TransactionType: "Buy Sell Rent Lease",
  AreaUnit: "SquareFeet Cent Acre SquareMeter",
  FollowUpType: "PhoneCall Meeting SiteVisit WhatsApp Email Other",
};
export type Fields = Record<string, string>;
export type Action = { title: string; run: () => Promise<void> };
export const Context = createContext<{
  stats: Stats;
  request: Request;
  readOnly: boolean;
  revision: number;
  open: (id: string) => void;
  refresh: () => void;
  confirm: (a: Action) => void;
  back: () => void;
} | null>(null);
export const useWorkspace = () => useContext(Context)!;
export const pretty = (v: string) => v.replace(/([a-z])([A-Z])/g, "$1 $2");
export const when = (v: string) =>
  new Date(v).toLocaleString("en-IN", {
    timeZone: "Asia/Kolkata",
    day: "numeric",
    month: "short",
    year: "numeric",
    hour: "numeric",
    minute: "2-digit",
  }) + " IST";
export const money = (v?: string) =>
  v
    ? "₹" +
      v.split(".")[0].replace(/(\d)(?=(\d\d)+\d$)/g, "$1,") +
      (v.includes(".") ? "." + v.split(".")[1] : "")
    : "—";
const translations: Fields = {
  Customers: "வாடிக்கையாளர்கள்",
  Overview: "கண்ணோட்டம்",
  "Follow-ups": "தொடர்புகள்",
  "Add customer": "வாடிக்கையாளரைச் சேர்",
  "Save customer": "சேமி",
  Cancel: "ரத்து செய்",
  Today: "இன்று",
  Upcoming: "வரவிருப்பவை",
  Completed: "முடிந்தவை",
  Overdue: "தாமதம்",
  "Full name *": "முழுப் பெயர் *",
  "Phone number *": "தொலைபேசி எண் *",
  Search: "தேடு",
  Status: "நிலை",
  Back: "பின்செல்",
  Next: "அடுத்து",
  Previous: "முந்தைய",
  Refresh: "புதுப்பி",
  Edit: "திருத்து",
  Retry: "மீண்டும் முயற்சி",
  "Location *": "இடம் *",
  "Property requirements": "சொத்து தேவைகள்",
  "Add requirement": "தேவையைச் சேர்",
  Activity: "செயல்பாடு",
  Save: "சேமி",
  New: "புதியது",
  "Schedule follow-up": "தொடர்பைத் திட்டமிடு",
};
export function useT() {
  const lang = usePreferences((s) => s.language);
  return (v: string) => (lang === "ta" ? (translations[v] ?? v) : v);
}
export const styles = StyleSheet.create({
  row: { flexDirection: "row", gap: 9, flexWrap: "wrap", alignItems: "center" },
  stack: { gap: 14 },
  field: { flexGrow: 1, flexBasis: 222, minWidth: 0, gap: 5 },
  input: {
    backgroundColor: c.surface,
    borderColor: "#CDC7DF",
    borderWidth: 1,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 10,
    minHeight: 46,
    color: c.ink,
    fontSize: 15,
  },
  overlay: {
    flex: 1,
    backgroundColor: "#201B3366",
    padding: 16,
    alignItems: "center",
    justifyContent: "center",
  },
  sheet: {
    padding: 20,
    borderRadius: 18,
    backgroundColor: c.surface,
    maxHeight: "85%",
    maxWidth: 500,
    width: "100%",
    gap: 15,
  },
  muted: { color: c.muted },
  badge: {
    borderRadius: 10,
    paddingHorizontal: 10,
    paddingVertical: 5,
    backgroundColor: c.secondary,
    color: c.dark,
    fontWeight: "600",
  },
});
export function Btn({
  label,
  go,
  main = false,
}: {
  label: string;
  go: () => void;
  main?: boolean;
}) {
  const t = useT();
  return <AppButton light={!main} label={t(label)} onPress={go} />;
}
export function Row({ children }: { children: ReactNode }) {
  return <View style={styles.row}>{children}</View>;
}
export function Panel({
  title,
  children,
}: {
  title: string;
  children: ReactNode;
}) {
  const t = useT();
  return (
    <AppCard style={styles.stack}>
      <Text variant="heading">{t(title)}</Text>
      {children}
    </AppCard>
  );
}
export function Sheet({
  title,
  children,
  close,
}: {
  title: string;
  children: ReactNode;
  close: () => void;
}) {
  return (
    <Modal transparent animationType="fade" onRequestClose={close}>
      <View style={styles.overlay}>
        <View style={styles.sheet}>
          <Text variant="heading">{title}</Text>
          {children}
          <Btn label="Cancel" go={close} />
        </View>
      </View>
    </Modal>
  );
}
export function Field({
  label,
  value = "",
  set,
  choices,
  hint,
  multi = false,
}: {
  label: string;
  value?: string;
  set: (v: string) => void;
  choices?: string | Fields;
  hint?: string;
  multi?: boolean;
}) {
  const [show, select] = useState(false);
  const t = useT();
  const opts =
    typeof choices === "string"
      ? Object.fromEntries(choices.split(" ").map((x) => [x, pretty(x)]))
      : choices;
  return (
    <View style={styles.field}>
      <Text variant="small" style={styles.muted}>
        {t(label)}
      </Text>
      {opts ? (
        <>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={t(label)}
            style={[styles.input, styles.row]}
            onPress={() => select(true)}
          >
            <Text style={{ flex: 1 }}>{t(opts[value] ?? "Select")}</Text>
            <ChevronDown size={17} color={c.primary} />
          </Pressable>
          {show && (
            <Sheet title={t(label)} close={() => select(false)}>
              <ScrollView>
                {Object.entries(opts).map(([k, name]) => (
                  <Pressable
                    key={k}
                    accessibilityRole="button"
                    onPress={() => {
                      set(k);
                      select(false);
                    }}
                    style={[styles.row, { paddingVertical: 13 }]}
                  >
                    <Text style={{ flex: 1 }}>{t(name)}</Text>
                    {value === k && <Check size={18} color={c.primary} />}
                  </Pressable>
                ))}
              </ScrollView>
            </Sheet>
          )}
        </>
      ) : (
        <TextInput
          style={[styles.input, multi && { minHeight: 90 }]}
          placeholder={hint}
          placeholderTextColor={c.muted}
          multiline={multi}
          accessibilityLabel={t(label)}
          value={value}
          onChangeText={set}
        />
      )}
    </View>
  );
}
export function Load({
  failed,
  retry,
}: {
  failed?: boolean;
  retry: () => void;
}) {
  return (
    <Panel title={failed ? "Could not load CRM data" : "Loading…"}>
      {failed && <Btn label="Retry" go={retry} />}
    </Panel>
  );
}
export function List<T extends { id: string }>({
  path,
  filters = {},
  render,
}: {
  path: string;
  filters?: Fields;
  render: (v: T) => ReactNode;
}) {
  const [page, set] = useState(1);
  const { request, revision } = useWorkspace();
  const result = useRead<Page<T>>(
    request,
    path + query(filters, page),
    revision,
  );
  if (!result.data) return <Load {...result} />;
  const { items, total } = result.data;
  return (
    <View style={styles.stack}>
      {items.length ? (
        items.map((v) => <View key={v.id}>{render(v)}</View>)
      ) : (
        <Text style={styles.muted}>No records found.</Text>
      )}
      <Row>
        {page > 1 && <Btn label="Previous" go={() => set(page - 1)} />}
        <Text variant="small">
          {total
            ? (page - 1) * 10 +
              1 +
              "–" +
              Math.min(total, page * 10) +
              " of " +
              total
            : "0 results"}
        </Text>
        {page * 10 < total && <Btn label="Next" go={() => set(page + 1)} />}
      </Row>
    </View>
  );
}
