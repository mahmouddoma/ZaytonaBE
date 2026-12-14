# Step 9A — Final full-stack review (INCOMPLETE)

**Current controlling status (14 December 2026):** Review remains INCOMPLETE; release staging and production remain NO-GO. The bounded continuation and private artifacts supersede conflicting earlier statements about scan availability, tests, inventory, commit-tree builds, and rollback. Historical observations below remain context, not current conclusions. Do not automatically run a migration Down; assess schema compatibility and authorize any database rollback separately.

**Continuation notice:** The resume addendum at the end supersedes earlier statements about tests, scanning, recovery and the acceptance environment. This report remains incomplete.

## 1. Executive summary and decision

**Review decision: INCOMPLETE; staging approval and production remain NO-GO.** This is a partial, evidence-backed review, not a full security or contract certification. Three source-confirmed frontend defects are described below; they have not been exercised in a new test. Significant requested review and secret-triage work remains. The proposed commits and classifications are provisional, not authorization to stage or commit.

## 2. Verified baseline

Both HEADs match the Step 8C closure: frontend `23341467a9a1a30b6d29c65087a758c64828643f` and backend `d95e7a3e30d4bd302c31c99c5f5971f0029c4a56`; both indexes empty. Before this report, git status enumerated exactly 92 frontend and 66 backend pending files; all 158 SHA-256 values matched the final candidate manifests. All four full/incremental patch hashes match; all 158 files in each saved full and incremental replay tree match their manifests. This is an independent byte comparison of existing replay outputs, not a fresh patch replay. The original xUnit overlay source matches the documented database-name substitutions. The closure report and private final manifest supply the exact hashes.

The Step 8B recovery instructions, history bundle paths and saved candidates exist; the recovery instructions require new directories, paired SQL/media state and migration down-order. Bundle integrity, database backup checksums, media recovery and rollback were not rerun in Step 9A. No backup was recreated. No unexpected pending files were found at the initial checkpoint.

## 3. Frontend architecture

Routes lazy-load public and admin components; client guards are complemented by server policies. Auth uses local-storage access tokens, refresh-cookie requests and Web Locks where supported. Public layout cancels live-edit requests and timers on navigation/destruction, but has the language race in FE-003. The interceptor and logout session races are FE-001 and FE-002. Accessibility, every form, component, loading state, Arabic/English behavior, template, lifecycle, design and performance paths have not received a complete review; historical acceptance does not replace it. Visual design and animation were not changed.

## 4. Backend architecture

Inspected startup, auth controller/session validation, transaction/audit middleware and file storage. JWT validation checks account/session state; policies enforce admin routes. Content-write transactions buffer responses and track uploaded files for rollback; audit logging is best effort. File storage bounds input, checks format and uses generated names. Static PDFs are gated on an active catalog reference. These observations do not certify all guarantees: refresh concurrency, all policy boundaries, validation, exception paths, transaction failure modes, configuration and controller/service details need deeper review.

## 5. API contracts

Route-level inspection found public and admin categories/products/news/PDFs, main-info, messages, live edits, users and dashboard routes corresponding to frontend service paths. The frontend retains unused requestOtp and verifyOtp methods, while the backend auth controller has no such routes; source search found no callers outside the service. This is obsolete code/contract drift, not a demonstrated active workflow failure. Full DTO, nullability, pagination, multipart, errors, translation and runtime contract comparison remains outstanding. Do not infer full compatibility from matching route names.

## 6. Database

The model config includes unique admin email/username and refresh-token hash indexes, a unique live-edit key, and the product ordering index. The Step 8B Up replaces (IsActive, DisplayOrder) with (IsActive, DisplayOrder, NameAr); Down reverses it. The Step 8C report records exact four ordered migrations, no pending model changes and independently queried local clone history, but these checks were not rerun here. Index write/storage trade-offs and production migration timing remain open; schema relationships, query and concurrency coverage still require review. No migration was changed or applied.

## 7. Security

