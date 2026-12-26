import { reasons } from "@/services/subscriptions";
import { useState } from "react";
import { ScrollView, View, StyleSheet, ActivityIndicator } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { Building2 } from "lucide-react-native";
import { AppButton, AppCard, AppInput, AppText } from "@/components/ui";
import { c, g } from "@/theme";
import { roles, types, type Role, type Member } from "@/services/organizations";
import type { BusinessSession } from "@/hooks/useBusinessSession";

const roleName = (role: Role) =>
  role === "SalesRepresentative" ? "Sales Representative" : role;
function Choices({
  value,
  onChange,
}: {
  value: Role;
  onChange: (r: Role) => void;
}) {
  return (
    <View style={styles.row}>
      {roles.map((role) => (
        <AppButton
          key={role}
          label={roleName(role)}
          light={role !== value}
          onPress={() => onChange(role)}
        />
      ))}
    </View>
  );
}
function MemberCard({ member: m, s }: { member: Member; s: BusinessSession }) {
  const [confirm, setConfirm] = useState(false);
  const [role, setRole] = useState(m.role);
  return (
    <AppCard>
      <AppText variant="heading">{m.name}</AppText>
      <AppText>
        {roleName(m.role)} ·{" "}
        {m.isActive && m.userActive ? "Active" : "Inactive"}
      </AppText>
      {s.owner &&
        m.userActive &&
        (m.isActive ? (
          <>
            <Choices value={role} onChange={setRole} />
            {role !== m.role && (
              <AppButton
                label="Save role"
                onPress={() =>
                  s.showTeam({ method: "PATCH", id: m.id, body: { role } })
                }
              />
            )}
            {confirm ? (
              <>
                <AppText>Deactivate this membership?</AppText>
                <AppButton
                  label="Confirm removal"
                  onPress={() => s.showTeam({ method: "DELETE", id: m.id })}
                />
                <AppButton
                  light
                  label="Cancel"
                  onPress={() => setConfirm(false)}
                />
              </>
            ) : (
              <AppButton
                light
                label="Remove member"
                onPress={() => setConfirm(true)}
              />
            )}
          </>
        ) : s.billing.summary?.seatDenial === null ? (
          <AppButton
            label="Reactivate"
            onPress={() =>
              s.showTeam({
                method: "PATCH",
                id: m.id,
                body: { isActive: true },
              })
            }
          />
        ) : null)}
    </AppCard>
  );
}
function Team({ s }: { s: BusinessSession }) {
  const [userId, setUserId] = useState("");
  const [role, setRole] = useState<Role>("SalesRepresentative");
  return (
    <>
      <AppText variant="title">Team management</AppText>
      {s.owner && s.billing.summary && (
        <AppCard>
          <AppText variant="heading">Team seats</AppText>
          <AppText>
            {s.billing.summary.seatsUsed} active members
            {s.billing.summary.seatLimit != null
              ? " / " + s.billing.summary.seatLimit + " seats"
              : ""}
          </AppText>
          {s.billing.summary.seatDenial && (
            <AppText>{reasons[s.billing.summary.seatDenial]}</AppText>
          )}
          <AppButton light label="Refresh seats" onPress={s.billing.refresh} />
        </AppCard>
      )}
      {s.owner && s.billing.error && (
        <AppButton light label="Retry seat check" onPress={s.billing.refresh} />
      )}
      {s.owner && s.billing.summary?.seatDenial === null && (
        <AppCard>
          <AppText variant="heading">Add an existing user</AppText>
          <AppInput
            accessibilityLabel="Business user ID"
            value={userId}
            placeholder="Business user ID"
            onChangeText={setUserId}
            autoCapitalize="none"
          />
          <Choices value={role} onChange={setRole} />
          <AppButton
            label="Add member"
            onPress={() =>
              s.showTeam({
                method: "POST",
                body: { userId: userId.trim(), role },
              })
            }
          />
        </AppCard>
      )}
      {s.members.length === 0 && <AppText>No members available.</AppText>}
      {s.members.map((m) => (
        <MemberCard key={m.id + m.role + String(m.isActive)} member={m} s={s} />
      ))}
    </>
  );
}
function WorkspaceForm({ s }: { s: BusinessSession }) {
  const edit = s.panel === "edit" ? s.selected : null;
  const [name, setName] = useState(edit?.name ?? "");
  const [businessType, setType] = useState<keyof typeof types | undefined>(
    edit?.businessType,
  );
  const [invalid, setInvalid] = useState(false);
  return (
    <AppCard>
      <AppText variant="title">
        {edit ? "Edit organization" : "Create your business workspace"}
      </AppText>
      <AppText>Business name</AppText>
      <AppInput
        accessibilityLabel="Business name"
        placeholder="Enter your business name"
        value={name}
        onChangeText={setName}
        maxLength={150}
      />
      <AppText>Business type</AppText>
      {(Object.keys(types) as (keyof typeof types)[]).map((t) => (
        <AppButton
          key={t}
          label={types[t]}
          light={businessType !== t}
          onPress={() => setType(t)}
        />
      ))}
      {!edit && (
        <AppText variant="small">
          You will be the first owner of this workspace.
        </AppText>
      )}
      {invalid && (
        <AppText accessibilityRole="alert" style={styles.error}>
          Enter a name and choose a business type.
        </AppText>
      )}
      <AppButton
        label={edit ? "Save changes" : "Create Workspace"}
        onPress={() => {
          if (!name.trim() || !businessType) {
            setInvalid(true);
            return;
          }
          setInvalid(false);
          s.choose(edit?.id, { name: name.trim(), businessType });
        }}
      />
    </AppCard>
  );
}
export function WorkspaceAccess({
  s,
  offline,
}: {
  s: BusinessSession;
  offline: () => void;
}) {
  const [key, setKey] = useState("");
  return (
    <SafeAreaView style={styles.root}>
      <ScrollView
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={styles.container}
      >
        <View style={styles.row}>
          <Building2 color={c.primary} />
          <AppText variant="heading" style={{ color: c.dark }}>
            GreenArt Business AI
          </AppText>
        </View>
        {s.busy && (
          <ActivityIndicator
            accessibilityLabel="Loading workspace"
            color={c.primary}
          />
        )}
        {s.error && (
          <AppText accessibilityRole="alert" style={styles.error}>
            {s.error}
          </AppText>
        )}
        {!s.user ? (
          <AppCard>
            <AppText variant="title">Sign in to your workspace</AppText>
            <AppText>Enter your local development credential.</AppText>
            <AppInput
              accessibilityLabel="Development credential"
              secureTextEntry
              autoComplete="off"
              autoCapitalize="none"
              autoCorrect={false}
              value={key}
              onChangeText={setKey}
            />
            <AppButton
              label="Continue"
              onPress={() => {
                s.signIn(key.trim());
                setKey("");
              }}
            />
            <AppButton light label="View offline workspace" onPress={offline} />
          </AppCard>
        ) : s.panel === "team" ? (
          <Team s={s} />
        ) : s.panel === "select" ? (
          <>
            <AppText variant="title">Select your organization</AppText>
            {s.memberships.map((m) => (
              <AppCard key={m.id}>
                <AppText variant="heading">{m.name}</AppText>
                <AppText>
                  {types[m.businessType]} · {roleName(m.role)}
                </AppText>
                <AppButton
                  label={
                    m.id === s.selected?.id
                      ? "Current workspace"
                      : "Open " + m.name
                  }
                  light={m.id !== s.selected?.id}
                  onPress={() => s.choose(m.id)}
                />
              </AppCard>
            ))}
            <AppButton
              label="Create another workspace"
              onPress={() => s.open("create")}
            />
          </>
        ) : (
          <WorkspaceForm s={s} />
        )}
        {s.selected ? (
          <AppButton
            light
            label="Back to workspace"
            onPress={() => s.open("workspace")}
          />
        ) : s.panel === "create" && s.memberships.length > 0 ? (
          <AppButton
            light
            label="Back to selection"
            onPress={() => s.open("select")}
          />
        ) : null}
        {s.user && <AppButton light label="Sign out" onPress={s.signOut} />}
      </ScrollView>
    </SafeAreaView>
  );
}
export function OrganizationSettings({ s }: { s: BusinessSession }) {
  if (!s.selected || !s.user) return null;
  return (
    <>
      <AppText selectable>Business user ID · {s.user.id}</AppText>
      <AppText>
        {types[s.selected.businessType]} · {roleName(s.selected.role)}
      </AppText>
      {s.owner && (
        <AppButton label="Edit organization" onPress={() => s.open("edit")} />
      )}
      <AppButton light label="Switch organization" onPress={s.switcher} />
      <AppButton
        light
        label="Create another workspace"
        onPress={() => s.open("create")}
      />
      {s.team && (
        <AppButton light label="Manage team" onPress={() => s.showTeam()} />
      )}
      {s.busy && <ActivityIndicator color={c.primary} />}
      {s.error && <AppText style={styles.error}>{s.error}</AppText>}
      <AppButton light label="Sign out" onPress={s.signOut} />
    </>
  );
}
const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: c.bg },
  container: {
    flexGrow: 1,
    width: "100%",
    maxWidth: 560,
    alignSelf: "center",
    justifyContent: "center",
    gap: g.lg,
    padding: g.xl,
  },
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: g.sm,
    flexWrap: "wrap",
  },
  error: { color: c.error },
});
