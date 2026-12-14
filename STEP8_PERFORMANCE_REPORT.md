# Step 8 — Full-stack performance report

Date: 2026-12-11–12, Africa/Cairo. Applies to both repositories. **Step 8 local optimization and regression acceptance: PASS. Performance targets: PARTIALLY MET. Production: NO-GO.**

## 1. Executive summary

Preserved and verified all **74 frontend + 52 backend pending Step 7 files** before source edits. Exact-byte recovery of all 126 files and both history bundles passes. All 51,240 inventoried prior evidence hashes match at verification. No staging, commit, merge, push, deployment, production database/API write, external load test, dependency upgrade or destructive Git operation occurred.

Applied measured, narrow changes: lazy public layout, five fresh Live Editor requests per navigation/language instead of fifteen successful requests at startup, reuse of those responses for delayed DOM targets without repeated matching-text writes, preparation of GSAP reveals near their existing viewport trigger, cancellation of resize refresh timers, precompressed static build delivery, and one fresh SQL session-validation query instead of two. UI structure, branding, content, route behavior, supported uploads and dormant Three.js/video source remain intact. Desktop improves; mobile LCP and some TBT/score targets remain missed.

An intermittent original cross-tab browser assertion prompted deterministic tests that confirmed two existing refresh races: publication happened after releasing the Web Lock, and a late old-token 401 could request another rotation after a new token was stored. Publication now occurs inside the lock; late failures retry the already-rotated token, with the failed request token passed into lock arbitration. Logout epoch/current-storage checks remain authoritative. Both new tests failed before the fix (38 existing checks passed) and pass afterward (40/40); the unchanged original 18-check security suite also passes three consecutive serial repeats. These repetitions are not added to the distinct final-check total.

Final executed test groups contain **245 successful checks** (40 frontend tests, 24 discovered xUnit tests, original console/SQL/browser/security groups, new static-server and browser checks). Builds, audits, restart snapshots and production-profile/fail-fast probes are separate gates. No unexecuted check is included.

## 2. Reproducible baseline and measurement configuration

- Angular 22.3.3, TypeScript 6.0.3, Vitest 5.1.2; Node 24.22.1/npm 11.19.1. API targets .NET 10; the installed build SDK reports 11.0.100. SQL Server 2025 Express LocalDB 17.0.4025.3. Windows workstation: 12 logical CPUs, 16,794,451,968 bytes RAM.
- Optimized `production,security-acceptance` builds, never Angular Development builds, connect only to `http://localhost:5002/api`. Normal production output was built separately and **never served or connected to its configured live API**. Its build/CSP metadata is retained separately.
- SQL acceptance target: **(localdb)\ZytonaaStep6Fresh / ZytonaaStep6Fresh_Acceptance_20261210**. HTTP dataset before acceptance: 6 categories, 5 products, 3 news, 7 PDFs, 3 Live Editor entries, 80 media records and 1 administrator. No MainInfo record exists: its public GET correctly returns 404. That fact is included in load results.
- Lighthouse **13.8.0**, installed locally with a lockfile; system Chrome, headless, extensions absent, navigation performance category. **3 cold-cache samples for every Arabic/English × mobile/desktop × /, /products, /admin/login combination: 36 before + 36 after**. Each run explicitly clears browser HTTP cache and seeds the language; local storage is otherwise retained. Mobile: 412×823, DPR 1.75, 150 ms RTT, 1638.4 Kbps, 4× CPU simulation. Desktop: 1350×940, DPR 1, 40 ms RTT, 10,240 Kbps, 1× CPU. Raw reports preserve full settings, browser version and warnings.
- The first diagnostic Lighthouse pass overlapped SQL investigation; it is retained under `lighthouse-baseline-first-pass/` and excluded from final before/after tables. The controlled repeat uses the preserved original build/server, with the profiler idle. The public API query code is unchanged between those frontend measurements. No browser benchmark runs concurrently with load testing.
- An unrelated development listener occupied IPv6 ::1:4200 during final acceptance. The original test URLs/assertions are preserved; an acceptance-only Playwright launch preloader maps localhost to 127.0.0.1 so the verified optimized IPv4 server receives those requests. The unrelated listener was left running. This override is not used in Lighthouse measurements.
- Browser profiles: 3 samples for each language/route; desktop viewport 1350×940. CDP Performance/Network capture heap, task/layout time and waterfall; Event Timing observes actual click/input/keyboard interactions at its supported **16 ms reporting threshold**, with timing quantization. Admin profile measures navigation-to-network-idle plus a **fixed 1.5 s observation interval**, not a claim of application-interactive time. Public interaction includes a service expansion and product search; admin interaction uses search/keyboard navigation.
- Local load: sequential matched original/final API runs on loopback 5003/5002, same settings/runtime/SQL instance, no competing load. Warm-up **60 completed sequential requests**, then **15 seconds each at concurrency 1, 4 and 8**. Each request is fully consumed. CPU/RAM sampled approximately once per second. These bounded public GETs do not exercise throttled login/contact policies; the unchanged security suite separately verifies 429 enforcement.
- Values below are **median [minimum–maximum]**, n=3 unless stated. HTTP request distributions have their own large sample counts. Shared Windows scheduling, font/CDN timing and short synthetic runs create variability; small deltas are not causal proof. These are synthetic lab measurements, **not real-user Core Web Vitals/INP or production capacity certification**.

