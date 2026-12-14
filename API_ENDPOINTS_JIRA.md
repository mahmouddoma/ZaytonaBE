# Historical Zytonaa Backend API Planning

> Historical planning input. OTP/authentication and readiness statements below are obsolete. Current implementation uses username/password, restricted initial password setup and HttpOnly refresh cookies. See [API_ENDPOINTS_DOCUMENTATION.md](API_ENDPOINTS_DOCUMENTATION.md) and STEP6_READINESS_REPORT.md.

**Project:** Zytonaa Backend API  
**Version:** 1.0  
**Target Framework:** .NET 10  
**Generated:** 2024  

---

## Table of Contents
1. [Authentication Endpoints](#authentication-endpoints)
2. [Public Content Endpoints](#public-content-endpoints)
3. [Admin Users Management](#admin-users-management)
4. [Admin Content Management](#admin-content-management)
5. [Admin Management & Configuration](#admin-management--configuration)
6. [Admin Dashboard](#admin-dashboard)
7. [Admin Audit Logs](#admin-audit-logs)

---

## Authentication Endpoints

### JIRA-AUTH-001: Request OTP
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/auth/request-otp`  

**Description:**  
Request a one-time password (OTP) for admin login. User must be in the allowed admin emails list.

**Request Body:**
```json
{
  "email": "string"
}
```

**Response (200 OK):**
```json
{
  "sent": true,
  "expiresInSeconds": 300
}
```

**Response (400 Bad Request):**
- Email is required
- Email not in allowed admin list

**Response (500 Internal Server Error):**
- SMTP not configured or credentials missing

**Notes:**
- OTP expires in 5 minutes
- IP address and User-Agent are logged
- Email is normalized before processing
- Disabled emails cannot request OTP

---

### JIRA-AUTH-002: Verify OTP
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/auth/verify-otp`  

**Description:**  
Verify the OTP code and receive JWT access token and refresh token.

**Request Body:**
```json
{
  "email": "string",
  "code": "string"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "<access-token>",
  "refreshToken": "base64_encoded_token",
  "expiresInSeconds": 3600,
  "user": {
	"id": "guid",
	"email": "string",
	"displayName": "string",
	"roleName": "Admin",
	"permissions": ["string"]
  }
}
```

**Response (401 Unauthorized):**
- Invalid OTP code
- OTP expired
- Email not allowed

**Notes:**
- OTP must match exactly
- Access token valid for 60 minutes (configurable)
- Refresh token is hashed and stored in database
- Login timestamp is updated

---

### JIRA-AUTH-003: Refresh Token
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/auth/refresh-token`  

**Description:**  
Use a valid refresh token to get a new access token.

**Request Body:**
```json
{
  "refreshToken": "string"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "<access-token>",
  "refreshToken": "base64_encoded_token",
  "expiresInSeconds": 3600,
  "user": {
	"id": "guid",
	"email": "string",
	"displayName": "string",
	"roleName": "Admin",
	"permissions": ["string"]
  }
}
```

**Response (401 Unauthorized):**
- Invalid refresh token
- Refresh token expired

**Notes:**
- IP address is tracked for security
- New refresh token is issued
- Access token valid for 60 minutes

---

### JIRA-AUTH-004: Get Current User (Me)
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `GET /api/auth/me`  
**Authorization:** Requires `AdminOnly` Policy  

**Description:**  
Get information about the currently authenticated admin user.

**Response (200 OK):**
```json
{
  "id": "guid",
  "email": "string",
  "displayName": "string",
  "roleName": "Admin",
  "permissions": ["string"]
}
```

**Response (401 Unauthorized):**
- User not authenticated
- User ID not valid GUID

**Response (404 Not Found):**
- User ID doesn't exist in database

**Notes:**
- Returns all admin permissions
- Uses JWT claim ClaimTypes.NameIdentifier

---

### JIRA-AUTH-005: Logout
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `POST /api/auth/logout`  

**Description:**  
Invalidate the refresh token and logout the user.

**Request Body:**
```json
{
  "refreshToken": "string"
}
```

**Response (204 No Content):**
- Logout successful

**Notes:**
- Refresh token is marked as revoked in database
- User must request new OTP to login again

---

### JIRA-AUTH-006: Legacy Password Login (Deprecated)
**Type:** Feature / Endpoint  
**Priority:** Low  
**Status:** Deprecated  
**API Route:** `POST /api/Auth/Login`  

**Description:**  
Legacy endpoint for password-based login. Currently disabled.

**Response (400 Bad Request):**
```json
{
  "message": "Password login is disabled. Use /api/auth/request-otp and /api/auth/verify-otp."
}
```

**Notes:**
- This endpoint is intentionally disabled
- All admin login must use OTP flow
- Marked with `ApiExplorerSettings(IgnoreApi = true)`

---

## Public Content Endpoints

### JIRA-CONTENT-001: Get Categories
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/categories`  

**Description:**  
Retrieve list of product categories. Supports pagination and language selection.

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)
- `activeOnly` (boolean, default: true) - Only active categories
- `paged` (boolean, default: false) - Enable pagination
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 50)

**Response (200 OK - Unpaged):**
```json
[
  {
	"id": "guid",
	"name": "string",
	"img": "string|null",
	"imageUrl": "string|null",
	"size": "small|medium|large"
  }
]
```

**Response (200 OK - Paged):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "name": "string",
	  "img": "string|null",
	  "imageUrl": "string|null",
	  "size": "small|medium|large"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by DisplayOrder then NameAr
- Supports bilingual content (Ar/En)
- No authentication required
- Caching recommended

---

### JIRA-CONTENT-002: Get Category by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/categories/{id:guid}`  

**Description:**  
Retrieve a single category by ID.

**Path Parameters:**
- `id` (guid, required) - Category ID

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
{
  "id": "guid",
  "name": "string",
  "img": "string|null",
  "imageUrl": "string|null",
  "size": "small|medium|large"
}
```

**Response (404 Not Found):**
- Category not found

**Notes:**
- Returns public DTO
- No authentication required

---

### JIRA-CONTENT-003: Get Products
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/products`  

**Description:**  
Retrieve list of products. Supports pagination and language selection.

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)
- `activeOnly` (boolean, default: true) - Only active products
- `paged` (boolean, default: false) - Enable pagination
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 50)

**Response (200 OK - Unpaged):**
```json
[
  {
	"id": "guid",
	"name": "string",
	"desc": "string",
	"img": "string|null"
  }
]
```

**Response (200 OK - Paged):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "name": "string",
	  "desc": "string",
	  "img": "string|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by DisplayOrder then NameAr
- Returns bilingual content
- No authentication required
- Includes product description

---

### JIRA-CONTENT-004: Get Product by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/products/{id:guid}`  

**Description:**  
Retrieve a single product by ID.

**Path Parameters:**
- `id` (guid, required) - Product ID

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
{
  "id": "guid",
  "name": "string",
  "desc": "string",
  "img": "string|null"
}
```

**Response (404 Not Found):**
- Product not found

---

### JIRA-CONTENT-005: Get News Articles
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/news`  

**Description:**  
Retrieve list of published news articles. Supports pagination and language selection.

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)
- `publishedOnly` (boolean, default: true) - Only published articles
- `paged` (boolean, default: false) - Enable pagination
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 50)

**Response (200 OK - Unpaged):**
```json
[
  {
	"id": "guid",
	"title": "string",
	"content": "string",
	"image": "string|null",
	"publishDate": "2024-01-01T00:00:00Z",
	"author": "string|null"
  }
]
```

**Response (200 OK - Paged):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "title": "string",
	  "content": "string",
	  "image": "string|null",
	  "publishDate": "2024-01-01T00:00:00Z",
	  "author": "string|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by PublishDateUtc descending (newest first)
- Supports bilingual content
- No authentication required
- Author field is optional

---

### JIRA-CONTENT-006: Get News Article by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/news/{id:guid}`  

**Description:**  
Retrieve a single news article by ID.

**Path Parameters:**
- `id` (guid, required) - Article ID

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
{
  "id": "guid",
  "title": "string",
  "content": "string",
  "image": "string|null",
  "publishDate": "2024-01-01T00:00:00Z",
  "author": "string|null"
}
```

**Response (404 Not Found):**
- Article not found

---

### JIRA-CONTENT-007: Get PDF Files
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/pdfs`  

**Description:**  
Retrieve list of PDF documents. Supports pagination and language selection.

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)
- `activeOnly` (boolean, default: true) - Only active PDFs
- `paged` (boolean, default: false) - Enable pagination
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 50)

