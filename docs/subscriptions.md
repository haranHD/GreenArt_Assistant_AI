# Stage 04 organization subscriptions

## Access and lifecycle

Each organization starts with its Owner and NoSubscription. A subscription references one published SubscriptionPlans version and its PlanEntitlements. Publish a new code and version under the same package key to change terms. PostgreSQL triggers freeze published benefits and terms. Retirement removes a plan from new sales while existing active terms continue.

Subscriptions can await activation or have a scheduled start (PendingActivation). Server UTC controls access from the inclusive start until the exclusive end three calendar months later, clamping to the last valid day. Expiry is computed on every check, without a worker. Suspension blocks access without extending time. Resume before expiry, or cancel immediately. Renewal creates a separate term after the last reserved term or immediately if it has ended. PostgreSQL excludes overlapping reserved periods. There is no automatic renewal, trial or grace period.

All active memberships count, including Owners. Adding or reactivating requires an active subscription and a free seat. The membership transaction locks the organization before checking. A downgrade or expiry preserves users and data. Deactivate excess members or increase capacity before adding anyone. Account and workspace administration remain available subject to role.

## API and future modules

All routes below use GET under /api/v1/business.

- Authenticated business users can read subscription-plans and subscription-plans/{planId} for published active versions.
- Active members can read organizations/{organizationId}/entitlements for their own access.
- Owners can read organizations/{organizationId}/subscription and its /usage and /history subpaths.

A 401 requires sign-in. Handle 403 access denials and 409 seat conflicts using the response code field. Refresh after switching organizations. The UI cannot grant rights.

Future handlers must authorize the actor, organization and specific resource. Owners and Managers may qualify for all features. Sales Representatives may qualify for AI_ASSISTANT, CRM and LEAD_MANAGEMENT. OCR, META_ADS, AUTOMATION and REPORTS are also defined. These keys enable no business operations on their own.

Use Entitlements.Consume with a stable operation ID for metered work. Under the organization lock the service rechecks membership and access, sums FeatureUsageEvents and records accepted consumption. Missing or disabled features deny access. Null limit and period indicate unlimited usage, zero allows none. CalendarMonth follows UTC month boundaries clipped to the term. SubscriptionTerm resets on renewal. Define failure compensation before integrating external work.

## Local administration

For repeatable verification use the [isolated browser test](backend-setup.md#isolated-verification). It creates test records only in greenart_business_ai_tests. No plan, price or subscription is seeded in development.

For intentional local grants, use a trusted Windows account in a separate PowerShell session from backend with the SDK on PATH and a Debug build. Configure the following once. Protect the Windows profile and User Secrets. A local operator controlling both configuration and database is trusted.

```powershell
$file = "$env:LOCALAPPDATA\GreenArtBusinessAI\subscriptions.dpapi"
if (Test-Path $file) { throw 'Already configured' }
$bytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
$key | ConvertTo-SecureString -AsPlainText -Force | ConvertFrom-SecureString | Set-Content $file
$digest = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($key))).Replace('-','')
dotnet user-secrets set SubscriptionAdmin:Digest $digest --project GreenArt.BusinessAI.Api
Remove-Variable key,bytes,digest
```

For each session use only the isolated local database on 127.0.0.1 port 55433. Close the shell after use.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:SubscriptionAdmin__Enabled = 'true'
$file = "$env:LOCALAPPDATA\GreenArtBusinessAI\subscriptions.dpapi"
$env:GREENART_SUBSCRIPTION_ADMIN = [Net.NetworkCredential]::new('',(Get-Content $file | ConvertTo-SecureString)).Password
dotnet run --project GreenArt.BusinessAI.Api --no-build -- subscriptions inspect <organization-guid>
```

Replace the placeholder before running. Substitute one of these operations for inspect and its arguments.

- plan-create <absolute-json-path> returns a draft ID. Supply code, packageKey, positive version, name, optional description, nonnegative integer priceMinorUnits, three uppercase letters for currency, maxTeamMembers of at least one and a features array. Each item requires featureKey and isEnabled. Supply usageLimit and usagePeriod together for quotas.
- plan-publish or plan-retire followed by a plan ID.
- pending, grant or renew followed by organization ID and plan ID.
- activate, suspend, resume, cancel or expire followed by organization ID and subscription ID. Expire shortens a development term for tests.

These are local grants only. Production ignores development grants and disables this CLI. No HTTP endpoint accepts payment or changes subscription state. Future billing must verify provider events server-side, deduplicate transactions and reconcile refunds and revocations. Review Apple and Google billing and linking requirements by storefront before enabling mobile purchases. No checkout or external payment links are provided.

## CRM usage

[CRM](crm.md) consumes one unit for each successful customer creation. A retry with the same operation ID and payload by the same authorized user returns the existing customer. A conflicting payload fails. Exhaustion blocks further creation. Reads, edits, follow-ups and archive operations consume nothing. Expiration permits scoped reads only for previously included CRM access. The service joins the caller transaction when present. The caller must roll it back on failure.
