# Architecture

The single ASP.NET Core 10 API under backend uses EF Core with Npgsql. InfrastructureController only reports process health, database readiness and application metadata. Program.cs configures CORS, logging, ProblemDetails and development OpenAPI. Add feature folders only when implementing approved business operations.

On workspace mount, useBackendStatus checks the configured server using the shared fetch client. BusinessProvider exposes the result independently of the overview service. Identity and membership APIs are separate from the unimplemented business overview service.

The standalone business route supplies the provider and renders Workspace around an Expo Router slot. Feature screens have no router imports. The page registry supplies labels, icons and paths. The first five entries form mobile navigation. At 1024 logical pixels the workspace shows a sidebar. Cards wrap independently.

A feature requests overview data through WithOverview. It handles loading, failures and retries. Without a service, screens display disconnected states. Ad cost per lead uses campaign spend divided by attributed leads. The summary uses a text template.

Zustand persists only the language preference. No secrets are persisted. Add feature stores only for state shared across screens. Keep localized navigation in the dictionary and expand it for full Tamil content before release.

Theme tokens define primary violet for actions and icons, royal violet for emphasis and pressed states, and pale violet for navigation selection. Status colors retain separate meanings.

## Local identity and organization scope

The standalone route owns one in-memory session. The shared client sends bearer credentials only on authenticated requests. The session hook passes identity, memberships, selected organization, role, error and busy state through BusinessProvider. Selecting a workspace verifies the detail endpoint, drops team state and remounts the workspace under the organization ID. Stale responses are discarded on cancellation. Sign-out clears local data immediately and requests server revocation. If offline, server tokens survive until expiry or API restart. A 401 clears the session. A 403 requires a fresh sign-in.

BusinessUsers uses a UUID, display name, optional email and unique external provider/subject. Organizations uses a UUID, name and one of IndividualAgent, RealEstateAgency, BuilderDeveloper or Other. OrganizationMembers links these with restricted foreign keys and a unique organization/user pair. Each row tracks active state and UTC creation/update timestamps. Organization creation saves its first owner in one transaction.

| Operation                       | Owner | Manager | SalesRepresentative |
| ------------------------------- | ----- | ------- | ------------------- |
| Read organization               | Yes   | Yes     | Yes                 |
| List team                       | Yes   | Yes     | No                  |
| Edit organization or membership | Yes   | No      | No                  |

Every active business user can create an independent organization. Policies AuthenticatedBusinessUser, ActiveOrganizationMember, OrganizationOwner and OrganizationManagerOrOwner resolve identity and membership from the database on each request. Owner writes lock the organization row and recheck owner status. The last active owner cannot be demoted or deactivated. Future account deactivation must protect every affected organization in consistent lock order. Direct administrative SQL bypasses application policies.

Under /api/v1/business the endpoints are:

- POST and DELETE /development/session for local authentication and logout.
- GET /me for the authenticated user and memberships.
- GET and POST /organizations for listing and atomic creation.
- GET and PATCH /organizations/{organizationId} for authorized details and edits (name and businessType).
- GET and POST /organizations/{organizationId}/members for listing and adding by userId and role.
- PATCH and DELETE /organizations/{organizationId}/members/{memberId} for role or isActive changes and soft removal.

A client ID selects a resource. Always authorize the route organization, filter queries by its verified ID and the requested resource ID, and derive ownership server-side. Use the OrganizationContext.Team query pattern for future features. Recheck authority inside write transactions. The CRM service scopes every customer query to the verified organization and employee access. No global mutable tenant state or payment rights are provided.

## Organization subscriptions

The [subscription module](subscriptions.md) owns versioned terms and usage. Team writes and quota consumption serialize on the organization row. Future modules must authorize each resource before consuming a benefit.

## CRM

[CRM](crm.md) is one scoped service split across customer, requirement, activity and follow-up files. Its request boundary validates membership and CRM access. Mutations lock the organization before rechecking authority, then commit history, customer data and any quota event together. PostgreSQL enforces tenant relationships with composite foreign keys.
