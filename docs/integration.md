# Integrating with GreenArt Properties

1. Align the host Expo and React Native dependencies, merge the source alias from tsconfig or rewrite imports, and mount the feature screens under the host business menu. Reuse Workspace and replace the standalone route adapter.
2. Supply BusinessProvider with the authenticated BusinessUser, current Organization, permitted page IDs, verified Subscription, API base URL and an asynchronous getAccessToken callback backed by the host session.
3. Map current and navigate to host routes. Map onExit to the parent menu. Remount the provider subtree with a key derived from user and organization IDs on account changes to clear previous overview state.
4. When an overview endpoint exists, implement BusinessService.getOverview using createApiClient with the host URL and token provider. Pass that service in place of null. Keep token refresh, sign-out and credential storage in the host.
5. Verify server authorization, tenant isolation and billing entitlements for every operation. Page permissions only affect presentation. The overview currently assumes a shared permission scope for dashboard metrics.

Future billing can use eligible web or platform payment channels with centralized backend verification. No billing SDK is included.

Keep the standalone .NET 10 service behind its HTTP contract. Directly loading its assemblies into a .NET 8 process requires framework alignment. In a future stage validate the host token signature, issuer, audience and lifetime on the server. Resolve membership and entitlements from trusted sources and scope every organization-owned query and write to the authorized organization. Pass the resulting identity to features through a provider-independent interface. Keep infrastructure probes public and protect each future business operation by default.

## Replacing standalone identity

Disable DevelopmentIdentity and replace the local authentication scheme with the verified host provider. Map its validated issuer/provider and stable subject into the provider and NameIdentifier claims used by AccessHandler. Account linking requires explicit verification. Never link by display name or email. The standalone host currently obtains its session from a local credential. An embedded host supplies its own getAccessToken and lifecycle, leaving organization policies on the server.

The API evaluates [organization subscriptions](subscriptions.md) after checking membership. Treat provider and screen state as display hints only. Discard old responses when switching organizations or sessions. No paid rights follow from development sign-in or Owner role. Future owners may administer billing, managers may supervise operational modules and representatives may access assigned records. Every AI action must pass the same server-side actor, tenant, resource, permission and entitlement checks. The model cannot override them.

## CRM host

Provide a verified user, organization, billing summary, token callback and API base URL. The standalone host clears the session on 401. The [CRM](crm.md) client aborts outstanding requests on unmount and resets forms and lists by user and organization. Keep sensitive results out of persistent stores. Future AI callers must enter the same scoped service with verified actor and tenant context.
