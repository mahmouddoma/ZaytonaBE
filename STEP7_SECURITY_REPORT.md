# Step 7 security report — ZaytonaBE

Date: 2026-12-11 (Africa/Cairo). Scope: both local repositories and the existing isolated SQL acceptance environment. **Step 7 local hardening/acceptance: PASS. Production: NO-GO.** This is a scoped application review, not an ASVS certification or proof of complete security. No staging, commit, push, merge, deployment, production writes, external security scan, history rewrite, credential rotation or Registry change occurred.

## 1. Executive summary

Preserved and hash-verified all **67 frontend + 23 backend Step 6 pending files** before edits. Recovery was exercised from HEAD blobs plus binary patches and exact-byte file overlays; all 90 recovered SHA-256 hashes match. Both Git bundles verify, both HEADs are unchanged, both indexes remain empty, and the recovered Angular worktree remains clean at its original commit. Older evidence and failed attempts remain available.

Fixed session-revocation races, incomplete image validation/resource bounds, failed-write partial persistence, overly broad DOM targets, credential URL matching, password work factor, exception/log disclosure and HTTP configuration gaps. Username/password authentication, Arabic/English workflows, supported image/PDF formats, animations and exact bytes of accepted uploads remain supported. Logout now deliberately revokes **all account sessions**, including refresh successors. No OTP endpoint was restored.

## 2. Findings by severity

| Finding | Severity and confirmation | Disposition |
| --- | --- | --- |
| S7-01 Refresh can read stale account state; revokers do not serialize with rotation | High; confirmed transaction-ordering defect | Fixed with shared SQL account-row locks and atomic issuance/revocation; SQL and HTTP race tests pass |
| S7-02 Signature-only uploads permit incomplete images and miss WebP/full JPEG limits | High availability/integrity weakness; confirmed with old incomplete PNG and signature-only files | Full decode, container checks, resource limits and strict type matching implemented |
| S7-03 Upload saves tracked content before later JSON validation; a failed request can partially persist | Medium; confirmed code path | Transaction across the content write; rollback and disk cleanup verified with real SQL and filesystem |
| S7-04 Framework InvalidOperationException messages and audit query strings can disclose sensitive information | Medium; confirmed generic exception path and query persistence behavior | Explicit public validation exception; generic unexpected errors; no query-string audit storage or raw exception logging in custom middleware |
| S7-05 Default password work factor is below the reviewed recommendation | Medium; confirmed default legacy-hash behavior | Identity V3 PBKDF2-HMAC-SHA512 220,000 iterations; transparent rehash on successful login |
| S7-06 HTTP static uploads precede HTTPS redirection; browser protections are incomplete | Medium configuration defect; confirmed middleware ordering | Redirect precedes static files; HSTS, CSP and other headers verified locally |
| S7-07 API URL prefix comparison also trusts an adjacent path | Low/conditional credential-boundary defect; request behavior reproduced; no attacker-controlled caller identified | Exact origin and API path boundary matching; regression passes |
| S7-08 Live Editor permits arbitrary selector targets and direct image URL assignment | Defense in depth; no demonstrated anonymous stored-XSS exploit | Restrict to supported editable text tags, safe HTTP(S) image sources and the existing route list |
| S7-H1 Signing material exists in historical configuration | Historical exposure confirmed; High **if ever used** outside disposable development | Current candidates have no key; production use/rotation requires owner review; history preserved |
| S7-H2 Historical browser token-like string and documentation/machine-config scanner matches | Scanner candidates, not all confirmed credentials | Browser line sanitized with original backed up; illustrative token stubs replaced; historical findings retained for owner review |

## 3. Confirmed vulnerabilities and applied fixes

Account issuance, refresh, logout, password changes and administrator resets/deactivation take the same SQL Server UPDLOCK/HOLDLOCK on the account before reading mutable state. Rotation still consumes exactly one token in SQL. Reset/deactivation revocation and replacement-session insertion cannot interleave past that lock. Setup-password tokens are checked against the current password version **inside** the transaction as well as in JWT validation. Current account activity and Admin role remain authoritative. A revoked predecessor never becomes active again; logout invalidates all active sessions for its account. Already-authorized requests in progress are not retroactively canceled.

JWTs allow HS256 explicitly, validate issuer/audience/lifetime/signature and require an active hashed refresh session. Access tokens remain in localStorage for the existing reload contract; refresh secrets remain in HttpOnly, SameSite=Strict, production-Secure cookies scoped to /api/auth. This leaves access tokens exposed to a successful same-origin XSS; CSP and DOM restrictions reduce risk without claiming to remove it. Refresh requests are shared per service and serialized across Chrome tabs using Web Locks; stale refresh results cannot restore state after logout. Storage events propagate logout to other tabs. Unsupported Web Locks browsers have only per-tab sharing and require separate certification.

