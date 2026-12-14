# Step 7 security regression acceptance

Run only on Windows against the existing isolated SQL Server LocalDB `ZytonaaStep6Fresh / ZytonaaStep6Fresh_Acceptance_20261210`. Start with `scripts/Start-Step6Local.ps1 -Step7`. This mode reuses the migrated database without seeding, adds only the reserved race-fixture email to the local allow-list, and permits localhost ports 4200–4202. It never configures a production target. Start Angular Development on port 4200 and install the locked Step 6 Playwright harness with `npm ci`.

`dotnet test Zytonaa.Backend.slnx -c Release` discovers the maintained xUnit project. It includes real SQL revocation/lock checks using unique synthetic accounts and cleans those accounts in `finally`. SQL unavailability is a failure, not a skipped or mocked acceptance test. Existing 25 console checks remain separately executable with `dotnet run --project tests/Zytonaa.SecurityChecks -c Release`.

Run `scripts/Invoke-Step7Security.ps1` for HTTP races, denied writes, rollback/file cleanup, malformed uploads, headers, Chrome cross-tab refresh/logout, and actual login throttling. It uses a separate synthetic race account and deletes it afterward. It reads the reserved administrator's password from existing DPAPI local state; it does not print or persist plaintext secrets. Run serially, outside Browser/PostRestart pairing. The deliberate throttling test exhausts the API's login window: restart only the isolated acceptance API before subsequent login suites. Do not disable the limiter.

For an optimized Angular CSP check, from the frontend run:

```powershell
npm run build -- --configuration production,security-acceptance --output-path ../.step7-evidence/optimized-local
node scripts/serve-security-build.cjs ../.step7-evidence/optimized-local/browser
```

The static server binds only loopback port 4202, derives script hashes from Angular's generated index, and enforces a strict header CSP. Set `STEP7_CSP_REPORT_ONLY=1` before starting it for an initial report-only header run; Angular's generated script CSP remains active. From the backend run `scripts/Invoke-Step7Security.ps1 -Suite Optimized`. This checks Arabic/English routes, login, Live Editor preview and an intentionally injected parser-inserted script at the local server's `/__step7_csp_probe` negative fixture. No SQL acceptance endpoint is intercepted or substituted.

`scripts/Test-Step7Production.ps1` starts a separate local Production-profile API on 5003/5004 with an intentionally unavailable loopback SQL endpoint. It checks liveness 200, readiness 503/minimal body, HTTPS HSTS and HTTP-upload redirection despite an untrusted forwarded header. Its one-hour certificate is generated in memory and exported only into ignored local evidence; no certificate-store or Registry writes occur. TLS verification is bypassed only for this self-signed local probe. `scripts/Test-Step7FailFast.ps1` verifies missing JWT key and missing explicit production hosts stop startup before serving. Both require a Release build and existing DPAPI signing-key fixture; neither enables seeding or migrations.

Generated results, credentials, state and certificates stay under ignored `.step6-local/`. Keep the existing Step 6 Browser/PostRestart pairing and dedicated LocalDB restart procedure. The original malformed PNG fixture is now a negative regression; browser/persistence positive fixtures use a valid PNG with the same exact-byte assertions.

Release behavior changes: logout revokes **all sessions for the account**, including concurrent refresh successors; image endpoints accept images and PDF uploads require kind `Pdf`; malformed/truncated containers, PNG checksum errors, resource-budget violations and unsupported Live Editor DOM targets/URL schemes are rejected. Accepted file bytes are preserved. PDFs receive envelope validation only, not malware scanning or full semantic validation. Native image decoding is verified on Windows; provision and certify the matching SkiaSharp Linux native runtime before a Linux deployment.
