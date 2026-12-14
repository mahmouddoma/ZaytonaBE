param([ValidateSet('Security','Optimized')][string]$Suite='Security')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$env:STEP7_EVIDENCE_DIR=Join-Path $repo '.step6-local/step7-evidence'
New-Item -ItemType Directory -Force $env:STEP7_EVIDENCE_DIR | Out-Null
$env:STEP7_CURRENT_PASSWORD=[Net.NetworkCredential]::new('',(Import-Clixml (Join-Path $repo '.step6-local/current-password.xml'))).Password
try { $file=if($Suite -eq 'Optimized'){'optimized-browser'}else{'security'}; & node (Join-Path $repo "tests/step7-acceptance/$file.cjs"); if ($LASTEXITCODE -ne 0) { throw 'Step 7 security acceptance failed' } }
finally { $env:STEP7_CURRENT_PASSWORD=$null }
