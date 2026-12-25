# Architecture

The single ASP.NET Core 10 API under backend uses EF Core with Npgsql. InfrastructureController only reports process health, database readiness and application metadata. Program.cs configures CORS, logging, ProblemDetails and development OpenAPI. Add feature folders only when implementing approved business operations.

On workspace mount, useBackendStatus checks the configured server using the shared fetch client. BusinessProvider exposes the result independently of the overview service. No endpoint currently supplies business data.

The standalone business route supplies the provider and renders Workspace around an Expo Router slot. Feature screens have no router imports. The page registry supplies labels, icons and paths. The first five entries form mobile navigation. At 1024 logical pixels the workspace shows a sidebar. Cards wrap independently.

A feature requests overview data through WithOverview. It handles loading, failures and retries. Without a service, screens display disconnected states. Ad cost per lead uses campaign spend divided by attributed leads. The summary uses a text template.

Zustand persists only the language preference. No secrets are persisted. Add feature stores only for state shared across screens. Keep localized navigation in the dictionary and expand it for full Tamil content before release.

Theme tokens define primary violet for actions and icons, royal violet for emphasis and pressed states, and pale violet for navigation selection. Status colors retain separate meanings.
