# Zytonaa Backend

ASP.NET Core 10 API with EF Core 10, SQL Server, username/password authentication, JWT access tokens and rotating HttpOnly refresh cookies. Supports Arabic/English content, multipart uploads and Live Editor. Password recovery by emailed OTP is restricted to the primary admin configured by `Admin:InitialEmail`; configure SMTP to deliver codes. Legacy OTP login routes remain unavailable.

## Local configuration

Run `dotnet tool restore`. Supply configuration through environment variables or .NET User Secrets for `src/Zytonaa.Api`:

- `ConnectionStrings__DefaultConnection`: an explicitly isolated SQL Server database.
- `Database__UseSqlite=false`: required for SQL Server acceptance; existing Development configuration otherwise selects SQLite.
- `Database__RunMigrationsOnStartup=true`: applies migrations and provisions the initial administrator. Production defaults to false; arrange migration/provisioning deliberately.
- `Jwt__SigningKey`: a fresh random secret of at least 32 UTF-8 bytes; never commit it. Configure issuer/audience consistently.
- `Admin__InitialEmail`, `Admin__InitialUsername`, `Admin__InitialPassword`: initial allowlisted administrator. Password: 12–128 characters; username: at most 100 characters without whitespace. Configure `Admin__AllowedEmails__0` etc. as appropriate. There is no default password.

The seeder sets a password only when the initial administrator has no password hash. It sets `MustChangePassword=true`; restarting does not overwrite an existing password. Email-only admins cannot use password login until provisioned.

Default launch profile: `http://localhost:5002`; Development Swagger: `/swagger`. Local Angular: `http://localhost:4200`. Use HTTPS outside local development. Refresh cookies are Secure outside Development and SameSite=Strict; cross-site deployment requires a deliberate cookie/origin design.

## Isolated Step 6 target

`scripts/Start-Step6Local.ps1` overrides the provider, connection, JWT settings and initial administrator to use only LocalDB instance `ZytonaaStep6Fresh`, database `ZytonaaStep6Fresh_Acceptance_20261210`, and reserved `example.invalid` email. Run it in a child shell:

```powershell
SqlLocalDB start ZytonaaStep6Fresh
dotnet tool restore
powershell -NoProfile -File scripts/Start-Step6Local.ps1 -Mode Migrate
powershell -NoProfile -File scripts/Start-Step6Local.ps1 -Mode Serve
```

Supply `STEP6_INITIAL_PASSWORD` through your environment for interactive tests; otherwise the script generates a password protected with Windows DPAPI in ignored `.step6-local/initial-password.xml`. The test signing key is also DPAPI protected and stable across restarts. Acceptance uploads use `.step6-local/wwwroot`, separate from ordinary application uploads. These are local test settings; deployment secrets require separate provisioning. `-Mode Probe` disables migrations and supports only database-independent checks. Never target production.

## Authentication and revocation

See [API_ENDPOINTS_DOCUMENTATION.md](API_ENDPOINTS_DOCUMENTATION.md). First login returns a five-minute restricted setup token without admin permissions or a refresh cookie. Initial password change creates a normal session. Normal access tokens carry a hashed session identifier checked against the active database session on each authenticated request. Rotation invalidates the previous session's access and refresh tokens. Logout revokes the presented session; password change, password reset and account deactivation revoke prior sessions. Re-enabling an account cannot revive sessions revoked by deactivation.

Older JWTs without session binding are rejected after this change; clients must refresh or log in again. Signing-key rotation invalidates access/setup JWTs but does not itself revoke stored refresh tokens. Do not restore OTP routes.

## Verification

Reusable real SQL/browser suites and sanitized fixture instructions are in [tests/step6-acceptance/README.md](tests/step6-acceptance/README.md). Run through `scripts/Invoke-Step6Acceptance.ps1`; generated state and secrets stay in ignored `.step6-local/`.

```powershell
dotnet build Zytonaa.Backend.slnx --configuration Release
dotnet run --project tests/Zytonaa.SecurityChecks --configuration Release
# Start the isolated Probe server in another shell first:
powershell -NoProfile -File scripts/Test-Step6Probe.ps1
```

The original console security runner performs 25 unit/offline checks without a database. `dotnet test Zytonaa.Backend.slnx -c Release` now discovers the maintained security test project, including real SQL checks against the fixed isolated Step 6 LocalDB database; that database must be available. Uploads live under `wwwroot/uploads`; preserve that directory with SQL data. `/health` and `/health/live` check process liveness; `/health/ready` also checks database connectivity and returns minimal 503 responses when unavailable.

See [STEP6_READINESS_REPORT.md](STEP6_READINESS_REPORT.md) for executed results and release blockers.

Step 7 adds session transaction locks, full bounded raster decoding, atomic content/upload failure handling, browser headers and production configuration checks. Production requires explicit `AllowedHosts`, a provisioned SQL connection and JWT signing key. Logout revokes all sessions for the account. PDFs receive envelope validation; no malware scanner is configured. See [STEP7_SECURITY_REPORT.md](STEP7_SECURITY_REPORT.md) and [security acceptance instructions](tests/step7-acceptance/README.md) for executed checks, local-only launch options and deployment prerequisites. Backend lockfiles support `dotnet restore --locked-mode`.
