$ErrorActionPreference='Stop'
$expected='1838B8FE35E221A0953F71C5CFE821916A2AE3E6C18FFECFA19EB137FDC8808A'
$src=Join-Path $PSScriptRoot 'BloodyClipboard.exe'
if((Get-FileHash -LiteralPath $src).Hash -ne $expected){throw 'Review build hash mismatch'}
$base=[Environment]::GetFolderPath('LocalApplicationData')
$programs=[Environment]::GetFolderPath('Programs')
if([string]::IsNullOrWhiteSpace($base)-or [string]::IsNullOrWhiteSpace($programs)){throw 'Known folders unavailable'}
$dest=Join-Path $base 'Programs\Bloody Clipboard'
$link=Join-Path $programs 'Bloody Clipboard.lnk'
if((Test-Path -LiteralPath $dest)-or(Test-Path -LiteralPath $link)){throw 'Existing installation or shortcut; no overwrite'}
$parent=Split-Path -Parent $dest
if(!(Test-Path -LiteralPath $parent -PathType Container)){throw 'Programs parent missing'}
foreach($q in @($base,$parent,$programs)){if((Get-Item -LiteralPath $q -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse path refused'}}
New-Item -ItemType Directory -Path $dest | Out-Null
$exe=Join-Path $dest 'BloodyClipboard.exe'
try{
  Copy-Item -LiteralPath $src -Destination $exe
  if((Get-FileHash -LiteralPath $exe).Hash -ne $expected){throw 'Installed hash mismatch'}
  $shell=New-Object -ComObject WScript.Shell
  $shortcut=$shell.CreateShortcut($link);$shortcut.TargetPath=$exe;$shortcut.WorkingDirectory=$dest;$shortcut.Save()
  if($shell.CreateShortcut($link).TargetPath -cne $exe){throw 'Shortcut readback mismatch'}
  Write-Output 'Installed per user. Start menu shortcut created. No launch or capture.'
}catch{
  Write-Output 'Installation outcome requires manual inspection. No automatic deletion of uncertain paths.'
  throw
}
