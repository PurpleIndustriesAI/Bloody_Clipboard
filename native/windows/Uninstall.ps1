$ErrorActionPreference='Stop'
$expected='95D0DEDE58C1F453ACA8E89BA55910AC61316BCD2138124D98BE2FB39AF0C842'
$dest=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\Bloody Clipboard'
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'Bloody Clipboard.lnk'
$exe=Join-Path $dest 'BloodyClipboard.exe'
if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw 'Exact install unavailable'}
foreach($q in @($dest,$exe,$link)){if((Test-Path -LiteralPath $q)-and((Get-Item -LiteralPath $q -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Reparse path refused'}}
if((Get-FileHash -LiteralPath $exe).Hash -ne $expected){throw 'Existing executable differs'}
if(Get-Process -Name BloodyClipboard -ErrorAction SilentlyContinue){throw 'Close Bloody Clipboard normally first'}
if(Test-Path -LiteralPath $link){$shell=New-Object -ComObject WScript.Shell;if($shell.CreateShortcut($link).TargetPath -cne $exe){throw 'Shortcut target differs'}}
if(Test-Path -LiteralPath $link){Remove-Item -LiteralPath $link}
Remove-Item -LiteralPath $exe
if(@(Get-ChildItem -LiteralPath $dest -Force).Count -eq 0){Remove-Item -LiteralPath $dest}
Write-Output 'Exact owned files removed. No other data changed.'
