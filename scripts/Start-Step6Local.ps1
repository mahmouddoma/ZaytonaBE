param(
    [ValidateSet('Migrate', 'Serve', 'Probe')][string]$Mode = 'Serve',
    [switch]$Step7
)
$ErrorActionPreference = 'Stop'
function New-Step6Secret {
    $bytes = New-Object byte[] 64
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $generator.GetBytes($bytes) } finally { $generator.Dispose() }
    return [Convert]::ToBase64String($bytes)
}
# Dedicated acceptance target. No configurable remote target or production fallback.
$repo = Split-Path $PSScriptRoot -Parent
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5002'
$env:Database__UseSqlite = 'false'
$env:Database__RunMigrationsOnStartup = if ($Mode -eq 'Serve' -and -not $Step7) { 'true' } else { 'false' }
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\ZytonaaStep6Fresh;Database=ZytonaaStep6Fresh_Acceptance_20261210;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10'
# DPAPI protects the local test key and preserves sessions across process restarts.
$localState = Join-Path $repo '.step6-local'
New-Item -ItemType Directory -Force -Path $localState | Out-Null
$keyPath = Join-Path $localState 'signing-key.xml'
if (-not (Test-Path $keyPath)) {
    ConvertTo-SecureString (New-Step6Secret) -AsPlainText -Force | Export-Clixml $keyPath
}
$env:Jwt__SigningKey = [Net.NetworkCredential]::new('', (Import-Clixml $keyPath)).Password
$env:ASPNETCORE_WEBROOT = Join-Path $localState 'wwwroot'
New-Item -ItemType Directory -Force -Path $env:ASPNETCORE_WEBROOT | Out-Null
$env:Jwt__Issuer = 'Zytonaa.Step6.Local'
$env:Jwt__Audience = 'Zytonaa.Step6.Admin'
$env:Admin__InitialEmail = 'step6@example.invalid'
$env:Admin__InitialUsername = 'step6-local-admin'
# Supply a temporary password through the environment for interactive acceptance.
if (-not $env:STEP6_INITIAL_PASSWORD) {
    $passwordPath = Join-Path $localState 'initial-password.xml'
    if (-not (Test-Path $passwordPath)) {
        ConvertTo-SecureString (New-Step6Secret) -AsPlainText -Force | Export-Clixml $passwordPath
    }
    $env:STEP6_INITIAL_PASSWORD = [Net.NetworkCredential]::new('', (Import-Clixml $passwordPath)).Password
}
$env:Admin__InitialPassword = $env:STEP6_INITIAL_PASSWORD
$settings = Get-Content (Join-Path $repo 'src/Zytonaa.Api/appsettings.json') -Raw | ConvertFrom-Json
for ($index = 0; $index -le @($settings.Admin.AllowedEmails).Count; $index++) {
    [Environment]::SetEnvironmentVariable("Admin__AllowedEmails__$index", 'step6@example.invalid', 'Process')
}
if ($Step7) { [Environment]::SetEnvironmentVariable("Admin__AllowedEmails__$($index)", 'step7-races@example.invalid', 'Process') }
if ($Step7) {
    $env:Cors__AllowedOrigins__0='http://localhost:4200'
    $env:Cors__AllowedOrigins__1='http://localhost:4201'
    $env:Cors__AllowedOrigins__2='http://localhost:4202'
    $env:Cors__AllowedOrigins__3='http://127.0.0.1:4202'
}
$env:Email__SmtpHost = ''
$env:Email__SmtpPassword = ''
$env:Logging__LogLevel__Default = 'Warning'
Set-Location $repo
Write-Output "Step 6 target: LocalDB ZytonaaStep6Fresh / ZytonaaStep6Fresh_Acceptance_20261210; SQL Server provider; mode $Mode"
if ($Mode -eq 'Migrate') {
    dotnet tool run dotnet-ef database update --project src/Zytonaa.Api --configuration Release --no-build
} else {
    # Probe deliberately skips migrations: only database-independent HTTP checks.
    dotnet run --project src/Zytonaa.Api --configuration Release --no-build --no-launch-profile
}
exit $LASTEXITCODE
