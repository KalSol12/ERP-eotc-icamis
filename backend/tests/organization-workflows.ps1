param([string]$BaseUrl = 'http://127.0.0.1:5193')

# Run only against the disposable, seeded Organization test instance.
if ($BaseUrl -notmatch '^http://(127\.0\.0\.1|localhost):[0-9]+$') { throw 'A local test URL is required.' }
if (-not $env:EOTC_TEST_PASSWORD) { throw 'Set EOTC_TEST_PASSWORD for the demo account.' }
$ErrorActionPreference = 'Stop'
$headers = @{}
$passed = 0

function Invoke-TestRequest($method, $path, $body, $expected) {
    $args = @{ Method=$method; Uri="$BaseUrl/api/$path"; Headers=$headers; SkipHttpErrorCheck=$true }
    if ($null -ne $body) {
        $args.ContentType = 'application/json'
        $args.Body = ConvertTo-Json -InputObject $body -Depth 8 -Compress
    }
    $response = Invoke-WebRequest @args
    if ([int]$response.StatusCode -ne $expected) {
        throw "$method $path expected $expected, received $($response.StatusCode): $($response.Content)"
    }
    if ($response.Content) { return $response.Content | ConvertFrom-Json }
}

function Merge-Fields($base, $changes) {
    $copy = @{} + $base
    foreach ($key in $changes.Keys) { $copy[$key] = $changes[$key] }
    return $copy
}

$session = Invoke-TestRequest POST 'auth/login' @{ userName='admin'; password=$env:EOTC_TEST_PASSWORD; churchId=$null } 200
$headers.Authorization = "Bearer $($session.accessToken)"
$types = Invoke-TestRequest GET 'organization/types' $null 200
$units = Invoke-TestRequest GET 'organization/units' $null 200
$positions = Invoke-TestRequest GET 'organization/positions' $null 200
$committees = Invoke-TestRequest GET 'organization/committees' $null 200
$people = Invoke-TestRequest GET 'identity/people' $null 200
$root = $units | Where-Object { -not $_.parentId } | Select-Object -First 1
$office = $units | Where-Object code -eq 'PSAC-OFFICE' | Select-Object -First 1
$leaf = $units | Where-Object code -eq 'ACCOUNTING' | Select-Object -First 1
$department = $types | Where-Object code -eq 'department' | Select-Object -First 1
$officeType = $types | Where-Object code -eq 'office' | Select-Object -First 1
$admin = $positions | Where-Object code -eq 'SEC' | Select-Object -First 1
$committee = $committees | Where-Object code -eq 'PSAC' | Select-Object -First 1
$person = $people | Where-Object isActive | Select-Object -First 1
if (-not ($root -and $office -and $leaf -and $department -and $admin -and $committee -and $person)) {
    throw 'The expected demo parish records are missing.'
}
$unit = @{ organizationTypeId=$department.id; parentId=$office.id; code="TEST-$([guid]::NewGuid().ToString('N'))"; name='Test department'; sortOrder=20 }
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ name=' ' }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ code=('X' * 51) }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ name=('X' * 201) }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ parentId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ parentId=$null }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ parentId=$leaf.id }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ organizationTypeId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ organizationTypeId=$root.organizationTypeId; parentId=$null }) 400 | Out-Null; $passed++
$createdUnit = Invoke-TestRequest POST 'organization/units' $unit 201; $passed++
Invoke-TestRequest POST 'organization/units' $unit 409 | Out-Null; $passed++
$update = @{ code="UPDATED-$([guid]::NewGuid().ToString('N'))"; name='Updated test department'; nameAm=$null; description='Updated description'; parentId=$office.id; sortOrder=30 }
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)" $update 204 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)" (Merge-Fields $update @{ parentId=$createdUnit.id }) 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)" (Merge-Fields $update @{ name=' ' }) 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($office.id)" (Merge-Fields $update @{ parentId=$leaf.id; code=$null }) 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($root.id)" (Merge-Fields $update @{ parentId=$office.id; code=$null }) 400 | Out-Null; $passed++
$updatedUnits = Invoke-TestRequest GET 'organization/units' $null 200
$updatedUnit = $updatedUnits | Where-Object id -eq $createdUnit.id | Select-Object -First 1
if ($updatedUnit.name -ne $update.name -or $updatedUnit.code -ne $update.code -or
    $updatedUnit.description -ne $update.description -or $updatedUnit.parentId -ne $office.id -or $updatedUnit.sortOrder -ne 30) {
    throw 'Rejected unit changes altered the saved unit.'
}
$passed++
$nested = Invoke-TestRequest POST 'organization/units' @{
    organizationTypeId=$officeType.id; parentId=$office.id
    code="NEST-$([guid]::NewGuid().ToString('N'))"; name='Nested test office'; sortOrder=1
} 201
Invoke-TestRequest PUT "organization/units/$($office.id)" (Merge-Fields $update @{ parentId=$nested.id; code=$null }) 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)" (Merge-Fields $update @{ code=$leaf.code }) 409 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($nested.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $unit @{ parentId=$nested.id; code="CHILD-$([guid]::NewGuid().ToString('N'))" }) 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/units/$($nested.id)/status" @{ isActive=$true } 204 | Out-Null; $passed++
$memberPath = "organization/committees/$($committee.id)/memberships"
$member = @{ personId=$person.id; roleInCommittee='Test member'; startDate='2090-01-01' }
Invoke-TestRequest POST $memberPath (Merge-Fields $member @{ roleInCommittee=' ' }) 400 | Out-Null; $passed++
Invoke-TestRequest POST $memberPath (Merge-Fields $member @{ roleInCommittee=('X' * 101) }) 400 | Out-Null; $passed++
Invoke-TestRequest POST $memberPath (Merge-Fields $member @{ startDate='0001-01-01' }) 400 | Out-Null; $passed++
Invoke-TestRequest POST $memberPath (Merge-Fields $member @{ personId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST $memberPath $member 409 | Out-Null; $passed++
$members = Invoke-TestRequest GET 'organization/memberships' $null 200
$currentMember = $members | Where-Object { $_.committeeId -eq $committee.id -and $_.personId -eq $person.id -and $_.isActive } | Select-Object -First 1
$today = [DateTime]::UtcNow.Date
$todayText = $today.ToString('yyyy-MM-dd')
$tomorrow = $today.AddDays(1).ToString('yyyy-MM-dd')
Invoke-TestRequest PUT "organization/memberships/$($currentMember.id)/end" @{ endDate='1900-01-01' } 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/memberships/$($currentMember.id)/end" @{ endDate=$todayText } 204 | Out-Null; $passed++
$newMember = Invoke-TestRequest POST $memberPath (Merge-Fields $member @{ startDate=$tomorrow }) 201; $passed++
Invoke-TestRequest PUT "organization/memberships/$($newMember.id)/end" @{ endDate=$tomorrow } 400 | Out-Null; $passed++
$assignment = @{ personId=$person.id; positionId=$admin.id; organizationUnitId=$office.id; startDate=$todayText; isPrimary=$true }
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ organizationUnitId=$leaf.id }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ personId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ positionId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ organizationUnitId=[guid]::NewGuid().ToString() }) 400 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ startDate='0001-01-01' }) 400 | Out-Null; $passed++
$created = Invoke-TestRequest POST 'organization/assignments' $assignment 201; $passed++
Invoke-TestRequest POST 'organization/assignments' $assignment 409 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/assignments/$($created.id)/end" @{ endDate=$today.AddDays(-1).ToString('yyyy-MM-dd') } 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/assignments/$($created.id)/end" @{ endDate=$todayText } 204 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/assignments/$($created.id)/end" @{ endDate=$todayText } 409 | Out-Null; $passed++

