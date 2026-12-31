param(
  [Parameter(Mandatory=$true)][string]$OutputDirectory,
  [switch]$BuildQualification
)
$ErrorActionPreference='Stop'
$base=Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'BloodyClipboard.cs'
$expected='cfd24c4a202806a6f67faaa433a452444d4afbd23c5e0d85e97d13b6b312382b'
if((Get-FileHash -Algorithm SHA256 -LiteralPath $base).Hash.ToLowerInvariant() -ne $expected){throw 'Exact reviewed base source required'}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Existing compiler unavailable'}
$out=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new isolated output directory'}
New-Item -ItemType Directory -Path $out|Out-Null
$env:TEMP=$out;$env:TMP=$out
$hook=Join-Path $PSScriptRoot 'NarrowWinV.cs'
$tests=Join-Path $PSScriptRoot 'NarrowWinV.Tests.cs'
$qualification=Join-Path $PSScriptRoot 'NarrowWinV.Qualification.cs'
$testExe=Join-Path $out 'NarrowWinV.Tests.exe'
& $csc /nologo /warnaserror /target:exe /platform:anycpu /main:BloodyClipboard.HookTests /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$testExe $base $hook $tests
if($LASTEXITCODE -ne 0){throw 'Synthetic fixture build failed'}
& $testExe
if($LASTEXITCODE -ne 0){throw 'Synthetic fixture failed'}
if($BuildQualification){
 $qualExe=Join-Path $out 'NarrowWinV.Qualification.exe'
 & $csc /nologo /warnaserror /target:winexe /platform:anycpu /main:BloodyClipboard.HookQualification /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$qualExe $base $hook $qualification
 if($LASTEXITCODE -ne 0){throw 'Qualification build failed'}
 Write-Output 'Qualification executable built only; no hook or keyboard test activated.'
}
