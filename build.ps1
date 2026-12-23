param([switch]$Test, [switch]$Package)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$wpf = Join-Path $framework 'WPF'
$common = @(
    '/nologo','/optimize+','/codepage:65001','/langversion:5','/platform:anycpu',
    '/resource:data\beam.csv,beam.csv','/resource:src\Guide.xaml,Guide.xaml','/resource:src\Main.xaml,Main.xaml','/resource:data\profiles.csv,profiles.csv','/resource:data\extra.csv,extra.csv',
    "/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll","/r:$wpf\WindowsBase.dll",
    '/r:System.Xaml.dll','/r:System.Runtime.Serialization.dll','/r:System.Xml.dll','/r:System.Core.dll',
    '/r:System.dll'
)
New-Item -ItemType Directory -Path 'build','dist' -Force | Out-Null

# The same I-section mark as in the toolbar, in a multi-size Windows icon.
Add-Type -AssemblyName System.Drawing
$images = foreach ($side in @(16,24,32,48,64,128,256)) {
    $bitmap = [System.Drawing.Bitmap]::new($side,$side)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.Clear([System.Drawing.ColorTranslator]::FromHtml('#132D44'))
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#53D8C3'))
    $u = $side / 16
    $g.FillRectangle($brush,[single](3*$u),[single](3*$u),[single](10*$u),[single](2*$u))
    $g.FillRectangle($brush,[single](7*$u),[single](5*$u),[single](2*$u),[single](6*$u))
    $g.FillRectangle($brush,[single](3*$u),[single](11*$u),[single](10*$u),[single](2*$u))
    $png = [System.IO.MemoryStream]::new()
    $bitmap.Save($png,[System.Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ D = ($side % 256); Data = $png.ToArray() }
    $png.Dispose()
    $g.Dispose()
    $brush.Dispose()
    $bitmap.Dispose()
}
$writer = [System.IO.BinaryWriter]::new([System.IO.File]::Create((Join-Path $PSScriptRoot 'build\metal.ico')))
try {
    $writer.Write([int16]0)
    $writer.Write([int16]1)
    $writer.Write([int16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($im in $images) {
        $writer.Write([byte]$im.D)
        $writer.Write([byte]$im.D)
        $writer.Write([int16]0)
        $writer.Write([int16]1)
        $writer.Write([int16]32)
        $writer.Write([int]$im.Data.Length)
        $writer.Write([int]$offset)
        $offset += $im.Data.Length
    }
    foreach ($im in $images) { $writer.Write([byte[]]$im.Data) }
} finally { $writer.Dispose() }
if ($Test -or $Package) {
    & $compiler @common /target:exe /out:build\Tests.exe /main:SteelDesignChecks.Tests 'src\*.cs' 'tests\*.cs'
    if ($LASTEXITCODE -ne 0) { throw 'Tests did not compile' }
    & '.\build\Tests.exe'
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
}
& $compiler @common /target:winexe /win32icon:build\metal.ico /out:dist\SteelDesignChecks.exe /main:SteelDesignChecks.Program 'src\*.cs'
if ($LASTEXITCODE -ne 0) { throw 'Application build failed' }
Get-Item -LiteralPath 'dist\SteelDesignChecks.exe' | Select-Object FullName,Length
if ($Package) {
    $staging = Join-Path $PSScriptRoot ('build\package-' + [Guid]::NewGuid().ToString('N'))
    $samplePath = Join-Path $staging 'examples'
    $dataPath = Join-Path $staging 'data'
    New-Item -ItemType Directory -Path $samplePath,$dataPath -Force | Out-Null
    Copy-Item -LiteralPath 'dist\SteelDesignChecks.exe','README.md','README.ro.md','ANWENDUNG.md','LICENSE' -Destination $staging
    $docsPath = Join-Path $staging 'docs'
    New-Item -ItemType Directory -Path $docsPath | Out-Null
    Copy-Item -LiteralPath 'docs\combined.png','docs\guide-Lateral-mid-de.png' -Destination $docsPath
    Copy-Item -LiteralPath 'data\SOURCES.md','data\EXTRA.md','data\BEAM.md' -Destination $dataPath
    foreach ($name in @('HEA260-EC3','HEA180-SIA','Suruburi-M20','PL-100x10','RRW-SIA','Doppelkehlnaht','Stabilitate-EC3','Stabilitate-SIA','My-Vz-EC3','My-Vz-SIA','Rigidizari-EC3','Steifen-SIA')) {
        Copy-Item -LiteralPath "examples\$name.metal","build\examples\$name-RO.pdf","build\examples\$name-DE.pdf" -Destination $samplePath
    }
    $portable = 'dist\SteelDesignChecks-Windows.zip'
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $portable -Force
    $verify = Join-Path $PSScriptRoot ('build\verify-' + [Guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $portable -DestinationPath $verify
    if ((Get-FileHash -LiteralPath "$verify\SteelDesignChecks.exe").Hash -ne (Get-FileHash -LiteralPath 'dist\SteelDesignChecks.exe').Hash) {
        throw 'Portable exe mismatch.'
    }
    & $compiler /nologo /target:exe /out:build\PortableTests.exe "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" "/r:$wpf\WindowsBase.dll" /r:System.Xaml.dll 'tests\Portable.cs'
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile portable tests' }
    & '.\build\PortableTests.exe' $verify
    if ($LASTEXITCODE -ne 0) { throw 'Portable build failed verification.' }
    Get-Item -LiteralPath $portable | Select-Object FullName,Length
}
