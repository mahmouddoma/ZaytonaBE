param(
    [string]$SmtpHost = "smtp.gmail.com",
    [int]$SmtpPort = 587,
    [string]$FromName = "Zytonaa",
    [string]$Url = "http://localhost:5123"
)

$ErrorActionPreference = "Stop"

$backendRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $backendRoot

$smtpEmail = Read-Host "SMTP sender email"
if ([string]::IsNullOrWhiteSpace($smtpEmail)) {
    throw "SMTP sender email is required."
}

$appPassword = Read-Host "SMTP app password" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($appPassword)
try {
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
}

if ([string]::IsNullOrWhiteSpace($plainPassword)) {
    throw "SMTP app password is required."
}

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Email__SmtpHost = $SmtpHost
$env:Email__SmtpPort = $SmtpPort.ToString()
$env:Email__SmtpUsername = $smtpEmail
$env:Email__SmtpPassword = $plainPassword
$env:Email__FromEmail = $smtpEmail
$env:Email__FromName = $FromName
$env:Email__UseSsl = "true"

Write-Host "Starting Zytonaa backend with real SMTP OTP..." -ForegroundColor Green
Write-Host "SMTP: $smtpEmail via ${SmtpHost}:$SmtpPort" -ForegroundColor DarkGray
Write-Host "URL: $Url" -ForegroundColor DarkGray

dotnet run --project src\Zytonaa.Api\Zytonaa.Api.csproj --urls $Url