**Response (200 OK - Unpaged):**
```json
[
  {
	"id": "guid",
	"name": "string",
	"path": "string",
	"uploadDate": "2024-01-01T00:00:00Z"
  }
]
```

**Response (200 OK - Paged):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "name": "string",
	  "path": "string",
	  "uploadDate": "2024-01-01T00:00:00Z"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by DisplayOrder then NameAr
- Returns bilingual content
- No authentication required

---

### JIRA-CONTENT-008: Get PDF File by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/pdfs/{id:guid}`  

**Description:**  
Retrieve a single PDF file by ID.

**Path Parameters:**
- `id` (guid, required) - PDF ID

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
{
  "id": "guid",
  "name": "string",
  "path": "string",
  "uploadDate": "2024-01-01T00:00:00Z"
}
```

**Response (404 Not Found):**
- PDF not found

---

### JIRA-CONTENT-009: Get Main Info
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/main-info`  

**Description:**  
Retrieve company main information including addresses, phone numbers, and social links.

**Query Parameters:**
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
{
  "id": "guid",
  "companyName": "string",
  "whoWeAre": "string|null",
  "purpose": "string|null",
  "logoUrl": "string|null",
  "email": "string|null",
  "whatsAppPhone": "string|null",
  "facebookUrl": "string|null",
  "linkedInUrl": "string|null",
  "mapUrl": "string|null",
  "addresses": [
	{
	  "line1": "string",
	  "line2": "string",
	  "city": "string",
	  "state": "string",
	  "isPrimary": true,
	  "displayOrder": 0
	}
  ],
  "phones": [
	{
	  "number": "string",
	  "label": "string",
	  "isPrimary": true,
	  "displayOrder": 0
	}
  ]
}
```

**Response (404 Not Found):**
- Main info not configured

**Notes:**
- Single record endpoint
- Addresses sorted by DisplayOrder
- Phones sorted by DisplayOrder
- Bilingual content support

---

### JIRA-CONTENT-010: Get Live Edits
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `GET /api/live-edits`  

**Description:**  
Retrieve live-editable content for a specific page route.

**Query Parameters:**
- `route` (string, required) - Page route (e.g., "/", "/about", "/products", "/news", "/contact")
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
[
  {
	"id": "guid",
	"route": "string",
	"selector": "string (CSS selector)",
	"type": "text|image",
	"label": "string",
	"value": "string",
	"language": "ar|en|all",
	"isActive": true,
	"createdAtUtc": "2024-01-01T00:00:00Z",
	"updatedAtUtc": "2024-01-01T00:00:00Z|null"
  }
]
```

