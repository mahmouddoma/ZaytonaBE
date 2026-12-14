$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$evidence=Join-Path $repo '.step6-local/step7-evidence'
New-Item -ItemType Directory -Force $evidence | Out-Null
$env:ASPNETCORE_ENVIRONMENT='Production';$env:DOTNET_ENVIRONMENT='Production'
$env:ASPNETCORE_URLS='http://localhost:5003;https://localhost:5004'
$env:Jwt__SigningKey=[Net.NetworkCredential]::new('',(Import-Clixml (Join-Path $repo '.step6-local/signing-key.xml'))).Password
$env:Jwt__Issuer='Step7.ProductionProbe';$env:Jwt__Audience='Step7.ProductionProbe.Admin'
$env:AllowedHosts='localhost;security.local'
$env:Database__RunMigrationsOnStartup='false';$env:Database__UseSqlite='false'
$env:ConnectionStrings__DefaultConnection='Server=127.0.0.1,1;Database=Step7Unavailable;Integrated Security=true;Connect Timeout=1;ConnectRetryCount=0;Encrypt=false'
# Ephemeral certificate created in memory; no certificate store or Registry writes.
$rsa=[Security.Cryptography.RSA]::Create(2048)
$request=[Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=localhost',$rsa,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
$cert=$request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-1),[DateTimeOffset]::UtcNow.AddHours(1))
$secretBytes=New-Object byte[] 32;$generator=[Security.Cryptography.RandomNumberGenerator]::Create();$generator.GetBytes($secretBytes);$generator.Dispose();$secret=[Convert]::ToBase64String($secretBytes)
$certPath=Join-Path $evidence 'ephemeral-local.pfx'
[IO.File]::WriteAllBytes($certPath,$cert.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx,$secret))
$env:Kestrel__Certificates__Default__Path=$certPath;$env:Kestrel__Certificates__Default__Password=$secret
$env:ReverseProxy__KnownProxies__0='192.0.2.1'
$process=Start-Process dotnet -WindowStyle Hidden -ArgumentList @((Join-Path $repo 'src/Zytonaa.Api/bin/Release/net10.0/Zytonaa.Api.dll')) -WorkingDirectory (Join-Path $repo 'src/Zytonaa.Api') -RedirectStandardOutput (Join-Path $evidence 'production-probe.log') -RedirectStandardError (Join-Path $evidence 'production-probe.err.log') -PassThru
try {
    for($i=0;$i -lt 30;$i++){ & curl.exe -ks --noproxy '*' https://localhost:5004/health/live -o NUL; if($LASTEXITCODE -eq 0){break};Start-Sleep -Milliseconds 300 }
    $live=& curl.exe -ks --noproxy '*' -w '%{http_code}' https://localhost:5004/health/live -o (Join-Path $evidence 'production-live-body.txt') -D (Join-Path $evidence 'production-live-headers.txt') -H 'Host: security.local'
    $ready=& curl.exe -ks --noproxy '*' -w '%{http_code}' https://localhost:5004/health/ready -o (Join-Path $evidence 'production-ready-body.txt')
    $redirect=& curl.exe -s --noproxy '*' -w '%{http_code}' http://localhost:5003/uploads/images/probe.png -H 'X-Forwarded-Proto: https' -o NUL -D (Join-Path $evidence 'production-redirect-headers.txt')
    $hsts=[bool](Select-String -LiteralPath (Join-Path $evidence 'production-live-headers.txt') -Pattern '^Strict-Transport-Security: max-age=15552000')
    $minimal=(Get-Content (Join-Path $evidence 'production-ready-body.txt') -Raw) -eq 'Unhealthy'
    @{live=$live;ready=$ready;httpUploadRedirect=$redirect;hsts=$hsts;minimalUnavailableBody=$minimal;untrustedForwardedProtoIgnored=($redirect -eq '307')} | ConvertTo-Json | Set-Content (Join-Path $evidence 'production-probe-results.json')
    if($live -ne '200' -or $ready -ne '503' -or $redirect -ne '307' -or -not $hsts -or -not $minimal){throw 'Production probes failed'}
} finally { Stop-Process -Id $process.Id -ErrorAction SilentlyContinue; $cert.Dispose();$rsa.Dispose();$env:Jwt__SigningKey=$null;$env:Kestrel__Certificates__Default__Password=$null }