## 3. Confirmed bottlenecks

Chrome observed 15 Live Editor requests on public startup, one for each of five sections at three DOM retry times. GSAP computed-style calls were prominent in the saved CPU profile; distant section reveal setup contributed avoidable initial work. Initial assets were delivered uncompressed and without explicit immutable fingerprint caching by the prior acceptance server. Public layout code was eager even for administrator routes. Regular JWT validation materialized the user including its password hash, then queried the refresh session separately.

An EF sibling-collection join can multiply company addresses × phones, confirmed by actual plans and a 50×50 fixture. Splitting it improves that large fixture but worsens the small case and adds two SQL round trips, so **it was not applied**. Existing read paths already use AsNoTracking and route components are already lazy. No measured N+1 defect or index change was justified by the tested dataset.

## 4. Applied optimizations and preserved behavior

| Change | Reason and boundary |
| --- | --- |
| Public layout loadComponent | Moves public-only layout code out of the initial/admin path. Existing child routes and scrolling page remain. |
| Live Editor response reuse | One fresh response per section, DOM application immediately and at 250/1000 ms; request retries occur only after failures. Coalesces lifecycle notifications, cancels old language/navigation work and avoids rewriting matching text/image sources. No response retained across refresh cycles. |
| Near-viewport GSAP preparation | IntersectionObserver with 50% bottom margin prepares reveals before the existing top-82% ScrollTrigger. Same durations, easing, stagger and final styles; observer/context/timers cleaned on destroy. Reduced-motion behavior retained. |
| Static delivery | Precomputes gzip and Brotli quality 6 for public build text. Vary: Accept-Encoding; immutable one-year policy only for fingerprinted JS/CSS/fonts; HTML, probes and unhashed paths use no-store. Never proxies or caches API/upload responses. |
| SQL session validation | One projection with correlated EXISTS, no hash materialization, no account/session cache. Original ordinal .NET role/email comparisons retained to avoid permissive SQL collation behavior. Setup/password-version path, hashing and account-row locks are unchanged. |

The client refresh fix publishes shared results before releasing Web Locks and reuses a newer token for delayed 401s. Server-side JWT, active-session and account checks still run on every retry. The consolidated SQL predicate retains database-side GETUTCDATE evaluation for expiry.

No speculative signals/OnPush rewrite, framework upgrade, feature removal, pagination contract change, image derivative, upload re-encoding, new cache infrastructure or index/migration was introduced. Existing font weights/branding and fixed image containers remain; below-fold image loading already exists. Animation/platform-browser-dynamic and install-script/deprecation notices were reviewed and left for a deliberate future migration. Three.js contributes **zero emitted JavaScript inputs** in both stats inventories; its source/dependencies remain installed and dormant.

## 5. Lighthouse before/after

Milliseconds for LCP/TBT; CLS unitless. Every cell is median [min–max], n=3.