**Response (400 Bad Request):**
- Route parameter is missing

**Notes:**
- Ordered by Selector
- Supports dynamic text/image replacement
- No authentication required
- Language filtering included

---

### JIRA-CONTENT-011: Get Site Translations
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/translations`  

**Description:**  
Retrieve site-wide translations for UI strings.

**Query Parameters:**
- `section` (string, optional) - Filter by section (e.g., "header", "footer", "buttons")
- `lang` (string, default: "ar") - Language code (ar/en)

**Response (200 OK):**
```json
[
  {
	"key": "string",
	"section": "string",
	"value": "string"
  }
]
```

**Notes:**
- Ordered by Section then Key
- Cached for performance
- No authentication required
- Key-value pairs for common UI strings

---

### JIRA-CONTENT-012: Create Contact Message
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/contact-messages`  

**Description:**  
Submit a contact form message from the website.

**Request Body:**
```json
{
  "name": "string (required)",
  "email": "string|null",
  "phone": "string|null",
  "subject": "string|null",
  "message": "string (required)"
}
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "name": "string",
  "email": "string|null",
  "phone": "string|null",
  "subject": "string|null",
  "message": "string",
  "source": "web|api",
  "status": "New|Read|Replied|Archived",
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "readAtUtc": "2024-01-01T00:00:00Z|null"
}
```

**Response (400 Bad Request):**
- Name or Message is empty/whitespace

**Notes:**
- No authentication required
- Message text is cleaned (HTML tags removed)
- Default status is "New"
- Email and Phone are optional

---

## Admin Users Management

### JIRA-ADMIN-USERS-001: List All Admin Users
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/users`  
**Authorization:** Requires `ManageUsers` Policy  

**Description:**  
Retrieve list of all admin users in the system.

**Response (200 OK):**
```json
[
  {
	"id": "guid",
	"email": "string",
	"displayName": "string",
	"roleName": "Admin",
	"isActive": true,
	"createdAtUtc": "2024-01-01T00:00:00Z",
	"updatedAtUtc": "2024-01-01T00:00:00Z|null",
	"lastLoginAtUtc": "2024-01-01T00:00:00Z|null"
  }
]
```

**Notes:**
- Ordered by IsActive (descending) then Email (ascending)
- Shows login history
- Shows creation and update timestamps
- JWT Authorization required

---

### JIRA-ADMIN-USERS-002: Get Admin User by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/users/{id:guid}`  
**Authorization:** Requires `ManageUsers` Policy  

**Description:**  
Retrieve a single admin user by ID.

**Path Parameters:**
- `id` (guid, required) - User ID

**Response (200 OK):**
```json
{
  "id": "guid",
  "email": "string",
  "displayName": "string",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z|null",
  "lastLoginAtUtc": "2024-01-01T00:00:00Z|null"
}
```

**Response (404 Not Found):**
- User not found

---

### JIRA-ADMIN-USERS-003: Create Admin User
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/users`  
**Authorization:** Requires `ManageUsers` Policy  

**Description:**  
Create a new admin user. Email must be in configured allowed list.

**Request Body:**
```json
{
  "email": "string (required)",
  "displayName": "string (required)",
  "isActive": true
}
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "email": "string",
  "displayName": "string",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z|null",
  "lastLoginAtUtc": null
}
```

**Response (400 Bad Request):**
- Email already exists
- Email not in allowed admin emails
- DisplayName is empty
- Email is empty

**Notes:**
- Email is normalized (lowercased)
- Only configured emails can be admins
- Role is always "Admin"
- No password is set (uses OTP login)

---

### JIRA-ADMIN-USERS-004: Update Admin User
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/users/{id:guid}`  
**Authorization:** Requires `ManageUsers` Policy  

**Description:**  
Update an existing admin user's information.

**Path Parameters:**
- `id` (guid, required) - User ID

