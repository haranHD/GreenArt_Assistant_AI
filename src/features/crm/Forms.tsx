import { useState, type ReactNode } from "react";
import { uuid } from "expo-modules-core";
import { AppText as Text } from "@/components/ui";
import { HttpError } from "@/services/apiClient";
import type { Customer, Follow, Requirement } from "@/services/crm";
import {
  useWorkspace,
  Panel,
  Field,
  Btn,
  Row,
  Sheet,
  options,
  styles,
  type Fields,
} from "./Controls";
import { c } from "@/theme";
export const explain = (e: unknown) => {
  const code = e instanceof HttpError ? e.code : undefined;
  const errors: Fields = {
    INVALID_PHONE:
      "Enter a valid phone number with country code or a 10-digit Indian number.",
    INVALID_EMAIL: "Check your email address.",
    REQUIRED_FIELD: "Complete the required fields.",
    INVALID_BUDGET_RANGE:
      "Check budget order and use up to two decimal places.",
    INVALID_AREA_RANGE: "Check area order and use up to four decimal places.",
    INVALID_SCHEDULE: "Choose a valid future date and time in IST.",
    CONCURRENCY_CONFLICT:
      "The record changed. Close this form and refresh before editing.",
    USAGE_LIMIT_REACHED: "Customer creation limit reached.",
    CRM_READ_ONLY: "Subscription expired. View only.",
    INVALID_REQUEST: "Check required fields and numeric values.",
    OPERATION_CONFLICT:
      "This request has already been processed. Refresh the list.",
  };
  return code
    ? (errors[code] ?? code.replaceAll("_", " "))
    : "Could not save. Check your connection and try again.";
};
function Save({
  save,
  label = "Save",
  close,
}: {
  save: (duplicate: boolean) => Promise<void>;
  label?: string;
  close: () => void;
}) {
  const [busy, set] = useState(false),
    [error, fail] = useState(""),
    [duplicate, warn] = useState(false);
  const { confirm } = useWorkspace();
  async function submit(yes = false) {
    if (busy) return;
    warn(false);
    set(true);
    fail("");
    try {
      await save(yes);
    } catch (e) {
      if (e instanceof HttpError && e.code === "DUPLICATE_CUSTOMER_WARNING")
        warn(true);
      else fail(explain(e));
    } finally {
      set(false);
    }
  }
  return (
    <>
      {error && (
        <Text accessibilityRole="alert" style={{ color: c.error }}>
          {error}
        </Text>
      )}
      {busy ? (
        <Text>Saving…</Text>
      ) : (
        <Row>
          <Btn label={label} main go={() => void submit()} />
          <Btn
            label="Cancel"
            go={() =>
              confirm({
                title: "Discard unsaved changes?",
                run: async () => close(),
              })
            }
          />
        </Row>
      )}
      {duplicate && (
        <Sheet
          title="This number matches an existing customer."
          close={() => warn(false)}
        >
          <Text>Save a separate customer only if this contact is shared.</Text>
          <Btn main label="Continue anyway" go={() => void submit(true)} />
        </Sheet>
      )}
    </>
  );
}
function input(v: Fields, set: (d: Fields) => void) {
  return function renderField(
    k: string,
    label: string,
    choices?: string | Fields,
    hint?: string,
    multi = false,
  ) {
    return (
      <Field
        key={k}
        label={label}
        value={v[k] ?? ""}
        set={(x) => set({ ...v, [k]: x })}
        choices={choices}
        hint={hint}
        multi={multi}
      />
    );
  };
}
function strings(obj?: object): Fields {
  return Object.fromEntries(
    Object.entries(obj ?? {}).filter(([, v]) => typeof v === "string"),
  );
}
function RequirementFields({
  v,
  set,
  children,
}: {
  v: Fields;
  set: (v: Fields) => void;
  children?: ReactNode;
}) {
  const f = input(v, set);
  return (
    <Panel title="Property requirements">
      <Row>
        {f("propertyType", "Property type", options.PropertyType)}
        {f("transactionType", "Transaction", options.TransactionType)}
        {f("preferredLocation", "Location *")}
      </Row>
      <Row>
        {f("minimumBudget", "Minimum budget (₹)")}
        {f("maximumBudget", "Maximum budget (₹)")}
      </Row>
      <Row>
        {f("minimumArea", "Minimum area")}
        {f("maximumArea", "Maximum area")}
        {f("areaUnit", "Area unit", options.AreaUnit)}
      </Row>
      <Row>{f("notes", "Notes", undefined, undefined, true)}</Row>
      {children}
    </Panel>
  );
}
const blank = {
  propertyType: "ResidentialLand",
  transactionType: "Buy",
  areaUnit: "SquareFeet",
};
const payload = (v: Fields) =>
  Object.fromEntries(
    [
      "propertyType",
      "transactionType",
      "preferredLocation",
      "minimumBudget",
      "maximumBudget",
      "minimumArea",
      "maximumArea",
      "areaUnit",
      "notes",
      "version",
    ].map((k) => [k, v[k]?.trim() || null]),
  );
