$ErrorActionPreference = 'Stop'

$collectionPath = Join-Path $PSScriptRoot 'HardRuleDemo.postman_collection.json'
$environmentPath = Join-Path $PSScriptRoot 'local.postman_environment.json'
# The manager's password comes from this machine's generated credentials (D69): never from the collection.
$globalsPath = Join-Path (Split-Path $PSScriptRoot -Parent) '.dev-accounts.postman_globals.json'
if (-not (Test-Path -LiteralPath $globalsPath)) {
    throw "No development credentials: $globalsPath does not exist. From the repository root, run once: dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts (README section 17)."
}
$newman = (Get-Command newman.cmd -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$node = (Get-Command node.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$newmanScript = Join-Path (Split-Path $newman -Parent) 'node_modules\newman\bin\newman.js'
if (-not (Test-Path -LiteralPath $newmanScript)) {
    throw "Newman's JavaScript entry point was not found: $newmanScript"
}
$temporaryDirectory = Join-Path $env:TEMP ('campus-canteen-hard-rule-demo-' + [Guid]::NewGuid().ToString('N'))
$barrier = $null
$raceAProcess = $null
$raceBProcess = $null

function Get-CollectionValue {
    param(
        [Parameter(Mandatory = $true)] $Collection,
        [Parameter(Mandatory = $true)] [string] $Key
    )

    $variable = $Collection.variable | Where-Object { $_.key -eq $Key } | Select-Object -First 1
    if ($null -eq $variable) {
        throw "The collection is missing variable '$Key'."
    }

    return [string] $variable.value
}

function Set-CollectionValue {
    param(
        [Parameter(Mandatory = $true)] $Collection,
        [Parameter(Mandatory = $true)] [string] $Key,
        [Parameter(Mandatory = $true)] [string] $Value
    )

    $variable = $Collection.variable | Where-Object { $_.key -eq $Key } | Select-Object -First 1
    if ($null -eq $variable) {
        throw "The collection is missing variable '$Key'."
    }

    $variable.value = $Value
}

function Write-Collection {
    param(
        [Parameter(Mandatory = $true)] $Collection,
        [Parameter(Mandatory = $true)] [string] $Path
    )

    $json = ConvertTo-Json -InputObject $Collection -Depth 100
    [System.IO.File]::WriteAllText($Path, $json, [System.Text.UTF8Encoding]::new($false))
}

function Get-ResponseBody {
    param([Parameter(Mandatory = $true)] $Execution)

    $stream = $Execution.response.stream
    if ($null -eq $stream -or $stream.type -ne 'Buffer') {
        throw "Newman did not capture a response body for '$($Execution.item.name)'."
    }

    $bodyText = [System.Text.Encoding]::UTF8.GetString([byte[]] $stream.data)
    if ([string]::IsNullOrWhiteSpace($bodyText)) {
        throw "The response body for '$($Execution.item.name)' was empty."
    }

    return $bodyText | ConvertFrom-Json
}

function Assert-ReportPassed {
    param(
        [Parameter(Mandatory = $true)] $Report,
        [Parameter(Mandatory = $true)] [string] $Name
    )

    $failureCount = @($Report.run.failures).Count
    $failedAssertions = [int] $Report.run.stats.assertions.failed
    if ($failureCount -ne 0 -or $failedAssertions -ne 0) {
        throw "$Name had $failureCount Newman failures and $failedAssertions failed assertions."
    }
}

function Release-RaceBarrier {
    param([Parameter(Mandatory = $true)] [System.Net.Sockets.TcpListener] $Listener)

    $clients = @()
    try {
        for ($index = 0; $index -lt 2; $index += 1) {
            $pendingClient = $Listener.AcceptTcpClientAsync()
            if (-not $pendingClient.Wait(60000)) {
                throw 'Both Newman runs did not reach the race barrier within 60 seconds.'
            }

            $client = $pendingClient.Result
            $clients += $client
            $reader = [System.IO.StreamReader]::new($client.GetStream(), [System.Text.Encoding]::ASCII, $false, 1024, $true)
            $requestLine = $reader.ReadLine()
            if ($requestLine -notmatch '^GET / HTTP/1\.[01]$') {
                throw "Unexpected race barrier request: '$requestLine'."
            }

            $header = $reader.ReadLine()
            while ($null -ne $header -and $header.Length -gt 0) {
                $header = $reader.ReadLine()
            }
            if ($null -eq $header) {
                throw 'A race barrier request ended before its headers were complete.'
            }
        }

        $body = [System.Text.Encoding]::UTF8.GetBytes('{"released":true}')
        $headers = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: application/json`r`nContent-Length: $($body.Length)`r`nConnection: close`r`n`r`n")
        foreach ($client in $clients) {
            $stream = $client.GetStream()
            $stream.Write($headers, 0, $headers.Length)
            $stream.Write($body, 0, $body.Length)
            $stream.Flush()
        }
    }
    finally {
        foreach ($client in $clients) {
            $client.Close()
        }
    }
}

function ConvertTo-QuotedArgument {
    param([Parameter(Mandatory = $true)] [string] $Value)

    return '"' + $Value.Replace('"', '\"') + '"'
}

function Start-RaceRun {
    param(
        [Parameter(Mandatory = $true)] [string] $Collection,
        [Parameter(Mandatory = $true)] [string] $ReportPath,
        [Parameter(Mandatory = $true)] [string] $OutputPath,
        [Parameter(Mandatory = $true)] [string] $ErrorPath
    )

    $arguments = @(
        $newmanScript,
        'run',
        $Collection,
        '-e',
        $environmentPath,
        '-g',
        $globalsPath,
        '--folder',
        'Race',
        '--reporters',
        'cli,json',
        '--reporter-json-export',
        $ReportPath,
        '--timeout-request',
        '30000'
    )
    $argumentLine = (@($arguments | ForEach-Object { ConvertTo-QuotedArgument $_ }) -join ' ')

    return Start-Process -FilePath $node -ArgumentList $argumentLine -WorkingDirectory (Split-Path $PSScriptRoot -Parent) -NoNewWindow -PassThru -RedirectStandardOutput $OutputPath -RedirectStandardError $ErrorPath
}

function Invoke-NewmanFolder {
    param(
        [Parameter(Mandatory = $true)] [string] $Collection,
        [Parameter(Mandatory = $true)] [string] $Folder,
        [Parameter(Mandatory = $true)] [string] $ReportPath
    )

    & $node $newmanScript run $Collection -e $environmentPath -g $globalsPath --folder $Folder --reporters cli,json --reporter-json-export $ReportPath --timeout-request 30000
    if ($LASTEXITCODE -ne 0) {
        throw "Newman folder '$Folder' failed with exit code $LASTEXITCODE."
    }
}

try {
    if (-not (Test-Path -LiteralPath $collectionPath)) {
        throw "Collection not found: $collectionPath"
    }
    if (-not (Test-Path -LiteralPath $environmentPath)) {
        throw "Environment not found: $environmentPath"
    }

    New-Item -Path $temporaryDirectory -ItemType Directory | Out-Null
    $setupReportPath = Join-Path $temporaryDirectory 'setup-report.json'
    Invoke-NewmanFolder -Collection $collectionPath -Folder 'Setup' -ReportPath $setupReportPath

    $setupReport = Get-Content -LiteralPath $setupReportPath -Raw | ConvertFrom-Json
    $setupBodies = @(
        foreach ($execution in $setupReport.run.executions) {
            if ($execution.response.code -eq 201) {
                [pscustomobject]@{
                    Body = Get-ResponseBody -Execution $execution
                }
            }
        }
    )
    $dish = $setupBodies | Where-Object { $_.Body.name -like 'Demo last portion * (SYNTHETIC)' } | Select-Object -First 1
    $menu = $setupBodies | Where-Object { $null -ne $_.Body.entries -and $null -ne $_.Body.date } | Select-Object -First 1
    $studentA = $setupBodies | Where-Object { $_.Body.name -eq 'Hard-rule demo student A (SYNTHETIC)' } | Select-Object -First 1
    $studentB = $setupBodies | Where-Object { $_.Body.name -eq 'Hard-rule demo student B (SYNTHETIC)' } | Select-Object -First 1
    if ($null -eq $dish -or $null -eq $menu -or $null -eq $studentA -or $null -eq $studentB) {
        throw 'Setup did not return the demo dish, menu, and both student accounts.'
    }

    $setupCollection = Get-Content -LiteralPath $collectionPath -Raw | ConvertFrom-Json
    Set-CollectionValue -Collection $setupCollection -Key 'demoDate' -Value ([string] $menu.Body.date)
    Set-CollectionValue -Collection $setupCollection -Key 'demoDishId' -Value ([string] $dish.Body.id)
    Set-CollectionValue -Collection $setupCollection -Key 'studentAEmail' -Value ([string] $studentA.Body.email)
    Set-CollectionValue -Collection $setupCollection -Key 'studentBEmail' -Value ([string] $studentB.Body.email)

    $barrier = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $barrier.Start()
    $barrierUrl = 'http://127.0.0.1:' + $barrier.LocalEndpoint.Port + '/'
    Set-CollectionValue -Collection $setupCollection -Key 'raceBarrierUrl' -Value $barrierUrl

    $raceACollectionPath = Join-Path $temporaryDirectory 'race-a.postman_collection.json'
    $raceBCollectionPath = Join-Path $temporaryDirectory 'race-b.postman_collection.json'
    Set-CollectionValue -Collection $setupCollection -Key 'raceStudentEmail' -Value (Get-CollectionValue -Collection $setupCollection -Key 'studentAEmail')
    Write-Collection -Collection $setupCollection -Path $raceACollectionPath

    Set-CollectionValue -Collection $setupCollection -Key 'raceStudentEmail' -Value (Get-CollectionValue -Collection $setupCollection -Key 'studentBEmail')
    Write-Collection -Collection $setupCollection -Path $raceBCollectionPath

    $raceAReportPath = Join-Path $temporaryDirectory 'race-a-report.json'
    $raceBReportPath = Join-Path $temporaryDirectory 'race-b-report.json'
    $raceAOutputPath = Join-Path $temporaryDirectory 'race-a.out.txt'
    $raceBOutputPath = Join-Path $temporaryDirectory 'race-b.out.txt'
    $raceAErrorPath = Join-Path $temporaryDirectory 'race-a.err.txt'
    $raceBErrorPath = Join-Path $temporaryDirectory 'race-b.err.txt'

    $raceAProcess = Start-RaceRun -Collection $raceACollectionPath -ReportPath $raceAReportPath -OutputPath $raceAOutputPath -ErrorPath $raceAErrorPath
    $raceBProcess = Start-RaceRun -Collection $raceBCollectionPath -ReportPath $raceBReportPath -OutputPath $raceBOutputPath -ErrorPath $raceBErrorPath
    Release-RaceBarrier -Listener $barrier
    $barrier.Stop()
    $barrier = $null
    $raceAProcess.WaitForExit()
    $raceBProcess.WaitForExit()

    foreach ($race in @(
        @{ Output = $raceAOutputPath; Error = $raceAErrorPath },
        @{ Output = $raceBOutputPath; Error = $raceBErrorPath }
    )) {
        if (Test-Path -LiteralPath $race.Output) {
            Get-Content -LiteralPath $race.Output -Encoding UTF8 | Write-Host
        }
        if (Test-Path -LiteralPath $race.Error) {
            Get-Content -LiteralPath $race.Error -Encoding UTF8 | Write-Host
        }
    }

    $raceAReport = Get-Content -LiteralPath $raceAReportPath -Raw | ConvertFrom-Json
    $raceBReport = Get-Content -LiteralPath $raceBReportPath -Raw | ConvertFrom-Json
    Assert-ReportPassed -Report $raceAReport -Name 'Student A'
    Assert-ReportPassed -Report $raceBReport -Name 'Student B'
    $raceAExecution = $raceAReport.run.executions | Where-Object { $_.item.name -eq 'Race - place for the last portion' -and $_.response.code -in @(201, 409) } | Select-Object -First 1
    $raceBExecution = $raceBReport.run.executions | Where-Object { $_.item.name -eq 'Race - place for the last portion' -and $_.response.code -in @(201, 409) } | Select-Object -First 1
    if ($null -eq $raceAExecution -or $null -eq $raceBExecution) {
        throw 'One Newman run did not execute its last-portion request.'
    }

    $statusA = [int] $raceAExecution.response.code
    $statusB = [int] $raceBExecution.response.code

    $statuses = @($statusA, $statusB)
    if (@($statuses | Where-Object { $_ -eq 201 }).Count -ne 1 -or @($statuses | Where-Object { $_ -eq 409 }).Count -ne 1) {
        throw "Expected exactly one 201 and one 409; received $statusA and $statusB."
    }

    $loserCode = if ($statusA -eq 409) { (Get-ResponseBody -Execution $raceAExecution).code } else { (Get-ResponseBody -Execution $raceBExecution).code }
    if ($loserCode -notin @('DailyMenu.SoldOut', 'Concurrency.Conflict')) {
        throw "The 409 must be DailyMenu.SoldOut or Concurrency.Conflict; received '$loserCode'."
    }

    $raceAOutput = Get-Content -LiteralPath $raceAOutputPath -Raw
    $raceBOutput = Get-Content -LiteralPath $raceBOutputPath -Raw
    $startAMatch = [regex]::Match($raceAOutput, 'HARDRULE_START:(\d+)')
    $startBMatch = [regex]::Match($raceBOutput, 'HARDRULE_START:(\d+)')
    $endAMatch = [regex]::Match($raceAOutput, 'HARDRULE_END:(\d+)')
    $endBMatch = [regex]::Match($raceBOutput, 'HARDRULE_END:(\d+)')
    if (-not $startAMatch.Success -or -not $startBMatch.Success -or -not $endAMatch.Success -or -not $endBMatch.Success) {
        throw 'Newman did not report both order-request interval markers.'
    }

    $startA = [long] $startAMatch.Groups[1].Value
    $startB = [long] $startBMatch.Groups[1].Value
    $endA = [long] $endAMatch.Groups[1].Value
    $endB = [long] $endBMatch.Groups[1].Value
    if (-not ($startA -lt $endB -and $startB -lt $endA)) {
        throw "The order request intervals did not overlap (A: $startA-$endA; B: $startB-$endB)."
    }

    $verifyReportPath = Join-Path $temporaryDirectory 'verify-report.json'
    Invoke-NewmanFolder -Collection $raceBCollectionPath -Folder 'Verify' -ReportPath $verifyReportPath

    Write-Host "Verified live race for $($menu.Body.date): one 201, one 409 $loserCode; both order requests overlapped; portionsLeft is 0."
}
finally {
    if ($null -ne $barrier) {
        $barrier.Stop()
    }
    foreach ($process in @($raceAProcess, $raceBProcess)) {
        if ($null -ne $process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force
        }
    }
    if (Test-Path -LiteralPath $temporaryDirectory) {
        Remove-Item -LiteralPath $temporaryDirectory -Recurse -Force
    }
}
