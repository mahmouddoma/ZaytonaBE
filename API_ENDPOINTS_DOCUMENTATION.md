# Zytonaa Backend API Endpoints - Complete Documentation

**Project:** Zytonaa Backend API  
**Version:** 1.0.0  
**Target Framework:** .NET 10  
**Base URL:** https://api.zytonaa.com (production) | http://localhost:5000 (development)  
**Documentation Date:** 2024  

---

## Table of Contents

1. [Authentication Endpoints](#authentication-endpoints)
2. [Public Content Endpoints](#public-content-endpoints)
3. [Admin Users Management](#admin-users-management)
4. [Admin Content Management](#admin-content-management)
5. [Admin Configuration & Management](#admin-configuration--management)
6. [Admin Dashboard](#admin-dashboard)
7. [Admin Audit Logs](#admin-audit-logs)
8. [Response Formats](#response-formats)
9. [Error Handling](#error-handling)
10. [Authorization Policies](#authorization-policies)

---

# Authentication Endpoints

## JIRA-AUTH-001: Request OTP

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/auth/request-otp`  
**Authentication:** None  

### Description
Request a one-time password (OTP) for admin login. The OTP will be sent to the provided email address. User email must be in the configured allowed admin emails list.

### Request

**Content-Type:** `application/json`

```json
{
  "email": "admin@zytonaa.com"
}
```

**Request DTO:**
```csharp
public sealed record RequestOtpRequest(string Email);
```

### Response

**Success (200 OK):**
```json
{
  "sent": true,
  "expiresInSeconds": 300
}
```

**Response DTO:**
```csharp
public sealed record RequestOtpResponse(
  bool Sent,
  int ExpiresInSeconds
);
```

**Error (400 Bad Request):**
```json
{
  "message": "Email is required."
}
```

**Error (500 Internal Server Error):**
```json
{
  "message": "SMTP service is not configured or credentials are missing."
}
```

### Notes
- OTP expires in 5 minutes (300 seconds)
- Only configured admin emails can request OTP
- IP address and User-Agent are logged for security audit
- Email is normalized (converted to lowercase) before processing
- Multiple OTP requests before verification will invalidate previous codes
- Implement exponential backoff for repeated requests from same email

---

## JIRA-AUTH-002: Verify OTP

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/auth/verify-otp`  
**Authentication:** None  

### Description
Verify the OTP code provided via email and receive JWT access token, refresh token, and user information.

### Request

**Content-Type:** `application/json`

```json
{
  "email": "admin@zytonaa.com",
  "code": "123456"
}
```

**Request DTO:**
```csharp
public sealed record VerifyOtpRequest(
  string Email,
  string Code
);
```

### Response

**Success (200 OK):**
```json
{
  "accessToken": "eyJ0eXAiOiJKV1QiLCJhbGciOiJIUzI1NiJ9...",
  "refreshToken": "lxkP9mQqRxAB1cD2eF3gH4iJ5kL6mN7oP8qR9sT0uV1wX2yZ3aB...",
  "expiresInSeconds": 3600,
  "user": {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "admin@zytonaa.com",
	"displayName": "Admin User",
	"roleName": "Admin",
	"permissions": [
	  "ManageContent",
	  "ManageUsers",
	  "ManageTranslations",
	  "ManageMessages",
	  "DashboardRead",
	  "ReadAudit"
	]
  }
}
```

**Response DTO:**
```csharp
public sealed record AuthResponse(
  string AccessToken,
  string RefreshToken,
  int ExpiresInSeconds,
  AuthUserDto User
);

public sealed record AuthUserDto(
  Guid Id,
  string Email,
  string DisplayName,
  string RoleName,
  string[] Permissions
);
```

**Error (401 Unauthorized):**
```json
{
  "message": "Invalid OTP code or OTP has expired."
}
```

**Error (400 Bad Request):**
```json
{
  "message": "Email and code are required."
}
```

### Notes
- OTP code must match exactly (case-sensitive)
- OTP must not be expired (5-minute validity)
- Access token valid for 60 minutes (configurable via settings)
- Refresh token is hashed and stored in database
- Last login timestamp is updated for the admin user
- Tokens are JWT (JSON Web Tokens) signed with HS256 algorithm
- IP address is logged for security audit trail

---

## JIRA-AUTH-003: Refresh Token

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/auth/refresh-token`  
**Authentication:** None  

### Description
Exchange a valid refresh token for a new access token and refresh token pair.

### Request

**Content-Type:** `application/json`

```json
{
  "refreshToken": "lxkP9mQqRxAB1cD2eF3gH4iJ5kL6mN7oP8qR9sT0uV1wX2yZ3aB..."
}
```

**Request DTO:**
```csharp
public sealed record RefreshTokenRequest(string RefreshToken);
```

### Response

**Success (200 OK):**
```json
{
  "accessToken": "eyJ0eXAiOiJKV1QiLCJhbGciOiJIUzI1NiJ9...",
  "refreshToken": "lxkP9mQqRxAB1cD2eF3gH4iJ5kL6mN7oP8qR9sT0uV1wX2yZ3aB...",
  "expiresInSeconds": 3600,
  "user": {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "admin@zytonaa.com",
	"displayName": "Admin User",
	"roleName": "Admin",
	"permissions": [
	  "ManageContent",
	  "ManageUsers",
	  "ManageTranslations",
	  "ManageMessages",
	  "DashboardRead",
	  "ReadAudit"
	]
  }
}
```

**Response DTO:** Same as JIRA-AUTH-002

**Error (401 Unauthorized):**
```json
{
  "message": "Invalid or expired refresh token."
}
```

### Notes
- Refresh token must be valid and not revoked
- New refresh token is issued (rotating tokens)
- Old refresh token is invalidated after successful refresh
- IP address is tracked for security
- Implement refresh token rotation policy
- Recommended to refresh before token expiration (check expiration time on client)

---

## JIRA-AUTH-004: Get Current User (Me)

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/auth/me`  
**Authentication:** Required (AdminOnly Policy)  

### Description
Retrieve information about the currently authenticated admin user.

### Request

**Headers:**
```
Authorization: Bearer {accessToken}
```

No request body required.

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "admin@zytonaa.com",
  "displayName": "Admin User",
  "roleName": "Admin",
  "permissions": [
	"ManageContent",
	"ManageUsers",
	"ManageTranslations",
	"ManageMessages",
	"DashboardRead",
	"ReadAudit"
  ]
}
```

**Response DTO:**
```csharp
public sealed record AuthUserDto(
  Guid Id,
  string Email,
  string DisplayName,
  string RoleName,
  string[] Permissions
);
```

**Error (401 Unauthorized):**
```json
{
  "message": "User is not authenticated or access token is invalid."
}
```

**Error (404 Not Found):**
```json
{
  "message": "User not found in the system."
}
```

### Notes
- Requires valid JWT access token in Authorization header
- Returns all admin permissions available
- Uses JWT claim `ClaimTypes.NameIdentifier` to identify user
- Cache this response on client for 1-5 minutes to reduce API calls
- Useful for displaying user info in admin dashboard header

---

## JIRA-AUTH-005: Logout

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `POST /api/auth/logout`  
**Authentication:** None  

### Description
Invalidate the provided refresh token and logout the user session.

### Request

**Content-Type:** `application/json`

```json
{
  "refreshToken": "lxkP9mQqRxAB1cD2eF3gH4iJ5kL6mN7oP8qR9sT0uV1wX2yZ3aB..."
}
```

**Request DTO:**
```csharp
public sealed record LogoutRequest(string RefreshToken);
```

### Response

**Success (204 No Content):**
No response body

### Notes
- Refresh token is marked as revoked/inactive in database
- Any subsequent refresh token usage will fail
- Access token cannot be revoked (token-based), but will expire naturally
- User must request new OTP to login again after logout
- Clear all tokens from client storage after successful logout
- Can be called even if refresh token is already expired

---

## JIRA-AUTH-006: Legacy Password Login (Deprecated)

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Deprecated ⚠️  
**API Route:** `POST /api/Auth/Login` or `POST /api/auth/Auth/Login`  
**Authentication:** None  

### Description
Legacy endpoint for password-based login. **Currently disabled and unavailable.**

### Response

**Error (400 Bad Request):**
```json
{
  "message": "Password login is disabled. Use /api/auth/request-otp and /api/auth/verify-otp."
}
```

### Notes
- **DO NOT USE** - This endpoint is intentionally disabled
- All admin authentication must use OTP flow (JIRA-AUTH-001 and JIRA-AUTH-002)
- Marked with `ApiExplorerSettings(IgnoreApi = true)` so hidden from Swagger
- Password-based authentication removed for security

---

# Public Content Endpoints

These endpoints are **public** and do not require authentication. They are optimized for frontend public pages.

## JIRA-CONTENT-001: Get All Categories

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/categories`  
**Authentication:** Not required  
**Cache Recommendation:** 5-10 minutes  

### Description
Retrieve a list of all product categories with optional pagination and language selection.

### Request

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" (Arabic) or "en" (English)
- `activeOnly` (boolean, optional, default: true) - Only return active categories
- `paged` (boolean, optional, default: false) - Return paginated results
- `page` (integer, optional, default: 1) - Page number (used if paged=true)
- `pageSize` (integer, optional, default: 50, max: 200) - Items per page (used if paged=true)

**Example URL:**
```
GET /api/categories?lang=ar&activeOnly=true&paged=false
GET /api/categories?lang=en&paged=true&page=1&pageSize=10
```

### Response

**Success (200 OK) - Unpaged:**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"name": "الإلكترونيات",
	"img": null,
	"imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics.webp",
	"size": "large"
  },
  {
	"id": "550e8400-e29b-41d4-a716-446655440001",
	"name": "الملابس",
	"img": null,
	"imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/clothing.webp",
	"size": "medium"
  }
]
```

**Success (200 OK) - Paged:**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "name": "الإلكترونيات",
	  "img": null,
	  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics.webp",
	  "size": "large"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 15
}
```

**Response DTO:**
```csharp
public sealed record CategoryPublicDto(
  Guid Id,
  string Name,
  string? Img,
  string? ImageUrl,
  string Size
);

public sealed class PagedResult<T>
{
  public IReadOnlyList<T> Items { get; init; }
  public int Page { get; init; }
  public int PageSize { get; init; }
  public int TotalCount { get; init; }
}
```

**Error (400 Bad Request):**
```json
{
  "message": "pageSize must be between 1 and 200."
}
```

### Notes
- Results are **ordered by DisplayOrder** then **NameAr**
- Name is automatically picked based on language (Arabic or English)
- No authentication required - suitable for public website
- Caching recommended for 5-10 minutes
- `img` field is typically null; use `imageUrl` instead
- `size` can be: "small", "medium", or "large"
- When `activeOnly=true`, only categories with `IsActive=true` are returned

---

## JIRA-CONTENT-002: Get Category by ID

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/categories/{id}`  
**Authentication:** Not required  
**Cache Recommendation:** 5-10 minutes  

### Description
Retrieve a single category by its ID with language selection.

### Request

**Path Parameters:**
- `id` (GUID, required) - Unique category identifier

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

**Example URL:**
```
GET /api/categories/550e8400-e29b-41d4-a716-446655440000?lang=ar
```

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "name": "الإلكترونيات",
  "img": null,
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics.webp",
  "size": "large"
}
```

**Response DTO:** `CategoryPublicDto` (see JIRA-CONTENT-001)

**Error (404 Not Found):**
```json
{
  "message": "Category not found."
}
```

### Notes
- Returns null if category not found
- Language selection affects the `name` field only
- Safe for public API usage
- Implement client-side caching for frequently accessed categories

---

## JIRA-CONTENT-003: Get All Products

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/products`  
**Authentication:** Not required  
**Cache Recommendation:** 5-10 minutes  

### Description
Retrieve a list of all products with optional filtering, pagination, and language selection.

### Request

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"
- `activeOnly` (boolean, optional, default: true) - Only return active products
- `paged` (boolean, optional, default: false) - Return paginated results
- `page` (integer, optional, default: 1) - Page number
- `pageSize` (integer, optional, default: 50, max: 200) - Items per page

**Example URL:**
```
GET /api/products?lang=ar&activeOnly=true
GET /api/products?paged=true&page=1&pageSize=20
```

### Response

**Success (200 OK) - Unpaged:**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"name": "لاب توب ديل",
	"desc": "لاب توب عالي الأداء",
	"img": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop.webp"
  },
  {
	"id": "550e8400-e29b-41d4-a716-446655440001",
	"name": "ماوس لاسلكي",
	"desc": "ماوس ارجونوميك",
	"img": "https://cdn.zytonaa.com/uploads/images/2026/05/mouse.webp"
  }
]
```

**Success (200 OK) - Paged:**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "name": "لاب توب ديل",
	  "desc": "لاب توب عالي الأداء",
	  "img": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop.webp"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 127
}
```

**Response DTO:**
```csharp
public sealed record ProductPublicDto(
  Guid Id,
  string Name,
  string Desc,
  string? Img
);
```

### Notes
- Results are **ordered by DisplayOrder** then **NameAr**
- Both name and description are auto-picked based on language
- No category information included in public list view
- For product details including category, use JIRA-CONTENT-004
- No authentication required

---

## JIRA-CONTENT-004: Get Product by ID

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/products/{id}`  
**Authentication:** Not required  
**Cache Recommendation:** 5-10 minutes  

### Description
Retrieve a single product by ID with full details and language selection.

### Request

**Path Parameters:**
- `id` (GUID, required) - Unique product identifier

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

**Example URL:**
```
GET /api/products/550e8400-e29b-41d4-a716-446655440000?lang=en
```

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "name": "Dell Laptop",
  "desc": "High-performance laptop with Intel i7",
  "img": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop.webp"
}
```

**Response DTO:** `ProductPublicDto`

**Error (404 Not Found):**
```json
{
  "message": "Product not found."
}
```

---

## JIRA-CONTENT-005: Get All News

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/news`  
**Authentication:** Not required  
**Cache Recommendation:** 5 minutes  

### Description
Retrieve a list of all published news articles with optional pagination and language selection.

### Request

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"
- `publishedOnly` (boolean, optional, default: true) - Only published articles
- `paged` (boolean, optional, default: false) - Return paginated results
- `page` (integer, optional, default: 1) - Page number
- `pageSize` (integer, optional, default: 50, max: 200) - Items per page

**Example URL:**
```
GET /api/news?lang=ar&publishedOnly=true
GET /api/news?paged=true&page=1&pageSize=10
```

### Response

**Success (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"title": "أخبار جديدة من الشركة",
	"content": "محتوى الخبر...",
	"image": "https://cdn.zytonaa.com/uploads/images/2026/05/news1.webp",
	"publishDate": "2024-05-18T10:30:00Z",
	"author": "Admin"
  }
]
```

**Response DTO:**
```csharp
public sealed record NewsPublicDto(
  Guid Id,
  string Title,
  string Content,
  string? Image,
  DateTime PublishDate,
  string? Author
);
```

**Notes:**
- Results are **ordered by PublishDate descending** (newest first)
- Title and content are auto-picked based on language
- Only articles with `IsPublished=true` are returned (when `publishedOnly=true`)
- Content includes full HTML/text as stored

---

## JIRA-CONTENT-006: Get News by ID

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/news/{id}`  
**Authentication:** Not required  
**Cache Recommendation:** 5-10 minutes  

### Description
Retrieve a single news article by ID with full details.

### Request

**Path Parameters:**
- `id` (GUID, required) - Unique news article identifier

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "title": "Company News Update",
  "content": "Full article content...",
  "image": "https://cdn.zytonaa.com/uploads/images/2026/05/news1.webp",
  "publishDate": "2024-05-18T10:30:00Z",
  "author": "John Admin"
}
```

**Response DTO:** `NewsPublicDto`

---

## JIRA-CONTENT-007: Get All PDFs

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/pdfs`  
**Authentication:** Not required  

### Description
Retrieve a list of all downloadable PDF files with optional pagination.

### Request

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"
- `activeOnly` (boolean, optional, default: true) - Only active PDFs
- `paged` (boolean, optional, default: false) - Return paginated results
- `page` (integer, optional, default: 1) - Page number
- `pageSize` (integer, optional, default: 50) - Items per page

### Response

**Success (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"name": "دليل المستخدم",
	"path": "https://cdn.zytonaa.com/uploads/pdfs/2026/05/guide.pdf",
	"uploadDate": "2024-05-15T08:00:00Z"
  }
]
```

**Response DTO:**
```csharp
public sealed record PdfPublicDto(
  Guid Id,
  string Name,
  string Path,
  DateTime UploadDate
);
```

---

## JIRA-CONTENT-008: Get PDF by ID

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/pdfs/{id}`  
**Authentication:** Not required  

### Description
Retrieve a single PDF file information by ID.

### Request

**Path Parameters:**
- `id` (GUID, required) - Unique PDF identifier

**Query Parameters:**
- `lang` (string, optional, default: "ar")

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "name": "User Guide",
  "path": "https://cdn.zytonaa.com/uploads/pdfs/2026/05/guide.pdf",
  "uploadDate": "2024-05-15T08:00:00Z"
}
```

**Response DTO:** `PdfPublicDto`

---

## JIRA-CONTENT-009: Get Main Company Information

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/main-info`  
**Authentication:** Not required  
**Cache Recommendation:** 15-30 minutes  

### Description
Retrieve main company information including company name, contact details, addresses, phone numbers, and social media links.

### Request

**Query Parameters:**
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

**Example URL:**
```
GET /api/main-info?lang=ar
```

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "companyName": "زيتونة للتجارة",
  "whoWeAre": "نحن شركة متخصصة في البيع والتوزيع",
  "purpose": "توفير أفضل الخدمات التجارية",
  "logoUrl": "https://cdn.zytonaa.com/uploads/images/logo.webp",
  "email": "info@zytonaa.com",
  "whatsAppPhone": "+966501234567",
  "facebookUrl": "https://facebook.com/zytonaa",
  "linkedInUrl": "https://linkedin.com/company/zytonaa",
  "mapUrl": "https://maps.google.com/?q=zytonaa",
  "addresses": [
	{
	  "line1": "شارع النيل، المنطقة التجارية",
	  "line2": "بناء رقم 5",
	  "city": "الرياض",
	  "state": "منطقة الرياض",
	  "isPrimary": true,
	  "displayOrder": 1
	},
	{
	  "line1": "شارع الملك فهد",
	  "line2": "برج التجارة",
	  "city": "جدة",
	  "state": "منطقة مكة",
	  "isPrimary": false,
	  "displayOrder": 2
	}
  ],
  "phones": [
	{
	  "number": "+966112345678",
	  "label": "الخط الرئيسي",
	  "isPrimary": true,
	  "displayOrder": 1
	},
	{
	  "number": "+966114567890",
	  "label": "الدعم الفني",
	  "isPrimary": false,
	  "displayOrder": 2
	}
  ]
}
```

**Response DTO:**
```csharp
public sealed record MainInfoPublicDto(
  Guid Id,
  string CompanyName,
  string? WhoWeAre,
  string? Purpose,
  string? LogoUrl,
  string? Email,
  string? WhatsAppPhone,
  string? FacebookUrl,
  string? LinkedInUrl,
  string? MapUrl,
  IReadOnlyList<object> Addresses,
  IReadOnlyList<object> Phones
);
```

**Error (404 Not Found):**
```json
{
  "message": "Main information not found."
}
```

### Notes
- Company information is singleton (only one record)
- Text fields are language-aware (Arabic/English)
- Addresses are ordered by `DisplayOrder`
- Phones are ordered by `DisplayOrder`
- Primary contact marked with `isPrimary=true`
- Ideal for footer, about page, and contact page

---

## JIRA-CONTENT-010: Get Live Edits for Page

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `GET /api/live-edits`  
**Authentication:** Not required  

### Description
Retrieve live editable content for a specific page route. Used for real-time content editing without deployment.

### Request

**Query Parameters:**
- `route` (string, required) - Page route: "/", "/about", "/products", "/news", "/contact"
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

**Example URL:**
```
GET /api/live-edits?route=/&lang=ar
GET /api/live-edits?route=/products&lang=en
```

### Response

**Success (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"route": "/",
	"selector": ".hero-title",
	"type": "text",
	"label": "Hero Title",
	"value": "مرحبا بك في زيتونة",
	"language": "ar",
	"isActive": true,
	"createdAtUtc": "2024-05-01T10:00:00Z",
	"updatedAtUtc": "2024-05-18T14:30:00Z"
  },
  {
	"id": "550e8400-e29b-41d4-a716-446655440001",
	"route": "/",
	"selector": ".hero-image",
	"type": "image",
	"label": "Hero Image",
	"value": "https://cdn.zytonaa.com/uploads/images/2026/05/hero.webp",
	"language": "all",
	"isActive": true,
	"createdAtUtc": "2024-05-01T10:00:00Z",
	"updatedAtUtc": null
  }
]
```