| Scenario | Score before | Score after | LCP before → after | TBT before → after | CLS before → after |
| --- | --- | --- | --- | --- | --- |
| ar mobile / | 46 [45–53] | 66 [62–67] | 10827 [10368–11223] → 5848 [5810–6383] | 588 [396–646] → 335 [329–424] | 0.0062 [0.0061–0.0062] → 0.0022 [0.0000–0.0024] |
| ar mobile /products | 48 [47–61] | 67 [63–86] | 11013 [5226–11062] → 5813 [2787–6296] | 555 [286–594] → 330 [255–388] | 0.0061 [0.0061–0.0061] → 0.0024 [0.0000–0.0024] |
| ar mobile /admin/login | 100 [100–100] | 100 [100–100] | 677 [604–680] → 603 [603–677] | 60 [51–88] → 71 [48–86] | 0.0136 [0.0136–0.0140] → 0.0004 [0.0000–0.0130] |
| ar desktop / | 88 [88–88] | 97 [97–97] | 2241 [2240–2308] → 1279 [1279–1282] | 39 [33–50] → 27 [25–30] | 0.0096 [0.0096–0.0097] → 0.0009 [0.0009–0.0009] |
| ar desktop /products | 88 [88–88] | 97 [97–100] | 2245 [2240–2297] → 1289 [162–1292] | 34 [33–47] → 30 [29–31] | 0.0098 [0.0096–0.0098] → 0.0009 [0.0009–0.0009] |
| ar desktop /admin/login | 100 [100–100] | 100 [100–100] | 163 [163–163] → 161 [161–162] | 0 [0–0] → 0 [0–0] | 0.0067 [0.0067–0.0070] → 0.0065 [0.0001–0.0067] |
| en mobile / | 53 [52–54] | 73 [73–73] | 10820 [10769–10823] → 5515 [5515–5516] | 377 [363–419] → 172 [169–173] | 0.0062 [0.0062–0.0062] → 0.0000 [0.0000–0.0000] |
| en mobile /products | 53 [51–64] | 90 [73–91] | 10762 [5123–10815] → 2665 [2646–5518] | 381 [220–438] → 176 [167–176] | 0.0062 [0.0061–0.0062] → 0.0000 [0.0000–0.0004] |
| en mobile /admin/login | 100 [99–100] | 100 [100–100] | 604 [603–670] → 662 [602–665] | 69 [55–139] → 61 [47–75] | 0.0007 [0.0007–0.0007] → 0.0007 [0.0000–0.0009] |
| en desktop / | 90 [87–91] | 97 [97–97] | 2084 [1950–2178] → 1257 [1239–1259] | 45 [23–114] → 16 [15–16] | 0.0099 [0.0096–0.0100] → 0.0069 [0.0069–0.0069] |
| en desktop /products | 89 [89–100] | 97 [97–100] | 2097 [163–2138] → 1238 [162–1320] | 54 [24–76] → 23 [15–48] | 0.0098 [0.0097–0.0098] → 0.0069 [0.0069–0.0069] |
| en desktop /admin/login | 100 [100–100] | 100 [100–100] | 163 [162–163] → 162 [161–162] | 0 [0–0] → 0 [0–0] | 0.0002 [0.0002–0.0002] → 0.0002 [0.0000–0.0002] |

FCP and Speed Index in milliseconds; total transferred bytes are Lighthouse-observed navigation values, not arithmetic sums of source files.

| Scenario | FCP before → after | Speed Index before → after | Median transfer bytes before → after |
| --- | --- | --- | --- |
| ar mobile / | 5346 [5037–5346] → 2803 [2767–2928] | 5346 [5037–5346] → 2803 [2767–2928] | 1761408.00 → 721708.00 |
| ar mobile /products | 5228 [5226–5274] → 2787 [2734–2841] | 5228 [5226–5274] → 2787 [2734–2841] | 1761408.00 → 721733.00 |
| ar mobile /admin/login | 677 [604–680] → 603 [603–677] | 938 [933–939] → 964 [959–973] | 1217572.00 → 333210.00 |
| ar desktop / | 163 [163–164] → 162 [162–163] | 1066 [1032–1070] → 681 [630–706] | 2079954.00 → 1040253.00 |
| ar desktop /products | 163 [163–164] → 162 [162–162] | 1055 [1051–1091] → 691 [641–699] | 2079989.00 → 1040325.00 |
| ar desktop /admin/login | 163 [163–163] → 161 [161–162] | 229 [228–230] → 248 [245–255] | 1217644.00 → 333191.00 |
| en mobile / | 5132 [4963–5176] → 2660 [2658–2661] | 5132 [4963–5176] → 2660 [2658–2661] | 1723002.00 → 684476.00 |
| en mobile /products | 5123 [4977–5178] → 2663 [2646–2665] | 5123 [4977–5178] → 2663 [2646–2665] | 1723002.00 → 684476.00 |
| en mobile /admin/login | 604 [603–670] → 662 [602–665] | 930 [895–986] → 961 [897–993] | 1199148.00 → 314685.00 |
| en desktop / | 163 [163–165] → 162 [162–162] | 960 [936–1036] → 596 [591–699] | 1732112.00 → 1012121.00 |
| en desktop /products | 163 [163–165] → 162 [162–162] | 984 [976–1027] → 700 [669–723] | 1732121.00 → 1012137.00 |
| en desktop /admin/login | 163 [162–163] → 162 [161–162] | 254 [250–268] → 249 [222–262] | 1199190.00 → 314733.00 |

