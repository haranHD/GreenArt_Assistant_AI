# Stage 02 development guide

Use the .NET 10 SDK, PostgreSQL with psql (tested on 19.0), and the frontend prerequisites in the README. The SDK and database are independent of GreenArt Properties. No production connection is needed.

## This Windows workstation

Run in PowerShell under the Windows user who owns the local development installation.

```powershell
Set-Location D:\haran\learning\greenart-business-ai
$root = "$env:LOCALAPPDATA\GreenArtBusinessAI"
$env:DOTNET_ROOT = "$root\dotnet"
$env:Path = "$env:DOTNET_ROOT;$env:Path"
dotnet --list-sdks
$pg = 'C:\Program Files\PostgreSQL\19\bin'
& "$pg\pg_ctl.exe" -D "$root\pg19" status
if ($LASTEXITCODE -eq 3) {
  & "$pg\pg_ctl.exe" -D "$root\pg19" -l "$root\postgres.log" -o '-p 55433 -h 127.0.0.1' -w start
}
Set-Location backend
dotnet restore
dotnet tool restore
dotnet build
dotnet test
dotnet run --project GreenArt.BusinessAI.Api
```

The project uses the local launch profile and binds to 127.0.0.1 on port 5080. The separate cluster uses the installed PostgreSQL binaries and port 55433. It runs under the current Windows account without a new Windows service. After a restart run the status/start block again. Stop the API with Ctrl+C. Stop only this dedicated cluster with `& "$pg\pg_ctl.exe" -D "$root\pg19" -m smart -w stop` after clients disconnect.

The app role is greenart_business_user, a non-superuser that owns only the standalone database. The generated application password is in .NET User Secrets under greenart-business-ai-local-v1. User Secrets are for local development and stored unencrypted in your user profile. The separate cluster administrator is greenart_admin. Its generated password is protected with current-user Windows DPAPI in the local installation directory (admin.dpapi). Keep the entire directory private and outside source control.

## New workstation

Install the [Microsoft .NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [PostgreSQL](https://www.postgresql.org/download/) client and server or use an authorized development installation. Use a dedicated local cluster. In PowerShell, replace the port below if needed. From the backend directory run:

```powershell
psql -X -h 127.0.0.1 -p 55433 -U postgres -d postgres
```

Use your actual development administrator. Check the server version, roles and databases before creating anything. Only run creation commands for missing resources on the intended development server.

```sql
SELECT version();
SELECT rolname FROM pg_roles WHERE rolname = 'greenart_business_user';
SELECT datname FROM pg_database WHERE datname = 'greenart_business_ai';
CREATE ROLE greenart_business_user LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE;
\password greenart_business_user
CREATE DATABASE greenart_business_ai OWNER greenart_business_user;
REVOKE CONNECT ON DATABASE greenart_business_ai FROM PUBLIC;
\q
```

Set the connection through User Secrets. Use a strong, randomly generated URL-safe password at both prompts. Avoid including credentials in command history.

```powershell
$pw = Read-Host 'Application role password' -AsSecureString
$credential = [Net.NetworkCredential]::new('', $pw)
@{'ConnectionStrings:Business'="Host=127.0.0.1;Port=55433;Database=greenart_business_ai;Username=greenart_business_user;Password=$($credential.Password);Timeout=3"} | ConvertTo-Json | dotnet user-secrets set --project GreenArt.BusinessAI.Api
Remove-Variable credential,pw
```

Alternatively inject ConnectionStrings__Business from the environment. Never store it in Expo, Git or appsettings. Run the restore, build, test and run commands above. Missing credentials should leave liveness available and readiness unavailable.

## API checks

```powershell
Invoke-RestMethod http://127.0.0.1:5080/health/live
Invoke-RestMethod http://127.0.0.1:5080/health/ready
Invoke-RestMethod http://127.0.0.1:5080/api/v1/business/info
```

Expect Healthy, Ready and application metadata respectively. A 503 indicates a database availability issue. Check service status, port and credentials. Swagger is at http://127.0.0.1:5080/swagger in Development only. Production requires a configured HTTPS endpoint or trusted TLS termination, explicit host and CORS allowlists and externally supplied secrets. No deployment is configured.

## Expo connection

Copy .env.example to .env.local if absent. Set EXPO_PUBLIC_API_BASE_URL to the server origin without an API path. Restart Expo after changes. Public Expo variables must never contain secrets.

| Client                                           | Development origin     |
| ------------------------------------------------ | ---------------------- |
| Web on API machine                               | http://127.0.0.1:5080  |
| Android Studio emulator                          | http://10.0.2.2:5080   |
| iOS simulator on API Mac                         | http://127.0.0.1:5080  |
| Physical device or simulator on another computer | http://DEV-LAN-IP:5080 |

For an emulator add its host address to AllowedHosts. For a physical device use a trusted private network, replace DEV-LAN-IP with your computer's actual LAN IP, and restrict any firewall rule to your device. Never expose PostgreSQL to the LAN. For example, in backend:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:AllowedHosts='localhost;127.0.0.1;10.0.2.2;DEV-LAN-IP'
dotnet run --project GreenArt.BusinessAI.Api --no-launch-profile --urls 'http://127.0.0.1:5080;http://DEV-LAN-IP:5080'
```

Use trusted HTTPS if the client restricts cleartext traffic. Web CORS allows localhost and 127.0.0.1 on 8081 in development. Add exact origins via Cors__Origins__2 etc. Default production origins are empty.

In the project root run npm.cmd run web. Check the info and readiness requests in browser developer tools. No API URL means the check is skipped. Offline state never supplies business figures. Reload to recheck.

## Tests and migrations

Run `npx expo export --platform all` in the root with .env.local configured. Run `npm.cmd test` with the API stopped to test offline behavior. For a connected test, start the API with `$env:Cors__Origins__2='http://127.0.0.1:18081'` set in its shell. Run `$env:TEST_API_URL='http://127.0.0.1:5080'; npm.cmd test` in the frontend terminal with port 18081 free. The temporary browser server uses this origin to test real CORS and database readiness. Clear the test variables after use.

From backend:

```powershell
dotnet tool restore
dotnet ef dbcontext info --project GreenArt.BusinessAI.Api -- --environment Development
dotnet ef migrations list --no-connect --project GreenArt.BusinessAI.Api
```

There are no migrations or application tables in Stage 02. An online listing may log a missing __EFMigrationsHistory query before the first migration. Do not create that table manually. Once a future schema is approved, scaffold, review the SQL and apply only to the verified standalone database:

```powershell
dotnet ef migrations add InitialBusinessSchema -o Data/Migrations --project GreenArt.BusinessAI.Api
dotnet ef migrations script --project GreenArt.BusinessAI.Api
dotnet ef database update --project GreenArt.BusinessAI.Api -- --environment Development
```

The API never migrates or seeds on startup. See [host integration](integration.md) for future identity, membership and subscription validation.
