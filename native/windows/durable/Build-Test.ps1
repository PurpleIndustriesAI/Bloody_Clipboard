$ErrorActionPreference='Stop'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Existing compiler unavailable'}
$main=Join-Path (Split-Path -Parent $PSScriptRoot) 'BloodyClipboard.cs'
if((Get-FileHash -LiteralPath $main).Hash -ne 'CFD24C4A202806A6F67FAAA433A452444D4AFBD23C5E0D85E97D13B6B312382B'){throw 'Native base differs; review before compiling'}
$build=Join-Path $PSScriptRoot 'test-build'
if(Test-Path -LiteralPath $build){throw 'Existing test fixture; no overwrite'}
New-Item -ItemType Directory -Path $build|Out-Null
$env:TEMP=$build;$env:TMP=$build
$exe=Join-Path $build 'EncryptedHistory.Tests.exe'
$source=Join-Path $PSScriptRoot 'EncryptedHistory.cs'
$test=Join-Path $PSScriptRoot 'EncryptedHistory.Tests.cs'
& $csc /nologo /target:exe /main:BloodyClipboard.DurableTests /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /out:$exe $main $source $test
if($LASTEXITCODE -ne 0){throw 'Compile failed'}
& $exe
if($LASTEXITCODE -ne 0){throw 'Synthetic tests failed'}
