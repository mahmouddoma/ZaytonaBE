$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$env:STEP8_EVIDENCE_DIR=Join-Path $repo '.step8-evidence'
New-Item -ItemType Directory -Force -Path $env:STEP8_EVIDENCE_DIR | Out-Null
node (Join-Path $repo 'tests/step8-acceptance/public-performance.cjs')
if($LASTEXITCODE -ne 0){throw 'Step 8 optimized-browser performance regression failed'}
