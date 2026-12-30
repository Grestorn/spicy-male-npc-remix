# Takes the archives of the game out of a download (zip, 7z or rar).

# 7-Zip, if it is installed. Vortex brings its own copy.
function Find-SevenZip {
    $folders = @(foreach ($key in 'HKCU:\SOFTWARE\7-Zip', 'HKLM:\SOFTWARE\7-Zip') { (Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue).Path })
    if ($env:ProgramFiles) {
        $folders += Join-Path $env:ProgramFiles '7-Zip'
        $folders += Join-Path $env:ProgramFiles 'Black Tree Gaming Ltd\Vortex\resources\app.asar.unpacked\node_modules\7z-bin\win32'
    }
    foreach ($folder in $folders) {
        if ($folder) {
            $program = [IO.Path]::Combine($folder, '7z.exe')
            if (Test-Path -LiteralPath $program) { return $program }
        }
    }
}

# Returns whether the download could be read. If it could, there may still be nothing for the game in it.
function Expand-Download([string]$file, [string]$target, [string]$tar, [string]$sevenZip) {
    # Messages of the programs would count as errors and stop the whole search because of one file.
    $ErrorActionPreference = 'Continue'
    # Windows' own tar opens these formats and refuses paths that lead out of the folder. That of Windows 10 may not know
    # the compression of 7z files. It also fails if nothing matches, which is no problem of the file.
    try {
        $problems = @(& $tar -x -f $file -C $target --include '*.archive' 2>&1 | Where-Object { "$_" -notmatch 'Not found in archive|Error exit delayed' })
        if ($LASTEXITCODE -eq 0 -or ($LASTEXITCODE -eq 1 -and $problems.Count -eq 0)) { return $true }
    } catch { }
    if (-not $sevenZip) { return $false }
    # What tar left may be incomplete.
    Get-ChildItem -LiteralPath $target -Force | Remove-Item -Recurse -Force
    # "-p-" is a wrong password on purpose: without one, 7-Zip would wait for an answer.
    try { $null = & $sevenZip x -y -p- "-o$target" -r $file '*.archive' 2>&1; return $LASTEXITCODE -eq 0 } catch { return $false }
}
