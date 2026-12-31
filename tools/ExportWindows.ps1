# PowerShell 7. Import a clean copy: no local export preset, credentials or Godot cache is needed.
param(
    [Parameter(Mandatory)][string]$Godot,
    [Parameter(Mandatory)][string]$Destination,
    [string]$Templates
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Run the package check on Windows x64.' }
$Godot = (Get-Command $Godot).Source
$version = & $Godot --version
if ($version -notmatch '^(4\.6\.\d+\.stable\.mono)') { throw 'Select a Godot 4.6 .NET console executable.' }
if (!$Templates) { $Templates = Join-Path $env:APPDATA "Godot/export_templates/$($Matches[1])" }
$Templates = (Resolve-Path $Templates).Path.Replace('\','/')
if ((Get-Content -Raw "$Templates/version.txt").Trim() -ne $Matches[1]) { throw 'Wrong template version.' }
$out = [IO.Path]::GetFullPath($Destination, $PWD.Path)
if (Test-Path -LiteralPath $out) { throw "Choose a new output directory: $out" }
$root = Split-Path $PSScriptRoot
$stage = Join-Path ([IO.Path]::GetTempPath()) "opencode/rgg-export-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    # Include imported runtime assets, including dynamic loads from C#. Leave
    # out test scripts, galleries, reference music and local work in progress.
    foreach ($dir in 'assets','scenes','scripts','animations','characters','world') {
        robocopy "$root/$dir" "$stage/$dir" /E /XD _staging _animtest _candidates GrindRadio /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Failed to stage $dir" }
    }
    foreach ($file in 'RustGrindGalaxy.csproj','RustGrindGalaxy.sln','project.godot','icon.svg') {
        Copy-Item "$root/$file" $stage
    }
    @"
[preset.0]
name="Windows"
platform="Windows Desktop"
runnable=true
export_filter="all_resources"
include_filter=""
exclude_filter="*MovementTest.tscn,*ProcGenTest.tscn"
[preset.0.options]
custom_template/debug="$Templates/windows_debug_x86_64.exe"
custom_template/release="$Templates/windows_release_x86_64.exe"
binary_format/architecture="x86_64"
application/modify_resources=false
debug/export_console_wrapper=0
dotnet/include_scripts_content=false
dotnet/include_debug_symbols=false
"@ | Set-Content "$stage/export_presets.cfg" -Encoding utf8NoBOM
    function Invoke-Editor([string[]]$options) {
        $log = & $Godot --headless --path $stage @options 2>&1
        # Godot's headless editor can retain preview textures after savepack.
        # Keep this diagnostic visible and treat all game errors as failures.
        $errors = $log -match 'ERROR:|Build FAILED'
        if ($options[0] -eq '--export-release' -and $log -match 'DONE.*savepack') {
            $preview = 'RID allocations of type .*RendererDummy.*DummyTexture.* leaked at exit'
            $errors -match $preview | ForEach-Object { Write-Warning $_ }
            $errors = $errors -notmatch $preview
        }
        if ($LASTEXITCODE -or $errors) {
            $log | Select-String -Pattern 'ERROR:|error [A-Z]+\d+|FAILED' -Context 0,2 | Out-Host
            $log | Select-Object -Last 12 | Out-Host
            throw "Godot failed: $options"
        }
    }
    # The first editor scan instantiates the GameState autoload.
    dotnet build "$stage/RustGrindGalaxy.csproj" --nologo -v:q
    if ($LASTEXITCODE) { throw 'Staged build failed.' }
    Write-Host "Importing with $version"
    Invoke-Editor @('--import')
    New-Item -ItemType Directory -Path "$stage/build" | Out-Null
    New-Item -ItemType File -Path "$stage/build/.gdignore" | Out-Null
    $game = "$stage/build/RustGrindGalaxy.exe"
    Write-Host 'Exporting release'
    Invoke-Editor @('--export-release','Windows',$game)
    if (!(Test-Path $game)) { throw 'Missing Windows executable.' }
    Copy-Item "$root/LICENSE" "$stage/build/LICENSE.txt"
    foreach ($font in 'chakrapetch','barlowsemicondensed') {
        Copy-Item "$root/assets/ui/fonts/$font/OFL.txt" "$stage/build/$font-OFL.txt"
    }
    # Self-contained exports bundle the runtime. Match its published version
    # even when the machine has several SDKs and runtime packs installed.
    $config = Get-Content "$stage/build/data_*/RustGrindGalaxy.runtimeconfig.json" -Raw | ConvertFrom-Json
    $runtime = $config.runtimeOptions.includedFrameworks | Where-Object name -eq 'Microsoft.NETCore.App'
    if (!$runtime.version) { throw 'Expected a self-contained .NET runtime.' }
    $packages = (dotnet nuget locals global-packages --list --force-english-output) -replace '^global-packages:\s*',''
    $pack = Join-Path $packages "microsoft.netcore.app.runtime.win-x64/$($runtime.version)"
    foreach ($notice in 'LICENSE','THIRD-PARTY-NOTICES') {
        Copy-Item "$pack/$notice.TXT" "$stage/build/dotnet-$notice.txt"
    }
    Write-Host 'Checking the exported game'
    $report = "$stage/package.log"
    # A release template starts the project even with --script. Attach the
    # external verifier for this one boot, then discard the local override.
    @"
[autoload]
PackageSmoke="*$($PSScriptRoot.Replace('\','/'))/PackageSmoke.gd"
"@ | Set-Content "$stage/build/override.cfg" -Encoding utf8NoBOM
    $flags = @('--headless','--verbose','--fixed-fps','60','--quit-after','600','--log-file',"`"$report`"",
        '--','--mission-smoke','--campaign')
    $process = Start-Process $game -WorkingDirectory "$stage/build" -ArgumentList $flags -PassThru -Wait `
        -RedirectStandardError "$stage/stderr.log" -RedirectStandardOutput "$stage/stdout.log"
    $log = Get-Content $report
    if ($process.ExitCode -or $log -match 'ERROR:|leaked at exit' -or $log -notcontains 'PACKAGE SMOKE PASSED' -or
        !(Test-Path "$stage/build/Godot-notices.txt" -PathType Leaf)) {
        $log | Where-Object { $_ -notmatch 'Loading resource:' } | Select-Object -Last 30 | Out-Host
        Get-Content "$stage/stderr.log","$stage/stdout.log" -Tail 16 | Out-Host
        throw "Packaged campaign check failed with exit code $($process.ExitCode)."
    }
    Remove-Item -LiteralPath "$stage/build/override.cfg"
    Write-Host 'PACKAGE SMOKE PASSED'
    Copy-Item "$stage/build" -Destination $out -Recurse
    Write-Host "Verified package: $out"
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