**Response DTO:**
```csharp
public sealed record LiveEditDto(
  Guid Id,
  string Route,
  string Selector,
  string Type,
  string Label,
  string Value,
  string Language,
  bool IsActive,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc
);
```

**Error (400 Bad Request):**
```json
{
  "message": "route is required."
}
```

### Notes
- `route` must be one of: "/", "/about", "/products", "/news", "/contact"
- `selector` is CSS selector for DOM element
- `type` can be: "text" or "image"
- `language` can be: "ar", "en", or "all"
- Only active edits are returned (`isActive=true`)
- Use CSS selectors on frontend to replace content based on selector
- Allows admins to update page content without code deployment

---

## JIRA-CONTENT-011: Get Site Translations

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/translations`  
**Authentication:** Not required  
**Cache Recommendation:** 10-30 minutes  

### Description
Retrieve site translations (i18n) for UI labels, buttons, and messages. Optionally filter by section.

### Request

**Query Parameters:**
- `section` (string, optional) - Filter translations by section (e.g., "header", "footer", "buttons")
- `lang` (string, optional, default: "ar") - Language code: "ar" or "en"

**Example URL:**
```
GET /api/translations?lang=ar
GET /api/translations?section=header&lang=en
```

### Response

**Success (200 OK):**
```json
[
  {
	"key": "welcome",
	"section": "header",
	"value": "مرحبا"
  },
  {
	"key": "contact_us",
	"section": "buttons",
	"value": "اتصل بنا"
  },
  {
	"key": "all_rights_reserved",
	"section": "footer",
	"value": "جميع الحقوق محفوظة"
  }
]
```

**Response DTO:**
```csharp
public sealed record TranslationPublicDto(
  string Key,
  string Section,
  string Value
);
```

### Notes
- Results are **ordered by section then key**
- Value is auto-picked based on language parameter
- Returns empty array if no translations found for section
- Implement client-side caching for 10-30 minutes
- Used for complete site localization/i18n
- Section and key are case-sensitive

---

## JIRA-CONTENT-012: Create Contact Message

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/contact-messages`  
**Authentication:** Not required  

