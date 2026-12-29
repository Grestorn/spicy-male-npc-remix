# Looks for male body and skin mods and prepares them for NPCs. The mods themselves are not changed.
# The result contains other authors' work. It is for this PC only, do not share it.
# The game's own meshes come with the mod (game_parts.txt) and are normally not read; with -rescanGame they are
# looked up again. That is only needed for development or after the game itself has changed.
param([switch]$rescanGame)
$ErrorActionPreference = 'Stop'
$mod = Split-Path $PSScriptRoot -Parent
# The game, or with Mod Organizer the folder of this mod. The result belongs there in both cases.
$root = [IO.Path]::GetFullPath((Join-Path $mod '..\..\..\..\..\..'))
$downloads = Join-Path $mod 'Put body mods here'
$remembered = Join-Path $PSScriptRoot 'folders.txt'
$target = Join-Path $root 'archive\pc\mod\male_npc_bodies.archive'
# The result of this mod. It holds copies and must not be taken for a mod.
$own = 'male_npc_bodies.archive'
$temporary = Join-Path ([IO.Path]::GetTempPath()) ('male_npc_bodies_' + [Guid]::NewGuid().ToString('N'))

# "02_GYMFIEND_VTK 6423 1.4.3 2026-10-10" and "Atlas - Basic-8766-1-2-1" are names of Nexus downloads: name, number, version.
function Get-ModName([string]$name) {
    $name = $name -replace '^(.+?)[\s_-]+\d{3,6}([\s_-].*)?$', '$1'
    $name = $name -replace '^\d+[_.\s]+', '' -replace '_', ' ' -replace '\s+', ' '
    $name = $name.Trim(' -.'.ToCharArray()) -replace '^KS- ', ''
    if ($name) { $name } else { 'Unnamed mod' }
}

# What the menu shows about the search.
$lines = New-Object 'Collections.Generic.List[string]'
$log = [Action[string]] { param($line) Write-Host $line; $lines.Add($line) }

