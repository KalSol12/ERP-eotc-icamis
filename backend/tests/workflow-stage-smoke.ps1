param([Parameter(Mandatory)][string]$BaseUrl)

# Creates a definition and stage in a disposable, seeded test instance.
$ErrorActionPreference = 'Stop'
if ($env:EOTC_DISPOSABLE_TEST -ne 'yes' -or -not $env:EOTC_TEST_PASSWORD) {
    throw 'Set EOTC_DISPOSABLE_TEST=yes and EOTC_TEST_PASSWORD for a disposable test instance.'
}
if ($BaseUrl -notmatch '^http://(127\.0\.0\.1|localhost):[0-9]+$') {
    throw 'A local disposable API URL is required.'
}
$base = "$BaseUrl/api"
$login = Invoke-RestMethod "$base/auth/login" -Method Post -ContentType 'application/json' -Body (@{
    userName='admin'; password=$env:EOTC_TEST_PASSWORD; churchId=$null
} | ConvertTo-Json)
$headers = @{ Authorization="Bearer $($login.accessToken)" }
$code = 'W' + [guid]::NewGuid().ToString('N').Substring(0,8)
$definition = Invoke-RestMethod "$base/workflow/definitions" -Method Post -Headers $headers -ContentType 'application/json' -Body (@{
    code=$code; name='Stage test'; domain='Test'
} | ConvertTo-Json)
Invoke-RestMethod "$base/workflow/definitions/$($definition.id)/stages" -Method Post -Headers $headers -ContentType 'application/json' -Body (@{
    sequence=1; code='FIRST'; name='Initial stage'; approvalMode=0; isFinal=$true
    allowSelfApproval=$false; requireCommentOnReject=$false; minAmount=$null; maxAmount=$null
} | ConvertTo-Json) | Out-Null
$item = @(Invoke-RestMethod "$base/workflow/definitions/$($definition.id)/stages" -Headers $headers)[0]
$mode = @{ AnyOne=0; AllOf=1; Majority=2 }[[string]$item.approvalMode]
if ($null -eq $mode) { throw 'Unknown approval mode in stage response.' }
$update = @{
    name='Renamed stage'; nameAm=$null; approvalMode=$mode; isFinal=$item.isFinal
    allowSelfApproval=$item.allowSelfApproval; requireCommentOnReject=$item.requireCommentOnReject
    minAmount=$item.minAmount; maxAmount=$item.maxAmount; isActive=$item.isActive
}
$response = Invoke-WebRequest "$base/workflow/stages/$($item.id)" -Method Put -Headers $headers -ContentType 'application/json' -Body ($update | ConvertTo-Json)
if ([int]$response.StatusCode -ne 204) { throw 'Stage update failed.' }
$after = @(Invoke-RestMethod "$base/workflow/definitions/$($definition.id)/stages" -Headers $headers)[0]
if ($after.name -ne 'Renamed stage' -or $after.approvalMode -ne $item.approvalMode -or $after.allowSelfApproval -ne $item.allowSelfApproval) {
    throw 'Stage round-trip mismatch.'
}
Write-Output 'PASS stage creation, listing, name update and persistence.'