CORS requires explicit origins and production HTTPS; refresh cookie is HttpOnly, Secure outside development and SameSite Strict, with a custom refresh/logout header. Access tokens remain accessible to JavaScript, making XSS prevention material. Authentication rechecks current account and session; no new penetration test or complete verification of these guarantees occurred. A local redacted heuristic searched current tracked/untracked non-ignored files and selected history changes; it recorded only paths/line numbers, never values. Dedicated gitleaks/trufflehog was unavailable. The scan is not a comprehensive history/blob or binary scan and matches are untriaged; historical tracked generated artifacts and configuration warrant private review before any publication. No conclusion about live credentials, rotation or absence of secrets is justified. Dependency vulnerability data was not refreshed.

## 8. Findings

### 9A-FE-001 — MEDIUM — Zytonaa

- Location: `src/app/shared/interceptors/auth.interceptor.ts:57`.
- Description: The catch around retry() handles failures from both refresh and the retried application request by clearing authentication.
- Evidence: Lines 27-40 return the application retry inside retry(); lines 57-60 clear auth for every error from that observable.
- Impact: A successful refresh followed by a 400, 403, 404, 409, 500 or network error logs out the administrator, loses session state and masks ordinary error recovery.
- Reproduction: With HttpTestingController, send an authenticated request, return 401, return a successful refresh, then return 500 (or 400) from the retried request; observe auth_token removed. The same behavior follows directly from RxJS catchError placement.
- Minimal fix: Handle refresh failure separately before switchMap; propagate retried request errors without clearing a valid session. Decide deliberately how to handle a second 401.
- Regression tests: Cover refresh success plus retry 400/403/500/network failure, retry success, refresh failure, and late-401 rotated-token path.
- Blocks: staging yes for release candidate; commit no for a review or explicitly marked WIP commit; production yes.

### 9A-FE-002 — MEDIUM — Zytonaa

- Location: `src/app/shared/services/auth/auth.service.ts:140`.
- Description: A delayed logout completion or error unconditionally clears authentication a second time.
- Evidence: logout clears immediately at line 141, then both callbacks invoke performLogoutCleanup at lines 145-146; that clears and navigates again at lines 179-180.
- Impact: If a user signs in again before the previous logout request completes, the old callback erases the new access token and redirects the user. Cookie response ordering may also affect the new session and needs separate verification.
- Reproduction: Delay the logout response, complete a subsequent successful login, then complete the old logout request; the callback clears the new stored session.
- Minimal fix: Associate cleanup with the session epoch and serialize or otherwise coordinate logout and subsequent login, including refresh-cookie response ordering.
- Regression tests: Exercise delayed logout success and failure followed by login, cross-tab logout/login and cookie ordering.
- Blocks: staging yes for release candidate; commit no for a review or explicitly marked WIP commit; production yes.

### 9A-FE-003 — LOW — Zytonaa

- Location: `src/app/layouts/public-layout/public-layout.component.ts:147`.
- Description: Language changes launch independent MainInfo requests and each response overwrites the current info without checking the requested language.
- Evidence: Language changes call loadMainInfo at lines 45-48; the subscriptions only end on destroy and line 152 assigns every response. MainInfoService caches distinct requests per language.
- Impact: A slower earlier response can overwrite the most recently selected language, showing stale localized floating social information.
- Reproduction: Delay the first language response, switch language, return the second response first and then the first; inspect info.
- Minimal fix: Use switchMap or a request-generation guard for language changes.
- Regression tests: Complete Arabic and English requests out of order and verify the latest language remains visible; cover destruction.
- Blocks: staging owner decision; commit no; production owner decision.

## 9. Test quality and evidence

Step 8C acceptance is 258 total: 50 fresh backend checks and 208 reused historical checks, not a fresh end-to-end run. The xUnit project used a private SQL-name overlay; the console assertion validates discovered migration sequence, while applied history was separately queried on a local clone. The Step 8B console result predated the index migration by file timestamps; exact binary identity remains unknown. None of the 258 checks was rerun here. No new test was executed. Add the specific regression tests above and complete production-like, real-device and capacity testing.

## 10. Classification of the original 158 pending files

Each row records the original saved status and a provisional classification. INCLUDE means candidate for the proposed commit after review, not that its entire contents have been certified. OWNER REVIEW means the deployment/acceptance intent must be decided.

### Zytonaa (92)