### Description
Submit a contact message from the public contact form. This creates a new contact message for admin review.

### Request

**Content-Type:** `application/json`

```json
{
  "name": "محمد أحمد",
  "email": "customer@example.com",
  "phone": "+966501234567",
  "subject": "استفسار عن المنتجات",
  "message": "أريد معرفة المزيد عن منتجاتكم"
}
```

**Request DTO:**
```csharp
public sealed record ContactMessageRequest(
  string Name,
  string? Email,
  string? Phone,
  string? Subject,
  string Message
);
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "name": "محمد أحمد",
  "email": "customer@example.com",
  "phone": "+966501234567",
  "subject": "استفسار عن المنتجات",
  "message": "أريد معرفة المزيد عن منتجاتكم",
  "source": "web",
  "status": "New",
  "createdAtUtc": "2024-05-18T14:30:00Z",
  "readAtUtc": null
}
```

**Response DTO:**
```csharp
public sealed record ContactMessageDto(
  Guid Id,
  string Name,
  string? Email,
  string? Phone,
  string? Subject,
  string Message,
  string Source,
  string Status,
  DateTime CreatedAtUtc,
  DateTime? ReadAtUtc
);
```

**Error (400 Bad Request):**
```json
{
  "message": "Name and message are required."
}
```

### Notes
- `name` and `message` are **required**
- `email`, `phone`, `subject` are optional
- Initial status is always "New"
- `source` is automatically set to "web"
- `readAtUtc` is null until admin marks as read
- HTML sanitization applied to message content
- Implement client-side validation and rate limiting

