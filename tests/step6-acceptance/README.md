# SQL-backed Step 6 acceptance

These suites use synthetic fixtures and fixed localhost URLs (API 5002, Angular 4200). Run only against `scripts/Start-Step6Local.ps1 -Mode Serve`, which selects SQL Server LocalDB `ZytonaaStep6Fresh`, database `ZytonaaStep6Fresh_Acceptance_20261210`, reserved administrator `step6-local-admin`, and isolated uploads. Never run against production. No API interception or SQLite is used.

Requires Windows PowerShell, .NET 10, Node 24.22.1 (or compatible), SQL Server LocalDB, `sqlcmd`, Google Chrome, and the root project's restored .NET tools. Install this harness separately with `npm ci` in this directory. Playwright is pinned in its lockfile and launches installed Chrome; no browser download is required.

From the backend root, build Release and start the API in a separate shell. Start the frontend with `npm start` in its Development configuration. Then run serially:

```powershell
powershell -NoProfile -File scripts/Invoke-Step6Acceptance.ps1 -Suite Auth
powershell -NoProfile -File scripts/Invoke-Step6Acceptance.ps1 -Suite Extended
powershell -NoProfile -File scripts/Invoke-Step6Acceptance.ps1 -Suite Browser
# Stop the acceptance API, stop/start only ZytonaaStep6Fresh, then relaunch the API.
powershell -NoProfile -File scripts/Invoke-Step6Acceptance.ps1 -Suite PostRestart
```

The wrapper expects ignored `.step6-local/initial-password.xml`, `current-password.xml` and `signing-key.xml` protected with Windows DPAPI for the current Windows user. The launcher creates the initial password and signing key. On a fresh database, complete initial password setup locally and save the resulting current password via `ConvertTo-SecureString ... -AsPlainText -Force | Export-Clixml .step6-local/current-password.xml`, supplying the password through secure interactive input, never command history. Existing local state can be reused. Do not copy DPAPI files between machines or commit them.

Auth resets only the reserved administrator through the local API, tests initial setup, password changes, rotation, replay and logout, and updates the DPAPI current password. Extended performs ten rounds of eight concurrent refreshes and tests expiry, tampering and deactivation. Its finally block re-enables only the reserved account with integrated SQL authentication. Browser exercises Arabic/English CRUD, uploads, contact messages and Live Editor, then protects storage state with DPAPI. PostRestart reads that state, checks persisted fields and exact upload bytes, deletes the browser suite's content through the UI, tests rejected uploads and logs out. Contact messages, audit rows, synthetic Live Editor text and some uploaded fixtures remain isolated; this suite does not claim complete cleanup.

Browser and PostRestart are a pair. Run PostRestart promptly (within the configured token lifetime), preserving the signing key. Do not run Auth/Extended between them because those suites revoke sessions. Run `Test-Step6Probe.ps1` after an API restart or after the login rate-limit window has elapsed; it deliberately expects validation status 400 and will fail if prior tests exhausted the login allowance. Do not disable rate limiting to pass it.

Results, screenshots, record IDs and browser state are generated only under ignored `.step6-local/`. Scripts fail on failed checks and preserve failed attempts. The wrapper suppresses the in-memory password handoff from console output. Keep raw local evidence outside commits; only these reusable scripts, synthetic inline PNG/PDF fixtures, instructions and package lock belong in review candidates.
