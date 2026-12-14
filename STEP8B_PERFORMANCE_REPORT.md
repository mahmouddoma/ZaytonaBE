# Step 8B — Advanced Mobile Performance Optimization and Regression Investigation

## 1. Executive summary

**Local implementation/regression acceptance: PASS. Numerical performance targets: PARTIAL. Production: NO-GO.** All 245 original Step 8 checks were retained and rerun, together with one new real-SQL index regression and 12 font/layout checks: **258 passed, zero skipped**. Build, audit, migration, persistence and recovery gates are reported separately. These decisions cover the executed local scenarios only.

Retained changes self-host the exact existing Tajawal font files and replace the product ordering index with `(IsActive, DisplayOrder, NameAr)`. No application query, authorization, caching, animation timing, content or visual layout was changed. Synthetic product reads improved substantially; mobile rendering remains expensive. API throughput and Lighthouse results include regressions and broad variability. Neither an overall API speedup nor preservation of every desktop numerical target is established.

Final mobile medians: ar /: score 50, LCP 6678 ms, TBT 873 ms; ar /products: score 45, LCP 6983 ms, TBT 1164 ms; ar /admin/login: score 91, LCP 703 ms, TBT 385 ms; en /: score 63, LCP 6061 ms, TBT 492 ms; en /products: score 62, LCP 6092 ms, TBT 442 ms; en /admin/login: score 93, LCP 635 ms, TBT 330 ms. Full distributions and target counts appear below.

No files were staged or committed. No push, merge, deployment, live API test, production database write or production configuration change was performed. Private evidence is the new workspace sibling `../.step8b-evidence/`, outside both repositories; do not publish it.

## 2. Verified recovery baseline

Before source changes, the actual pending inventory was matched byte-for-byte to the completed Step 8 candidates: **80 frontend and 57 backend files**, empty indices. Complete tracked source plus pending/untracked files and lockfiles were snapshotted: 261 frontend and 78 backend files. Exact `.git` copies, refs/status, binary working patches and `--all` history bundles were preserved. Separate recovery trees were byte-verified, and bundles were verified. Final verification additionally clones those bundles into new mirror repositories and runs `git fsck --full`.

| Repository | Branch / unchanged HEAD | Baseline pending | History bundle SHA-256 |
| --- | --- | --- | --- |
| Zytonaa | master / `23341467a9a1a30b6d29c65087a758c64828643f` | 80 | `384c3598fab9a6f8f78ec92696670f4fe2f6c2bf2aa17c1eba8868c1e7318ca5` |
| ZaytonaBE | master / `d95e7a3e30d4bd302c31c99c5f5971f0029c4a56` | 57 | `be67d0db6ebbc0caa2450f7933e4703ccef7d3fb4cca9c63a5c82975ccde754a` |

Baseline manifest SHA-256: `1a951e6b16230faff8be96f0527fe9fe894edc0fc140658f8b95f68c1fb31d17`. `baseline/manifest.json` also records **57,989** previous evidence files. `final-verification.json` verifies their hashes again, original tests and lockfiles, source/recovery copies, original-upload bytes, unchanged refs/HEADs and empty indices. Prior Step 6/7/8 recovery artifacts remain intact.

The private directory ACL grants the current Windows account and SYSTEM access. Both repository ignore files exclude same-named evidence directories. Recovery never resets, cleans or overwrites the working repositories. SQL acceptance uses a COPY_ONLY/CHECKSUM backup restored into **`ZytonaaStep8B_Acceptance_20261212`** with new MDF/LDF files on the existing local isolated instance; the original acceptance database and original uploaded media remain separate. DPAPI-protected test state/media were copied into `local-state/`.

Before runtime acceptance, all 108 original uploaded files matched the copied bytes and a separate sealed `baseline-local-state/` was created with its own exact-copy manifest. That sealed state pairs with the pre-test SQL backup; mutable `local-state/` is used for test execution. Final verification checks both sealed-copy integrity and the unchanged original local-state files.

## 3. Confirmed root causes