---

# Admin Users Management

All endpoints in this section require authentication with `ManageUsers` policy.

## JIRA-ADMIN-USERS-001: Get All Admin Users

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/users`  
**Authentication:** Required (ManageUsers Policy)  

### Description
Retrieve a list of all admin users in the system.

### Request

**Headers:**
```
Authorization: Bearer {accessToken}
```

### Response

**Success (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "admin@zytonaa.com",
	"displayName": "Admin User",
	"roleName": "Admin",
	"isActive": true,
	"createdAtUtc": "2024-01-15T10:00:00Z",
	"updatedAtUtc": "2024-05-18T14:30:00Z",
	"lastLoginAtUtc": "2024-05-18T12:00:00Z"
  },
  {
	"id": "550e8400-e29b-41d4-a716-446655440001",
	"email": "secondadmin@zytonaa.com",
	"displayName": "Second Admin",
	"roleName": "Admin",
	"isActive": true,
	"createdAtUtc": "2024-02-01T10:00:00Z",
	"updatedAtUtc": null,
	"lastLoginAtUtc": "2024-05-17T15:20:00Z"
  }
]
```

**Response DTO:**
```csharp
public sealed record AdminUserManagementDto(
  Guid Id,
  string Email,
  string DisplayName,
  string RoleName,
  bool IsActive,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc,
  DateTime? LastLoginAtUtc
);
```

**Error (401 Unauthorized):**
```json
{
  "message": "User is not authenticated or lacks ManageUsers permission."
}
```

### Notes
- Results are **ordered by active status descending, then by email ascending**
- `lastLoginAtUtc` is null if user never logged in
- All users have `roleName="Admin"` (no role differentiation in current version)

---

## JIRA-ADMIN-USERS-002: Get Admin User by ID

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/users/{id}`  
**Authentication:** Required (ManageUsers Policy)  

### Description
Retrieve a single admin user by ID.

### Request

**Path Parameters:**
- `id` (GUID, required) - Admin user ID

**Headers:**
```
Authorization: Bearer {accessToken}
```

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "admin@zytonaa.com",
  "displayName": "Admin User",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-01-15T10:00:00Z",
  "updatedAtUtc": "2024-05-18T14:30:00Z",
  "lastLoginAtUtc": "2024-05-18T12:00:00Z"
}
```

**Response DTO:** `AdminUserManagementDto`

**Error (404 Not Found):**
```json
{
  "message": "Admin user not found."
}
```

---

## JIRA-ADMIN-USERS-003: Create Admin User

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/users`  
**Authentication:** Required (ManageUsers Policy)  

### Description
Create a new admin user. Email must be in the configured allowed admin emails list.

### Request

**Content-Type:** `application/json`

```json
{
  "email": "newadmin@zytonaa.com",
  "displayName": "New Admin User",
  "isActive": true
}
```

**Request DTO:**
```csharp
public sealed record AdminUserUpsertRequest(
  string Email,
  string DisplayName,
  bool IsActive
);
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "email": "newadmin@zytonaa.com",
  "displayName": "New Admin User",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-05-18T14:30:00Z",
  "updatedAtUtc": null,
  "lastLoginAtUtc": null
}
```

**Response DTO:** `AdminUserManagementDto`

**Error (400 Bad Request):**
```json
{
  "message": "This admin email already exists."
}
```

**Error (403 Forbidden):**
```json
{
  "message": "Email is not in the configured allowed admin emails list."
}
```

### Notes
- Email must be configured in `AllowedAdminEmails` in `appsettings.json`
- Email is normalized (converted to lowercase) before storing
- `displayName` is trimmed and required
- Initial `lastLoginAtUtc` is null
- User must complete OTP login to activate account

---

## JIRA-ADMIN-USERS-004: Update Admin User

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/users/{id}`  
**Authentication:** Required (ManageUsers Policy)  

### Description
Update an existing admin user's information.

### Request

**Path Parameters:**
- `id` (GUID, required) - Admin user ID to update

**Content-Type:** `application/json`

```json
{
  "email": "updatedemail@zytonaa.com",
  "displayName": "Updated Display Name",
  "isActive": true
}
```

**Request DTO:** `AdminUserUpsertRequest`

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "updatedemail@zytonaa.com",
  "displayName": "Updated Display Name",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-01-15T10:00:00Z",
  "updatedAtUtc": "2024-05-18T15:00:00Z",
  "lastLoginAtUtc": "2024-05-18T12:00:00Z"
}
```

**Response DTO:** `AdminUserManagementDto`

**Error (404 Not Found):**
```json
{
  "message": "Admin user not found."
}
```

**Error (400 Bad Request):**
```json
{
  "message": "This admin email already exists."
}
```

### Notes
- Email must still be in allowed admin emails
- Cannot duplicate email addresses
- `updatedAtUtc` is automatically set to current UTC time
- `createdAtUtc` and `lastLoginAtUtc` are not modified

---

## JIRA-ADMIN-USERS-005: Delete Admin User

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/users/{id}`  
**Authentication:** Required (ManageUsers Policy)  

### Description
Delete an admin user. Cannot delete self while logged in, and at least one active admin must remain.

### Request

**Path Parameters:**
- `id` (GUID, required) - Admin user ID to delete

**Headers:**
```
Authorization: Bearer {accessToken}
```

### Response

**Success (204 No Content):**
No response body

**Error (400 Bad Request):**
```json
{
  "message": "You cannot delete your own admin account while logged in."
}
```

**Alternative Error (400 Bad Request):**
```json
{
  "message": "At least one active admin must remain."
}
```

**Error (404 Not Found):**
```json
{
  "message": "Admin user not found."
}
```

### Notes
- Cannot delete current logged-in user
- Must maintain at least one active admin in system
- If trying to delete last active admin, operation fails
- Soft delete not implemented - user is permanently removed
- Consider archiving instead of deletion for audit trail

---

# Admin Content Management

All endpoints in this section require authentication with `ManageContent` policy.

## JIRA-ADMIN-CONTENT-001: Get Categories (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/categories`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve all categories with full admin details including bilingual names, display order, and status.

### Request

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Query Parameters:**
- `page` (integer, optional, default: 1) - Page number
- `pageSize` (integer, optional, default: 50, max: 200) - Items per page
- `search` (string, optional) - Search by Arabic name or English name

**Example URL:**
```
GET /api/admin/categories?page=1&pageSize=20
GET /api/admin/categories?search=الإلكترونيات
```

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "nameAr": "الإلكترونيات",
	  "nameEn": "Electronics",
	  "size": "large",
	  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics.webp",
	  "displayOrder": 1,
	  "isActive": true,
	  "createdAtUtc": "2024-05-01T10:00:00Z",
	  "updatedAtUtc": "2024-05-18T14:30:00Z"
	},
	{
	  "id": "550e8400-e29b-41d4-a716-446655440001",
	  "nameAr": "الملابس",
	  "nameEn": "Clothing",
	  "size": "medium",
	  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/clothing.webp",
	  "displayOrder": 2,
	  "isActive": true,
	  "createdAtUtc": "2024-05-02T10:00:00Z",
	  "updatedAtUtc": null
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 12
}
```

**Response DTO:**
```csharp
public sealed record CategoryAdminDto(
  Guid Id,
  string NameAr,
  string? NameEn,
  string Size,
  string? ImageUrl,
  int DisplayOrder,
  bool IsActive,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc
);
```

### Notes
- Results are **ordered by DisplayOrder ascending**
- Search is case-insensitive
- Shows both Arabic and English names
- `displayOrder` controls ordering in frontend
- `updatedAtUtc` is null if never updated

---

## JIRA-ADMIN-CONTENT-002: Get Category by ID (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/categories/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve a single category with full admin details.

### Request

**Path Parameters:**
- `id` (GUID, required) - Category ID

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nameAr": "الإلكترونيات",
  "nameEn": "Electronics",
  "size": "large",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics.webp",
  "displayOrder": 1,
  "isActive": true,
  "createdAtUtc": "2024-05-01T10:00:00Z",
  "updatedAtUtc": "2024-05-18T14:30:00Z"
}
```