| File | Original status | Classification | Recommendation |
|---|---|---|---|
| `.gitignore` | tracked modified | configuration | INCLUDE |
| `.playwright-mcp/console-2026-12-05T17-40-45-558Z.log` | tracked modified | diagnostic or private evidence | ARCHIVE PRIVATELY |
| `ANGULAR_22_UPGRADE.md` | untracked | documentation | INCLUDE |
| `angular.json` | tracked modified | configuration | INCLUDE |
| `API_CONTRACT.md` | untracked | documentation | INCLUDE |
| `BACKEND_DOTNET_SPEC.md` | tracked modified | documentation | INCLUDE |
| `BACKEND_PROJECT_REVIEW_GAPS.md` | tracked modified | documentation | INCLUDE |
| `FRONTEND_API_ENDPOINTS_JIRA.md` | tracked modified | documentation | INCLUDE |
| `NPM_SECURITY_REVIEW.md` | tracked modified | documentation | INCLUDE |
| `package-lock.json` | tracked modified | dependency manifest or lockfile | INCLUDE |
| `package.json` | tracked modified | dependency manifest or lockfile | INCLUDE |
| `README.md` | tracked modified | documentation | INCLUDE |
| `scripts/serve-security-build.cjs` | untracked | test harness | INCLUDE |
| `scripts/serve-security-build.spec.cjs` | untracked | test harness | INCLUDE |
| `src/app/app.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/app.config.ts` | tracked modified | application source | INCLUDE |
| `src/app/app.routes.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/about-component/about-component.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/about-component/about-component.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-categories/admin-categories.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-categories/admin-categories.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-info/admin-info.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-info/admin-info.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-live-editor/admin-live-editor.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-live-editor/admin-live-editor.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-login/admin-login.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-login/admin-login.component.spec.ts` | tracked modified | automated test | INCLUDE |
| `src/app/Feature/admin/admin-login/admin-login.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-news/admin-news.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-news/admin-news.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-overview/admin-overview.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-overview/admin-overview.component.spec.ts` | tracked modified | automated test | INCLUDE |
| `src/app/Feature/admin/admin-overview/admin-overview.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-pdfs/admin-pdfs.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-pdfs/admin-pdfs.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-products/admin-products.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-products/admin-products.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-users/admin-users.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/admin-users/admin-users.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/layout/admin-layout/admin-layout.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/layout/admin-topbar/admin-topbar.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.spec.ts` | tracked modified | automated test | INCLUDE |
| `src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/contact-component/contact-component.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/contact-component/contact-component.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/footer/footer.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/footer/footer.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/home-component/home-component.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/home-component/home-component.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/navbar/navbar.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/news-component/news-component.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/news-component/news-component.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/products-component/products-component.component.html` | tracked modified | application source | INCLUDE |
| `src/app/Feature/products-component/products-component.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/Feature/public-landing/public-landing.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/layouts/public-layout/public-layout.component.html` | tracked modified | application source | INCLUDE |
| `src/app/layouts/public-layout/public-layout.component.spec.ts` | untracked | automated test | INCLUDE |
| `src/app/layouts/public-layout/public-layout.component.ts` | tracked modified | application source | INCLUDE |
| `src/app/shared/interceptors/auth.interceptor.spec.ts` | untracked | automated test | INCLUDE |
| `src/app/shared/interceptors/auth.interceptor.ts` | tracked modified | application source | INCLUDE |
| `src/app/shared/services/auth/auth.service.spec.ts` | tracked modified | automated test | INCLUDE |
| `src/app/shared/services/auth/auth.service.ts` | tracked modified | application source | INCLUDE |
| `src/app/shared/services/live-editor/live-editor.service.spec.ts` | untracked | automated test | INCLUDE |
| `src/app/shared/services/live-editor/live-editor.service.ts` | tracked modified | application source | INCLUDE |
| `src/app/shared/services/main-info/main-info.service.spec.ts` | untracked | automated test | INCLUDE |
| `src/app/shared/utils/live-edit-security.spec.ts` | untracked | automated test | INCLUDE |
| `src/app/shared/utils/live-edit-security.ts` | untracked | application source | INCLUDE |
| `src/app/testing/test-providers.ts` | tracked modified | application source | INCLUDE |
| `src/assets/fonts/tajawal/OFL.txt` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-400-arabic-6c9081fd00db.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-400-latin-b081f7bf7906.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-500-arabic-4255019c1cd9.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-500-latin-9986de5db80e.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-700-arabic-fa5e72326681.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-700-latin-de8f431c146a.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-800-arabic-5fa525682b48.woff2` | untracked | application source | INCLUDE |
| `src/assets/fonts/tajawal/tajawal-800-latin-00241262004f.woff2` | untracked | application source | INCLUDE |
| `src/environments/environment.acceptance.ts` | untracked | configuration | INCLUDE with angular.json for reproducible acceptance builds |
| `src/styles.css` | tracked modified | application source | INCLUDE |
| `src/tajawal.css` | untracked | application source | INCLUDE |
| `STEP6_READINESS_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP7_SECURITY_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8_PERFORMANCE_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8B_PERFORMANCE_REPORT.md` | untracked | documentation | INCLUDE |
| `tsconfig.app.json` | tracked modified | configuration | INCLUDE |
| `tsconfig.spec.json` | tracked modified | configuration | INCLUDE |

### ZaytonaBE (66)

| File | Original status | Classification | Recommendation |
|---|---|---|---|
| `.gitignore` | tracked modified | configuration | INCLUDE |
| `API_ENDPOINTS_DOCUMENTATION.md` | tracked modified | documentation | INCLUDE |
| `API_ENDPOINTS_JIRA.md` | tracked modified | documentation | INCLUDE |
| `Directory.Build.props` | untracked | configuration | INCLUDE |
| `README.md` | tracked modified | documentation | INCLUDE |
| `scripts/Invoke-Step6Acceptance.ps1` | untracked | test harness | INCLUDE |
| `scripts/Invoke-Step7Security.ps1` | untracked | test harness | INCLUDE |
| `scripts/Invoke-Step8Performance.ps1` | untracked | test harness | INCLUDE |
| `scripts/Start-Step6Local.ps1` | untracked | test harness | INCLUDE |
| `scripts/Test-Step6Probe.ps1` | untracked | test harness | INCLUDE |
| `scripts/Test-Step7FailFast.ps1` | untracked | test harness | INCLUDE |
| `scripts/Test-Step7Production.ps1` | untracked | test harness | INCLUDE |
| `src/Zytonaa.Api/appsettings.Production.json` | tracked modified | configuration | INCLUDE |
| `src/Zytonaa.Api/Controllers/AdminContentControllers.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Controllers/AdminManagementControllers.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Controllers/AdminUsersController.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Controllers/AuthController.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.cs` | untracked | database migration | INCLUDE |
| `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.Designer.cs` | untracked | database migration | INCLUDE |
| `src/Zytonaa.Api/Data/Migrations/ZytonaaDbContextModelSnapshot.cs` | tracked modified | database migration | INCLUDE |
| `src/Zytonaa.Api/Data/ZytonaaDbContext.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Middleware/AuditLogMiddleware.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Middleware/ContentWriteTransactionMiddleware.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Middleware/ExceptionHandlingMiddleware.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Middleware/SecurityHeadersMiddleware.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/packages.lock.json` | untracked | dependency manifest or lockfile | INCLUDE |
| `src/Zytonaa.Api/Program.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Security/AccountSessionLock.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Security/AdminAuthorization.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Security/AdminSessionValidation.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Security/DatabaseReadinessCheck.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Security/PasswordHashingPolicy.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Services/AuthServices.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Services/FileStorageService.cs` | tracked modified | application source | INCLUDE |
| `src/Zytonaa.Api/Services/RequestValidationException.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Services/UploadTracker.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Services/UploadValidation.cs` | untracked | application source | INCLUDE |
| `src/Zytonaa.Api/Zytonaa.Api.csproj` | tracked modified | configuration | INCLUDE |
| `STEP6_READINESS_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP7_SECURITY_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8_PERFORMANCE_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8B_PERFORMANCE_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8C_CLOSURE_REPORT.md` | untracked | documentation | INCLUDE |
| `STEP8C_RENDERING_REPORT.md` | untracked | documentation | INCLUDE |
| `tests/step6-acceptance/auth-acceptance.cjs` | untracked | test harness | INCLUDE |
| `tests/step6-acceptance/auth-extended.cjs` | untracked | test harness | INCLUDE |
| `tests/step6-acceptance/browser-acceptance.cjs` | untracked | test harness | INCLUDE |
| `tests/step6-acceptance/package-lock.json` | untracked | dependency manifest or lockfile | INCLUDE |
| `tests/step6-acceptance/package.json` | untracked | dependency manifest or lockfile | INCLUDE |
| `tests/step6-acceptance/post-restart.cjs` | untracked | test harness | INCLUDE |
| `tests/step6-acceptance/README.md` | untracked | test harness | INCLUDE |
| `tests/step7-acceptance/optimized-browser.cjs` | untracked | test harness | INCLUDE |
| `tests/step7-acceptance/README.md` | untracked | test harness | INCLUDE |
| `tests/step7-acceptance/security.cjs` | untracked | test harness | INCLUDE |
| `tests/step8-acceptance/public-performance.cjs` | untracked | test harness | INCLUDE |
| `tests/step8b-acceptance/font-performance.cjs` | untracked | test harness | INCLUDE |
| `tests/Zytonaa.Security.Tests/packages.lock.json` | untracked | dependency manifest or lockfile | INCLUDE |
| `tests/Zytonaa.Security.Tests/ProductOrderingIndexTests.cs` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.Security.Tests/SecurityTests.cs` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.Security.Tests/SessionQueryTests.cs` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.Security.Tests/SqlSessionTests.cs` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.Security.Tests/Zytonaa.Security.Tests.csproj` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.SecurityChecks/packages.lock.json` | untracked | dependency manifest or lockfile | INCLUDE |
| `tests/Zytonaa.SecurityChecks/Program.cs` | untracked | automated test | INCLUDE |
| `tests/Zytonaa.SecurityChecks/Zytonaa.SecurityChecks.csproj` | untracked | automated test | INCLUDE |
| `Zytonaa.Backend.slnx` | tracked modified | configuration | INCLUDE |

