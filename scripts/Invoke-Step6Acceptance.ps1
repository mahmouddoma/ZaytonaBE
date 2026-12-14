param([ValidateSet('Auth','Extended','Browser','PostRestart')][string]$Suite)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$env:STEP6_STATE_DIR = Join-Path $repo '.step6-local'
$env:STEP6_EVIDENCE_DIR = Join-Path $env:STEP6_STATE_DIR 'evidence'
New-Item -ItemType Directory -Force $env:STEP6_EVIDENCE_DIR | Out-Null
function Read-LocalSecret([string]$name) {
    [Net.NetworkCredential]::new('', (Import-Clixml (Join-Path $env:STEP6_STATE_DIR $name))).Password
}
# Verify the dedicated database is available. Start the API only with Start-Step6Local.ps1.
$connection = 'Server=(localdb)\ZytonaaStep6Fresh;Database=ZytonaaStep6Fresh_Acceptance_20261210;Integrated Security=true;TrustServerCertificate=true'
Add-Type -AssemblyName System.Data
$sql = New-Object System.Data.SqlClient.SqlConnection $connection
try { $sql.Open(); $command=$sql.CreateCommand(); $command.CommandText='SELECT COUNT(*) FROM __EFMigrationsHistory'; if ([int]$command.ExecuteScalar() -lt 3) { throw 'Acceptance migrations missing' } } finally { $sql.Dispose() }
$base = 'http://localhost:5002/api'
$env:STEP6_INITIAL_PASSWORD = Read-LocalSecret 'initial-password.xml'
$env:STEP6_CURRENT_PASSWORD = Read-LocalSecret 'current-password.xml'
$env:STEP6_SIGNING_KEY = Read-LocalSecret 'signing-key.xml'
try {
    if ($Suite -eq 'Auth') {
        # Restore setup state through the API using only the reserved local account.
        $body = @{username='step6-local-admin';password=$env:STEP6_CURRENT_PASSWORD} | ConvertTo-Json
        $login = Invoke-RestMethod "$base/auth/login" -Method Post -ContentType application/json -Body $body
        if ($login.requiresPasswordChange) { throw 'Complete local initial setup before replaying Auth' }
        $reset = @{email=$login.user.email;username='step6-local-admin';displayName=$login.user.displayName;isActive=$true;temporaryPassword=$env:STEP6_INITIAL_PASSWORD} | ConvertTo-Json
        $authHeaders = @{Authorization="Bearer $($login.accessToken)"}
        $account = Invoke-RestMethod "$base/admin/users/$($login.user.id)" -Headers $authHeaders
        $authHeaders["X-Account-Version"] = $account.version
        Invoke-RestMethod "$base/admin/users/$($login.user.id)" -Method Put -ContentType application/json -Headers $authHeaders -Body $reset | Out-Null
    }
    if ($Suite -eq 'PostRestart') {
        $env:STEP6_BROWSER_STATE = Read-LocalSecret 'browser-state.xml'
    }
    $file = @{Auth='auth-acceptance';Extended='auth-extended';Browser='browser-acceptance';PostRestart='post-restart'}[$Suite]
    # Capture the password handoff in memory; never print it or write plaintext logs.
    $lines = @(& node (Join-Path $repo "tests/step6-acceptance/$file.cjs") 2>&1)
    $suiteExit = $LASTEXITCODE
    foreach ($line in $lines) {
        $value = [string]$line
        if ($value.StartsWith('STEP6_PASSWORD=')) {
            ConvertTo-SecureString $value.Substring(15) -AsPlainText -Force | Export-Clixml (Join-Path $env:STEP6_STATE_DIR 'current-password.xml')
        } else { Write-Output $value }
    }
    if ($suiteExit -ne 0) { throw "$Suite failed; inspect ignored local evidence" }
} finally {
    foreach ($name in @('STEP6_INITIAL_PASSWORD','STEP6_CURRENT_PASSWORD','STEP6_SIGNING_KEY','STEP6_BROWSER_STATE')) {
        [Environment]::SetEnvironmentVariable($name,$null,'Process')
    }
}