**Response DTO:** `CategoryAdminDto`

**Error (404 Not Found):**
```json
{
  "message": "Category not found."
}
```

---

## JIRA-ADMIN-CONTENT-003: Create Category

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/categories`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Create a new product category with bilingual names and optional image upload.

### Request

**Form Data:**
```
name (optional string): Fallback name if nameAr not provided
nameAr (required string): Arabic category name
nameEn (optional string): English category name
size (optional string, default: "small"): Display size (small/medium/large)
imageUrl (optional string): Image URL if not uploading file
image (optional file): Image file upload
displayOrder (optional integer, default: 0): Display order
isActive (optional boolean, default: true): Active status
```

**Example (cURL):**
```bash
curl -X POST "https://api.zytonaa.com/api/admin/categories" \
  -H "Authorization: Bearer {token}" \
  -F "nameAr=الإلكترونيات" \
  -F "nameEn=Electronics" \
  -F "size=large" \
  -F "displayOrder=1" \
  -F "isActive=true" \
  -F "image=@/path/to/image.webp"
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "nameAr": "الإلكترونيات",
  "nameEn": "Electronics",
  "size": "large",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics_550e8400.webp",
  "displayOrder": 1,
  "isActive": true,
  "createdAtUtc": "2024-05-18T15:00:00Z",
  "updatedAtUtc": null
}
```

**Response DTO:** `CategoryAdminDto`

**Error (400 Bad Request):**
```json
{
  "message": "NameAr is required."
}
```

### Notes
- At least `nameAr` is required
- If `name` provided but `nameAr` not, `name` is used as `nameAr`
- Image upload is optional - can use existing `imageUrl`
- Size values: "small", "medium", "large"
- File upload handled by `IFileStorageService`

---

## JIRA-ADMIN-CONTENT-004: Update Category

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/categories/{id}`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Update an existing category's information and/or image.

### Request

**Path Parameters:**
- `id` (GUID, required) - Category ID

**Form Data:** Same as JIRA-ADMIN-CONTENT-003 (all fields optional)

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nameAr": "الإلكترونيات - محدثة",
  "nameEn": "Electronics Updated",
  "size": "medium",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/electronics_updated.webp",
  "displayOrder": 2,
  "isActive": true,
  "createdAtUtc": "2024-05-01T10:00:00Z",
  "updatedAtUtc": "2024-05-18T15:30:00Z"
}
```

**Response DTO:** `CategoryAdminDto`

**Error (404 Not Found):**
```json
{
  "message": "Category not found."
}
```

### Notes
- `updatedAtUtc` is automatically updated to current time
- All form fields are optional - only provided values are updated
- Image is optional - if not provided, existing image is kept
- If `imageUrl` provided without file, that URL is used

---

## JIRA-ADMIN-CONTENT-005: Delete Category

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/categories/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete a category. WARNING: This will cascade delete all products in this category.

### Request

**Path Parameters:**
- `id` (GUID, required) - Category ID

### Response

**Success (204 No Content):**
No response body

**Error (404 Not Found):**
```json
{
  "message": "Category not found."
}
```

### Notes
- **No soft delete** - record is permanently removed
- Products associated with this category will be orphaned or cascade deleted
- Consider implementing soft delete for data retention
- No confirmation mechanism - use with caution

---

## JIRA-ADMIN-CONTENT-006: Get Products (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/products`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve all products with full admin details including bilingual content and category reference.

### Request

**Query Parameters:**
- `page` (integer, optional, default: 1)
- `pageSize` (integer, optional, default: 50)
- `search` (string, optional) - Search by name or description in Arabic

**Example URL:**
```
GET /api/admin/products?page=1&pageSize=20&search=لاب
```

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "categoryId": "550e8400-e29b-41d4-a716-446655440100",
	  "nameAr": "لاب توب ديل",
	  "nameEn": "Dell Laptop",
	  "descriptionAr": "لاب توب عالي الأداء",
	  "descriptionEn": "High-performance laptop",
	  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop.webp",
	  "displayOrder": 1,
	  "isActive": true,
	  "createdAtUtc": "2024-05-01T10:00:00Z",
	  "updatedAtUtc": "2024-05-18T14:30:00Z"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 45
}
```

**Response DTO:**
```csharp
public sealed record ProductAdminDto(
  Guid Id,
  Guid? CategoryId,
  string NameAr,
  string? NameEn,
  string DescriptionAr,
  string? DescriptionEn,
  string? ImageUrl,
  int DisplayOrder,
  bool IsActive,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc
);
```

### Notes
- Results are **ordered by DisplayOrder ascending**
- Each product can belong to one category
- `categoryId` can be null (unassigned products)
- Search is case-insensitive

---

## JIRA-ADMIN-CONTENT-007: Get Product by ID (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/products/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve a single product with full admin details.

### Request

**Path Parameters:**
- `id` (GUID, required)

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "categoryId": "550e8400-e29b-41d4-a716-446655440100",
  "nameAr": "لاب توب ديل",
  "nameEn": "Dell Laptop",
  "descriptionAr": "لاب توب عالي الأداء",
  "descriptionEn": "High-performance laptop",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop.webp",
  "displayOrder": 1,
  "isActive": true,
  "createdAtUtc": "2024-05-01T10:00:00Z",
  "updatedAtUtc": "2024-05-18T14:30:00Z"
}
```

**Response DTO:** `ProductAdminDto`

---

## JIRA-ADMIN-CONTENT-008: Create Product

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/products`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Create a new product with bilingual details and optional image upload.

### Request

**Form Data:**
```
categoryId (optional GUID): Category ID for product
name (optional string): Fallback name
nameAr (required string): Arabic name
nameEn (optional string): English name
description (optional string): Fallback description
descriptionAr (required string): Arabic description
descriptionEn (optional string): English description
imageUrl (optional string): Image URL
image (optional file): Image file
displayOrder (optional integer, default: 0)
isActive (optional boolean, default: true)
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "categoryId": "550e8400-e29b-41d4-a716-446655440100",
  "nameAr": "ماوس لاسلكي",
  "nameEn": "Wireless Mouse",
  "descriptionAr": "ماوس ارجونوميك",
  "descriptionEn": "Ergonomic mouse",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/mouse.webp",
  "displayOrder": 2,
  "isActive": true,
  "createdAtUtc": "2024-05-18T15:00:00Z",
  "updatedAtUtc": null
}
```

**Response DTO:** `ProductAdminDto`

### Notes
- `nameAr` and `descriptionAr` are required
- `categoryId` can be null for uncategorized products
- Image upload is optional

---

## JIRA-ADMIN-CONTENT-009: Update Product

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/products/{id}`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Update an existing product.

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "categoryId": "550e8400-e29b-41d4-a716-446655440101",
  "nameAr": "لاب توب ديل - محدثة",
  "nameEn": "Dell Laptop Updated",
  "descriptionAr": "لاب توب محدث",
  "descriptionEn": "Updated laptop",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/laptop_updated.webp",
  "displayOrder": 3,
  "isActive": true,
  "createdAtUtc": "2024-05-01T10:00:00Z",
  "updatedAtUtc": "2024-05-18T15:30:00Z"
}
```

**Response DTO:** `ProductAdminDto`

---

## JIRA-ADMIN-CONTENT-010: Delete Product

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/products/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete a product.

### Response

**Success (204 No Content):**
No response body

---

## JIRA-ADMIN-CONTENT-011: Get News Articles (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/news`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve all news articles with full admin details including bilingual content and publish status.

### Request

**Query Parameters:**
- `page` (integer, optional, default: 1)
- `pageSize` (integer, optional, default: 50)
- `search` (string, optional) - Search by title or content

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "titleAr": "أخبار جديدة من الشركة",
	  "titleEn": "Company News Update",
	  "contentAr": "محتوى الخبر بالعربية...",
	  "contentEn": "Article content in English...",
	  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/news1.webp",
	  "author": "Admin User",
	  "publishDateUtc": "2024-05-18T10:00:00Z",
	  "isPublished": true,
	  "createdAtUtc": "2024-05-18T09:00:00Z",
	  "updatedAtUtc": "2024-05-18T10:30:00Z"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 23
}
```

**Response DTO:**
```csharp
public sealed record NewsAdminDto(
  Guid Id,
  string TitleAr,
  string? TitleEn,
  string ContentAr,
  string? ContentEn,
  string? ImageUrl,
  string? Author,
  DateTime PublishDateUtc,
  bool IsPublished,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc
);
```

### Notes
- Results are **ordered by PublishDate descending**
- `isPublished` controls visibility on public API
- `publishDateUtc` can be future date for scheduled publishing

---

## JIRA-ADMIN-CONTENT-012: Get News Article by ID (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/news/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve a single news article with full admin details.

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONTENT-011 (single item)

**Response DTO:** `NewsAdminDto`

---

## JIRA-ADMIN-CONTENT-013: Create News Article

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/news`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Create a new news article with bilingual content and optional image upload.

