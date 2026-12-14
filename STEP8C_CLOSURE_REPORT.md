# Step 8C Closure - regression repair and final handover

**Regression acceptance: PASS, 258/258** (50 freshly run, 208 reused); **production: NO-GO**. Step 8C performance decision remains PARTIAL. This closes the local performance phase; it does not authorize Step 9A or certify production readiness. Step 9A planning may begin as a separate authorized task with the limitations below carried forward.

## Root cause and historical discrepancy

The original offline console check counted exactly three discovered EF migrations, a guard against omissions or additions at the time it was written. Step 8B added a fourth without updating that assertion. It failed in Step 8C even though the preceding snapshot consistency check passed. The original Step 8B console log says 25 passed including three migrations; its file timestamp is 12 December 2026 15:49:36 local, before the Step 8B index migration file timestamp 16:41:23 and index build log timestamp 16:41:41. The retained build script ran the console suite and the later summary script counted that same log, while the final index work was subsequently included in the candidate. This supports the conclusion that the 258 summary reused a pre-index console result; file timestamps alone do not prove the exact assembly contents, so the precise binary identity remains unverified. The Step 8C failure is not silently reconciled as a pass.

The reviewed ordered identifiers are:

1. `20260516061639_InitialCreate`
2. `20261205000000_AddAdminPasswords`
3. `20261205010000_AddInstagramUrl`
4. `20261212144122_Step8BProductOrdering`

Fresh offline EF discovery matched this exact sequence, including count and order, and `HasPendingModelChanges()` was false. The fresh isolated SQL clone's ordered `__EFMigrationsHistory` contained exactly those four rows, version 10.0.8. No unexpected, missing or duplicate identifier was observed in either inventory. The clone was restored from the existing checksum-verified Step 8B backup and brought to the Step 8B state using the same local-only procedure as Step 8C; it is not a production database.

## Correction and fresh verification

Only `tests/Zytonaa.SecurityChecks/Program.cs` changed: its count-only assertion now compares EF's discovered sequence against the four explicit identifiers with ordinal comparison. Sequence equality enforces exact count, identifiers and ordering, and detects duplicates, omissions and additions in the discovered inventory. The original offline intent is preserved; this assertion does not itself query applied history. Every unrelated assertion remains unchanged. Original bytes are saved privately in `.step8c-closure-evidence/Program.original.cs`.

- Locked restore succeeded for the backend solution, console project and xUnit project; Release solution build succeeded with zero warnings and errors.
- Complete original console runner: **25/25 passed**, including snapshot, discovery and migration script checks.
- xUnit: **25/25 passed**, none skipped, using a private copy whose only test-source changes redirect the three SQL database names to a new isolated local clone; project reference points to the unchanged application project.
- Targeted negative exercises used the corrected expression in a private copy of the console runner: valid inventory accepted; missing, extra, duplicate (same count) and reordered inventories rejected. These are separate tests, not added to the 258 acceptance count.
- Applied history was queried independently on the clone. Step 8B's migration contents, application source, schema definitions and animation were not changed. No migration was added.

## Reused Step 8C acceptance

The following **208 checks** are historical Step 8C results, not freshly rerun: frontend 40; font/layout 12; auth 24; extended concurrency 5; bilingual CRUD/upload/PDF 27; post-restart 28; HTTP probes 19; security/session/cross-tab 18; report-only CSP 15; enforced CSP 15; static delivery 1; public performance 4. The 157 pre-closure pending file hashes matched the Step 8C candidates, both HEADs and empty indexes matched, and 180 frontend plus 19 backend unchanged tracked files matched the saved source baseline. Only the console test and this report changed since that checkpoint. The prior report documents its local configurations, inputs, acceptance caveats and corrected final-build rerun. The sum combines those historical results with 50 fresh backend checks; it is not a new end-to-end rerun.

## Performance and operational limitations

Mobile performance objectives remain unmet; desktop targets are partially met. Backend throughput regression causality remains unresolved. Real-device and production-capacity testing remain outstanding. These limitations are neither waived nor certified acceptable for production. No new optimization cycle was attempted; the owner-selected product-card entrance is preserved. The original Step 8B production prerequisites, including secrets, deployment security, database capacity, migration window and rollback planning, remain open. No staging, commit, push, merge, deployment or production access occurred.