# Concurrent submissions must produce one record and seven conflicts.
$parallelBody = ConvertTo-Json (Merge-Fields $assignment @{ startDate=$tomorrow }) -Compress
$parallelHeaders = $headers
$assignmentUrl = "$BaseUrl/api/organization/assignments"
$statuses = 1..8 | ForEach-Object -Parallel {
    $response = Invoke-WebRequest -Method POST -Uri $using:assignmentUrl -Headers $using:parallelHeaders `
        -ContentType 'application/json' -Body $using:parallelBody -SkipHttpErrorCheck
    [int]$response.StatusCode
} -ThrottleLimit 8
if (@($statuses | Where-Object { $_ -eq 201 }).Count -ne 1 -or
    @($statuses | Where-Object { $_ -eq 409 }).Count -ne 7) {
    throw "Concurrent assignment results were $($statuses -join ', ')."
}
$passed++

$parallelUnit = Merge-Fields $unit @{ code="RACE-$([guid]::NewGuid().ToString('N'))" }
$parallelBody = ConvertTo-Json $parallelUnit -Compress
$unitUrl = "$BaseUrl/api/organization/units"
$statuses = 1..8 | ForEach-Object -Parallel {
    $response = Invoke-WebRequest -Method POST -Uri $using:unitUrl -Headers $using:parallelHeaders `
        -ContentType 'application/json' -Body $using:parallelBody -SkipHttpErrorCheck
    [int]$response.StatusCode
} -ThrottleLimit 8
if (@($statuses | Where-Object { $_ -eq 201 }).Count -ne 1 -or
    @($statuses | Where-Object { $_ -eq 409 }).Count -ne 7) {
    throw "Concurrent unit results were $($statuses -join ', ')."
}
$passed++