### Request

**Form Data:**
```
title (optional): Fallback title
titleAr (required): Arabic title
titleEn (optional): English title
content (optional): Fallback content
contentAr (required): Arabic content
contentEn (optional): English content
author (optional): Author name
publishDateUtc (optional, default: now): Publication date
isPublished (optional, default: true): Publish status
imageUrl (optional): Image URL
image (optional file): Image file
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "titleAr": "خبر جديد",
  "titleEn": "New Article",
  "contentAr": "محتوى الخبر...",
  "contentEn": "Article content...",
  "imageUrl": "https://cdn.zytonaa.com/uploads/images/2026/05/news_new.webp",
  "author": "Editor",
  "publishDateUtc": "2024-05-18T15:00:00Z",
  "isPublished": true,
  "createdAtUtc": "2024-05-18T15:00:00Z",
  "updatedAtUtc": null
}
```

**Response DTO:** `NewsAdminDto`

---

## JIRA-ADMIN-CONTENT-014: Update News Article

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/news/{id}`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Update an existing news article.

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONTENT-013

**Response DTO:** `NewsAdminDto`

---

## JIRA-ADMIN-CONTENT-015: Delete News Article

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/news/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete a news article.

### Response

**Success (204 No Content):**
No response body

---

## JIRA-ADMIN-CONTENT-016: Get PDF Files (Admin View)

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/pdfs`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve all PDF files with full admin details.

### Request

**Query Parameters:**
- `page` (integer, optional, default: 1)
- `pageSize` (integer, optional, default: 50)
- `search` (string, optional)

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "nameAr": "دليل المستخدم",
	  "nameEn": "User Guide",
	  "fileUrl": "https://cdn.zytonaa.com/uploads/pdfs/2026/05/guide.pdf",
	  "originalFileName": "guide.pdf",
	  "mimeType": "application/pdf",
	  "sizeBytes": 1024576,
	  "displayOrder": 1,
	  "isActive": true,
	  "uploadedAtUtc": "2024-05-15T10:00:00Z"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 8
}
```

**Response DTO:**
```csharp
public sealed record PdfAdminDto(
  Guid Id,
  string NameAr,
  string? NameEn,
  string FileUrl,
  string OriginalFileName,
  string MimeType,
  long SizeBytes,
  int DisplayOrder,
  bool IsActive,
  DateTime UploadedAtUtc
);
```

---

## JIRA-ADMIN-CONTENT-017: Get PDF File by ID (Admin View)

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/pdfs/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve a single PDF file with full admin details.

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONTENT-016 (single item)

**Response DTO:** `PdfAdminDto`

---

## JIRA-ADMIN-CONTENT-018: Create PDF File

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/pdfs`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Upload and create a new PDF file entry.

### Request

**Form Data:**
```
name (optional): Fallback name
nameAr (required): Arabic name
nameEn (optional): English name
file (required): PDF file upload
displayOrder (optional, default: 0)
isActive (optional, default: true)
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "nameAr": "شروط الخدمة",
  "nameEn": "Terms of Service",
  "fileUrl": "https://cdn.zytonaa.com/uploads/pdfs/2026/05/terms_550e8400.pdf",
  "originalFileName": "terms.pdf",
  "mimeType": "application/pdf",
  "sizeBytes": 2048576,
  "displayOrder": 2,
  "isActive": true,
  "uploadedAtUtc": "2024-05-18T15:00:00Z"
}
```

**Response DTO:** `PdfAdminDto`

**Error (400 Bad Request):**
```json
{
  "message": "File is required."
}
```

### Notes
- File upload is required
- File is moved to cloud storage (AWS S3 or similar)
- Original file name is preserved for reference

---

## JIRA-ADMIN-CONTENT-019: Update PDF File

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/pdfs/{id}`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Update PDF file metadata and optionally upload new file.

### Request

**Form Data:**
```
name (optional)
nameAr (optional)
nameEn (optional)
file (optional): New PDF file to replace existing
displayOrder (optional)
isActive (optional)
```

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONTENT-018

**Response DTO:** `PdfAdminDto`

### Notes
- All form fields are optional
- If new file provided, old file is replaced
- If no file provided, metadata only is updated

---

## JIRA-ADMIN-CONTENT-020: Delete PDF File

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/pdfs/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete a PDF file.

### Response

**Success (204 No Content):**
No response body

---

# Admin Configuration & Management

## JIRA-ADMIN-CONFIG-001: Get Main Company Information (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/main-info`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve complete main company information including all contact details and social media links.

### Request

**Headers:**
```
Authorization: Bearer {accessToken}
```

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "companyNameAr": "زيتونة للتجارة والتوزيع",
  "companyNameEn": "Zytonaa Trading & Distribution",
  "whoWeAreAr": "نحن شركة متخصصة في البيع والتوزيع",
  "whoWeAreEn": "We are a company specialized in trading and distribution",
  "purposeAr": "توفير أفضل الخدمات التجارية بأسعار منافسة",
  "purposeEn": "Providing best trading services at competitive prices",
  "logoUrl": "https://cdn.zytonaa.com/uploads/images/logo.webp",
  "email": "info@zytonaa.com",
  "whatsAppPhone": "+966501234567",
  "facebookUrl": "https://facebook.com/zytonaa",
  "linkedInUrl": "https://linkedin.com/company/zytonaa",
  "mapUrl": "https://maps.google.com/?q=zytonaa",
  "addresses": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440100",
	  "line1Ar": "شارع النيل، المنطقة التجارية",
	  "line1En": "Nile Street, Commercial Zone",
	  "line2Ar": "بناء رقم 5",
	  "line2En": "Building No. 5",
	  "cityAr": "الرياض",
	  "cityEn": "Riyadh",
	  "stateAr": "منطقة الرياض",
	  "stateEn": "Riyadh Region",
	  "isPrimary": true,
	  "displayOrder": 1
	}
  ],
  "phones": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440200",
	  "number": "+966112345678",
	  "labelAr": "الخط الرئيسي",
	  "labelEn": "Main Line",
	  "isPrimary": true,
	  "displayOrder": 1
	}
  ]
}
```

**Response DTO:**
```csharp
public sealed record MainInfoAdminDto(
  Guid Id,
  string CompanyNameAr,
  string? CompanyNameEn,
  string? WhoWeAreAr,
  string? WhoWeAreEn,
  string? PurposeAr,
  string? PurposeEn,
  string? LogoUrl,
  string? Email,
  string? WhatsAppPhone,
  string? FacebookUrl,
  string? LinkedInUrl,
  string? MapUrl,
  IReadOnlyList<MainInfoAddressDto> Addresses,
  IReadOnlyList<MainInfoPhoneDto> Phones
);

public sealed record MainInfoAddressDto(
  Guid? Id,
  string Line1Ar,
  string? Line1En,
  string? Line2Ar,
  string? Line2En,
  string? CityAr,
  string? CityEn,
  string? StateAr,
  string? StateEn,
  bool IsPrimary,
  int DisplayOrder
);

public sealed record MainInfoPhoneDto(
  Guid? Id,
  string Number,
  string? LabelAr,
  string? LabelEn,
  bool IsPrimary,
  int DisplayOrder
);
```

**Error (404 Not Found):**
```json
{
  "message": "Main information not found."
}
```

---

## JIRA-ADMIN-CONFIG-002: Update Main Company Information

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/main-info`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Update company information including bilingual text, logo, addresses, and phone numbers.

### Request