Targets remain score ≥90, LCP ≤2500 ms, CLS ≤0.1, TBT ≤200 ms. Desktop home satisfies these targets in the final samples; mobile home LCP and Arabic mobile blocking/score remain over target. Retained entrance animations, public-page rendering and the shared scrolling page/chunk dependency chain remain costs. No content was hidden or feature removed to change scores.

## 6. Bundle, network, execution, memory and interaction

Build-file byte counts below. Gzip is zlib default compression; Brotli quality 6 matches the maintained local server. These are lossless computed representations; serving negotiation tests confirm exact decoded bytes.

| Build | Group | Files | Raw bytes | Gzip bytes | Brotli bytes |
| --- | --- | --- | --- | --- | --- |
| baseline | initial JS | 3 | 535765 | 161712 | 153131 |
| baseline | initial CSS | 1 | 343470 | 50329 | 44833 |
| baseline | all lazy JS | 20 | 504561 | 150044 | 142020 |
| after | initial JS | 3 | 491454 | 151471 | 143791 |
| after | initial CSS | 1 | 343470 | 50329 | 44833 |
| after | all lazy JS | 26 | 551911 | 163214 | 154948 |

Initial JavaScript is reduced from **535,765 to 491454 bytes**. Lazy output remains route-separated; final public-layout/public-landing and all administrator chunks are listed with raw/gzip/Brotli bytes and source inputs in `after/bundles.json`. No administrator component input is present in initial JS. CSS remains approximately 343.47 kB raw; home **15.84 kB** and about **11.04 kB** component budget warnings remain below the unchanged 16 kB error limit. No budget was increased.

Public/navigation profiles, n=3; JS heap MiB and CDP task/layout milliseconds. Request totals include normal font/map/image traffic; APIs remain loopback-only.

| Scenario | Requests before → after | Live Editor before → after | JS heap MiB before → after | Task ms before → after | Layout ms before → after |
| --- | --- | --- | --- | --- | --- |
| ar / | 58 [57–58] → 54 [53–54] | 15 [15–15] → 5 [5–5] | 9.61 → 9.40 | 906.45 → 819.27 | 365.15 → 280.86 |
| ar /products | 58 [57–58] → 54 [53–54] | 15 [15–15] → 5 [5–5] | 9.74 → 9.48 | 763.96 → 658.36 | 277.92 → 260.22 |
| ar /admin/login | 16 [16–16] → 17 [17–17] | 0 [0–0] → 0 [0–0] | 7.14 → 6.90 | 179.69 → 158.18 | 48.05 → 49.39 |
| en / | 54 [54–55] → 50 [50–51] | 15 [15–15] → 5 [5–5] | 9.61 → 9.41 | 674.52 → 631.37 | 201.48 → 198.99 |
| en /products | 55 [55–55] → 51 [50–51] | 15 [15–15] → 5 [5–5] | 9.71 → 9.48 | 651.80 → 626.74 | 198.83 → 176.40 |
| en /admin/login | 14 [14–14] → 15 [15–15] | 0 [0–0] → 0 [0–0] | 7.12 → 6.90 | 178.24 → 124.47 | 43.83 → 32.76 |

Administrator navigation profile, n=3 (includes fixed observation interval noted above):

| Workflow | Ready observation ms before → after | API responses before → after | JS heap MiB before → after |
| --- | --- | --- | --- |
| ar /admin/overview | 2404 [2398–2684] → 2372 [2360–2380] | 2 [2–2] → 2 [2–2] | 8.94 → 8.75 |
| ar /admin/products | 2640 [2583–2854] → 2302 [2298–2351] | 4 [4–4] → 4 [4–4] | 8.14 → 8.00 |
| ar /admin/live-editor | 3266 [3133–3387] → 2505 [2480–2523] | 25 [25–25] → 15 [15–15] | 16.92 → 17.19 |
| en /admin/overview | 2502 [2434–2516] → 2314 [2292–2329] | 2 [2–2] → 2 [2–2] | 8.94 → 8.72 |
| en /admin/products | 2330 [2318–2401] → 2414 [2370–2415] | 4 [4–4] → 4 [4–4] | 8.16 → 8.01 |
| en /admin/live-editor | 2637 [2633–2638] → 2505 [2448–2528] | 25 [25–25] → 15 [15–15] | 17.07 → 17.21 |

Supported Event Timing observations are shown as observed event count and duration range. A missing entry means no reportable ≥16 ms event was observed, **not zero latency**. These samples do not establish field INP or a universal improvement.