## 11. Exclusions and private archival

The modified frontend browser console log is already tracked: recommend ARCHIVE PRIVATELY and exclude its pending diff after sensitive-data review; an ignore rule alone does not untrack historical artifacts. Other tracked browser logs/screenshots need owner review and a separate authorized Git hygiene action. Acceptance environment targets localhost and is referenced by an explicit build configuration: OWNER REVIEW before inclusion; ensure deployment builds cannot select it accidentally. Local databases, backups, browser storage, SQL/media pairs, raw logs, keys and evidence belong outside commits. The private heuristic matches and historical built assets need human triage. Duplicate reports should be checked for consistency and retention before committing.

## 12. Provisional commit plan

The private `proposed-commits.json` enumerates exact candidate files in B1/B2 and F1/F2. Backend B1 groups code, configuration, tests and the existing migration because earlier phase edits overlap; backend B2 groups documentation. Frontend F1 groups code, configuration, fonts and tests; frontend F2 groups documentation. Buildability of each split is unverified. Both report-only and work-in-progress commits may precede fixes if explicitly labeled, but release staging must wait for review and tests. Cross-repository compatibility and deployment sequence require verification; provision and validate the compatible backend and reviewed migration before switching frontend, with rollback order preserving database compatibility. No commit is created or staged.