export function RequirementForm({
  customer,
  record,
  close,
}: {
  customer: Customer;
  record?: Requirement;
  close: () => void;
}) {
  const [data, set] = useState<Fields>({ ...blank, ...strings(record) });
  const { request, refresh } = useWorkspace();
  return (
    <RequirementFields v={data} set={set}>
      <Save
        close={close}
        save={async () => {
          await request(
            "/customers/" +
              customer.id +
              "/requirements" +
              (record ? "/" + record.id : ""),
            record ? "PATCH" : "POST",
            payload(data),
          );
          refresh();
        }}
      />
    </RequirementFields>
  );
}
export function CustomerForm({
  record,
  close,
}: {
  record?: Customer;
  close: () => void;
}) {
  const { stats, request, open } = useWorkspace();
  const [operationId] = useState(() => uuid.v4());
  const [v, set] = useState<Fields>({ status: "New", ...strings(record) });
  const [requirements, change] = useState<Fields[]>([]);
  const f = input(v, set);
  const sales = stats.role === "SalesRepresentative";
  return (
    <>
      <Panel title={record ? "Edit customer" : "Add customer"}>
        <Row>
          {f("fullName", "Full name *")}
          {f("phoneNumber", "Phone number *", undefined, "+91")}
          {f("alternatePhoneNumber", "Alternate phone")}
        </Row>
        <Row>
          {f("email", "Email")}
          {f("preferredLanguage", "Preferred language")}
          {f("customerSource", "Customer source")}
        </Row>
        <Row>{f("address", "Address", undefined, undefined, true)}</Row>
        <Row>
          {!(sales && record?.status.startsWith("Closed")) &&
            f("status", "Status", options.Status)}
          {!sales &&
            !record &&
            f("assignedMemberId", "Assigned employee", {
              "": "Unassigned",
              ...Object.fromEntries(
                stats.team
                  .filter((m) => m.active)
                  .map((m) => [m.id, m.displayName]),
              ),
            })}
        </Row>
        {record && (
          <Text style={styles.muted}>
            Manage assignment and property requirements on the customer details
            screen.
          </Text>
        )}
      </Panel>
      {requirements.map((item, i) => (
        <RequirementFields
          key={i}
          v={item}
          set={(r) => change(requirements.map((x, j) => (i === j ? r : x)))}
        >
          <Btn
            label="Remove"
            go={() => change(requirements.filter((_, j) => j !== i))}
          />
        </RequirementFields>
      ))}
      {!record && requirements.length < 30 && (
        <Btn
          label="Add requirement"
          go={() => change([...requirements, blank])}
        />
      )}
      <Save
        label="Save customer"
        close={close}
        save={async (confirmDuplicate) => {
          const {
            fullName,
            phoneNumber,
            alternatePhoneNumber,
            email,
            preferredLanguage,
            customerSource,
            address,
            status,
            version,
          } = v;
          const customer = {
            fullName,
            phoneNumber,
            alternatePhoneNumber,
            email,
            preferredLanguage,
            customerSource,
            address,
            status,
            version,
            confirmDuplicate,
          };
          const saved = await request<Customer>(
            record ? "/customers/" + record.id : "/customers",
            record ? "PATCH" : "POST",
            record
              ? customer
              : {
                  customer,
                  operationId,
                  assignedMemberId: v.assignedMemberId || null,
                  requirements: requirements.map(payload),
                },
          );
          open(saved.id);
        }}
      />
    </>
  );
}
export function FollowForm({
  customer,
  record,
  close,
}: {
  customer: Customer;
  record?: Follow;
  close: () => void;
}) {
  const { request, stats, refresh } = useWorkspace();
  const [data, set] = useState<Fields>({
    followUpType: "PhoneCall",
    ...strings(record),
    assignedMemberId:
      record?.assignedMemberId ?? customer.assignedMemberId ?? stats.memberId,
    time: record
      ? new Date(Date.parse(record.scheduledAt) + 19800000)
          .toISOString()
          .slice(0, 16)
          .replace("T", " ")
      : "",
  });
  const f = input(data, set);
  return (
    <Panel title={record ? "Reschedule" : "Schedule follow-up"}>
      <Row>
        {f("title", "Title *")}
        {f("followUpType", "Type", options.FollowUpType)}
      </Row>
      <Row>
        {f("time", "Date and time (IST) *", undefined, "YYYY-MM-DD HH:mm")}
        {f(
          "assignedMemberId",
          "Employee",
          Object.fromEntries(
            stats.team
              .filter(
                (m) =>
                  m.active &&
                  (m.role !== "SalesRepresentative" ||
                    customer.assignedMemberId === m.id),
              )
              .map((m) => [m.id, m.displayName]),
          ),
        )}
      </Row>
      <Row>{f("description", "Description", undefined, undefined, true)}</Row>
      <Save
        close={close}
        save={async () => {
          const {
            title,
            followUpType,
            description,
            assignedMemberId,
            time,
            version,
          } = data;
          if (!/^\d{4}-\d\d-\d\d \d\d:\d\d$/.test(time))
            throw new HttpError(400, "INVALID_SCHEDULE");
          await request(
            "/customers/" +
              customer.id +
              "/follow-ups" +
              (record ? "/" + record.id : ""),
            record ? "PATCH" : "POST",
            {
              title,
              followUpType,
              description,
              assignedMemberId,
              version,
              scheduledAt: time.replace(" ", "T") + ":00+05:30",
            },
          );
          refresh();
        }}
      />
    </Panel>
  );
}
export function NoteForm({ id, close }: { id: string; close: () => void }) {
  const { request, refresh } = useWorkspace();
  const [text, set] = useState("");
  return (
    <Panel title="Record interaction">
      <Row>
        <Field label="Interaction note" multi value={text} set={set} />
      </Row>
      <Save
        close={close}
        save={async () => {
          await request("/customers/" + id + "/activities/notes", "POST", {
            text,
          });
          refresh();
        }}
      />
    </Panel>
  );
}