$deputy = $positions | Where-Object code -eq 'DEPUTY' | Select-Object -First 1
$ending = Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ positionId=$deputy.id }) 201
$endUrl = "$BaseUrl/api/organization/assignments/$($ending.id)/end"
$endBody = ConvertTo-Json @{ endDate=$todayText } -Compress
$statuses = 1..8 | ForEach-Object -Parallel {
    $response = Invoke-WebRequest -Method PUT -Uri $using:endUrl -Headers $using:parallelHeaders `
        -ContentType 'application/json' -Body $using:endBody -SkipHttpErrorCheck
    [int]$response.StatusCode
} -ThrottleLimit 8
if (@($statuses | Where-Object { $_ -eq 204 }).Count -ne 1 -or
    @($statuses | Where-Object { $_ -eq 409 }).Count -ne 7) {
    throw "Concurrent term endings were $($statuses -join ', ')."
}
$passed++

# Re-read persisted history after rejected and concurrent changes.
$savedMembers = Invoke-TestRequest GET 'organization/memberships' $null 200
$oldMember = $savedMembers | Where-Object id -eq $currentMember.id | Select-Object -First 1
$nextMember = $savedMembers | Where-Object id -eq $newMember.id | Select-Object -First 1
if (-not $oldMember -or $oldMember.isActive -or $oldMember.endDate -ne $todayText -or
    $oldMember.personId -ne $person.id -or $oldMember.committeeId -ne $committee.id -or
    -not $nextMember.isActive -or $nextMember.startDate -ne $tomorrow) {
    throw 'Committee term history did not match the recorded lifecycle.'
}
$passed++
$savedAssignments = Invoke-TestRequest GET 'organization/assignments' $null 200
$oldAssignment = $savedAssignments | Where-Object id -eq $created.id | Select-Object -First 1
$endedAssignment = $savedAssignments | Where-Object id -eq $ending.id | Select-Object -First 1
$renewed = $savedAssignments | Where-Object {
    $_.personId -eq $person.id -and $_.positionId -eq $admin.id -and
    $_.organizationUnitId -eq $office.id -and $_.startDate -eq $tomorrow
} | Select-Object -First 1
if (-not $oldAssignment -or $oldAssignment.isActive -or $oldAssignment.endDate -ne $todayText -or
    $oldAssignment.personId -ne $person.id -or $oldAssignment.positionId -ne $admin.id -or
    $oldAssignment.organizationUnitId -ne $office.id -or -not $oldAssignment.isPrimary -or
    -not $endedAssignment -or $endedAssignment.isActive -or $endedAssignment.endDate -ne $todayText) {
    throw 'Office assignment history did not match the recorded lifecycle.'
}
$passed++
if (-not $renewed -or $renewed.id -eq $oldAssignment.id -or -not $renewed.isActive -or $renewed.endDate) {
    throw 'A new assignment term did not preserve the previous term separately.'
}
$passed++
Invoke-TestRequest PUT "organization/assignments/$([guid]::NewGuid())/end" @{ endDate=$todayText } 404 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/memberships/$([guid]::NewGuid())/end" @{ endDate=$todayText } 404 | Out-Null; $passed++
$afterFailures = Invoke-TestRequest GET 'organization/assignments' $null 200
if (@($afterFailures).Count -ne @($savedAssignments).Count) {
    throw 'A rejected change altered the assignment count.'
}
$passed++
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
$inactive = (Invoke-TestRequest GET 'organization/units' $null 200) | Where-Object id -eq $createdUnit.id | Select-Object -First 1
if (-not $inactive -or $inactive.isActive -or $inactive.name -ne $update.name) { throw 'Deactivation lost unit history.' }
$passed++
Invoke-TestRequest PUT "organization/units/$($createdUnit.id)/status" @{ isActive=$true } 204 | Out-Null; $passed++
$reactivated = (Invoke-TestRequest GET 'organization/units' $null 200) | Where-Object id -eq $createdUnit.id | Select-Object -First 1
if (-not $reactivated.isActive -or $reactivated.name -ne $update.name -or $reactivated.parentId -ne $office.id) {
    throw 'Reactivation did not restore the unit with its existing details.'
}
$passed++
Invoke-TestRequest PUT "organization/units/$($office.id)/status" @{ isActive=$false } 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/positions/$($admin.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $assignment @{ startDate=$tomorrow }) 400 | Out-Null; $passed++
$history = (Invoke-TestRequest GET 'organization/assignments' $null 200) | Where-Object id -eq $renewed.id | Select-Object -First 1
if (-not $history -or $history.positionId -ne $admin.id -or $history.startDate -ne $tomorrow) {
    throw 'Deactivating the position changed assignment history.'
}
$passed++
Invoke-TestRequest PUT "organization/positions/$($admin.id)/status" @{ isActive=$true } 204 | Out-Null; $passed++
$reactivatedPosition = (Invoke-TestRequest GET 'organization/positions' $null 200) | Where-Object id -eq $admin.id | Select-Object -First 1
if (-not $reactivatedPosition.isActive) { throw 'Position reactivation was not persisted.' }
$passed++

$suffix = [guid]::NewGuid().ToString('N')
$typeBody = @{ code="TYPE-$suffix"; name='Test type'; isRoot=$false; isLeafOnly=$true; sortOrder=50 }
$newType = Invoke-TestRequest POST 'organization/types' $typeBody 201; $passed++
Invoke-TestRequest POST 'organization/types' $typeBody 409 | Out-Null; $passed++
$typeBody.name = 'Updated type'
Invoke-TestRequest PUT "organization/types/$($newType.id)" $typeBody 204 | Out-Null; $passed++
$storedType = (Invoke-TestRequest GET 'organization/types' $null 200) | Where-Object id -eq $newType.id | Select-Object -First 1
if ($storedType.name -ne $typeBody.name) { throw 'Type update was not persisted.' }
$passed++
$typedUnit = Merge-Fields $unit @{ code="TYPED-$suffix"; organizationTypeId=$newType.id }
Invoke-TestRequest POST 'organization/units' $typedUnit 201 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/types/$($newType.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/units' (Merge-Fields $typedUnit @{ code="NEW-$suffix" }) 400 | Out-Null; $passed++

$positionBody = @{ code="POS-$suffix"; name='Test position'; description='Initial'; organizationTypeId=$officeType.id }
$newPosition = Invoke-TestRequest POST 'organization/positions' $positionBody 201; $passed++
$positionBody.description = 'Updated position'
Invoke-TestRequest PUT "organization/positions/$($newPosition.id)" $positionBody 204 | Out-Null; $passed++
$storedPosition = (Invoke-TestRequest GET 'organization/positions' $null 200) | Where-Object id -eq $newPosition.id | Select-Object -First 1
if ($storedPosition.description -ne $positionBody.description) { throw 'Position update was not persisted.' }
$passed++
$positionTerm = Merge-Fields $assignment @{ positionId=$newPosition.id }
$positionAssignment = Invoke-TestRequest POST 'organization/assignments' $positionTerm 201; $passed++
Invoke-TestRequest POST 'organization/assignments' $positionTerm 409 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/assignments/$($positionAssignment.id)/end" @{ endDate=$tomorrow } 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/positions/$($newPosition.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' $positionTerm 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/assignments/$($positionAssignment.id)/end" @{ endDate=$todayText } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' $positionTerm 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/positions/$($newPosition.id)/status" @{ isActive=$true } 204 | Out-Null; $passed++
Invoke-TestRequest POST 'organization/assignments' $positionTerm 409 | Out-Null; $passed++
$laterTerm = Invoke-TestRequest POST 'organization/assignments' (Merge-Fields $positionTerm @{ startDate=$tomorrow }) 201; $passed++

$committeeBody = @{ code="COM-$suffix"; name='Test committee'; description='Initial'; organizationUnitId=$office.id }
$newCommittee = Invoke-TestRequest POST 'organization/committees' $committeeBody 201; $passed++
$committeeBody.description = 'Updated committee'
Invoke-TestRequest PUT "organization/committees/$($newCommittee.id)" $committeeBody 204 | Out-Null; $passed++
$storedCommittee = (Invoke-TestRequest GET 'organization/committees' $null 200) | Where-Object id -eq $newCommittee.id | Select-Object -First 1
if ($storedCommittee.description -ne $committeeBody.description) { throw 'Committee update was not persisted.' }
$passed++
$newPath = "organization/committees/$($newCommittee.id)/memberships"
$committeeTerm = Merge-Fields $member @{ startDate=$todayText }
$newMembership = Invoke-TestRequest POST $newPath $committeeTerm 201; $passed++
Invoke-TestRequest PUT "organization/committees/$($newCommittee.id)/status" @{ isActive=$false } 204 | Out-Null; $passed++
Invoke-TestRequest POST $newPath $committeeTerm 400 | Out-Null; $passed++
Invoke-TestRequest PUT "organization/memberships/$($newMembership.id)/end" @{ endDate=$todayText } 204 | Out-Null; $passed++
$saved = (Invoke-TestRequest GET 'organization/memberships' $null 200) | Where-Object id -eq $newMembership.id | Select-Object -First 1
if (-not $saved -or $saved.isActive -or $saved.committeeId -ne $newCommittee.id) { throw 'Committee history was not preserved.' }
$passed++
Write-Output "$passed Organization business workflow checks passed."