| Build | Interaction scenario | Recorded events | Duration ms |
| --- | --- | --- | --- |
| baseline | ar / | 9 | 104–240 |
| baseline | ar /products | 9 | 112–128 |
| baseline | ar /admin/login | 0 | No event ≥16 ms recorded |
| baseline | en / | 9 | 112–112 |
| baseline | en /products | 9 | 112–112 |
| baseline | en /admin/login | 0 | No event ≥16 ms recorded |
| baseline | ar /admin/overview | 8 | 16–32 |
| baseline | ar /admin/products | 12 | 16–48 |
| baseline | ar /admin/live-editor | 12 | 32–48 |
| baseline | en /admin/overview | 10 | 16–32 |
| baseline | en /admin/products | 12 | 16–48 |
| baseline | en /admin/live-editor | 12 | 32–48 |
| after | ar / | 9 | 96–264 |
| after | ar /products | 9 | 88–96 |
| after | ar /admin/login | 0 | No event ≥16 ms recorded |
| after | en / | 9 | 88–112 |
| after | en /products | 9 | 96–104 |
| after | en /admin/login | 0 | No event ≥16 ms recorded |
| after | ar /admin/overview | 9 | 16–40 |
| after | ar /admin/products | 11 | 16–48 |
| after | ar /admin/live-editor | 12 | 40–64 |
| after | en /admin/overview | 9 | 16–40 |
| after | en /admin/products | 12 | 16–48 |
| after | en /admin/live-editor | 12 | 40–64 |

Raw resource timing/network waterfalls, long-task entries, CDP metrics and event samples are retained in both `browser-profile.json` and `admin-profile.json` files. Lighthouse raw reports retain script execution/main-thread breakdown. Browser memory numbers are JavaScript heap, not total Chrome/GPU memory; GPU memory and energy were not quantified.

## 7. API latency and bounded load

| Build | Concurrency | Completed responses | Median ms | p95 ms | p99 ms | All-response RPS | HTTP statuses |
| --- | --- | --- | --- | --- | --- | --- | --- |
| before | 1 | 5651 | 2.17 | 5.97 | 7.86 | 376.69 | {"200":4709,"404":942} |
| after | 1 | 7857 | 1.81 | 2.88 | 3.43 | 523.75 | {"200":6548,"404":1309} |
| before | 4 | 34691 | 1.61 | 2.64 | 3.60 | 2312.54 | {"200":28909,"404":5782} |
| after | 4 | 34287 | 1.60 | 2.80 | 3.73 | 2285.48 | {"200":28573,"404":5714} |
| before | 8 | 44657 | 2.43 | 4.37 | 7.56 | 2976.61 | {"200":37214,"404":7443} |
| after | 8 | 39662 | 2.78 | 4.81 | 8.11 | 2643.53 | {"200":33052,"404":6610} |

The mix comprises localized categories, paged products, paged published news, main-info, translations and Live Editor GETs. **All 404s belong to the absent MainInfo record**; they are reported separately and are not application successes. All-response RPS includes them; successful 200 RPS is about five-sixths of the total. There were no network errors, 5xx or unexpected throttling in these matched runs. Rate limiting was never disabled. At concurrency 8 final throughput is lower and tail latency is higher; no general public-API speedup is claimed. Detailed per-endpoint medians/p95/p99 are in each matched load JSON.

## 8. SQL execution plans, query counts and scale

Measured regular session validation: 30 samples after two warm-ups, one synthetic user and **1000 refresh-session rows** on the same LocalDB instance in the separate `ZytonaaStep8_Performance_20261211` database. Before performs two commands; after one. Medians/ranges are in `sql/session-comparison.json`; all synthetic rows are rolled back. Actual execution plans/IO/time for both query forms are retained as `session-*.sqlplan` and IO JSON. The one-query test verifies current revocation, expiry, inactivity, setup state, missing password, wrong session and exact role/email comparisons using real SQL.

| Case | Commands | n | Median ms | Range ms |
| --- | --- | --- | --- | --- |
| Original two-query | 2 | 30 | 0.93 | 0.75–1.71 |
| Combined final | 1 | 30 | 0.63 | 0.54–1.15 |

MainInfo join comparison: one synthetic company, 0×0 then 50×50 child rows, 10 measured samples after two warm-ups. Actual joined plan returns **2500 rows** at 50×50; split statements return 1 + 50 + 50. The large joined run records **155 logical reads** versus approximately 12 across split statements. Splitting is not applied because the small case is slower and current acceptance MainInfo is absent. Plans, actual row counts and STATISTICS IO/TIME are under `sql/actual-*`; no new index is claimed.

