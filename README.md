# GreenArt Business AI

Your entire real estate business. One intelligent workspace.

Standalone real estate workspace built with Expo SDK 58, React Native, strict TypeScript, Expo Router, StyleSheet, Lucide, Zustand and AsyncStorage. The .NET 10 API provides health checks and application metadata with PostgreSQL readiness. Unavailable metrics display a dash. Stage 03 supports local development identities, workspaces and team management. Stage 04 adds [organization subscriptions and entitlements](docs/subscriptions.md). Stage 05 adds [CRM](docs/crm.md) for entitled organizations. Other premium modules and billing remain unavailable.

## Backend

Follow the [backend setup guide](docs/backend-setup.md) for the local SDK, database, secrets and connectivity checks. With .NET 10 on PATH, run `dotnet run --project backend/GreenArt.BusinessAI.Api` from the repository root. Use `.env.example` as a template for the optional frontend `.env.local`. Offline mode provides workspace navigation. CRM requires the API.

For first sign-in, follow [development identity setup](docs/backend-setup.md#development-identity). Use your own display name. No account is created on startup.

## Run locally

Use Node.js and npm (tested with Node 26.15 and npm 11.21). From this directory run `npm ci`, then choose one command.

| Command           | Target                                                        |
| ----------------- | ------------------------------------------------------------- |
| `npm run web`     | Browser                                                       |
| `npm run android` | Connected Android device or running emulator with Android SDK |
| `npm run ios`     | iOS Simulator on macOS with Xcode                             |
| `npm start`       | Expo development server for a compatible client               |

Settings switches navigation labels between English and partial Tamil. This preference persists locally. Exit opens the standalone entry screen.

## Development

- `app/` mounts the standalone host and maps routes to screens.
- `src/features/` owns screen content. Shared layout, controls and feedback live under `src/components/`.
- `src/theme/` defines violet and royal violet tokens. Navigation metadata and translations live in config and localization.
- `src/hooks/` reads the service contract from the business provider. The standalone service is null. Domain types and Zustand state live under types and store.

See [architecture](docs/architecture.md) and [host integration](docs/integration.md).

## Verify

Run `npm run typecheck`, `npm run lint`, `npm run format:check`, `npx expo install --check` and `npx expo-doctor`.

Run `npx expo export --platform all` for web and native bundles. Run `npm test` after export with Microsoft Edge installed. The Playwright Core test starts a temporary loopback server, checks navigation, preferences and responsive widths, and writes screenshots under dist. Set BROWSER_CHANNEL to chrome to use installed Chrome instead. Native installation and testing require separate device tooling.
