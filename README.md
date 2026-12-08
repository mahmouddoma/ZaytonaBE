# Zytonaa Backend

Professional ASP.NET Core Web API backend for the Zytonaa Angular project.

## Stack

- ASP.NET Core Web API (`net10.0`, because this machine only has .NET 10 reference packs installed)
- Entity Framework Core SQL Server
- JWT access tokens + hashed refresh tokens
- Email OTP admin login
- Swagger UI
- Local file storage under `wwwroot/uploads`

## Main Endpoints

- `POST /api/auth/request-otp`
- `POST /api/auth/verify-otp`
- `POST /api/auth/refresh-token`
- `GET /api/auth/me`
- `GET /api/categories`, `GET /api/products`, `GET /api/news`, `GET /api/pdfs`
- `GET /api/main-info`
- `GET /api/live-edits?route=/about&lang=ar`
- `POST /api/contact-messages`
- `POST|PUT|DELETE /api/admin/categories`
- `POST|PUT|DELETE /api/admin/products`
- `POST|PUT|DELETE /api/admin/news`
- `POST|PUT|DELETE /api/admin/pdfs`
- `POST|PUT|DELETE /api/admin/live-edits`
- `POST /api/admin/media`
- `GET /api/admin/dashboard/overview`

## First Run

1. Update `src/Zytonaa.Api/appsettings.json`:
   - `ConnectionStrings:DefaultConnection`
   - `Admin:InitialEmail`
   - SMTP settings under `Email`

2. Set a local signing key using the existing .NET User Secrets configuration. Generate a fresh cryptographically random value of at least 32 UTF-8 bytes and replace the placeholder; never commit it:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<random-secret-at-least-32-utf8-bytes>" --project src\Zytonaa.Api\Zytonaa.Api.csproj
```

3. Create/update the database:

```powershell
cd C:\Users\PC\Desktop\Zytonaa.Backend
dotnet tool restore
dotnet tool run dotnet-ef database update --project src\Zytonaa.Api\Zytonaa.Api.csproj --startup-project src\Zytonaa.Api\Zytonaa.Api.csproj
```

If the local tool command does not resolve on your SDK, this direct command also works:

```powershell
& $env:USERPROFILE\.nuget\packages\dotnet-ef\10.0.8\tools\net8.0\any\dotnet-ef.exe database update --project src\Zytonaa.Api\Zytonaa.Api.csproj --startup-project src\Zytonaa.Api\Zytonaa.Api.csproj
```

4. Run the API:

```powershell
dotnet run --project src\Zytonaa.Api\Zytonaa.Api.csproj
```

5. Open Swagger:

```text
https://localhost:5001/swagger
```

Configure SMTP credentials securely before requesting an OTP; the application sends OTPs through SMTP.

## Signing key deployment and rotation

The application requires `Jwt:SigningKey` at startup. It must be nonblank and at least 32 bytes when encoded as UTF-8. For deployment, generate a new cryptographically random secret and supply it through the hosting platform's secret settings as `Jwt__SigningKey` (for example, `Jwt__SigningKey=<random-secret-at-least-32-utf8-bytes>`). Keep the value out of source control and logs, and use the same value for all instances of the deployment.

If the old key was ever used or exposed, rotate it:

1. Generate a fresh random key and store it in the hosting secret settings. Coordinate updating and restarting all instances to use the new value.
2. Existing access tokens, including password-change tokens, will fail signature validation after rotation. Users must authenticate again. Pending OTP codes were hashed with the old key and will no longer verify; request new codes.
3. Refresh tokens are independently hashed and stored in the database, so key rotation does not revoke them. If existing sessions must be invalidated, separately arrange an authorized database operation to set `RevokedAtUtc` to the current UTC time for all unrevoked rows in `RefreshTokens`, and verify the operation. The existing logout endpoint revokes the presented token only. Without separate revocation, an existing refresh token can issue a new access token signed with the new key.

## Angular Compatibility

Admin multipart endpoints accept both the old Angular field names and the cleaner backend names:

- Categories: `Name`, `Size`, `Image` or `NameAr`, `NameEn`, `DisplayOrder`, `IsActive`, `Image`
- Products: `Name`, `Description`, `Image` or `NameAr`, `DescriptionAr`, etc.
- News: `Title`, `Content`, `Author`, `Image` or `TitleAr`, `ContentAr`, etc.
- PDFs: `Name`, `File` or `NameAr`, `NameEn`, `File`

Public responses keep the Angular-friendly names: `name`, `desc`, `img`, `image`, `path`, `uploadDate`.