## 13. Required fixes before approval

Resolve FE-001 and FE-002 and add their regression tests. Decide FE-003 based on product impact. Complete all omitted reviews, test the exact release candidates, triage secret-scan results, verify recovery artifacts, and have the owner decide disputed files.

## 14. Remaining production blockers

Production is NO-GO: mobile targets unmet, desktop partially met, throughput causality unresolved, device/capacity validation outstanding, plus secrets, deployment security, database capacity, migration window and rollback planning recorded in Step 8B/8C. No performance target is waived.

## 15. Recommended next actions

Finish source, contract, security and evidence review, use an appropriate secret scanner and privately classify historical hits, confirm all proposed classifications, then implement separately authorized fixes and rerun targeted and release-level regression tests.

## 16. Step 9A review decision and final inventory

INCOMPLETE. Before this report the inventory was 158; this untracked backend report is the only intended addition, so expected current total is 159 (92 frontend, 67 backend), subject to final status verification. Machine-readable baseline, findings and provisional commits are in the workspace private evidence directory outside both repositories. No application source, migration, index, commit, remote or production resource was modified by this review.


## Step 9A continuation — additional verified evidence

**Decision remains INCOMPLETE; release staging and production remain NO-GO.** The 159 files in the prior final inventory matched on entry, with unchanged HEADs and empty indexes. Review has advanced but the requested exhaustive source, contract, file-classification and isolated commit-tree verification is not complete. Original findings remain open; no fixes were applied.