## Review, inventory and recovery

The private `../.step8c-closure-evidence/review-candidates/` holds full patches against the unchanged HEADs and closure incremental patches against the verified Step 8C state, with manifests, SHA-256 hashes and independently replayed trees. The manifest gives the exact final hashes, including this report and both patch hashes. Both Git indexes remain empty. HEADs are frontend `23341467a9a1a30b6d29c65087a758c64828643f` and backend `d95e7a3e30d4bd302c31c99c5f5971f0029c4a56`. Final pending files: frontend 92, backend 66, total 158.

Preserve later work before recovery. Reconstruct only in new empty directories using the verified Step 8B history bundles, baseline copies, Step 8C candidates, and closure candidates; verify the final manifests. Follow `../.step8b-evidence/RECOVERY.md` for the sealed SQL/media pair and migration down-order. Never reset or clean these working repositories, restore over a database, or apply a migration to production without separate authorization. Detailed evidence is private and outside both repositories.

## Exact pending-file inventory and SHA-256

### Zytonaa (92)

- `.gitignore` - `b7e880bb5c317cc950472898f6398f8f16ddc75f69c6611c36794940697121de`
- `.playwright-mcp/console-2026-12-05T17-40-45-558Z.log` - `41cff86f8920e46aac56e5d8a5bed8d374f5a915e12ed9b85989d3031589302f`
- `ANGULAR_22_UPGRADE.md` - `cc03dbd4ab6793c5dc9f14310508bd6e99c157f59602bbb0d210fa587b315de1`
- `angular.json` - `bc83206f184886e218ed8b19bf8c74feabfbf3ac0278a317240f13509e1f3892`
- `API_CONTRACT.md` - `5c0a24d57817a61687198eaac8021672669a458a6e7b1a812d525ad2b95d770b`
- `BACKEND_DOTNET_SPEC.md` - `e83e7633aac340b95b96fdb435e3316eab3a22203fa197a02a7de56b25de56e9`
- `BACKEND_PROJECT_REVIEW_GAPS.md` - `4af60cb031e79cc28e425c75feb60e39ff9d1248375d79af15d3eb6c47e8a4b2`
- `FRONTEND_API_ENDPOINTS_JIRA.md` - `2181d3350fe2a83c9337144c5735f7c1fbae77a4ddea6aefedd3bad33c9a387d`
- `NPM_SECURITY_REVIEW.md` - `7753b512f860a5ffd7adaf8994630bab92efd80f7d4b71d6c727a802fe5d4e8c`
- `package-lock.json` - `afa11b218b03c7f27d11cef1660c5225f9a30a6d9f322bfd1657f35f856b6ea6`
- `package.json` - `14160b4617e9d9630e24afbc3dbf0aeed743a04ed8bdcaaccbc86e7a43f13b01`
- `README.md` - `f84eef0e31fb68d206a86f19df1cc508978388eee8d6fd66aa827dfc1714a076`
- `scripts/serve-security-build.cjs` - `63a28269751e7885d71e8467499282c3115567371a08e8785e8019b9c3cabf59`
- `scripts/serve-security-build.spec.cjs` - `35b4574ad7a57b3610af0a5f7a53704c67cf20281be32d872fc005e4eaf041d1`
- `src/app/app.component.ts` - `a45c427bfebe617af16145575855988fe0cb0527d6e8f68496d3d76843c44fa3`
- `src/app/app.config.ts` - `d5527ede9cda13dbbf4df944149551754ca757bb02760bc23696df89cc35c323`
- `src/app/app.routes.ts` - `01130b236364d179cad27ef17dc17c7a7d994ea4467661f16ae22b1a7fa54f00`
- `src/app/Feature/about-component/about-component.component.html` - `831dccaa700ebacdab37566e9e0345b8254eece5d52488ee7811b015ee239444`
- `src/app/Feature/about-component/about-component.component.ts` - `74af2cda64160671653c8d02acdf1f7b6fdd95a2c4cedbdd5f98cc2eefb0000f`
- `src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.html` - `0146fc189acc76b8ed6dedd4c8d2262551ca4525f1b69694b21b1a8977d2b568`
- `src/app/Feature/admin/admin-audit-logs/admin-audit-logs.component.ts` - `11a40c5eff650fe7c8cd44495dd5d929fcbfde919eb74d93d060ce168065b055`
- `src/app/Feature/admin/admin-categories/admin-categories.component.html` - `dc8c97c16ea33d98ade73b0dd48dfd9cc30f27e30c9a0471cb990815069a8c80`
- `src/app/Feature/admin/admin-categories/admin-categories.component.ts` - `786a5d9a5d4c8bb9e1f748b9772c86972d297792473237d8b12e8a3c69d9e5c8`
- `src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.html` - `4ed59da4a431c2c5219939aa3b95d49c75f69a9a83bf0dda3e246d75fb325f48`
- `src/app/Feature/admin/admin-contact-messages/admin-contact-messages.component.ts` - `fa80f49d355e42234bc41790db4f69dc2691e3308b336249eb36528a2e9b1b8c`
- `src/app/Feature/admin/admin-info/admin-info.component.html` - `07e6ceb8a1eccf44cf7e03bfe839d16a74cd5bad2b1a7c2435b0f152dbe2950c`
- `src/app/Feature/admin/admin-info/admin-info.component.ts` - `9ccfc69ced2ad69e814de15b2f5ac105ef83d9deec8b894dcc9e95c1b397e895`
- `src/app/Feature/admin/admin-live-editor/admin-live-editor.component.html` - `622b143742af091849ae4847a08a1c5e0d579e5aaef5c7b6a95f5afd1edfee12`
- `src/app/Feature/admin/admin-live-editor/admin-live-editor.component.ts` - `cd127b0b32c10c8de76a9a14efd0c91fb7fa466dd8fbffbe94d5a99c2a67d712`
- `src/app/Feature/admin/admin-login/admin-login.component.html` - `82d6a615138b135c155ee25aeee6e62d3fde7838a72b9340724e1230a2a53041`
- `src/app/Feature/admin/admin-login/admin-login.component.spec.ts` - `72185b28b882d55567e4ea4de1610f9cb43a0fc8d67064167f12acf22501545c`
- `src/app/Feature/admin/admin-login/admin-login.component.ts` - `d44c61547ca7097cfdb057519251666b1529bff3a89d1fdf3207fe5749359649`
- `src/app/Feature/admin/admin-news/admin-news.component.html` - `381e8106ed8246581746016c8655aeb36fcfd12b4c20be4b2fab02457681c4f7`
- `src/app/Feature/admin/admin-news/admin-news.component.ts` - `43cdf848da5c0d2e5d021842905e20d0fd201cf056d5b1ff3099bb4889093d59`
- `src/app/Feature/admin/admin-overview/admin-overview.component.html` - `8ab10075461ff119ef2a996a036d93978ead25fba9038ca896d236495c7c7855`
- `src/app/Feature/admin/admin-overview/admin-overview.component.spec.ts` - `6085a090028f0420aff3e064ca284baf03a48c08626071948584c13877df93ca`
- `src/app/Feature/admin/admin-overview/admin-overview.component.ts` - `0ef1b52b2a6ccf6f3bb5de9c6988432c37bb2f16065145779cc180824775cb70`
- `src/app/Feature/admin/admin-pdfs/admin-pdfs.component.html` - `fdc44cc67ed3a0a88e533ca47bfb1448270faf0526871b2756df983f7066a391`
- `src/app/Feature/admin/admin-pdfs/admin-pdfs.component.ts` - `3f01ce739f062d67f9288fe76ef1dbded9f8575dd98decad472563f7bd2cd2ad`
- `src/app/Feature/admin/admin-products/admin-products.component.html` - `10f3dfb2d85ba7eb785d96670d83ab4d3692c165e35ac3f3152c98f86a2a7afb`
- `src/app/Feature/admin/admin-products/admin-products.component.ts` - `5aead3598fa9ca200008478863345ee1c4a8dc9f096d1fcc4b9a207a69ea2b0a`
- `src/app/Feature/admin/admin-users/admin-users.component.html` - `b67f217cd04e0e4b1ce5e727e9cd792a0b71a17812b4fd4d38c7dbf1eb2d6e3d`
- `src/app/Feature/admin/admin-users/admin-users.component.ts` - `c78bf49f5d400d73eebaca9b14df09075bd1af61f87f32aecfd3351138284b40`
- `src/app/Feature/admin/layout/admin-layout/admin-layout.component.ts` - `4dcd057cda0c1ca4c0488665e8af0ae9808c62bf8bc78809aed3907559b85c99`
- `src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.html` - `7fb7043c0ca25c5cea1c278bdd4828840a593b2ebfc93103c2bf6b887197bb37`
- `src/app/Feature/admin/layout/admin-sidebar/admin-sidebar.component.ts` - `ba7d817226545bd1447f95e9420192da40e4bede86b398740f63cf196c7ec4a7`
- `src/app/Feature/admin/layout/admin-topbar/admin-topbar.component.ts` - `36b449b0fcb3d157443214c4900c16f5bac9205ef6e5ca8d59b57e8e809afdd1`
- `src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.spec.ts` - `c2128eeb1e3f521963f37a96aba338fe20bc103cad3605fdb67ad4ed79d37f52`
- `src/app/Feature/admin/shared/admin-list-controls/admin-list-controls.component.ts` - `c1d5c86f201137adbe6df298a1d9b90cbf6eafbdda94accfdff3c6a9a39e4957`
- `src/app/Feature/contact-component/contact-component.component.html` - `39a75a449f80c397fac4c766aefc3d90dae6fc70e6011fb88bd62eb8a2bb135b`
- `src/app/Feature/contact-component/contact-component.component.ts` - `a86d22396830e2fbfc60a16dfb4c0c2c35df5833977a4580bfc430a55d938bf8`
- `src/app/Feature/footer/footer.component.html` - `228f37f9d47c2c16b6b9c38654c55b91f26d8462f5d7d6f3a7555222256b3ad6`
- `src/app/Feature/footer/footer.component.ts` - `3b9bd03e153816672a1f32db4e32a389a30e58ad4f7fdf8c382f23be5b296231`
- `src/app/Feature/home-component/home-component.component.html` - `62abc89bf7891c52721e833f5becb887e63b6427e1d5402164469cb84eb5092d`
- `src/app/Feature/home-component/home-component.component.ts` - `f0cf01148f7849a53859f8a74f0b8034d82e48c240c3fc7acb1f022c8a4912ed`
- `src/app/Feature/navbar/navbar.component.ts` - `d7e4e0b16beb68c2b3400c1c5ba3a7280adce86491883af2f854881119a51655`
- `src/app/Feature/news-component/news-component.component.html` - `9c2a72725c7213f1a7b4097578f5a051834fc2584d2500cb99dfa9c25be484d5`
- `src/app/Feature/news-component/news-component.component.ts` - `ed988b5c87fc7e66d5150f4f3a1e89daebb7f8f3ed05f35b02a6aa965df7de73`
- `src/app/Feature/products-component/products-component.component.html` - `ae2e1ea1b5f9347594fe22ef44c55c11ebb2db62a67c8d008ff2840514904ef7`
- `src/app/Feature/products-component/products-component.component.ts` - `9109fe2df4fa9a1a3ade9fdc1d36ba81609ee46441313e5cfe018e302f804315`
- `src/app/Feature/public-landing/public-landing.component.ts` - `3011536e9024544bcf803e6e09e28ebb2ca653d8a4b743e32aeba922fd992eb4`
- `src/app/layouts/public-layout/public-layout.component.html` - `568902aa6baf1ebabc3e1b99e459782d80f99baefaaac25a9c0977a3bef2d57e`
- `src/app/layouts/public-layout/public-layout.component.spec.ts` - `30a206f2c3f8deb01b96cb7edc25dad918579bdc49d715fc6e32af793ac74fe0`
- `src/app/layouts/public-layout/public-layout.component.ts` - `baa57449283bcee28a394749c2e3116b402813a27f2456f9743f835ddd2faba4`
- `src/app/shared/interceptors/auth.interceptor.spec.ts` - `9135dcbf08bc623fa08a50787029f31b630fd5c3bbc99b07c64ae4047d84e04f`
- `src/app/shared/interceptors/auth.interceptor.ts` - `29475ddcf63260646cf69dbefcf193ee4027566a65c06b3485678f7041cc977c`
- `src/app/shared/services/auth/auth.service.spec.ts` - `cf62de12306cac6d292a249dbd1563d70447bd847d03704c6dcda95e4abc2b13`
- `src/app/shared/services/auth/auth.service.ts` - `1d7ab322c0bbab2a2d40667f0ace07f5df33f1256a520ac646beda9af7b0e753`
- `src/app/shared/services/live-editor/live-editor.service.spec.ts` - `e682c825f18c2e1e76d22ed5d5f10e246d734824a180da2b5316ddacb5f79f5b`
- `src/app/shared/services/live-editor/live-editor.service.ts` - `e1c0487386829e45ab26c8e67130d02331b1c7654f0620e3b5330f26db62286d`
- `src/app/shared/services/main-info/main-info.service.spec.ts` - `0072e0299cd5cd57e59a0911636055578ee09066e68bbb227044c9aa97cfd835`
- `src/app/shared/utils/live-edit-security.spec.ts` - `53c89565519b0acbfa3690278a5a32868c671f2fdc8807d15bbed2aabeb26c65`
- `src/app/shared/utils/live-edit-security.ts` - `ea82fc618e7c47055416f48e5a04fd03964ac0c4343836a4378a9e1f7bee4065`
- `src/app/testing/test-providers.ts` - `82d0497f6b7076700cc97b74c8bb1a7c1e6b91b9b274064f2d286320af5d75e2`
- `src/assets/fonts/tajawal/OFL.txt` - `9b584984f9db0ee30347391a76eff9c0a6b03dc450c3c6afe3757a2cb3a4db87`
- `src/assets/fonts/tajawal/tajawal-400-arabic-6c9081fd00db.woff2` - `6c9081fd00db08800850fa7d214593aa94992be5159e97557aa60197252cb95a`
- `src/assets/fonts/tajawal/tajawal-400-latin-b081f7bf7906.woff2` - `b081f7bf790678b56a2c0502651d6873cbabc09e78fe40655df15f918b1e369b`
- `src/assets/fonts/tajawal/tajawal-500-arabic-4255019c1cd9.woff2` - `4255019c1cd986f7cda7869df69baf72730d61304ae14baba4acfeb13085da54`
- `src/assets/fonts/tajawal/tajawal-500-latin-9986de5db80e.woff2` - `9986de5db80ec050300f1cea25d651a5779ae62b91a39b5667ac23d0c7668cbb`
- `src/assets/fonts/tajawal/tajawal-700-arabic-fa5e72326681.woff2` - `fa5e72326681abee3a4952be582e1c2c2abb27932ef262610c078ce89541f919`
- `src/assets/fonts/tajawal/tajawal-700-latin-de8f431c146a.woff2` - `de8f431c146ab1feb612cb7ced0842ae5c4e2f12067d13db0badeca73977200b`
- `src/assets/fonts/tajawal/tajawal-800-arabic-5fa525682b48.woff2` - `5fa525682b4805d95c59943bc4405b993dc9e028fd93cb96f4b50911f3b428b7`
- `src/assets/fonts/tajawal/tajawal-800-latin-00241262004f.woff2` - `00241262004f96088a827ad4c5d423dbbc0648224e1cd990e5e5ff8e912157c9`
- `src/environments/environment.acceptance.ts` - `08fe4fcdd92a3e096c0a453918318bf6be96f94655cc18c3b942026e1a20d121`
- `src/styles.css` - `e080eb988d42d6dbddfc08bfcfbadbfdfd143a38bdf94d451fdbcf42f2450e37`
- `src/tajawal.css` - `87310f4fa9a0063d8dba5b12feb25532fddb50b1c317dab8d94398f74d8c5c02`
- `STEP6_READINESS_REPORT.md` - `353073752faf4de62538b714a5819aa27c914904d117f310ee2e9bd41ca11780`
- `STEP7_SECURITY_REPORT.md` - `60e5eb1bcad7006dd7265378bc100b51d903a6b1e7a5d6476cdbe4ea7020b62d`
- `STEP8_PERFORMANCE_REPORT.md` - `3cfac5282d2b7d115d87bcf6ee9ea166e55894194248daf16169fcbcf2750a83`
- `STEP8B_PERFORMANCE_REPORT.md` - `f523453448ddc5c671896ade4fea9d02526364786b5ff3f0342b242bd0f27e75`
- `tsconfig.app.json` - `d85ecca16998aa700d922e38ad22e973a2fe2acf7ade19789a810547264143e5`
- `tsconfig.spec.json` - `93290dc7bd7ebc8d8ed400a35f6d15921cf0b865aa12f02d2ab828a76985e9d9`