Evidence: complete Lighthouse LHRs, first-valid-sample traces/devtools network logs for all 12 combinations, Chrome CPU profiles, CSS rule coverage, DOM/Zone instrumentation and Angular build input statistics. The authoritative interleaved five-sample cold series is in `completed-cold/` and `final-cold/`; every navigation has a fresh browser profile and a first-response cache audit. Observed LCP breakdown timings come from the trace, whereas the headline Lighthouse LCP is simulated: these are different timing domains and must not be added together. [Chrome LCP breakdown method](https://developer.chrome.com/docs/performance/insights/lcp-breakdown).

| Final route / device / language | Observed LCP selectors (sample counts) | Observed breakdown median ms |
| --- | --- | --- |
| / / mobile / ar | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (5) | timeToFirstByte: 3.9<br>elementRenderDelay: 2064.6 |
| /products / mobile / ar | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (5) | timeToFirstByte: 3.6<br>elementRenderDelay: 2352.1 |
| /admin/login / mobile / ar | `div.login-container > div.login-card > div.login-header > p` (5) | timeToFirstByte: 3.8<br>elementRenderDelay: 526.3 |
| / / desktop / ar | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (5) | timeToFirstByte: 4.1<br>elementRenderDelay: 2353.2 |
| /products / desktop / ar | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (4)<br>`nav.navbar > div.container > a.navbar-brand > strong` (1) | timeToFirstByte: 3.1<br>elementRenderDelay: 1984.2 |
| /admin/login / desktop / ar | `div.login-container > div.login-card > div.login-header > p` (4)<br>`div.login-container > div.login-card > div.login-header > h1` (1) | timeToFirstByte: 5.1<br>elementRenderDelay: 607.3 |
| / / mobile / en | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (4)<br>`nav.navbar > div.container > a.navbar-brand > strong` (1) | timeToFirstByte: 2.9<br>elementRenderDelay: 1788.7 |
| /products / mobile / en | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (3)<br>`nav.navbar > div.container > a.navbar-brand > strong` (1) | timeToFirstByte: 3.0<br>elementRenderDelay: 1768.9 |
| /admin/login / mobile / en | `div.login-container > div.login-card > div.login-header > p` (5) | timeToFirstByte: 3.8<br>elementRenderDelay: 406.1 |
| / / desktop / en | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (3)<br>`nav.navbar > div.container > a.navbar-brand > strong` (2) | timeToFirstByte: 3.9<br>elementRenderDelay: 1870.5 |
| /products / desktop / en | `div.product-stage > div.stage-card > span.stage-float > span.stage-name` (4)<br>`nav.navbar > div.container > a.navbar-brand > strong` (1) | timeToFirstByte: 3.3<br>elementRenderDelay: 1868.2 |
| /admin/login / desktop / en | `div.login-container > div.login-card > div.login-header > h1` (5) | timeToFirstByte: 6.4<br>elementRenderDelay: 435.5 |

Reported public LCP elements are text: animated product stage names, navbar branding and the hero heading in earlier diagnostics, rather than the hero image. One English mobile Products sample has a numerical LCP but no emitted node-breakdown detail; no exact element is asserted for that sample. Image discovery/preload or fetch-priority changes do not address the identified text LCPs. Image requests, source originals, responsive delivery/upload contracts and priorities were retained. Resource-load delay/duration are not applicable to these identified text elements. TTFB is a small part of observed public LCP; late text presentation and main-thread rendering dominate. Products navigation triggers the existing programmatic scroll, which contributes to route-specific LCP/CLS variability; it was not disabled for measurements.

Initial JavaScript totals 491,454 bytes across main (~376 KB), scripts and polyfills; the public lazy bundle is approximately 235 KB raw and includes GSAP and the public sections. The initial-to-public dynamic-import chain and full public DOM remain. Main-thread layout/style work, GSAP ScrollTrigger initialization and initial navbar geometry reads are measurable. The baseline home diagnostic has 570 DOM elements, 112 computed-style calls and seven geometry calls; Arabic ScrollTrigger.enable sampled about 355 ms, with about 421 ms layout and 264 ms style time. These diagnostic profiles are unthrottled mobile-viewport observations, not Lighthouse simulated CPU values or independent causal estimates.

GSAP RAF callbacks were already observed in the root/outside-Angular zone (365 recorded Arabic RAF callbacks; 120 root RAF callbacks in the later idle observation). No evidence supports an OnPush/zone rewrite here. Initial forced layout is the relevant cost. Moving ScrollTrigger registration earlier shifted the cost into PublicLayout.updateScrollState (about 291 ms Arabic / 160 ms English) without improving total task time; the experiment was reverted. [Angular profiling guidance](https://angular.dev/best-practices/zone-pollution).

| Diagnostic / language | DOM nodes | Style / geometry reads | Layout / style / script / task ms | Recorded RAF zones | Later idle Zone tasks |
| --- | --- | --- | --- | --- | --- |
| completed / ar | 570 | 112 / 7 | 421.4 / 263.7 / 116.3 / 1277.6 | `{"<root>":365}` | `{"<root>:requestAnimationFrame":120,"<root>:setInterval":9}` |
| completed / en | 570 | 112 / 7 | 175.4 / 250.0 / 111.7 / 1006.0 | `{"<root>":372}` | `{"<root>:requestAnimationFrame":122,"<root>:setInterval":8}` |
| final-accepted / ar | 570 | 112 / 5 | 674.9 / 560.2 / 330.5 / 2628.8 | `{"<root>":129}` | `{"<root>:setInterval":9,"<root>:requestAnimationFrame":223}` |
| final-accepted / en | 570 | 112 / 5 | 404.8 / 575.1 / 275.3 / 2314.2 | `{"<root>":301}` | `{"<root>:requestAnimationFrame":137,"<root>:setInterval":8}` |

Arabic and English share bundle/DOM structure but load different Unicode font subsets and have different text/layout costs. The baseline network profiles contain local frontend/API and fonts.gstatic.com; embedded maps remain available on interaction/scroll. No third-party analytics or dormant Three.js/video runtime was activated. All Tajawal weights/subsets are retained. Global CSS is about 343 KB raw, with roughly 92% unused in one home observation, but includes administrator and alternate-state styles. Lighthouse’s sampled render-blocking insight emitted no resource rows and zero estimated critical savings; that snapshot does not justify deleting shared CSS. No duplicated-JavaScript removal was supported by the retained build inputs.

The existing Bootstrap icon WOFF2 is 134,012 bytes; it remains shared by public and administrator icons. Subsetting it without complete dynamic-icon coverage could break existing states. Earlier network logs show Google font delivery over HTTP/3 and the local acceptance server over HTTP/1.1. Moving fonts onto the local origin changes connection sharing as well as origin setup; protocol/queue effects and host variability limit extrapolation to a production HTTP/2 or HTTP/3 deployment.

Live Editor reuse and DOM application remain the completed Step 8 implementation. The original four public-performance assertions rerun response reuse, navigation, language behavior and related functionality; no additional caching or stale-data behavior was introduced.

## 4. Applied and rejected optimizations

| Decision | Change / evidence |
| --- | --- |
| Applied | Self-host eight byte-identical Tajawal WOFF2 files (Arabic and Latin subsets; weights 400/500/700/800), keep font-display:swap and original Unicode ranges. Replace the external CSS import with local font declarations; no preload or over-fetch. License/provenance and SHA-256 evidence retained. |
| Applied | Replace, rather than duplicate, the existing product ordering index with (IsActive, DisplayOrder, NameAr). Actual SQL plans remove Sort and use the new index. No projection or controller changes. |
| Rejected / reverted | Earlier ScrollTrigger registration: cost moved to navbar layout rather than disappearing. Original component and all original frontend test bytes restored. |
| Rejected | Wide covering index and product projections: larger duplication/storage; after the narrow index, projected page 1 was slower and page 100 only marginally faster. |
| Rejected | MainInfo split queries: realistic 2-address/3-phone fixture is faster as one query; three-query split helps only synthetic 50×50 fan-out. |
| Rejected | OnPush/zone rewrites, new caches, lazy placeholders/deferrable sections, animation rescheduling or duration changes: no demonstrated safe benefit preserving existing behavior. |
| Rejected | Broad Bootstrap/shared CSS pruning, extra font preloads, image-priority changes for a text LCP, dependency upgrades or budget increases. |

The original fan-out timing (1,050 ms after a 350 ms + per-item 110 ms start) and hero entrance animations remain. Reaching the mobile targets may require a separately designed and approved rendering/animation architecture that preserves the intended appearance and interactions. Scores were not improved by hiding content or shortening animations.

## 5. Before/after Lighthouse results

Lighthouse 13.8.0, optimized `production,security-acceptance` builds, localhost API only. Mobile: 412×823, DPR 1.75, RTT 150 ms, throughput 1,638.4 Kbps, CPU slowdown 4. Desktop: 1350×940, DPR 1, RTT 40 ms, throughput 10,240 Kbps, CPU slowdown 1. Each navigation launches a fresh temporary browser profile; an empty asset-free HTML seed sets only language, and DevTools verifies that no first resource response comes from memory/disk/prefetch/service-worker cache. **60 completed-Step-8 and 60 final valid cold samples**, with 0 invalid timing attempts separately retained across 120 navigations. Five valid samples cover every combination. The offline normal production build was never served against its live API configuration.

The preserved frontend runs on IPv4 localhost:4200 and final frontend on localhost:4202, interleaved AB/BA by round. Both use the same final localhost:5002 API/index and isolated SQL dataset to control the frontend comparison; public query code and returned content are unchanged. Browser host resolution pins localhost to IPv4, leaving the user’s unrelated IPv6 development server untouched. Original Step 8/historical completion retain their three historical samples; those inherit their original measurement method and are not retroactively certified by the new cold-cache audits. Private empty seed files exist only in the copied acceptance build directories, not application source or the offline production build.

Cells are **median [minimum–maximum; population standard deviation σ]**. Timing units are ms, transfer units bytes. All valid slow samples are included. Full means/CV and raw values are retained in `performance-summary.json` and LHRs. These are shared-host lab observations, not real-user CWV or a randomized estimate of a font-only effect.

| Host calibration | Lighthouse benchmarkIndex median [min–max; σ] | Host user agent |
| --- | --- | --- |
| completed | 2015 [664–2961; σ 469] | Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36 |
| final | 2004 [910–3039; σ 448] | Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36 |

This diagnostic index describes the browser’s observed CPU calibration; it does not normalize scores or establish the reason for a timing change.

### Original Step 8 baseline (n=3)

| Lang / device / route | Score | LCP | TBT | CLS | FCP | Speed index | Transfer |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ar / mobile / / | 46 [45–53; σ 4] | 10827 [10368–11223; σ 349] | 588 [396–646; σ 107] | 0.006 [0.006–0.006; σ 0.000] | 5346 [5037–5346; σ 146] | 5346 [5037–5346; σ 146] | 1761408 [1703459–1761408; σ 27317] |
| ar / mobile / /products | 48 [47–61; σ 6] | 11013 [5226–11062; σ 2740] | 555 [286–594; σ 137] | 0.006 [0.006–0.006; σ 0.000] | 5228 [5226–5274; σ 22] | 5228 [5226–5274; σ 22] | 1761408 [1761408–1761433; σ 12] |
| ar / mobile / /admin/login | 100 [100–100; σ 0] | 677 [604–680; σ 35] | 60 [51–88; σ 16] | 0.014 [0.014–0.014; σ 0.000] | 677 [604–680; σ 35] | 938 [933–939; σ 3] | 1217572 [1217572–1217643; σ 33] |
| ar / desktop / / | 88 [88–88; σ 0] | 2241 [2240–2308; σ 32] | 39 [33–50; σ 7] | 0.010 [0.010–0.010; σ 0.000] | 163 [163–164; σ 0] | 1066 [1032–1070; σ 17] | 2079954 [2079907–2079977; σ 29] |
| ar / desktop / /products | 88 [88–88; σ 0] | 2245 [2240–2297; σ 26] | 34 [33–47; σ 6] | 0.010 [0.010–0.010; σ 0.000] | 163 [163–164; σ 0] | 1055 [1051–1091; σ 18] | 2079989 [2079984–2079991; σ 3] |
| ar / desktop / /admin/login | 100 [100–100; σ 0] | 163 [163–163; σ 0] | 0 [0–0; σ 0] | 0.007 [0.007–0.007; σ 0.000] | 163 [163–163; σ 0] | 229 [228–230; σ 1] | 1217644 [1217644–1217644; σ 0] |
| en / mobile / / | 53 [52–54; σ 1] | 10820 [10769–10823; σ 25] | 377 [363–419; σ 24] | 0.006 [0.006–0.006; σ 0.000] | 5132 [4963–5176; σ 92] | 5132 [4963–5176; σ 92] | 1723002 [1723002–1723002; σ 0] |
| en / mobile / /products | 53 [51–64; σ 6] | 10762 [5123–10815; σ 2671] | 381 [220–438; σ 93] | 0.006 [0.006–0.006; σ 0.000] | 5123 [4977–5178; σ 85] | 5123 [4977–5178; σ 85] | 1723002 [1723002–1723002; σ 0] |
| en / mobile / /admin/login | 100 [99–100; σ 0] | 604 [603–670; σ 31] | 69 [55–139; σ 37] | 0.001 [0.001–0.001; σ 0.000] | 604 [603–670; σ 31] | 930 [895–986; σ 38] | 1199148 [1199138–1199164; σ 11] |
| en / desktop / / | 90 [87–91; σ 2] | 2084 [1950–2178; σ 94] | 45 [23–114; σ 39] | 0.010 [0.010–0.010; σ 0.000] | 163 [163–165; σ 1] | 960 [936–1036; σ 42] | 1732112 [1732094–1732114; σ 9] |
| en / desktop / /products | 89 [89–100; σ 5] | 2097 [163–2138; σ 922] | 54 [24–76; σ 22] | 0.010 [0.010–0.010; σ 0.000] | 163 [163–165; σ 1] | 984 [976–1027; σ 22] | 1732121 [1732113–2050653; σ 150159] |
| en / desktop / /admin/login | 100 [100–100; σ 0] | 163 [162–163; σ 0] | 0 [0–0; σ 0] | 0.000 [0.000–0.000; σ 0.000] | 163 [162–163; σ 0] | 254 [250–268; σ 8] | 1199190 [1199186–1199190; σ 2] |

### Historical completed Step 8 (n=3)

| Lang / device / route | Score | LCP | TBT | CLS | FCP | Speed index | Transfer |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ar / mobile / / | 66 [62–67; σ 2] | 5848 [5810–6383; σ 262] | 335 [329–424; σ 43] | 0.002 [0.000–0.002; σ 0.001] | 2803 [2767–2928; σ 69] | 2803 [2767–2928; σ 69] | 721708 [721708–857051; σ 63801] |
| ar / mobile / /products | 67 [63–86; σ 10] | 5813 [2787–6296; σ 1553] | 330 [255–388; σ 54] | 0.002 [0.000–0.002; σ 0.001] | 2787 [2734–2841; σ 43] | 2787 [2734–2841; σ 43] | 721733 [721708–856680; σ 63621] |
| ar / mobile / /admin/login | 100 [100–100; σ 0] | 603 [603–677; σ 35] | 71 [48–86; σ 16] | 0.000 [0.000–0.013; σ 0.006] | 603 [603–677; σ 35] | 964 [959–973; σ 6] | 333210 [333190–333220; σ 12] |
| ar / desktop / / | 97 [97–97; σ 0] | 1279 [1279–1282; σ 2] | 27 [25–30; σ 2] | 0.001 [0.001–0.001; σ 0.000] | 162 [162–163; σ 0] | 681 [630–706; σ 32] | 1040253 [1040253–1040254; σ 0] |
| ar / desktop / /products | 97 [97–100; σ 1] | 1289 [162–1292; σ 532] | 30 [29–31; σ 1] | 0.001 [0.001–0.001; σ 0.000] | 162 [162–162; σ 0] | 691 [641–699; σ 26] | 1040325 [1040289–1040336; σ 20] |
| ar / desktop / /admin/login | 100 [100–100; σ 0] | 161 [161–162; σ 0] | 0 [0–0; σ 0] | 0.006 [0.000–0.007; σ 0.003] | 161 [161–162; σ 0] | 248 [245–255; σ 4] | 333191 [333191–333191; σ 0] |
| en / mobile / / | 73 [73–73; σ 0] | 5515 [5515–5516; σ 0] | 172 [169–173; σ 2] | 0.000 [0.000–0.000; σ 0.000] | 2660 [2658–2661; σ 1] | 2660 [2658–2661; σ 1] | 684476 [684476–684476; σ 0] |
| en / mobile / /products | 90 [73–91; σ 8] | 2665 [2646–5518; σ 1350] | 176 [167–176; σ 4] | 0.000 [0.000–0.000; σ 0.000] | 2663 [2646–2665; σ 9] | 2663 [2646–2665; σ 9] | 684476 [684476–684476; σ 0] |
| en / mobile / /admin/login | 100 [100–100; σ 0] | 662 [602–665; σ 29] | 61 [47–75; σ 12] | 0.001 [0.000–0.001; σ 0.000] | 662 [602–665; σ 29] | 961 [897–993; σ 40] | 314685 [314685–449657; σ 63626] |
| en / desktop / / | 97 [97–97; σ 0] | 1257 [1239–1259; σ 9] | 16 [15–16; σ 0] | 0.007 [0.007–0.007; σ 0.000] | 162 [162–162; σ 0] | 596 [591–699; σ 50] | 1012121 [1012121–1012121; σ 0] |
| en / desktop / /products | 97 [97–100; σ 1] | 1238 [162–1320; σ 528] | 23 [15–48; σ 14] | 0.007 [0.007–0.007; σ 0.000] | 162 [162–162; σ 0] | 700 [669–723; σ 22] | 1012137 [1012127–1012164; σ 16] |
| en / desktop / /admin/login | 100 [100–100; σ 0] | 162 [161–162; σ 0] | 0 [0–0; σ 0] | 0.000 [0.000–0.000; σ 0.000] | 162 [161–162; σ 0] | 249 [222–262; σ 16] | 314733 [314727–314733; σ 3] |

### Fresh preserved completed Step 8 frontend (verified cold n=5)

| Lang / device / route | Score | LCP | TBT | CLS | FCP | Speed index | Transfer |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ar / mobile / / | 49 [35–58; σ 8] | 6829 [6457–8229; σ 648] | 941 [540–2187; σ 595] | 0.000 [0.000–0.000; σ 0.000] | 3292 [3034–4830; σ 666] | 3292 [3034–4830; σ 666] | 856643 [856643–857726; σ 531] |
| ar / mobile / /products | 46 [42–53; σ 4] | 6793 [6523–7146; σ 201] | 1130 [739–1401; σ 215] | 0.000 [0.000–0.000; σ 0.000] | 3409 [3140–3757; σ 199] | 3491 [3140–3757; σ 200] | 857725 [856643–857726; σ 530] |
| ar / mobile / /admin/login | 94 [80–96; σ 6] | 622 [604–678; σ 27] | 287 [210–895; σ 255] | 0.013 [0.000–0.014; σ 0.005] | 622 [604–678; σ 27] | 1111 [1060–1562; σ 187] | 468995 [468091–468996; σ 443] |
| ar / desktop / / | 95 [60–96; σ 14] | 1440 [1423–2023; σ 235] | 69 [53–934; σ 348] | 0.001 [0.001–0.001; σ 0.000] | 163 [162–167; σ 2] | 850 [792–1696; σ 345] | 1175225 [1175225–1176308; σ 531] |
| ar / desktop / /products | 94 [62–95; σ 13] | 1450 [1429–1924; σ 192] | 105 [61–793; σ 280] | 0.001 [0.001–0.001; σ 0.000] | 163 [162–166; σ 2] | 891 [843–1606; σ 287] | 1175225 [1175225–1176308; σ 531] |
| ar / desktop / /admin/login | 100 [86–100; σ 6] | 162 [162–177; σ 6] | 0 [0–330; σ 132] | 0.007 [0.000–0.007; σ 0.003] | 162 [162–177; σ 6] | 323 [289–739; σ 167] | 468091 [468091–468996; σ 443] |
| en / mobile / / | 58 [53–60; σ 2] | 6175 [6096–6313; σ 78] | 599 [522–767; σ 87] | 0.000 [0.000–0.000; σ 0.000] | 2944 [2918–3078; σ 60] | 2944 [2918–3212; σ 109] | 820149 [819400–820150; σ 367] |
| en / mobile / /products | 53 [48–62; σ 5] | 6332 [6236–6566; σ 137] | 756 [428–2061; σ 572] | 0.000 [0.000–0.000; σ 0.000] | 3096 [655–3131; σ 961] | 3096 [2854–3351; σ 158] | 820150 [820149–820150; σ 0] |
| en / mobile / /admin/login | 86 [81–95; σ 6] | 635 [605–701; σ 33] | 570 [247–769; σ 209] | 0.000 [0.000–0.001; σ 0.000] | 635 [605–701; σ 33] | 1347 [1094–1556; σ 187] | 449609 [449609–450359; σ 367] |
| en / desktop / / | 94 [90–95; σ 2] | 1394 [164–1438; σ 499] | 126 [98–203; σ 43] | 0.007 [0.007–0.007; σ 0.000] | 163 [163–164; σ 1] | 931 [819–1040; σ 77] | 1147872 [1147871–1147872; σ 0] |
| en / desktop / /products | 96 [82–99; σ 6] | 1390 [163–1539; σ 509] | 71 [53–287; σ 87] | 0.007 [0.007–0.007; σ 0.000] | 163 [162–163; σ 0] | 958 [774–1136; σ 135] | 1147871 [1147033–1147872; σ 411] |
| en / desktop / /admin/login | 100 [100–100; σ 0] | 163 [162–163; σ 0] | 0 [0–19; σ 7] | 0.000 [0.000–0.000; σ 0.000] | 163 [162–163; σ 0] | 429 [337–449; σ 40] | 449609 [449609–450359; σ 367] |

### Final Step 8B frontend (verified cold n=5)

| Lang / device / route | Score | LCP | TBT | CLS | FCP | Speed index | Transfer |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ar / mobile / / | 50 [44–62; σ 7] | 6678 [6502–8051; σ 574] | 873 [398–3074; σ 944] | 0.000 [0.000–0.000; σ 0.000] | 3078 [724–3647; σ 1025] | 3221 [2893–4012; σ 406] | 863982 [863982–863982; σ 0] |
| ar / mobile / /products | 45 [38–53; σ 5] | 6983 [6616–7904; σ 462] | 1164 [732–1706; σ 354] | 0.000 [0.000–0.005; σ 0.002] | 3444 [3147–4364; σ 446] | 3488 [3147–4364; σ 445] | 863982 [863982–863982; σ 0] |
| ar / mobile / /admin/login | 91 [78–97; σ 7] | 703 [659–718; σ 22] | 385 [197–1003; σ 290] | 0.000 [0.000–0.000; σ 0.000] | 703 [659–718; σ 22] | 1275 [1179–1798; σ 222] | 473598 [473598–473598; σ 0] |
| ar / desktop / / | 88 [72–96; σ 8] | 1525 [1424–1711; σ 99] | 219 [60–469; σ 137] | 0.001 [0.001–0.001; σ 0.000] | 164 [163–165; σ 1] | 1100 [817–1309; σ 176] | 1182564 [1182564–1182564; σ 0] |
| ar / desktop / /products | 90 [75–95; σ 7] | 1446 [164–1701; σ 549] | 196 [57–391; σ 115] | 0.001 [0.001–0.001; σ 0.000] | 164 [162–165; σ 1] | 923 [827–1215; σ 149] | 1182564 [1182564–1182564; σ 0] |
| ar / desktop / /admin/login | 100 [100–100; σ 0] | 167 [164–169; σ 2] | 11 [0–76; σ 29] | 0.000 [0.000–0.007; σ 0.003] | 167 [164–169; σ 2] | 468 [319–595; σ 116] | 473598 [473598–473598; σ 0] |
| en / mobile / / | 63 [49–68; σ 6] | 6061 [3457–6305; σ 1069] | 492 [297–1002; σ 287] | 0.000 [0.000–0.000; σ 0.000] | 2983 [2784–3457; σ 233] | 2983 [2784–3580; σ 276] | 823075 [823075–823075; σ 0] |
| en / mobile / /products | 62 [60–67; σ 2] | 6092 [2979–6105; σ 1234] | 442 [294–2620; σ 888] | 0.000 [0.000–0.000; σ 0.000] | 2929 [2787–2979; σ 68] | 2929 [2787–3368; σ 201] | 823075 [823075–823075; σ 0] |
| en / mobile / /admin/login | 93 [82–96; σ 6] | 635 [623–652; σ 10] | 330 [244–752; σ 218] | 0.000 [0.000–0.000; σ 0.000] | 635 [623–652; σ 10] | 1109 [1061–1699; σ 259] | 453284 [453284–453284; σ 0] |
| en / desktop / / | 96 [87–99; σ 4] | 1360 [163–1472; σ 618] | 102 [75–225; σ 53] | 0.007 [0.007–0.007; σ 0.000] | 163 [163–164; σ 0] | 1026 [787–1071; σ 102] | 1151624 [1151624–1151624; σ 0] |
| en / desktop / /products | 95 [75–99; σ 10] | 1362 [163–1528; σ 503] | 106 [61–494; σ 171] | 0.007 [0.007–0.007; σ 0.000] | 163 [163–166; σ 1] | 871 [763–1180; σ 150] | 1151624 [1151624–1151624; σ 0] |
| en / desktop / /admin/login | 100 [99–100; σ 0] | 164 [163–181; σ 8] | 4 [0–118; σ 56] | 0.000 [0.000–0.000; σ 0.000] | 164 [163–181; σ 8] | 452 [336–729; σ 154] | 453284 [453284–453284; σ 0] |

### Final target coverage and changes from the fresh completed state

Counts use the five required valid samples as the denominator; invalid timing slots never count as passing. Each distribution uses only its reported number of valid measurements.

| Lang / device / route | Valid timings | Score ≥90 | LCP ≤2500 | TBT ≤200 | CLS ≤0.1 | FCP ≤1800 | Median score / LCP / TBT change |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ar / mobile / / | 5/5 | 0/5 | 0/5 | 0/5 | 5/5 | 1/5 | 1 / -151 ms / -68 ms |
| ar / mobile / /products | 5/5 | 0/5 | 0/5 | 0/5 | 5/5 | 0/5 | -1 / 189 ms / 34 ms |
| ar / mobile / /admin/login | 5/5 | 3/5 | 5/5 | 1/5 | 5/5 | 5/5 | -3 / 82 ms / 98 ms |
| ar / desktop / / | 5/5 | 1/5 | 5/5 | 2/5 | 5/5 | 5/5 | -7 / 85 ms / 149 ms |
| ar / desktop / /products | 5/5 | 4/5 | 5/5 | 3/5 | 5/5 | 5/5 | -4 / -5 ms / 91 ms |
| ar / desktop / /admin/login | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 0 / 5 ms / 11 ms |
| en / mobile / / | 5/5 | 0/5 | 0/5 | 0/5 | 5/5 | 0/5 | 5 / -114 ms / -107 ms |
| en / mobile / /products | 5/5 | 0/5 | 0/5 | 0/5 | 5/5 | 0/5 | 9 / -240 ms / -314 ms |
| en / mobile / /admin/login | 5/5 | 3/5 | 5/5 | 0/5 | 5/5 | 5/5 | 7 / 0 ms / -240 ms |
| en / desktop / / | 5/5 | 4/5 | 5/5 | 4/5 | 5/5 | 5/5 | 2 / -34 ms / -24 ms |
| en / desktop / /products | 5/5 | 3/5 | 5/5 | 3/5 | 5/5 | 5/5 | -1 / -28 ms / 35 ms |
| en / desktop / /admin/login | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 0 / 1 ms / 4 ms |

A negative LCP/TBT delta improves; a negative score delta regresses. Every unmet target remains unmet in the decision, including desktop combinations where targets regress. The fonts remove an external origin and retain exact typography; a consistent Lighthouse improvement attributable to that alone is not established.

Invalid NO_FCP navigations are retained and excluded from statistics; the corrected interleaved runner allows up to 15 cold attempts per combination/variant, stopping at five valid samples. No valid slow sample is replaced or discarded. Conditioning on emitted paint timings can itself bias the browser sample and is disclosed. Earlier `completed/`, `final-accepted/` and retry series are retained as diagnostics: DevTools proved some local font/icon responses came from disk cache after the original full-login language seed, despite the HTTP-cache clear. Those series are **excluded from the authoritative five-sample comparison**; both versions were rerun with new profiles and an asset-free seed. The failed initial cold-cache assumption was corrected, not presented as a cold-start pass.

Some earlier login navigations displayed the complete page with no console/page errors but emitted only first-paint. The existing 0→1 opacity animation is consistent with a documented [Chromium paint-timing issue](https://issues.chromium.org/issues/421434650/resources); this is an inference, not proof of the exact defect. Font/cache timing can affect whether a later repaint occurs. No animation, screenshot-forced repaint or reduced-motion setting was injected into Lighthouse. The stopped `final/` diagnostic and rejected `trial/` series are also excluded from accepted measurements.

## 6. Bundle and asset measurements

| Build | Initial JS/CSS raw / gzip / Brotli-6 bytes | All root JS/CSS raw / gzip / Brotli-6 bytes | Dormant Three.js inputs | Admin inputs in initial bundles |
| --- | --- | --- | --- | --- |
| completed | 834924 / 201800 / 188624 | 1386835 / 365014 / 343572 | None | None |
| final | 834816 / 201825 / 188638 | 1386727 / 365039 / 343586 | None | None |

Compression sizes are deterministic offline zlib measurements, not network transfer totals. Network transfer above includes runtime resources and varies by route, language and browser navigation. Administrator chunks remain lazy. Original budgets and lockfiles were unchanged; existing about/home component-CSS budget warnings remain visible. No dependency was upgraded.

All emitted JavaScript files from the preserved build are byte-identical in the final build: **verified**. CSS shrank from 343,470 to 343,362 bytes. Critical CSS contains some duplicate font-face declarations in both builds; those do not duplicate the eight font downloads, and no global critical-CSS setting was changed.

| Build | Emitted asset files / total raw bytes | index.html raw / gzip / Brotli-6 | Inline critical style bytes | index.html SHA-256 |
| --- | --- | --- | --- | --- |
| completed | 68 / 84972201 | 9131 / 3196 / 2854 | 7440 | `6951754133fb628583e7aa6465fb259ecf1dc56df5d2e9e76084686d6f3b7dfe` |
| final | 77 / 85053585 | 9079 / 3201 / 2851 | 7388 | `37296bb883ba1c7248bc3a9a85d6b618195dd569b81e22685ee485f51a0a08b8` |

`asset-inventory.json` records every emitted asset size/hash, excluding the private empty language-seed helper. API-uploaded media are separate and their originals are preserved.

| Final asset | Raw bytes | gzip bytes | Brotli-6 bytes | Initial |
| --- | --- | --- | --- | --- |
| `chunk-B8RPpzia.js` | 18082 | 5339 | 5260 | Lazy / component |
| `chunk-BGayXA8B.js` | 21001 | 5626 | 5280 | Lazy / component |
| `chunk-BhutrsFV.js` | 3527 | 1291 | 1214 | Lazy / component |
| `chunk-BLmwy0lH.js` | 234795 | 72647 | 68719 | Lazy / component |
| `chunk-BsFIoW7X.js` | 16311 | 4936 | 4851 | Lazy / component |
| `chunk-BwgVTqpv.js` | 12746 | 3984 | 3640 | Lazy / component |
| `chunk-ByZgc2S-.js` | 14238 | 4293 | 4032 | Lazy / component |
| `chunk-C3GTHZI7.js` | 9865 | 2994 | 2797 | Lazy / component |
| `chunk-C4rL-GjA.js` | 2286 | 820 | 765 | Lazy / component |
| `chunk-C8Ku5zEm.js` | 2244 | 836 | 781 | Lazy / component |
| `chunk-CG40TZzP.js` | 2987 | 1291 | 1191 | Lazy / component |
| `chunk-CmBOX2ql.js` | 37885 | 8767 | 8290 | Lazy / component |
| `chunk-CMMKsPZ5.js` | 19316 | 5720 | 5604 | Lazy / component |
| `chunk-CyHzsmSl.js` | 1136 | 546 | 498 | Lazy / component |
| `chunk-CyIF_c-w.js` | 2313 | 946 | 878 | Lazy / component |
| `chunk-CzvslmXA.js` | 19104 | 5292 | 4926 | Lazy / component |
| `chunk-Daf_4_NI.js` | 13654 | 4269 | 3989 | Lazy / component |
| `chunk-DBxEz5Dr.js` | 2241 | 842 | 801 | Lazy / component |
| `chunk-Dl0JGB7a.js` | 2007 | 1032 | 934 | Lazy / component |
| `chunk-DN_KF-Yc.js` | 15958 | 5048 | 4999 | Lazy / component |
| `chunk-DOJMjidH.js` | 57417 | 12835 | 12327 | Lazy / component |
| `chunk-ew7dQQDc.js` | 18429 | 5933 | 5565 | Lazy / component |
| `chunk-ImDGjW3j.js` | 20188 | 5840 | 5712 | Lazy / component |
| `chunk-SsvRzNIM.js` | 399 | 267 | 233 | Lazy / component |
| `chunk-Z4qYGLGs.js` | 3495 | 1594 | 1472 | Lazy / component |
| `chunk-_0yA1eUp.js` | 287 | 226 | 190 | Lazy / component |
| `main-D5GYYKXI.js` | 376247 | 114534 | 108424 | Yes |
| `polyfills-5CFQRCPP.js` | 34585 | 12470 | 12138 | Yes |
| `scripts-BMNPEKSU.js` | 80622 | 24467 | 23229 | Yes |
| `styles-XG5BIG7C.css` | 343362 | 50354 | 44847 | Yes |

Exact font provenance (final emitted bytes verified against these hashes):

| Font file | Bytes | SHA-256 |
| --- | --- | --- |
| `tajawal-400-arabic-6c9081fd00db.woff2` | 8932 | `6c9081fd00db08800850fa7d214593aa94992be5159e97557aa60197252cb95a` |
| `tajawal-400-latin-b081f7bf7906.woff2` | 10256 | `b081f7bf790678b56a2c0502651d6873cbabc09e78fe40655df15f918b1e369b` |
| `tajawal-500-arabic-4255019c1cd9.woff2` | 8940 | `4255019c1cd986f7cda7869df69baf72730d61304ae14baba4acfeb13085da54` |
| `tajawal-500-latin-9986de5db80e.woff2` | 9900 | `9986de5db80ec050300f1cea25d651a5779ae62b91a39b5667ac23d0c7668cbb` |
| `tajawal-700-arabic-fa5e72326681.woff2` | 9024 | `fa5e72326681abee3a4952be582e1c2c2abb27932ef262610c078ce89541f919` |
| `tajawal-700-latin-de8f431c146a.woff2` | 9996 | `de8f431c146ab1feb612cb7ced0842ae5c4e2f12067d13db0badeca73977200b` |
| `tajawal-800-arabic-5fa525682b48.woff2` | 9448 | `5fa525682b4805d95c59943bc4405b993dc9e028fd93cb96f4b50911f3b428b7` |
| `tajawal-800-latin-00241262004f.woff2` | 10584 | `00241262004f96088a827ad4c5d423dbbc0648224e1cd990e5e5ff8e912157c9` |

All eight font files total 77080 bytes on disk; Unicode/font-weight matching determines actual requests. `OFL.txt` accompanies them. [Official Tajawal license](https://raw.githubusercontent.com/google/fonts/main/ofl/tajawal/OFL.txt). No image derivative or uploaded original was modified. New browser checks load every weight with both Arabic/Latin glyphs, require both subsets, compare text/font geometry within 1 px, verify RTL/LTR and reject external font-origin requests.

## 7. Backend and SQL benchmark results

### Controlled API comparisons

Original and completed-Step-8 DLLs were run with the same dotnet host/runtime, metrics hook, configuration, isolated SQL dataset and six-endpoint round-robin distribution. Three repeats per variant/scenario, interleaved AB/BA/AB. Each concurrency 1/4/8 has 180 consumed sequential warm-up requests, then a 15-second measurement. Requests have a five-second bound; runs reject unexpected statuses, elapsed time >20 seconds or scheduler gap >2.5 seconds. Missing-MainInfo explicitly separates its expected 404s. The realistic scenario has one isolated synthetic company, two addresses and three phones, removed after measurements. No real customer/production fixture was used.

The final indexed API was then measured with the same harness for three repeats per scenario. That later series is **not interleaved with the earlier binaries**, so its large differences cannot be causally attributed to the new index. The host is a 12-logical-processor i5-1235U shared with unrelated user processes; power/CPU observations are retained. No other agent-run build, browser or load test overlapped accepted measurements. Unrelated user development processes were left alone.

| Dataset / build / concurrency | Total response RPS | HTTP 200 RPS | Expected 404 RPS | p50 median ms | p95 median ms | p99 median ms |
| --- | --- | --- | --- | --- | --- | --- |
| missing / original / 1 | 377.92 [284.16–396.25; σ 49.09] | 314.93 [236.83–330.19; σ 40.89] | 63.00 [47.33–66.06; σ 8.21] | 2.52 | 4.16 | 5.06 |
| missing / original / 4 | 1954.32 [1598.85–2071.96; σ 201.11] | 1628.62 [1332.35–1726.64; σ 167.61] | 325.70 [266.50–345.31; σ 33.50] | 1.86 | 3.28 | 5.78 |
| missing / original / 8 | 2555.97 [2530.25–2714.08; σ 81.28] | 2129.95 [2108.57–2261.77; σ 67.74] | 426.02 [421.69–452.31; σ 13.53] | 2.71 | 5.37 | 12.15 |
| missing / completed / 1 | 391.82 [379.58–406.96; σ 11.20] | 326.50 [316.31–339.17; σ 9.35] | 65.33 [63.26–67.79; σ 1.85] | 2.40 | 3.99 | 4.74 |
| missing / completed / 4 | 1986.50 [1641.78–2253.32; σ 250.33] | 1655.42 [1368.14–1877.75; σ 208.61] | 331.08 [273.64–375.58; σ 41.73] | 1.86 | 3.11 | 4.28 |
| missing / completed / 8 | 2643.42 [2405.07–2710.18; σ 130.96] | 2202.87 [2004.24–2258.50; σ 109.14] | 440.55 [400.83–451.67; σ 21.82] | 2.66 | 5.04 | 12.23 |
| missing / final / 1 | 268.53 [207.36–321.58; σ 46.67] | 223.81 [172.84–267.98; σ 38.88] | 44.72 [34.53–53.60; σ 7.79] | 3.31 | 6.71 | 9.93 |
| missing / final / 4 | 876.61 [855.00–1080.09; σ 101.40] | 730.50 [712.50–900.05; σ 84.49] | 146.11 [142.50–180.04; σ 16.91] | 4.04 | 8.09 | 12.11 |
| missing / final / 8 | 1293.07 [1152.41–1841.90; σ 297.47] | 1077.58 [960.34–1534.91; σ 247.88] | 215.49 [192.07–306.99; σ 49.59] | 5.35 | 11.52 | 20.04 |
| realistic / original / 1 | 345.64 [330.57–362.57; σ 13.07] | 345.64 [330.57–362.57; σ 13.07] | 0.00 [0.00–0.00; σ 0.00] | 2.74 | 4.49 | 5.61 |
| realistic / original / 4 | 1707.44 [1537.37–1746.41; σ 90.76] | 1707.44 [1537.37–1746.41; σ 90.76] | 0.00 [0.00–0.00; σ 0.00] | 2.16 | 3.61 | 5.39 |
| realistic / original / 8 | 2475.49 [2304.51–2757.43; σ 186.75] | 2475.49 [2304.51–2757.43; σ 186.75] | 0.00 [0.00–0.00; σ 0.00] | 2.78 | 5.55 | 12.89 |
| realistic / completed / 1 | 314.31 [305.45–333.98; σ 11.92] | 314.31 [305.45–333.98; σ 11.92] | 0.00 [0.00–0.00; σ 0.00] | 2.96 | 5.19 | 6.70 |
| realistic / completed / 4 | 1664.60 [1623.88–1675.99; σ 22.37] | 1664.60 [1623.88–1675.99; σ 22.37] | 0.00 [0.00–0.00; σ 0.00] | 2.20 | 3.76 | 6.69 |
| realistic / completed / 8 | 2349.68 [2344.60–2520.69; σ 81.84] | 2349.68 [2344.60–2520.69; σ 81.84] | 0.00 [0.00–0.00; σ 0.00] | 2.88 | 5.84 | 12.79 |
| realistic / final / 1 | 286.97 [251.96–316.05; σ 26.20] | 286.97 [251.96–316.05; σ 26.20] | 0.00 [0.00–0.00; σ 0.00] | 3.31 | 5.27 | 6.37 |
| realistic / final / 4 | 1206.32 [1180.72–1219.56; σ 16.12] | 1206.32 [1180.72–1219.56; σ 16.12] | 0.00 [0.00–0.00; σ 0.00] | 3.09 | 5.02 | 6.95 |
| realistic / final / 8 | 1766.36 [1759.34–1786.03; σ 11.30] | 1766.36 [1759.34–1786.03; σ 11.30] | 0.00 [0.00–0.00; σ 0.00] | 3.93 | 8.18 | 14.54 |

Latency summaries above are medians of run-specific percentiles, not pooled request percentiles. Every endpoint at every concurrency has p50/p95/p99 median/min/max/SD and RPS in `backend-per-endpoint.csv`; raw request counts/statuses are in `backend-controlled/*.json` and `backend-final/*.json`. Concurrency-8 endpoint detail follows (p50/p95/p99 median ms):

| Dataset / build | Endpoint | p50 | p95 | p99 | Endpoint RPS median |
| --- | --- | --- | --- | --- | --- |
| missing / original | `main-info?lang=en` | 2.31 | 4.65 | 10.57 | 426.02 |
| missing / original | `categories?lang=ar` | 2.74 | 5.21 | 12.15 | 426.02 |
| missing / original | `news?lang=ar&paged=true&pageSize=6` | 3.01 | 5.94 | 12.92 | 426.02 |
| missing / original | `translations?lang=ar` | 2.56 | 4.93 | 12.61 | 425.95 |
| missing / original | `products?lang=en&paged=true&page=1&pageSize=12` | 3.28 | 6.23 | 13.85 | 426.02 |
| missing / original | `live-edits?route=/&lang=en` | 2.37 | 4.67 | 11.30 | 425.95 |
| missing / completed | `main-info?lang=en` | 2.25 | 4.44 | 10.47 | 440.55 |
| missing / completed | `categories?lang=ar` | 2.65 | 4.85 | 12.16 | 440.61 |
| missing / completed | `news?lang=ar&paged=true&pageSize=6` | 2.95 | 5.46 | 13.57 | 440.55 |
| missing / completed | `products?lang=en&paged=true&page=1&pageSize=12` | 3.21 | 5.74 | 14.67 | 440.61 |
| missing / completed | `translations?lang=ar` | 2.49 | 4.62 | 11.61 | 440.55 |
| missing / completed | `live-edits?route=/&lang=en` | 2.35 | 4.43 | 10.80 | 440.55 |
| missing / final | `main-info?lang=en` | 4.49 | 10.25 | 16.59 | 215.49 |
| missing / final | `translations?lang=ar` | 5.02 | 10.63 | 17.76 | 215.49 |
| missing / final | `categories?lang=ar` | 5.47 | 11.44 | 20.58 | 215.56 |
| missing / final | `products?lang=en&paged=true&page=1&pageSize=12` | 6.34 | 13.26 | 24.06 | 215.56 |
| missing / final | `news?lang=ar&paged=true&pageSize=6` | 6.09 | 12.58 | 22.63 | 215.49 |
| missing / final | `live-edits?route=/&lang=en` | 4.77 | 10.50 | 18.35 | 215.49 |
| realistic / original | `categories?lang=ar` | 2.72 | 5.27 | 12.58 | 412.64 |
| realistic / original | `news?lang=ar&paged=true&pageSize=6` | 2.94 | 5.79 | 13.96 | 412.57 |
| realistic / original | `products?lang=en&paged=true&page=1&pageSize=12` | 3.22 | 6.16 | 14.37 | 412.57 |
| realistic / original | `main-info?lang=en` | 2.95 | 5.85 | 13.75 | 412.57 |
| realistic / original | `live-edits?route=/&lang=en` | 2.40 | 4.67 | 11.11 | 412.57 |
| realistic / original | `translations?lang=ar` | 2.48 | 4.86 | 10.62 | 412.57 |
| realistic / completed | `categories?lang=ar` | 2.79 | 5.49 | 13.04 | 391.66 |
| realistic / completed | `news?lang=ar&paged=true&pageSize=6` | 3.05 | 6.13 | 13.77 | 391.59 |
| realistic / completed | `products?lang=en&paged=true&page=1&pageSize=12` | 3.35 | 6.46 | 14.27 | 391.66 |
| realistic / completed | `main-info?lang=en` | 3.06 | 6.10 | 13.31 | 391.59 |
| realistic / completed | `translations?lang=ar` | 2.53 | 5.11 | 11.30 | 391.59 |
| realistic / completed | `live-edits?route=/&lang=en` | 2.44 | 5.08 | 11.30 | 391.59 |
| realistic / final | `translations?lang=ar` | 3.52 | 7.45 | 12.71 | 294.35 |
| realistic / final | `categories?lang=ar` | 3.88 | 7.86 | 14.56 | 294.42 |
| realistic / final | `live-edits?route=/&lang=en` | 3.35 | 7.44 | 12.95 | 294.35 |
| realistic / final | `main-info?lang=en` | 4.19 | 8.72 | 15.83 | 294.42 |
| realistic / final | `news?lang=ar&paged=true&pageSize=6` | 4.20 | 8.55 | 15.66 | 294.42 |
| realistic / final | `products?lang=en&paged=true&page=1&pageSize=12` | 4.38 | 8.87 | 15.91 | 294.42 |

The historical single-run 2,976.61 → 2,643.53 all-response RPS / 4.37 → 4.81 ms p95 comparison is not a reliable isolated cause estimate. Fresh interleaved runs have overlapping ranges and mixed directions (missing-record versus realistic MainInfo). Public unauthenticated endpoints do not run the admin session-validation callback, and their measured command counts are unchanged. The evidence does **not** establish that session-query consolidation caused the historical regression, nor that this investigation eliminated it. Authorization/session freshness was retained.

### CPU, memory, GC and SQL connections

| Dataset / build / repeat | API CPU s / observed wall s | Peak working / private / managed heap MiB | GC gen0 / gen1 / gen2 | EF query counter | SQL CPU s / working MiB | SQL sessions before→after / execution-count delta |
| --- | --- | --- | --- | --- | --- | --- |
| missing / original / 1 | 117.33 / 49.00 | 153.6 / 73.6 / 39.8 | 1387 / 7 / 7 | 101423 | 28.03 / 231.5 | 2→9 / 101675 |
| missing / original / 2 | 114.08 / 48.99 | 158.4 / 73.4 / 33.7 | 960 / 4 / 4 | 87301 | 27.50 / 232.3 | 1→9 / 89002 |
| missing / original / 3 | 113.89 / 49.00 | 197.6 / 110.3 / 41.2 | 1177 / 8 / 8 | 101023 | 28.94 / 232.5 | 1→9 / 101225 |
| missing / completed / 1 | 116.75 / 48.99 | 166.1 / 81.1 / 35.7 | 1131 / 6 / 6 | 108190 | 28.23 / 231.9 | 1→9 / 108194 |
| missing / completed / 2 | 115.09 / 49.01 | 166.6 / 81.7 / 35.0 | 1129 / 6 / 6 | 100931 | 28.16 / 232.2 | 1→9 / 100935 |
| missing / completed / 3 | 0.52 / 51.96 | 163.2 / 76.8 / 32.6 | -1 / -1 / 0 |  | 28.03 / 232.5 | 1→9 / 89514 |
| missing / final / 1 | 103.05 / 53.99 | 160.7 / 73.1 / 29.1 | 615 / 5 / 5 | 46261 | 61.92 / 311.1 | 2→9 / -1 |
| missing / final / 2 | 110.50 / 54.01 | 166.8 / 77.3 / 26.3 | 868 / 4 / 3 | 54102 | 39.22 / 314.7 | 1→9 / 54625 |
| missing / final / 3 | 0.08 / 53.97 | 165.4 / 79.5 / 35.6 | -1 / -1 / 0 |  | 41.72 / 315.6 | 1→9 / 8 |
| realistic / original / 1 | 117.28 / 49.99 | 171.9 / 87.5 / 36.0 | 1007 / 5 / 5 | 91075 | 30.59 / 223.3 | 1→9 / 17266 |
| realistic / original / 2 | 117.75 / 49.00 | 202.5 / 114.8 / 33.6 | 1223 / 8 / 8 | 93545 | 30.67 / 223.6 | 1→9 / 93549 |
| realistic / original / 3 | 115.64 / 49.00 | 209.1 / 122.8 / 47.1 | 1004 / 5 / 5 | 89007 | 31.58 / 223.7 | 1→9 / 89011 |
| realistic / completed / 1 | 116.13 / 50.00 | 156.1 / 73.9 / 36.1 | 1199 / 7 / 6 | 90547 | 29.38 / 223.3 | 1→9 / 90551 |
| realistic / completed / 2 | 116.98 / 49.01 | 156.2 / 73.7 / 36.3 | 1157 / 8 / 8 | 85563 | 29.77 / 223.5 | 1→9 / 86495 |
| realistic / completed / 3 | 115.84 / 49.99 | 180.1 / 95.6 / 40.0 | 1055 / 9 / 9 | 87822 | 29.47 / 202.9 | 1→9 / 87826 |
| realistic / final / 1 | 119.00 / 50.99 | 161.4 / 74.3 / 33.3 | 773 / 5 / 5 | 65811 | 28.45 / 316.7 | 1→9 / 58985 |
| realistic / final / 2 | 117.64 / 51.00 | 156.2 / 74.2 / 41.7 | 889 / 7 / 7 | 65972 | 29.22 / 317.0 | 1→9 / 66525 |
| realistic / final / 3 | 121.77 / 51.00 | 165.1 / 76.7 / 27.9 | 875 / 7 / 7 | 65350 | 28.33 / 317.5 | 1→9 / 65354 |

System.Runtime and EF counters, process snapshots and SQL DMVs were captured under the same hook. SqlClient EventSource did not emit connection counters in this environment: provider-level active/free pool counters are **unavailable**, not inferred. DMV sessions include the observer and retained API pool sessions; cached-plan execution deltas include warm-ups and can be affected by plan lifecycle. Resource peaks/GC counts cover a whole run, not individual endpoints, and do not establish leak freedom.

### Product execution plans, index trade-offs and migration

| Existing/replacement index | Read shape / write batch | Samples | Median [min–max; σ] ms | Nonclustered index bytes |
| --- | --- | --- | --- | --- |
| Existing 2-column | Full entity / page 1 | 30 | 38.586 [28.888–58.017; σ 5.304] | — |
| Existing 2-column | Projected / page 1 | 30 | 31.566 [18.689–34.621; σ 3.740] | — |
| Existing 2-column | Full entity / page 100 | 30 | 36.793 [33.303–39.257; σ 1.554] | — |
| Existing 2-column | Projected / page 100 | 30 | 33.995 [25.934–72.371; σ 7.942] | — |
| Existing 2-column | Insert 500 (rolled back) | 5 | 62.526 [49.097–77.815; σ 9.251] | 1531904 |
| Replacement 3-column | Full entity / page 1 | 30 | 2.159 [1.658–2.400; σ 0.169] | — |
| Replacement 3-column | Projected / page 1 | 30 | 2.715 [2.008–40.840; σ 6.856] | — |
| Replacement 3-column | Full entity / page 100 | 30 | 5.755 [5.113–8.122; σ 0.705] | — |
| Replacement 3-column | Projected / page 100 | 30 | 5.498 [4.984–9.542; σ 0.804] | — |
| Replacement 3-column | Insert 500 (rolled back) | 5 | 56.537 [53.690–109.597; σ 21.337] | 2457600 |

10,000 synthetic products, 8,000 active; two warm-ups, 30 samples per read shape, five measured 500-row insert batches. All synthetic mutations rolled back. Full-entity page-1 median **38.586 → 2.159 ms**, page-100 **36.793 → 5.755 ms**. Saved actual plans remove Sort and use `IX_Products_IsActive_DisplayOrder_NameAr`. Representative Products logical reads: page 1 **3,257 → 45**; page 100 **3,257 → 3,698** (deep pagination performs more lookups/reads despite lower elapsed time). The old two-column index was present in the baseline; “indexed:false” in experiment JSON means no experimental replacement, not an unindexed table.

Synthetic nonclustered-index allocation rises **1,531,904 → 2,457,600 bytes** (+925,696). Insert medians 62.527 → 56.537 ms, with only five samples and broad tails: this does not prove a production write improvement. String-key maintenance, storage growth and migration lock duration require rollout planning. The migration replaces the prefix index rather than retaining two redundant indexes. [EF efficient-query/index trade-offs](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying).

A separate follow-up checks the unchanged unpaged contract (8,000 active rows, no pagination-count command, two warm-ups and 30 samples). All rows/index changes roll back. Full/projection comparison and actual plans/IO are in `sql-narrow-unpaged/`:

| Index | Unpaged shape | Median [min–max; σ] ms |
| --- | --- | --- |
| Existing 2-column | Full entity | 111.881 [87.332–182.435; σ 27.798] |
| Existing 2-column | Projected | 99.630 [84.772–125.256; σ 11.049] |
| Replacement 3-column | Full entity | 105.309 [84.505–152.108; σ 14.804] |
| Replacement 3-column | Projected | 99.498 [76.228–148.212; σ 14.873] |

Both unpaged variants retain a clustered scan plus Sort; the new index is not selected for that wide 8,000-row result. Full-entity medians are 111.881/105.310 ms with overlapping ranges, so no reliable unpaged speedup is claimed. Representative logical reads are 3,261/3,472; this follow-up also performs rolled-back write batches between index variants, so allocation/ghost-cleanup effects limit a causal IO comparison. The strong retained benefit is the paged plan change, not a claim that every product query becomes faster.

Migration `20261212144122_Step8BProductOrdering` was applied, rolled down to `20261205010000_AddInstagramUrl`, and reapplied on the clone. **All 15 table counts and SHA-256 data hashes remained unchanged**. Final history has four migrations and exactly the new ordering index. The model snapshot changed only the ordering-index definition. The new real-SQL regression compares exact Arabic/English pages, pagination, inactive visibility, fresh updates and fallback behavior before/after transactional index replacement; fixture rows and DDL roll back. Production migration was not run.

| MainInfo children | Query shape | Commands | n | Median [min–max; σ] ms |
| --- | --- | --- | --- | --- |
| 0 addresses × 0 phones | Single | 1 | 10 | 0.605 [0.367–1.044; σ 0.201] |
| 0 addresses × 0 phones | Split | 3 | 10 | 0.832 [0.656–1.008; σ 0.101] |
| 2 addresses × 3 phones | Single | 1 | 10 | 0.749 [0.571–0.898; σ 0.106] |
| 2 addresses × 3 phones | Split | 3 | 10 | 0.943 [0.768–1.224; σ 0.139] |
| 50 addresses × 50 phones | Single | 1 | 10 | 30.740 [25.786–37.683; σ 3.286] |
| 50 addresses × 50 phones | Split | 3 | 10 | 2.139 [1.793–3.337; σ 0.512] |

Single query remains appropriate for the realistic 2×3 fixture (0.749 ms versus split 0.943 ms); the 50×50 Cartesian case favors split (30.740 versus 2.139 ms), but no production-sized evidence supports adopting it globally. Product unpaged/paged medians on 10,000 rows are 187.433/29.913 ms with the existing query/index shape; changing the public unpaged response contract was rejected. Session-validation 1,000-row synthetic comparisons and actual plans are in `sql/session-comparison.json`; combined validation uses one command instead of two, and fresh revocation/authentication semantics are covered by real SQL tests. No speculative cache was added.

## 8. Security and regression results

| Executed group | Passed | Evidence |
| --- | --- | --- |
| Frontend original unit tests | 40 | frontend-tests-final.log (22 files) |
| Backend xUnit (24 original + index regression) | 25 | acceptance/backend-regression-tests-final.log / test-results-final/step8b-final.trx |
| Original console security checks | 25 | console-tests.log |
| SQL-backed auth acceptance | 24 | local-state/evidence/ |
| Extended SQL concurrency acceptance | 5 | local-state/evidence/ |
| Arabic/English browser CRUD, upload, PDF | 27 | local-state/evidence/ |
| Post API + LocalDB restart acceptance | 28 | local-state/evidence/ |
| HTTP probes | 19 | acceptance/http-probes.log |
| Step 7 security/session/cross-tab checks | 18 | acceptance/step7/security-results.json |
| CSP report-only | 15 | acceptance/csp-report-only-results.json |
| CSP enforced | 15 | acceptance/csp-enforced-results.json |
| Static compression/cache policy | 1 | acceptance/static-delivery.log |
| Public performance original checks | 4 | acceptance/public-performance.log |
| New font/layout parity checks | 12 | acceptance/font-performance-results.json |

**Total: 258 passed, zero skipped (245 original + 13 new).** Original assertions were not disabled, weakened or replaced. Private test overlays only redirect hardcoded database/upload paths to the clone; `acceptance-overlay-manifest.json` records exact transformations and assertion counts. Original test sources are hash-verified. Font layout checks use reduced motion for stable geometry comparison; Lighthouse uses the unchanged normal animation behavior.

Clean `npm ci`, 40 frontend tests, optimized acceptance build and offline standard production build passed. Locked backend restore/Release build passed; after the migration change, Release rebuild and the complete 25-test xUnit suite passed with no warnings/errors or skips. Console checks passed. Acceptance-package clean install passed. Dependency audits for frontend (all and production), backend API/xUnit/console, acceptance and Lighthouse harness report no known vulnerabilities. Audits are advisory snapshots, not a security proof; lockfiles were not changed.

API and LocalDB were actually stopped/restarted. Before/after SQL/media snapshots were compared immediately after restart, before the preserved cleanup assertions. Production-profile and fail-fast probes ran against local fake/unavailable configurations only. Static compression/cache checks and enforced CSP negative injection tests passed. Final CSP hashes come from each exact acceptance build; no deployed-header claim is made. `acceptance/gates.json` records process exits and times for all runtime gates.

The report-only header run retains Angular’s generated script meta-CSP enforcement, as in Step 7; it is not a pure report-only environment. The enforced response-header run separately exercises the strict policy. `acceptance-summary.json` verifies all 258 result counts, zero failures/skips, all 20 runtime gates and audit outputs.

Retained failed/interrupted evidence includes: PowerShell native-stderr/launcher quoting setup failures and later compiler-child waiting/null-exit/resume-array wrapper failures; the rejected ScrollTrigger trial and its NO_FCP attempts; a diagnostic final single-sample series stopped before index verification; and an early API exploratory run interrupted by Windows Modern Standby. Wrapper failures were corrected without changing application assertions; the final backend build/xUnit suite and all runtime gates ran successfully afterward. The standby run had a 1,544.56-second metrics gap with only 3.234 API CPU seconds and a SQL timeout/HTTP 500. Kernel-Power evidence confirms the host interruption; it is recorded as failed/interrupted, never included in controlled statistics. The entire controlled series was repeated with scheduler guards and temporary system-awake protection. No persistent power-plan setting was changed.

During the rejected animation experiment, an Add-file patch briefly overwrote an existing frontend spec. The test-count discrepancy exposed it; the exact original spec was restored from the preservation baseline, the experiment was reverted, and the final 40-test original suite passed. Final hash verification covers every original test. This failed edit is not counted as an optimization.

## 9. Remaining limitations and production risks

Mobile score/LCP/TBT targets remain missed in measured combinations, and some desktop samples/medians regress. Broad shared-host variability and the later, non-interleaved final API series limit causal attribution. A consistent API throughput recovery is not established. LocalDB/synthetic query plans, short load intervals, Chrome desktop emulation and Windows tests do not certify production capacity, real phones, field INP/CWV, other browsers or Linux native libraries. SqlClient provider pool counters are unavailable.

All Step 7 production prerequisites remain: fresh managed signing secrets and historical credential/scanner owner review/rotation; explicit production HTTPS/CORS/proxies; actual deployed CSP/hash/security-header/HSTS/TLS/cookie/SameSite checks; SQL permissions/readiness/capacity; durable media and exercised backups/restores; monitored rollback; correct target-platform SkiaSharp native assets and decode tests; and real scanner/quarantine/full-PDF semantic validation where required. Local envelope checks do not prove PDFs benign.

Remaining design risks include localStorage token XSS exposure, necessary style unsafe-inline, Chrome-only Web Locks certification, multi-node/distributed throttling, other-browser/mobile/accessibility acceptance, and already-authorized in-flight requests completing after revocation. Logout retains account-wide session revocation. Historical tracked browser artifacts remain pending owner-approved archival. Dormant Three.js/video require dedicated runtime/CSP testing before activation. Test localhost origins must not be deployed. The new index needs a reviewed migration window, capacity check and rollback plan.

## 10. Exact changed-file inventory

These are **only Step 8B changes relative to the preserved completed Step 8 tree**. No previous pending work was discarded. Per-file final hashes, complete pending status and exact old/new bytes are in the candidates listed next; reports cannot embed their own final hashes.

| Repository | Step 8B file |
| --- | --- |
| Zytonaa | `.gitignore` |
| Zytonaa | `STEP8B_PERFORMANCE_REPORT.md` |
| Zytonaa | `src/assets/fonts/tajawal/OFL.txt` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-400-arabic-6c9081fd00db.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-400-latin-b081f7bf7906.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-500-arabic-4255019c1cd9.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-500-latin-9986de5db80e.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-700-arabic-fa5e72326681.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-700-latin-de8f431c146a.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-800-arabic-5fa525682b48.woff2` |
| Zytonaa | `src/assets/fonts/tajawal/tajawal-800-latin-00241262004f.woff2` |
| Zytonaa | `src/styles.css` |
| Zytonaa | `src/tajawal.css` |
| ZaytonaBE | `.gitignore` |
| ZaytonaBE | `STEP8B_PERFORMANCE_REPORT.md` |
| ZaytonaBE | `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.Designer.cs` |
| ZaytonaBE | `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.cs` |
| ZaytonaBE | `src/Zytonaa.Api/Data/Migrations/ZytonaaDbContextModelSnapshot.cs` |
| ZaytonaBE | `src/Zytonaa.Api/Data/ZytonaaDbContext.cs` |
| ZaytonaBE | `tests/Zytonaa.Security.Tests/ProductOrderingIndexTests.cs` |
| ZaytonaBE | `tests/step8b-acceptance/font-performance.cjs` |

## 11. Full and incremental review candidates

| Repository | Unchanged HEAD | Full pending candidate | Step 8B incremental candidate | Index |
| --- | --- | --- | --- | --- |
| Zytonaa | `23341467a9a1a30b6d29c65087a758c64828643f` | 92 | 13 | Empty |
| ZaytonaBE | `d95e7a3e30d4bd302c31c99c5f5971f0029c4a56` | 64 | 8 | Empty |

Private `Zytonaa-commit-candidate.json` and `ZaytonaBE-commit-candidate.json` describe all pending work relative to HEAD. Corresponding `*-step8b-candidate.json` files describe only this step relative to the exact-byte completed Step 8 baseline. Full and incremental `*.binary.patch` files are replayed in separate directories and every resulting SHA-256 verified; authoritative old/new overlays preserve Windows line endings. `candidate-verification.json` records the inventory and replay results. These are concrete review artifacts, not staged changes or commits. No staging/commit/push/merge/deployment authorization is implied.

## 12. Recovery and rollback instructions

Read private `RECOVERY.md` and preserve any later edits first. For inspection/recovery, create new empty directories, restore source from `baseline/<repo>/files/`, verify against `baseline/manifest.json`, and restore history from the verified bundles or exact `.git` copy into separate new locations. Do not run reset/clean or overwrite either working repository as part of verification.

If the new migration has been applied, use the Step 8B assembly and reviewed `migration-down.sql` to migrate to **`20261205010000_AddInstagramUrl` before restoring older source**. Down replaces the three-column index with the original two-column index; local up/down/reapply retained all data hashes. Never guess the destination database or run the down script against production without separate authorization and a reviewed backup/maintenance plan. After schema rollback, selectively restore reviewed incremental old files and remove only reviewed additions, preserving subsequent edits.

`acceptance-before.bak` is a private COPY_ONLY/CHECKSUM SQL backup. Restore only to a new database name/new physical files and pair it with sealed `baseline-local-state/` media and DPAPI state; mutable `local-state/` belongs to runtime acceptance. Never restore over the existing acceptance or production database. DPAPI test secrets/history/patches/storage stay private. Earlier recovery artifacts remain valid. Nothing was automatically rolled back into the working repositories.

## 13. Step 8B acceptance decision

**Overall Step 8B: PARTIAL.** Preservation, local implementation and executed build/audit/migration/regression/security checks and replayable review candidates **PASS**. Numerical performance objectives remain incomplete: targets are missed, some observed results regress, and consistent public-API throughput recovery is unproven. Five valid Lighthouse samples were obtained per combination in both builds: all 120 corrected cold navigations succeeded without cached first responses or discarded samples. Earlier failed/warmed diagnostics remain separate. Missing provider counters and target-platform/field measurements are explicitly unavailable; they are not passes. No functional regression gate remains failed, but desktop numerical preservation and the complete performance target set are not certified.

## 14. Production readiness decision

**NO-GO.** Local tests do not satisfy the retained deployment/security/capacity prerequisites, mobile numerical targets or production migration acceptance. No release or production access was performed. Both repositories contain this identical report; all raw evidence and recovery/candidate artifacts remain private in the new ignored workspace directory.
