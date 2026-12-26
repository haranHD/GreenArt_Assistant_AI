import { useSubscription } from "./useSubscription";
import { reasons } from "@/services/subscriptions";
import { useCallback, useEffect, useRef, useState } from "react";
import { HttpError } from "@/services/apiClient";
import {
  organizationApi,
  type Member,
  type MemberAction,
  type Membership,
  type Profile,
  type WorkspaceInfo,
} from "@/services/organizations";

type Panel = "workspace" | "select" | "create" | "edit" | "team";
type Session = Profile & {
  token: string;
  expiresAt: string;
  selected: Membership | null;
};
const expired = "Your session expired. Sign in again.";
export type BusinessSession = ReturnType<typeof useBusinessSession>;

export function useBusinessSession(url: string | null, goHome: () => void) {
  const [session, setSession] = useState<Session | null>(null);
  const [members, setMembers] = useState<Member[]>([]);
  const [panel, setPanel] = useState<Panel>("workspace");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const current = useRef<AbortController | null>(null);
  const selected = session?.selected;
  const owner = selected?.role === "Owner";
  const team = owner || selected?.role === "Manager";

  const clear = useCallback((message = "") => {
    current.current?.abort();
    current.current = null;
    setSession(null);
    setMembers([]);
    setPanel("workspace");
    setBusy(false);
    setError(message);
  }, []);
  const billing = useSubscription(url, session?.token, selected, clear);
  function signOut() {
    if (session && url)
      void organizationApi(url, session.token, new AbortController().signal)
        .logout()
        .catch(() => {});
    clear();
  }
  useEffect(() => () => current.current?.abort(), []);
  useEffect(() => {
    if (!session) return;
    const timer = setTimeout(
      () => clear(expired),
      Math.max(0, Date.parse(session.expiresAt) - Date.now()),
    );
    return () => clearTimeout(timer);
  }, [session, clear]);

  function open(next: Panel) {
    current.current?.abort();
    current.current = null;
    setMembers([]);
    setPanel(next);
    setError("");
    setBusy(false);
  }
  function run(
    work: (
      api: ReturnType<typeof organizationApi>,
      signal: AbortSignal,
    ) => Promise<void>,
  ) {
    if (!url || current.current) return;
    const task = new AbortController();
    current.current = task;
    setBusy(true);
    setError("");
    void work(
      organizationApi(url, session?.token ?? null, task.signal),
      task.signal,
    )
      .catch((e) => {
        if (task.signal.aborted) return;
        const status = e instanceof HttpError ? e.status : 0;
        if (e instanceof HttpError && e.code && reasons[e.code]) {
          setError(reasons[e.code]);
          billing.refresh();
          return;
        }
        if (status === 401 || status === 403) {
          clear(
            status === 403
              ? "Access changed. Sign in again."
              : session
                ? expired
                : "Invalid development credential.",
          );
          return;
        }
        setError(
          status === 409
            ? "Membership already exists or this change would remove the last owner."
            : status === 400
              ? "Check the submitted details and business user ID."
              : status === 429
                ? "Too many attempts. Try again in a minute."
                : status === 404
                  ? "The resource or local sign-in is unavailable."
                  : "Unable to reach the service. Please retry.",
        );
      })
      .finally(() => {
        if (current.current === task) {
          current.current = null;
          setBusy(false);
        }
      });
  }

  function signIn(key: string) {
    run(async (api, signal) => {
      const login = await api.login(key);
      const authenticated = organizationApi(url!, login.token, signal);
      const profile = await authenticated.me();
      const list = profile.memberships;
      const active =
        list.length === 1 ? await authenticated.select(list[0].id) : null;
      if (signal.aborted) return;
      setSession({ ...login, ...profile, selected: active });
      setPanel(active ? "workspace" : list.length ? "select" : "create");
      goHome();
    });
  }
  function choose(id?: string, input?: Omit<WorkspaceInfo, "id">) {
    if (!session) return;
    run(async (api, signal) => {
      if (id && input) await api.edit(id, input);
      const target = id ?? (await api.create(input!)).id;
      const profile = await api.me();
      const active = await api.select(target);
      if (signal.aborted) return;
      setSession({ ...session, ...profile, selected: active });
      setMembers([]);
      setPanel("workspace");
      goHome();
    });
  }
  function showTeam(action?: MemberAction) {
    if (!session || !selected || !team) return;
    run(async (api, signal) => {
      if (action) await api.update(selected.id, action);
      const active = await api.select(selected.id);
      const list =
        active.role === "SalesRepresentative"
          ? []
          : await api.members(active.id);
      if (signal.aborted) return;
      setSession({
        ...session,
        selected: active,
        memberships: session.memberships.map((m) =>
          m.id === active.id ? active : m,
        ),
      });
      setMembers(list);
      setPanel(active.role === "SalesRepresentative" ? "workspace" : "team");
    });
  }
  function switcher() {
    if (session)
      run(async (api, signal) => {
        const profile = await api.me();
        if (signal.aborted) return;
        setSession({
          ...session,
          ...profile,
          selected:
            profile.memberships.find((m) => m.id === selected?.id) ?? null,
        });
        setMembers([]);
        setPanel(profile.memberships.length ? "select" : "create");
      });
  }
  return {
    user: session?.user ?? null,
    selected: selected ?? null,
    memberships: session?.memberships ?? [],
    members,
    panel,
    billing,
    owner,
    team,
    error,
    busy,
    expire: () => clear(expired),
    signIn,
    signOut,
    choose,
    showTeam,
    open,
    switcher,
    getToken: async () => session?.token ?? null,
  };
}