### ZaytonaBE (66)

- `.gitignore` - `14ed80e6bcda982b93c5757c199daa3089e75686947acf4829519488fc37c908`
- `API_ENDPOINTS_DOCUMENTATION.md` - `298574d97108ac2acaefd135f5607f1d0f82ab8f2a9892a3068bbec6bb775f3e`
- `API_ENDPOINTS_JIRA.md` - `a9845827f5cf3b3b14c9787f31ff1088053f999adedbe4cf29c6a87f2232c0b1`
- `Directory.Build.props` - `a883eb12b9f16ea9b3a14869626c3c99b2e5c54587d0dade64711266e2d5f21f`
- `README.md` - `92ff89b9a639e645a3dc1f4c0932ebaf277fc56d44c1eefa22a2ffbe1d42aabf`
- `scripts/Invoke-Step6Acceptance.ps1` - `f45a451ceaf609df938e916b9a9011b68637c94286273b490f0527a5028a2a44`
- `scripts/Invoke-Step7Security.ps1` - `ca2fdae83d45d2257e115aee2656818d6a630fc11537e72f0ef09253dbd09675`
- `scripts/Invoke-Step8Performance.ps1` - `a208eb1aebfaf968b41d57b32a1b31d959a44088fd9d8529410a51322ae551fc`
- `scripts/Start-Step6Local.ps1` - `cd02522ce127a81c83d6af3442ab8d5c8e61e9b88d28a4a463a1aee31fe7ff60`
- `scripts/Test-Step6Probe.ps1` - `ba015b05c09cde561b37d257aa9c0e9f9b5cd86fec39af4d254806be080bb168`
- `scripts/Test-Step7FailFast.ps1` - `17f8873e9e26756e962aed9b8c67db4578106d8affaecf3f2e324e854e7ccb0e`
- `scripts/Test-Step7Production.ps1` - `10925c24e4db788455f129caa92780b4ff46c9b338cdd851e7b05d4f31b80814`
- `src/Zytonaa.Api/appsettings.Production.json` - `168605282faae4a8b1442293ffd4db0f9e1626f5d6f8a7c27a55f2783a518871`
- `src/Zytonaa.Api/Controllers/AdminContentControllers.cs` - `25fd1c8fd268045733deb4bf1948c67149e395c5540116d160d156f52f682199`
- `src/Zytonaa.Api/Controllers/AdminManagementControllers.cs` - `1bfb012583eead85bc9bc9294457bc0be603fabce1add2899b8bad41c7332f3c`
- `src/Zytonaa.Api/Controllers/AdminUsersController.cs` - `4bec73f038236849abca081e9ecff518ea68318b1677a35cc6b1181ff610b55a`
- `src/Zytonaa.Api/Controllers/AuthController.cs` - `539d28e923ba11707f56163510ace2bf7087c134afba25a67e47fd60179f4923`
- `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.cs` - `433e9297ac91885e7f202311306784a8685e5e4e6c642c744c0c33bbc2934a9f`
- `src/Zytonaa.Api/Data/Migrations/20261212144122_Step8BProductOrdering.Designer.cs` - `9e0d1a0dd50996764e5d52dc2604abc8b8098fa1603fad65f477a57d58cdb329`
- `src/Zytonaa.Api/Data/Migrations/ZytonaaDbContextModelSnapshot.cs` - `e8a522f6f75b6bb970f9b0019202fc766450a94b937888e90c9023a4ca11e9df`
- `src/Zytonaa.Api/Data/ZytonaaDbContext.cs` - `fa46e67934694252a4f8b3703d2d40769224c7d18a2f2a3f2dca31fd2f0887c0`
- `src/Zytonaa.Api/Middleware/AuditLogMiddleware.cs` - `935ab26dd5ff1aabc3206b4d521095bd19c7798b4c595527d62902486c9ebded`
- `src/Zytonaa.Api/Middleware/ContentWriteTransactionMiddleware.cs` - `c1818880534d54550a349eaa926d63f4c05fea66cf6311cbe82c6f338dd89ab5`
- `src/Zytonaa.Api/Middleware/ExceptionHandlingMiddleware.cs` - `5a8432407ee94883a1049645be695ec59044c0e254262c779299d56eef18a207`
- `src/Zytonaa.Api/Middleware/SecurityHeadersMiddleware.cs` - `ad7bd7ed3c0dadadd10f1de38396c8755dfa47fb5fccd4bad7a7a6b363b84dfa`
- `src/Zytonaa.Api/packages.lock.json` - `a56c6764c70326ca42f60e8230f566c514ab27679ee2f88623eee85bff3b20e1`
- `src/Zytonaa.Api/Program.cs` - `7c2ae7a4bcae72dc4aa73e63c0ced592c9951a2ca0d5c21ed2dcc5bf67dd050e`
- `src/Zytonaa.Api/Security/AccountSessionLock.cs` - `a056d0d8000c6a774659b745abe6c95d4096b91376baf3c4418adf9100b1877f`
- `src/Zytonaa.Api/Security/AdminAuthorization.cs` - `9d106fab382195e0726689af7dfabdb45d6223e35ed1848938e7e14c6b4d450a`
- `src/Zytonaa.Api/Security/AdminSessionValidation.cs` - `9cb3503dcaf4e6bb891bc3651a6567fb9106baa7459820ccbbb69011a71f8355`
- `src/Zytonaa.Api/Security/DatabaseReadinessCheck.cs` - `f7c726981c86617551a3c8ccf14798089201709c0a54e092960a0da8f3530bfa`
- `src/Zytonaa.Api/Security/PasswordHashingPolicy.cs` - `ec278f73e45eebc69db3df784114cd877b0cb3ee6ebed950f6523948db00ced6`
- `src/Zytonaa.Api/Services/AuthServices.cs` - `d9fe14c978c48a3ef6cb6ad101d30781bd1b7649b8df1b8e781d01c6dd50557d`
- `src/Zytonaa.Api/Services/FileStorageService.cs` - `02f8a06382cb056579ec071b9ad5e9ffff05f46e9e058a07c50d40c5c00f0c41`
- `src/Zytonaa.Api/Services/RequestValidationException.cs` - `ea92851a91610db949e792b999fc25d39195d7ffff5a7f55fc4fb9bcd85c236c`
- `src/Zytonaa.Api/Services/UploadTracker.cs` - `b69ffd1cacb6d15c3825c8606dbc795fdb8e4d1bed1c2236a74c8b996bde283b`
- `src/Zytonaa.Api/Services/UploadValidation.cs` - `9d972aa99909cd2ec083500bbc28f3e0517117454c6848ff79ed07bea7da6ee2`
- `src/Zytonaa.Api/Zytonaa.Api.csproj` - `2396967373f0b929c2d3979ff3853661d7aa2502239dd08b50746a8f4b57ca09`
- `STEP6_READINESS_REPORT.md` - `353073752faf4de62538b714a5819aa27c914904d117f310ee2e9bd41ca11780`
- `STEP7_SECURITY_REPORT.md` - `49d21252ce45734023f1565246f8987b605355aa6f7dedc8df4e01010029f41e`
- `STEP8_PERFORMANCE_REPORT.md` - `3cfac5282d2b7d115d87bcf6ee9ea166e55894194248daf16169fcbcf2750a83`
- `STEP8B_PERFORMANCE_REPORT.md` - `f523453448ddc5c671896ade4fea9d02526364786b5ff3f0342b242bd0f27e75`
- `STEP8C_RENDERING_REPORT.md` - `30db4983ee791e6b266b8b926f3ab8802041af94f5ffc846380c93792a0e3feb`
- `tests/step6-acceptance/auth-acceptance.cjs` - `52cac95d6a3b3a61712feafddbcf4d2adf46ce3e17fe373b4ac5e8ec13586f68`
- `tests/step6-acceptance/auth-extended.cjs` - `589fba80cadb1ca006b8141c18e1c1487a189997dbe03d219e644ed2a9b41b73`
- `tests/step6-acceptance/browser-acceptance.cjs` - `d55b230e87f7e343eb26e5cc0de60d73be12742aad648cef380843763e2db4b8`
- `tests/step6-acceptance/package-lock.json` - `0aef1f6010ae284fe0dc6b10333119b618eaf43676b863c30b37e497741f0a35`
- `tests/step6-acceptance/package.json` - `31d8d1112fb9444c1935a696748b98ff0c549185856a23d62d7cc7d7e24c5f6a`
- `tests/step6-acceptance/post-restart.cjs` - `37f874febd1aa138d3ea9cc30c8da295441e259cd0cc3d98e1bc9e4fadea1185`
- `tests/step6-acceptance/README.md` - `46a610a4f78224e09afb4e913e0a5fa5cea1189602b7d1e64cb1f90499302536`
- `tests/step7-acceptance/optimized-browser.cjs` - `4e324229c9404463ab025a1f4dc495cdf4a7fca5c32a39a0dcc64442af8a2907`
- `tests/step7-acceptance/README.md` - `100a09f742d7a8c6a02061934da6d1d2f28403f8f4c3d051f21e2799c0cab2cd`
- `tests/step7-acceptance/security.cjs` - `33fab1bc77608f88ff66fcdd46b147a23bb435d8f477d00ca72b42ac8e851a87`
- `tests/step8-acceptance/public-performance.cjs` - `c6aabc1d12d3c6f79550ea42257c43b87df17f46717777475140150046746814`
- `tests/step8b-acceptance/font-performance.cjs` - `31f4c80991b62d44bce707eaaf8d76c2a2d0bc17391badba93f2576c8ba6c1d9`
- `tests/Zytonaa.Security.Tests/packages.lock.json` - `6bc4b28330d6e3c064f2740c1c3b589e9442c40ed5906454f38669bb449bf580`
- `tests/Zytonaa.Security.Tests/ProductOrderingIndexTests.cs` - `d69cebef65b6c7de1d49b94e4b9c7192399a3206c4688994af723debe35c3ef8`
- `tests/Zytonaa.Security.Tests/SecurityTests.cs` - `3b7a43a75a1a0aab87cb11100c738bf5302e4c70e48f1eaa74315d3d5af29cab`
- `tests/Zytonaa.Security.Tests/SessionQueryTests.cs` - `ae72e40288e3b0ab761da79a7f3ff83e1a0cd9a6999f36a4ba912c50f7f35806`
- `tests/Zytonaa.Security.Tests/SqlSessionTests.cs` - `a57eaeb0c846f8cbad56f4ab90ce65d99571feb2cdb571c3dcb0ab5302b523ef`
- `tests/Zytonaa.Security.Tests/Zytonaa.Security.Tests.csproj` - `32653a3be63c94fa7790c436832f6b7b48a2582517edd6ad21f17a63ba5d0a4b`
- `tests/Zytonaa.SecurityChecks/packages.lock.json` - `09c45027a2a70ef5746b12409af993b250b6d1defd4490db74968faad6bfb440`
- `tests/Zytonaa.SecurityChecks/Program.cs` - `d6b0ba26167adfb46e3f16d64d5473a3c4d82d8dceb28faadae441524c54b461`
- `tests/Zytonaa.SecurityChecks/Zytonaa.SecurityChecks.csproj` - `4302cb49113aa73efacde3076c1c9888372010739fefb7c28fdb1d5d6efd319d`
- `Zytonaa.Backend.slnx` - `28b1cb79246d924b24e4dc3f73e30f623bc4ded98bcdb408fa80aec18e51f689`
- `STEP8C_CLOSURE_REPORT.md` - see private final manifest for its SHA-256 (a report cannot contain its own hash).
