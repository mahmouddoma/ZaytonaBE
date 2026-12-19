# Zytonaa API contract

Reviewed against local source on 2026-12-10. Local base: `http://localhost:5002/api`; frontend production configuration: `https://zytonaa.com/api`. Production readiness is BLOCKED pending SQL Server acceptance and dependency remediation. Legacy Jira/OTP documents are historical.

## Authentication

Login uses username/password. OTP is restricted to password recovery for the active primary administrator configured by `Admin:InitialEmail`; legacy OTP login routes remain unavailable.

| Method | Route | Request and behavior |
| --- | --- | --- |
| POST | `/api/auth/login` | JSON `{ username,password }`; normalized username. Invalid credentials: 401. Limit: ten requests per IP per ten minutes, then 429. |
| POST | `/api/auth/change-initial-password` | Restricted Bearer setup token and JSON `{ currentPassword,newPassword }`. |
| POST | `/api/auth/change-password` | Normal admin Bearer and same JSON. Revokes prior sessions and returns replacement. |
| POST | `/api/auth/request-password-recovery` | JSON `{ email }`. Generic response; sends a five-minute OTP only to the primary account when SMTP is configured. |
| POST | `/api/auth/recover-password` | JSON `{ email,code,newPassword }`. Consumes the code, changes the password, revokes existing sessions and returns 204; no login session is issued. |
| POST | `/api/auth/refresh-token` | HttpOnly cookie, `X-Zytonaa-Request: 1`, credentials enabled; body ignored. Rotates cookie/session. |
| GET | `/api/auth/me` | Normal admin Bearer; current account DTO. |
| POST | `/api/auth/logout` | Refresh cookie plus CSRF header; 204 and cookie deletion. Missing header: 400. |

Setup response: `{ requiresPasswordChange:true,accessToken }`. Setup token: five minutes, `scope=change_password`, password authentication method and password-version hash, without admin role/permissions. It cannot authorize admin policies or survive password reset. No refresh cookie is issued.

Only the primary admin can manage accounts and reset another admin's temporary password. Account management cannot disable, delete, change the email of, or reset the primary admin. The OTP permits five failed attempts and is subject to request limits. SMTP must be configured in the deployment environment.

Normal response: `{ accessToken,expiresInSeconds,user,requiresPasswordChange:false }`. User: `id,email,displayName,roleName,permissions`. New passwords must differ and contain 12–128 characters. No raw refresh token is returned in JSON. Cookie: `zytonaa_refresh`, HttpOnly, SameSite=Strict, Path=/api/auth, Secure outside Development. Defaults: access 15 minutes, refresh 14 days, JWT clock skew one minute. Server stores refresh hashes only.

JWT validation checks signature, issuer, audience, lifetime, password authentication method, allowed email, active account, setup state and live session. Rotation consumes a session once in a SQL transaction and invalidates the old access token. Logout revokes the presented session; password changes revoke all earlier sessions. Older JWTs without a session claim are rejected. Signing-key rotation alone does not revoke refresh sessions. Real SQL concurrency/revocation acceptance is pending.

Admin policies require role `Admin`; permission policies additionally require `dashboard:read`, `content:write`, `translations:manage`, `messages:manage`, `users:manage`, or `audit:read`. Missing/invalid/expired authentication: 401. A valid setup principal lacking required permissions: 403. Consult the readiness report for HTTP versus unit checks.

## Public content

| Method | Routes | Contract |
| --- | --- | --- |
| GET | `/api/categories`, `/api/products`, `/api/news`, `/api/pdfs` | Arrays by default. `paged=true&page=1&pageSize=50` returns `{ items,page,pageSize,totalCount }`. `lang=ar|en`; products support `search`. |
| GET | Those routes plus `/{id}` | Localized DTO or 404 for missing/inactive/unpublished entries. |
| GET | `/api/main-info` | Localized company/contact information including Instagram URL. |
| GET | `/api/live-edits?route=/about&lang=ar` | Active route/language edits. |
| GET | `/api/translations?lang=en` | Localized translations. |
| POST | `/api/contact-messages` | JSON `{ name,email?,phone?,subject?,message }`. Five per IP per ten minutes. |

Public queries hide inactive products/categories/PDFs and unpublished news even with `activeOnly=false` or `publishedOnly=false`. Use admin endpoints for inactive records. Product DTO: `id,name,desc,img`; categories: `id,name,img,imageUrl,size`; news: `id,title,content,image,publishDate,author`; PDFs: `id,name,path,uploadDate`.

## Admin management

| Routes | Methods | Permission and request |
| --- | --- | --- |
| `/api/admin/categories`, `/api/admin/products`, `/api/admin/news`, `/api/admin/pdfs` | GET list, GET `{id}`, POST, PUT `{id}`, DELETE `{id}` | `content:write`; multipart writes. |
| `/api/admin/media` | POST | `content:write`; multipart `File`, `Kind` (`Image|Pdf`). |
| `/api/admin/live-edits` | GET list, GET `{id}`, POST, PUT `{id}`, DELETE `{id}`, DELETE `by-route` | `content:write`; JSON `{ route,selector,type,label,value,language,isActive }`; type `text|image`. |
| `/api/admin/translations` | GET list, GET `{id}`, POST, PUT `{id}`, DELETE `{id}` | `translations:manage`; JSON `{ key,section,ar,en }`. |
| `/api/admin/contact-messages` | GET list, GET `{id}`, PUT `{id}/status`, DELETE `{id}` | `messages:manage`; status JSON `{ status }`. |
| `/api/admin/main-info` | GET, PUT multipart | `content:write`; company fields, logo, AddressesJson/PhonesJson. |
| `/api/admin/dashboard/overview` | GET | `dashboard:read`. |
| `/api/admin/users` | GET list, GET `{id}`, POST, PUT `{id}`, DELETE `{id}` | `users:manage`; JSON `{ email,username,displayName,isActive,temporaryPassword? }`. Creation requires allowlisted email and temporary password; reset forces setup and revokes sessions. |
| `/api/admin/audit-logs` | GET | `audit:read`. |

Multipart categories: `NameAr,NameEn,Size,DisplayOrder,IsActive,Image` (legacy `Name`). Products: `CategoryId,NameAr,NameEn,DescriptionAr,DescriptionEn,DisplayOrder,IsActive,Image` (legacy `Name,Description`). News: `TitleAr,TitleEn,ContentAr,ContentEn,Author,PublishDateUtc,IsPublished,Image` (legacy `Title,Content`). PDFs: `NameAr,NameEn,DisplayOrder,IsActive,File` (legacy `Name`). Controller forms and DTOs define optional URL fields.

Success responses are raw DTOs, arrays, paged results, or 204. Model validation may return ProblemDetails; controller errors may be strings or `{ message }`; exception middleware returns `{ success:false,data:null,message,errors:null }`. Persistence errors are redacted. Invalid requests: 400; unsupported media: 415; rate limits: 429; missing resources: 404.

## Uploads and persistence

Images: JPG/JPEG/PNG/WebP extension/MIME/signature checks; default 5 MB. PDFs: `.pdf`, `application/pdf`, PDF signature; default 20 MB. PNG/JPEG dimensions are checked when readable in the first 4096 bytes, default maximum 4096×4096. This does not fully decode files, scan PDFs for malware, or enforce WebP dimensions; these remain security limitations.

Files use random names under `wwwroot/uploads/{images|pdfs}/yyyy/MM`; SQL stores metadata. Resolve relative URLs against the backend origin. PDF URLs require an active referencing PDF; images are public assets, so deactivation does not revoke known image URLs. Persist SQL and uploads together. `/health` checks process health only.
