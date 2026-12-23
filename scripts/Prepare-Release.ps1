# Run after build.ps1 -Package. Validate locally without creating a tag or publishing.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Tag)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$files = @('SteelDesignChecks.exe', 'SteelDesignChecks-Windows.zip')

$version = [System.Reflection.AssemblyName]::GetAssemblyName((Join-Path $dist $files[0])).Version
if ($version.Revision -ne 0 -or $Tag -cne ('v' + $version.ToString(3))) {
    throw "Tag '$Tag' does not match executable version $version. Expected vMAJOR.MINOR.PATCH with revision 0."
}

# Only tag commits that have already reached the remote default branch.
git -C $root merge-base --is-ancestor HEAD refs/remotes/origin/main
if ($LASTEXITCODE -ne 0) {
    throw 'The tested commit must belong to origin/main. Fetch the complete history first.'
}

$lines = foreach ($name in $files) {
    $file = Get-Item -LiteralPath (Join-Path $dist $name)
    if ($file.Length -eq 0) { throw "Empty release file: $name" }
    $digest = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $name"
}
[System.IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'), ($lines -join "`n") + "`n", [System.Text.Encoding]::ASCII)
Write-Output "Verified $Tag and created SHA256SUMS.txt."