| Children | Query shape | Commands | Median ms | Range ms |
| --- | --- | --- | --- | --- |
| 0×0 | Existing single join | 1 | 0.48 | 0.35–0.59 |
| 0×0 | Split (rejected) | 3 | 1.06 | 0.79–1.56 |
| 50×50 | Existing single join | 1 | 30.97 | 24.85–42.87 |
| 50×50 | Split (rejected) | 3 | 1.80 | 1.68–2.09 |

The additional scale fixture uses **10,000 products, 8000 active**, and profiles the existing paged/unpaged controller contracts; dataset and all measured samples/command counts are in `sql/volume-comparison.json`. Actual controller query profiling on this synthetic database (other content tables empty, MainInfo 50×50, 1000 sessions) records:

| Controller scenario | Samples | SQL commands | Median ms | Range ms |
| --- | --- | --- | --- | --- |
| categories-ar | 10 | 1 | 0.29 | 0.24–0.59 |
| products-en-page12 | 10 | 2 | 29.17 | 20.42–33.39 |
| news-ar-page6 | 10 | 2 | 0.75 | 0.44–0.88 |
| pdfs-en | 10 | 1 | 0.70 | 0.46–1.10 |
| main-info-en-50x50 | 10 | 1 | 18.01 | 14.28–24.39 |
| translations-ar | 10 | 1 | 0.66 | 0.51–0.85 |
| live-edits-en | 10 | 1 | 0.27 | 0.20–0.51 |

Existing unique token-hash and account-primary-key lookups support validation. Index inventory is retained. No index/migration was added, so migration forward/rollback is not applicable; source rollback is the separately replay-verified Step 8 patch/before tree. Existing account-row UPDLOCK/HOLDLOCK transaction guarantees were preserved and rerun through the real SQL race/refresh suites. Those tests demonstrate concurrency correctness; no production lock-wait/capacity certification is claimed.

## 9. Cache strategy and invalidation evidence

No server-side content, JWT, revocation, credential, administrator, private response or PDF cache was added. Public product/category/news/translation/Live Editor responses still query SQL; CRUD publication/deactivation and active-PDF authorization remain fresh. Existing public MainInfo memoization is language-keyed and invalidates after a successful update in the same application service. Its new tests verify sharing/language separation, both-language invalidation and negative-cache removal. Already-rendered independent tabs are not a push-update channel; a new fetch/reload is required for remote edits.

The optimized Arabic/English browser suite verifies newly created products/news, removal of inactive/unpublished content, denied inactive PDFs, exact image/PDF bytes and Live Editor edits visible after navigation. New browser checks verify five fresh localized snapshots on a language switch and correct section reveal/reduced-motion behavior. Existing upload originals are untouched. Immutable fingerprint caching requires production hosts to retain/version old assets safely; HTML and CSP must remain tied to the same final build. No Redis or external cache service was introduced.

## 10. CPU, memory and storage

Matched load resource samples; CPU percent is total consumed CPU divided by wall duration and **12 logical CPUs**, not a single-core percentage. Working-set/private-byte values are observed maxima.

| Build | Process | Samples | CPU seconds | CPU % of machine | Max working set MiB | Max private MiB |
| --- | --- | --- | --- | --- | --- | --- |
| baseline | dotnet | 48 | 114.52 | 19.94 | 150.69 | 69.61 |
| baseline | sqlservr | 48 | 34.66 | 6.04 | 229.93 | 559.03 |
| after | Zytonaa.Api | 45 | 97.89 | 18.24 | 158.38 | 70.78 |
| after | sqlservr | 45 | 35.30 | 6.58 | 214.18 | 562.64 |

Original-upload subset verification and restart comparison are in `original-upload-preservation.json` and `restart-persistence-comparison.json`. Original 80 files retain their original SHA-256 hashes. Acceptance adds explicit synthetic uploads; those additions are distinguished from the preserved original subset. The full selected SQL count/file snapshot taken immediately before and after restarting both API and LocalDB matches. Disposable scale rows are rolled back; the empty profiling schema is retained locally for repeatability.

## 11. Security and regression acceptance