### Additional confirmed findings

**9A-SEC-001 — HIGH, historical backend signing key exposed.** Gitleaks matched a signing key in commit dce245409036f92370eba7d456daaa402605f9b5, historical src/Zytonaa.Api/appsettings.json:11 and the historical generated bin/Debug/net10.0 copy at line 11. No key value was printed. Its deployment use, current validity and exposure are unverified. If used in an environment, the key's secrecy is compromised; JWT exploitation depends on additional session and account checks. Before staging or production, the owner must privately determine its use, assess exposure and authorize rotation and session invalidation where applicable. A future policy test should reject historically exposed key material without embedding it. Publishing affected history requires owner security review; a locally labeled work-in-progress commit cannot remediate history.

**9A-BE-001 — HIGH, last active admin can be deactivated.** AdminUsersController.cs:101 assigns IsActive=false and :103-106 revokes sessions without enforcing the invariant that Delete explicitly checks at :132-138. The frontend admin-users.component.ts toggleActive sends this update. With one active administrator, a valid self-update can deactivate the account and revoke its session, leaving no active admin and requiring out-of-band recovery. Source-confirmed; no runtime database reproduction. Enforce the invariant across update and delete, using transactional locking that also handles concurrent operations. Test self and other last-admin deactivation, allowed deactivation with another active account, and concurrent deactivate/delete on an isolated SQL database. Blocks release staging and production; a clearly labeled work-in-progress commit remains possible.

### Findings reproduced and session ordering

Three new isolated tests using copied frontend source and existing dependencies passed by demonstrating the defects: FE-001 successful refresh followed by HTTP 500 cleared the access token; FE-002 delayed logout completion erased a newer login; FE-003 an older Arabic response overwrote a newer English state. These are defect reproductions, not passing regression tests for a fix, and do not add to the 258 historical acceptance count. Test files are private in frontend-isolated. The same source was used; no working application or original test source was modified.

FE-002 also spans backend and cookie behavior. AuthServices.cs:272-284 identifies the account by the presented refresh token and revokes all active refresh tokens under an account lock, including a new session committed before the old logout acquires the lock. AuthController.cs:109-115 sends a cookie deletion which can arrive after a later login's Set-Cookie. Cross-tab storage events do not order these server and cookie operations. Coordinate account-wide revocation and response/cookie ordering as well as frontend state; a generation guard alone is insufficient. Exercise login/logout and refresh permutations across tabs, server-lock order and delayed cookie responses in isolated end-to-end tests.

### Secret and dependency checks

Gitleaks 8.30.0 was downloaded from the official release, archive SHA-256 54fe94f644b832dd08e8c3a5915efb3bfa862386d59fb27ca0792cb687a83573 matched the release checksum, and scans ran locally with full redaction. The current scan used isolated copies of 272 frontend and 86 backend tracked/nonignored untracked files, returning zero Gitleaks rule matches. Git scans used --all across locally available refs and found one frontend and twelve backend historical matches. The latter include historical tokens, key material and server configuration; except for the confirmed historical signing-key material, their nature and validity remain unresolved. The earlier heuristic hits are listed individually in private secret-triage.json, with test-spec contexts identified and other matches unresolved. These scans do not fully cover ignored build outputs, arbitrary binary content, archives or remote refs; zero current rule matches is not security certification. Do not publish raw diagnostic material or scan evidence.

A fresh npm package-lock audit returned zero reported advisories; dotnet vulnerable package listing for the solution with transitive dependencies and no restore reported no vulnerable packages. These checks reflect the queried advisory sources and existing local dependency state, not a complete supply-chain or security certification. No dependency upgrades or lockfile edits were made.

### Recovery and build verification

Both saved bundles passed git bundle verify and their SHA-256 values matched the baseline manifests. The baseline manifest hash matched its verification record; all 261 frontend and 78 backend saved baseline file entries and their recovery-check copies matched. The sealed local-state inventory of 144 files matched its manifest. The existing local SQL backup passed RESTORE VERIFYONLY WITH CHECKSUM and its SHA-256 is recorded privately. This checks the backup, not a fresh restore or full disaster recovery exercise. Existing Step 8B instructions require new directories and coordinated SQL/media recovery; the recorded migration down/up round trip remains historical evidence.