$found = New-Object 'Collections.Generic.List[object]'
function Add-Archives([string]$folder, [string]$name) {
    $files = @(Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.archive' -ErrorAction SilentlyContinue | Where-Object { $own -notcontains $_.Name })
    foreach ($file in $files) {
        $label = if ($name) { Get-ModName $name } else { Get-ModName $file.BaseName }
        if ($name -and $files.Count -gt 1) { $label += ' / ' + (Get-ModName $file.BaseName) }
        $found.Add([pscustomobject]@{ Path = $file.FullName; Name = $label })
    }
}

try {
    . (Join-Path $PSScriptRoot 'ModFolders.ps1')
    $place = Find-ModFolders $root
    if (-not $place) { throw "The game was not found in $root. Start this from the folder the mod is installed in." }
    $game = $place.Game
    $active = [string[]]$place.Active
    if (Get-Process -Name 'Cyberpunk2077' -ErrorAction SilentlyContinue) { throw 'Please close the game first.' }
    if (-not (Test-Path -LiteralPath $downloads)) { $null = New-Item -ItemType Directory -Path $downloads }

    $detected = @($place.Folders | ForEach-Object Path)
    $last = @(if (Test-Path -LiteralPath $remembered) {
        Get-Content -LiteralPath $remembered -Encoding UTF8 | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Container) } | ForEach-Object { Get-CleanPath $_ }
    })
    # Folders can also be dragged onto "Scan Mods.bat". They are searched as well, without a question.
    $dragged = @(foreach ($argument in $args) {
        $typed = Resolve-ModFolder $argument $game
        if ($typed.Path) { $typed.Path } else { Write-Host "Ignored: $argument. $($typed.Problem)" }
    })
    if ($dragged) { $folders = @(@(if ($last) { $last } else { $detected | Select-Object -First 1 }) + $dragged | Select-Object -Unique) }
    else { $folders = @(Select-ModFolders $place $last) }
    # The first suggestion is not remembered but found anew each time, because a mod manager's folder can move.
    if ($folders.Count -eq 0 -or ($folders.Count -eq 1 -and $detected.Count -and $folders[0] -eq $detected[0])) {
        if (Test-Path -LiteralPath $remembered) { Remove-Item -LiteralPath $remembered }
    } else { $folders | Set-Content -LiteralPath $remembered -Encoding UTF8 }

    $lines.Add('Date: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm'))
    $lines.Add("Program: $mod")

    Write-Host 'Searching for mods...'
    # A mod manager's folder contains this mod as well, maybe with downloads that were put there instead of in the game folder.
    $inside = @(foreach ($folder in $folders) {
        if (Test-Path -LiteralPath $folder) {
            foreach ($item in Get-ChildItem -LiteralPath $folder -Directory) {
                $place = Join-Path $item.FullName 'bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix\Put body mods here'
                # With Mod Organizer that is the one this runs in.
                if ($place -ne $downloads -and (Test-Path -LiteralPath $place)) { $place }
            }
        }
    })
    foreach ($folder in @($downloads) + $inside + $folders) {
        if (-not (Test-Path -LiteralPath $folder)) { $log.Invoke("  Folder is gone, ignored: $folder"); continue }
        # The two kinds of folders for downloads are mostly empty, except for the explanation.
        if ($folders -contains $folder -or (Get-ChildItem -LiteralPath $folder | Where-Object { $_.Extension -ne '.txt' -and $_.Name -ne '__folder_managed_by_vortex' })) { $log.Invoke("Folder: $folder") }
        foreach ($item in Get-ChildItem -LiteralPath $folder) {
            if ($item.PSIsContainer -and (Test-Path -LiteralPath (Join-Path $item.FullName 'bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix'))) { continue }
            if ($item.PSIsContainer) { Add-Archives $item.FullName $item.Name }
            elseif ($item.Extension -eq '.archive') { if ($own -notcontains $item.Name) { $found.Add([pscustomobject]@{ Path = $item.FullName; Name = Get-ModName $item.BaseName }) } }
            elseif ('.zip', '.7z', '.rar' -contains $item.Extension -and -not (Test-Path -LiteralPath (Join-Path $folder $item.BaseName))) {
                $place = Join-Path $temporary ([Guid]::NewGuid().ToString('N'))
                $null = New-Item -ItemType Directory -Path $place
                # Windows' own tar opens these formats and refuses paths that lead out of the folder.
                # Its messages would count as errors and stop the whole search because of one file.
                $ErrorActionPreference = 'Continue'
                try { & "$env:SystemRoot\System32\tar.exe" -x -f $item.FullName -C $place --include '*.archive' 2>$null } catch { }
                $ErrorActionPreference = 'Stop'
                if (-not (Get-ChildItem -LiteralPath $place -Recurse -File -Filter '*.archive')) {
                    $log.Invoke("  Nothing usable in $($item.Name). If it is a body mod, extract it here yourself.")
                }
                Add-Archives $place $item.BaseName
            }
        }
    }
    # Body mods that are installed in the game work without any copying around.
    $installed = Join-Path $game 'archive\pc\mod'
    if (Test-Path -LiteralPath $installed) { $log.Invoke("Folder: $installed"); Add-Archives $installed '' }
    Write-Host "Checking $($found.Count) archives..."

    Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'BodyFinder.cs'))) -Language CSharp -ReferencedAssemblies System.Core
    $count = [MaleNpcBodies.Finder]::Run($game, $active, [string[]]@($found | ForEach-Object Path), [string[]]@($found | ForEach-Object Name), $target, (Join-Path $mod 'bodies.txt'), $log, [bool]$rescanGame)
    [IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'last search.txt'), $lines)
    Write-Host ''
    if ($count) { Write-Host "$count entries are now in the game's menu." }
    elseif ($lines -match '^Genitals \d') { Write-Host "No bodies or skins found, only the penis models listed above. For bodies, put your downloads into this folder and start again:`n$downloads" }
    else { Write-Host "No bodies or skins found. Put your downloads into this folder and start again:`n$downloads" }
}
catch { Write-Host "`nStopped: $($_.Exception.GetBaseException().Message)" -ForegroundColor Red; exit 1 }
finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Recurse -Force } }
