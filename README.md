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
   - `Jwt:SigningKey`
   - `Admin:InitialEmail`
   - SMTP settings under `Email`

2. Create/update the database:

```powershell
cd C:\Users\PC\Desktop\Zytonaa.Backend
dotnet tool restore
dotnet tool run dotnet-ef database update --project src\Zytonaa.Api\Zytonaa.Api.csproj --startup-project src\Zytonaa.Api\Zytonaa.Api.csproj
```

If the local tool command does not resolve on your SDK, this direct command also works:

```powershell
& $env:USERPROFILE\.nuget\packages\dotnet-ef\10.0.8\tools\net8.0\any\dotnet-ef.exe database update --project src\Zytonaa.Api\Zytonaa.Api.csproj --startup-project src\Zytonaa.Api\Zytonaa.Api.csproj
```

3. Run the API:

```powershell
dotnet run --project src\Zytonaa.Api\Zytonaa.Api.csproj
```

4. Open Swagger:

```text
https://localhost:5001/swagger
```

The default SMTP config logs OTP codes in Development instead of sending real email. Configure SMTP before production.

## Angular Compatibility

Admin multipart endpoints accept both the old Angular field names and the cleaner backend names:

- Categories: `Name`, `Size`, `Image` or `NameAr`, `NameEn`, `DisplayOrder`, `IsActive`, `Image`
- Products: `Name`, `Description`, `Image` or `NameAr`, `DescriptionAr`, etc.
- News: `Title`, `Content`, `Author`, `Image` or `TitleAr`, `ContentAr`, etc.
- PDFs: `Name`, `File` or `NameAr`, `NameEn`, `File`

Public responses keep the Angular-friendly names: `name`, `desc`, `img`, `image`, `path`, `uploadDate`.
