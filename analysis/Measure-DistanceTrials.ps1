#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$ManifestPath
)

$ErrorActionPreference = 'Stop'
if (-not $ManifestPath) {
    $ManifestPath = Join-Path $PSScriptRoot '../evidence/trials/trials.csv'
}
$manifest = Get-Item -LiteralPath $ManifestPath

foreach ($trial in (Import-Csv -LiteralPath $manifest.FullName)) {
    $capture = Join-Path $manifest.DirectoryName $trial.capture_file
    $firstTime = [datetimeoffset]::Parse($trial.from_utc)
    $lastTime = [datetimeoffset]::Parse($trial.through_utc)
    $previousTime = $null
    $previousAngle = $null
    $direction = 0
    $sweep = 1
    $frameCount = 0
    $detections = [Collections.Generic.List[int]]::new()
    $observedSweeps = [Collections.Generic.HashSet[int]]::new()

    foreach ($row in (Import-Csv -LiteralPath $capture)) {
        $frameCount++
        $time = [datetimeoffset]::Parse($row.received_utc)
        $angle = [int]$row.angle_deg
        $distance = [int]$row.distance_cm
        if ($row.source -ne 'serial' -or $angle -lt 0 -or $angle -gt 180 -or $distance -lt 0) {
            throw "Invalid hardware frame $frameCount in $capture"
        }
        if ($time -lt $firstTime -or $time -gt $lastTime -or ($null -ne $previousTime -and $time -lt $previousTime)) {
            throw "Unexpected timestamp on frame $frameCount in $capture"
        }

        if ($null -ne $previousAngle -and $angle -ne $previousAngle) {
            $newDirection = [Math]::Sign($angle - $previousAngle)
            if ($direction -ne 0 -and $newDirection -ne $direction) {
                $sweep++
            }
            $direction = $newDirection
        }
        $previousAngle = $angle
        $previousTime = $time

        if ($row.quality -eq 'in_display' -and
            $angle -ge [int]$trial.angle_min_deg -and $angle -le [int]$trial.angle_max_deg -and
            $distance -ge [int]$trial.match_min_cm -and $distance -le [int]$trial.match_max_cm) {
            $detections.Add($distance)
            [void]$observedSweeps.Add($sweep)
        }
    }

    if ($detections.Count -eq 0) {
        throw "No readings match the analysis window for $capture"
    }
    $detections.Sort()
    $lowerCenter = [int][Math]::Floor(($detections.Count - 1) / 2.0)
    $upperCenter = [int][Math]::Floor($detections.Count / 2.0)
    $median = ($detections[$lowerCenter] + $detections[$upperCenter]) / 2.0

    [pscustomobject]@{
        ReferenceCm = [int]$trial.reference_cm
        Frames = $frameCount
        SweepsWithMatches = $observedSweeps.Count
        Echoes = $detections.Count
        MinCm = $detections[0]
        MedianCm = $median
        MaxCm = $detections[$detections.Count - 1]
        MedianErrorCm = $median - [int]$trial.reference_cm
    }
}