An isolated frontend acceptance build with production,security-acceptance succeeded, with the existing about/home CSS budget warnings. It used the complete copied working tree and existing dependencies, not an independently reconstructed F1 commit; it is not a production deployment or production build. The default configuration is production and does not select the explicit security-acceptance replacement; combining configurations explicitly does select localhost. Include environment.acceptance.ts in F1 alongside angular.json to preserve that defined acceptance build, and review deployment commands to ensure they select the intended configuration.

### Contracts, classification and commit plan

A 25-row source-based contract matrix is in private api-contract-matrix.json. It covers the main route families, authentication, request forms, representative DTOs, language and pagination, but is expressly partial: not every field, nullability, error status, controller action or runtime behavior is validated. The OTP methods have no frontend callers or matching backend routes; owner confirmation is still required before calling this an obsolete requirement. Do not introduce OTP without authorization.

The updated provisional proposed-commits.json assigns each of the 159 pending files exactly once, including this report; the tracked browser console log is an explicit private-archive decision, and the acceptance environment is grouped with its dependent configuration. Exact commit-split reconstruction and backend build/test validation remain outstanding. The frontend acceptance build above does not establish independent buildability. File classifications and documentation retention/sensitivity decisions require further human review; existing historical tracked browser artifacts need a separately authorized cleanup decision. F1/B1 must not be represented as release-approved while findings and secret triage are open.

### Remaining work

Complete the outstanding component, backend and transaction/security source review, full field-level API and runtime error matrix, secret-hit triage and ignored-output coverage, every questionable-file decision, and isolated commit-tree builds and tests. Then implement fixes only under separate authorization and run the per-finding regressions plus appropriate cross-repository acceptance. Production performance and operational blockers from Step 8C remain unchanged. No staging, commit, migration, deployment or production access occurred.


## Bounded continuation — current evidence and exact remaining work

The private coverage-ledger.json lists all 159 pending paths and distinguishes partial inspections from paths without complete review evidence. The review is **not complete**: backend authorization/session lifecycle and operation ordering, administrator concurrency and transaction rollback, uploads/PDFs, controller errors, frontend public/admin workflows and lifecycle, accessibility/localization, and production configuration still require the individual path reviews in that ledger. BE-001 has not been reproduced on disposable SQL, and FE-002 server and actual browser cookie ordering have not been experimentally reproduced. Earlier three isolated frontend tests reproduced defects; they are not successful tests of fixes.

Exact inventory-to-plan comparison passed with no missing, extra or duplicate paths: F1 80, F2 11, B1 55, B2 12, and one private log decision. F1 and B1 were independently reconstructed from verified HEAD archives and only their exact listed candidate overlays; each overlay hash matched the saved inventory. F1 offline locked npm installation and explicit production and production,security-acceptance builds passed with existing about/home component CSS budget warnings. B1 locked restore and Release build passed with zero warnings/errors. The Step 6 harness offline dependency installation passed. Browser/SQL regression, cross-repository runtime compatibility and independent migration inventory checks were not run. Production isolation still needs deployment-command verification. Details: private commit-tree-verification.json.

The historical frontend scanner match was a development WebSocket log false positive. The backend signing key has a duplicate historical generated copy. Eight historical documentation token-shaped matches and two IIS configuration matches remain unresolved; their presence in examples does not establish whether credentials are real or valid. Other heuristic matches remain individually classified or unresolved in secret-triage.json. Ignored outputs, binaries, archives and remote-only refs remain incompletely covered. The owner-only sec-001-owner-checklist.md separates local recommendations from authorized operational action; deployed-environment verification is an operational blocker, not a condition for closing source review.

The existing 25-row API matrix remains partial: endpoint-specific fields, nullability, serialization, authorization, statuses, error envelopes and bilateral source locations remain incomplete, and unused OTP methods require an owner decision. remediation-plan.json contains all five confirmed findings and proposed positive and negative tests; no fix was made. Detailed security reports, scan evidence, diagnostics and historical generated artifacts require private retention and owner review/redaction before publication. The commit plan is provisional; no staging or commits occurred.
