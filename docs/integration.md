# Integrating with GreenArt Properties

1. Align the host Expo and React Native dependencies, merge the source alias from tsconfig or rewrite imports, and mount the feature screens under the host business menu. Reuse Workspace and replace the standalone route adapter.
2. Supply BusinessProvider with the authenticated BusinessUser, current Organization, permitted page IDs, verified Subscription, API base URL and an asynchronous getAccessToken callback backed by the host session.
3. Map current and navigate to host routes. Map onExit to the parent menu. Remount the provider subtree with a key derived from user and organization IDs on account changes to clear previous overview state.
4. When an overview endpoint exists, implement BusinessService.getOverview using createApiClient with the host URL and token provider. Pass that service in place of null. Keep token refresh, sign-out and credential storage in the host.
5. Verify server authorization, tenant isolation and billing entitlements for every operation. Page permissions only affect presentation. The overview currently assumes a shared permission scope for dashboard metrics.

Future billing can use eligible web or platform payment channels with centralized backend verification. No billing SDK is included.

Keep the standalone .NET 10 service behind its HTTP contract. Directly loading its assemblies into a .NET 8 process requires framework alignment. In a future stage validate the host token signature, issuer, audience and lifetime on the server. Resolve membership and entitlements from trusted sources and scope every organization-owned query and write to the authorized organization. Pass the resulting identity to features through a provider-independent interface. Keep infrastructure probes public and protect each future business operation by default.