**Request Body:**
```json
{
  "email": "string (required)",
  "displayName": "string (required)",
  "isActive": true
}
```

**Response (200 OK):**
```json
{
  "id": "guid",
  "email": "string",
  "displayName": "string",
  "roleName": "Admin",
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z",
  "lastLoginAtUtc": "2024-01-01T00:00:00Z|null"
}
```

**Response (400 Bad Request):**
- Duplicate email
- Email not in allowed admin emails
- DisplayName is empty

**Response (404 Not Found):**
- User not found

**Notes:**
- Updates timestamp is set to current UTC time
- Email change is allowed if not duplicate
- Can activate/deactivate users

---

### JIRA-ADMIN-USERS-005: Delete Admin User
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/users/{id:guid}`  
**Authorization:** Requires `ManageUsers` Policy  

**Description:**  
Delete an admin user from the system.

**Path Parameters:**
- `id` (guid, required) - User ID

**Response (204 No Content):**
- Deletion successful

**Response (400 Bad Request):**
- Cannot delete self while logged in
- Cannot delete if it's the last active admin

**Response (404 Not Found):**
- User not found

**Notes:**
- Prevents system lockout (minimum 1 active admin required)
- Users cannot delete themselves while logged in
- Hard delete from database

---

## Admin Content Management

### JIRA-ADMIN-CATEGORIES-001: List All Categories (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/categories`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve paginated list of all categories with full admin details.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `search` (string, optional) - Search by Arabic or English name

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "nameAr": "string",
	  "nameEn": "string|null",
	  "size": "small|medium|large",
	  "imageUrl": "string|null",
	  "displayOrder": 0,
	  "isActive": true,
	  "createdAtUtc": "2024-01-01T00:00:00Z",
	  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by DisplayOrder ascending
- Search works on both Arabic and English names
- No tracking queries (AsNoTracking)

---

### JIRA-ADMIN-CATEGORIES-002: Get Category by ID (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/categories/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve a single category with full admin details.

**Path Parameters:**
- `id` (guid, required) - Category ID

**Response (200 OK):**
```json
{
  "id": "guid",
  "nameAr": "string",
  "nameEn": "string|null",
  "size": "small|medium|large",
  "imageUrl": "string|null",
  "displayOrder": 0,
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
}
```

**Response (404 Not Found):**
- Category not found

---

### JIRA-ADMIN-CATEGORIES-003: Create Category
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/categories`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Create a new product category.

**Request Body (Form Data):**
```
name: string (optional, used if nameAr not provided)
nameAr: string (required if name not provided)
nameEn: string (optional)
size: string (default: "small") - small|medium|large
imageUrl: string (optional)
image: file (optional, multipart file)
displayOrder: integer (default: 0)
isActive: boolean (default: true)
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "nameAr": "string",
  "nameEn": "string|null",
  "size": "small|medium|large",
  "imageUrl": "string|null",
  "displayOrder": 0,
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": null
}
```

**Response (400 Bad Request):**
- NameAr is required (and Name is empty)

**Notes:**
- Image file is saved to file storage service
- ImageUrl can be provided directly or via file upload
- Default size is "small"
- File upload takes precedence over imageUrl

---

### JIRA-ADMIN-CATEGORIES-004: Update Category
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/categories/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Update an existing product category.

**Path Parameters:**
- `id` (guid, required) - Category ID

**Request Body (Form Data):**
```
name: string (optional)
nameAr: string (optional)
nameEn: string (optional)
size: string (optional)
imageUrl: string (optional)
image: file (optional)
displayOrder: integer (optional)
isActive: boolean (optional)
```

**Response (200 OK):**
```json
{
  "id": "guid",
  "nameAr": "string",
  "nameEn": "string|null",
  "size": "small|medium|large",
  "imageUrl": "string|null",
  "displayOrder": 0,
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z"
}
```

**Response (404 Not Found):**
- Category not found

**Notes:**
- All fields are optional (partial update)
- Image file upload replaces imageUrl if provided
- UpdatedAtUtc is set to current time

---

### JIRA-ADMIN-CATEGORIES-005: Delete Category
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/categories/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Delete a product category.

**Path Parameters:**
- `id` (guid, required) - Category ID

**Response (204 No Content):**
- Deletion successful

**Response (404 Not Found):**
- Category not found

---

### JIRA-ADMIN-PRODUCTS-001: List All Products (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/products`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve paginated list of all products with full admin details.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `search` (string, optional) - Search by Arabic name, description, or English name

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "categoryId": "guid|null",
	  "nameAr": "string",
	  "nameEn": "string|null",
	  "descriptionAr": "string",
	  "descriptionEn": "string|null",
	  "imageUrl": "string|null",
	  "displayOrder": 0,
	  "isActive": true,
	  "createdAtUtc": "2024-01-01T00:00:00Z",
	  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

---

