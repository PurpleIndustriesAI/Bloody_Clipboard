$ErrorActionPreference='Stop'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Existing compiler unavailable'}
$build=Join-Path $PSScriptRoot 'test-build'
if(Test-Path -LiteralPath $build){throw 'Existing fixture; no overwrite'}
New-Item -ItemType Directory -Path $build|Out-Null
$fixture=Join-Path $build 'fictional-media'
New-Item -ItemType Directory -Path $fixture|Out-Null
$env:TEMP=$build;$env:TMP=$build
$exe=Join-Path $build 'CaptureReferences.Tests.exe'
$source=Join-Path $PSScriptRoot 'CaptureReferences.cs'
$test=Join-Path $PSScriptRoot 'CaptureReferences.Tests.cs'
& $csc /nologo /target:exe /optimize+ /platform:anycpu /out:$exe $source $test
if($LASTEXITCODE -ne 0){throw 'Compile failed'}
& $exe $fixture
if($LASTEXITCODE -ne 0){throw 'Fixture failed'}
