$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$buildOutput = Join-Path $projectRoot 'demo/bin/Release/net9.0'
$files = @('WakuuMates.dll', 'WakuuMates.deps.json', 'WakuuMates.json')
foreach ($file in $files) {
    if (-not (Test-Path -LiteralPath (Join-Path $buildOutput $file) -PathType Leaf)) {
        throw "Missing Release build file '$file'. Build demo/WakuuPilotDemo.csproj in Release first."
    }
}

$sourceManifest = Join-Path $projectRoot 'demo/WakuuMates.json'
$builtManifest = Join-Path $buildOutput 'WakuuMates.json'
if ((Get-FileHash -LiteralPath $sourceManifest).Hash -ne (Get-FileHash -LiteralPath $builtManifest).Hash) {
    throw 'The Release manifest is out of date. Rebuild the demo in Release first.'
}

$manifest = Get-Content -LiteralPath $builtManifest -Raw | ConvertFrom-Json
if ($manifest.version -cnotmatch '^[0-9]+[.][0-9]+[.][0-9]+(?:-[0-9A-Za-z.-]+)?$') {
    throw 'The mod manifest must contain a version such as 0.2.0 or 0.2.0-preview.'
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$outputDirectory = Join-Path $projectRoot 'dist'
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$destination = Join-Path $outputDirectory "WakuuMates-$($manifest.version).zip"
$stagedArchive = Join-Path $outputDirectory ('.wakuu-package-' + [Guid]::NewGuid().ToString('N') + '.zip')
try {
    $zip = [System.IO.Compression.ZipFile]::Open($stagedArchive, 'Create')
    try {
        foreach ($file in $files) {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, (Join-Path $buildOutput $file), "WakuuMates/$file", 'Optimal') | Out-Null
        }
    }
    finally {
        $zip.Dispose()
    }

    Move-Item -LiteralPath $stagedArchive -Destination $destination -Force
    Write-Output $destination
}
finally {
    if (Test-Path -LiteralPath $stagedArchive -PathType Leaf) {
        Remove-Item -LiteralPath $stagedArchive -Force
    }
}