### JIRA-ADMIN-PRODUCTS-002: Get Product by ID (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/products/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (200 OK):**
```json
{
  "id": "guid",
  "categoryId": "guid|null",
  "nameAr": "string",
  "nameEn": "string|null",
  "descriptionAr": "string",
  "descriptionEn": "string|null",
  "imageUrl": "string|null",
  "displayOrder": 0,
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
}
```

**Response (404 Not Found):**
- Product not found

---

### JIRA-ADMIN-PRODUCTS-003: Create Product
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/products`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Create a new product.

**Request Body (Form Data):**
```
categoryId: guid (optional)
name: string (optional, used if nameAr not provided)
nameAr: string (required if name not provided)
nameEn: string (optional)
description: string (optional, used if descriptionAr not provided)
descriptionAr: string (required if description not provided)
descriptionEn: string (optional)
imageUrl: string (optional)
image: file (optional)
displayOrder: integer (default: 0)
isActive: boolean (default: true)
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "categoryId": "guid|null",
  "nameAr": "string",
  "nameEn": "string|null",
  "descriptionAr": "string",
  "descriptionEn": "string|null",
  "imageUrl": "string|null",
  "displayOrder": 0,
  "isActive": true,
  "createdAtUtc": "2024-01-01T00:00:00Z",
  "updatedAtUtc": null
}
```

---

### JIRA-ADMIN-PRODUCTS-004: Update Product
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/products/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Update an existing product.

**Path Parameters:**
- `id` (guid, required) - Product ID

**Request Body (Form Data):**
```
categoryId: guid (optional)
name: string (optional)
nameAr: string (optional)
nameEn: string (optional)
description: string (optional)
descriptionAr: string (optional)
descriptionEn: string (optional)
imageUrl: string (optional)
image: file (optional)
displayOrder: integer (optional)
isActive: boolean (optional)
```

**Response (200 OK):**
Product DTO with updated fields

**Response (404 Not Found):**
- Product not found

---

### JIRA-ADMIN-PRODUCTS-005: Delete Product
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/products/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (204 No Content):**
- Deletion successful

**Response (404 Not Found):**
- Product not found

---

### JIRA-ADMIN-NEWS-001: List All News (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/news`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve paginated list of all news articles with full admin details.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `search` (string, optional) - Search by Arabic title or content

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "titleAr": "string",
	  "titleEn": "string|null",
	  "contentAr": "string",
	  "contentEn": "string|null",
	  "imageUrl": "string|null",
	  "author": "string|null",
	  "publishDateUtc": "2024-01-01T00:00:00Z",
	  "isPublished": true,
	  "createdAtUtc": "2024-01-01T00:00:00Z",
	  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by PublishDateUtc descending (newest first)

---

### JIRA-ADMIN-NEWS-002: Get News by ID (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/news/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (200 OK):**
News DTO with all fields

**Response (404 Not Found):**
- Article not found

---

### JIRA-ADMIN-NEWS-003: Create News Article
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/news`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Create a new news article.

**Request Body (Form Data):**
```
title: string (optional, used if titleAr not provided)
titleAr: string (required if title not provided)
titleEn: string (optional)
content: string (optional, used if contentAr not provided)
contentAr: string (required if content not provided)
contentEn: string (optional)
author: string (optional)
publishDateUtc: datetime (default: now)
isPublished: boolean (default: true)
imageUrl: string (optional)
image: file (optional)
```

**Response (201 Created):**
News DTO

---

### JIRA-ADMIN-NEWS-004: Update News Article
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/news/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Response (200 OK):**
Updated News DTO

**Response (404 Not Found):**
- Article not found

---

### JIRA-ADMIN-NEWS-005: Delete News Article
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/news/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (204 No Content):**
- Deletion successful

---

### JIRA-ADMIN-PDFS-001: List All PDFs (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/pdfs`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve paginated list of all PDF files with full admin details.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `search` (string, optional) - Search by Arabic or English name

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "nameAr": "string",
	  "nameEn": "string|null",
	  "fileUrl": "string",
	  "originalFileName": "string",
	  "mimeType": "string",
	  "sizeBytes": 0,
	  "displayOrder": 0,
	  "isActive": true,
	  "uploadedAtUtc": "2024-01-01T00:00:00Z"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

---

### JIRA-ADMIN-PDFS-002: Get PDF by ID (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/pdfs/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (200 OK):**
PDF DTO with all fields

**Response (404 Not Found):**
- PDF not found

---