All image upload callers use the common validation/storage service. JPEG/PNG/WebP require matching extension/MIME/decoded format, full decoder success, positive configured dimensions (default 4096×4096), a hard maximum 16,777,216 pixels, at most 100 decoder-exposed frames and a conservative 67,108,864 aggregate decode-work budget. Two concurrent decode slots bound native pixel allocations; cancellation is checked between frames. PNG chunk lengths/CRCs/IEND, JPEG EOI and WebP RIFF lengths are checked. Image and PDF limits remain 5 MiB and 20 MiB by default. Server-generated GUID filenames and bounded single-snapshot reads prevent path/stream substitution. Accepted bytes are stored unchanged; they are never re-encoded. Image endpoints reject PDFs; kind Pdf is required for PDF uploads. Failed content writes roll back their database changes and remove newly written files.

PDFs require the correct extension/MIME, a supported header and an EOF envelope. Active catalog references still gate public PDF downloads; inactive/deleted PDFs return 404 after restart. Images remain public assets by the existing contract. **There is no configured or tested malware scanner, content disarm/reconstruction service or full PDF semantic parser.** A valid PDF envelope does not establish benign content. A production scanner/quarantine integration would need a real service, authenticated fail-closed handling, timeout/size policies, clean/infected/unavailable fixtures and operational ownership before it could be claimed.

## 4. Before/after evidence and audit coverage

