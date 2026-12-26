import { useState } from "react";
import { View } from "react-native";
import {
  Users,
  CalendarClock,
  UserRoundPlus,
  Clock3,
  BadgeCheck,
  ContactRound,
} from "lucide-react-native";
import { ScreenContainer } from "@/components/layout";
import { AppText as Text, AppCard } from "@/components/ui";
import { useBusiness } from "@/integration/BusinessProvider";
import {
  useCrm,
  useRead,
  type Stats,
  type Customer,
  type Follow,
} from "@/services/crm";
import {
  Context,
  Panel,
  Row,
  Btn,
  List,
  Field,
  Load,
  Sheet,
  styles,
  useWorkspace,
  useT,
  pretty,
  options,
  type Action,
  type Fields,
} from "./Controls";
import { Details, Task } from "./Details";
import { CustomerForm, explain } from "./Forms";
import { c } from "@/theme";
export default function Screen() {
  const { organization, user, billing, apiBaseUrl } = useBusiness();
  const crm = (billing?.summary ?? billing?.refreshingSummary)?.features.find(
    (a) => a.featureKey === "CRM",
  );
  const readOnly = crm?.denial === "SUBSCRIPTION_EXPIRED";
  const limit = crm?.denial === "USAGE_LIMIT_REACHED";
  return (
    <ScreenContainer>
      {!organization || !apiBaseUrl || !user ? (
        <Panel title="CRM unavailable">
          <Text>Connect to a workspace to manage customers.</Text>
        </Panel>
      ) : crm?.included && (!crm.denial || readOnly || limit) ? (
        <Workspace
          key={organization.id + user.id + String(readOnly)}
          readOnly={readOnly}
          limit={limit}
        />
      ) : billing?.error ? (
        <Btn label="Retry" go={billing.refresh} />
      ) : null}
    </ScreenContainer>
  );
}
function Workspace({ readOnly, limit }: { readOnly: boolean; limit: boolean }) {
  const { billing } = useBusiness();
  const [revision, bump] = useState(0);
  const request = useCrm();
  const result = useRead<Stats>(request, "/dashboard", revision);
  const [page, set] = useState("Overview"),
    [action, ask] = useState<Action>(),
    [busy, wait] = useState(false),
    [error, fail] = useState("");
  const stats = result.data;
  function refresh() {
    bump((v) => v + 1);
  }
  function open(id: string) {
    if (page === "add") billing?.refresh();
    set(id);
    refresh();
  }
  function back() {
    set("Customers");
  }
  async function run() {
    if (!action || busy) return;
    wait(true);
    try {
      await action.run();
      ask(undefined);
      refresh();
    } catch (e) {
      fail(explain(e));
    } finally {
      wait(false);
    }
  }
  if (!stats) return <Load {...result} />;
  const tabs = ["Overview", "Customers", "Follow-ups"];
  return (
    <Context.Provider
      value={{
        revision,
        stats,
        request,
        readOnly,
        back,
        open,
        refresh,
        confirm: (a) => {
          fail("");
          ask(a);
        },
      }}
    >
      {(readOnly || limit) && (
        <Text style={styles.badge}>
          {readOnly
            ? "Subscription expired · View only"
            : "Customer creation limit reached. You can still manage existing records."}
        </Text>
      )}
      {tabs.includes(page) ? (
        <>
          <Row>
            {tabs.map((v) => (
              <Btn label={v} key={v} main={v === page} go={() => set(v)} />
            ))}
            <View style={{ flexGrow: 1 }} />
            <Btn label="Refresh" go={refresh} />
            {!readOnly && !limit && (
              <Btn main label="Add customer" go={() => set("add")} />
            )}
          </Row>
          {page === "Overview" ? (
            <Overview />
          ) : (
            <Directory key={page} tasks={page === "Follow-ups"} />
          )}
        </>
      ) : page === "add" ? (
        <CustomerForm close={back} />
      ) : (
        <Details id={page} />
      )}
      {action && (
        <Sheet
          title={action.title}
          close={() => {
            if (!busy) ask(undefined);
          }}
        >
          {!!error && <Text style={{ color: c.error }}>{error}</Text>}
          {busy ? (
            <Text>Saving…</Text>
          ) : (
            <Btn main label="Confirm" go={() => void run()} />
          )}
        </Sheet>
      )}
    </Context.Provider>
  );
}
function Overview() {
  const { stats: s } = useWorkspace();
  const cards = [
    ["Total customers", s.total, Users],
    ["Active customers", s.active, ContactRound],
    ["New customers", s.newCustomers, UserRoundPlus],
    ["Today's follow-ups", s.today, CalendarClock],
    ["Overdue", s.overdue, Clock3],
    ["Closed deals", s.closed, BadgeCheck],
  ] as const;
  return (
    <>
      <Row>
        {cards.map(([name, n, Icon]) => (
          <AppCard key={name} style={{ flexBasis: 265, flexGrow: 1, gap: 12 }}>
            <Row>
              <Icon
                size={20}
                color={name === "Overdue" && n ? c.error : c.primary}
              />
              <Text style={styles.muted}>{name}</Text>
            </Row>
            <Text variant="title" style={{ color: c.dark }}>
              {n}
            </Text>
          </AppCard>
        ))}
      </Row>
      <Panel title="Today's follow-ups">
        <List<Follow>
          path="/follow-ups"
          filters={{ view: "today" }}
          render={(x) => <Task task={x} />}
        />
      </Panel>
      <Panel title="Recent customers">
        <List<Customer>
          path="/customers"
          filters={{ sort: "createdAt" }}
          render={(x) => <Card x={x} />}
        />
      </Panel>
    </>
  );
}
function Card({ x }: { x: Customer }) {
  const { open, stats } = useWorkspace();
  return (
    <AppCard style={styles.stack}>
      <Row>
        <View style={{ flexGrow: 1, flexBasis: 200, gap: 6 }}>
          <Text variant="heading">{x.fullName}</Text>
          <Text>{x.phoneNumber}</Text>
          <Text style={styles.muted}>
            {stats.team.find((m) => m.id === x.assignedMemberId)?.displayName ??
              "Unassigned"}
          </Text>
        </View>
        <Text style={styles.badge}>
          {x.archivedAt ? "Archived" : pretty(x.status)}
        </Text>
        <Btn label="View customer" go={() => open(x.id)} />
      </Row>
    </AppCard>
  );
}
function Directory({ tasks }: { tasks: boolean }) {
  const { stats } = useWorkspace();
  const t = useT();
  const [draft, change] = useState<Fields>({}),
    [filters, set] = useState<Fields>({}),
    [view, tab] = useState("today");
  const field = (key: string, label: string, choices?: Fields) => (
    <Field
      label={label}
      choices={choices}
      value={draft[key]}
      set={(x) => change({ ...draft, [key]: x })}
    />
  );
  const all = (list: string) => ({
    "": "All",
    ...Object.fromEntries(list.split(" ").map((x) => [x, t(pretty(x))])),
  });
  const key = JSON.stringify(filters) + view;
  return (
    <>
      <Panel title={tasks ? "Follow-ups" : "Customers"}>
        {tasks && (
          <Row>
            {["Today", "Upcoming", "Overdue", "Completed"].map((n) => (
              <Btn
                key={n}
                label={n}
                main={view === n.toLowerCase()}
                go={() => tab(n.toLowerCase())}
              />
            ))}
          </Row>
        )}
        <Row>
          {field("search", "Search")}
          {field(
            "status",
            tasks ? "Type" : "Status",
            all(tasks ? options.FollowUpType : options.Status),
          )}
          {stats.role !== "SalesRepresentative" &&
            field("memberId", "Employee", {
              "": "All",
              ...Object.fromEntries(
                stats.team.map((m) => [m.id, m.displayName]),
              ),
            })}
        </Row>
        {!tasks && (
          <>
            <Row>
              {field(
                "propertyType",
                "Property type",
                all(options.PropertyType),
              )}
              {field(
                "transactionType",
                "Transaction",
                all(options.TransactionType),
              )}
              {field("location", "Location")}
            </Row>
            <Row>
              {field("minBudget", "Minimum budget (₹)")}
              {field("maxBudget", "Maximum budget (₹)")}
              {field("sort", "Sort by", {
                "": "Last updated",
                fullName: "Name",
                createdAt: "Created",
              })}
              {field("direction", "Order", {
                "": "Descending",
                asc: "Ascending",
              })}
              {stats.role === "Owner" &&
                field("archived", "Records", {
                  "": "Current",
                  true: "Archived",
                })}
            </Row>
          </>
        )}
        <Row>
          <Btn main label="Apply filters" go={() => set(draft)} />
          <Btn
            label="Reset"
            go={() => {
              change({});
              set({});
            }}
          />
        </Row>
      </Panel>
      {tasks ? (
        <List<Follow>
          key={key}
          path="/follow-ups"
          filters={{ ...filters, view }}
          render={(x) => <Task task={x} />}
        />
      ) : (
        <List<Customer>
          key={key}
          path="/customers"
          filters={filters}
          render={(x) => <Card x={x} />}
        />
      )}
    </>
  );
}
