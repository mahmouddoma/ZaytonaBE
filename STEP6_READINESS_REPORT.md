# Step 6 final closure — Karma to Vitest migration

Date: 2026-12-11 (Africa/Cairo). **Step 6: PASS. Production: NO-GO.** All requested local acceptance gates passed. Deployment prerequisites remain unverified. No staging, commit, push, merge, deployment or production writes occurred.

This report supersedes the 2026-12-10 report. That report and all earlier top-level acceptance evidence are preserved byte-for-byte in workspace `.step6-evidence/closure-baseline/`; prior backup/cache directories remain intact. Raw evidence and machine-specific state are excluded from both commit candidates.

## Preservation and scope

- Fresh baseline saved all **64 frontend + 15 backend pending files**, binary Git patches, original HEADs/status and SHA-256 manifests before dependency/test edits. Backup hashes were rechecked. Every original file remains present; originals are recoverable from `closure-baseline/manifest.json` and its repository subdirectories.
- New work changes tooling, four spec files, documentation and reusable acceptance scripts. Production TypeScript/templates/styles, backend C# code, API contracts and database schema are unchanged from the supplied baseline. Earlier pending application/auth changes remain intact.
- Recovered Angular worktree and branches were not modified. Both main repository HEADs and empty staging areas are unchanged.

## Dependency findings and compatibility

| Gate | Before | After |
| --- | --- | --- |
| Frontend full npm audit | 7 moderate entries, one advisory | **0 vulnerabilities** |
| Frontend production npm audit | 0 | **0** |
| Backend API direct/transitive NuGet audit | 0 (verified baseline) | **0** |
| Backend security-check project NuGet audit | 0 (verified baseline) | **0** |
| New isolated Playwright harness npm audit | Not present | **0** |

