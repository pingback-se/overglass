# Bygger dist\Overglass.exe med C#-kompilatorn som följer med Windows (.NET Framework 4.8).
# Inget behöver installeras. Kör:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$rot = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "Hittar inte csc.exe ($csc). .NET Framework 4.8 krävs." }

$dist = Join-Path $rot 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

$argument = @(
  '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/utf8output',
  "/out:$(Join-Path $dist 'Overglass.exe')",
  "/win32icon:$(Join-Path $rot 'resurser\overglass.ico')",
  "/win32manifest:$(Join-Path $rot 'resurser\app.manifest')",
  "/resource:$(Join-Path $rot 'resurser\overglass.ico'),Overglass.ikon.ico",
  '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
)
$argument += (Get-ChildItem (Join-Path $rot 'src') -Filter *.cs | ForEach-Object { $_.FullName })

& $csc @argument
if ($LASTEXITCODE -ne 0) { throw "Kompileringen misslyckades ($LASTEXITCODE)." }

$exe = Get-Item (Join-Path $dist 'Overglass.exe')
$hash = (Get-FileHash $exe.FullName -Algorithm SHA256).Hash.ToLower()
"$hash  Overglass.exe" | Set-Content -Encoding ascii (Join-Path $dist 'SHA256SUMS.txt')
Write-Host ("Klart: {0} ({1:N0} kB)  SHA-256 {2}" -f $exe.FullName, ($exe.Length / 1KB), $hash)