### JIRA-ADMIN-PDFS-003: Upload PDF File
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/pdfs`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Create a new PDF file entry.

**Request Body (Form Data):**
```
name: string (optional, used if nameAr not provided)
nameAr: string (required if name not provided)
nameEn: string (optional)
file: file (required - multipart file)
displayOrder: integer (default: 0)
isActive: boolean (default: true)
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "nameAr": "string",
  "nameEn": "string|null",
  "fileUrl": "string",
  "originalFileName": "string",
  "mimeType": "string",
  "sizeBytes": 0,
  "displayOrder": 0,
  "isActive": true,
  "uploadedAtUtc": "2024-01-01T00:00:00Z"
}
```

**Response (400 Bad Request):**
- File is required
- NameAr is required

---

### JIRA-ADMIN-PDFS-004: Update PDF Entry
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/pdfs/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Update a PDF file entry (name and metadata).

**Request Body (Form Data):**
```
name: string (optional)
nameAr: string (optional)
nameEn: string (optional)
file: file (optional - if provided, replaces the file)
displayOrder: integer (optional)
isActive: boolean (optional)
```

**Response (200 OK):**
Updated PDF DTO

**Notes:**
- If new file is uploaded, uploadedAtUtc is updated to current time

---

### JIRA-ADMIN-PDFS-005: Delete PDF File
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/pdfs/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (204 No Content):**
- Deletion successful

---

## Admin Management & Configuration

### JIRA-ADMIN-CONFIG-001: List Live Edits
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/live-edits`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve all live-editable content entries.

**Query Parameters:**
- `route` (string, optional) - Filter by route

**Response (200 OK):**
```json
[
  {
	"id": "guid",
	"route": "/",
	"selector": ".header-title",
	"type": "text|image",
	"label": "Header Title",
	"value": "string",
	"language": "ar|en|all",
	"isActive": true,
	"createdAtUtc": "2024-01-01T00:00:00Z",
	"updatedAtUtc": "2024-01-01T00:00:00Z|null"
  }
]
```

**Notes:**
- Ordered by Route then Selector
- Allowed routes: "/", "/about", "/products", "/news", "/contact"

---

### JIRA-ADMIN-CONFIG-002: Get Live Edit by ID
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/live-edits/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (200 OK):**
Live Edit DTO

**Response (404 Not Found):**
- Live edit not found

---

### JIRA-ADMIN-CONFIG-003: Create Live Edit Entry
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/live-edits`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Create a new live-editable content entry.

**Request Body:**
```json
{
  "route": "/" | "/about" | "/products" | "/news" | "/contact",
  "selector": "string (CSS selector, max 1500 chars)",
  "type": "text|image",
  "label": "string",
  "value": "string (required)",
  "language": "ar|en|all|null (default: ar)",
  "isActive": true|false|null (default: true)
}
```

**Response (201 Created):**
Live Edit DTO

**Response (400 Bad Request):**
- Invalid route (must be from allowed list)
- Invalid type (must be text or image)
- Selector exceeds 1500 characters
- Value is required

---

### JIRA-ADMIN-CONFIG-004: Update Live Edit
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/live-edits/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Update an existing live-editable content entry.

**Request Body:**
Same as Create

**Response (200 OK):**
Updated Live Edit DTO

**Response (404 Not Found):**
- Live edit not found

---

### JIRA-ADMIN-CONFIG-005: Delete Live Edit
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/live-edits/{id:guid}`  
**Authorization:** Requires `ManageContent` Policy  

**Response (204 No Content):**
- Deletion successful

---

### JIRA-ADMIN-CONFIG-006: Delete Live Edits by Route
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/live-edits/by-route`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Delete all live-editable entries for a specific route.

**Query Parameters:**
- `route` (string, required) - Route to delete

**Response (204 No Content):**
- Deletion successful

---

### JIRA-ADMIN-CONFIG-007: List Site Translations (Admin)
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/translations`  
**Authorization:** Requires `ManageTranslations` Policy  

**Description:**  
Retrieve paginated list of site translations for editing.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 100) - Items per page (max 200)
- `section` (string, optional) - Filter by section

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "key": "string",
	  "section": "string",
	  "ar": "string",
	  "en": "string|null",
	  "updatedAtUtc": "2024-01-01T00:00:00Z|null"
	}
  ],
  "page": 1,
  "pageSize": 100,
  "totalCount": 0
}
```

---

### JIRA-ADMIN-CONFIG-008: Get Translation by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/translations/{id:guid}`  
**Authorization:** Requires `ManageTranslations` Policy  

**Response (200 OK):**
Translation DTO

**Response (404 Not Found):**
- Translation not found

---

### JIRA-ADMIN-CONFIG-009: Create Translation
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/translations`  
**Authorization:** Requires `ManageTranslations` Policy  

**Description:**  
Create a new site translation entry.

**Request Body:**
```json
{
  "key": "string (required)",
  "section": "string (required)",
  "ar": "string (required)",
  "en": "string|null"
}
```

**Response (201 Created):**
Translation DTO

**Response (400 Bad Request):**
- Key is required
- Section is required
- Ar (Arabic) is required

---

### JIRA-ADMIN-CONFIG-010: Update Translation
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/translations/{id:guid}`  
**Authorization:** Requires `ManageTranslations` Policy  

**Description:**  
Update an existing translation entry.

**Request Body:**
Same as Create

**Response (200 OK):**
Updated Translation DTO

**Response (404 Not Found):**
- Translation not found

---

