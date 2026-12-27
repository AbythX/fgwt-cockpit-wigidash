# Packs the built widget for a release: the folder WigiDash Manager wants, with the licences beside it.
# powershell -File tools/pack.ps1 <output folder>
param([Parameter(Mandatory)] [string] $Output)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$guid = '05657287-E261-4365-9647-C1DFB4F12B67'
$version = ([xml](Get-Content "$root/src/FgwtCockpit.Widget/FgwtCockpit.Widget.csproj")).Project.PropertyGroup.Version
$stage = "$Output/FGWT-Cockpit-WigiDash-$version"

if (Test-Path $stage) { throw "$stage is there already" }

New-Item -ItemType Directory "$stage/$guid", "$stage/Lizenzen/stardeck" | Out-Null
Copy-Item "$root/src/FgwtCockpit.Widget/bin/Release/net472/$guid.dll" "$stage/$guid"
Copy-Item "$root/LICENSE", "$root/THIRD-PARTY-NOTICES.md" "$stage/Lizenzen"
Copy-Item "$root/third-party/stardeck/LICENSE", "$root/third-party/stardeck/NOTICE" "$stage/Lizenzen/stardeck"
Copy-Item "$root/docs/LIESMICH.txt" $stage
Compress-Archive "$stage/*" "$stage.zip"
Write-Output "$stage.zip"
