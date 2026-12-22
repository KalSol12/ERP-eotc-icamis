param([string]$BaseUrl)
# Creates test records. Point only at an explicitly disposable, seeded API.
$ErrorActionPreference = 'Stop'
if ($env:EOTC_DISPOSABLE_TEST -ne 'yes' -or -not $env:EOTC_TEST_PASSWORD) {
    throw 'Set EOTC_DISPOSABLE_TEST=yes and EOTC_TEST_PASSWORD for a disposable test instance.'
}
if ($BaseUrl -notmatch '^http://127\.0\.0\.1:[0-9]+$') { throw 'Disposable loopback URL required' }
$headers = @{}
$script:passed = 0
$script:failed = 0
function Invoke-BusinessCheck($method, $path, $body, $expected) {
    $args = @{ Method=$method; Uri="$BaseUrl/api/$path"; Headers=$headers; SkipHttpErrorCheck=$true; TimeoutSec=30 }
    if ($null -ne $body) { $args.ContentType='application/json'; $args.Body=ConvertTo-Json -InputObject $body -Depth 8 -Compress }
    try {
        $response = Invoke-WebRequest @args
        $status = [int]$response.StatusCode
        if ($status -in $expected) { $script:passed++; Write-Host "PASS $method $path $status" }
        else { $script:failed++; Write-Host "FAIL $method $path $status (expected $expected)" }
        if ($response.Content -and $status -ge 200 -and $status -lt 300) { return ($response.Content | ConvertFrom-Json -NoEnumerate) }
    } catch { $script:failed++; Write-Host "FAIL $method $path request exception" }
}
$login = Invoke-BusinessCheck POST 'auth/login' @{ userName='admin'; password=$env:EOTC_TEST_PASSWORD; churchId=$null } @(200)
if (-not $login.accessToken) { throw 'Disposable demo login failed' }
$headers.Authorization = "Bearer $($login.accessToken)"
$tag = [guid]::NewGuid().ToString('N').Substring(0,8)
$units = Invoke-BusinessCheck GET 'organization/units' $null @(200)
$parent = $units | Where-Object code -eq 'PSAC-OFFICE' | Select-Object -First 1
$typeBody = @{ code="T$tag"; name="Test type $tag"; nameAm=$null; isRoot=$false; isLeafOnly=$false; sortOrder=10 }
$type = Invoke-BusinessCheck POST 'organization/types' $typeBody @(201)
if ($type.id) {
    $typeBody.name = "Updated type $tag"
    $null = Invoke-BusinessCheck PUT "organization/types/$($type.id)" $typeBody @(204)
    $positionBody = @{ code="P$tag"; name="Test position $tag"; nameAm=$null; description=$null; organizationTypeId=$type.id }
    $position = Invoke-BusinessCheck POST 'organization/positions' $positionBody @(201)
    if ($position.id) { $null = Invoke-BusinessCheck PUT "organization/positions/$($position.id)" $positionBody @(204) }
    if ($parent.id) {
        $unit = Invoke-BusinessCheck POST 'organization/units' @{ organizationTypeId=$type.id; parentId=$parent.id; code="U$tag"; name="Test unit $tag"; nameAm=$null; description='Test'; sortOrder=10 } @(201)
    }
}
$committeeBody = @{ code="C$tag"; name="Test committee $tag"; nameAm=$null; description=$null; organizationUnitId=$null; formedDate=$null }
$committee = Invoke-BusinessCheck POST 'organization/committees' $committeeBody @(201)
if ($committee.id) { $null = Invoke-BusinessCheck PUT "organization/committees/$($committee.id)" $committeeBody @(204) }
foreach ($path in @('organization/types','organization/positions','organization/committees','organization/units','identity/people','platform/fiscal-periods','platform/number-sequences','workflow/definitions','governance/policies','governance/meetings','governance/compliance','governance/correspondence','governance/records','parish-registry/memberships','parish-registry/households','parish-registry/sacraments')) {
    $null = Invoke-BusinessCheck GET $path $null @(200)
}
$person = @{ code="P$tag"; firstName='Test'; fullName="Test Person $tag"; fatherName=$null; grandfatherName=$null; phone=$null; email=$null }
$null = Invoke-BusinessCheck POST 'identity/people' $person @(201)
$null = Invoke-BusinessCheck POST 'identity/people' $person @(400,409)
$null = Invoke-BusinessCheck GET 'identity/people' $null @(200)
$period = @{ name="Test $tag"; fiscalYear='2095'; startDate='2095-01-01'; endDate='2095-12-31' }
$created = Invoke-BusinessCheck POST 'platform/fiscal-periods' $period @(201)
$null = Invoke-BusinessCheck POST 'platform/fiscal-periods' $period @(409)
if ($created.id) {
    $null = Invoke-BusinessCheck PUT "platform/number-sequences/T$tag" @{ fiscalPeriodId=$created.id; prefix='T'; padding=4; startValue=1 } @(204)
}
$definition = Invoke-BusinessCheck POST 'workflow/definitions' @{ code="W$tag"; name="Test workflow $tag"; domain='Test'; nameAm=$null; organizationUnitId=$null; description=$null } @(201)
if ($definition.id) { $null = Invoke-BusinessCheck GET "workflow/definitions/$($definition.id)/stages" $null @(200) }
$policy = Invoke-BusinessCheck POST 'governance/policies' @{ code="G$tag"; title="Test policy $tag"; description='Disposable test' } @(201)
if ($policy.id) { $null = Invoke-BusinessCheck PUT "governance/policies/$($policy.id)" @{ code="G$tag"; title="Updated policy $tag"; description='Disposable test' } @(200) }
Write-Output "Business API smoke checks passed=$script:passed failed=$script:failed"