Fresh `npm audit`, `npm ls` and `npm explain glob` confirmed Karma 6.4.4 → glob 7.2.3, directly and through rimraf 3.0.2. [GHSA-c6wh-w8c3-cv3g](https://github.com/advisories/GHSA-c6wh-w8c3-cv3g) affects glob <=14.0.5 and is patched in 14.0.6. Registry inspection still lists Karma 6.4.4 as latest, depending on glob ^7.1.7 and rimraf ^3.0.2; latest glob 7 is 7.2.3. There is no compatible patched glob 7 release. No major override, force fix or audit suppression was used.

Migration follows the [official Angular guide](https://angular.dev/guide/testing/migrating-to-vitest); Angular describes migration as experimental. Selected exact versions: `@angular/build 22.3.1`, `vitest 5.1.2`, `jsdom 31.2.0`. Framework/compiler stay 22.3.3; TypeScript stays 6.0.3, Node 24.22.1, npm 11.19.1. Installed Angular builder accepts TypeScript >=6.0 <6.1 and Vitest ^4.0.8 or ^5.0.0. Node meets Angular, Vitest and jsdom engines. [Angular compatibility](https://angular.dev/reference/versions) and exact npm registry engine/peer metadata were checked before selection; metadata snapshots are in `closure-metadata-*.json`.

After 28/28 replacement tests first passed, obsolete Karma/Jasmine packages were removed. Application, dev-server and extraction builders now use `@angular/build`; unit tests use `@angular/build:unit-test` and inherit the Development build configuration. TypeScript test globals are `vitest/globals`. There was no custom Karma configuration or `src/test.ts` requiring removal. No custom Vitest config or additional runtime mocks were necessary.

Final installed tree and lockfile contain **no glob, rimraf, Karma, Jasmine, http-proxy-middleware or terser**. Obsolete proxy/terser overrides were removed after their dependency paths disappeared. Full `npm ls --all --json` exits 0; `npm explain glob` exits 1 with no dependency found, the expected absence result. New acceptance tooling uses separately locked Playwright 1.66.0 and installed Chrome.

## Tests and assertion preservation

**28/28 tests in 18 files PASS after clean npm ci.** All 26 test declarations are preserved; the interceptor route loop expands one declaration to three cases. All **49 expectation expressions** match their baseline equivalents after normalizing only the matcher API renames. No test was removed, skipped, focused, disabled or weakened. `closure-assertion-preservation.json` contains per-file hashes, test titles and before/after-equivalent expectation lists; the final verbose runner log lists every executed case.

- Four strict Jasmine `toBeTrue()` assertions become `toBe(true)`.
- Permission spy becomes `vi.spyOn(...).mockImplementation(...)`, retaining the same permission predicate.
- Debounce test retains the 100 ms/300 ms sequence and trimmed `apple` result. Native Vitest timers replace fakeAsync/tick; `toHaveBeenCalledExactlyOnceWith` preserves both count and arguments. The event spy remains a stub; mocks and real timers are restored after testing.
- Existing native async/await setup, component/DOM assertions, HTTP mocks, request verification and all three credential-failure cases remain intact. No production-code change was needed to accommodate jsdom.

## Executed acceptance gates

| Command / suite | Result | Evidence in workspace .step6-evidence |
| --- | --- | --- |
| Frontend npm ci, final lockfile | PASS, 0 vulnerabilities | closure-npm-ci-final.log |
| npm test -- --watch=false --reporters=verbose | PASS 28/28, 18 files | closure-vitest-final.log |
| npm run build -- --configuration production | PASS | closure-frontend-build-final.log |
| npm audit --json; npm audit --omit=dev --json | PASS, both exit 0 | closure-audit-after.json; closure-production-audit-after.json |
| dotnet build Zytonaa.Backend.slnx -c Release | PASS, 0 warnings/errors | closure-backend-build.log |
| API and security-project NuGet audits, include transitive | PASS, no vulnerable packages | closure-backend-audit.json; closure-test-project-audit.json |
| dotnet run --project tests/Zytonaa.SecurityChecks -c Release | PASS 25/25 | closure-security-checks.log |
| Real SQL Auth lifecycle | PASS 24/24 | closure-auth.log; closure-auth-acceptance-results.json |
| Extended SQL Auth | PASS 5/5, including 10 rounds × 8 concurrent refreshes | closure-auth-extended.log; closure-auth-extended-results.json |
| Chrome/Playwright bilingual browser | PASS 27/27 | closure-browser.log; closure-browser-acceptance-results.json |
| Backend + LocalDB restart/persistence/upload rejection | PASS 28/28 | closure-post-restart.log; closure-post-restart-results.json |
| Anonymous HTTP security probes after restart | PASS 19/19 | closure-probe-final.log |
| Isolated harness npm ci and npm audit | PASS, audit 0 | closure-harness-ci.log; closure-harness-audit.json |
| Both git diff --check; candidate secret/path heuristic | PASS | closure-review.json |

SQL acceptance used only **(localdb)\\ZytonaaStep6Fresh / ZytonaaStep6Fresh_Acceptance_20261210**, API localhost:5002 and Angular localhost:4200 in Development. SQL Server provider was explicit; no SQLite or intercepted/mock API substituted for acceptance. Synthetic reserved administrator/email and generated passwords only. All SQL/browser suites ran serially to avoid session revocation interference.

Authentication includes setup restrictions, password changes/reset, single-consumer refresh, replay/revocation, CSRF, logout, expired/tampered JWT and account deactivation/re-enable. Browser checks cover Arabic/English content CRUD, exact image/PDF bytes, public visibility, contact inbox, Live Editor and retained login/locale.

The acceptance API and only the dedicated LocalDB instance were stopped/restarted. Pre/post SQL count snapshots were identical and **43 uploaded-file hashes** matched before browser cleanup. The subsequent 28-case suite verified persisted field values, image/PDF bytes, stable JWT/session, UI deletes with 404 checks, upload rejections and logout. Snapshot comparison: `closure-persistence-comparison.json`. Final local API/frontend servers were stopped; LocalDB and isolated fixtures remain available.

Failed harness/environment attempts remain in local evidence and are not counted as passes. An early tree read overlapped npm ci and observed an incomplete node_modules directory; the final tree check ran after installation and passed. An early dev-server start likewise overlapped installation and was relaunched after completion. The anonymous probe initially returned login 429 after auth tests; after the planned API restart it passed all 19 checks, with rate limiting unchanged. An initial whitespace finding was corrected and final checks passed.

## Reusable acceptance and review candidates

Backend `scripts/Invoke-Step6Acceptance.ps1` runs the preserved/sanitized Auth, Extended, Browser and PostRestart scripts in `tests/step6-acceptance/`. The adjacent README documents prerequisites, serial execution, restart pairing, local setup, rate limits and residual synthetic state. Fixtures are inline synthetic PNG/PDF data. Absolute user/cache paths were replaced with standard Playwright resolution, environment-selected ignored evidence directories and repository-relative DPAPI storage. Generated state, passwords, signing keys, cookies, tokens, uploads and screenshots are absent from candidate files.

Final pending counts: **67 frontend / 23 backend (90 total)**, including all original 79 files. Newly pending frontend specs were already tracked before this task; they are edits, not replacement tests. Candidate manifests include exact file lists, SHA-256 hashes, status, unchanged base commits and empty-index verification. They are workspace `Zytonaa-commit-candidate.json` and `ZaytonaBE-commit-candidate.json`. A heuristic current-file scan found no private keys, AWS access keys, JWT-shaped tokens or machine-user paths; this is not a Git-history secret audit.

Frontend status:

```text
M .gitignore
 M BACKEND_DOTNET_SPEC.md
 M BACKEND_PROJECT_REVIEW_GAPS.md
 M FRONTEND_API_ENDPOINTS_JIRA.md
 M NPM_SECURITY_REVIEW.md
 M README.md
 M angular.json
 M package-lock.json
 M package.json
 M src/app/Feature/about-component/about-component.component.html
 M src/app/Feature/about-component/about-component.component.ts
 M src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.html
 M src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.ts
 M src/app/Feature/admin/admin-categories/admin-categories.component.html
 M src/app/Feature/admin/admin-categories/admin-categories.component.ts
 M src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.html
 M src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.ts
 M src/app/Feature/admin/admin-info/admin-info.component.html
 M src/app/Feature/admin/admin-info/admin-info.component.ts
 M src/app/Feature/admin/admin-live-editor/admin-live-editor.component.html
 M src/app/Feature/admin/admin-live-editor/admin-live-editor.component.ts
 M src/app/Feature/admin/admin-login/admin-login.component.html
 M src/app/Feature/admin/admin-login/admin-login.component.spec.ts
 M src/app/Feature/admin/admin-login/admin-login.component.ts
 M src/app/Feature/admin/admin-news/admin-news.component.html
 M src/app/Feature/admin/admin-news/admin-news.component.ts
 M src/app/Feature/admin/admin-overview/admin-overview.component.html
 M src/app/Feature/admin/admin-overview/admin-overview.component.spec.ts
 M src/app/Feature/admin/admin-overview/admin-overview.component.ts
 M src/app/Feature/admin/admin-pdfs/admin-pdfs.component.html
 M src/app/Feature/admin/admin-pdfs/admin-pdfs.component.ts
 M src/app/Feature/admin/admin-products/admin-products.component.html
 M src/app/Feature/admin/admin-products/admin-products.component.ts
 M src/app/Feature/admin/admin-users/admin-users.component.html
 M src/app/Feature/admin/admin-users/admin-users.component.ts
 M src/app/Feature/admin/layout/admin-layout/admin-layout.component.ts
 M src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.html
 M src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.ts
 M src/app/Feature/admin/layout/admin-topbar/admin-topbar.component.ts
 M src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.spec.ts
 M src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.ts
 M src/app/Feature/contact-component/contact-component.component.html
 M src/app/Feature/contact-component/contact-component.component.ts
 M src/app/Feature/footer/footer.component.html
 M src/app/Feature/footer/footer.component.ts
 M src/app/Feature/home-component/home-component.component.html
 M src/app/Feature/home-component/home-component.component.ts
 M src/app/Feature/navbar/navbar.component.ts
 M src/app/Feature/news-component/news-component.component.html
 M src/app/Feature/news-component/news-component.component.ts
 M src/app/Feature/products-component/products-component.component.html
 M src/app/Feature/products-component/products-component.component.ts
 M src/app/Feature/public-landing/public-landing.component.ts
 M src/app/app.component.ts
 M src/app/app.config.ts
 M src/app/layouts/public-layout/public-layout.component.html
 M src/app/layouts/public-layout/public-layout.component.ts
 M src/app/shared/interceptors/auth.interceptor.ts
 M src/app/shared/services/auth/auth.service.spec.ts
 M src/app/shared/services/auth/auth.service.ts
 M src/app/testing/test-providers.ts
 M tsconfig.app.json
 M tsconfig.spec.json
?? ANGULAR_22_UPGRADE.md
?? API_CONTRACT.md
?? STEP6_READINESS_REPORT.md
?? src/app/shared/interceptors/auth.interceptor.spec.ts
```

Backend status:

```text
M .gitignore
 M API_ENDPOINTS_DOCUMENTATION.md
 M API_ENDPOINTS_JIRA.md
 M README.md
 M src/Zytonaa.Api/Controllers/AdminUsersController.cs
 M src/Zytonaa.Api/Controllers/AuthController.cs
 M src/Zytonaa.Api/Middleware/ExceptionHandlingMiddleware.cs
 M src/Zytonaa.Api/Program.cs
 M src/Zytonaa.Api/Services/AuthServices.cs
 M src/Zytonaa.Api/Zytonaa.Api.csproj
?? STEP6_READINESS_REPORT.md
?? scripts/Invoke-Step6Acceptance.ps1
?? scripts/Start-Step6Local.ps1
?? scripts/Test-Step6Probe.ps1
?? tests/Zytonaa.SecurityChecks/Program.cs
?? tests/Zytonaa.SecurityChecks/Zytonaa.SecurityChecks.csproj
?? tests/step6-acceptance/README.md
?? tests/step6-acceptance/auth-acceptance.cjs
?? tests/step6-acceptance/auth-extended.cjs
?? tests/step6-acceptance/browser-acceptance.cjs
?? tests/step6-acceptance/package-lock.json
?? tests/step6-acceptance/package.json
?? tests/step6-acceptance/post-restart.cjs
```

## Limitations and separate release decision

**Remaining reported vulnerabilities: 0** across the requested audits and new harness. Production build retains existing CSS warning budgets (home 15.84 kB; about 11.04 kB, both below 16 kB error limit). npm reports existing package deprecations and default install-script allow-list notices; clean install/tests/build succeeded on this Windows/Node platform. No cross-platform certification is claimed. Angular's Vitest migration remains officially experimental.

**Step 6 PASS** closes the local migration/dependency-security gates. **Production NO-GO** remains because production deployment and topology were not exercised or authorized. HTTPS/CORS/SameSite behavior, managed secret provisioning/rotation, production SQL connectivity/readiness monitoring, durable media storage and backup/restore require deployment acceptance. Existing limits remain: /health checks process liveness; signature/MIME/size upload checks do not constitute malware scanning or full decoding; prior JPEG/WebP dimension limitations, multi-node and refresh-vs-reset/logout races, cross-tab behavior and mobile/accessibility certification are outside this closure. Solution dotnet test discovering no suite is not counted as a test pass; the executed security-check console and real SQL/browser suites provide the reported backend checks.

No commit, push, merge or deployment is authorized by this report. Changes remain unstaged for review.