| Executed gate | Result | Private evidence under workspace .step8-evidence |
| --- | --- | --- |
| Clean frontend npm ci | PASS | frontend-ci.log |
| Frontend unit tests | 40/40; original 33 retained | frontend-tests-complete.log |
| Optimized local and normal production builds | PASS; unchanged CSS warnings | frontend-build-final.log; production-build.log |
| Full/production npm audit | 0 reported vulnerabilities | frontend-audit.json; frontend-production-audit.json |
| Backend locked restore / Release solution and console build | PASS; final solution 0 warnings/errors | backend-restore.log; backend-build-final.log; checks-restore.log; checks-build.log |
| Discovered real xUnit suite | 24/24; original 23 retained; 0 skipped | backend-tests-final.log |
| Original console checks | 25/25 | security25-final.log |
| Real SQL Auth / Extended | 24/24; 5/5 | auth-results.json; extended-results.json |
| Arabic/English optimized browser | 27/27 | browser-results.json |
| API + LocalDB restart persistence | 28/28; exact snapshot comparison | postrestart-results.json; restart-persistence-comparison.json |
| Original HTTP probes | 19/19 | http-probe-final.log |
| Step 7 security regression | 18/18 | security-results.json |
| Optimized report-only / enforced CSP | 15/15; 15/15 | optimized-report-only-results.json; optimized-enforced-results.json |
| New static delivery / public performance checks | 1/1; 4/4 | static-server-tests.log; public-performance-results.json |
| API/test/console direct + transitive NuGet audit | 0 reported vulnerabilities in all three | backend-audit.json; test-audit.json; checks-audit.json |
| Acceptance clean install/audit; Lighthouse harness audit | 0 reported vulnerabilities | acceptance-ci.log; acceptance-audit.json; harness-audit.json |
| Local Production-profile and fail-fast | PASS; live200, unavailable ready503, HSTS, upload307, both configuration failures before serving | production-probe-results.json; failfast-results.json |
| Recovery and preserved evidence | 126 exact-byte recoveries; bundles verified; 51,240 prior evidence hashes match | recovery-verification.json; prior-evidence-verification.json |

Final optimized acceptance index SHA-256: `6951754133fb628583e7aa6465fb259ecf1dc56df5d2e9e76084686d6f3b7dfe`. Its generated hashes are `'sha256-8/qZaTZafkAj8FOOLokNy4qGKN9nE2MlSAWWxJW4MCg=' 'sha256-LMY6wYoFV9I4wWzxaq1N/dTpl4iurQktw706UCHK3vM='`; the enforced local header contains them and passes the original parser-inserted script rejection test. Normal production output has its separate index/hash inventory in `final-csp.json`; its live API was never exercised. Actual deployed frontend headers/TLS remain unverified.

Earlier failed/interrupted harness attempts are retained, including profiler build-lock/empty-company attempts, interruption-contaminated load/admin samples and the first response-reuse version that still fetched redundantly. They are not counted as passes. The first Step 8 API launch used the maintained Step 7 runtime destination while evidence inventory was still running; its complete appended log is retained separately and its inventoried prefix was restored, with all inventoried hashes rechecked. No recovery bundle or logical Step 6/7 candidate was overwritten. Tests/assertions were not disabled.

The first restart snapshot comparison ran after the preserved PostRestart suite deliberately deleted its synthetic CRUD records. That expected cleanup mismatch was retained, then the snapshot comparison was moved immediately after restart, before cleanup, and passed on a repeated real restart. Private launcher exit-state/preload-path failures and the before-fix refresh regressions are retained separately; the reserved synthetic account was recovered through the authenticated setup API after an interrupted harness setup.

## 12. Unchanged, worsened and unavailable metrics

Mobile LCP remains above 2.5 s; some mobile score/TBT targets remain missed. Individual login and public samples regress or vary; all ranges are retained above. Concurrency-8 public throughput/tails worsen despite no change to those query paths, so a broad API speedup is not asserted. CSS size/budget warnings and font weights remain unchanged. Heap values are reported even where higher; they are short-lived lab observations, not leak proof. GPU energy/memory, deployed multi-host lock contention, real-user CWV/INP and production-scale capacity were not measured. The local static-delivery improvement is not automatically installed on a production host.

## 13. Remaining production prerequisites (Step 7 risks retained)

Production remains **NO-GO** until independently verified: managed fresh signing secrets (never reuse Git-history keys), historical credential/opaque scanner owner review and real rotation if used; explicit HTTPS hosts/CORS/proxies; actual frontend CSP/hash/header/HSTS deployment; TLS and cookie/SameSite behavior behind the real proxy; SQL connectivity/readiness/permissions/capacity; durable media volumes and exercised backup/restore; production rollback and monitoring; target-platform/native SkiaSharp deployment and decode validation (Windows tested here, Linux needs matching native assets); real scanner/quarantine/full-PDF semantic safety integration if required (current envelope checks do not prove benign PDFs).