**Form Data:**
```
companyNameAr (optional): Arabic company name
companyNameEn (optional): English company name
whoWeAreAr (optional): Arabic "Who We Are" text
whoWeAreEn (optional): English "Who We Are" text
purposeAr (optional): Arabic purpose text
purposeEn (optional): English purpose text
email (optional): Contact email
whatsAppPhone (optional): WhatsApp phone number
facebookUrl (optional): Facebook profile URL
linkedInUrl (optional): LinkedIn company URL
mapUrl (optional): Google Maps embed URL
logoUrl (optional): Logo image URL
logo (optional file): Logo image file upload
addressesJson (required if updating addresses): JSON array of addresses
phonesJson (required if updating phones): JSON array of phones
```

**Example addressesJson:**
```json
[
  {
	"line1Ar": "شارع النيل",
	"line1En": "Nile Street",
	"line2Ar": "بناء 5",
	"line2En": "Building 5",
	"cityAr": "الرياض",
	"cityEn": "Riyadh",
	"stateAr": "منطقة الرياض",
	"stateEn": "Riyadh Region",
	"isPrimary": true,
	"displayOrder": 1
  }
]
```

**Example phonesJson:**
```json
[
  {
	"number": "+966112345678",
	"labelAr": "الخط الرئيسي",
	"labelEn": "Main Line",
	"isPrimary": true,
	"displayOrder": 1
  }
]
```

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONFIG-001

**Response DTO:** `MainInfoAdminDto`

**Error (400 Bad Request):**
```json
{
  "message": "CompanyNameAr is required."
}
```

### Notes
- CompanyNameAr is required
- addressesJson and phonesJson must be valid JSON arrays
- Primary address/phone marked with `isPrimary=true`
- All addresses/phones without Line1Ar or Number are filtered out
- Addresses and phones are auto-sorted by displayOrder on public API

---

## JIRA-ADMIN-CONFIG-003: Get Live Edits (Admin View)

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/live-edits`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve live-editable content for pages. Can filter by route.

### Request

**Query Parameters:**
- `route` (string, optional) - Filter by page route

### Response

**Success (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"route": "/",
	"selector": ".hero-title",
	"type": "text",
	"label": "Hero Title",
	"value": "مرحبا بك في زيتونة",
	"language": "ar",
	"isActive": true,
	"createdAtUtc": "2024-05-01T10:00:00Z",
	"updatedAtUtc": "2024-05-18T14:30:00Z"
  }
]
```

**Response DTO:**
```csharp
public sealed record LiveEditDto(
  Guid Id,
  string Route,
  string Selector,
  string Type,
  string Label,
  string Value,
  string Language,
  bool IsActive,
  DateTime CreatedAtUtc,
  DateTime? UpdatedAtUtc
);
```

### Notes
- Results **ordered by Route, then Selector**
- `route` must be one of: "/", "/about", "/products", "/news", "/contact"
- `type` can be: "text" or "image"
- `language` can be: "ar", "en", or "all"

---

## JIRA-ADMIN-CONFIG-004: Get Live Edit by ID

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/live-edits/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Retrieve a single live edit entry.

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONFIG-003 (single item)

**Response DTO:** `LiveEditDto`

---

## JIRA-ADMIN-CONFIG-005: Create Live Edit

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/live-edits`  
**Authentication:** Required (ManageContent Policy)  

### Description
Create a new live-editable content entry for a page.

### Request

**Content-Type:** `application/json`

```json
{
  "route": "/",
  "selector": ".hero-subtitle",
  "type": "text",
  "label": "Hero Subtitle",
  "value": "نحن نقدم أفضل الخدمات",
  "language": "ar",
  "isActive": true
}
```

**Request DTO:**
```csharp
public sealed record LiveEditRequest(
  string Route,
  string Selector,
  string Type,
  string Label,
  string Value,
  string? Language,
  bool? IsActive
);
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "route": "/",
  "selector": ".hero-subtitle",
  "type": "text",
  "label": "Hero Subtitle",
  "value": "نحن نقدم أفضل الخدمات",
  "language": "ar",
  "isActive": true,
  "createdAtUtc": "2024-05-18T15:00:00Z",
  "updatedAtUtc": null
}
```

**Response DTO:** `LiveEditDto`

**Error (400 Bad Request):**
```json
{
  "message": "Route is not allowed."
}
```

**Alternative Error:**
```json
{
  "message": "Type must be text or image."
}
```

### Notes
- Allowed routes: "/", "/about", "/products", "/news", "/contact"
- Selector must be valid CSS selector
- Selector max length: 1500 characters
- Default language: "ar"
- Default isActive: true

---

## JIRA-ADMIN-CONFIG-006: Update Live Edit

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/live-edits/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Update an existing live edit entry.

### Request

**Content-Type:** `application/json`

```json
{
  "route": "/",
  "selector": ".hero-subtitle",
  "type": "text",
  "label": "Updated Subtitle",
  "value": "محتوى محدث",
  "language": "ar",
  "isActive": true
}
```

**Request DTO:** `LiveEditRequest`

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "route": "/",
  "selector": ".hero-subtitle",
  "type": "text",
  "label": "Updated Subtitle",
  "value": "محتوى محدث",
  "language": "ar",
  "isActive": true,
  "createdAtUtc": "2024-05-01T10:00:00Z",
  "updatedAtUtc": "2024-05-18T15:30:00Z"
}
```

**Response DTO:** `LiveEditDto`

---

## JIRA-ADMIN-CONFIG-007: Delete Live Edit

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/live-edits/{id}`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete a live edit entry.

### Response

**Success (204 No Content):**
No response body

---

## JIRA-ADMIN-CONFIG-008: Delete Live Edits by Route

**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/live-edits/by-route`  
**Authentication:** Required (ManageContent Policy)  

### Description
Delete all live edits for a specific page route.

### Request

**Query Parameters:**
- `route` (string, required) - Page route to delete edits for

### Response

**Success (204 No Content):**
No response body

**Error (400 Bad Request):**
```json
{
  "message": "route is required."
}
```

### Notes
- This operation deletes ALL edits for the specified route
- Use with caution

---

## JIRA-ADMIN-CONFIG-009: Get Site Translations (Admin View)

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/translations`  
**Authentication:** Required (ManageTranslations Policy)  

### Description
Retrieve all site translations (i18n) with pagination and optional section filtering.

### Request

**Query Parameters:**
- `page` (integer, optional, default: 1)
- `pageSize` (integer, optional, default: 100)
- `section` (string, optional) - Filter by section

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "key": "welcome",
	  "section": "header",
	  "ar": "مرحبا",
	  "en": "Welcome",
	  "updatedAtUtc": "2024-05-18T14:30:00Z"
	}
  ],
  "page": 1,
  "pageSize": 100,
  "totalCount": 127
}
```

**Response DTO:**
```csharp
public sealed record TranslationDto(
  Guid Id,
  string Key,
  string Section,
  string Ar,
  string? En,
  DateTime? UpdatedAtUtc
);
```

### Notes
- Results **ordered by section, then key**
- `key` is unique within a section
- `En` is optional

---

## JIRA-ADMIN-CONFIG-010: Get Translation by ID

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/translations/{id}`  
**Authentication:** Required (ManageTranslations Policy)  

### Description
Retrieve a single translation entry.

### Response

**Success (200 OK):**
Response format same as JIRA-ADMIN-CONFIG-009 (single item)

**Response DTO:** `TranslationDto`

---

## JIRA-ADMIN-CONFIG-011: Create Translation

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/translations`  
**Authentication:** Required (ManageTranslations Policy)  

### Description
Create a new site translation entry.

### Request

**Content-Type:** `application/json`

```json
{
  "key": "save",
  "section": "buttons",
  "ar": "حفظ",
  "en": "Save"
}
```

**Request DTO:**
```csharp
public sealed record TranslationRequest(
  string Key,
  string Section,
  string Ar,
  string? En
);
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "key": "save",
  "section": "buttons",
  "ar": "حفظ",
  "en": "Save",
  "updatedAtUtc": "2024-05-18T15:00:00Z"
}
```

**Response DTO:** `TranslationDto`

### Notes
- `key` and `section` are required
- `ar` is required, `en` is optional
- Duplicate (section+key) is allowed, last one wins

---

## JIRA-ADMIN-CONFIG-012: Update Translation

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `PUT /api/admin/translations/{id}`  
**Authentication:** Required (ManageTranslations Policy)  