### JIRA-ADMIN-CONFIG-011: Delete Translation
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/translations/{id:guid}`  
**Authorization:** Requires `ManageTranslations` Policy  

**Response (204 No Content):**
- Deletion successful

---

### JIRA-ADMIN-CONFIG-012: Upload Media File
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `POST /api/admin/media`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Upload a media file (image, PDF, etc.).

**Request Body (Form Data):**
```
file: file (required)
kind: string (optional, default: "Image") - e.g., "Image", "Pdf", "Document"
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "url": "string",
  "originalFileName": "string",
  "mimeType": "string",
  "sizeBytes": 0,
  "kind": "string"
}
```

**Response (400 Bad Request):**
- File is required

---

### JIRA-ADMIN-CONFIG-013: Get Main Info
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/main-info`  
**Authorization:** Requires `ManageContent` Policy  

**Description:**  
Retrieve company main information for editing.

**Response (200 OK):**
```json
{
  "id": "guid",
  "companyNameAr": "string",
  "companyNameEn": "string|null",
  "whoWeAreAr": "string|null",
  "whoWeAreEn": "string|null",
  "purposeAr": "string|null",
  "purposeEn": "string|null",
  "logoUrl": "string|null",
  "email": "string|null",
  "whatsAppPhone": "string|null",
  "facebookUrl": "string|null",
  "linkedInUrl": "string|null",
  "mapUrl": "string|null",
  "addresses": [
	{
	  "id": "guid|null",
	  "line1Ar": "string",
	  "line1En": "string|null",
	  "line2Ar": "string|null",
	  "line2En": "string|null",
	  "cityAr": "string|null",
	  "cityEn": "string|null",
	  "stateAr": "string|null",
	  "stateEn": "string|null",
	  "isPrimary": true,
	  "displayOrder": 0
	}
  ],
  "phones": [
	{
	  "id": "guid|null",
	  "number": "string",
	  "labelAr": "string|null",
	  "labelEn": "string|null",
	  "isPrimary": true,
	  "displayOrder": 0
	}
  ]
}
```

**Response (404 Not Found):**
- Main info not configured

---

### JIRA-ADMIN-CONFIG-014: Update Main Info
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/main-info`  
**Authorization:** Requires `ManageContent` Policy  
**Content-Type:** multipart/form-data  

**Description:**  
Update company main information and contact details.

**Request Body (Form Data):**
```
companyNameAr: string (optional)
companyNameEn: string (optional)
whoWeAreAr: string (optional)
whoWeAreEn: string (optional)
purposeAr: string (optional)
purposeEn: string (optional)
email: string (optional)
whatsAppPhone: string (optional)
facebookUrl: string (optional)
linkedInUrl: string (optional)
mapUrl: string (optional)
logoUrl: string (optional)
logo: file (optional)
addressesJson: string (JSON array, optional)
phonesJson: string (JSON array, optional)
```

**addressesJson Format:**
```json
[
  {
	"line1Ar": "string",
	"line1En": "string",
	"line2Ar": "string",
	"line2En": "string",
	"cityAr": "string",
	"cityEn": "string",
	"stateAr": "string",
	"stateEn": "string",
	"isPrimary": true,
	"displayOrder": 0
  }
]
```

**phonesJson Format:**
```json
[
  {
	"number": "string",
	"labelAr": "string",
	"labelEn": "string",
	"isPrimary": true,
	"displayOrder": 0
  }
]
```

**Response (200 OK):**
Updated MainInfo DTO

**Response (400 Bad Request):**
- CompanyNameAr is required

**Notes:**
- Creates MainInfo if not exists
- Addresses and phones are cleared and repopulated
- Logo file upload supported

---

### JIRA-ADMIN-CONFIG-015: List Contact Messages
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/contact-messages`  
**Authorization:** Requires `ManageMessages` Policy  

**Description:**  
Retrieve paginated list of contact messages.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `status` (string, optional) - Filter by status: "New", "Read", "Replied", "Archived"

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "name": "string",
	  "email": "string|null",
	  "phone": "string|null",
	  "subject": "string|null",
	  "message": "string",
	  "source": "web|api",
	  "status": "New|Read|Replied|Archived",
	  "createdAtUtc": "2024-01-01T00:00:00Z",
	  "readAtUtc": "2024-01-01T00:00:00Z|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by CreatedAtUtc descending (newest first)

---

### JIRA-ADMIN-CONFIG-016: Get Contact Message by ID
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/contact-messages/{id:guid}`  
**Authorization:** Requires `ManageMessages` Policy  

**Response (200 OK):**
Contact Message DTO

**Response (404 Not Found):**
- Message not found

---

### JIRA-ADMIN-CONFIG-017: Update Contact Message Status
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `PUT /api/admin/contact-messages/{id:guid}/status`  
**Authorization:** Requires `ManageMessages` Policy  

**Description:**  
Update the status of a contact message.

**Request Body:**
```json
{
  "status": "New|Read|Replied|Archived"
}
```

**Response (200 OK):**
Updated Contact Message DTO

**Response (400 Bad Request):**
- Invalid status value

**Response (404 Not Found):**
- Message not found

**Notes:**
- ReadAtUtc is set to current time when status changes to "Read"

---

### JIRA-ADMIN-CONFIG-018: Delete Contact Message
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `DELETE /api/admin/contact-messages/{id:guid}`  
**Authorization:** Requires `ManageMessages` Policy  

**Response (204 No Content):**
- Deletion successful

**Response (404 Not Found):**
- Message not found

---

## Admin Dashboard

### JIRA-ADMIN-DASHBOARD-001: Get Dashboard Overview
**Type:** Feature / Endpoint  
**Priority:** High  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/dashboard/overview` OR `GET /api/dashboard/overview`  
**Authorization:** Requires `DashboardRead` Policy  

