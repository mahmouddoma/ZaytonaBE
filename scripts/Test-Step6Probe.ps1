$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$client.Timeout = [TimeSpan]::FromSeconds(10)
$base = 'http://localhost:5002'
$checks = @(
    @('GET', '/health', 200, $null),
    @('GET', '/api/auth/me', 401, $null),
    @('POST', '/api/auth/change-password', 401, '{}'),
    @('POST', '/api/auth/change-initial-password', 401, '{}'),
    @('POST', '/api/auth/request-otp', 404, '{}'),
    @('POST', '/api/auth/verify-otp', 404, '{}'),
    @('POST', '/api/auth/login', 400, '{}'),
    @('POST', '/api/auth/refresh-token', 401, '{}'),
    @('POST', '/api/auth/logout', 400, '{}'),
    @('GET', '/api/admin/categories', 401, $null),
    @('GET', '/api/admin/products', 401, $null),
    @('GET', '/api/admin/news', 401, $null),
    @('GET', '/api/admin/pdfs', 401, $null),
    @('GET', '/api/admin/live-edits', 401, $null),
    @('GET', '/api/admin/contact-messages', 401, $null),
    @('GET', '/api/admin/users', 401, $null),
    @('GET', '/api/admin/audit-logs', 401, $null),
    @('POST', '/api/admin/media', 401, '{}')
)
try {
    foreach ($check in $checks) {
        $request = New-Object System.Net.Http.HttpRequestMessage -ArgumentList @((New-Object System.Net.Http.HttpMethod $check[0]), "$base$($check[1])")
        if ($check[1] -eq '/api/admin/media') {
            $request.Content = New-Object System.Net.Http.MultipartFormDataContent
        } elseif ($null -ne $check[3]) { $request.Content = New-Object System.Net.Http.StringContent -ArgumentList @($check[3], [Text.Encoding]::UTF8, 'application/json') }
        $response = $client.SendAsync($request).GetAwaiter().GetResult()
        $status = [int]$response.StatusCode
        $response.Dispose()
        $request.Dispose()
        if ($status -ne $check[2]) { throw "FAIL $($check[0]) $($check[1]): expected $($check[2]); actual $status" }
        Write-Output "PASS $($check[0]) $($check[1]): $status"
    }
    $request = New-Object System.Net.Http.HttpRequestMessage -ArgumentList @([System.Net.Http.HttpMethod]::Get, "$base/api/auth/me")
    $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue -ArgumentList @('Bearer', 'malformed.jwt.token')
    $response = $client.SendAsync($request).GetAwaiter().GetResult()
    if ([int]$response.StatusCode -ne 401) { throw 'Malformed JWT was not rejected with 401.' }
    $response.Dispose()
    $request.Dispose()
    Write-Output 'PASS malformed JWT: 401'
    Write-Output '19 HTTP probe checks passed. No SQL acceptance or authenticated 403 test was executed. /health is process health only.'
} finally { $client.Dispose() }
