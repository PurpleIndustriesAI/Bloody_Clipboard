param(
 [Parameter(Mandatory=$true)][ValidateSet('Enable','Disable','SelfTest')][string]$Mode,
 [ValidatePattern('^[A-Fa-f0-9]{64}$')][string]$ExpectedSha256
)
$ErrorActionPreference='Stop'
function Test-ExactShortcut($Shortcut,[string]$Target,[string]$WorkingDirectory){
 return ($null -ne $Shortcut -and $Shortcut.TargetPath -ceq $Target -and $Shortcut.Arguments -ceq '--tray' -and $Shortcut.WorkingDirectory -ceq $WorkingDirectory)
}
if($Mode -eq 'SelfTest'){
 $target='X:\Fictional\BloodyClipboard.exe';$working='X:\Fictional'
 $valid=[pscustomobject]@{TargetPath=$target;Arguments='--tray';WorkingDirectory=$working}
 if(!(Test-ExactShortcut $valid $target $working)){throw 'Exact fictional shortcut rejected'}
 foreach($wrong in @(
  [pscustomobject]@{TargetPath='X:\Other\BloodyClipboard.exe';Arguments='--tray';WorkingDirectory=$working},
  [pscustomobject]@{TargetPath=$target;Arguments='--enable-winv-tray';WorkingDirectory=$working},
  [pscustomobject]@{TargetPath=$target;Arguments='--tray';WorkingDirectory='X:\Other'},
  [pscustomobject]@{TargetPath=$target;Arguments='--tray';WorkingDirectory=''}
  )){
  if(Test-ExactShortcut $wrong $target $working){throw 'Mismatched fictional shortcut accepted'}
 }
 Write-Output 'PASS 5 fictional shortcut field controls; no filesystem or COM effects.'
 return
}
if([string]::IsNullOrWhiteSpace($ExpectedSha256)){throw 'Exact reviewed executable SHA256 required'}
function Assert-OrdinaryPath([string]$Path,[bool]$Leaf){
 if([string]::IsNullOrWhiteSpace($Path)-or $Path -notmatch '^[A-Za-z]:\\' -or [IO.Path]::GetFullPath($Path) -cne $Path){throw 'Canonical local path required'}
 $current=$Path;$first=$true
 while(![string]::IsNullOrWhiteSpace($current)){
  $item=Get-Item -LiteralPath $current -Force -ErrorAction Stop
  if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or ($item.FullName -ine $current)){throw 'Reparse or alternate path refused'}
  if($first -and $Leaf){if($item.PSIsContainer){throw 'Exact file required'}}
  elseif(!$item.PSIsContainer){throw 'Exact ordinary directory required'}
  $first=$false;$next=Split-Path -Parent $current
  if($next -eq $current){break};$current=$next
 }
}
$base=[Environment]::GetFolderPath('LocalApplicationData')
$startup=[Environment]::GetFolderPath('Startup')
if([string]::IsNullOrWhiteSpace($base)-or [string]::IsNullOrWhiteSpace($startup)){throw 'Known folders unavailable'}
$exe=Join-Path $base 'Programs\Bloody Clipboard\BloodyClipboard.exe'
$parent=Split-Path -Parent $exe
$link=Join-Path $startup 'Bloody Clipboard WinV.lnk'
function Assert-InstallIdentity {
 Assert-OrdinaryPath $exe $true;Assert-OrdinaryPath $startup $false
 if((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $ExpectedSha256){throw 'Installed executable hash mismatch'}
}
Assert-InstallIdentity
$shell=New-Object -ComObject WScript.Shell
if(Test-Path -LiteralPath $link){
 Assert-OrdinaryPath $link $true
 $existing=$shell.CreateShortcut($link)
 if(!(Test-ExactShortcut $existing $exe $parent)){throw 'Existing startup shortcut differs; no overwrite or removal'}
 if($Mode -eq 'Disable'){
  Assert-InstallIdentity;Assert-OrdinaryPath $link $true
  if(!(Test-ExactShortcut ($shell.CreateShortcut($link)) $exe $parent)){throw 'Startup shortcut changed; no removal'}
  Remove-Item -LiteralPath $link
  if(Test-Path -LiteralPath $link){throw 'Shortcut removal unconfirmed'}
  Write-Output 'Owned startup link removed.'
 }else{Write-Output 'Exact startup link already present.'}
 return
}
if($Mode -eq 'Disable'){Write-Output 'Startup link absent.';return}
Assert-InstallIdentity
if(Test-Path -LiteralPath $link){throw 'Startup shortcut appeared; no overwrite'}
$shortcut=$shell.CreateShortcut($link);$shortcut.TargetPath=$exe;$shortcut.Arguments='--tray';$shortcut.WorkingDirectory=$parent;$shortcut.Save()
Assert-InstallIdentity;Assert-OrdinaryPath $link $true
$actual=$shell.CreateShortcut($link)
if(!(Test-ExactShortcut $actual $exe $parent)){throw 'Startup shortcut readback mismatch. Inspect manually; no blind retry.'}
Write-Output 'Startup link created. No launch. Replacement requires separately remembered owner preference.'
