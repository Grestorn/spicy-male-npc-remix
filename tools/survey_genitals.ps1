# One-off look at which downloaded or installed mods contain meshes with penis bones.
# It only reads, it changes nothing. Give it the mod folders to look at:
#   powershell tools\survey_genitals.ps1 "<game folder>" "<folder with mods>"
param([Parameter(Mandatory)][string]$game, [string[]]$folders = @())
$ErrorActionPreference = 'Stop'
$finder = Join-Path $PSScriptRoot '..\mod\bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix\body_finder\BodyFinder.cs'
Add-Type -TypeDefinition ([IO.File]::ReadAllText($finder)) -Language CSharp -ReferencedAssemblies System.Core
[MaleNpcBodies.Oodle]::Load($game)
$latin = [Text.Encoding]::GetEncoding(28591)

function Probe([MaleNpcBodies.GameArchive]$archive, [bool]$all) {
    $hashes = if ($all) { $archive.Hashes } else { $archive.MeshCandidates() }
    foreach ($hash in $hashes) {
        try {
            $first = $archive.Read($hash, $true)
            if ($first.Segments.Count -lt 1) { continue }
            $text = $latin.GetString([MaleNpcBodies.Oodle]::Unpack($first.Segments[0].Data, $first.Segments[0].Size))
            if ($text -notmatch 'penis|genit') { continue }
            $names = @()
            foreach ($m in [regex]::Matches($text, '[A-Za-z0-9_]{2,}(penis|genital)[A-Za-z0-9_]{0,25}')) { if ($names -notcontains $m.Value) { $names += $m.Value } }
            $mesh = [MaleNpcBodies.Mesh]::new($archive.Read($hash))
            if ($mesh.Chunks.Count -eq 0) { continue }
            $x0 = 9.0; $x1 = -9.0; $y0 = 9.0; $y1 = -9.0; $z0 = 9.0; $z1 = -9.0
            foreach ($chunk in $mesh.Chunks) {
                foreach ($p in $chunk.Vertices) {
                    if ($p[0] -lt $x0) { $x0 = $p[0] }; if ($p[0] -gt $x1) { $x1 = $p[0] }
                    if ($p[1] -lt $y0) { $y0 = $p[1] }; if ($p[1] -gt $y1) { $y1 = $p[1] }
                    if ($p[2] -lt $z0) { $z0 = $p[2] }; if ($p[2] -gt $z1) { $z1 = $p[2] }
                }
            }
            $verts = 0; foreach ($c in $mesh.Chunks) { $verts += $c.Vertices.Length }
            $penisBones = 0; foreach ($bone in $mesh.Bones) { if ($bone -match 'penis') { $penisBones++ } }
            Write-Host ("  {0}  verts={1} chunks={2} bones={3} penisBones={4} size={5}x{6}x{7} cm z={8}..{9}  [{10}]" -f `
                $archive.Name, $verts, $mesh.Chunks.Count, $mesh.Bones.Count, $penisBones,
                [Math]::Round(($x1 - $x0) * 100), [Math]::Round(($y1 - $y0) * 100), [Math]::Round(($z1 - $z0) * 100),
                [Math]::Round($z0 * 100), [Math]::Round($z1 * 100), ($names | Select-Object -First 4))
        } catch { Write-Host "  (error: $($_.Exception.Message))" }
    }
}

foreach ($folder in $folders) {
    Write-Host "== $folder"
    $files = Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.archive'
    Write-Host "  $($files.Count) archives"
    foreach ($file in $files) {
        $label = ($file.FullName.Substring($folder.Length + 1) -split '\\')[0]
        try {
            $archive = [MaleNpcBodies.GameArchive]::new($file.FullName, $label)
            Probe $archive $false
        } catch { Write-Host "  skip $($file.Name): $($_.Exception.Message)" }
    }
}
