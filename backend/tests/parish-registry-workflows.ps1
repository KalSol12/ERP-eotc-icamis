param([string]$BaseUrl = 'http://127.0.0.1:5193')

# Use only with the disposable, seeded test instance.
if ($BaseUrl -notmatch '^http://(127\.0\.0\.1|localhost):[0-9]+$') { throw 'A local test URL is required.' }
if (-not $env:EOTC_TEST_PASSWORD) { throw 'Set EOTC_TEST_PASSWORD for the demo account.' }
$ErrorActionPreference = 'Stop'
$headers = @{}
$passed = 0
function Merge-RegistryFields($base, $changes) {
    $copy = @{} + $base
    foreach ($key in $changes.Keys) { $copy[$key] = $changes[$key] }
    return $copy
}
function Invoke-RegistryCheck($method, $path, $body, $expected) {
    $args = @{ Method=$method; Uri="$BaseUrl/api/$path"; Headers=$headers; SkipHttpErrorCheck=$true }
    if ($null -ne $body) {
        $args.ContentType = 'application/json'
        $args.Body = ConvertTo-Json -InputObject $body -Depth 8 -Compress
    }
    $response = Invoke-WebRequest @args
    if ([int]$response.StatusCode -ne $expected) {
        throw "$method $path expected $expected, got $($response.StatusCode): $($response.Content)"
    }
    $script:passed++
    if ($response.Content) { return $response.Content | ConvertFrom-Json }
}
function Invoke-ParallelRegistryCheck($method, $path, $body, $success, $conflict) {
    $url = "$BaseUrl/api/$path"
    $json = ConvertTo-Json -InputObject $body -Depth 8 -Compress
    $parallelHeaders = $headers
    $statuses = 1..6 | ForEach-Object -Parallel {
        $response = Invoke-WebRequest -Method $using:method -Uri $using:url -Headers $using:parallelHeaders `
            -ContentType 'application/json' -Body $using:json -SkipHttpErrorCheck
        [int]$response.StatusCode
    } -ThrottleLimit 6
    if (@($statuses | Where-Object { $_ -eq $success }).Count -ne 1 -or
        @($statuses | Where-Object { $_ -eq $conflict }).Count -ne 5) {
        throw "Concurrent $method $path returned $($statuses -join ', ')."
    }
    $script:passed++
}
$session = Invoke-RegistryCheck POST 'auth/login' @{ userName='admin'; password=$env:EOTC_TEST_PASSWORD; churchId=$null } 200
$headers.Authorization = "Bearer $($session.accessToken)"
$people = Invoke-RegistryCheck GET 'identity/people' $null 200
$units = Invoke-RegistryCheck GET 'organization/units' $null 200
$person = $people | Where-Object isActive | Select-Object -First 1
$unit = $units | Where-Object isActive | Select-Object -First 1
if (-not $person -or -not $unit) { throw 'Seeded person and organization unit required.' }
$suffix = [guid]::NewGuid().ToString('N')
$today = [DateTime]::UtcNow.ToString('yyyy-MM-dd')
$house = @{ householdNumber="H-$suffix"; name='Test household'; headOfHouseholdPersonId=$person.id }
Invoke-RegistryCheck POST 'parish-registry/households' (Merge-RegistryFields $house @{ name='' }) 400 | Out-Null
$createdHouse = Invoke-RegistryCheck POST 'parish-registry/households' $house 201
Invoke-RegistryCheck POST 'parish-registry/households' $house 409 | Out-Null
Invoke-RegistryCheck PUT "parish-registry/households/$($createdHouse.id)" (Merge-RegistryFields $house @{ name='Updated household' }) 204 | Out-Null
Invoke-RegistryCheck POST "parish-registry/households/$($createdHouse.id)/members" @{ personId=$person.id; relationship=0 } 201 | Out-Null
Invoke-RegistryCheck POST "parish-registry/households/$($createdHouse.id)/members" @{ personId=$person.id; relationship=0 } 409 | Out-Null
$registration = @{ personId=$person.id; householdId=$createdHouse.id; memberNumber="M-$suffix"; status=0; joinedDate=$today; notes='Initial' }
Invoke-RegistryCheck POST 'parish-registry/memberships' (Merge-RegistryFields $registration @{ personId=[guid]::NewGuid().ToString() }) 400 | Out-Null
Invoke-RegistryCheck POST 'parish-registry/memberships' (Merge-RegistryFields $registration @{ householdId=[guid]::NewGuid().ToString() }) 400 | Out-Null
Invoke-RegistryCheck POST 'parish-registry/memberships' (Merge-RegistryFields $registration @{ joinedDate='0001-01-01' }) 400 | Out-Null
$member = Invoke-RegistryCheck POST 'parish-registry/memberships' $registration 201
Invoke-RegistryCheck POST 'parish-registry/memberships' $registration 409 | Out-Null
Invoke-RegistryCheck POST 'parish-registry/memberships' (Merge-RegistryFields $registration @{ memberNumber="M2-$suffix" }) 409 | Out-Null
Invoke-RegistryCheck PUT "parish-registry/memberships/$($member.id)" @{ memberNumber=$registration.memberNumber; householdId=$createdHouse.id; notes='Updated' } 204 | Out-Null
$unitPath = "parish-registry/memberships/$($member.id)/units"
Invoke-RegistryCheck POST $unitPath @{ organizationUnitId=[guid]::NewGuid().ToString(); startDate=$today } 400 | Out-Null
$term = Invoke-RegistryCheck POST $unitPath @{ organizationUnitId=$unit.id; startDate=$today } 201
Invoke-RegistryCheck POST $unitPath @{ organizationUnitId=$unit.id; startDate=$today } 409 | Out-Null
Invoke-RegistryCheck PUT "$unitPath/$($term.id)/end" @{ endDate='1900-01-01' } 400 | Out-Null
Invoke-RegistryCheck PUT "$unitPath/$($term.id)/end" @{ endDate=$today } 204 | Out-Null
Invoke-RegistryCheck PUT "$unitPath/$($term.id)/end" @{ endDate=$today } 409 | Out-Null
Invoke-RegistryCheck PUT "parish-registry/memberships/$($member.id)/status" @{ status=1; effectiveDate='1900-01-01' } 400 | Out-Null
Invoke-RegistryCheck PUT "parish-registry/memberships/$($member.id)/status" @{ status=1; effectiveDate=$today } 204 | Out-Null
Invoke-RegistryCheck PUT "parish-registry/memberships/$($member.id)/status" @{ status=1; effectiveDate=$today } 409 | Out-Null
$history = Invoke-RegistryCheck GET "parish-registry/memberships/$($member.id)/history" $null 200
if (@($history).Count -ne 2) { throw 'Expected two status history entries.' }; $passed++
$terms = Invoke-RegistryCheck GET $unitPath $null 200
if (-not ($terms | Where-Object { $_.id -eq $term.id -and $_.endDate -eq $today })) { throw 'Association history was lost.' }; $passed++
$registration2 = @{ personId=$person.id; householdId=$createdHouse.id; memberNumber="M3-$suffix"; status=0; joinedDate=$today }
Invoke-ParallelRegistryCheck POST 'parish-registry/memberships' $registration2 201 409
$members = Invoke-RegistryCheck GET 'parish-registry/memberships' $null 200
$member2 = $members | Where-Object memberNumber -eq $registration2.memberNumber | Select-Object -First 1
if (-not $member2) { throw 'Concurrent registration was not persisted.' }; $passed++
$raceHouse = Invoke-RegistryCheck POST 'parish-registry/households' @{ householdNumber="HR-$suffix"; name='Concurrent household' } 201
Invoke-ParallelRegistryCheck POST "parish-registry/households/$($raceHouse.id)/members" @{ personId=$person.id; relationship=0 } 201 409
$raceUnitPath = "parish-registry/memberships/$($member2.id)/units"
Invoke-ParallelRegistryCheck POST $raceUnitPath @{ organizationUnitId=$unit.id; startDate=$today } 201 409
$raceTerms = Invoke-RegistryCheck GET $raceUnitPath $null 200
$raceTerm = $raceTerms | Select-Object -First 1
if (-not $raceTerm) { throw 'Concurrent unit association was not persisted.' }; $passed++
Invoke-ParallelRegistryCheck PUT "$raceUnitPath/$($raceTerm.id)/end" @{ endDate=$today } 204 409
Invoke-ParallelRegistryCheck PUT "parish-registry/memberships/$($member2.id)/status" @{ status=1; effectiveDate=$today } 204 409
$entry = @{ entryNumber="S-$suffix"; type=0; personId=$person.id; eventDate=$today }
$original = Invoke-RegistryCheck POST 'parish-registry/sacraments' $entry 201
Invoke-RegistryCheck POST 'parish-registry/sacraments' $entry 409 | Out-Null
$correction = Merge-RegistryFields $entry @{ entryNumber="SC-$suffix"; correctsEntryId=$original.id; correctionReason='Corrected location'; location='Test location' }
Invoke-RegistryCheck POST 'parish-registry/sacraments' (Merge-RegistryFields $correction @{ correctionReason='' }) 400 | Out-Null
Invoke-RegistryCheck POST 'parish-registry/sacraments' $correction 201 | Out-Null
Invoke-ParallelRegistryCheck POST 'parish-registry/sacraments' (Merge-RegistryFields $entry @{ entryNumber="SR-$suffix" }) 201 409
$register = Invoke-RegistryCheck GET 'parish-registry/sacraments' $null 200
if (-not ($register | Where-Object id -eq $original.id)) { throw 'Original sacrament entry was lost.' }; $passed++
Write-Output "$passed Parish Registry business checks passed."
