$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($env:STS2_DIR)) {
    throw 'Set STS2_DIR to the Slay the Spire 2 installation directory before deploying the demo.'
}

$projectRoot = Split-Path -Parent $PSScriptRoot
$buildOutput = Join-Path $projectRoot 'demo\bin\Release\net9.0'
$modsDirectory = Join-Path $env:STS2_DIR 'mods\net9.0'
$filesToDeploy = @(
    'WakuuMates.dll',
    'WakuuMates.deps.json',
    'WakuuMates.json'
)

foreach ($fileName in $filesToDeploy) {
    $sourcePath = Join-Path $buildOutput $fileName
    if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
        throw "Demo build output is missing '$sourcePath'. Build demo/WakuuPilotDemo.csproj in Release first."
    }
}

New-Item -ItemType Directory -Path $modsDirectory -Force | Out-Null

foreach ($fileName in $filesToDeploy) {
    Copy-Item -LiteralPath (Join-Path $buildOutput $fileName) -Destination $modsDirectory -Force
}

Write-Output "Deployed WakuuMates demo to '$modsDirectory'."
