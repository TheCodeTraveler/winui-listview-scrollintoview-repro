# Runs one case for a while and checks its result: "Misses" (the bug shows), "NoMisses" (a control stays clean) or "Any" (only measure).
param(
    [Parameter(Mandatory)] [string] $App,
    [Parameter(Mandatory)] [ValidateSet('OneScroll', 'ScrollSeries')] [string] $Case,
    [Parameter(Mandatory)] [ValidateSet('TextRow', 'HiddenDetailRow', 'HiddenDetailRowWithCompiledBinding')] [string] $Template,
    [Parameter(Mandatory)] [ValidateSet('Default', 'NoPlaceholders', 'DefaultMinHeight')] [string] $Variant,
    [Parameter(Mandatory)] [ValidateSet('Misses', 'NoMisses', 'Any')] [string] $Expect,
    [int] $DelayMilliseconds = ($Case -eq 'OneScroll' ? 200 : 0),
    [int] $Seconds = 60
)
$ErrorActionPreference = 'Stop'
$results = Join-Path (Get-Location) 'results.txt'
$env:REPRO_RESULTS = $results
$env:REPRO_TEMPLATE = $Template
$env:REPRO_VARIANT = $Variant
$env:REPRO_ROWS = $Case -eq 'OneScroll' ? '75' : '0,50,0,75,20,75,33'
$env:REPRO_DELAY = "$DelayMilliseconds"
$env:REPRO_SECONDS = "$Seconds"

$process = Start-Process -FilePath $App -PassThru
if (-not $process.WaitForExit(($Seconds + 120) * 1000)) {
    $process.Kill()
    throw 'The app did not finish.'
}

Get-Content $results
$text = Get-Content $results -Raw
if ($text -notmatch 'RESULT .*: missed (\d+) of (\d+)') { throw 'The app wrote no result.' }
$missed = [int] $Matches[1]
$total = [int] $Matches[2]
if ($total -lt 50) { throw "Only $total scrolls ran, too few to tell." }
if ($Expect -ne 'Any' -and ($missed -gt 0) -ne ($Expect -eq 'Misses')) { throw "Expected $Expect, but $missed of $total scrolls missed." }
"OK: expected $Expect, $missed of $total scrolls missed."
