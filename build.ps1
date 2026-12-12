# Compila o "SimRig Setups.exe" usando o compilador C# que ja vem no Windows (.NET Framework 4.x)
# Uso: powershell -ExecutionPolicy Bypass -File build.ps1            (gera o app em .\dist)
#      powershell -ExecutionPolicy Bypass -File build.ps1 -OutDir "C:\Jogos\SimRig Setups"
# Icone: src\app.png (256x256). Troque o arquivo e recompile para mudar o icone.
param([string]$OutDir = "", [switch]$WithSource)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $OutDir) { $OutDir = Join-Path $here 'dist' }
New-Item -ItemType Directory -Force $OutDir | Out-Null
Add-Type -AssemblyName System.Drawing

# .ico com varios tamanhos (PNG embutido) a partir de src\app.png
$png = Join-Path $here 'src\app.png'
$ico = Join-Path $here 'src\app.ico'
$src = [Drawing.Image]::FromFile($png)
$sizes = 256,64,48,32,24,16
$blobs = foreach ($s in $sizes) {
  $b = New-Object Drawing.Bitmap $s,$s
  $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'; $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'
  $g.DrawImage($src, 0, 0, $s, $s); $g.Dispose()
  $ms = New-Object IO.MemoryStream; $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); ,$ms.ToArray()
}
$src.Dispose()
$fs = [IO.File]::Create($ico); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
  $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
  $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$blobs[$i].Length); $w.Write([uint32]$offset)
  $offset += $blobs[$i].Length
}
foreach ($bl in $blobs) { $w.Write($bl) }
$w.Close()

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$exe = Join-Path $OutDir 'SimRig Setups.exe'
& $csc /nologo /target:winexe /codepage:65001 /optimize+ "/out:$exe" "/win32icon:$ico" `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:Microsoft.VisualBasic.dll `
  (Get-ChildItem (Join-Path $here 'src') -Filter *.cs | % FullName)
if ($LASTEXITCODE -ne 0) { throw "Falha na compilacao" }

# idiomas (um .txt por idioma)
$langOut = Join-Path $OutDir 'idiomas'
New-Item -ItemType Directory -Force $langOut | Out-Null
Copy-Item (Join-Path $here 'src\idiomas\*.txt') $langOut -Force

# -WithSource: guarda uma copia do codigo-fonte ao lado do app
if ($WithSource) {
  $srcOut = Join-Path $OutDir 'codigo-fonte'
  New-Item -ItemType Directory -Force $srcOut | Out-Null
  Copy-Item (Join-Path $here 'src') $srcOut -Recurse -Force
  Copy-Item (Join-Path $here 'build.ps1') (Join-Path $srcOut 'build.ps1') -Force
}
"OK: $exe"
