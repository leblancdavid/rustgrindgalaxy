param([string]$Godot, [switch]$Import, [switch]$Clean)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $candidates = if ($Godot) { $Godot } else {
        $env:GODOT
        (Get-Command godot -ErrorAction SilentlyContinue).Source
        if ($IsWindows) {
            Get-ChildItem 'C:\Software\Godot','C:\Program Files\Godot' -Recurse -Filter '*4.6*mono*console.exe' -ErrorAction SilentlyContinue |
                Sort-Object Name -Descending | Select-Object -ExpandProperty FullName
        }
    }
    $Godot = $null
    foreach ($exe in $candidates) {
        if (!$exe -or !(Get-Command $exe -ErrorAction SilentlyContinue)) { continue }
        if ($exe -match 'win64\.exe$' -and (Test-Path ($exe -replace '\.exe$','_console.exe'))) {
            $exe = $exe -replace '\.exe$','_console.exe'
        }
        if ((& $exe --version) -match '^4\.6\..*mono') { $Godot = $exe; break }
    }
    if (!$Godot) { throw 'Supply -Godot with the path to Godot 4.6 .NET.' }
    if ($Clean) {
        # Test the working tree, including new source files, without local
        # imports, .NET outputs, editor settings or ignored asset experiments.
        $stage = Join-Path ([IO.Path]::GetTempPath()) "opencode/rgg-test-$([guid]::NewGuid())"
        try {
            $files = git -c core.quotePath=false ls-files --cached --others --exclude-standard -- assets scenes scripts animations characters world tools '*.csproj' '*.sln' project.godot icon.svg
            if ($LASTEXITCODE -or !$files) { throw 'Cannot list project files for clean verification.' }
            foreach ($name in $files) {
                if (!(Test-Path -LiteralPath $name -PathType Leaf)) { continue }
                $dest = Join-Path $stage $name
                [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
                Copy-Item -LiteralPath $name -Destination $dest
            }
            # Godot derives user:// from the application name, even when the
            # project runs from a temporary copy. Isolate the clean suite's
            # disposable slots, settings and replays from local playtests.
            @('[application]', 'config/name="Rust Grind Galaxy Clean Tests"') |
                Set-Content "$stage/override.cfg" -Encoding utf8NoBOM
            & "$stage/tools/RunTests.ps1" -Godot $Godot -Import
        } finally {
            if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
        }
        return
    }
    Write-Host "Using $Godot"
    dotnet build --nologo -v:q
    if ($LASTEXITCODE) { throw 'Build failed' }
    if ($Import -or !(Test-Path '.godot/imported') -or !(Test-Path '.godot/global_script_class_cache.cfg')) {
        Write-Host 'Importing project assets'
        $log = & $Godot --headless --path . --import 2>&1
        $importExit = $LASTEXITCODE
        if ($importExit -or ($log -match 'ERROR:|Build FAILED')) {
            if ($log -match 'ERROR:|FAILED') {
                $log | Select-String -Pattern 'ERROR:|FAILED' -Context 0,2 | Out-Host
            } else {
                $log | Select-Object -Last 15 | Out-Host
            }
            throw "Godot import failed (exit $importExit)"
        }
    }
    dotnet run --project tools/LogicTests
    if ($LASTEXITCODE) { throw 'Rider logic checks failed' }
    $failed = @()
    # These cases share one isolated save. Keep restart immediately after keep-menu.
    foreach ($case in 'Menu --keep-menu','Menu --verify-menu','Save --campaign','Discovery --campaign','Prologue --campaign','Tutorial --campaign',
        'FirstFlight --survey-seed=736','FirstFlight --survey-seed=738','Keeper --starter','Keeper --all-guardians',
        'Keeper --compare-flips','Keeper --ranged-flips','Keeper --close-flips','Keeper --tap-grabs','Keeper --hold-grabs',
        'Practice --campaign','Momentum --campaign','RideWall','Offense --campaign','Channel --campaign',
        'Campaign --campaign','Campaign --campaign --compare-reward','Frontier --campaign','Gear --campaign','Event --campaign','Arcade --campaign','Mastery --campaign','Stages --campaign',
        'Replay --campaign','Sector --campaign','Ghost --campaign','Mission','Ui','Trick','Technique','Socket --all-effects','Synergy --campaign','Ship','Mob','CombatArt','Recovery','Respawn','Salvage','Salvage --campaign','Passage',
        'Riding','Lighting','Motion','Defense','Crossing','Downhill','Route','Route --ride','Escape','Environment','Wildlife','Weather',
        'Patrol --campaign','MineralRail --campaign','Biome','Biome --layout=1','Biome --layout=2','BiomeTrail',
        'Transfer','Transfer --campaign','Transfer --layout=1','Transfer --layout=2',
        'Transfer --polish','Transfer --polish --campaign') {
        $test,$flag = $case.Split(' ')
        $frames = switch ($case) {
            'Prologue --campaign' { 7500 }
            'Momentum --campaign' { 7500 }
            'Weather' { 8000 }
            'Wildlife' { 11000 }
            'Passage' { 8000 }
            'Mob' { 12500 }
            'Offense --campaign' { 6500 }
            'Channel --campaign' { 6500 }
            'Synergy --campaign' { 6500 }
            'Socket --all-effects' { 9000 }
            'Route --ride' { 39000 }
            'Crossing' { 10000 }
            { $test -eq 'Transfer' } { 7000 }
            default { 5000 }
        }
        $options = @('--mission-smoke')
        if ($flag) { $options += $flag }
        if ($test -eq 'Frontier') {
            $frames = 15000
            $options += '--survey-seed=731','--ride'
        }
        if ($test -eq 'Arcade') {
            $frames = 54000
            $options += '--survey-seed=731','--ride','--ride-daily','--sprint-date=2026-12-28'
        }
        if ($test -in 'Mastery','Momentum','Patrol' -or $flag -contains '--polish' -or $flag -contains '--compare-reward') { $options += '--survey-seed=731' }
        if ($test -eq 'Stages') {
            $frames = 31000
            $options += '--survey-seed=731','--ride','--ride-log'
        }
        if ($test -eq 'Replay') { $options += '--ride-debug','--ride-log' }
        if ($test -eq 'FirstFlight') {
            $frames = if ($flag -eq '--survey-seed=738') { 30000 } else { 20000 }
            $options += '--campaign','--ride-log'
            if ($flag -eq '--survey-seed=738') { $options += '--ride-third' }
        }
        if ($test -eq 'Keeper') {
            $frames = if ($flag -eq '--all-guardians') { 96000 } else { 16000 }
            $options += '--campaign','--ride-log','--survey-seed=731'
        }
        $marker = switch ($case) {
            'Recovery' { 'RECOVERY PASSED' }
            'Menu --verify-menu' { 'MENU RESTART PASSED' }
            'Campaign --campaign --compare-reward' { 'CAMPAIGN COMPARISON PASSED' }
            default { "$test SMOKE PASSED" }
        }
        $log = & $Godot --headless --fixed-fps 60 --quit-after $frames --script "res://tools/${test}Smoke.gd" -- @options 2>&1
        if ($LASTEXITCODE -or $log -notcontains $marker -or ($log -match 'ERROR:|Assertion failed|leaked at exit') -or
            ($test -eq 'Socket' -and $log -notcontains 'ALL EFFECTS DISPATCHED') -or
            ($test -eq 'Synergy' -and $log -notcontains 'ALL BOOSTED EFFECTS DISPATCHED')) {
            $failed += $case
            Write-Host "FAIL  $case"
            $log | Select-Object -Last 25 | Out-Host
        } else { Write-Host "PASS  $case" }
    }
    dotnet run --project tools/Simulation -- 2500 731
    if ($LASTEXITCODE) { $failed += 'Simulation' }
    if ($failed.Count) { throw "Failed: $($failed -join ', ')" }
    Write-Host 'All checks passed.'
} finally {
    Pop-Location
}
