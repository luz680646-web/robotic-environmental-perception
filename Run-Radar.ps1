#Requires -Version 5.1
[CmdletBinding(DefaultParameterSetName = 'Live')]
param(
    [Parameter(ParameterSetName = 'Live')]
    [Parameter(ParameterSetName = 'Capture')]
    [ValidatePattern('^COM[1-9][0-9]*$')]
    [string]$Port = 'COM3',

    [Parameter(Mandatory, ParameterSetName = 'Demo')]
    [switch]$Demo,

    [Parameter(Mandatory, ParameterSetName = 'Capture')]
    [ValidateRange(1, 300)]
    [int]$CaptureSeconds,

    [Parameter(Mandatory, ParameterSetName = 'Capture')]
    [string]$EvidenceDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot 'Radar.cs') -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.Core
[System.Windows.Forms.Application]::EnableVisualStyles()

if ($PSCmdlet.ParameterSetName -eq 'Capture') {
    $directory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($EvidenceDirectory)
    [Perception.RadarApp]::Capture($Port, $CaptureSeconds, $directory)
} else {
    [Perception.RadarApp]::Run($Port, $Demo.IsPresent)
}
