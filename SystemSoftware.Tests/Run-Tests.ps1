# Run NUnitLite against the existing application, without building or editing it.
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\SystemSoftware.exe'
if (!(Test-Path -LiteralPath $root -PathType Leaf)) {
    throw 'SystemSoftware.exe is missing from the repository root. Build the solution in Visual Studio or supply the executable.'
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$cache = Join-Path $PSScriptRoot 'obj\NUnit'
New-Item -ItemType Directory -Force -Path $cache | Out-Null

function Get-TestLibrary($package, $library, $sha256) {
    $file = "$package.3.14.0.nupkg"
    $archive = Join-Path $cache $file
    if (!(Test-Path -LiteralPath $archive)) {
        Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/$package/3.14.0/$file" -OutFile $archive
    }
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $sha256) {
        throw "Unexpected checksum for $archive"
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        $entry = $zip.GetEntry("lib/net45/$library.dll")
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $cache "$library.dll"), $true)
    } finally {
        $zip.Dispose()
    }
}

Get-TestLibrary nunit nunit.framework 0AE3FFAB91E8BCF59F016DC2B72FD0C518BB5698F2909DD30CBAB94C4348E8A6
Get-TestLibrary nunitlite nunitlite 75C5F1DED2CA9D510CAD569D2F60D9243EBFFAB502C35840406333BEDC4A9696

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$project = Join-Path $PSScriptRoot 'SystemSoftware.Tests.csproj'
& "$framework\MSBuild.exe" $project /nologo /v:minimal /tv:4.0 /t:Rebuild /p:TestRootExe=true /p:Configuration=Standalone "/p:FrameworkPathOverride=$framework"
if ($LASTEXITCODE) { exit $LASTEXITCODE }

$runner = Join-Path $PSScriptRoot 'bin\Standalone\SystemSoftware.Tests.exe'
if ((Get-FileHash -LiteralPath $root).Hash -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'bin\Standalone\SystemSoftware.exe')).Hash) {
    throw 'Application copy does not match the root executable.'
}
& $runner --noresult --workers=0 @args
exit $LASTEXITCODE
