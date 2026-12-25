# Integrating with GreenArt Properties

1. Align the host Expo and React Native dependencies, merge the source alias from tsconfig or rewrite imports, and mount the feature screens under the host business menu. Reuse Workspace and replace the standalone route adapter.
2. Supply BusinessProvider with the authenticated BusinessUser, current Organization, permitted page IDs, verified Subscription, API base URL and an asynchronous getAccessToken callback backed by the host session. Omit setDemoPlan to hide the simulator.
3. Map current and navigate to host routes. Map onExit to the parent menu. Remount the provider subtree with a key derived from user and organization IDs on account changes to clear previous overview state.
4. Implement BusinessService.getOverview using the host .NET 8 client and current token provider. Pass that service in place of demoService. Keep token refresh, sign-out and credential storage in the host.
5. Replace demo labels and illustrative content as each feature goes live. Verify server authorization, tenant isolation and billing entitlements for every operation. Page permissions and demo subscription controls only affect presentation. The overview currently assumes a shared permission scope for dashboard metrics.

Future billing can use eligible web or platform payment channels with centralized backend verification. No billing SDK is included.
