$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Existing .NET Framework compiler unavailable'}
$build=Join-Path $root 'build'
if(Test-Path -LiteralPath $build){throw 'Build folder already exists'}
New-Item -ItemType Directory -Path $build | Out-Null
$env:TEMP=$build;$env:TMP=$build
$source=Join-Path $root 'BloodyClipboard.cs'
$watcher=Join-Path $root 'capture\CaptureReferences.cs'
$controller=Join-Path $root 'capture\CaptureSources.cs'
$controllerTests=Join-Path $root 'capture\CaptureSources.Tests.cs'
$watcherTests=Join-Path $root 'capture\CaptureReferences.Tests.cs'
$exe=Join-Path $build 'BloodyClipboard.exe'
$test=Join-Path $build 'BloodyClipboard.Tests.exe'
$ct=Join-Path $build 'CaptureSources.Tests.exe'
$wt=Join-Path $build 'CaptureReferences.Tests.exe'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:$exe $source $watcher $controller
if($LASTEXITCODE -ne 0){throw 'Build failed'}
& $csc /nologo /target:exe /main:BloodyClipboard.Program /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:$test $source $watcher $controller
if($LASTEXITCODE -ne 0){throw 'Test build failed'}
& $test --self-test
if($LASTEXITCODE -ne 0){throw 'Synthetic clipboard tests failed'}
& $csc /nologo /target:exe /main:BloodyClipboard.CaptureSourceTests /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:$ct $source $watcher $controller $controllerTests
if($LASTEXITCODE -ne 0){throw 'Controller test build failed'}
$fixture=Join-Path $build 'fictional-source'
New-Item -ItemType Directory -Path $fixture|Out-Null
& $ct $fixture
if($LASTEXITCODE -ne 0){throw 'Controller tests failed'}
& $csc /nologo /target:exe /optimize+ /platform:anycpu /out:$wt $watcher $watcherTests
if($LASTEXITCODE -ne 0){throw 'Watcher test build failed'}
$fixture=Join-Path $build 'fictional-watcher'
New-Item -ItemType Directory -Path $fixture|Out-Null
& $wt $fixture
if($LASTEXITCODE -ne 0){throw 'Watcher tests failed'}
Get-FileHash -LiteralPath $exe
