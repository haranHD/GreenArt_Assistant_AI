# Stage 05 CRM

## Local use

Start the [API and web app](backend-setup.md). Sign in with a provisioned identity and select a workspace. New organizations have no subscription. An authorized local operator can use the [development CLI](subscriptions.md) to publish approved terms including CRM and grant them to that organization's UUID. Use the organization route ID from the authenticated organizations list. No automatic plans or customer records are created.

For a disposable demonstration use the isolated browser test in the setup guide. With the normal API stopped, build Debug in backend, export the web app targeting 127.0.0.1 port 5080 and run the browser script. Never point the test runner at development. Tests leave fixtures in greenart_business_ai_tests.

## Storage and ownership

InitialCrmFoundation adds Customers, CustomerRequirements, CustomerFollowUps and CustomerActivities. Each UUID row belongs to one organization. Composite tenant keys constrain parent and assignee references. The alternate key on OrganizationMembers supports these references. Restrictive deletes protect history. Customers and requirements are archived. A UUID version protects each editable row. Return the current version on updates, transition requests and removals. Reload after CONCURRENCY_CONFLICT.

Owners and Managers see organization customers, manage details and requirements, assign active members, record notes, manage follow-ups and see team counts. Only Owners can archive, browse archives or restore. Sales representatives create for themselves, see and edit assigned current customers, manage their own follow-ups on those customers and view scoped counts. Deactivated employees lose access. Management can reassign their work. Duplicate warnings cover accessible current customers only, including alternate numbers. Enter a 10-digit Indian phone or an international number with a country prefix. A shared contact can be confirmed explicitly.

All operations recheck active identity, organization membership and CRM allowance. Previously included expired plans allow scoped reads. Missing, suspended, pending, cancelled or excluded access is denied. One successful creation costs one unit against the configured period. Exhaustion blocks creation only. There are no archive refunds. Creation, usage and activities commit in one transaction under the organization lock.

## API

Prefix all paths with `/api/v1/business/organizations/{organizationId}/crm`. Here C means `/customers/{id}`.

| Method        | Path                                                   | Purpose                                       |
| ------------- | ------------------------------------------------------ | --------------------------------------------- |
| GET           | /dashboard                                             | Scoped totals, member choices and server time |
| GET, POST     | /customers                                             | List or create                                |
| POST          | /customers/check-duplicates                            | Phone match with optional excludeId           |
| GET, PATCH    | C                                                      | Details or update contact fields              |
| PATCH         | C/assignment                                           | Change assignedMemberId                       |
| POST          | C/archive, C/restore                                   | Archive or restore                            |
| GET, POST     | C/requirements                                         | List or add requirements                      |
| PATCH, DELETE | C/requirements/{key}                                   | Edit or archive with version in JSON body     |
| GET           | /follow-ups                                            | Scoped schedule                               |
| GET, POST     | C/follow-ups                                           | List or schedule                              |
| PATCH         | C/follow-ups/{key}                                     | Reschedule or update                          |
| POST          | C/follow-ups/{key}/complete, C/follow-ups/{key}/cancel | Finish pending task                           |
| GET           | C/activities                                           | Newest activity first                         |
| POST          | C/activities/notes                                     | Append a text note                            |

Send a fresh operationId UUID per creation, a customer object with fullName, phoneNumber and status, optional assignedMemberId and optional requirements array. Keep the operation ID and payload stable across retries. On DUPLICATE_CUSTOMER_WARNING review the contact and set customer.confirmDuplicate if appropriate. PATCH accepts the complete editable section, including version. Omitted optional fields in that section clear their previous values. See Features/Crm/Contracts.cs for DTOs. A 401 ends the session, a 403 indicates access restrictions, hidden customers return 404 and conflicts use 409. Read the ProblemDetails code field.

List responses have items and total. Use page from 1, pageSize from 1 to 100 (default 20). Customer filters support search, status, memberId, propertyType, transactionType, location, minBudget, maxBudget and archived. Sort by fullName, createdAt or updatedAt with direction asc or desc. Follow-up filters support search, memberId, status for follow-up type, and view values all, today, upcoming, overdue or completed.

## Customer lifecycle

New, Contacted, Interested, SiteVisitScheduled and Negotiation are open statuses. Inactive pauses work. ClosedWon and ClosedLost are final outcomes. Open stages can be skipped or revisited. Only management can move a closed customer to another status. The dashboard counts non-archived accessible records, New by status and ClosedWon as closed deals. Activity tracks key events and manual notes without automatic contact snapshots. There are no activity edit or delete routes.

Requirements support Buy, Sell, Rent and Lease. Budget is INR with up to two decimal places. Area supports four decimal places in SquareFeet, Cent, Acre or SquareMeter. Either bound may be omitted. Decimal values travel as strings to avoid rounding. No marketplace dependency exists.

## Follow-ups

Schedule a future date with an explicit UTC offset. Storage uses UTC. The UI accepts YYYY-MM-DD HH:mm in Asia/Kolkata. Today covers pending tasks in that local calendar day, upcoming includes pending tasks from now and overdue means pending before server time. Today can overlap either category. Completed and Cancelled are terminal. Confirm pending transfers or cancellations with confirm set to true. Reassignment with pending tasks requires an employee. Restore never reopens cancelled tasks. WhatsApp and email are manual reminders only.

## Integration boundaries

The CRM view uses the host session, cancels stale requests, keeps customer data in memory and resets on organization changes. The existing Tamil preference has partial translations. Retain query-string redaction for search in any future proxy or analytics tooling. Never store access tokens or customer records in client preferences.

Future AI handlers must resolve the authenticated actor and selected organization and pass through CrmService.Run and its resource-scoped operations. Do not let model output grant roles, override assignments, skip quota checks or execute arbitrary database queries. No AI, lead pipeline, messaging jobs or checkout are included.
