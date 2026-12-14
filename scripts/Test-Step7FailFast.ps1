$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent;$api=Join-Path $repo 'src/Zytonaa.Api'
$evidence=Join-Path $repo '.step6-local/step7-evidence'
New-Item -ItemType Directory -Force $evidence | Out-Null
$env:ASPNETCORE_ENVIRONMENT='Production';$env:DOTNET_ENVIRONMENT='Production';$env:ASPNETCORE_URLS='http://localhost:5005'
$env:Database__RunMigrationsOnStartup='false'
$env:ConnectionStrings__DefaultConnection='Server=127.0.0.1,1;Database=Step7Unavailable;Integrated Security=true;Connect Timeout=1;Encrypt=false'
$env:Jwt__SigningKey='';$env:Jwt__Issuer='Step7';$env:Jwt__Audience='Step7.Admin';$env:AllowedHosts='localhost'
$results=@()
foreach($gate in @('missing-key','missing-hosts')){
 if($gate -eq 'missing-hosts'){$env:Jwt__SigningKey=[Net.NetworkCredential]::new('',(Import-Clixml (Join-Path $repo '.step6-local/signing-key.xml'))).Password;$env:AllowedHosts=''}
 $out=Join-Path $evidence "$gate.log";$err=Join-Path $evidence "$gate.err.log"
 $p=Start-Process dotnet -WindowStyle Hidden -ArgumentList @((Join-Path $api 'bin/Release/net10.0/Zytonaa.Api.dll')) -WorkingDirectory $api -RedirectStandardOutput $out -RedirectStandardError $err -PassThru
 if(-not $p.WaitForExit(10000)){Stop-Process -Id $p.Id;throw 'Fail-fast check started unexpectedly'}
 $expected=if($gate -eq 'missing-key'){'Jwt:SigningKey'}else{'AllowedHosts'}
 $matched=[bool](Select-String -LiteralPath $err -SimpleMatch $expected)
 $results+=@{gate=$gate;exitedBeforeServing=($p.ExitCode -ne 0);expectedConfigurationFailure=$matched}
 if(-not $matched){throw 'Wrong fail-fast result'}
}
$env:Jwt__SigningKey=$null
$results|ConvertTo-Json|Set-Content (Join-Path $evidence 'failfast-results.json')
