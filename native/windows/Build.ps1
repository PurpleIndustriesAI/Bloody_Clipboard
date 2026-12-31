$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Existing .NET Framework compiler unavailable'}
$build=Join-Path $root 'build'
if(Test-Path -LiteralPath $build){throw 'Build folder already exists'}
New-Item -ItemType Directory -Path $build | Out-Null
$env:TEMP=$build;$env:TMP=$build
$source=Join-Path $root 'BloodyClipboard.cs'
$exe=Join-Path $build 'BloodyClipboard.exe'
$test=Join-Path $build 'BloodyClipboard.Tests.exe'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:$exe $source
if($LASTEXITCODE -ne 0){throw 'Build failed'}
& $csc /nologo /target:exe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:$test $source
if($LASTEXITCODE -ne 0){throw 'Test build failed'}
& $test --self-test
if($LASTEXITCODE -ne 0){throw 'Synthetic tests failed'}
Get-FileHash -LiteralPath $exe