**Description:**  
Retrieve dashboard overview statistics.

**Response (200 OK):**
```json
{
  "categoriesCount": 0,
  "productsCount": 0,
  "newsCount": 0,
  "pdfsCount": 0,
  "contactMessagesCount": 0,
  "newContactMessagesCount": 0,
  "liveEditsCount": 0,
  "translationsCount": 0,
  "generatedAtUtc": "2024-01-01T00:00:00Z"
}
```

**Notes:**
- Returns real-time counts
- Both routes are supported (backward compatibility)
- New contact messages = messages with status "New"

---

## Admin Audit Logs

### JIRA-ADMIN-AUDIT-001: List Audit Logs
**Type:** Feature / Endpoint  
**Priority:** Medium  
**Status:** Ready for Development  
**API Route:** `GET /api/admin/audit-logs`  
**Authorization:** Requires `ReadAudit` Policy  

**Description:**  
Retrieve paginated list of audit logs for tracking admin actions.

**Query Parameters:**
- `page` (integer, default: 1) - Page number
- `pageSize` (integer, default: 50) - Items per page (max 200)
- `action` (string, optional) - Filter by action (e.g., "Create", "Update", "Delete")
- `entityName` (string, optional) - Filter by entity type (e.g., "Category", "Product", "News")
- `adminUserId` (guid, optional) - Filter by admin user ID

**Response (200 OK):**
```json
{
  "items": [
	{
	  "id": "guid",
	  "adminUserId": "guid|null",
	  "action": "Create|Update|Delete|Login|Logout",
	  "entityName": "string",
	  "entityId": "guid|string|null",
	  "detailsJson": "string|null (JSON object)",
	  "createdAtUtc": "2024-01-01T00:00:00Z",
	  "ipAddress": "string|null"
	}
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Notes:**
- Ordered by CreatedAtUtc descending (newest first)
- Logs are automatically created by AuditLogMiddleware
- IP address is captured for security

---

## Summary Statistics

**Total Endpoints:** 85+  
**Public Endpoints (No Auth Required):** 12
- Categories (2)
- Products (2)
- News (2)
- PDFs (2)
- Main Info (1)
- Live Edits (1)
- Translations (1)
- Contact Messages (1)

**Admin Endpoints (Auth Required):** 73+
- Authentication (6)
- Users Management (5)
- Categories Management (5)
- Products Management (5)
- News Management (5)
- PDFs Management (5)
- Configuration & Management (15)
- Dashboard (1)
- Audit Logs (1)

---

## Authentication & Authorization Policies

**Policies Used:**
- `AdminOnly` - Requires authenticated admin user
- `ManageUsers` - Manage admin users
- `ManageContent` - Manage products, categories, news, PDFs, live edits
- `ManageTranslations` - Manage site translations
- `ManageMessages` - Manage contact messages
- `DashboardRead` - View dashboard
- `ReadAudit` - View audit logs

---

## Common Response Status Codes

**2xx Success:**
- `200 OK` - Successful GET/PUT
- `201 Created` - Successful POST
- `204 No Content` - Successful DELETE

**4xx Client Error:**
- `400 Bad Request` - Validation error
- `401 Unauthorized` - Auth required or failed
- `404 Not Found` - Resource not found

**5xx Server Error:**
- `500 Internal Server Error` - Unexpected error

---

## Pagination Standard

All paginated endpoints follow this pattern:
```json
{
  "items": [],
  "page": 1,
  "pageSize": 50,
  "totalCount": 0
}
```

**Default Values:**
- Page: 1
- PageSize: 50 (for most endpoints)
- PageSize: 100 (for translations)
- Max PageSize: 200

---

## File Upload Handling

**Supported Endpoints:**
- Categories (image)
- Products (image)
- News (image)
- PDFs (file)
- Main Info (logo)
- Media (generic)

**File Storage:**
- Uses IFileStorageService
- Files saved with metadata
- Returns URL, MIME type, and size

---

## Bilingual Content Support

**Bilingual Fields:**
- All content supports Arabic (Ar) and English (En)
- Query parameter `lang` controls response language
- Default language: Arabic (ar)
- Field naming: NameAr, NameEn, etc.

---

## Generated: 2024
**API Version:** 1.0  
**Target Framework:** .NET 10  
**Repository:** https://github.com/mahmouddoma/ZaytonaBE

---

**Note:** This document was auto-generated from source code analysis. All endpoints and details are based on the actual controller implementations in the project.
