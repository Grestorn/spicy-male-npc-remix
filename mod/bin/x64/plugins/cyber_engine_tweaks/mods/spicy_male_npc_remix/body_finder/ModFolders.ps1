# Finds the game and the folders in which mod managers keep their mods, and asks which one to search. Changes nothing.

function Test-Game([string]$folder) { $folder -and (Test-Path -LiteralPath (Join-Path $folder 'bin\x64\Cyberpunk2077.exe')) }

# Without this, the same folder written in two ways would be searched twice.
function Get-CleanPath([string]$folder) {
    $folder = [IO.Path]::GetFullPath($folder)
    if ($folder.Length -gt 3) { $folder.TrimEnd('\') } else { $folder }
}

# Vortex notes in the game folder what it put there and from where. The file can have many megabytes, the folder is at its beginning.
function Get-VortexFolders([string]$game) {
    foreach ($file in Get-ChildItem -LiteralPath $game -File -Filter 'vortex.deployment*.json' -ErrorAction SilentlyContinue) {
        try {
            $start = (Get-Content -LiteralPath $file.FullName -TotalCount 30 -Encoding UTF8) -join "`n"
            if ($start -match '"stagingPath"\s*:\s*("(?:[^"\\]|\\.)*")') {
                $folder = ('[' + $Matches[1] + ']' | ConvertFrom-Json)[0]
                if ($folder -and (Test-Path -LiteralPath $folder -PathType Container)) { Get-CleanPath $folder }
            }
        } catch { }
    }
}

# Mod Organizer 2 has one settings file per game: in the user's profile, or beside the program if that is portable.
function Get-Organizers([string]$root) {
    $files = @(if ($env:LOCALAPPDATA) {
        Get-ChildItem -LiteralPath (Join-Path $env:LOCALAPPDATA 'ModOrganizer') -Directory -ErrorAction SilentlyContinue | ForEach-Object { Join-Path $_.FullName 'ModOrganizer.ini' }
    })
    $above = Split-Path (Split-Path $root)
    if ($above) { $files += Join-Path $above 'ModOrganizer.ini' }
    foreach ($file in $files) {
        try {
            if (-not (Test-Path -LiteralPath $file)) { continue }
            $values = @{}
            foreach ($line in Get-Content -LiteralPath $file -Encoding UTF8) {
                if ($line -match '^(gamePath|base_directory|mod_directory|profiles_directory|selected_profile)=(.*)$') {
                    $values[$Matches[1]] = $Matches[2] -replace '^@ByteArray\((.*)\)$', '$1' -replace '^"(.*)"$', '$1' -replace '\\\\', '\'
                }
            }
            if (-not (Test-Game $values.gamePath)) { continue }
            $base = if ($values.base_directory) { $values.base_directory } else { Split-Path $file }
            $mods = if ($values.mod_directory) { $values.mod_directory.Replace('%BASE_DIR%', $base) } else { Join-Path $base 'mods' }
            if (-not (Test-Path -LiteralPath $mods -PathType Container)) { continue }
            # The mods that are switched on begin with a plus in the list of the profile.
            $profiles = if ($values.profiles_directory) { $values.profiles_directory.Replace('%BASE_DIR%', $base) } else { Join-Path $base 'profiles' }
            $list = if ($values.selected_profile) { Join-Path (Join-Path $profiles $values.selected_profile) 'modlist.txt' }
            $active = @(if ($list -and (Test-Path -LiteralPath $list)) {
                Get-Content -LiteralPath $list -Encoding UTF8 | Where-Object { $_ -match '^\+.' } | ForEach-Object { Join-Path $mods ($_.Substring(1) + '\archive\pc\mod') } |
                    Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Get-CleanPath $_ }
            })
            [pscustomobject]@{ Game = Get-CleanPath $values.gamePath; Mods = Get-CleanPath $mods; Active = $active }
        } catch { }
    }
}

# root: the folder that has this mod's "bin" folder. Normally that is the game. Mod Organizer leaves every mod in a folder of its own.
function Find-ModFolders([string]$root) {
    $root = Get-CleanPath $root
    $organizers = @(Get-Organizers $root)
    $game = $root
    if (-not (Test-Game $root)) {
        $own = $organizers | Where-Object { $_.Mods -eq (Split-Path $root) } | Select-Object -First 1
        if (-not $own) { return $null }
        $game = $own.Game
    }
    $organizers = @($organizers | Where-Object { $_.Game -eq $game })
    # Of the same folder, the first one counts.
    $folders = @()
    foreach ($folder in @(Get-VortexFolders $game | ForEach-Object { [pscustomobject]@{ Path = $_; Manager = 'Vortex' } }) +
                        @($organizers | ForEach-Object { [pscustomobject]@{ Path = $_.Mods; Manager = 'Mod Organizer 2' } })) {
        if (@($folders | ForEach-Object Path) -notcontains $folder.Path) { $folders += $folder }
    }
    # Active: where the archives are that the game loads.
    $active = @(Join-Path $game 'archive\pc\mod') + @($organizers | ForEach-Object { $_.Active })
    [pscustomobject]@{ Game = $game; Folders = $folders; Active = @($active | Select-Object -Unique) }
}

# Turns what was typed into a folder, or says why that cannot be searched.
function Resolve-ModFolder([string]$text, [string]$game) {
    $text = $text.Trim().Trim('"').Trim()
    try {
        if (-not [IO.Path]::IsPathRooted($text) -or -not (Test-Path -LiteralPath $text -PathType Container)) { throw 'gone' }
        $folder = Get-CleanPath $text
    } catch { return [pscustomobject]@{ Path = $null; Problem = 'This folder does not exist. Please type the whole path, such as D:\Mods.' } }
    # The game's own archives are no mods.
    $archives = Join-Path $game 'archive'
    if (($game + '\').StartsWith($folder.TrimEnd('\') + '\', 'OrdinalIgnoreCase') -or ($folder + '\').StartsWith($archives + '\', 'OrdinalIgnoreCase')) {
        return [pscustomobject]@{ Path = $null; Problem = 'This is the folder of the game or contains it. Mods in the game are searched anyway.' }
    }
    [pscustomobject]@{ Path = $folder; Problem = $null }
}

# Asks for the folder with the mods. found: from Find-ModFolders. last: the folders of the last time, if they were other ones.
# Returns the folders to search, maybe none.
function Select-ModFolders($found, [string[]]$last) {
    $choices = @()
    if ($last) { $choices += [pscustomobject]@{ Folders = $last; Label = 'Used last time' } }
    foreach ($folder in $found.Folders) {
        if ($last.Count -ne 1 -or $last[0] -ne $folder.Path) { $choices += [pscustomobject]@{ Folders = @($folder.Path); Label = "Staging folder of $($folder.Manager)" } }
    }
    Write-Host 'Many body and skin mods replace the same files, so only one of them can be active in the game.'
    Write-Host 'This mod can use all of them at the same time. That is why it also searches the staging folder,'
    Write-Host 'where your mod manager keeps every mod, active or not. Nothing in there is changed.'
    Write-Host ''
    if ($choices.Count -eq 0) {
        Write-Host 'No staging folder of Vortex or Mod Organizer 2 was found.'
        $question = 'Type the path of a folder with your mods, or press Enter to continue without one'
    } elseif ($choices.Count -eq 1) {
        Write-Host "$($choices[0].Label):"
        foreach ($folder in $choices[0].Folders) { Write-Host "  $folder" -ForegroundColor Cyan }
        $question = 'Press Enter to search it, or type the path of another folder'
    } else {
        Write-Host 'Folders found:'
        for ($i = 0; $i -lt $choices.Count; $i++) { Write-Host "  $($i + 1)  $($choices[$i].Label): $($choices[$i].Folders -join ', ')" -ForegroundColor Cyan }
        $question = 'Press Enter to search 1, or type another number or the path of another folder'
    }
    while ($true) {
        $answer = ([string](Read-Host $question)).Trim()
        if (-not $answer) { if ($choices.Count) { return $choices[0].Folders } else { return } }
        $number = 0
        if ([int]::TryParse($answer, [ref]$number) -and $number -ge 1 -and $number -le $choices.Count) { return $choices[$number - 1].Folders }
        $typed = Resolve-ModFolder $answer $found.Game
        if ($typed.Path) { return $typed.Path }
        Write-Host $typed.Problem -ForegroundColor Yellow
    }
}