localStorage access-token XSS exposure, necessary style unsafe-inline, Chrome-only Web Locks cross-tab certification, other-browser/mobile/accessibility certification, distributed throttling and deployed multi-node behavior remain. SQL locks serialize session operations, but already-authorized in-flight requests can finish. Logout still revokes every account session. Existing tracked historical browser artifacts remain pending owner-approved archival; no historical key/history cleanup was silently performed. Dormant Three.js/video need dedicated runtime/CSP testing before activation. Test-only localhost origins must not be deployed. Local synthetic successes and zero dependency advisories do not certify production security.

## 14. Changed files and Git status

Step 8 incremental files only (earlier Step 6/7 work remains in the full candidate):

| Repository | File |
| --- | --- |
| Zytonaa | `.gitignore` |
| Zytonaa | `STEP8_PERFORMANCE_REPORT.md` |
| Zytonaa | `scripts/serve-security-build.cjs` |
| Zytonaa | `scripts/serve-security-build.spec.cjs` |
| Zytonaa | `src/app/Feature/public-landing/public-landing.component.ts` |
| Zytonaa | `src/app/app.routes.ts` |
| Zytonaa | `src/app/layouts/public-layout/public-layout.component.spec.ts` |
| Zytonaa | `src/app/layouts/public-layout/public-layout.component.ts` |
| Zytonaa | `src/app/shared/interceptors/auth.interceptor.spec.ts` |
| Zytonaa | `src/app/shared/interceptors/auth.interceptor.ts` |
| Zytonaa | `src/app/shared/services/auth/auth.service.spec.ts` |
| Zytonaa | `src/app/shared/services/auth/auth.service.ts` |
| Zytonaa | `src/app/shared/services/live-editor/live-editor.service.spec.ts` |
| Zytonaa | `src/app/shared/services/live-editor/live-editor.service.ts` |
| Zytonaa | `src/app/shared/services/main-info/main-info.service.spec.ts` |
| ZaytonaBE | `.gitignore` |
| ZaytonaBE | `STEP8_PERFORMANCE_REPORT.md` |
| ZaytonaBE | `scripts/Invoke-Step8Performance.ps1` |
| ZaytonaBE | `src/Zytonaa.Api/Program.cs` |
| ZaytonaBE | `src/Zytonaa.Api/Security/AdminSessionValidation.cs` |
| ZaytonaBE | `tests/Zytonaa.Security.Tests/SessionQueryTests.cs` |
| ZaytonaBE | `tests/step8-acceptance/public-performance.cjs` |

| Repository | Branch | Unchanged HEAD | Full pending files | Index |
| --- | --- | --- | --- | --- |
| Zytonaa | master | 23341467a9a1a30b6d29c65087a758c64828643f | 80 | Empty |
| ZaytonaBE | master | d95e7a3e30d4bd302c31c99c5f5971f0029c4a56 | 57 | Empty |

Full final Git status is retained in each commit-candidate JSON and `final-verification.json`; private state/builds/screenshots/keys/load artifacts are excluded. Both repositories explicitly ignore their Step 8 evidence directory. The original recovered Angular worktree and all previous branches/history bundles remain preserved.

## 15. Full and separate incremental review candidates

Private workspace `.step8-evidence/<repo>-commit-candidate.json` describes the full pending tree, including prior approved-to-review phases. `<repo>-step8-candidate.json` and `<repo>-step8.binary.patch` describe only Step 8 relative to the preserved Step 7 exact-byte tree; supplied old/new overlays and patch replay verify every after hash. Windows line endings are handled by authoritative exact-byte overlays. These are logical review candidates, **not commits**. No file was staged. Review a concrete candidate and explicitly approve staging/commit/push/merge/deployment separately; no such approval is implied here.

## 16. Step 8 decision

**PASS for completed local optimization and executed regression/security acceptance, with performance targets PARTIALLY MET.** Improvements and regressions are both measured, changes are recoverable, API/upload/security contracts remain covered, and all applicable requested local groups pass. This does not certify all numerical targets, all devices, production capacity or complete security.

## 17. Production decision

**NO-GO.** All Step 7 deployment/security prerequisites above remain unverified by a real deployment acceptance; no production release, access or mutation was performed.

Method references: [Lighthouse scoring and variability](https://developer.chrome.com/docs/lighthouse/performance/performance-scoring), [Event Timing reporting](https://developer.mozilla.org/en-US/docs/Web/API/PerformanceEventTiming), [EF Core sibling collection/split-query tradeoffs](https://learn.microsoft.com/en-us/ef/core/querying/single-split-queries). Evidence, not those references, supplies every numerical measurement in this report.