### Description
Update an existing translation entry.

### Request

**Content-Type:** `application/json`

```json
{
  "key": "cancel",
  "section": "buttons",
  "ar": "إلغاء",
  "en": "Cancel"
}
```

**Request DTO:** `TranslationRequest`

### Response

**Success (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "key": "cancel",
  "section": "buttons",
  "ar": "إلغاء",
  "en": "Cancel",
  "updatedAtUtc": "2024-05-18T15:30:00Z"
}
```

**Response DTO:** `TranslationDto`

---

## JIRA-ADMIN-CONFIG-013: Delete Translation

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `DELETE /api/admin/translations/{id}`  
**Authentication:** Required (ManageTranslations Policy)  

### Description
Delete a translation entry.

### Response

**Success (204 No Content):**
No response body

---

## JIRA-ADMIN-CONFIG-014: Media Upload

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `POST /api/admin/media`  
**Authentication:** Required (ManageContent Policy)  
**Content-Type:** `multipart/form-data`  

### Description
Upload media files (images, documents) to cloud storage.

### Request

**Form Data:**
```
file (required): File to upload
kind (optional, default: "Image"): File kind (Image, Pdf, etc.)
```

### Response

**Success (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "url": "https://cdn.zytonaa.com/uploads/images/2026/05/image_550e8400.webp",
  "originalFileName": "photo.jpg",
  "mimeType": "image/jpeg",
  "sizeBytes": 512000,
  "kind": "Image"
}
```

**Response DTO:**
```csharp
public sealed record MediaFileDto(
  Guid Id,
  string Url,
  string OriginalFileName,
  string MimeType,
  long SizeBytes,
  string Kind
);
```

**Error (400 Bad Request):**
```json
{
  "message": "File is required."
}
```

### Notes
- File is uploaded to cloud storage (S3 or similar)
- Returns public CDN URL
- Original file name preserved for reference
- File size limits apply per configuration

---

# Admin Dashboard

## JIRA-ADMIN-DASHBOARD-001: Get Dashboard Overview

**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Production  
**API Route:** `GET /api/dashboard/overview` or `GET /api/admin/dashboard/overview`  
**Authentication:** Required (DashboardRead Policy)  

### Description
Retrieve dashboard overview statistics including counts of all major entities and new contact messages.

### Request

**Headers:**
```
Authorization: Bearer {accessToken}
```

### Response

**Success (200 OK):**
```json
{
  "categoriesCount": 12,
  "productsCount": 145,
  "newsCount": 23,
  "pdfsCount": 8,
  "contactMessagesCount": 87,
  "newContactMessagesCount": 5,
  "liveEditsCount": 34,
  "translationsCount": 127,
  "generatedAtUtc": "2024-05-18T15:00:00Z"
}
```

**Response DTO:**
```csharp
public sealed record DashboardOverviewDto(
  int CategoriesCount,
  int ProductsCount,
  int NewsCount,
  int PdfsCount,
  int ContactMessagesCount,
  int NewContactMessagesCount,
  int LiveEditsCount,
  int TranslationsCount,
  DateTime GeneratedAtUtc
);
```

### Notes
- All counts are real-time queries to database
- `newContactMessagesCount` includes only messages with status="New"
- `generatedAtUtc` is the time when counts were generated
- No caching - fresh data on each request
- Used for admin dashboard quick stats display

---

# Admin Audit Logs

## JIRA-ADMIN-AUDIT-001: Get Audit Logs

**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Production  
**API Route:** `GET /api/admin/audit-logs`  
**Authentication:** Required (ReadAudit Policy)  

### Description
Retrieve paginated audit logs with optional filtering by action, entity type, or admin user.

### Request

**Query Parameters:**
- `page` (integer, optional, default: 1)
- `pageSize` (integer, optional, default: 50)
- `action` (string, optional) - Filter by action (e.g., "Create", "Update", "Delete")
- `entityName` (string, optional) - Filter by entity type (e.g., "Category", "Product", "News")
- `adminUserId` (GUID, optional) - Filter by admin user who performed action

**Example URL:**
```
GET /api/admin/audit-logs?page=1&pageSize=20&entityName=Category
GET /api/admin/audit-logs?action=Delete&adminUserId=550e8400-e29b-41d4-a716-446655440000
```

### Response

**Success (200 OK):**
```json
{
  "items": [
	{
	  "id": "550e8400-e29b-41d4-a716-446655440000",
	  "adminUserId": "550e8400-e29b-41d4-a716-446655440100",
	  "action": "Update",
	  "entityName": "Category",
	  "entityId": "550e8400-e29b-41d4-a716-446655440200",
	  "detailsJson": "{\"changes\":{\"DisplayOrder\":\"1 -> 2\"}}",
	  "createdAtUtc": "2024-05-18T15:00:00Z",
	  "ipAddress": "192.168.1.100"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 2847
}
```

**Response DTO:**
```csharp
public sealed record AuditLogDto(
  Guid Id,
  Guid? AdminUserId,
  string Action,
  string? EntityName,
  string? EntityId,
  string? DetailsJson,
  DateTime CreatedAtUtc,
  string? IpAddress
);
```

### Notes
- Results are **ordered by CreatedAtUtc descending** (newest first)
- `detailsJson` contains serialized change details (format varies by action)
- `ipAddress` is the IP address of the admin who performed action
- Includes all CRUD operations
- Useful for compliance and debugging

---

# Response Formats

## Standard Response Format

For all endpoints, responses follow a consistent JSON structure.

### Success Response

**HTTP Status:** 200 OK (or 201 Created, 204 No Content as appropriate)

```json
{
  "data": {
	// Response data
  }
}
```

Or directly as data object for GET requests (no wrapper).

### Error Response

**HTTP Status:** 400, 401, 403, 404, 500, etc.

```json
{
  "success": false,
  "message": "Error description",
  "errors": {
	"fieldName": ["Error message"]
  }
}
```

### Paginated Response Format

```json
{
  "items": [
	// Array of items
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 127
}
```

---

# Error Handling

## Common HTTP Status Codes

| Status | Meaning | Example |
|--------|---------|---------|
| 200 | OK | Successful GET request |
| 201 | Created | Successful resource creation |
| 204 | No Content | Successful deletion or logout |
| 400 | Bad Request | Missing required field, invalid data |
| 401 | Unauthorized | Missing or invalid authentication token |
| 403 | Forbidden | User lacks required permissions |
| 404 | Not Found | Resource doesn't exist |
| 500 | Internal Server Error | Server error (should be rare) |

## Error Response Format

```json
{
  "message": "Descriptive error message",
  "errors": {
	"field1": ["Error 1", "Error 2"],
	"field2": ["Error 3"]
  }
}
```

---

# Authorization Policies

The API uses policy-based authorization. Users must have appropriate policies/permissions.

## Available Policies

| Policy | Description | Endpoints |
|--------|-------------|-----------|
| `AdminOnly` | Basic admin authentication required | `/api/auth/me` |
| `ManageContent` | Manage categories, products, news, PDFs, live-edits | `/api/admin/categories/*`, `/api/admin/products/*`, `/api/admin/news/*`, `/api/admin/pdfs/*`, `/api/admin/live-edits/*`, `/api/admin/media/*`, `/api/admin/main-info/*` |
| `ManageUsers` | Manage admin users | `/api/admin/users/*` |
| `ManageTranslations` | Manage site translations | `/api/admin/translations/*` |
| `ManageMessages` | Manage contact messages | `/api/admin/contact-messages/*` |
| `DashboardRead` | View dashboard | `/api/dashboard/*` |
| `ReadAudit` | Read audit logs | `/api/admin/audit-logs/*` |

## Public Endpoints (No Authentication)

- All endpoints under `/api/categories`, `/api/products`, `/api/news`, `/api/pdfs`
- `/api/main-info`
- `/api/live-edits` (public)
- `/api/translations` (public)
- `/api/contact-messages` (POST only)
- `/api/auth/*` (login/logout)

---

## Document End

This document was generated from the Zytonaa Backend API codebase and includes all endpoints, DTOs, request/response formats, and authentication requirements needed for frontend integration.

**For questions or clarifications about any endpoint, please contact the backend team.**
