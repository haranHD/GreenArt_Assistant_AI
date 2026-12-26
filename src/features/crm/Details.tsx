import { useState } from "react";
import { AppText as Text, AppCard } from "@/components/ui";
import {
  type Customer,
  type Requirement,
  type Follow,
  type Activity,
  useRead,
} from "@/services/crm";
import {
  Panel,
  Row,
  Btn,
  Field,
  List,
  Load,
  styles,
  pretty,
  when,
  money,
  useWorkspace,
} from "./Controls";
import { CustomerForm, FollowForm, NoteForm, RequirementForm } from "./Forms";
import { c } from "@/theme";
export function Task({ task: f, edit }: { task: Follow; edit?: () => void }) {
  const { stats, readOnly, open, confirm, request } = useWorkspace();
  function action(op: string) {
    confirm({
      title:
        op === "complete"
          ? "Mark follow-up completed?"
          : "Cancel this follow-up?",
      run: async () => {
        await request(
          "/customers/" + f.customerId + "/follow-ups/" + f.id + "/" + op,
          "POST",
          { version: f.version },
        );
      },
    });
  }
  return (
    <AppCard style={styles.stack}>
      <Row>
        <Text
          style={[
            styles.badge,
            f.overdue && { color: c.error, backgroundColor: "#FFECEF" },
          ]}
        >
          {f.overdue ? "Overdue" : f.status}
        </Text>
        <Text>{pretty(f.followUpType)}</Text>
      </Row>
      <Text variant="heading">{f.title}</Text>
      <Text>
        {f.fullName} · {when(f.scheduledAt)}
      </Text>
      <Text style={styles.muted}>
        {stats.team.find((x) => x.id === f.assignedMemberId)?.displayName}
      </Text>
      {!!f.description && <Text>{f.description}</Text>}
      <Row>
        {!edit && <Btn label="View customer" go={() => open(f.customerId)} />}
        {!readOnly && f.status === "Pending" && (
          <>
            <Btn main label="Complete" go={() => action("complete")} />
            {edit && <Btn label="Reschedule" go={edit} />}
            <Btn label="Cancel follow-up" go={() => action("cancel")} />
          </>
        )}
      </Row>
    </AppCard>
  );
}
export function Details({ id }: { id: string }) {
  const ctx = useWorkspace();
  const data = useRead<Customer>(ctx.request, "/customers/" + id, ctx.revision);
  return data.data ? (
    <RecordView customer={data.data} />
  ) : (
    <>
      <Btn label="Back" go={ctx.back} />
      <Load {...data} />
    </>
  );
}
function RecordView({ customer: x }: { customer: Customer }) {
  const { stats, request, confirm, readOnly, back } = useWorkspace();
  const [mode, set] = useState(""),
    [r, req] = useState<Requirement>(),
    [f, task] = useState<Follow>();
  const [employee, assign] = useState(x.assignedMemberId ?? "");
  const base = "/customers/" + x.id;
  const close = () => set("");
  const edit = !readOnly && !x.archivedAt;
  if (mode === "edit") return <CustomerForm close={close} record={x} />;
  if (mode === "note") return <NoteForm id={x.id} close={close} />;
  if (mode === "req")
    return <RequirementForm customer={x} record={r} close={close} />;
  if (mode === "task")
    return <FollowForm customer={x} record={f} close={close} />;
  const archive = x.archivedAt ? "restore" : "archive";
  return (
    <>
      <Row>
        <Btn label="Back" go={back} />
        {edit && (
          <>
            <Btn main label="Edit" go={() => set("edit")} />
            <Btn label="Record interaction" go={() => set("note")} />
          </>
        )}
        {!readOnly && stats.role === "Owner" && (
          <Btn
            label={x.archivedAt ? "Restore" : "Archive"}
            go={() =>
              confirm({
                title: x.archivedAt
                  ? "Restore customer without reopening cancelled tasks?"
                  : "Archive customer and cancel pending follow-ups?",
                run: async () => {
                  await request(base + "/" + archive, "POST", {
                    version: x.version,
                    confirm: true,
                  });
                  back();
                },
              })
            }
          />
        )}
      </Row>
      <Panel title={x.fullName}>
        <Row>
          <Text style={styles.badge}>
            {x.archivedAt ? "Archived" : pretty(x.status)}
          </Text>
          <Text>{x.phoneNumber}</Text>
          {!!x.alternatePhoneNumber && <Text>{x.alternatePhoneNumber}</Text>}
        </Row>
        {[x.email, x.address, x.preferredLanguage, x.customerSource].map(
          (v, i) =>
            v ? (
              <Text key={i}>
                {["Email", "Address", "Language", "Source"][i]} · {v}
              </Text>
            ) : null,
        )}
        <Text>
          Assigned to ·{" "}
          {stats.team.find((m) => m.id === x.assignedMemberId)?.displayName ??
            "Unassigned"}
        </Text>
        {edit && stats.role !== "SalesRepresentative" && (
          <Row>
            <Field
              label="Assign employee"
              choices={{
                "": "Unassigned",
                ...Object.fromEntries(
                  stats.team
                    .filter((m) => m.active)
                    .map((m) => [m.id, m.displayName]),
                ),
              }}
              value={employee}
              set={assign}
            />
            {employee !== (x.assignedMemberId ?? "") && (
              <Btn
                label="Apply assignment"
                go={() =>
                  confirm({
                    title: "Change assignment and transfer pending follow-ups?",
                    run: async () => {
                      await request(base + "/assignment", "PATCH", {
                        version: x.version,
                        assignedMemberId: employee || null,
                        confirm: true,
                      });
                    },
                  })
                }
              />
            )}
          </Row>
        )}
      </Panel>
      <Panel title="Property requirements">
        {edit && (
          <Btn
            label="Add requirement"
            go={() => {
              req(undefined);
              set("req");
            }}
          />
        )}
        <List<Requirement>
          path={base + "/requirements"}
          render={(v) => (
            <AppCard style={styles.stack}>
              <Text variant="heading">
                {v.transactionType} · {pretty(v.propertyType)}
              </Text>
              <Text>{v.preferredLocation}</Text>
              <Text>
                Budget · {money(v.minimumBudget)} – {money(v.maximumBudget)}
              </Text>
              {(v.minimumArea || v.maximumArea) && (
                <Text>
                  Area · {v.minimumArea ?? "—"} – {v.maximumArea ?? "—"}{" "}
                  {pretty(v.areaUnit ?? "")}
                </Text>
              )}
              {!!v.notes && <Text>{v.notes}</Text>}
              {edit && (
                <Row>
                  <Btn
                    label="Edit requirement"
                    go={() => {
                      req(v);
                      set("req");
                    }}
                  />
                  <Btn
                    label="Remove"
                    go={() =>
                      confirm({
                        title: "Remove this property requirement?",
                        run: async () => {
                          await request(
                            base + "/requirements/" + v.id,
                            "DELETE",
                            { version: v.version },
                          );
                        },
                      })
                    }
                  />
                </Row>
              )}
            </AppCard>
          )}
        />
      </Panel>
      <Panel title="Follow-ups">
        {edit && (
          <Btn
            label="Schedule follow-up"
            go={() => {
              task(undefined);
              set("task");
            }}
          />
        )}
        <List<Follow>
          path={base + "/follow-ups"}
          render={(v) => (
            <Task
              task={v}
              edit={() => {
                task(v);
                set("task");
              }}
            />
          )}
        />
      </Panel>
      <Panel title="Activity">
        <List<Activity>
          path={base + "/activities"}
          render={(v) => (
            <AppCard
              style={{ gap: 6, borderLeftWidth: 3, borderLeftColor: c.primary }}
            >
              <Text variant="small" style={styles.muted}>
                {v.displayName} · {when(v.createdAt)} · {pretty(v.activityType)}
              </Text>
              <Text>{v.description}</Text>
            </AppCard>
          )}
        />
      </Panel>
    </>
  );
}