Review basis: [OWASP Top 10:2025](https://top10.owasp.org/2025/) and applicable [ASVS 5.0.0](https://asvs.owasp.org/) authentication, session, authorization, validation, file, configuration, cryptography and logging requirements. The table records actual source review and test scope; it does not assert every ASVS requirement was tested.

| Area / OWASP category | Review result |
| --- | --- |
| Access control/IDOR (A01) | Admin policy attributes and explicit DTO mappings reviewed; setup/non-admin/anonymous/forged identities denied; denied writes leave data unchanged. Public content queries filter active/published entries; restricted PDFs checked separately. All supported administrator accounts intentionally share the Admin permission set; no tenant model exists. |
| Configuration (A02) | Exact CORS origins; production explicit hosts/database/JWT required; trusted forwarded proxies only; early HTTPS redirect; minimal health responses and scoped security headers. |
| Supply chain (A03) | Clean frontend/harness installs, all requested dependency audits, pinned decoder, backend lockfiles and locked restore. Native runtime security/platform certification remains a deployment responsibility. |
| Cryptography (A04) | Framework salted password hashing, higher work factor/rehash, cryptographically random refresh secrets, hashes in SQL, issuer/audience/algorithm/lifetime checks. Historical signing material is a deployment prerequisite, not silently rotated. |
| Injection/XSS (A05) | EF LINQ queries and the new parameterized account-lock query inspected; no concatenated untrusted SQL found. No application eval/new Function/unsafe HTML sink found. PDF/map sanitizer bypasses already constrain origins/paths. Live Editor route bypass is now allow-listed and DOM sinks restricted. CSP negative parser-insertion probe blocks execution. No anonymous stored/reflected XSS or SQL-injection exploit was demonstrated. |
| Design/authentication/integrity (A06–A08) | SQL/HTTP races, setup/password boundaries, CSRF custom header plus cookie/CORS model, IP login throttling, upload integrity, exact-byte persistence and failed-write atomicity covered. No server-side user-URL fetch or redirect endpoint found, so no confirmed SSRF/open redirect. |
| Logging (A09) | Body/password/token logging is absent in custom request/audit code; query strings removed from audit details. Custom failures log exception type and request correlation only. X-Request-ID is generated from server request context. Framework sensitive-data logging is not enabled. |
| Exceptions (A10) | Public validation messages distinguished from framework errors; unexpected/database details sanitized; unhealthy SQL readiness tested without exception/body disclosure. |

Before evidence is the immutable Step 6 backup and source snapshot. After evidence includes original malformed-image rejection, rollback with unchanged SQL/file inventory, four real HTTP revocation races, blocked inline script, and headers on denied responses. The initial positive PNG fixture was itself malformed; it was replaced with a valid PNG while preserving every byte-equality assertion. The old fixture is retained as a rejection regression. Earlier failed attempts remain in local evidence and are not counted as passes.

## 5. Executed security and acceptance tests

| Gate | Result | Evidence in workspace .step7-evidence unless stated |
| --- | --- | --- |
| Frontend npm ci | PASS | frontend-ci.log |
| All frontend unit tests | **33/33**, 19 files; original 28 retained | frontend-tests-final.log |
| Frontend production build | PASS; existing style budget warnings only | frontend-build-final.log |
| Backend Release solution build | PASS, 0 warnings/errors | backend-build-final.log |
| dotnet test, actual xUnit discovery | **23/23**, 0 skipped; includes real SQL tests | dotnet-test-final.log; ignored TRX in test project |
| Original backend console checks | **25/25**, unchanged assertions | security25-final.log |
| Real SQL Auth | **24/24** | auth-complete.log; final-auth-acceptance-results.json |
| Real SQL Extended | **5/5**, including 10×8 concurrent refreshes | extended-complete.log; final-auth-extended-results.json |
| Arabic/English Chrome browser | **27/27** | browser-complete.log; final-browser-acceptance-results.json |
| Backend + dedicated LocalDB restart | **28/28** | postrestart-complete.log; final-post-restart-results.json |
| Persistence snapshot | **80 file hashes and all selected SQL counts match** | persistence-comparison.json |
| Existing anonymous HTTP probes | **19/19** | probe-complete.log |
| New HTTP/SQL/Chrome security regressions | **18/18** | security-http-complete.log; backend ignored step7-evidence/security-results.json |
| Optimized build, report-only header | **15/15**; generated Angular script meta-CSP remains active | optimized-report-only-final-results.json |
| Optimized build, enforced strict header CSP | **15/15**, including fonts, animated content, exact-byte PDF modal and blocked parser-inserted script | optimized-enforced-final-results.json |
| Local Production-profile probes | live 200, unavailable SQL ready 503, minimal body, HSTS, upload 307, untrusted proxy ignored | backend ignored step7-evidence/production-probe-results.json |
| Production missing secrets/hosts | Both stop before serving | backend ignored step7-evidence/failfast-results.json |
| Recovery rehearsal | All 90 candidate SHA-256 hashes match; bundles verify | recovery-verification.json |

SQL execution used only **(localdb)\ZytonaaStep6Fresh / ZytonaaStep6Fresh_Acceptance_20261210**, with reserved or uniquely generated synthetic accounts. No SQLite or mock replaced real SQL acceptance. The pre-existing Development SQLite option is preserved but was not exercised or certified. Production-profile unavailability probes deliberately used loopback port 1, not a production or substitute database. The one-hour local HTTPS certificate was generated without certificate-store or Registry writes. Self-signed local TLS probes do not certify production certificates.

The first restart inventory showed one extra administrator because adding the reserved test allow-list email triggered the existing seeder. No content or upload was lost. Step7 launch now reuses the migrated database without seeding; the final repeated restart inventory matches exactly. Authentication/browser suites run serially, with isolated API restarts to reset legitimately exhausted rate-limit windows. No limiter was disabled. An early CSP negative test inserted JavaScript through trusted DevTools execution; it was corrected to a parser-inserted HTML fixture and passed. Those failed harness attempts remain preserved.

## 6. Remaining risks and limitations

No real malware scanning or full PDF semantic safety is claimed. Raster decoding runs in process with bounded file/pixel/frame/concurrency limits, not an OS sandbox or absolute CPU deadline. SkiaSharp 4.159.0 is [MIT licensed](https://github.com/mono/SkiaSharp/blob/main/LICENSE.md) with bundled native dependencies; Windows decoding is executed here. Linux deployment needs the matching Linux native asset package/runtime and a target-platform decode test before release. NuGet audit results are not comprehensive native-CVE certification.

localStorage access-token exposure to same-origin script remains. Chrome cross-tab behavior is tested; other browsers, multiple physical API hosts behind the real load balancer, distributed IP throttling, accessibility/mobile certification and production backup/restore were not certified. SQL row locks work across connections and API processes by design, but no deployed multi-node topology was exercised. In-flight requests authorized before a revocation can finish. Logout invalidates all account sessions by explicit new security behavior.

Headers are enforced on the local Angular development server and optimized acceptance server. Angular production builds generate script CSP, but frame-ancestors/HSTS/other frontend headers must also be installed on the actual frontend host. Style unsafe-inline remains necessary for current component/GSAP/Live Editor styles; script unsafe-eval is not enabled. Angular's generated meta policy contains legacy fallback tokens; the tested strict header constrains modern script execution to build hashes/strict-dynamic. The policy allows only explicit current font/map/media origins. Any additional legitimate external image/media host needs an explicitly reviewed origin; no wildcard expansion is implied. Test-only localhost origins must not be deployed. The retained Three.js hero component is not referenced by the supplied home template, and no active video element exists in the current templates. An initial extra canvas check exposed that pre-existing assumption; its failed attempt is preserved. No Three.js/video runtime pass is claimed, and those dormant features were not reintroduced. Enabling them later requires a dedicated runtime CSP check.

Historical keys and opaque scanner matches need owner review. Do not reuse any signing material ever committed to Git. No history was rewritten and no real credential was rotated. Historical browser files were retained per the no-deletion constraint; seven tracked screenshots were visually reviewed (public pages, video, compile overlay and admin overview; no visible credential). The flagged current console line was sanitized, with the original preserved locally. Removing old tracked browser evidence from future repository contents requires a separately approved archival/untracking change; newly generated evidence is ignored and absent from candidates.

## 7. Dependency and secret audit results

Frontend full and production npm audits: **0 reported vulnerabilities**. Acceptance harness clean npm ci/audit: **0**. API, xUnit project and original console project direct/transitive NuGet audits: **0**. Backend dependency graphs now have committed-candidate lockfiles; locked restore passes. Zero known dependency vulnerabilities do not prove application security. Current Angular animations/platform-browser-dynamic deprecation notices and existing CSS warning budgets remain; tests and builds succeed.

Gitleaks **8.30.1**, downloaded from the official release and checksum-verified, scanned all locally available refs/full history including merge diffs: **33 frontend / 4 backend commits**, neither repository shallow. It found 1 frontend and 12 backend historical matches. Documentation token stubs and generated machine identifiers are not all real credentials. The historical signing-key field occurs in appsettings and its old build-output copy at commit dce245409036. The historical frontend match is .playwright-mcp/console-2026-12-05T17-40-45-558Z.log:39 at 37f5d04042c6. Current tracked files plus untracked candidates were independently scanned after sanitization: **0 findings**, without suppressing rules. Sanitized summaries are secrets-summary.json; raw reports use complete redaction and stay outside release candidates. A pattern scanner cannot prove there are no secrets in binaries, deleted remote refs, external forks, logs or infrastructure. No secret values are reproduced in this report.

## 8. Changed files and Git status

Repository: ZaytonaBE; branch master; unchanged base d95e7a3e30d4bd302c31c99c5f5971f0029c4a56. Pending files: **52**. All changes are unstaged; index diff is empty. The list includes the preserved Step 6 baseline and subsequent Step 7 changes.

```text
M .gitignore
 M API_ENDPOINTS_DOCUMENTATION.md
 M API_ENDPOINTS_JIRA.md
 M README.md
 M Zytonaa.Backend.slnx
 M src/Zytonaa.Api/Controllers/AdminContentControllers.cs
 M src/Zytonaa.Api/Controllers/AdminManagementControllers.cs
 M src/Zytonaa.Api/Controllers/AdminUsersController.cs
 M src/Zytonaa.Api/Controllers/AuthController.cs
 M src/Zytonaa.Api/Middleware/AuditLogMiddleware.cs
 M src/Zytonaa.Api/Middleware/ExceptionHandlingMiddleware.cs
 M src/Zytonaa.Api/Program.cs
 M src/Zytonaa.Api/Security/AdminAuthorization.cs
 M src/Zytonaa.Api/Services/AuthServices.cs
 M src/Zytonaa.Api/Services/FileStorageService.cs
 M src/Zytonaa.Api/Zytonaa.Api.csproj
 M src/Zytonaa.Api/appsettings.Production.json
?? Directory.Build.props
?? STEP6_READINESS_REPORT.md
?? STEP7_SECURITY_REPORT.md
?? scripts/Invoke-Step6Acceptance.ps1
?? scripts/Invoke-Step7Security.ps1
?? scripts/Start-Step6Local.ps1
?? scripts/Test-Step6Probe.ps1
?? scripts/Test-Step7FailFast.ps1
?? scripts/Test-Step7Production.ps1
?? src/Zytonaa.Api/Middleware/ContentWriteTransactionMiddleware.cs
?? src/Zytonaa.Api/Middleware/SecurityHeadersMiddleware.cs
?? src/Zytonaa.Api/Security/AccountSessionLock.cs
?? src/Zytonaa.Api/Security/DatabaseReadinessCheck.cs
?? src/Zytonaa.Api/Security/PasswordHashingPolicy.cs
?? src/Zytonaa.Api/Services/RequestValidationException.cs
?? src/Zytonaa.Api/Services/UploadTracker.cs
?? src/Zytonaa.Api/Services/UploadValidation.cs
?? src/Zytonaa.Api/packages.lock.json
?? tests/Zytonaa.Security.Tests/SecurityTests.cs
?? tests/Zytonaa.Security.Tests/SqlSessionTests.cs
?? tests/Zytonaa.Security.Tests/Zytonaa.Security.Tests.csproj
?? tests/Zytonaa.Security.Tests/packages.lock.json
?? tests/Zytonaa.SecurityChecks/Program.cs
?? tests/Zytonaa.SecurityChecks/Zytonaa.SecurityChecks.csproj
?? tests/Zytonaa.SecurityChecks/packages.lock.json
?? tests/step6-acceptance/README.md
?? tests/step6-acceptance/auth-acceptance.cjs
?? tests/step6-acceptance/auth-extended.cjs
?? tests/step6-acceptance/browser-acceptance.cjs
?? tests/step6-acceptance/package-lock.json
?? tests/step6-acceptance/package.json
?? tests/step6-acceptance/post-restart.cjs
?? tests/step7-acceptance/README.md
?? tests/step7-acceptance/optimized-browser.cjs
?? tests/step7-acceptance/security.cjs
```

## 9. Separate commit candidates and recovery

Original Step 6 candidates remain unchanged at workspace .step6-evidence/Zytonaa-commit-candidate.json and ZaytonaBE-commit-candidate.json, with exact copies under .step7-evidence/baseline/<repo>/step6-candidate.json. Baseline files, lockfiles, binary tracked/index patches and full available-history bundles are retained. Exact-byte overlays are required to preserve mixed Windows line endings after Git patch application; the recovery rehearsal verified this.

Updated full candidates are .step7-evidence/ZaytonaBE-commit-candidate.json. Separate incremental Step 7 candidates are .step7-evidence/ZaytonaBE-step7-candidate.json and ZaytonaBE-step7.binary.patch, with before/after SHA-256 hashes and replay verification. These are review artifacts only. Prepare an approved Step 6 commit from its preserved bytes, then apply the verified incremental Step 7 patch; staging the entire current working tree would combine the two logical candidates. Neither action has been performed. Generated passwords, JWTs, cookies, screenshots, certificates, database state, build outputs and raw scanner reports are excluded. The existing tracked browser-log redaction is a narrowly scoped hygiene remediation, not newly generated evidence.

## 10. Production deployment prerequisites

1. Owner confirms historical signing material was never used in production, or separately authorizes credential rotation/session invalidation and any history-remediation procedure. Provision a fresh high-entropy signing key from the real secret provider; verify permissions, rotation and fail-fast behavior in that environment.
2. Supply explicit AllowedHosts, SQL connection and exact HTTPS CORS origins. Verify encrypted SQL and certificate validation, least-privilege database credentials, migration process and healthy/unhealthy monitoring. Do not deploy local acceptance state or its optional allow-list email.
3. Configure the actual trusted proxy IPs (no broad trust), TLS termination, redirect behavior and production cookie same-site topology. Cross-site cookie behavior needs explicit design/testing; current Strict cookies intentionally require a same-site deployment.
4. Install frontend response headers at the real host. Derive strict-dynamic script hashes from each final generated index; use explicit self/API, Google Fonts and map origins for the other directives, frame-ancestors self, object-src none, base-uri self and form-action self. Start report-only where needed, then repeat the enforced browser and PDF/media checks. Enable HSTS only on the HTTPS production host after validating its scope.
5. Certify the decoder native runtime on the target OS, real upload storage permissions/durability, restore procedures and failure cleanup. Select and test a real PDF/malware quarantine/scanner policy or formally accept the documented PDF-content risk. No scanner is presently implemented.
6. Validate production rate limiting/proxy client IPs, centralized sanitized logs/correlation, alerting, actual multi-node session behavior and supported browsers. Review existing public legacy DTO/unpaged endpoints for any future data-growth/minimization requirements; no sensitive public response leak was demonstrated in this review.
7. Review both logical candidates and explicitly approve any staging/commit/push/deployment. No release action is authorized by this report.

## 11. Step 7 decision

**PASS for the executed local security-hardening and acceptance scope.** All required local test groups ran, with actual .NET discovery and real SQL acceptance. No unexecuted test is counted as passed. This does not close the deployment-specific limitations or certify complete OWASP/ASVS compliance.

## 12. Production decision

**NO-GO.** Historical-secret ownership/remediation, real secret provisioning, frontend hosting headers, TLS/proxy/cookie topology, target native runtime, durable media/backup validation and the PDF/malware-content policy require production-owner decisions and deployment acceptance. This is separate from the local Step 7 PASS.

Password work-factor reference: [OWASP Password Storage](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html). Frontend CSP guidance: [Angular security](https://angular.dev/best-practices/security). Proxy trust guidance: [Microsoft forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies?view=aspnetcore-10.0).
